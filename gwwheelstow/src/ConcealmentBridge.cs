using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NLog;
using Sandbox.Game.Entities;
using Torch.API;
using Torch.API.Managers;

namespace GwWheelStow
{
    // Talks to the Concealment plugin (if it is installed) by reflection, so this plugin does not need it to build.
    // A concealed group must be revealed before any of its grids is changed: Concealment keeps a list of the
    // group's grids and reveals the whole group by itself when one of them is closed.
    public class ConcealmentBridge
    {
        private static readonly Logger Log = LogManager.GetLogger("GwWheelStow");
        private object _plugin;
        private PropertyInfo _groupsProp;
        private PropertyInfo _gridsProp;
        private MethodInfo _reveal;

        public bool Found { get { return _plugin != null; } }
        public double ConcealDistance { get; private set; }

        public void Find(ITorchBase torch)
        {
            try
            {
                var pm = torch.Managers.GetManager<IPluginManager>();
                if (pm == null) return;
                foreach (var p in pm.Plugins.Values)
                {
                    if (p == null || p.GetType().Name != "ConcealmentPlugin") continue;
                    var t = p.GetType();
                    _groupsProp = t.GetProperty("ConcealedGroups", BindingFlags.Public | BindingFlags.Instance);
                    var groupType = t.Assembly.GetType("Concealment.ConcealGroup");
                    if (_groupsProp == null || groupType == null) break;
                    _gridsProp = groupType.GetProperty("Grids", BindingFlags.Public | BindingFlags.Instance);
                    _reveal = t.GetMethod("RevealGroup", BindingFlags.Public | BindingFlags.Instance, null, new[] { groupType }, null);
                    if (_gridsProp == null || _reveal == null) break;
                    _plugin = p;
                    try
                    {
                        var settings = t.GetProperty("Settings")?.GetValue(p);
                        var data = settings?.GetType().GetProperty("Data")?.GetValue(settings);
                        var d = data?.GetType().GetProperty("ConcealDistance")?.GetValue(data);
                        if (d != null) ConcealDistance = Convert.ToDouble(d);
                    }
                    catch (Exception) { }
                    Log.Info("GwWheelStow: Concealment plugin found (conceal distance " + ConcealDistance + " m).");
                    return;
                }
            }
            catch (Exception e) { Log.Warn(e, "GwWheelStow: could not look for the Concealment plugin."); }
            _plugin = null;
        }

        // Grid id -> the concealed group object that holds it.
        public Dictionary<long, object> ConcealedGrids()
        {
            var map = new Dictionary<long, object>();
            if (_plugin == null) return map;
            try
            {
                var groups = _groupsProp.GetValue(_plugin) as IEnumerable;
                if (groups == null) return map;
                foreach (var g in groups.Cast<object>().ToList())
                {
                    var grids = _gridsProp.GetValue(g) as IEnumerable<MyCubeGrid>;
                    if (grids == null) continue;
                    foreach (var grid in grids)
                        if (grid != null) map[grid.EntityId] = g;
                }
            }
            catch (Exception e) { Log.Warn(e, "GwWheelStow: could not read Concealment's hidden grids."); }
            return map;
        }

        // Concealment marks a hidden grid with entity flag 4 (unused by the game).
        public static bool LooksConcealed(MyCubeGrid g)
        {
            return ((int)g.Flags & 4) != 0;
        }

        public bool Reveal(object group)
        {
            if (_plugin == null || group == null) return false;
            try { _reveal.Invoke(_plugin, new[] { group }); return true; }
            catch (Exception e) { Log.Warn(e, "GwWheelStow: Concealment could not reveal a group."); return false; }
        }

        // Reveals every concealed group that holds one of these grids. Returns false if a grid is still hidden.
        public bool RevealAll(IEnumerable<MyCubeGrid> grids, Dictionary<long, object> concealed)
        {
            var done = new HashSet<object>();
            foreach (var g in grids)
            {
                object grp;
                if (concealed.TryGetValue(g.EntityId, out grp) && done.Add(grp)) Reveal(grp);
            }
            if (done.Count > 0)
                foreach (var g in grids) concealed.Remove(g.EntityId);
            return grids.All(g => !LooksConcealed(g));
        }
    }
}
