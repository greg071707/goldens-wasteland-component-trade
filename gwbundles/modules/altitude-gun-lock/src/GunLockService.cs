// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage.Game.Entity;

namespace AltitudeGunLock
{
    public struct LockedGridInfo
    {
        public string Name;
        public double Altitude; // NaN = in space
        public int Guns;
    }

    /// <summary>
    /// Finds grids above the altitude limit and switches their guns off. Everything else on the grid
    /// (AI blocks, controllers, warheads, thrusters, merge blocks...) is never touched.
    /// All game-state work runs from Torch's Update(), which is the game thread.
    /// </summary>
    public sealed class GunLockService
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private const string ObPrefix = "MyObjectBuilder_";
        private const string ChatAuthor = "Altitude Gun Lock";

        // Never switched off, whatever the config says. AI offensive/control blocks must keep working
        // because AI-guided custom missiles are the only way aircraft may fight.
        private static readonly HashSet<string> ProtectedTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "OffensiveCombatBlock", "DefensiveCombatBlock", "FlightMovementBlock", "BasicMissionBlock",
            "PathRecorderBlock", "EventControllerBlock", "EmotionControllerBlock", "TurretControlBlock",
            "RemoteControl", "Cockpit", "CryoChamber", "MyProgrammableBlock", "TimerBlock", "SensorBlock",
            "Warhead", "ShipMergeBlock", "ShipConnector", "Thrust", "Gyro", "Searchlight",
        };

        private readonly string _statePath;
        private readonly object _sync = new object();
        private readonly Dictionary<long, LockedGridInfo> _lockedGrids = new Dictionary<long, LockedGridInfo>();
        private readonly HashSet<long> _disabledByUs = new HashSet<long>();          // gun block ids this plugin switched off
        private readonly Dictionary<long, IMyFunctionalBlock> _watched = new Dictionary<long, IMyFunctionalBlock>();
        private bool _stateDirty;
        private int _ticks;

        // 1.0.1: the check runs every second on the game thread. Most grids are parked, so their altitude is reused until
        // they move, and a grid above the limit with no guns is only searched for guns again when its block count changes.
        private sealed class GridCache
        {
            public VRageMath.Vector3D Pos;
            public bool InGravity;
            public double Altitude;
            public int AltScan;      // scan the altitude was worked out in
            public int Blocks = -1;  // block count when guns were last counted
            public int Guns;
            public int GunScan;
            public int SeenScan;
        }
        private readonly Dictionary<long, GridCache> _cache = new Dictionary<long, GridCache>();
        private int _scan;
        private const double MovedSq = 1.0;       // re-work the altitude once the grid has moved 1 m
        private const int AltitudeMaxAge = 30;    // ...or after 30 checks anyway
        private const int GunCountMaxAge = 30;    // grids with no guns are searched again after 30 checks anyway

        public GunLockService(string statePath)
        {
            _statePath = statePath;
        }

        // ---------- public info for commands ----------

        public bool IsGridLocked(long gridId)
        {
            lock (_sync) return _lockedGrids.ContainsKey(gridId);
        }

        public List<KeyValuePair<long, LockedGridInfo>> GetLockedGrids()
        {
            lock (_sync) return _lockedGrids.ToList();
        }

        public int DisabledGunCount
        {
            get { lock (_sync) return _disabledByUs.Count; }
        }

        /// <summary>Run a check on the next update instead of waiting for the interval.</summary>
        public void RequestScan()
        {
            _ticks = int.MaxValue - 1;
        }

        // ---------- session ----------

        public void OnSessionLoaded()
        {
            LoadState();
            RequestScan();
        }

        public void OnSessionUnloading()
        {
            lock (_sync)
            {
                foreach (var fb in _watched.Values)
                    fb.EnabledChanged -= OnEnabledChanged;
                _watched.Clear();
                _lockedGrids.Clear();
            }
            _cache.Clear();
            _scan = 0;
            SaveState(force: true);
        }

        // ---------- main loop ----------

        public void Update(GunLockConfig cfg)
        {
            int interval = Math.Max(1, (int)Math.Round(cfg.CheckIntervalSeconds * 60));
            if (++_ticks < interval) return;
            _ticks = 0;

            try
            {
                Scan(cfg);
            }
            catch (Exception e)
            {
                Log.Error(e, "Altitude Gun Lock: grid check failed");
            }
        }

        private void Scan(GunLockConfig cfg)
        {
            var nowLocked = new Dictionary<long, LockedGridInfo>();
            var newlyLocked = new List<KeyValuePair<MyCubeGrid, LockedGridInfo>>();
            _scan++;

            if (cfg.Enabled)
            {
                foreach (var entity in GwBundles.Core.GwShared.Grids)
                {
                    var grid = entity as MyCubeGrid;
                    if (grid == null || grid.Physics == null || grid.MarkedForClose || grid.Closed)
                        continue;
                    if (grid.IsStatic && !cfg.ApplyToStations)
                        continue;
                    if (!cfg.ApplyToNpcGrids && IsNpcGrid(grid))
                        continue;

                    GridCache gc;
                    if (!_cache.TryGetValue(grid.EntityId, out gc)) { gc = new GridCache { AltScan = int.MinValue / 2 }; _cache[grid.EntityId] = gc; }
                    gc.SeenScan = _scan;
                    var center = grid.PositionComp.WorldAABB.Center;
                    if (_scan - gc.AltScan >= AltitudeMaxAge || VRageMath.Vector3D.DistanceSquared(center, gc.Pos) > MovedSq)
                    {
                        double alt;
                        gc.InGravity = AltitudeHelper.TryGetSurfaceAltitude(center, out alt);
                        gc.Altitude = alt;
                        gc.Pos = center;
                        gc.AltScan = _scan;
                    }
                    double altitude = gc.Altitude;
                    bool inGravity = gc.InGravity;
                    bool wasLocked = IsGridLocked(grid.EntityId);

                    bool shouldLock;
                    if (!inGravity)
                        shouldLock = cfg.LockInSpace;
                    else if (wasLocked)
                        shouldLock = altitude > cfg.AltitudeLimitMeters - cfg.UnlockBufferMeters;
                    else
                        shouldLock = altitude > cfg.AltitudeLimitMeters;

                    if (!shouldLock)
                        continue;

                    // A grid that had no guns and hasn't changed since needs no new search.
                    if (!wasLocked && gc.Guns == 0 && gc.Blocks == grid.BlocksCount && _scan - gc.GunScan < GunCountMaxAge)
                        continue;
                    int guns = LockGuns(grid, cfg);
                    gc.Guns = guns;
                    gc.Blocks = grid.BlocksCount;
                    gc.GunScan = _scan;
                    if (guns == 0 && !wasLocked)
                        continue; // no guns: nothing to do, don't track or message

                    var info = new LockedGridInfo
                    {
                        Name = grid.DisplayName,
                        Altitude = inGravity ? altitude : double.NaN,
                        Guns = guns,
                    };
                    nowLocked[grid.EntityId] = info;
                    if (!wasLocked && guns > 0)
                        newlyLocked.Add(new KeyValuePair<MyCubeGrid, LockedGridInfo>(grid, info));
                }
            }

            List<long> unlockedIds;
            lock (_sync)
            {
                unlockedIds = _lockedGrids.Keys.Where(id => !nowLocked.ContainsKey(id)).ToList();
                _lockedGrids.Clear();
                foreach (var kv in nowLocked)
                    _lockedGrids[kv.Key] = kv.Value;
            }

            Reconcile(cfg);

            // Forget grids that are gone (or no longer checked) once a minute.
            if (_scan % 60 == 0)
                foreach (var id in _cache.Where(kv => _scan - kv.Value.SeenScan > 60).Select(kv => kv.Key).ToList())
                    _cache.Remove(id);

            if (cfg.NotifyPilots)
            {
                var told = new HashSet<long>(); // one message per player per check (subgrids/turrets would repeat it)
                foreach (var kv in newlyLocked)
                    Notify(kv.Key, cfg.LockMessage, kv.Value.Altitude, cfg, told);

                told.Clear();
                foreach (var id in unlockedIds)
                {
                    MyEntity e;
                    var grid = MyEntities.TryGetEntityById(id, out e) ? e as MyCubeGrid : null;
                    if (grid != null && !grid.MarkedForClose)
                        Notify(grid, cfg.UnlockMessage, double.NaN, cfg, told);
                }
            }

            SaveState(force: false);
        }

        /// <summary>Switch off every gun on the grid. Returns how many lockable guns the grid has.</summary>
        private int LockGuns(MyCubeGrid grid, GunLockConfig cfg)
        {
            int count = 0;
            foreach (var block in grid.GetFatBlocks())
            {
                if (block == null || block.MarkedForClose || !IsLockableGun(block, cfg))
                    continue;
                var fb = block as IMyFunctionalBlock;
                if (fb == null)
                    continue;

                count++;
                Watch(fb);
                if (fb.Enabled)
                {
                    fb.Enabled = false;
                    lock (_sync)
                        if (_disabledByUs.Add(block.EntityId)) _stateDirty = true;
                }
            }
            return count;
        }

        /// <summary>Turn back on the guns we switched off whose grid is no longer locked.</summary>
        private void Reconcile(GunLockConfig cfg)
        {
            List<long> ids;
            lock (_sync) ids = _disabledByUs.ToList();

            foreach (var id in ids)
            {
                MyEntity e;
                if (!MyEntities.TryGetEntityById(id, out e))
                    continue; // grid concealed or not loaded right now: keep the record

                var block = e as MyCubeBlock;
                var fb = e as IMyFunctionalBlock;
                if (block == null || fb == null || block.CubeGrid == null)
                {
                    lock (_sync) { _disabledByUs.Remove(id); _stateDirty = true; }
                    continue;
                }

                if (IsGridLocked(block.CubeGrid.EntityId))
                    continue;

                Unwatch(id);
                if (cfg.ReEnableGunsWhenBelow && !fb.Enabled)
                    fb.Enabled = true;
                lock (_sync) { _disabledByUs.Remove(id); _stateDirty = true; }
            }

            List<KeyValuePair<long, IMyFunctionalBlock>> watched;
            lock (_sync) watched = _watched.ToList();
            foreach (var kv in watched)
            {
                var fb = kv.Value;
                if (fb.Closed || fb.CubeGrid == null || !IsGridLocked(fb.CubeGrid.EntityId))
                    Unwatch(kv.Key);
            }
        }

        // ---------- instant re-lock when a player turns a locked gun on ----------

        private void Watch(IMyFunctionalBlock fb)
        {
            lock (_sync)
            {
                if (_watched.ContainsKey(fb.EntityId)) return;
                _watched[fb.EntityId] = fb;
            }
            fb.EnabledChanged += OnEnabledChanged;
        }

        private void Unwatch(long id)
        {
            IMyFunctionalBlock fb;
            lock (_sync)
            {
                if (!_watched.TryGetValue(id, out fb)) return;
                _watched.Remove(id);
            }
            fb.EnabledChanged -= OnEnabledChanged;
        }

        private void OnEnabledChanged(IMyTerminalBlock tb)
        {
            var fb = tb as IMyFunctionalBlock;
            if (fb == null || !fb.Enabled || fb.CubeGrid == null || !IsGridLocked(fb.CubeGrid.EntityId))
                return;

            // Don't change the value inside its own change callback; do it right after.
            MyAPIGateway.Utilities.InvokeOnGameThread(() =>
            {
                if (fb.Closed || fb.CubeGrid == null || !fb.Enabled || !IsGridLocked(fb.CubeGrid.EntityId))
                    return;
                fb.Enabled = false;
                lock (_sync)
                    if (_disabledByUs.Add(fb.EntityId)) _stateDirty = true;
            });
        }

        // ---------- block / grid rules ----------

        public static string TypeName(MyCubeBlock block)
        {
            var t = block.BlockDefinition.Id.TypeId.ToString();
            return t.StartsWith(ObPrefix, StringComparison.Ordinal) ? t.Substring(ObPrefix.Length) : t;
        }

        public static bool IsLockableGun(MyCubeBlock block, GunLockConfig cfg)
        {
            if (block.BlockDefinition == null)
                return false;

            string type = TypeName(block);
            string sub = block.BlockDefinition.Id.SubtypeName ?? "";

            if (ProtectedTypes.Contains(type))
                return false;
            if (Matches(cfg.AllowedGuns, type, sub))
                return false;
            if (block is Sandbox.ModAPI.Ingame.IMyUserControllableGun) // fixed guns, rocket launchers, turrets (vanilla + most mods)
                return true;
            return Matches(cfg.ExtraWeapons, type, sub);
        }

        private static bool Matches(List<string> list, string type, string sub)
        {
            if (list == null || list.Count == 0) return false;
            string both = type + "/" + sub;
            foreach (var raw in list)
            {
                var entry = raw.Trim();
                if (entry.StartsWith(ObPrefix, StringComparison.OrdinalIgnoreCase))
                    entry = entry.Substring(ObPrefix.Length);
                if (string.Equals(entry, type, StringComparison.OrdinalIgnoreCase) ||
                    (sub.Length > 0 && string.Equals(entry, sub, StringComparison.OrdinalIgnoreCase)) ||
                    string.Equals(entry, both, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private static bool IsNpcGrid(MyCubeGrid grid)
        {
            var owners = grid.BigOwners;
            if (owners == null || owners.Count == 0)
                return false;
            foreach (var owner in owners)
                if (!MySession.Static.Players.IdentityIsNpc(owner))
                    return false;
            return true;
        }

        // ---------- messages ----------

        private static void Notify(MyCubeGrid grid, string template, double altitude, GunLockConfig cfg, HashSet<long> alreadyTold)
        {
            if (string.IsNullOrWhiteSpace(template))
                return;

            string msg = template
                .Replace("{grid}", string.IsNullOrEmpty(grid.DisplayName) ? "Your grid" : grid.DisplayName)
                .Replace("{limit}", cfg.AltitudeLimitMeters.ToString("0", CultureInfo.InvariantCulture))
                .Replace("{altitude}", double.IsNaN(altitude) ? "space" : altitude.ToString("0", CultureInfo.InvariantCulture) + " m");

            var players = new HashSet<long>();
            foreach (var block in grid.GetFatBlocks())
            {
                var controller = block as MyShipController;
                if (controller != null && controller.Pilot != null)
                {
                    long id = controller.Pilot.GetPlayerIdentityId();
                    if (id != 0) players.Add(id);
                }
            }
            if (grid.BigOwners != null)
                foreach (var owner in grid.BigOwners)
                    if (owner != 0) players.Add(owner);

            foreach (var id in players)
            {
                if (MySession.Static.Players.IdentityIsNpc(id) || !alreadyTold.Add(id))
                    continue;
                MyVisualScriptLogicProvider.SendChatMessage(msg, ChatAuthor, id, "Red");
            }
        }

        // ---------- remember which guns we switched off (survives restarts) ----------

        private void LoadState()
        {
            lock (_sync)
            {
                _disabledByUs.Clear();
                try
                {
                    if (File.Exists(_statePath))
                    {
                        foreach (var line in File.ReadAllLines(_statePath))
                        {
                            long id;
                            if (long.TryParse(line.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
                                _disabledByUs.Add(id);
                        }
                    }
                }
                catch (Exception e)
                {
                    Log.Warn(e, "Altitude Gun Lock: could not read " + _statePath);
                }
                _stateDirty = false;
            }
        }

        private void SaveState(bool force)
        {
            string[] lines;
            lock (_sync)
            {
                if (!_stateDirty && !force) return;
                lines = _disabledByUs.Select(id => id.ToString(CultureInfo.InvariantCulture)).ToArray();
                _stateDirty = false;
            }
            try
            {
                File.WriteAllLines(_statePath, lines);
            }
            catch (Exception e)
            {
                Log.Warn(e, "Altitude Gun Lock: could not write " + _statePath);
            }
        }
    }
}
