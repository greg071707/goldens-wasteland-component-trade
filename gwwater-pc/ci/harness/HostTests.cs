using System;
using System.Reflection;
using System.Runtime.Serialization;
using GoldensWasteland.Water;
using GwWater;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.Network;
using VRage.Utils;

namespace DsHarness
{
    // CI ONLY. Checks of the plugin's own parts that a mod script can't reach. A failure is also sent to the
    // self-test, so the whole run fails.
    public static class HostTests
    {
        private static void Check(bool ok, string what)
        {
            MyLog.Default.WriteLineAndConsole("GWTEST " + (ok ? "PASS " : "FAIL ") + what);
            if (!ok) MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.CiFail");
        }

        // No player can join the test server, so this checks the piece that matters on an empty player record: the
        // "may predict" answer really turns from yes to no.
        public static void Smooth()
        {
            const string flag = "PlayerControllableUsesPredictedPhysics";
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            try
            {
                object info = default(MyClientInfo);
                FieldInfo rec = null;
                foreach (var f in typeof(MyClientInfo).GetFields(any))
                    if (f.FieldType.GetMember(flag, any).Length > 0) rec = f;
                if (rec == null) { Check(false, "smooth piloting: player record not found"); return; }
                var client = FormatterServices.GetUninitializedObject(rec.FieldType);
                var fld = rec.FieldType.GetField(flag, any);
                if (fld != null) fld.SetValue(client, true);
                else rec.FieldType.GetProperty(flag, any).GetSetMethod(true).Invoke(client, new object[] { true });
                rec.SetValue(info, client);
                var typed = (MyClientInfo)info;
                bool before = typed.PlayerControllableUsesPredictedPhysics;
                bool did = SmoothPilot.StopPredicting(typed);
                bool after = typed.PlayerControllableUsesPredictedPhysics;
                Check(SmoothPilot.State == "ready" && before && did && !after,
                      "smooth piloting: " + SmoothPilot.State + ", the pilot's game may predict: " + before + " -> " + after);
            }
            catch (Exception e) { Check(false, "smooth piloting: " + e); }
        }

        // "<grid id> <yes|no>": is this grid's physics asleep?
        public static void Rest(ServerWater water, string args)
        {
            var parts = args.Split(' ');
            IMyEntity e;
            MyAPIGateway.Entities.TryGetEntityById(long.Parse(parts[0]), out e);
            var g = e as IMyCubeGrid;
            bool want = parts[1] == "yes";
            bool awake = g == null || water.Engine.IsAwake(g);
            Check(g != null && awake != want, "calm water: " + (g == null ? "grid gone" : g.DisplayName) + " is " +
                  (awake ? "awake" : "asleep") + " (expect " + (want ? "asleep" : "awake") + "), resting grids " + water.Engine.GridsResting + ", " + water.Engine.RestInfo(g));
        }
    }
}
