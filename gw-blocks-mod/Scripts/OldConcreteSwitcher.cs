// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// Golden's Building Blocks Mod: switches old AQD concrete blocks in projected blueprints to the GW_ blocks.
// Runs on the server only (Xbox and PC players need nothing). The old AQD_ IDs are also defined in this mod as
// hidden copies (GW_OldConcreteIDs.sbc), so old builds never lose blocks even before they are switched.
using System;
using System.Collections.Generic;
using Sandbox.Game;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.Utils;

namespace GoldensWasteland.OldConcrete
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public class OldConcreteSwitcher : MySessionComponentBase
    {
        const int CheckEveryTicks = 120; // 2 seconds
        bool _server;
        int _tick;
        readonly List<IMyProjector> _projectors = new List<IMyProjector>();
        readonly HashSet<long> _known = new HashSet<long>();
        readonly Dictionary<long, long> _checked = new Dictionary<long, long>(); // projector -> projected grid checked
        readonly List<IMyEntity> _added = new List<IMyEntity>();
        readonly List<IMySlimBlock> _tmp = new List<IMySlimBlock>();

        public static string Map(string old)
        {
            if (old == null || !old.StartsWith("AQD_")) return null;
            if (old == "AQD_Comp_Concrete" || old == "AQD_BP_StoneIngot_To_Concrete") return "GW_Concrete";
            if (old.Length > 7 && old.StartsWith("AQD_BR_")) return "GW_BR_" + old.Substring(7);
            if (old.Length > 14 && old.StartsWith("AQD_Condensed_")) return "GW_CondensedArmor_" + old.Substring(14);
            if (old.Length > 7 && old.StartsWith("AQD_LG_")) return "GW_LG_" + old.Substring(7);
            return null;
        }

        public override void LoadData()
        {
            _server = MyAPIGateway.Session != null && MyAPIGateway.Session.IsServer;
            if (!_server) return;
            MyAPIGateway.Entities.OnEntityAdd += OnEntityAdd;
        }

        protected override void UnloadData()
        {
            if (_server && MyAPIGateway.Entities != null) MyAPIGateway.Entities.OnEntityAdd -= OnEntityAdd;
        }

        public override void BeforeStart()
        {
            if (!_server) return;
            var all = new HashSet<IMyEntity>();
            MyAPIGateway.Entities.GetEntities(all, e => e is IMyCubeGrid);
            foreach (var e in all) Track(e as IMyCubeGrid);
        }

        void OnEntityAdd(IMyEntity e)
        {
            if (e is IMyCubeGrid) _added.Add(e); // entities are added on the game thread
        }

        void Track(IMyCubeGrid grid)
        {
            if (grid == null || grid.Physics == null || grid.MarkedForClose) return; // projections have no physics
            _tmp.Clear();
            grid.GetBlocks(_tmp, b => b.FatBlock is IMyProjector);
            foreach (var b in _tmp) AddProjector(b.FatBlock as IMyProjector);
            _tmp.Clear();
            grid.OnBlockAdded += b => { var p = b.FatBlock as IMyProjector; if (p != null) AddProjector(p); };
        }

        void AddProjector(IMyProjector p)
        {
            if (p != null && _known.Add(p.EntityId)) _projectors.Add(p);
        }

        public override void UpdateAfterSimulation()
        {
            if (!_server) return;
            if (++_tick % CheckEveryTicks != 0) return;
            try
            {
                foreach (var e in _added) Track(e as IMyCubeGrid);
                _added.Clear();
                for (int i = _projectors.Count - 1; i >= 0; i--)
                {
                    var p = _projectors[i];
                    if (p == null || p.MarkedForClose || p.Closed)
                    {
                        _projectors.RemoveAt(i);
                        if (p != null) { _known.Remove(p.EntityId); _checked.Remove(p.EntityId); }
                        continue;
                    }
                    Check(p);
                }
            }
            catch (Exception ex) { MyLog.Default.WriteLineAndConsole("GoldensOldConcrete: " + ex); }
        }

        void Check(IMyProjector p)
        {
            var pg = p.ProjectedGrid;
            if (pg == null) { _checked.Remove(p.EntityId); return; }
            long seen;
            if (_checked.TryGetValue(p.EntityId, out seen) && seen == pg.EntityId) return;
            _checked[p.EntityId] = pg.EntityId;

            _tmp.Clear();
            bool mechanical = false;
            pg.GetBlocks(_tmp, b =>
            {
                if (b.FatBlock is IMyMechanicalConnectionBlock) mechanical = true;
                return Map(b.BlockDefinition.Id.SubtypeName) != null;
            });
            int count = _tmp.Count;
            _tmp.Clear();
            // Blueprints with rotors, pistons or hinges can have subgrids, which one-grid reloading would drop.
            // Those keep the old IDs, which work the same (hidden copies of the new blocks).
            if (count == 0 || mechanical) return;

            var ob = pg.GetObjectBuilder() as MyObjectBuilder_CubeGrid;
            if (ob == null || ob.CubeBlocks == null) return;
            int changed = 0;
            foreach (var cb in ob.CubeBlocks)
            {
                var to = Map(cb.SubtypeName);
                if (to == null) continue;
                cb.SubtypeName = to;
                changed++;
                if (cb.ConstructionStockpile != null && cb.ConstructionStockpile.Items != null)
                    foreach (var it in cb.ConstructionStockpile.Items)
                    {
                        var c = it == null || it.PhysicalContent == null ? null : Map(it.PhysicalContent.SubtypeName);
                        if (c != null) it.PhysicalContent.SubtypeName = c;
                    }
            }
            if (changed == 0) return;
            p.SetProjectedGrid(ob);
            MyLog.Default.WriteLineAndConsole("GoldensOldConcrete: switched " + changed + " old concrete blocks in projector '" + p.CustomName + "' (" + p.EntityId + ").");
            if (p.OwnerId != 0)
                MyVisualScriptLogicProvider.SendChatMessage("Your projector's blueprint had " + changed + " old concrete blocks. They were switched to Golden's Building Blocks.", "Server", p.OwnerId, "Blue");
        }
    }
}
