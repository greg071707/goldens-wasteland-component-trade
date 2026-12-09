using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Sandbox.Engine.Networking;
using VRage.GameServices;

namespace DsHarness
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            var dir = AppDomain.CurrentDomain.BaseDirectory;
            var harmony = new Harmony("gwwater.ci.harness");
            var target = typeof(MyWorkshop).GetMethod("DownloadWorldModsBlockingInternal", BindingFlags.Public | BindingFlags.Static);
            if (target == null) { Console.WriteLine("HARNESS: target method not found"); return 2; }
            harmony.Patch(target, prefix: new HarmonyMethod(typeof(Program).GetMethod(nameof(SkipDownload), BindingFlags.NonPublic | BindingFlags.Static)));
            Console.WriteLine("HARNESS: patched " + target.Name);
            var exe = Assembly.LoadFrom(Path.Combine(dir, "SpaceEngineersDedicated.exe"));
            var main = exe.EntryPoint;
            object ret = main.Invoke(null, main.GetParameters().Length == 0 ? null : new object[] { args });
            return ret is int i ? i : 0;
        }

        private static bool SkipDownload(ref MyWorkshop.ResultData __result)
        {
            Console.WriteLine("HARNESS: skipping the workshop download (local test mod)");
            __result = new MyWorkshop.ResultData(MyGameServiceCallResult.OK, false);
            return false;
        }
    }
}
