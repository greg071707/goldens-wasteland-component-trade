// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
// CI only. Counts and times every look inside a mod zip. With "remember" on, each zip's file list is read once and kept,
// so a check costs a dictionary look-up instead of reading the zip again. Answers must be the same in both modes.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using VRage.FileSystem;

namespace DsHarness
{
    public sealed class ZipProbe : IFileProvider
    {
        private sealed class Stat { public long Count; public long Ticks; }

        private sealed class ZipList
        {
            public DateTime Time;
            public long Size;
            public string[] Names;
            public int[] Depth;
            public readonly HashSet<string> Files = new HashSet<string>(StringComparer.InvariantCultureIgnoreCase);
            public readonly HashSet<string> Folders = new HashSet<string>(StringComparer.InvariantCultureIgnoreCase);
        }

        private readonly MyZipFileProvider _game = new MyZipFileProvider();
        private readonly bool _remember;
        private readonly ConcurrentDictionary<string, Stat> _stats = new ConcurrentDictionary<string, Stat>();
        private readonly ConcurrentDictionary<string, ZipList> _lists = new ConcurrentDictionary<string, ZipList>(StringComparer.OrdinalIgnoreCase);

        public ZipProbe(bool remember) { _remember = remember; }

        public Stream Open(string path, FileMode mode, FileAccess access, FileShare share)
        {
            var t = Stopwatch.GetTimestamp();
            try { return _game.Open(path, mode, access, share); }
            finally { Add("open", path, t); }
        }

        public bool FileExists(string path)
        {
            var t = Stopwatch.GetTimestamp();
            try
            {
                string zip, inside;
                if (!_remember || !Split(path, out zip, out inside)) return _game.FileExists(path);
                return Get(zip).Files.Contains(inside.Replace('/', '\\'));
            }
            finally { Add("file check", path, t); }
        }

        public bool DirectoryExists(string path)
        {
            var t = Stopwatch.GetTimestamp();
            try
            {
                string zip, inside;
                if (!_remember || !Split(path, out zip, out inside)) return _game.DirectoryExists(path);
                return inside.Length == 0 || Get(zip).Folders.Contains(inside.Replace('/', '\\').TrimEnd('\\'));
            }
            finally { Add("folder check", path, t); }
        }

        public IEnumerable<string> GetFiles(string path, string filter, MySearchOption searchOption)
        {
            string zip, inside;
            var found = _remember && Split(path, out zip, out inside) ? Find(zip, inside, filter, searchOption) : _game.GetFiles(path, filter, searchOption);
            return Timed(found, path);
        }

        private IEnumerable<string> Timed(IEnumerable<string> source, string path)
        {
            var t = Stopwatch.GetTimestamp();
            using (var e = source.GetEnumerator())
            {
                bool first = true;
                while (e.MoveNext())
                {
                    if (first) { Add("file search", path, t); first = false; }
                    yield return e.Current;
                }
                if (first) Add("file search", path, t);
            }
        }

        private IEnumerable<string> Find(string zip, string inside, string filter, MySearchOption option)
        {
            var list = Get(zip);
            int depth = option == MySearchOption.TopDirectoryOnly ? inside.Count(c => c == '\\' || c == '/') + 1 : -1;
            bool plain = filter.IndexOfAny(new[] { '*', '?' }) < 0;
            var rx = plain ? null : new Regex(Regex.Escape(filter).Replace("\\*", ".*").Replace("\\?", "."), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            for (int i = 0; i < list.Names.Length; i++)
            {
                if (depth >= 0 && list.Depth[i] != depth) continue;
                if (plain ? list.Names[i].IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 : rx.IsMatch(list.Names[i])) yield return Path.Combine(zip, list.Names[i]);
            }
        }

        private static bool Split(string path, out string zip, out string inside)
        {
            for (int i = 0; (i = path.IndexOf(".zip", i, StringComparison.OrdinalIgnoreCase)) >= 0; i += 4)
            {
                int end = i + 4;
                if (end < path.Length && path[end] != '\\' && path[end] != '/') continue;
                var p = path.Substring(0, end);
                if (!File.Exists(p)) continue;
                zip = p;
                inside = end >= path.Length ? "" : path.Substring(end + 1);
                return true;
            }
            zip = inside = null;
            return false;
        }

        private ZipList Get(string zip)
        {
            var f = new FileInfo(zip);
            ZipList list;
            if (_lists.TryGetValue(zip, out list) && list.Time == f.LastWriteTimeUtc && list.Size == f.Length) return list;
            list = new ZipList { Time = f.LastWriteTimeUtc, Size = f.Length };
            using (var z = ZipFile.OpenRead(zip)) list.Names = z.Entries.Select(x => x.FullName.Replace('/', '\\')).OrderBy(x => x).ToArray();
            list.Depth = list.Names.Select(n => n.Count(c => c == '\\')).ToArray();
            foreach (var n in list.Names)
            {
                list.Files.Add(n);
                for (int i = n.IndexOf('\\'); i >= 0; i = n.IndexOf('\\', i + 1)) list.Folders.Add(n.Substring(0, i));
            }
            _lists[zip] = list;
            return list;
        }

        private void Add(string what, string path, long since)
        {
            long took = Stopwatch.GetTimestamp() - since;
            string zip = "(not in a zip)";
            int i = path.IndexOf(".zip", StringComparison.OrdinalIgnoreCase);
            if (i > 0) zip = Path.GetFileName(path.Substring(0, i + 4));
            var s = _stats.GetOrAdd(zip + " | " + what, _ => new Stat());
            Interlocked.Increment(ref s.Count);
            Interlocked.Add(ref s.Ticks, took);
        }

        public IEnumerable<string> Report()
        {
            double hz = Stopwatch.Frequency;
            yield return "MODE " + (_remember ? "remember" : "game");
            foreach (var g in _stats.GroupBy(x => x.Key.Split('|')[1].Trim()).OrderByDescending(g => g.Sum(x => x.Value.Ticks)))
                yield return "TOTAL " + g.Key + ": " + g.Sum(x => x.Value.Count) + " times, " + (g.Sum(x => x.Value.Ticks) / hz).ToString("0.00") + " s";
            foreach (var x in _stats.OrderByDescending(x => x.Value.Ticks).Take(16))
                yield return "PART " + x.Key + ": " + x.Value.Count + " times, " + (x.Value.Ticks / hz).ToString("0.00") + " s, " + (x.Value.Ticks / hz * 1000 / x.Value.Count).ToString("0.00") + " ms each";
        }

        // What one look costs, for each zip, with the game's own code.
        public IEnumerable<string> Bench()
        {
            foreach (var zip in Directory.GetFiles(MyFileSystem.ModsPath, "*.zip").OrderByDescending(x => new FileInfo(x).Length))
            {
                int n; string some;
                using (var z = ZipFile.OpenRead(zip)) { n = z.Entries.Count; some = z.Entries.Where(e => e.Length > 0).OrderBy(e => e.Length).First().FullName; }
                var one = Time(() => _game.FileExists(Path.Combine(zip, "Textures\\nothing.dds")));
                var two = Time(() => _game.GetFiles(Path.Combine(zip, "Textures"), "nothing.dds", MySearchOption.TopDirectoryOnly).Any());
                var three = Time(() => { using (var s = _game.Open(Path.Combine(zip, some), FileMode.Open, FileAccess.Read, FileShare.Read)) return s != null; });
                yield return "BENCH " + Path.GetFileName(zip) + " files " + n + ": check " + one.ToString("0.0") + " ms, search " + two.ToString("0.0") + " ms, open the smallest file " + three.ToString("0.0") + " ms";
            }
        }

        private static double Time(Func<bool> what)
        {
            what();
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 10; i++) what();
            return sw.Elapsed.TotalMilliseconds / 10;
        }
    }
}
