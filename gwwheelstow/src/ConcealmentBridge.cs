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
    // Reads the Concealment plugin (if installed) by reflection, so this plugin does not need it to build.
    // GwWheelStow never reveals or hides anything itself: it leaves every hidden grid alone, keeps its own
    // distances inside Concealment's, and waits when a vehicle or the ground it stands on is hidden.
    public class ConcealmentBridge
    {
        private static readonly Logger Log = LogManager.GetLogger("GwWheelStow");
        private object _plugin;
        private PropertyInfo _groupsProp;
        private PropertyInfo _gridsProp;

        public bool Found { get { return _plugin != null; } }
        public double ConcealDistance { get; private set; }

        public void Find(ITorchBase torch)
        {
            _plugin = null;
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
                    }
                    catch (Exception) { _groupsProp = null; _gridsProp = null; }
                    try
                    {
                        var settings = t.GetProperty("Settings")?.GetValue(p);
                        var data = settings?.GetType().GetProperty("Data")?.GetValue(settings);
                        var d = data?.GetType().GetProperty("ConcealDistance")?.GetValue(data);
                        if (d != null) ConcealDistance = Convert.ToDouble(d);
                    }
                    catch (Exception) { }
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

        // True if Concealment hides any grid that touches this box (for example the floor a vehicle stands on).
        public bool AnyHiddenNear(BoundingBoxD box)
        {
            if (_plugin == null || _groupsProp == null || _gridsProp == null) return false;
            try
            {
                var groups = _groupsProp.GetValue(_plugin) as IEnumerable;
                if (groups == null) return false;
                foreach (var g in groups.Cast<object>().ToList())
                {
                    var grids = _gridsProp.GetValue(g) as IEnumerable<MyCubeGrid>;
                    if (grids == null) continue;
                    foreach (var grid in grids)
                        if (grid != null && !grid.Closed && grid.PositionComp.WorldAABB.Intersects(box)) return true;
                }
            }
            catch (Exception) { }
            return false;
        }
    }
}
