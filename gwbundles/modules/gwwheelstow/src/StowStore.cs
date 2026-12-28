// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using NLog;
using VRage.Game;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;

namespace GwWheelStow
{
    // One wheel that was taken off: which suspension it belongs to, where it sat relative to that
    // suspension, what was under it, and the wheel grid's full object builder (WheelData), so it comes
    // back exactly as it was: same wheel type, colour, skin, owner, damage and ids.
    public class StowRecord
    {
        public long SuspensionId;
        public long BodyGridId;          // grid the suspension is on
        public long WheelGridId;
        public long WheelBlockId;
        public long Batch;               // all wheels and held grids of one vehicle share a batch number
        public double[] Rel;             // wheel grid world matrix relative to the suspension block (16 numbers)
        public double[] RelCenter;       // wheel block centre in the suspension block's frame (3 numbers)
        public double[] WheelBox;        // wheel grid local bounding box (min xyz, max xyz)
        public string GridName = "";
        public string SusSubtype = "";
        public int[] SusPos;             // suspension block position in its grid (to find it after a cut and paste)
        public int BodyBlocks;
        public string Utc = "";          // when it was stowed
        public int Ground;               // what was under the wheel: 0 nothing / unknown, 1 planet or asteroid, 2 a station
        public long GroundGridId;
        public List<long[]> Occ = new List<long[]>();   // [grid id, blocks] inside the wheel's space when it was stowed
        public string WheelData = "";    // gzip + base64 of the wheel grid's object builder (XML)
        public int Fails;
        public string Problem = "";
        public string OrphanUtc = "";    // set when the vehicle disappeared

        [JsonIgnore] public MyObjectBuilder_CubeGrid Wheel;
        [JsonIgnore] public long NextTryTick;
    }

    // A grid this plugin turned into a station to hold a vehicle in place.
    public class HeldGrid
    {
        public long GridId;
        public long Batch;
        public string Name = "";
        public int Blocks;
        public string Utc = "";
        public string OrphanUtc = "";
        public List<long[]> Grounds = new List<long[]>();   // [suspension, wheel grid, ground, ground grid] of wheels already back on
    }

    public class StowState
    {
        public int Version = 2;
        public long NextBatch = 1;
        public string SavedUtc = "";
        public string World = "";        // world name, so a copy from another world is never used
        public List<StowRecord> Wheels = new List<StowRecord>();
        public List<HeldGrid> Held = new List<HeldGrid>();
    }

    // Stored in three places:
    //  - inside the world save itself (Sandbox.sbc, as a world variable), written while the world saves,
    //    so a save and its list always match, and every world backup carries its own list;
    //  - in the world folder (GwWheelStow/state.json), written at the same time;
    //  - in Instance/GwWheelStow/state.json, written whenever something changes, so a crash between
    //    saves loses nothing.
    // At start-up one copy is picked (see Pick) and anything that no longer matches the loaded world is dropped.
    public static class StowStore
    {
        private static readonly Logger Log = LogManager.GetLogger("GwWheelStow");
        public const string StateFile = "state.json";
        public const string VariableName = "GwWheelStow.State";
        private static readonly object FileLock = new object();

        public static string EncodeGrid(MyObjectBuilder_CubeGrid ob)
        {
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, CompressionLevel.Fastest, true))
                {
                    if (!MyObjectBuilderSerializerKeen.SerializeXML(gz, ob))
                        throw new IOException("could not serialize a wheel");
                }
                return Convert.ToBase64String(ms.ToArray());
            }
        }

        public static MyObjectBuilder_CubeGrid DecodeGrid(string data)
        {
            if (string.IsNullOrEmpty(data)) return null;
            var bytes = Convert.FromBase64String(data);
            using (var ms = new MemoryStream(bytes))
            using (var gz = new GZipStream(ms, CompressionMode.Decompress))
            using (var plain = new MemoryStream())
            {
                gz.CopyTo(plain);
                plain.Position = 0;
                MyObjectBuilder_Base ob;
                if (!MyObjectBuilderSerializerKeen.DeserializeXML(plain, out ob, typeof(MyObjectBuilder_CubeGrid)))
                    return null;
                return ob as MyObjectBuilder_CubeGrid;
            }
        }

        public static string ToJson(StowState state)
        {
            return JsonConvert.SerializeObject(state, Formatting.None);
        }

        // Parses a state and rebuilds each wheel's object builder. Wheels without usable data are dropped.
        public static StowState FromJson(string json, string where)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var state = JsonConvert.DeserializeObject<StowState>(json);
                if (state == null || state.Version != 2) return null;
                if (state.Wheels == null) state.Wheels = new List<StowRecord>();
                if (state.Held == null) state.Held = new List<HeldGrid>();
                int bad = 0;
                foreach (var r in state.Wheels)
                {
                    try { r.Wheel = DecodeGrid(r.WheelData); }
                    catch (Exception) { r.Wheel = null; }
                    if (r.Occ == null) r.Occ = new List<long[]>();
                }
                bad = state.Wheels.RemoveAll(r => r.Wheel == null || r.Rel == null || r.Rel.Length != 16);
                if (bad > 0) Log.Warn("GwWheelStow: " + bad + " stowed wheels in " + where + " had no usable wheel data and were skipped.");
                return state;
            }
            catch (Exception e)
            {
                Log.Error(e, "GwWheelStow: could not read the stowed wheel list from " + where);
                return null;
            }
        }

        public static void WriteFile(string dir, string json)
        {
            lock (FileLock)
            {
                Directory.CreateDirectory(dir);
                var dest = Path.Combine(dir, StateFile);
                var tmp = dest + ".tmp";
                File.WriteAllText(tmp, json, Encoding.UTF8);
                if (File.Exists(dest))
                {
                    var bak = dest + ".bak";
                    File.Replace(tmp, dest, bak, true);
                }
                else File.Move(tmp, dest);
            }
        }

        public static StowState ReadFile(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return null;
            var path = Path.Combine(dir, StateFile);
            try
            {
                lock (FileLock)
                {
                    if (!File.Exists(path)) return null;
                    return FromJson(File.ReadAllText(path, Encoding.UTF8), path);
                }
            }
            catch (Exception e)
            {
                Log.Error(e, "GwWheelStow: could not read " + path);
                return null;
            }
        }

        // The list stored inside the loaded save always matches the loaded world exactly (it was written
        // by the same save), so it wins. The other copies are only used when a save has none (for example
        // the world was saved by something that skipped the plugin): first the world folder copy, then the
        // instance copy. Records are never mixed from different copies, because a copy that is newer or
        // older than the loaded save describes a different moment.
        public static StowState Pick(StowState inSave, StowState worldFolder, StowState instance, string world, out string source)
        {
            if (inSave != null) { source = "the world save"; return inSave; }
            if (worldFolder != null && worldFolder.World == world) { source = "the world folder"; return worldFolder; }
            if (instance != null && instance.World == world) { source = "the instance folder"; return instance; }
            source = "nothing (first start)";
            return new StowState();
        }
    }
}
