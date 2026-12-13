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
                if (plugin == null) { Log.Info("Multigrid Projector not installed: single-grid printing only."); return; }

                var api = plugin.GetType().GetProperty("Api")?.GetValue(plugin);
                if (api == null) { Log.Warn("Multigrid Projector found but it has no Api: single-grid printing only."); return; }
                var t = api.GetType();
                const BindingFlags f = BindingFlags.Instance | BindingFlags.Public;
                _getSubgridCount = t.GetMethod("GetSubgridCount", f);
                _getPreviewGrid = t.GetMethod("GetPreviewGrid", f);
                _getBuiltGrid = t.GetMethod("GetBuiltGrid", f);
                _getBlockState = t.GetMethod("GetBlockState", f);
                _isSubgridComplete = t.GetMethod("IsSubgridComplete", f);
                if (_getSubgridCount == null || _getPreviewGrid == null || _getBuiltGrid == null || _getBlockState == null)
                {
                    Log.Warn("Multigrid Projector API is missing methods: single-grid printing only.");
                    return;
                }
                Version = t.GetProperty("Version")?.GetValue(api) as string;
                _api = api;
                Log.Info("Using Multigrid Projector API " + (Version ?? "?") + " (" + plugin.Name + ") for multi-grid prints.");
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
            if (_isSubgridComplete == null) return false;
            try { return (bool)_isSubgridComplete.Invoke(_api, new object[] { projectorId, index }); }
            catch { return false; }
        }
    }
}
