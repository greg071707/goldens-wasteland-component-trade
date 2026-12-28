// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Reflection;
using NLog;
using Sandbox.Game.Entities;
using Torch.API;
using Torch.API.Managers;
using Torch.Managers;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwInstantProjector
{
    // Talks to Multigrid Projector through its public API object (by reflection, so this plugin also loads
    // when MGP is not installed). Works with our GW build and with the upstream Torch build.
    public static class MgpBridge
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private static readonly Guid GwMgpGuid = new Guid("bc62040b-504a-43c3-8196-d3e2a9104ab4");
        private static readonly Guid UpstreamMgpGuid = new Guid("d9359ba0-9a69-41c3-971d-eb5170adb97e");

        // Same numbers as MultigridProjector.Api.BlockState
        public const int StateUnknown = 0, StateNotBuildable = 1, StateBuildable = 2, StateBeingBuilt = 4, StateFullyBuilt = 8, StateMismatch = 128;

        private static object _api;
        private static MethodInfo _getSubgridCount, _getPreviewGrid, _getBuiltGrid, _getBlockState, _isSubgridComplete;
        private static MethodInfo _tryFindProjection, _shouldUpdate;
        public static string Version { get; private set; }
        public static bool Available { get { return _api != null; } }

        public static void Find(ITorchBase torch)
        {
            _api = null;
            Version = null;
            try
            {
                var pm = torch.Managers.GetManager<PluginManager>();
                if (pm == null) return;
                Torch.API.Plugins.ITorchPlugin plugin = null;
                if (!pm.Plugins.TryGetValue(GwMgpGuid, out plugin))
                    pm.Plugins.TryGetValue(UpstreamMgpGuid, out plugin);
                object api = null;
                string mgpName = null;
                if (plugin != null)
                {
                    api = plugin.GetType().GetProperty("Api")?.GetValue(plugin);
                    mgpName = plugin.Name;
                }
                else
                {
                    // Inside the GW bundles, Multigrid Projector is a module of GwVehicles, not its own Torch plugin.
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        var mt = asm.GetType("MultigridProjectorServer.MultigridProjectorPlugin", false);
                        var inst = mt?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
                        if (inst == null) continue;
                        api = mt.GetProperty("Api")?.GetValue(inst);
                        mgpName = "GwMultigridProjector module";
                        break;
                    }
                    if (api == null) { Log.Info("Multigrid Projector not installed: single-grid printing only."); return; }
                }
                if (api == null) { Log.Warn("Multigrid Projector found but it has no Api: single-grid printing only."); return; }
                var t = api.GetType();
                const BindingFlags f = BindingFlags.Instance | BindingFlags.Public;
                _getSubgridCount = t.GetMethod("GetSubgridCount", f);
                _getPreviewGrid = t.GetMethod("GetPreviewGrid", f);
                _getBuiltGrid = t.GetMethod("GetBuiltGrid", f);
                _getBlockState = t.GetMethod("GetBlockState", f);
                _isSubgridComplete = t.GetMethod("IsSubgridComplete", f);
                if (_getSubgridCount == null || _getPreviewGrid == null || _getBuiltGrid == null || _getBlockState == null || _isSubgridComplete == null)
                {
                    Log.Warn("Multigrid Projector API is missing methods: single-grid printing only.");
                    return;
                }
                Version = t.GetProperty("Version")?.GetValue(api) as string;
                // Optional: lets us see that MGP owns a projection it has not scanned yet, and ask it to scan.
                var projType = t.Assembly.GetType("MultigridProjector.Logic.MultigridProjection");
                _tryFindProjection = projType?.GetMethod("TryFindProjectionByProjector", BindingFlags.Static | BindingFlags.Public, null,
                    new[] { typeof(long), projType.MakeByRefType() }, null);
                _shouldUpdate = projType?.GetMethod("ShouldUpdateProjection", BindingFlags.Instance | BindingFlags.Public);
                _api = api;
                Log.Info("Using Multigrid Projector API " + (Version ?? "?") + " (" + mgpName + ") for multi-grid prints.");
            }
            catch (Exception e)
            {
                Log.Warn(e, "Could not connect to Multigrid Projector: single-grid printing only.");
                _api = null;
            }
        }

        public static int SubgridCount(long projectorId)
        {
            if (_api == null) return 0;
            try { return (int)_getSubgridCount.Invoke(_api, new object[] { projectorId }); }
            catch { return 0; }
        }

        // True when MGP has this projector's projection but has not scanned it yet (GetSubgridCount still 0).
        // Asks MGP to scan it. The printer then waits instead of building around MGP.
        public static bool OwnsButNotReady(long projectorId)
        {
            if (_api == null) return false;
            if (_tryFindProjection == null) return true;   // can't tell: play safe and wait for MGP
            try
            {
                var args = new object[] { projectorId, null };
                if (!(bool)_tryFindProjection.Invoke(null, args) || args[1] == null) return false;
                _shouldUpdate?.Invoke(args[1], null);
                return true;
            }
            catch { return true; }
        }

        public static MyCubeGrid PreviewGrid(long projectorId, int index)
        {
            try { return _getPreviewGrid.Invoke(_api, new object[] { projectorId, index }) as MyCubeGrid; }
            catch { return null; }
        }

        public static MyCubeGrid BuiltGrid(long projectorId, int index)
        {
            try { return _getBuiltGrid.Invoke(_api, new object[] { projectorId, index }) as MyCubeGrid; }
            catch { return null; }
        }

        public static int BlockState(long projectorId, int index, Vector3I position)
        {
            try { return Convert.ToInt32(_getBlockState.Invoke(_api, new object[] { projectorId, index, position })); }
            catch { return StateUnknown; }
        }

        public static bool IsSubgridComplete(long projectorId, int index)
        {
            try { return (bool)_isSubgridComplete.Invoke(_api, new object[] { projectorId, index }); }
            catch { return false; }
        }
    }
}
