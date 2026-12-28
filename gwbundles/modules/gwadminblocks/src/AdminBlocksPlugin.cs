// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwAdminBlocks
{
    // GwAdminBlocks: admin-only blocks can only be built by staff (the rank that can use creative tools).
    // A listed block that anyone else builds (hand placement, projector welding, hangar load, merge) is removed
    // on the next tick and the builder is told why. Hiding the blocks from the build menu is done by the data mod
    // (Public=false in the block definition); this plugin is the server-side lock behind it.
    public class AdminBlocksPlugin : GwBundles.Core.GwModule
    {
        public static AdminBlocksPlugin Instance;
        internal static readonly Logger Log = LogManager.GetLogger("GwAdminBlocks");

        public AdminBlocksConfig Config;
        string _configPath;

        readonly HashSet<string> _subtypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<string> _fullIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly HashSet<long> _watched = new HashSet<long>();
        readonly List<MySlimBlock> _pendingBlocks = new List<MySlimBlock>();
        readonly List<MyCubeGrid> _pendingGrids = new List<MyCubeGrid>();
        bool _ready;

        public int Removed;
        public string LastRemoved = "none";

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _configPath = Path.Combine(StoragePath, "GwAdminBlocks", "config.json");
            Config = AdminBlocksConfig.Load(_configPath);
            RebuildLookup();
            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwAdminBlocks 0.1.0 loaded. Enabled=" + Config.Enabled + ", " + Config.Blocks.Count +
                     " admin-only block id(s), min rank " + Config.MinRank + ". Admin commands: !adminblocks status|list|add|remove|ids|scan|on|off");
        }

        public void SaveConfig() { Config.Save(_configPath); RebuildLookup(); }

        public void RebuildLookup()
        {
            _subtypes.Clear();
            _fullIds.Clear();
            foreach (var raw in Config.Blocks)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                var s = raw.Trim();
                int slash = s.IndexOf('/');
                if (slash < 0) { _subtypes.Add(s); continue; }
                _fullIds.Add(NormalType(s.Substring(0, slash)) + "/" + s.Substring(slash + 1));
            }
        }

        static string NormalType(string type)
        {
            const string prefix = "MyObjectBuilder_";
            return type.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? type.Substring(prefix.Length) : type;
        }

        public static string IdText(MyDefinitionId id)
        {
            return NormalType(id.TypeId.ToString()) + "/" + id.SubtypeName;
        }

        public bool IsAdminOnly(MyDefinitionId id)
        {
            if (_subtypes.Count == 0 && _fullIds.Count == 0) return false;
            return _subtypes.Contains(id.SubtypeName ?? "") || _fullIds.Contains(IdText(id));
        }

        void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                // Existing grids are watched for new blocks but not checked: whatever is in the save stays.
                foreach (var e in GwBundles.Core.GwShared.Entities.ToList()) Watch(e as MyCubeGrid);
                MyEntities.OnEntityAdd += OnEntityAdd;
                _ready = true;
                Log.Info("GwAdminBlocks watching " + _watched.Count + " grids.");
            }
            else if (state == TorchSessionState.Unloading)
            {
                _ready = false;
                MyEntities.OnEntityAdd -= OnEntityAdd;
                _watched.Clear();
                _pendingBlocks.Clear();
                _pendingGrids.Clear();
            }
        }

        void Watch(MyCubeGrid grid)
        {
            if (grid == null || grid.IsPreview || !_watched.Add(grid.EntityId)) return;
            grid.OnBlockAdded += OnBlockAdded;
            grid.OnClose += g => { _watched.Remove(g.EntityId); };
        }

        void OnEntityAdd(MyEntity entity)
        {
            var grid = entity as MyCubeGrid;
            if (grid == null || grid.IsPreview) return;
            Watch(grid);
            if (_ready && Config.Enabled && Config.CheckNewGrids) _pendingGrids.Add(grid);
        }

        void OnBlockAdded(MySlimBlock block)
        {
            if (!_ready || !Config.Enabled || block == null || block.BlockDefinition == null) return;
            if (IsAdminOnly(block.BlockDefinition.Id)) _pendingBlocks.Add(block);
        }

        // Torch calls this on the game thread every tick. Removal happens here, outside the game's add events.
        public override void Update()
        {
            if (_pendingBlocks.Count == 0 && _pendingGrids.Count == 0) return;
            try
            {
                var blocks = _pendingBlocks.ToList();
                _pendingBlocks.Clear();
                foreach (var grid in _pendingGrids.ToList())
                {
                    if (grid.Closed || grid.MarkedForClose) continue;
                    foreach (var b in grid.CubeBlocks)
                        if (b.BlockDefinition != null && IsAdminOnly(b.BlockDefinition.Id)) blocks.Add(b);
                }
                _pendingGrids.Clear();
                foreach (var b in blocks) Check(b);
            }
            catch (Exception e) { Log.Error(e, "GwAdminBlocks check failed."); }
        }

        public bool BuilderAllowed(long identityId)
        {
            if (identityId == 0) return Config.AllowNpcAndServer;
            var players = MySession.Static.Players;
            if (players.IdentityIsNpc(identityId)) return Config.AllowNpcAndServer;
            ulong steamId = players.TryGetSteamId(identityId);
            if (steamId == 0) return Config.AllowNpcAndServer;
            return MySession.Static.GetUserPromoteLevel(steamId) >= MinRank();
        }

        public MyPromoteLevel MinRank()
        {
            MyPromoteLevel level;
            if (Enum.TryParse(Config.MinRank, true, out level) && level > MyPromoteLevel.None) return level;
            return MyPromoteLevel.SpaceMaster;
        }

        void Check(MySlimBlock block)
        {
            var grid = block.CubeGrid;
            if (grid == null || grid.Closed || grid.MarkedForClose) return;
            if (grid.GetCubeBlock(block.Position) != block) return;
            if (BuilderAllowed(block.BuiltBy)) return;

            var name = block.BlockDefinition.DisplayNameText ?? block.BlockDefinition.Id.SubtypeName;
            var who = BuilderName(block.BuiltBy);
            ((IMyCubeGrid)grid).RazeBlock(block.Position);
            Removed++;
            LastRemoved = name + " built by " + who + " on " + (grid.DisplayName ?? "a grid") + " (" + DateTime.Now.ToString("MM-dd HH:mm") + ")";
            Log.Warn("Removed admin-only block " + IdText(block.BlockDefinition.Id) + " built by " + who + " on grid " + grid.DisplayName + " (" + grid.EntityId + ").");
            try
            {
                if (block.BuiltBy != 0)
                    MyVisualScriptLogicProvider.SendChatMessage(Config.RemovedMessage.Replace("{block}", name), "Server", block.BuiltBy, "Red");
            }
            catch (Exception e) { Log.Warn(e, "Could not tell the builder."); }
        }

        static string BuilderName(long identityId)
        {
            if (identityId == 0) return "nobody";
            var id = MySession.Static.Players.TryGetIdentity(identityId);
            return id != null ? id.DisplayName : identityId.ToString();
        }

        // For !adminblocks scan: listed blocks in the world whose builder is not allowed. Removes nothing.
        public List<string> Scan()
        {
            var lines = new List<string>();
            foreach (var e in GwBundles.Core.GwShared.Grids)
            {
                var grid = e as MyCubeGrid;
                if (grid == null || grid.IsPreview || grid.Closed) continue;
                foreach (var b in grid.CubeBlocks)
                {
                    if (b.BlockDefinition == null || !IsAdminOnly(b.BlockDefinition.Id)) continue;
                    lines.Add(b.BlockDefinition.DisplayNameText + " on " + grid.DisplayName + " built by " + BuilderName(b.BuiltBy) +
                              (BuilderAllowed(b.BuiltBy) ? " (ok)" : " (NOT staff)"));
                }
            }
            return lines;
        }

        // For !adminblocks ids: distinct block ids within range of a position.
        public List<string> IdsNear(Vector3D pos, double range)
        {
            var ids = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            var sphere = new BoundingSphereD(pos, range);
            foreach (var e in MyEntities.GetEntitiesInSphere(ref sphere))
            {
                var grid = e as MyCubeGrid;
                if (grid == null || grid.IsPreview) continue;
                foreach (var b in grid.CubeBlocks)
                {
                    if (b.BlockDefinition == null) continue;
                    Vector3D at = grid.GridIntegerToWorld(b.Position);
                    if (Vector3D.DistanceSquared(at, pos) <= range * range) ids.Add(IdText(b.BlockDefinition.Id) + "  (" + b.BlockDefinition.DisplayNameText + ")");
                }
            }
            return ids.ToList();
        }
    }
}
