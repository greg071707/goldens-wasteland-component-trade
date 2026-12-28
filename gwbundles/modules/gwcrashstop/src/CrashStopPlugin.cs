// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using NLog;
using Sandbox.ModAPI;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace GwCrashStop
{
    // If your game crashes or you disconnect while sitting in a grid, that grid stops dead,
    // the same as an admin pressing Stop in the entity list. Nothing else is changed.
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
        private long _tick;

        private class Seated { public long GridId; public string GridName; public string PlayerName; }

        // Online players who are sitting in a grid right now (as of the last check): steam id -> where.
        private Dictionary<ulong, Seated> _seated = new Dictionary<ulong, Seated>();
        private Dictionary<ulong, Seated> _seatedNow = new Dictionary<ulong, Seated>();
        private readonly HashSet<ulong> _onlineNow = new HashSet<ulong>();
        // Grids flown by someone online right now (main grid of the group).
        private readonly HashSet<long> _flownNow = new HashSet<long>();
        // Grids being held still: grid id -> tick the hold ends.
        private readonly Dictionary<long, long> _holdUntil = new Dictionary<long, long>();

        private readonly List<IMyPlayer> _online = new List<IMyPlayer>();
        private readonly List<IMyCubeGrid> _group = new List<IMyCubeGrid>();
        private readonly List<long> _done = new List<long>();

        public int StopsThisSession;
        public string LastStop = "none yet";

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
            if (state == TorchSessionState.Loaded) { Reset(); _loaded = true; Log.Info("GwCrashStop running."); }
            else if (state == TorchSessionState.Unloading) { _loaded = false; Reset(); }
        }

        private void Reset()
        {
            _seated.Clear(); _seatedNow.Clear(); _holdUntil.Clear();
            StopsThisSession = 0;
        }

        public override void Update()
        {
            if (!_loaded) return;
            _tick++;
            try
            {
                if (_holdUntil.Count > 0) Hold();
                if (_tick % Math.Max(1, Config.CheckEveryTicks) == 0) Check();
            }
            catch (Exception e) { Log.Error(e, "GwCrashStop update failed."); }
        }

        private void Hold()
        {
            _done.Clear();
            foreach (var kv in _holdUntil)
            {
                IMyEntity ent;
                if (_tick > kv.Value || !MyAPIGateway.Entities.TryGetEntityById(kv.Key, out ent) || ent.MarkedForClose || !(ent is IMyCubeGrid))
                {
                    _done.Add(kv.Key);
                    continue;
                }
                StopGroup((IMyCubeGrid)ent);
            }
            foreach (var id in _done) _holdUntil.Remove(id);
        }

        private void Check()
        {
            if (MyAPIGateway.Players == null) return;
            _online.Clear();
            GwBundles.Core.GwShared.GetPlayers(_online);
            _onlineNow.Clear();
            _seatedNow.Clear();
            _flownNow.Clear();
            foreach (var p in _online)
            {
                _onlineNow.Add(p.SteamUserId);
                var ch = p.Character;
                if (ch == null || ch.IsDead) continue;
                var seat = ch.Parent as IMyShipController;
                if (seat == null || seat.CubeGrid == null) continue;
                var grid = MainGrid(seat.CubeGrid);
                if (grid == null) continue;
                _seatedNow[p.SteamUserId] = new Seated { GridId = grid.EntityId, GridName = grid.DisplayName, PlayerName = p.DisplayName };
                if (seat.CanControlShip) _flownNow.Add(grid.EntityId);
            }

            // Anyone who was seated at the last check and is no longer online just disconnected.
            if (Config.Enabled)
            {
                foreach (var kv in _seated)
                {
                    if (_onlineNow.Contains(kv.Key)) continue;
                    OnSeatedDisconnect(kv.Key, kv.Value);
                }
            }

            var t = _seated; _seated = _seatedNow; _seatedNow = t;
        }

        private void OnSeatedDisconnect(ulong steamId, Seated s)
        {
            if (!IsOnFor(steamId)) { Log.Info("GwCrashStop: " + s.PlayerName + " disconnected in '" + s.GridName + "' but has crash stop off."); return; }
            if (Config.SkipIfSomeoneElseFlying && _flownNow.Contains(s.GridId))
            {
                Log.Info("GwCrashStop: " + s.PlayerName + " disconnected in '" + s.GridName + "'; someone else is still flying it, not stopped.");
                return;
            }
            IMyEntity ent;
            if (!MyAPIGateway.Entities.TryGetEntityById(s.GridId, out ent) || ent.MarkedForClose || !(ent is IMyCubeGrid)) return;
            var grid = (IMyCubeGrid)ent;
            StopGroup(grid);
            if (Config.HoldSeconds > 0) _holdUntil[grid.EntityId] = _tick + (long)(Config.HoldSeconds * 60);
            StopsThisSession++;
            LastStop = s.GridName + " (" + s.PlayerName + ") at " + DateTime.Now.ToString("HH:mm:ss");
            Log.Info("GwCrashStop: " + s.PlayerName + " disconnected while seated; stopped '" + s.GridName + "'.");
        }

        // Same as the entity list Stop button: zero speed and spin of the grid and everything physically attached.
        private void StopGroup(IMyCubeGrid g)
        {
            _group.Clear();
            try { MyAPIGateway.GridGroups.GetGroup(g, GridLinkTypeEnum.Physical, _group); } catch { }
            if (_group.Count == 0) _group.Add(g);
            foreach (var grid in _group)
            {
                if (grid.MarkedForClose || grid.IsStatic || grid.Physics == null) continue;
                grid.Physics.LinearVelocity = Vector3.Zero;
                grid.Physics.AngularVelocity = Vector3.Zero;
            }
        }

        // Biggest grid of the physical group, so a seat on a rotor head or docked ship counts for the whole thing.
        private IMyCubeGrid MainGrid(IMyCubeGrid g)
        {
            _group.Clear();
            try { MyAPIGateway.GridGroups.GetGroup(g, GridLinkTypeEnum.Physical, _group); } catch { }
            IMyCubeGrid best = g;
            int bestCount = -1;
            foreach (var x in _group)
            {
                var mg = x as Sandbox.Game.Entities.MyCubeGrid;
                int c = mg != null ? mg.BlocksCount : 0;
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
        public int SeatedCount { get { return _seated.Count; } }
        public int HoldingCount { get { return _holdUntil.Count; } }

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
