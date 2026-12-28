// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Torch;
using Torch.API;

namespace GregsFixButton
{
    // Greg's Fix Button: !gregfix switches ON every block on the server that is off,
    // except projectors, programmable blocks, LCDs, antennas, beacons, thrusters, ore detectors and ship tools.
    public class FixPlugin : GwBundles.Core.GwModule
    {
        public static FixPlugin Instance;
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        // Blocks switched on per game tick, so a big fix does not freeze the server.
        private const int PerTick = 500;

        private readonly Queue<MyFunctionalBlock> _queue = new Queue<MyFunctionalBlock>();
        private int _done, _failed;
        private string _who = "";

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            Log.Info("GregsFixButton loaded. Use !gregfix (admin).");
        }

        public bool Busy { get { return _queue.Count > 0; } }

        // Blocks that !gregfix leaves alone.
        public static bool Skipped(MyFunctionalBlock b)
        {
            if (b is Sandbox.ModAPI.Ingame.IMyProjector) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyProgrammableBlock) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyTextPanel) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyRadioAntenna) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyLaserAntenna) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyBeacon) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyThrust) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyOreDetector) return true;
            if (b is Sandbox.ModAPI.Ingame.IMyShipToolBase) return true;   // welders + grinders
            if (b is Sandbox.ModAPI.Ingame.IMyShipDrill) return true;
            var type = b.BlockDefinition.Id.TypeId.ToString();
            // Sci-fi / corner / transparent LCD variants that are not text panels.
            if (type.IndexOf("LCDPanels", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        public static string Kind(MyFunctionalBlock b)
        {
            var t = b.BlockDefinition.Id.TypeId.ToString();
            return t.StartsWith("MyObjectBuilder_") ? t.Substring(16) : t;
        }

        // All blocks that are off right now and would be switched on.
        public static List<MyFunctionalBlock> FindOff()
        {
            var list = new List<MyFunctionalBlock>();
            foreach (var entity in GwBundles.Core.GwShared.Grids)
            {
                var grid = entity as MyCubeGrid;
                if (grid == null || grid.Closed || grid.MarkedForClose || grid.Physics == null || grid.IsPreview) continue;
                foreach (var fat in grid.GetFatBlocks())
                {
                    var b = fat as MyFunctionalBlock;
                    if (b == null || b.Closed || b.Enabled || Skipped(b)) continue;
                    list.Add(b);
                }
            }
            return list;
        }

        public static string Counts(IEnumerable<MyFunctionalBlock> blocks, int top)
        {
            var groups = blocks.GroupBy(Kind).OrderByDescending(g => g.Count()).ToList();
            if (groups.Count == 0) return "nothing";
            var parts = groups.Take(top).Select(g => g.Count() + " " + g.Key).ToList();
            if (groups.Count > top) parts.Add(groups.Skip(top).Sum(g => g.Count()) + " other");
            return string.Join(", ", parts);
        }

        public string Start(string who)
        {
            if (Busy) return "Already switching blocks on (" + _queue.Count + " left). Wait a moment.";
            var off = FindOff();
            if (off.Count == 0) return "Every block is already on (projectors, programmable blocks, LCDs, antennas, beacons, thrusters, ore detectors and ship tools not touched).";
            _done = 0; _failed = 0; _who = who ?? "";
            foreach (var b in off) _queue.Enqueue(b);
            Log.Info("!gregfix by " + _who + ": switching on " + off.Count + " blocks: " + Counts(off, 50));
            return "Switching ON " + off.Count + " blocks: " + Counts(off, 8) +
                   ". Projectors, programmable blocks, LCDs, antennas, beacons, thrusters, ore detectors and ship tools are left as they are.";
        }

        public string Check()
        {
            var off = FindOff();
            if (off.Count == 0) return "Every block is already on (not counting projectors, programmable blocks, LCDs, antennas, beacons, thrusters, ore detectors, ship tools).";
            return off.Count + " blocks are off and !gregfix would switch them on: " + Counts(off, 12) +
                   (Busy ? ". (A fix is running right now, " + _queue.Count + " left.)" : "");
        }

        // Game thread, every tick: work through the queue in batches.
        public override void Update()
        {
            if (_queue.Count == 0) return;
            int n = 0;
            while (_queue.Count > 0 && n < PerTick)
            {
                var b = _queue.Dequeue();
                n++;
                if (b == null || b.Closed || b.MarkedForClose || b.Enabled) continue;
                try { b.Enabled = true; _done++; }
                catch (Exception e) { _failed++; if (_failed <= 5) Log.Warn(e, "GregsFixButton could not switch on a block."); }
            }
            if (_queue.Count == 0)
                Log.Info("!gregfix by " + _who + " finished: " + _done + " blocks switched on, " + _failed + " failed.");
        }
    }
}
