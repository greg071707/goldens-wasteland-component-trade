// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;

namespace GwWheelStow
{
    // GW Wheel Stow: takes the wheels off parked vehicles that nobody is near, so the hundreds of one-block
    // wheel grids are not simulated or saved, and puts them back exactly as they were when a player comes near.
    //
    // How a vehicle is kept safe:
    //  - Before a wheel comes off, every grid of the vehicle that is not already a station is turned into one,
    //    in place. A station cannot fall, slide or sink. Only vehicles that are completely still, owned by a
    //    player and standing on the ground or a station (never on another moving grid) are touched.
    //  - A vehicle the Concealment plugin hides is never changed while hidden. It is shown through Concealment
    //    (with any hidden station next to it), after the planet has built its collision under it, then held and
    //    stowed in that same tick; Concealment hides it again on its next pass (see ConcealmentBridge).
    //  - Wheels go back on while the vehicle is still a station, a few per tick, nearest vehicles first. Each is
    //    checked: attached, physically linked, in the right place. Then the ground under every wheel that stood
    //    on ground must be there again (planets only build collision around moving things). Only then does the
    //    vehicle become a ship again. Anything that fails leaves the vehicle held as a station and is retried.
    //  - The list of stowed wheels is saved inside the world save itself, so every save and backup carries its
    //    own list, plus copies in the world folder and Instance folder.
    public partial class WheelStowPlugin : GwBundles.Core.GwModule
    {
        public static WheelStowPlugin Instance;
        private static readonly Logger Log = LogManager.GetLogger("GwWheelStow");

        public StowConfig Config;
        private string _configPath, _instanceDir;
        private readonly ConcealmentBridge _conceal = new ConcealmentBridge();

        // Live state.
        private readonly Dictionary<long, StowRecord> _records = new Dictionary<long, StowRecord>();   // by suspension id
        private readonly List<StowRecord> _orphans = new List<StowRecord>();                           // vehicle disappeared
        private readonly Dictionary<long, HeldGrid> _held = new Dictionary<long, HeldGrid>();          // by grid id
        private readonly List<HeldGrid> _heldOrphans = new List<HeldGrid>();
        private long _nextBatch = 1;
        private readonly HashSet<long> _manual = new HashSet<long>();   // suspensions stowed with !wheels stowhere

        private bool _ready, _failedStart, _dirty, _startupPass;
        private long _tick;
        private long _lastInstanceWrite;
        private Task _writeTask;
        private string _world = "";
        private readonly ConcurrentQueue<Action> _gameThread = new ConcurrentQueue<Action>();
        private readonly ConcurrentQueue<long> _newGrids = new ConcurrentQueue<long>();
        private double _stowDistance, _restoreDistance;
        private long _nextDistanceCheck;
        private int _errors;
        private long _errorWindowStart;

        // Positions that count like players (for other plugins and the test server). Called on the game thread.
        public static Func<List<Vector3D>> ExtraWatchers;

        public StowStats Stats = new StowStats();

        public class StowStats
        {
            public int WheelsStowed, WheelsRestored, VehiclesStowed, VehiclesReleased, AttachFailures, Obstructed, GroundWaits;
            public int MaxWheelsInOneTick, MaxWheelsInOneSecond, MaxStowWheelsInOneTick, MaxStowWheelsInOneSecond;
            public int WheelsThisTick, StowWheelsThisTick;
            public readonly Queue<long> RecentPlacements = new Queue<long>();   // tick of every wheel placed in the last second
            public long LastLaunchWarningTick = -1;
            public int LaunchWarnings;
            public int HiddenShown, HiddenSkipped;      // hidden vehicles shown through Concealment to work on / left alone
            public int UncheckedRemoved;                // wheels taken off again because their job ended before they were checked
        }

        // ---------------------------------------------------------------- public API

        // True while this plugin holds the grid as a station because its wheels are stowed (or are being put
        // back). Other plugins (offline protection) should not treat such a grid as a base. Game thread only.
        public static bool IsHeld(long gridId)
        {
            var p = Instance;
            return p != null && p._held.ContainsKey(gridId);
        }

        // True if this suspension's wheel is stowed. Game thread only.
        public static bool IsStowed(long suspensionId)
        {
            var p = Instance;
            return p != null && p._records.ContainsKey(suspensionId);
        }

        public int StowedCount { get { return _records.Count; } }
        public int HeldCount { get { return _held.Count; } }
        public int OrphanCount { get { return _orphans.Count; } }
        public int JobCount { get { return _jobs.Count; } }
        public double EffectiveStowDistance { get { return _stowDistance; } }
        public double EffectiveRestoreDistance { get { return _restoreDistance; } }
        public ConcealmentBridge Concealment { get { return _conceal; } }
        public bool Ready { get { return _ready; } }
        public string LoadedFrom { get; private set; }
        public IEnumerable<StowRecord> Records { get { return _records.Values; } }
        public IEnumerable<StowRecord> Orphans { get { return _orphans; } }
        public IEnumerable<HeldGrid> Held { get { return _held.Values; } }

        // Runs an action on the game thread at the start of the next tick (commands use this).
        public void OnGameThread(Action a) { _gameThread.Enqueue(a); }

        // Reads Concealment's settings again now (this also happens every 5 minutes). Game thread.
        public void RefreshConcealment()
        {
            _conceal.Find(Torch);
            UpdateDistances(true);
        }

        // ---------------------------------------------------------------- lifecycle

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _instanceDir = Path.Combine(StoragePath, "GwWheelStow");
            _configPath = Path.Combine(_instanceDir, "config.json");
            Config = StowConfig.Load(_configPath);
            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwWheelStow " + typeof(WheelStowPlugin).Assembly.GetName().Version + " loaded. Auto stow is " + (Config.AutoStow ? "ON" : "OFF") + ". Commands: !wheels");
        }

        public void SaveConfig() { Config.Save(_configPath); }

        private void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state != TorchSessionState.Unloading) return;
            try
            {
                if (MySession.Static != null) MySession.Static.OnSavingCheckpoint -= OnWorldSaving;
                MyEntities.OnEntityAdd -= OnEntityAdd;
                if (_ready)
                {
                    WaitForWrite();
                    StowStore.WriteFile(_instanceDir, StowStore.ToJson(Snapshot()));
                }
            }
            catch (Exception e) { Log.Error(e, "GwWheelStow: unload failed"); }
            _ready = false;
            _failedStart = false;
            _records.Clear(); _orphans.Clear(); _held.Clear(); _heldOrphans.Clear(); _manual.Clear();
            _jobs.Clear(); _stowCandidates.Clear(); _follow.Clear(); _monitors.Clear();
            _stowQueue.Clear(); _stowQueued.Clear(); _placing.Clear(); _heldRetry.Clear();
            _recentStows.Clear(); _recentStowCount = 0; _stowBackoff.Clear(); _recentReveals.Clear(); _revealWanted.Clear();
            _tick = 0; _nextDistanceCheck = 0; _lastReleaseTick = -100000; _lastInstanceWrite = 0; _errors = 0; _errorWindowStart = 0;
            Stats = new StowStats();
            Action ignored; while (_gameThread.TryDequeue(out ignored)) { }
            long ig; while (_newGrids.TryDequeue(out ig)) { }
        }

        private string WorldDir()
        {
            var p = MySession.Static?.CurrentPath;
            return string.IsNullOrEmpty(p) ? null : Path.Combine(p, "GwWheelStow");
        }

        private void Start()
        {
            _world = MySession.Static.Name ?? "";
            _conceal.Find(Torch);
            UpdateDistances(true);

            // The copy inside the save: read it, then take it out of the live world variables so it is not sent
            // to every player who joins. It is put back into each save while the world saves (OnWorldSaving).
            StowState inSave = null;
            string text;
            bool hadVariable = MyAPIGateway.Utilities.GetVariable<string>(StowStore.VariableName, out text);
            try
            {
                if (hadVariable)
                {
                    inSave = StowStore.FromJson(text, "the world save");
                    MyAPIGateway.Utilities.RemoveVariable(StowStore.VariableName);
                }
                var worldDir = WorldDir();
                var inWorld = worldDir != null ? StowStore.ReadFile(worldDir) : null;
                var inInstance = StowStore.ReadFile(_instanceDir);
                string source;
                var state = StowStore.Pick(inSave, inWorld, inInstance, _world, out source);
                LoadedFrom = source;
                Load(state);
                Reconcile(true);
                MySession.Static.OnSavingCheckpoint += OnWorldSaving;
                MyEntities.OnEntityAdd += OnEntityAdd;
            }
            catch (Exception)
            {
                // Put the list back exactly as it was, so the next save still carries it.
                if (hadVariable) MyAPIGateway.Utilities.SetVariable<string>(StowStore.VariableName, text);
                MySession.Static.OnSavingCheckpoint -= OnWorldSaving;
                MyEntities.OnEntityAdd -= OnEntityAdd;
                throw;
            }
            var source2 = LoadedFrom;
            Log.Info("GwWheelStow ready (list from " + source2 + "): " + _records.Count + " wheels stowed, " + _held.Count + " grids held as stations, " +
                     _orphans.Count + " waiting for their vehicle. Stow beyond " + _stowDistance + " m, back on within " + _restoreDistance + " m." +
                     (_conceal.Found ? " Concealment found (" + _conceal.ConcealDistance + " m); hidden vehicles " +
                                       (_conceal.CanReveal ? (Config.StowConcealed ? "are stowed too (shown through Concealment, at most " + Config.MaxRevealsPerSecond + " a second)." : "are left alone (StowConcealed is off).")
                                                           : "are left alone (its list could not be read).") : ""));
            if (!Config.AutoStow && _records.Count > 0)
                Log.Info("GwWheelStow: auto stow is off, so all " + _records.Count + " stowed wheels will be put back now, a few at a time.");
            _startupPass = Config.AutoStow && Config.StowOnStartup;
        }

        private void Load(StowState state)
        {
            _records.Clear(); _orphans.Clear(); _held.Clear(); _heldOrphans.Clear();
            _nextBatch = Math.Max(1, state.NextBatch);
            foreach (var r in state.Wheels)
            {
                if (!string.IsNullOrEmpty(r.OrphanUtc)) _orphans.Add(r);
                else _records[r.SuspensionId] = r;
            }
            foreach (var h in state.Held)
            {
                if (!string.IsNullOrEmpty(h.OrphanUtc)) _heldOrphans.Add(h);
                else _held[h.GridId] = h;
            }
        }

        // Keeps the effective distances inside Concealment's, so nothing is touched while Concealment hides it.
        private void UpdateDistances(bool log)
        {
            double restore = Math.Max(50, Config.RestoreDistance);
            double stow = Math.Max(restore + 100, Config.StowDistance);
            if (_conceal.Found && _conceal.ConcealDistance > 0)
            {
                double cd = _conceal.ConcealDistance;
                restore = Math.Min(restore, cd - 300);
                stow = Math.Min(stow, cd - 100);
                if (stow < restore + 100) stow = restore + 100;
                if (restore < 50)
                {
                    restore = 50; stow = 150;
                    if (log) Log.Warn("GwWheelStow: Concealment's distance (" + cd + " m) is too small to work inside; auto stow stays off.");
                    Config.AutoStow = false;
                }
            }
            if (log && (Math.Abs(restore - Config.RestoreDistance) > 0.5 || Math.Abs(stow - Config.StowDistance) > 0.5))
                Log.Info("GwWheelStow: using stow distance " + stow + " m and restore distance " + restore + " m (kept inside Concealment's " + _conceal.ConcealDistance + " m).");
            _stowDistance = stow;
            _restoreDistance = restore;
        }

        // ---------------------------------------------------------------- saving

        private StowState Snapshot()
        {
            return new StowState
            {
                NextBatch = _nextBatch,
                SavedUtc = DateTime.UtcNow.ToString("o"),
                World = _world,
                Wheels = _records.Values.Concat(_orphans).ToList(),
                Held = _held.Values.Concat(_heldOrphans).ToList()
            };
        }

        // Called by the game while it builds a save (game thread). Also called when a player joins (to send them
        // the world); then the list is left out, it is only for the server.
        private void OnWorldSaving(MyObjectBuilder_Checkpoint checkpoint)
        {
            try
            {
                if (!_ready || checkpoint == null || MySession.Static == null || !MySession.Static.IsSaveInProgress) return;
                var json = StowStore.ToJson(Snapshot());
                // The checkpoint shares the live variable dictionary; give it its own copy with the list added,
                // so the live one (sent to joining players) never holds it.
                var old = checkpoint.ScriptManagerData;
                var copy = new MyObjectBuilder_ScriptManager();
                if (old != null && old.variables != null && old.variables.Dictionary != null)
                    foreach (var kv in old.variables.Dictionary) copy.variables.Dictionary[kv.Key] = kv.Value;
                copy.variables.Dictionary[StowStore.VariableName] = json;
                checkpoint.ScriptManagerData = copy;

                var dir = WorldDir();
                WriteInBackground(json, dir, true);
            }
            catch (Exception e) { Log.Error(e, "GwWheelStow: adding the stowed wheel list to the save failed"); }
        }

        private void WriteInstanceIfDirty(bool force)
        {
            if (!_dirty && !force) return;
            if (!force && _tick - _lastInstanceWrite < 30 * 60) return;
            if (_writeTask != null && !_writeTask.IsCompleted) return;
            _dirty = false;
            _lastInstanceWrite = _tick;
            WriteInBackground(StowStore.ToJson(Snapshot()), null, true);
        }

        private void WriteInBackground(string json, string worldDir, bool instance)
        {
            var prev = _writeTask;
            var inst = _instanceDir;
            _writeTask = Task.Run(() =>
            {
                try { if (prev != null) prev.Wait(); } catch (Exception) { }
                try
                {
                    if (worldDir != null) StowStore.WriteFile(worldDir, json);
                    if (instance) StowStore.WriteFile(inst, json);
                }
                catch (Exception e) { Log.Error(e, "GwWheelStow: writing the stowed wheel list failed"); }
            });
        }

        private void WaitForWrite()
        {
            try { if (_writeTask != null) _writeTask.Wait(10000); } catch (Exception) { }
        }

        private void MarkDirty() { _dirty = true; }

        // ---------------------------------------------------------------- game loop

        public override void Update()
        {
            if (Config == null || !Config.Enabled || _failedStart || MySession.Static == null || !MySession.Static.Ready) return;
            if (!_ready)
            {
                try { Start(); _ready = true; }
                catch (Exception e) { Log.Error(e, "GwWheelStow: start-up failed; the plugin stays idle."); _failedStart = true; return; }
            }
            _tick++;
            Stats.WheelsThisTick = 0;
            Stats.StowWheelsThisTick = 0;
            while (Stats.RecentPlacements.Count > 0 && Stats.RecentPlacements.Peek() <= _tick - 60) Stats.RecentPlacements.Dequeue();
            PruneStowWindow();
            PruneRevealWindow();

            Action a;
            int n = 0;
            while (n++ < 20 && _gameThread.TryDequeue(out a))
            {
                try { a(); } catch (Exception e) { Error(e, "a command failed"); }
            }

            // Each step is guarded on its own, so a problem in one (say stowing) never stops another (putting back).
            if (_tick >= _nextDistanceCheck)
            {
                _nextDistanceCheck = _tick + 5 * 60 * 60;
                if (_tick > 1) Guard(() => { _conceal.Find(Torch); UpdateDistances(false); }, "checking Concealment");
            }
            if (_tick % 10 == 0) Guard(Watchdog, "the watchdog");
            if (_tick % 120 == 0) { Guard(FollowFlags, "flag follow"); Guard(MatchOrphans, "orphan matching"); }
            if (_tick % 600 == 0) Guard(ExpireOrphans, "orphan expiry");
            if (_tick % Ticks(Config.RestoreScanSeconds) == 0) Guard(ScanForRestore, "scanning for vehicles to put back");
            Guard(RunJobs, "putting wheels back");
            Guard(RunMonitors, "watching released vehicles");
            // The start-up pass waits 10 s so the planet has built its collision around parked vehicles
            // (each needs at least one wheel on the ground to be stowed).
            if (_startupPass) { if (_tick >= 600) { _startupPass = false; if (Config.AutoStow) Guard(() => ScanForStow(true), "the start-up pass"); } }
            else if (Config.AutoStow && _tick % Ticks(Config.StowScanSeconds) == 0) Guard(() => ScanForStow(false), "scanning for parked vehicles");
            Guard(RunStowQueue, "stowing");
            Guard(() => WriteInstanceIfDirty(false), "writing the list");
        }

        private void Guard(Action a, string what)
        {
            try { a(); } catch (Exception e) { Error(e, what + " failed"); }
        }

        private static long Ticks(double seconds) { return Math.Max(1, (long)(seconds * 60)); }

        // Logs an error, at most 10 a minute so a repeating problem cannot flood the log.
        private void Error(Exception e, string what)
        {
            if (_tick - _errorWindowStart > 3600) { _errorWindowStart = _tick; _errors = 0; }
            if (++_errors <= 10) Log.Error(e, "GwWheelStow: " + what);
            else if (_errors == 11) Log.Error("GwWheelStow: more errors this minute are not logged.");
        }

        private void OnEntityAdd(VRage.Game.Entity.MyEntity e)
        {
            if (e is MyCubeGrid && (_orphans.Count > 0 || _heldOrphans.Count > 0)) _newGrids.Enqueue(e.EntityId);
        }

        // ---------------------------------------------------------------- players

        // Where the players are: their characters and whatever they control (cockpit, remote control, turret).
        private List<Vector3D> Watchers()
        {
            var pos = new List<Vector3D>();
            var list = new List<IMyPlayer>();
            GwBundles.Core.GwShared.GetPlayers(list, p => p != null && !p.IsBot && p.SteamUserId != 0);
            foreach (var p in list)
            {
                try
                {
                    var c = p.Character;
                    if (c != null && !c.Closed && !c.IsDead) pos.Add(c.GetPosition());
                    var ce = p.Controller?.ControlledEntity?.Entity;
                    if (ce != null && !ce.Closed && ce != c) pos.Add(ce.GetPosition());
                }
                catch (Exception) { }
            }
            var extra = ExtraWatchers;
            if (extra != null)
            {
                try { var more = extra(); if (more != null) pos.AddRange(more); } catch (Exception) { }
            }
            return pos;
        }

        private static double Nearest(BoundingBoxD box, List<Vector3D> watchers)
        {
            double best = double.MaxValue;
            foreach (var p in watchers) best = Math.Min(best, Geometry.DistanceTo(box, p));
            return best;
        }

        public static List<MyCubeGrid> GroupOf(MyCubeGrid grid)
        {
            var g = MyCubeGridGroups.Static.Physical.GetGroup(grid);
            if (g == null) return new List<MyCubeGrid> { grid };
            return g.Nodes.Select(n => n.NodeData).Where(x => x != null && !x.Closed && !x.MarkedForClose).ToList();
        }

        private static BoundingBoxD Box(List<MyCubeGrid> grids)
        {
            var box = BoundingBoxD.CreateInvalid();
            foreach (var g in grids) box.Include(g.PositionComp.WorldAABB);
            return box;
        }
    }
}
