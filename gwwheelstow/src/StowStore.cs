using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NLog;
using VRage.Game;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;

namespace GwWheelStow
{
    // One wheel that was taken off: which suspension it belongs to, where it sat relative to that
    // suspension, and (kept separately in wheels.sbc) the wheel grid's full object builder, so it comes
    // back exactly as it was: same wheel type, colour, skin, owner, damage and ids.
    public class StowRecord
    {
        public long SuspensionId;
        public long WheelGridId;
        public long WheelBlockId;
        public double[] Rel;            // wheel grid world matrix relative to the suspension block (16 numbers)
        public string GridName = "";
        public string Utc = "";
        public int Fails;

        [JsonIgnore] public MyObjectBuilder_CubeGrid Wheel;
        [JsonIgnore] public DateTime LastTry;
    }

    public class StowState
    {
        public int Version = 1;
        public List<StowRecord> Wheels = new List<StowRecord>();
        public List<long> MadeStatic = new List<long>();   // grids this plugin turned into stations
    }

    // Saves the stowed wheels in two places at once:
    //  - in the world folder, written while the world itself is being saved, so the save and the list
    //    always match (and world backups carry it);
    //  - in Instance/GwWheelStow, written whenever something changes, so a crash between saves loses nothing.
    // At start-up both are read and merged; anything that no longer matches the world is dropped.
    public static class StowStore
    {
        private static readonly Logger Log = LogManager.GetLogger("GwWheelStow");
        public const string StateFile = "stowed.json";
        public const string WheelsFile = "wheels.sbc";

        public static void Write(string dir, StowState state)
        {
            Directory.CreateDirectory(dir);
            var defs = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_Definitions>();
            var bps = new List<MyObjectBuilder_ShipBlueprintDefinition>();
            foreach (var r in state.Wheels)
            {
                if (r.Wheel == null) continue;
                var bp = MyObjectBuilderSerializerKeen.CreateNewObject<MyObjectBuilder_ShipBlueprintDefinition>();
                bp.Id = new SerializableDefinitionId(new VRage.ObjectBuilders.MyObjectBuilderType(typeof(MyObjectBuilder_ShipBlueprintDefinition)), r.SuspensionId.ToString());
                bp.CubeGrids = new[] { r.Wheel };
                bps.Add(bp);
            }
            defs.ShipBlueprints = bps.ToArray();

            var tmpSbc = Path.Combine(dir, WheelsFile + ".tmp");
            var tmpJson = Path.Combine(dir, StateFile + ".tmp");
            if (!MyObjectBuilderSerializerKeen.SerializeXML(tmpSbc, false, defs))
                throw new IOException("could not write " + tmpSbc);
            File.WriteAllText(tmpJson, JsonConvert.SerializeObject(state, Formatting.Indented));
            Replace(tmpSbc, Path.Combine(dir, WheelsFile));
            Replace(tmpJson, Path.Combine(dir, StateFile));
        }

        private static void Replace(string tmp, string dest)
        {
            if (File.Exists(dest)) File.Delete(dest);
            File.Move(tmp, dest);
        }

        public static StowState Read(string dir)
        {
            var json = Path.Combine(dir, StateFile);
            if (!File.Exists(json)) return null;
            try
            {
                var state = JsonConvert.DeserializeObject<StowState>(File.ReadAllText(json)) ?? new StowState();
                var sbc = Path.Combine(dir, WheelsFile);
                var byId = new Dictionary<string, MyObjectBuilder_CubeGrid>();
                MyObjectBuilder_Definitions defs;
                if (File.Exists(sbc) && MyObjectBuilderSerializerKeen.DeserializeXML(sbc, out defs) && defs != null && defs.ShipBlueprints != null)
                    foreach (var bp in defs.ShipBlueprints)
                        if (bp != null && bp.CubeGrids != null && bp.CubeGrids.Length > 0)
                            byId[bp.Id.SubtypeId] = bp.CubeGrids[0];
                foreach (var r in state.Wheels)
                {
                    MyObjectBuilder_CubeGrid g;
                    if (byId.TryGetValue(r.SuspensionId.ToString(), out g)) r.Wheel = g;
                }
                int missing = state.Wheels.RemoveAll(r => r.Wheel == null || r.Rel == null || r.Rel.Length != 16);
                if (missing > 0) Log.Warn("GwWheelStow: " + missing + " stowed wheels in " + dir + " had no saved wheel data and were skipped.");
                return state;
            }
            catch (Exception e)
            {
                Log.Error(e, "GwWheelStow: could not read " + dir);
                return null;
            }
        }

        // World snapshot first (it matches the save that was loaded), then anything newer from the
        // instance folder. Duplicates are by suspension.
        public static StowState Merge(StowState world, StowState instance)
        {
            var result = new StowState();
            var seen = new HashSet<long>();
            foreach (var s in new[] { world, instance })
            {
                if (s == null) continue;
                foreach (var r in s.Wheels)
                    if (seen.Add(r.SuspensionId)) result.Wheels.Add(r);
                foreach (var g in s.MadeStatic)
                    if (!result.MadeStatic.Contains(g)) result.MadeStatic.Add(g);
            }
            return result;
        }
    }
}
