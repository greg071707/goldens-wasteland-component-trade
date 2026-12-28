// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NLog;
using Sandbox.Game.Entities;
using Torch.API;
using Torch.API.Managers;
using VRageMath;

namespace GwWheelStow
{
    // Talks to the Concealment plugin (if installed) by reflection, through its public members only
    // (ConcealedGroups, ConcealGroup.Grids, RevealGroup, Settings), so this plugin does not need it to build.
    //
    // Concealment hides parked grids nobody is near, which is exactly where wheels should come off. A hidden
    // vehicle is never changed while hidden: GwWheelStow asks Concealment to show it (and any hidden station
    // right next to it, which may be its floor), then holds it and takes its wheels off in that same tick,
    // before the game simulates anything. Concealment hides it again on its next pass.
    //
    // Which grids are hidden is worked out from the grids themselves (Concealment's flag, physics off), so a
    // hidden floor is noticed even if Concealment's own list could not be read. Its list is only needed to
    // ask it to show something.
    public class ConcealmentBridge
    {
        private static readonly Logger Log = LogManager.GetLogger("GwWheelStow");
        private object _plugin;
        private PropertyInfo _groupsProp;
        private PropertyInfo _gridsProp;
        private MethodInfo _reveal;
        private bool _loggedFind;

        // Hidden grids, worked out at most once per tick (and again after anything was shown).
        private List<MyCubeGrid> _hidden = new List<MyCubeGrid>();
        private long _hiddenTick = long.MinValue;

        public bool Found { get { return _plugin != null; } }
        public bool CanReveal { get { return _plugin != null && _reveal != null && _groupsProp != null && _gridsProp != null; } }
        public double ConcealDistance { get; private set; }
        public int GroupsShown { get; private set; }
        public int ShowRefused { get; private set; }

        public void Find(ITorchBase torch)
        {
            _plugin = null;
            _groupsProp = null;
            _gridsProp = null;
            _reveal = null;
            ConcealDistance = 0;
            try
            {
                var pm = torch.Managers.GetManager<IPluginManager>();
                if (pm == null) return;
                foreach (var p in pm.Plugins.Values)
                {
                    if (p == null || p.GetType().Name != "ConcealmentPlugin") continue;
                    var t = p.GetType();
                    _plugin = p;
                    try
                    {
                        _groupsProp = t.GetProperty("ConcealedGroups", BindingFlags.Public | BindingFlags.Instance);
                        var groupType = t.Assembly.GetType("Concealment.ConcealGroup");
                        _gridsProp = groupType?.GetProperty("Grids", BindingFlags.Public | BindingFlags.Instance);
                        if (groupType != null)
                            _reveal = t.GetMethod("RevealGroup", BindingFlags.Public | BindingFlags.Instance, null, new[] { groupType }, null);
                    }
                    catch (Exception) { _groupsProp = null; _gridsProp = null; _reveal = null; }
                    try
                    {
                        var settings = t.GetProperty("Settings")?.GetValue(p);
                        var data = settings?.GetType().GetProperty("Data")?.GetValue(settings);
                        var d = data?.GetType().GetProperty("ConcealDistance")?.GetValue(data);
                        if (d != null) ConcealDistance = Convert.ToDouble(d);
                    }
                    catch (Exception) { }
                    if (!_loggedFind)
                    {
                        _loggedFind = true;
                        Log.Info("GwWheelStow: Concealment found (conceal distance " + ConcealDistance + " m)" +
                                 (CanReveal ? "; hidden parked vehicles are shown briefly (through Concealment) to take their wheels off."
                                            : "; its hidden-grid list could not be read, so hidden vehicles are left alone until a player comes near."));
                    }
                    return;
                }
            }
            catch (Exception e) { Log.Warn(e, "GwWheelStow: could not look for the Concealment plugin."); }
        }

        // Concealment marks a hidden grid with entity flag 4 (unused by the game) and turns its physics off.
        public static bool LooksConcealed(MyCubeGrid g)
        {
            if (g == null) return false;
            if (((int)g.Flags & 4) != 0) return true;
            return g.Physics == null || !g.Physics.Enabled;
        }

        // Every hidden grid in the world (not projections, not closing). Worked out once per tick.
        public List<MyCubeGrid> HiddenGrids(long tick)
        {
            if (_hiddenTick == tick) return _hidden;
            _hiddenTick = tick;
            var list = new List<MyCubeGrid>();
            foreach (var e in GwBundles.Core.GwShared.Grids)
            {
                var g = e as MyCubeGrid;
                if (g == null || g.Closed || g.MarkedForClose || g.IsPreview) continue;
                if (LooksConcealed(g)) list.Add(g);
            }
            _hidden = list;
            return list;
        }

        // Hidden grids touching this box, other than the ones listed in skip.
        public List<MyCubeGrid> HiddenNear(BoundingBoxD box, long tick, HashSet<long> skip)
        {
            var list = new List<MyCubeGrid>();
            foreach (var g in HiddenGrids(tick))
            {
                if (g.Closed || g.MarkedForClose) continue;
                if (skip != null && skip.Contains(g.EntityId)) continue;
                if (g.PositionComp.WorldAABB.Intersects(box)) list.Add(g);
            }
            return list;
        }

        // Concealment's hidden groups that hold any of these grids.
        public List<object> GroupsHolding(ICollection<MyCubeGrid> grids)
        {
            var result = new List<object>();
            if (!CanReveal || grids == null || grids.Count == 0) return result;
            var ids = new HashSet<long>(grids.Select(g => g.EntityId));
            try
            {
                var groups = _groupsProp.GetValue(_plugin) as IEnumerable;
                if (groups == null) return result;
                foreach (var grp in groups.Cast<object>().ToList())
                {
                    var members = _gridsProp.GetValue(grp) as IEnumerable;
                    if (members == null) continue;
                    foreach (var m in members)
                    {
                        var g = m as MyCubeGrid;
                        if (g != null && ids.Contains(g.EntityId)) { result.Add(grp); break; }
                    }
                }
            }
            catch (Exception e) { Log.Warn(e, "GwWheelStow: could not read Concealment's hidden-grid list."); }
            return result;
        }

        // The grids in one of Concealment's hidden groups.
        public List<MyCubeGrid> GridsOf(object group)
        {
            var list = new List<MyCubeGrid>();
            if (_gridsProp == null || group == null) return list;
            try
            {
                var members = _gridsProp.GetValue(group) as IEnumerable;
                if (members != null)
                    foreach (var m in members)
                    {
                        var g = m as MyCubeGrid;
                        if (g != null && !g.Closed) list.Add(g);
                    }
            }
            catch (Exception) { }
            return list;
        }

        // Asks Concealment to show one of its hidden groups (its own method, the one it uses when a player
        // comes near). It refuses a group it is still in the middle of hiding.
        public bool Reveal(object group)
        {
            if (!CanReveal || group == null) return false;
            _hiddenTick = long.MinValue;
            try
            {
                var r = _reveal.Invoke(_plugin, new[] { group });
                if (r is int && (int)r == 0) { ShowRefused++; return false; }
                GroupsShown++;
                return true;
            }
            catch (Exception e)
            {
                Log.Warn(e, "GwWheelStow: Concealment could not show a hidden group.");
                return false;
            }
        }
    }
}
