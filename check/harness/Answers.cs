// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// CI only. Asks the game's own zip reader and FastZips the same questions about every file of every mod.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GwFastLoad;
using VRage.Compression;
using VRage.FileSystem;

namespace DsHarness
{
    public static class Answers
    {
        private static int _bad;
        private static long _asked;

        private static void Same<T>(string what, T game, T ours)
        {
            Interlocked.Increment(ref _asked);
            if (EqualityComparer<T>.Default.Equals(game, ours)) return;
            if (Interlocked.Increment(ref _bad) <= 40) Console.WriteLine("  DIFFERENT " + what + ": game " + game + ", ours " + ours);
        }

        private static string Try(Func<object> f) { try { return Convert.ToString(f()); } catch (Exception e) { return e.GetType().Name; } }

        private static bool Equal(byte[] x, byte[] y)
        {
            if (x.Length != y.Length) return false;
            for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return false;
            return true;
        }

        private static byte[] All(Stream s) { using (s) { var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); } }

        public static int Run(string folder)
        {
            var game = new MyZipFileProvider();
            var fast = new FastZips(new MyZipFileProvider(), s => { Console.WriteLine("  LOG " + s); });
            var rnd = new Random(7);
            foreach (var zip in Directory.GetFiles(folder, "*.zip").OrderBy(x => new FileInfo(x).Length))
            {
                var sw = Stopwatch.StartNew(); long before = _asked; int bad = _bad; long bytes = 0;
                string[] names;
                using (var a = MyZipArchive.OpenOnFile(zip))
                {
                    names = a.FileNames.ToArray();
                    foreach (var n in names)
                        foreach (var v in new[] { n, n.ToUpperInvariant(), n.Replace('\\', '/'), n + "x", n.Substring(0, n.Length - 1), n + "\\", "\\" + n, " " + n })
                            Same("file check " + v, a.FileExists(v), fast.FileExists(zip + "\\" + v));
                    var dirs = names.SelectMany(n => Enumerable.Range(0, n.Length).Where(i => n[i] == '\\').Select(i => n.Substring(0, i))).Distinct().ToArray();
                    foreach (var d in dirs.Concat(new[] { "" }))
                        foreach (var v in new[] { d, d.ToLowerInvariant(), d.Replace('\\', '/'), d + "\\", d + "x", d.Length > 1 ? d.Substring(0, d.Length - 1) : d })
                            Same("folder check " + v, v == "" || a.DirectoryExists(v + "/"), fast.DirectoryExists(v == "" ? zip : zip + "\\" + v));
                    // Every byte of every file.
                    foreach (var n in names.Where(n => !n.EndsWith("\\")))
                    {
                        byte[] x = All(a.GetFile(n).GetStream()), y = All(fast.Open(zip + "\\" + n, FileMode.Open, FileAccess.Read, FileShare.Read));
                        bytes += x.Length;
                        Same("bytes of " + n, true, Equal(x, y));
                    }
                    // Jumping around in a file.
                    foreach (var n in names.Where(n => !n.EndsWith("\\")).OrderBy(_ => rnd.Next()).Take(60))
                    {
                        var x = All(a.GetFile(n).GetStream());
                        using (var y = fast.Open(zip + "\\" + n, FileMode.Open, FileAccess.Read, FileShare.Read))
                            for (int i = 0; i < 6 && x.Length > 0; i++)
                            {
                                int at = rnd.Next(x.Length), len = Math.Min(x.Length - at, 1 + rnd.Next(5000)), got = 0;
                                var b = new byte[len];
                                if (i % 2 == 0) y.Position = at; else y.Seek(at - y.Position, SeekOrigin.Current);
                                for (int k; got < len && (k = y.Read(b, got, len - got)) > 0;) got += k;
                                Same("jump in " + n, true, got == len && x.Skip(at).Take(len).SequenceEqual(b) && y.Position == at + len && y.Length == x.Length);
                            }
                    }
                }
                // Searches: both readers have to find the same files in the same order.
                var filters = new[] { "*", "*.*", "*.sbc", "*.mwm", "*.dds", "thumb.*", "?ata*", "nothing.dds", "a", ".SBC" };
                for (int i = 0; i < 60; i++)
                {
                    var n = names[rnd.Next(names.Length)];
                    var dir = i % 7 == 0 ? zip : Path.GetDirectoryName(zip + "\\" + n);
                    if (i % 5 == 0) dir = dir.Replace('\\', '/').Replace(zip.Replace('\\', '/'), zip);
                    if (i % 11 == 0) dir += "\\";
                    var filter = i % 3 == 0 ? filters[rnd.Next(filters.Length)] : i % 3 == 1 ? Path.GetFileName(n) : Path.GetFileName(n).ToUpperInvariant();
                    var option = i % 4 == 3 ? MySearchOption.AllDirectories : MySearchOption.TopDirectoryOnly;
                    var x = game.GetFiles(dir, filter, option).ToArray(); var y = fast.GetFiles(dir, filter, option).ToArray();
                    Same("search " + filter + " in " + dir + " " + option + " (" + x.Length + " and " + y.Length + ")", true, x.SequenceEqual(y));
                }
                Same("a mode the game refuses", Try(() => game.Open(zip + "\\" + names[0], FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read)), Try(() => fast.Open(zip + "\\" + names[0], FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read)));
                Same("open a missing file", Try(() => game.Open(zip + "\\no\\such.file", FileMode.Open, FileAccess.Read, FileShare.Read)), Try(() => fast.Open(zip + "\\no\\such.file", FileMode.Open, FileAccess.Read, FileShare.Read)));
                var info = fast.Zips.First(z => string.Equals(z.Path, Path.GetFullPath(zip), StringComparison.OrdinalIgnoreCase));
                Console.WriteLine(Path.GetFileName(zip) + ": " + names.Length + " files, " + bytes / 1048576 + " MB read twice, " + (_asked - before) + " questions, " + (_bad - bad) + " different answers, remembered " + info.Good + ", one look the game's way " + info.GameMs.ToString("0.0") + " ms, " + sw.Elapsed.TotalSeconds.ToString("0") + " s");
            }

            // Paths that are no mod at all.
            var plain = Path.Combine(Path.GetTempPath(), "gw-plain.txt"); File.WriteAllText(plain, "this is not a zip");
            foreach (var p in new[] { @"C:\nothing\here.txt", @"C:\nothing.zip\Data\x.sbc", folder, folder + "\\none.dds", plain + "\\inside.txt", "relative.txt", "" })
            {
                Same("file check " + p, Try(() => game.FileExists(p)), Try(() => fast.FileExists(p)));
                Same("folder check " + p, Try(() => game.DirectoryExists(p)), Try(() => fast.DirectoryExists(p)));
                Same("open " + p, Try(() => game.Open(p, FileMode.Open, FileAccess.Read, FileShare.Read)), Try(() => fast.Open(p, FileMode.Open, FileAccess.Read, FileShare.Read)));
                Same("search " + p, Try(() => string.Join("|", game.GetFiles(p, "*", MySearchOption.AllDirectories))), Try(() => string.Join("|", fast.GetFiles(p, "*", MySearchOption.AllDirectories))));
            }

            // A mod that gets a new version while the server runs.
            var two = Directory.GetFiles(folder, "*.zip").OrderBy(x => new FileInfo(x).Length).Take(2).ToArray();
            var temp = Path.Combine(Path.GetTempPath(), "gw-changing.zip");
            for (int i = 0; i < 2; i++)
            {
                File.Copy(two[i], temp, true); File.SetLastWriteTimeUtc(temp, DateTime.UtcNow.AddMinutes(i));
                var x = game.GetFiles(temp, "*", MySearchOption.AllDirectories).ToArray(); var y = fast.GetFiles(temp, "*", MySearchOption.AllDirectories).ToArray();
                Same("files after change " + i, string.Join("|", x), string.Join("|", y));
                foreach (var f in x.Where(f => !f.EndsWith("\\"))) Same("bytes after change of " + f, true, All(game.Open(f, FileMode.Open, FileAccess.Read, FileShare.Read)).SequenceEqual(All(fast.Open(f, FileMode.Open, FileAccess.Read, FileShare.Read))));
            }
            File.Delete(temp);
            Same("file check after the mod is deleted", false, fast.FileExists(temp + "\\Data\\x.sbc"));

            // Many threads at once, starting from nothing.
            var fresh = new FastZips(new MyZipFileProvider(), s => Console.WriteLine("  LOG " + s));
            var work = Directory.GetFiles(folder, "*.zip").SelectMany(z => { using (var a = MyZipArchive.OpenOnFile(z)) return a.FileNames.Where(n => !n.EndsWith("\\")).Select(n => z + "\\" + n).ToArray(); }).ToArray();
            var t = Stopwatch.StartNew();
            Parallel.For(0, 16, k =>
            {
                var r = new Random(k);
                for (int i = 0; i < 4000; i++)
                {
                    var f = work[r.Next(work.Length)];
                    Same("threads: " + f, true, fresh.FileExists(f));
                    Same("threads: not " + f, false, fresh.FileExists(f + "_no"));
                    if (i % 20 == 0) using (var s = fresh.Open(f, FileMode.Open, FileAccess.Read, FileShare.Read)) Same("threads: open " + f, true, s != null && s.Read(new byte[100], 0, 100) >= 0);
                }
            });
            Console.WriteLine("16 threads asked 128,000 questions and opened 3,200 files in " + t.Elapsed.TotalSeconds.ToString("0.0") + " s");
            Console.WriteLine("ANSWERS " + _asked + " questions, " + _bad + " different");
            return _bad == 0 ? 0 : 1;
        }
    }
}
