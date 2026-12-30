// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using VRage.Compression;
using VRage.FileSystem;

namespace GwFastLoad
{
    // Takes the place of the game's zip reader (MyZipFileProvider).
    //
    // The game opens a mod's zip and reads its whole file list again for every single look: "is this file there?",
    // "which files are in this folder?" and "open this file". In a mod with 7,000 files one look takes about 40 ms,
    // and a world load asks about 9,000 times.
    // This class reads each zip's list once and keeps it. Every answer is the same as the game's, including its odd rules
    // (a folder search also returns files of other folders at the same depth).
    //
    // The game's own reader stays behind it. It answers whenever this one is switched off or not sure:
    // a zip whose list couldn't be read, a zip that failed the comparison with the game's reader, or a read error.
    public sealed class FastZips : IFileProvider
    {
        private enum Found { Nowhere, Here, AskGame }

        private static readonly char[] Separators = { Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar };

        private readonly IFileProvider _game;
        private readonly Action<string> _log;
        private readonly object _learn = new object();
        private readonly ConcurrentDictionary<string, ZipIndex> _byFile = new ConcurrentDictionary<string, ZipIndex>(StringComparer.OrdinalIgnoreCase);
        private volatile Known[] _known = new Known[0];

        public volatile bool Enabled = true;

        private sealed class Known { public string Spelled; public ZipIndex Zip; }

        public FastZips(IFileProvider game, Action<string> log)
        {
            _game = game;
            _log = log ?? (s => { });
        }

        // ---------------------------------------------------------------- the four questions the game asks

        public bool FileExists(string path)
        {
            if (!Enabled) return _game.FileExists(path);
            long t = Stopwatch.GetTimestamp();
            switch (Find(path, out var zip, out _, out var inside))
            {
                case Found.Here:
                    bool there = zip.Files.ContainsKey(ZipIndex.Fix(inside));
                    zip.Count(ref zip.Looks, t);
                    return there;
                case Found.AskGame: return _game.FileExists(path);
                default: return false;
            }
        }

        public bool DirectoryExists(string path)
        {
            if (!Enabled) return _game.DirectoryExists(path);
            long t = Stopwatch.GetTimestamp();
            switch (Find(path, out var zip, out _, out var inside))
            {
                case Found.Here:
                    bool there = inside.Length == 0 || zip.Folders.Contains(ZipIndex.Fix(inside + "/"));
                    zip.Count(ref zip.Looks, t);
                    return there;
                case Found.AskGame: return _game.DirectoryExists(path);
                default: return false;
            }
        }

        public IEnumerable<string> GetFiles(string path, string filter, MySearchOption searchOption)
        {
            if (!Enabled) return _game.GetFiles(path, filter, searchOption);
            switch (Find(path, out var zip, out var spelled, out var inside))
            {
                case Found.Here: return Search(zip, spelled, inside, Regex.Escape(filter), filter, searchOption);
                case Found.AskGame: return _game.GetFiles(path, filter, searchOption);
                default: return Enumerable.Empty<string>();
            }
        }

        // The game's rules: the filter may stand anywhere in the name, * and ? are wildcards, and a search without subfolders
        // means "every file with this many folders in front", also in other folders.
        private static IEnumerable<string> Search(ZipIndex zip, string spelled, string inside, string escaped, string filter, MySearchOption option)
        {
            long t = Stopwatch.GetTimestamp();
            int depth = option == MySearchOption.TopDirectoryOnly ? inside.Count(c => c == '\\' || c == '/') + 1 : -1;
            bool plain = zip.Ascii && filter.All(c => c < 128 && c != '*' && c != '?');
            var rx = plain ? null : new Regex(escaped.Replace("\\*", ".*").Replace("\\?", "."), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            bool counted = false;
            foreach (var name in zip.Sorted(depth))
            {
                if (plain ? name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 : !rx.IsMatch(name)) continue;
                if (!counted) { counted = true; zip.Count(ref zip.Searches, t); }
                yield return Path.Combine(spelled, name);
            }
            if (!counted) zip.Count(ref zip.Searches, t);
        }

        public Stream Open(string path, FileMode mode, FileAccess access, FileShare share)
        {
            if (!Enabled) return _game.Open(path, mode, access, share);
            if (mode != FileMode.Open || access != FileAccess.Read) return null; // the game's rule: zips are only read
            long t = Stopwatch.GetTimestamp();
            switch (Find(path, out var zip, out _, out var inside))
            {
                case Found.Here:
                    if (!zip.Files.TryGetValue(ZipIndex.Fix(inside), out var spot)) return null;
                    if (spot.Readable)
                    {
                        try
                        {
                            var s = new ZipPart(zip.Path, spot);
                            zip.Count(ref zip.Opens, t);
                            return s;
                        }
                        catch (Exception e) when (e is IOException || e is InvalidDataException || e is UnauthorizedAccessException)
                        {
                            zip.Good = false;
                            _log("could not open " + inside + " in " + zip.Name + " (" + e.Message + "). The game's own reader does this mod from now on.");
                        }
                    }
                    return _game.Open(path, mode, access, share);
                case Found.AskGame: return _game.Open(path, mode, access, share);
                default: return null;
            }
        }

        // ---------------------------------------------------------------- which zip is meant

        // C:\...\1234.zip\Data\CubeBlocks.sbc -> the zip, the way its path was spelled, and "Data\CubeBlocks.sbc".
        private Found Find(string path, out ZipIndex zip, out string spelled, out string inside)
        {
            zip = null; spelled = null; inside = null;
            if (string.IsNullOrEmpty(path)) return Found.AskGame;
            var known = _known;
            for (int i = 0; i < known.Length; i++)
            {
                int n = known[i].Spelled.Length;
                if (path.Length < n || path.Length > n && path[n] != '\\' && path[n] != '/') continue;
                if (string.Compare(path, 0, known[i].Spelled, 0, n, StringComparison.OrdinalIgnoreCase) != 0) continue;
                zip = known[i].Zip;
                if (!zip.UpToDate()) { Forget(zip); break; }
                spelled = path.Substring(0, n);
                inside = path.Length > n ? path.Substring(n + 1) : "";
                return zip.Good ? Found.Here : Found.AskGame;
            }
            // Not seen before: go up folder by folder until something is a file, like the game does.
            for (int n = path.Length; n > 0; n = path.LastIndexOfAny(Separators, n - 1))
            {
                var p = path.Substring(0, n);
                if (!File.Exists(p)) continue;
                zip = Learn(p);
                spelled = p;
                inside = path.Substring(Math.Min(path.Length, n + 1));
                return zip.Good ? Found.Here : Found.AskGame;
            }
            zip = null;
            return Found.Nowhere;
        }

        private void Forget(ZipIndex zip)
        {
            lock (_learn)
            {
                _known = _known.Where(k => k.Zip != zip).ToArray();
                if (_byFile.TryGetValue(zip.Path, out var now) && now == zip) _byFile.TryRemove(zip.Path, out _);
            }
        }

        private ZipIndex Learn(string spelled)
        {
            lock (_learn)
            {
                foreach (var k in _known) if (string.Equals(k.Spelled, spelled, StringComparison.OrdinalIgnoreCase) && k.Zip.UpToDate()) return k.Zip;
                var full = Path.GetFullPath(spelled);
                if (!_byFile.TryGetValue(full, out var zip) || !zip.UpToDate())
                {
                    zip = ZipIndex.Read(full);
                    if (zip.Good) Prove(zip);
                    if (!zip.Good) _log(zip.Name + ": " + zip.Why + ". The game's own reader does this file.");
                    _byFile[full] = zip;
                }
                // The list only ever holds a few mods. If something feeds it hundreds of files, start over.
                var keep = _known.Length < 300 ? _known : new Known[0];
                _known = keep.Where(k => !string.Equals(k.Spelled, spelled, StringComparison.OrdinalIgnoreCase))
                    .Concat(new[] { new Known { Spelled = spelled, Zip = zip } }).ToArray();
                return zip;
            }
        }

        // Before a zip's list is used, a few questions go to both readers. Any difference: the game's own reader keeps this zip.
        private void Prove(ZipIndex zip)
        {
            try
            {
                var some = zip.Sorted(-1).Where(n => !n.EndsWith("\\")).ToArray();
                if (some.Length == 0) return;
                var name = some[some.Length / 2];
                var full = Path.Combine(zip.Path, name);
                var sw = Stopwatch.StartNew();
                bool there = _game.FileExists(full);
                sw.Stop();
                zip.GameMs = sw.Elapsed.TotalMilliseconds;
                if (!there || _game.FileExists(full + ".gw-not-there")) { zip.Bad("the game's reader sees other files in it"); return; }
                var file = Path.GetFileName(name);
                var a = _game.GetFiles(Path.GetDirectoryName(full), file, MySearchOption.TopDirectoryOnly).ToArray();
                var b = Search(zip, zip.Path, Path.GetDirectoryName(name) ?? "", Regex.Escape(file), file, MySearchOption.TopDirectoryOnly).ToArray();
                if (!a.SequenceEqual(b)) { zip.Bad("the game's reader finds other files in it"); return; }
                foreach (var pick in new[] { some.FirstOrDefault(n => Small(zip, n)), some.LastOrDefault(n => Small(zip, n)) }.Where(n => n != null).Distinct())
                {
                    using (var x = _game.Open(Path.Combine(zip.Path, pick), FileMode.Open, FileAccess.Read, FileShare.Read))
                    using (var y = new ZipPart(zip.Path, zip.Files[pick]))
                    {
                        if (x == null || x.Length != y.Length || x.CanSeek != y.CanSeek) { zip.Bad("the game's reader opens files another way"); return; }
                        if (!Same(x, y)) { zip.Bad("the game's reader gives other bytes for " + pick); return; }
                    }
                }
            }
            catch (Exception e) { zip.Bad("the comparison with the game's reader failed: " + e.Message); }
        }

        private static bool Small(ZipIndex zip, string name)
        {
            return zip.Files.TryGetValue(name, out var s) && s.Readable && s.Real > 0 && s.Real < 2000000;
        }

        private static bool Same(Stream x, Stream y)
        {
            using (var a = new MemoryStream())
            using (var b = new MemoryStream())
            {
                x.CopyTo(a); y.CopyTo(b);
                return a.ToArray().SequenceEqual(b.ToArray());
            }
        }

        // ---------------------------------------------------------------- numbers for the log and !fastload

        public ZipIndex[] Zips { get { return _byFile.Values.OrderByDescending(z => z.Files.Count).ToArray(); } }
    }

    // The file list of one zip, read once.
    public sealed class ZipIndex
    {
        // Where one file sits in the zip.
        public struct Spot
        {
            public long At, Packed, Real;
            public bool Deflated, Readable;
        }

        public string Path, Name, Why;
        public volatile bool Good;
        public bool Ascii = true;
        public double GameMs;                      // what one look costs with the game's own reader
        public long Looks, Searches, Opens, Ticks; // counted for the log
        public Dictionary<string, Spot> Files;
        public HashSet<string> Folders;
        private DateTime _time;
        private long _size;
        private string[] _names;
        private readonly ConcurrentDictionary<string, string[]> _sorted = new ConcurrentDictionary<string, string[]>();

        public static string Fix(string name) { return name.Replace('/', '\\'); }

        public void Bad(string why) { Good = false; Why = why; }

        public void Count(ref long what, long since)
        {
            Interlocked.Increment(ref what);
            Interlocked.Add(ref Ticks, Stopwatch.GetTimestamp() - since);
        }

        public bool UpToDate()
        {
            var f = new FileInfo(Path);
            return f.Exists && f.Length == _size && f.LastWriteTimeUtc == _time;
        }

        // The names in the order the game lists them. depth -1: all; else only names with that many folders in front.
        public string[] Sorted(int depth)
        {
            var culture = CultureInfo.CurrentCulture;
            return _sorted.GetOrAdd(culture.Name + "|" + depth, _ =>
                (depth < 0 ? _names : _names.Where(n => n.Count(c => c == '\\') == depth)).OrderBy(n => n).ToArray());
        }

        public static ZipIndex Read(string path)
        {
            var z = new ZipIndex { Path = path, Name = System.IO.Path.GetFileName(path), Files = new Dictionary<string, Spot>(StringComparer.InvariantCultureIgnoreCase),
                                   Folders = new HashSet<string>(StringComparer.InvariantCultureIgnoreCase), _names = new string[0] };
            try
            {
                var f = new FileInfo(path);
                z._size = f.Length; z._time = f.LastWriteTimeUtc;
                // Names and their order come from the game's own zip class, the places from the zip itself.
                using (var zip = MyZipArchive.OpenOnFile(path))
                {
                    var entries = zip.Files;
                    var spots = Spots(path);
                    if (spots == null || spots.Count != entries.Count) { z.Bad("its file list can't be read twice the same way"); return z; }
                    var first = new Dictionary<string, Spot>(StringComparer.Ordinal); // the game opens the first of two equal names
                    var names = new List<string>(entries.Count);
                    for (int i = 0; i < entries.Count; i++)
                    {
                        var e = entries[i];
                        if (e.CompressedLength != spots[i].Packed || e.Length != spots[i].Real) { z.Bad("its file list can't be read twice the same way"); return z; }
                        if (!first.ContainsKey(e.FullName)) first[e.FullName] = spots[i];
                        var name = Fix(e.FullName);
                        names.Add(name);
                        z.Files[name] = first[e.FullName];
                        for (int k = name.IndexOf('\\'); k >= 0; k = name.IndexOf('\\', k + 1)) z.Folders.Add(name.Substring(0, k + 1));
                        if (z.Ascii && name.Any(c => c > 127)) z.Ascii = false;
                    }
                    z._names = names.ToArray();
                }
                z.Good = true;
            }
            catch (Exception e) { z.Bad("not a zip the game can read (" + e.Message + ")"); }
            return z;
        }

        // The zip's own list at its end: for every file where it starts, how it is packed and how long it is.
        private static List<Spot> Spots(string path)
        {
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536))
            {
                var tail = new byte[(int)Math.Min(f.Length, 65557)];
                f.Position = f.Length - tail.Length;
                ZipPart.Fill(f, tail);
                int e = tail.Length - 22;
                while (e >= 0 && U32(tail, e) != 0x06054b50) e--;
                if (e < 0) return null;
                long count = U16(tail, e + 10), size = U32(tail, e + 12), start = U32(tail, e + 16);
                if (count == 0xFFFF || size == 0xFFFFFFFF || start == 0xFFFFFFFF)   // a zip over 4 GB or with over 65,000 files
                {
                    if (e < 20 || U32(tail, e - 20) != 0x07064b50) return null;
                    var big = new byte[56];
                    f.Position = I64(tail, e - 20 + 8);
                    ZipPart.Fill(f, big);
                    if (U32(big, 0) != 0x06064b50) return null;
                    count = I64(big, 32); size = I64(big, 40); start = I64(big, 48);
                }
                if (size < 0 || size > 500000000 || start < 0 || start + size > f.Length) return null;
                var d = new byte[(int)size];
                f.Position = start;
                ZipPart.Fill(f, d);
                var list = new List<Spot>();
                for (int p = 0; p + 46 <= d.Length && U32(d, p) == 0x02014b50;)
                {
                    int flags = U16(d, p + 8), method = U16(d, p + 10), n = U16(d, p + 28), x = U16(d, p + 30), c = U16(d, p + 32);
                    long packed = U32(d, p + 20), real = U32(d, p + 24), at = U32(d, p + 42);
                    if (packed == 0xFFFFFFFF || real == 0xFFFFFFFF || at == 0xFFFFFFFF)
                        for (int q = p + 46 + n, end = q + x; q + 4 <= end; q += 4 + U16(d, q + 2))
                        {
                            if (U16(d, q) != 1) continue;
                            int r = q + 4;
                            if (real == 0xFFFFFFFF) { real = I64(d, r); r += 8; }
                            if (packed == 0xFFFFFFFF) { packed = I64(d, r); r += 8; }
                            if (at == 0xFFFFFFFF) at = I64(d, r);
                            break;
                        }
                    list.Add(new Spot { At = at, Packed = packed, Real = real, Deflated = method == 8, Readable = (flags & 1) == 0 && (method == 8 || method == 0 && packed == real) });
                    p += 46 + n + x + c;
                }
                return list.Count == count ? list : null;
            }
        }

        internal static int U16(byte[] b, int i) { return b[i] | b[i + 1] << 8; }
        internal static long U32(byte[] b, int i) { return (uint)(b[i] | b[i + 1] << 8 | b[i + 2] << 16 | b[i + 3] << 24); }
        private static long I64(byte[] b, int i) { return BitConverter.ToInt64(b, i); }
    }
}
