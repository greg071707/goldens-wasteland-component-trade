using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Newtonsoft.Json;
using NLog;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Game.ModAPI.Interfaces;
using VRage.ModAPI;
using VRageMath;

namespace GwCrashStop
{
    // When the grid a player is SEATED in crashes, the grid and everything attached to it stops dead.
    // On for every player by default; each player can turn it off for themselves with !crashstop off.
    public class CrashStopPlugin : GwBundles.Core.GwModule
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static CrashStopPlugin Instance { get; private set; }

        public CrashStopConfig Config = new CrashStopConfig();
        private CrashStopPlayers _players = new CrashStopPlayers();
        private readonly HashSet<ulong> _optedOut = new HashSet<ulong>();
        private string _cfgPath, _playersPath;
        private volatile bool _loaded;

        // Per grid with someone seated in it: last tick's velocity.
        private readonly Dictionary<long, Vector3> _lastVel = new Dictionary<long, Vector3>();
        private readonly Dictionary<long, Vector3> _nowVel = new Dictionary<long, Vector3>();
        // Grids that took collision damage since the last tick (filled from the damage handler).
        private readonly HashSet<long> _hitGrids = new HashSet<long>();
        private readonly object _hitLock = new object();
        // Grids being held still: grid id -> tick the hold ends. And grid id -> tick until a new stop is allowed.
        private readonly Dictionary<long, long> _holdUntil = new Dictionary<long, long>();
        private readonly Dictionary<long, long> _cooldownUntil = new Dictionary<long, long>();
        private long _tick;

        // Reused buffers.
        private readonly List<IMyPlayer> _online = new List<IMyPlayer>();
        private readonly Dictionary<long, GridRiders> _riders = new Dictionary<long, GridRiders>();
        private readonly List<IMyCubeGrid> _group = new List<IMyCubeGrid>();
        private readonly List<long> _done = new List<long>();

        // Stats for !crashstop status.
        public int StopsThisSession;
        public double LastCostMs;

        private class GridRiders
        {
            public IMyCubeGrid Grid;
            public readonly List<IMyPlayer> Pilots = new List<IMyPlayer>();
            public readonly List<IMyPlayer> Passengers = new List<IMyPlayer>();
            public IMyShipController PilotSeat;
        }

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwCrashStop.json");
            _playersPath = Path.Combine(StoragePath, "GwCrashStop-players.json");
            string err;
            if (!TryLoad(out err) && err != null) Log.Error("GwCrashStop: config could not be read (" + err + "). Using defaults.");
            SaveConfig(); // writes new settings into an older file too
            LoadPlayers();
            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSession;
            Log.Info("GwCrashStop loaded. Enabled=" + Config.Enabled + ", players opted out: " + _optedOut.Count + ".");
        }

        private void OnSession(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Loaded)
            {
                Reset();
                try
                {
                    // The game has no "unregister"; the handler checks _loaded, and the damage system is new each world load.
                    MyAPIGateway.Session.DamageSystem.RegisterBeforeDamageHandler(0, OnBeforeDamage);
                    Log.Info("GwCrashStop running (collision damage hook on).");
                }
                catch (Exception e)
                {
                    Log.Error(e, "GwCrashStop: could not hook damage; only the speed-drop check will run.");
                }
                _loaded = true;
            }
            else if (state == TorchSessionState.Unloading)
            {
                _loaded = false;
                Reset();
            }
        }

        private void Reset()
        {
            _lastVel.Clear(); _nowVel.Clear(); _holdUntil.Clear(); _cooldownUntil.Clear();
            lock (_hitLock) _hitGrids.Clear();
            StopsThisSession = 0;
        }

        // Runs inside the physics step: only note the grid, act in Update.
        private void OnBeforeDamage(object target, ref MyDamageInformation info)
        {
            if (!_loaded || !Config.Enabled || !Config.UseCollisionDamage) return;
            try
            {
                if (info.Type.String != "Deformation") return; // collisions
                var block = target as IMySlimBlock;
                if (block == null || block.CubeGrid == null) return;
                lock (_hitLock) _hitGrids.Add(block.CubeGrid.EntityId);
            }
            catch { /* never break damage */ }
        }

        public override void Update()
        {
            if (!_loaded) return;
            _tick++;
            if (!Config.Enabled) { if (_lastVel.Count > 0) Reset(); return; }
            var sw = Stopwatch.StartNew();
            try { Step(); }
            catch (Exception e) { Log.Error(e, "GwCrashStop update failed."); }
            LastCostMs = sw.Elapsed.TotalMilliseconds;
        }

        private void Step()
        {
            // 1. Keep held grids still.
            if (_holdUntil.Count > 0)
            {
                _done.Clear();
                foreach (var kv in _holdUntil)
                {
                    IMyEntity ent;
                    if (_tick > kv.Value || !MyAPIGateway.Entities.TryGetEntityById(kv.Key, out ent) || ent.MarkedForClose)
                    {
                        _done.Add(kv.Key);
                        continue;
                    }
                    Freeze((IMyCubeGrid)ent);
                }
                foreach (var id in _done)
                {
                    _holdUntil.Remove(id);
                    _cooldownUntil[id] = _tick + (long)(Config.CooldownSeconds * 60);
                }
            }

            // 2. Who is seated where.
            _riders.Clear();
            _online.Clear();
            if (MyAPIGateway.Players == null) return;
            GwBundles.Core.GwShared.GetPlayers(_online);
            foreach (var p in _online)
            {
                var ch = p.Character;
                if (ch == null || ch.IsDead) continue;
                var seat = ch.Parent as IMyShipController;
                if (seat == null || seat.CubeGrid == null) continue;
                // Use the group's main grid (biggest), so a seat on a rotor head still counts for the whole ship.
                var grid = MainGrid(seat.CubeGrid);
                if (grid == null || grid.IsStatic || grid.Physics == null) continue;
                GridRiders r;
                if (!_riders.TryGetValue(grid.EntityId, out r)) { r = new GridRiders { Grid = grid }; _riders[grid.EntityId] = r; }
                if (seat.CanControlShip) { r.Pilots.Add(p); if (r.PilotSeat == null) r.PilotSeat = seat; }
                else r.Passengers.Add(p);
            }

            // Collision hits since last tick, mapped to main grids.
            HashSet<long> hits = null;
            lock (_hitLock)
            {
                if (_hitGrids.Count > 0)
                {
                    hits = new HashSet<long>();
                    foreach (var id in _hitGrids)
                    {
                        IMyEntity ent;
                        if (MyAPIGateway.Entities.TryGetEntityById(id, out ent) && ent is IMyCubeGrid)
                        {
                            var m = MainGrid((IMyCubeGrid)ent);
                            if (m != null) hits.Add(m.EntityId);
                        }
                    }
                    _hitGrids.Clear();
                }
            }

            // 3. Check each occupied grid for a crash.
            _nowVel.Clear();
            foreach (var r in _riders.Values)
            {
                var g = r.Grid;
                Vector3 v = g.Physics.LinearVelocity;
                _nowVel[g.EntityId] = v;
                Vector3 prev;
                if (!_lastVel.TryGetValue(g.EntityId, out prev)) continue;
                if (_holdUntil.ContainsKey(g.EntityId)) continue;
                long cd;
                if (_cooldownUntil.TryGetValue(g.EntityId, out cd) && _tick < cd) continue;
                if (!Applies(r)) continue;
                if (!SizeOk(g)) continue;

                float before = prev.Length();
                if (before < Config.MinCrashSpeed) continue;
                float lost = before - v.Length();
                bool crash = lost >= Config.SpeedDropTrigger;
                if (!crash && hits != null && hits.Contains(g.EntityId) && lost >= Config.DamageSpeedDrop) crash = true;
                if (!crash) continue;

                StartStop(r, before);
            }
            _lastVel.Clear();
            foreach (var kv in _nowVel) _lastVel[kv.Key] = kv.Value;

            // Forget old cooldowns now and then.
            if (_tick % 600 == 0 && _cooldownUntil.Count > 0)
            {
                _done.Clear();
                foreach (var kv in _cooldownUntil) if (_tick >= kv.Value) _done.Add(kv.Key);
                foreach (var id in _done) _cooldownUntil.Remove(id);
            }
        }

        // The pilot decides. With no pilot seated, any passenger who has it on decides.
        private bool Applies(GridRiders r)
        {
            var list = r.Pilots.Count > 0 ? r.Pilots : r.Passengers;
            foreach (var p in list) if (IsOnFor(p.SteamUserId)) return true;
            return false;
        }

        private bool SizeOk(IMyCubeGrid g)
        {
            if (g.GridSizeEnum == MyCubeSize.Large && !Config.LargeGrids) return false;
            if (g.GridSizeEnum == MyCubeSize.Small && !Config.SmallGrids) return false;
            if (Config.MinBlocks > 0)
            {
                var mg = g as MyCubeGrid;
                if (mg != null && mg.BlocksCount <= Config.MinBlocks) return false;
            }
            return true;
        }

        private void StartStop(GridRiders r, float speed)
        {
            var g = r.Grid;
            _holdUntil[g.EntityId] = _tick + Math.Max(1, (long)(Config.HoldSeconds * 60));
            StopsThisSession++;
            Freeze(g);

            _group.Clear();
            MyAPIGateway.GridGroups.GetGroup(g, GridLinkTypeEnum.Physical, _group);
            if (_group.Count == 0) _group.Add(g);
            foreach (var grid in _group)
            {
                var mg = grid as MyCubeGrid;
                if (mg == null) continue;
                foreach (var b in mg.GetFatBlocks())
                {
                    try
                    {
                        if (Config.ClearThrustOverride)
                        {
                            var t = b as IMyThrust;
                            if (t != null && t.ThrustOverridePercentage > 0) t.ThrustOverridePercentage = 0;
                        }
                        if (Config.ClearGyroOverride)
                        {
                            var gy = b as IMyGyro;
                            if (gy != null && gy.GyroOverride) gy.GyroOverride = false;
                        }
                    }
                    catch { }
                }
            }

            if (Config.TurnOnDampeners)
            {
                try
                {
                    var ctl = r.PilotSeat as VRage.Game.ModAPI.Interfaces.IMyControllableEntity;
                    if (ctl != null && !ctl.EnabledDamping) ctl.SwitchDamping();
                }
                catch (Exception e) { Log.Debug(e, "GwCrashStop: could not switch dampeners on."); }
            }

            Log.Info("GwCrashStop: stopped '" + g.DisplayName + "' after a crash at " + speed.ToString("0") + " m/s (" + Names(r) + ").");
            if (Config.TellPlayer)
            {
                foreach (var p in r.Pilots) Tell(p);
                foreach (var p in r.Passengers) Tell(p);
            }
        }

        private void Tell(IMyPlayer p)
        {
            try
            {
                string msg = IsOnFor(p.SteamUserId)
                    ? "Crash! Your ship was stopped. Turn this off with !crashstop off"
                    : "Crash! The pilot's crash stop stopped this ship.";
                MyVisualScriptLogicProvider.SendChatMessage(msg, "CrashStop", p.IdentityId, "Yellow");
            }
            catch { }
        }

        private static string Names(GridRiders r)
        {
            var n = new List<string>();
            foreach (var p in r.Pilots) n.Add(p.DisplayName);
            foreach (var p in r.Passengers) n.Add(p.DisplayName);
            return string.Join(", ", n);
        }

        // Zero the speed and spin of the grid and everything physically attached to it.
        private void Freeze(IMyCubeGrid g)
        {
            _group.Clear();
            MyAPIGateway.GridGroups.GetGroup(g, GridLinkTypeEnum.Physical, _group);
            if (_group.Count == 0) _group.Add(g);
            foreach (var grid in _group)
            {
                if (grid.MarkedForClose || grid.IsStatic || grid.Physics == null || !grid.Physics.Enabled) continue;
                grid.Physics.LinearVelocity = Vector3.Zero;
                grid.Physics.AngularVelocity = Vector3.Zero;
            }
        }

        private IMyCubeGrid MainGrid(IMyCubeGrid g)
        {
            _group.Clear();
            try { MyAPIGateway.GridGroups.GetGroup(g, GridLinkTypeEnum.Physical, _group); } catch { }
            IMyCubeGrid best = g;
            int bestCount = -1;
            foreach (var x in _group)
            {
                var mg = x as MyCubeGrid;
                int c = mg != null ? mg.BlocksCount : 0;
                // Biggest grid wins; ties go to the lower id so the choice is stable.
                if (c > bestCount || (c == bestCount && x.EntityId < best.EntityId)) { best = x; bestCount = c; }
            }
            return best;
        }

        // ---- Player choice ----
        public bool IsOnFor(ulong steamId) { return !_optedOut.Contains(steamId); }

        public void SetFor(ulong steamId, bool on)
        {
            if (on) _optedOut.Remove(steamId); else _optedOut.Add(steamId);
            _players.OptedOut = new List<ulong>(_optedOut);
            SavePlayers();
        }

        public int OptedOutCount { get { return _optedOut.Count; } }
        public int HoldingCount { get { return _holdUntil.Count; } }
        public int WatchedCount { get { return _lastVel.Count; } }

        // ---- Files ----
        public bool TryLoad(out string error)
        {
            error = null;
            if (!File.Exists(_cfgPath)) return false;
            try
            {
                var c = JsonConvert.DeserializeObject<CrashStopConfig>(File.ReadAllText(_cfgPath));
                if (c == null) { error = "empty file"; return false; }
                Config = c;
                return true;
            }
            catch (Exception e) { error = e.Message; return false; }
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwCrashStop could not save its config."); }
        }

        private void LoadPlayers()
        {
            try
            {
                if (File.Exists(_playersPath))
                {
                    var p = JsonConvert.DeserializeObject<CrashStopPlayers>(File.ReadAllText(_playersPath));
                    if (p != null && p.OptedOut != null) _players = p;
                }
            }
            catch (Exception e) { Log.Warn(e, "GwCrashStop: players file unreadable; everyone starts with it ON."); }
            _optedOut.Clear();
            foreach (var id in _players.OptedOut) _optedOut.Add(id);
        }

        private void SavePlayers()
        {
            try { File.WriteAllText(_playersPath, JsonConvert.SerializeObject(_players, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwCrashStop could not save the players file."); }
        }
    }
}
