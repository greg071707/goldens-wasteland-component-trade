// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Sandbox.Engine.Networking;
using Sandbox.Game.World;
using VRage.GameServices;
using VRage.Library.Utils;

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
            // the server's lobby mod list wants workshop details for every mod; a local test mod has none
            var dsBase = typeof(MyWorkshop).Assembly.GetType("Sandbox.Engine.Multiplayer.MyDedicatedServerBase");
            var setter = dsBase == null ? null : AccessTools.PropertySetter(dsBase, "Mods");
            if (setter != null)
            {
                harmony.Patch(setter, prefix: new HarmonyMethod(typeof(Program).GetMethod(nameof(SkipSetMods), BindingFlags.NonPublic | BindingFlags.Static)));
                Console.WriteLine("HARNESS: patched MyDedicatedServerBase.Mods setter");
            }
            else Console.WriteLine("HARNESS: MyDedicatedServerBase.Mods setter not found");
            // the GwWater plugin stand-in (CiHost) runs after every session update, like a Torch plugin
            var update = AccessTools.Method(typeof(MySession), "Update", new[] { typeof(MyTimeSpan) });
            if (update != null)
            {
                harmony.Patch(update, postfix: new HarmonyMethod(typeof(Program).GetMethod(nameof(AfterSessionUpdate), BindingFlags.NonPublic | BindingFlags.Static)));
                Console.WriteLine("HARNESS: patched MySession.Update (GwWater plugin stand-in)");
            }
            else Console.WriteLine("HARNESS: MySession.Update(MyTimeSpan) not found, plugin stand-in OFF");
            // 1.4: the same patch the plugin makes with Torch
            var send = GwWater.SmoothPilot.Find();
            if (send != null) harmony.Patch(send, prefix: new HarmonyMethod(GwWater.SmoothPilot.PrefixMethod));
            Console.WriteLine("HARNESS: smooth piloting " + GwWater.SmoothPilot.State);
            var air = GwWater.DeepSea.FindOxygen();
            if (air != null) { harmony.Patch(air, postfix: new HarmonyMethod(GwWater.DeepSea.OxygenSuffix)); GwWater.DeepSea.OxygenState = "on"; }
            var room = GwWater.DeepSea.FindRoom();
            if (room != null) harmony.Patch(room, postfix: new HarmonyMethod(GwWater.DeepSea.RoomSuffix));
            Console.WriteLine("HARNESS: no air under water " + GwWater.DeepSea.OxygenState + ", open rooms " + (room != null));
            // 1.7
            if (GwWater.Haze.Ready)
            {
                harmony.Patch(GwWater.Haze.Sync, prefix: new HarmonyMethod(GwWater.Haze.SyncPrefix));
                harmony.Patch(GwWater.Haze.Join, postfix: new HarmonyMethod(GwWater.Haze.JoinSuffix));
                GwWater.Haze.PatchState = "on";
            }
            Console.WriteLine("HARNESS: haze under water " + GwWater.Haze.PatchState);
            var exe = Assembly.LoadFrom(Path.Combine(dir, "SpaceEngineersDedicated.exe"));
            var main = exe.EntryPoint;
            object ret = main.Invoke(null, main.GetParameters().Length == 0 ? null : new object[] { args });
            return ret is int i ? i : 0;
        }

        private static void AfterSessionUpdate()
        {
            CiHost.Tick();
        }

        private static bool SkipSetMods()
        {
            Console.WriteLine("HARNESS: skipping the server's mod list update (local test mod)");
            return false;
        }

        private static bool SkipDownload(ref MyWorkshop.ResultData __result)
        {
            Console.WriteLine("HARNESS: skipping the workshop download (local test mod)");
            __result = new MyWorkshop.ResultData(MyGameServiceCallResult.OK, false);
            return false;
        }
    }
}
