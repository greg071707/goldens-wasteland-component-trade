// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
// CI only. Starts the dedicated server with local mods (no workshop download) and times the load.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Sandbox.Definitions;
using Sandbox.Engine.Networking;
using Sandbox.Game.World;
using VRage.FileSystem;
using VRage.GameServices;
using VRage.Library.Utils;
using VRage.Utils;

namespace DsHarness
{
    public static class Program
    {
        private static ZipProbe _probe;
        private static GwFastLoad.FastZips _fast;
        private static int _ticks;

        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length == 3 && args[0] == "-models") return ModelCheck.Run(args[1], args[2]);
            if (args.Length == 2 && args[0] == "-answers") return Answers.Run(args[1]);
            const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
            var h = new Harmony("load.time.check");
            h.Patch(typeof(MyWorkshop).GetMethod("DownloadWorldModsBlockingInternal", BindingFlags.Public | BindingFlags.Static),
                prefix: new HarmonyMethod(typeof(Program).GetMethod(nameof(SkipDownload), S)));
            var b = typeof(MyWorkshop).Assembly.GetType("Sandbox.Engine.Multiplayer.MyDedicatedServerBase");
            var set = b == null ? null : AccessTools.PropertySetter(b, "Mods");
            if (set != null) h.Patch(set, prefix: new HarmonyMethod(typeof(Program).GetMethod(nameof(Skip), S)));
            h.Patch(AccessTools.Method(typeof(MySession), "Update", new[] { typeof(MyTimeSpan) }),
                postfix: new HarmonyMethod(typeof(Program).GetMethod(nameof(Tick), S)));

            if (Environment.GetEnvironmentVariable("ZIPMODE") == "fast")
                MyFileSystem.ReplaceFileProvider<MyZipFileProvider>(_fast = new GwFastLoad.FastZips(new MyZipFileProvider(), Log));
            else
                MyFileSystem.ReplaceFileProvider<MyZipFileProvider>(_probe = new ZipProbe(Environment.GetEnvironmentVariable("ZIPMODE") == "remember"));

            var main = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SpaceEngineersDedicated.exe")).EntryPoint;
            object r = main.Invoke(null, main.GetParameters().Length == 0 ? null : new object[] { args });
            return r is int i ? i : 0;
        }

        private static bool Skip() { return false; }

        private static bool SkipDownload(ref MyWorkshop.ResultData __result)
        {
            __result = new MyWorkshop.ResultData(MyGameServiceCallResult.OK, false);
            return false;
        }

        private static void Tick()
        {
            if (MySession.Static == null || !MySession.Static.Ready || ++_ticks != 30) return;
            try
            {
                if (_probe != null) foreach (var line in _probe.Report()) Log(line);
                if (_fast != null) foreach (var z in _fast.Zips) Log("FAST " + z.Name + " files " + z.Files.Count + " remembered " + z.Good + " looks " + z.Looks + " searches " + z.Searches + " opened " + z.Opens + " in " + (z.Ticks * 1.0 / System.Diagnostics.Stopwatch.Frequency).ToString("0.00") + " s, one look the game's way " + z.GameMs.ToString("0.0") + " ms");
                Definitions();
                if (_probe != null) foreach (var line in _probe.Bench()) Log(line);
            }
            catch (Exception e) { Log("FAILED " + e); }
            Log("DONE");
        }

        // Writes down every definition the game ended up with, so two mod lists can be compared.
        private static void Definitions()
        {
            var rows = new List<string>();
            foreach (var d in MyDefinitionManager.Static.GetAllDefinitions())
            {
                var b = d as MyCubeBlockDefinition;
                rows.Add(d.Id + " | " + Inside(b == null ? null : b.Model) + " | " + (d.Icons == null ? "" : string.Join(", ", d.Icons.Select(Inside))));
            }
            rows.Sort(StringComparer.Ordinal);
            File.WriteAllLines(Path.Combine(MyFileSystem.UserDataPath, "defs.txt"), rows);
            Log("DEFINITIONS " + rows.Count + ", blocks " + MyDefinitionManager.Static.GetDefinitionsOfType<MyCubeBlockDefinition>().Count);
        }

        private static string Inside(string path)
        {
            if (path == null) return "";
            int i = path.IndexOf(".zip", StringComparison.OrdinalIgnoreCase);
            if (i >= 0) return path.Substring(i + 5);
            i = path.IndexOf("\\Mods\\", StringComparison.OrdinalIgnoreCase);
            return i < 0 ? path : path.Substring(path.IndexOf('\\', i + 6) + 1);
        }

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("HARNESS " + s); }
    }
}
