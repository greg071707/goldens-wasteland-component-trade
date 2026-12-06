using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Torch;
using Torch.API;
using Torch.API.Managers;
using Torch.API.Session;
using Torch.Session;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace GwWheelStow
{
    // GW Wheel Stow: takes the wheels off parked vehicles that nobody is near, so the ~800 one-block wheel
    // grids are not simulated or saved, and puts them back (exactly as they were) when a player comes near.
    //
    // Safety:
    //  - Before any wheel comes off, every moving part of the vehicle (all its grids that are not already
    //    stations) is turned into a station, in place, with speed zero. A station cannot fall or sink, so the
    //    vehicle stays exactly where it was parked, wheels or not.
    //  - Wheels go back on while the vehicle is still a station, at the same spot relative to their
    //    suspension, and are attached and checked. Only when every wheel is back on and attached is the
    //    vehicle turned back into a ship. If a wheel cannot go back, the vehicle stays a station (safe) and
    //    the plugin tries again later; it is never dropped without wheels.
    //  - The stowed wheels are saved with the world (and in the instance folder), so a restart keeps them.
    public class WheelStowPlugin : TorchPluginBase
    {
        public static WheelStowPlugin Instance;
        private static readonly Logger Log = LogManager.GetLogger("GwWheelStow");

        public StowConfig Config;
        private string _configPath, _instanceDir;
        private readonly ConcealmentBridge _conceal = new ConcealmentBridge();

        private StowState _state = new StowState();
        private readonly Dictionary<long, StowRecord> _bySuspension = new Dictionary<long, StowRecord>();
        private readonly HashSet<long> _madeStatic = new HashSet<long>();

        private bool _ready, _dirty, _forceStartupPass;
        private long _tick;
        private DateTime _lastWrite = DateTime.MinValue;
        private readonly Dictionary<long, DateTime> _farSince = new Dictionary<long, DateTime>();

        private readonly Queue<long> _stowQueue = new Queue<long>();      // a grid id from each group to stow
        private readonly Queue<long> _restoreQueue = new Queue<long>();   // a grid id from each group to restore
        private readonly HashSet<long> _queued = new HashSet<long>();
        private readonly List<PendingCheck> _pending = new List<PendingCheck>();
        private readonly HashSet<long> _hold = new HashSet<long>();   // suspensions stowed by an admin command: not put back automatically

        public int StowedCount { get { return _bySuspension.Count; } }
        public int StaticCount { get { return _madeStatic.Count; } }
        public int FailedCount { get { return _bySuspension.Values.Count(r => r.Fails > 0); } }
        public ConcealmentBridge Concealment { get { return _conceal; } }

        private class PendingCheck
        {
            public long DueTick;
            public long AnyGridId;
            public List<KeyValuePair<StowRecord, long>> Placed = new List<KeyValuePair<StowRecord, long>>(); // record, new wheel grid id
            public bool Retried;
        }

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _instanceDir = Path.Combine(StoragePath, "GwWheelStow");
            _configPath = Path.Combine(_instanceDir, "config.json");
            Config = StowConfig.Load(_configPath);
            var sessions = torch.Managers.GetManager<TorchSessionManager>();
            if (sessions != null) sessions.SessionStateChanged += OnSessionState;
            Log.Info("GwWheelStow loaded. Auto stow is " + (Config.AutoStow ? "ON" : "OFF") + ". Commands: !wheels");
        }

        public void SaveConfig() { Config.Save(_configPath); }

        private void OnSessionState(ITorchSession session, TorchSessionState state)
        {
            if (state == TorchSessionState.Unloading)
            {
                try
                {
                    if (MySession.Static != null) MySession.Static.OnSavingCheckpoint -= OnWorldSaving;
                    if (_ready) WriteInstance();
                }
                catch (Exception e) { Log.Error(e, "GwWheelStow: unload failed"); }
                _ready = false;
            }
        }

        private string WorldDir()
        {
            var p = MySession.Static?.CurrentPath;
            return string.IsNullOrEmpty(p) ? null : Path.Combine(p, "GwWheelStow");
        }

        // ---------------------------------------------------------------- start-up

        private void Start()
        {
            _conceal.Find(Torch);
            if (_conceal.Found && _conceal.ConcealDistance > 0 && Config.StowDistance >= _conceal.ConcealDistance)
                Log.Warn("GwWheelStow: StowDistance (" + Config.StowDistance + ") is not below Concealment's distance (" + _conceal.ConcealDistance + "). Vehicles will mostly be caught through StowConcealed.");
            if (Config.RestoreDistance > Config.StowDistance)
                Log.Warn("GwWheelStow: RestoreDistance is larger than StowDistance; wheels would come off and on again. Using StowDistance for both.");

            var world = WorldDir() != null ? StowStore.Read(WorldDir()) : null;
            var inst = StowStore.Read(_instanceDir);
            _state = StowStore.Merge(world, inst);
            Reconcile();
            MySession.Static.OnSavingCheckpoint += OnWorldSaving;
            Log.Info("GwWheelStow ready: " + _bySuspension.Count + " wheels stowed on " + _madeStatic.Count + " grids held as stations.");
            _forceStartupPass = Config.AutoStow && Config.StowOnStartup;
        }

        // Drops anything that no longer fits the loaded world.
        private void Reconcile()
        {
            _bySuspension.Clear();
            _madeStatic.Clear();
            int gone = 0, haveTop = 0;
            foreach (var r in _state.Wheels)
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                if (s == null || s.Closed) { gone++; Log.Info("GwWheelStow: suspension " + r.SuspensionId + " (" + r.GridName + ") is gone; its stowed wheel is dropped."); continue; }
                if (s.Top != null) { haveTop++; continue; }
                _bySuspension[r.SuspensionId] = r;
            }
            foreach (var id in _state.MadeStatic)
            {
                var g = MyEntities.GetEntityById(id) as MyCubeGrid;
                if (g != null && !g.Closed && g.IsStatic) _madeStatic.Add(id);
            }
            if (gone + haveTop > 0) Log.Info("GwWheelStow: start-up check dropped " + gone + " records for removed suspensions and " + haveTop + " for suspensions that already have a wheel.");
            _dirty = true;
        }

        // ---------------------------------------------------------------- saving

        private void OnWorldSaving(MyObjectBuilder_Checkpoint _)
        {
            try
            {
                var dir = WorldDir();
                if (dir != null) StowStore.Write(dir, Snapshot());
                WriteInstance();
            }
            catch (Exception e) { Log.Error(e, "GwWheelStow: saving with the world failed"); }
        }

        private StowState Snapshot()
        {
            return new StowState { Wheels = _bySuspension.Values.ToList(), MadeStatic = _madeStatic.ToList() };
        }

        private void WriteInstance()
        {
            StowStore.Write(_instanceDir, Snapshot());
            _dirty = false;
            _lastWrite = DateTime.UtcNow;
        }

        // ---------------------------------------------------------------- game loop

        public override void Update()
        {
            if (Config == null || !Config.Enabled || MySession.Static == null || !MySession.Static.Ready) return;
            if (!_ready)
            {
                try { Start(); }
                catch (Exception e) { Log.Error(e, "GwWheelStow: start-up failed; the plugin stays idle."); Config.Enabled = false; return; }
                _ready = true;
            }
            _tick++;
            try
            {
                if (_forceStartupPass) { _forceStartupPass = false; ScanForStow(true); }
                if (_tick % Ticks(Config.RestoreScanSeconds) == 0) ScanForRestore();
                if (Config.AutoStow && _tick % Ticks(Config.StowScanSeconds) == 0) ScanForStow(false);
                RunPending();
                int budget = Math.Max(1, Config.MaxGroupsPerTick);
                Dictionary<long, object> concealed = null;
                while (budget-- > 0 && (_restoreQueue.Count > 0 || _stowQueue.Count > 0))
                {
                    if (concealed == null) concealed = _conceal.ConcealedGrids();
                    if (_restoreQueue.Count > 0) { var id = _restoreQueue.Dequeue(); _queued.Remove(id); RestoreGroup(id, concealed, false); }
                    else { var id = _stowQueue.Dequeue(); _queued.Remove(id); StowGroup(id, concealed, false); }
                }
                if (_dirty && (DateTime.UtcNow - _lastWrite).TotalSeconds > 30) WriteInstance();
            }
            catch (Exception e) { Log.Error(e, "GwWheelStow: update failed"); }
        }

        private static long Ticks(double seconds) { return Math.Max(1, (long)(seconds * 60)); }

        // ---------------------------------------------------------------- helpers

        private static List<Vector3D> PlayerPositions()
        {
            var list = new List<IMyPlayer>();
            MyAPIGateway.Players.GetPlayers(list, p => p != null && !p.IsBot && p.SteamUserId != 0);
            var pos = new List<Vector3D>();
            foreach (var p in list)
            {
                if (p.Character == null && p.Controller?.ControlledEntity == null) continue;
                pos.Add(p.GetPosition());
            }
            return pos;
        }

        private static double Distance(BoundingBoxD box, Vector3D p)
        {
            var c = Vector3D.Clamp(p, box.Min, box.Max);
            return Vector3D.Distance(c, p);
        }

        private static double Nearest(BoundingBoxD box, List<Vector3D> players)
        {
            double best = double.MaxValue;
            foreach (var p in players) best = Math.Min(best, Distance(box, p));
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

        // A wheel this plugin may take off: a one-block grid holding only the wheel of this suspension.
        private static MyCubeGrid StowableWheelGrid(IMyMotorSuspension s)
        {
            if (s == null || s.Closed || !s.IsAttached) return null;
            var top = s.Top;
            if (top == null || top.Closed) return null;
            var wg = top.CubeGrid as MyCubeGrid;
            if (wg == null || wg.Closed || wg.MarkedForClose || wg == s.CubeGrid) return null;
            if (wg.BlocksCount != 1) return null;
            return wg;
        }

        private static bool IsWheelGrid(MyCubeGrid g)
        {
            if (g.BlocksCount != 1) return false;
            var b = g.GetFatBlocks().FirstOrDefault();
            return b is IMyWheel;
        }

        private static MatrixD FromArray(double[] a)
        {
            return new MatrixD(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7], a[8], a[9], a[10], a[11], a[12], a[13], a[14], a[15]);
        }

        private static double[] ToArray(MatrixD m)
        {
            return new[] { m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44 };
        }

        private void Enqueue(Queue<long> q, long id)
        {
            if (_queued.Add(id)) q.Enqueue(id);
        }

        // ---------------------------------------------------------------- finding work

        private void ScanForRestore()
        {
            if (_bySuspension.Count == 0 && _madeStatic.Count == 0) return;
            var players = PlayerPositions();
            if (players.Count == 0) return;
            double dist = Math.Min(Config.RestoreDistance, Config.StowDistance);
            var seen = new HashSet<long>();
            var roots = new List<MyCubeGrid>();
            foreach (var r in _bySuspension.Values)
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                var g = s?.CubeGrid as MyCubeGrid;
                if (g != null && !g.Closed) roots.Add(g);
            }
            foreach (var id in _madeStatic)
            {
                var g = MyEntities.GetEntityById(id) as MyCubeGrid;
                if (g != null && !g.Closed) roots.Add(g);
            }
            foreach (var g in roots)
            {
                if (seen.Contains(g.EntityId)) continue;
                var group = GroupOf(g);
                foreach (var x in group) seen.Add(x.EntityId);
                if (_hold.Count > 0 && group.Any(x => x.GetFatBlocks().Any(b => _hold.Contains(b.EntityId)))) continue;
                if (Nearest(Box(group), players) <= dist) Enqueue(_restoreQueue, g.EntityId);
            }
        }

        private void ScanForStow(bool startup)
        {
            var players = PlayerPositions();
            var now = DateTime.UtcNow;
            var stillFar = new HashSet<long>();
            int found = 0;
            foreach (var grp in MyCubeGridGroups.Static.Physical.Groups.ToList())
            {
                var grids = grp.Nodes.Select(n => n.NodeData).Where(x => x != null && !x.Closed && !x.MarkedForClose).ToList();
                if (grids.Count < 2 || grids.Count > Config.MaxGridsInGroup) continue;
                if (!grids.Any(IsWheelGrid)) continue;
                if (!StowAllowed(grids, players, out _)) continue;
                long key = grids.Min(x => x.EntityId);
                stillFar.Add(key);
                DateTime since;
                if (!_farSince.TryGetValue(key, out since)) { since = now; _farSince[key] = now; }
                if (startup || (now - since).TotalSeconds >= Config.StowDelaySeconds)
                {
                    Enqueue(_stowQueue, grids[0].EntityId);
                    found++;
                }
            }
            foreach (var k in _farSince.Keys.ToList()) if (!stillFar.Contains(k)) _farSince.Remove(k);
            if (startup) Log.Info("GwWheelStow: start-up pass queued " + found + " parked vehicles.");
        }

        // Whether this group may have its wheels taken off now. players == null means "ignore distance" (admin command).
        private bool StowAllowed(List<MyCubeGrid> grids, List<Vector3D> players, out string why)
        {
            why = null;
            foreach (var g in grids)
            {
                if (g.IsPreview || g.Projector != null) { why = "it is a projection"; return false; }
                var name = g.DisplayName ?? "";
                foreach (var tag in Config.ExcludeNameTags ?? new string[0])
                    if (!string.IsNullOrEmpty(tag) && name.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0) { why = "its name has " + tag; return false; }
                if (!g.IsStatic && g.Physics != null)
                {
                    if (g.Physics.LinearVelocity.Length() > Config.MaxSpeed || g.Physics.AngularVelocity.Length() > 0.05f) { why = "it is moving"; return false; }
                }
            }
            if (players != null)
            {
                if (Nearest(Box(grids), players) <= Config.StowDistance) { why = "a player is near"; return false; }
            }
            if (!Config.StowConcealed && grids.Any(ConcealmentBridge.LooksConcealed)) { why = "it is concealed"; return false; }
            return true;
        }

        // ---------------------------------------------------------------- stowing

        // Takes the wheels off one vehicle. Returns how many came off, or -1 with a reason.
        public int StowGroup(long anyGridId, Dictionary<long, object> concealed, bool force)
        {
            string why;
            return StowGroup(anyGridId, concealed, force, out why);
        }

        public int StowGroup(long anyGridId, Dictionary<long, object> concealed, bool force, out string why)
        {
            why = null;
            var start = MyEntities.GetEntityById(anyGridId) as MyCubeGrid;
            if (start == null || start.Closed) { why = "the grid is gone"; return -1; }
            var grids = GroupOf(start);
            if (!StowAllowed(grids, force ? null : PlayerPositions(), out why)) return -1;

            // Wheels to take off.
            var wheelGrids = new HashSet<long>();
            var jobs = new List<KeyValuePair<IMyMotorSuspension, MyCubeGrid>>();
            foreach (var g in grids)
            {
                if (IsWheelGrid(g)) continue;
                foreach (var fat in g.GetFatBlocks())
                {
                    var s = fat as IMyMotorSuspension;
                    if (s == null || _bySuspension.ContainsKey(s.EntityId)) continue;
                    var wg = StowableWheelGrid(s);
                    if (wg == null || !wheelGrids.Add(wg.EntityId)) continue;
                    jobs.Add(new KeyValuePair<IMyMotorSuspension, MyCubeGrid>(s, wg));
                }
            }
            if (jobs.Count == 0) { why = "it has no wheels to stow"; return -1; }

            // Every other grid in the group (including any wheel this plugin leaves alone) is held in place.
            var bodies = grids.Where(g => !wheelGrids.Contains(g.EntityId)).ToList();

            // Concealment must show the group first (else it reveals it by itself, half done).
            if (concealed == null) concealed = _conceal.ConcealedGrids();
            if (!_conceal.RevealAll(grids, concealed) && grids.Any(ConcealmentBridge.LooksConcealed))
            {
                why = "Concealment is hiding it and could not reveal it";
                return -1;
            }

            // Record every wheel first; if anything fails nothing has changed yet.
            var records = new List<KeyValuePair<StowRecord, MyCubeGrid>>();
            foreach (var j in jobs)
            {
                var s = j.Key; var wg = j.Value;
                var ob = wg.GetObjectBuilder(true) as MyObjectBuilder_CubeGrid;
                if (ob == null) { why = "could not copy a wheel"; return -1; }
                ob.LinearVelocity = Vector3.Zero;
                ob.AngularVelocity = Vector3.Zero;
                var rel = wg.WorldMatrix * MatrixD.Invert(s.WorldMatrix);
                records.Add(new KeyValuePair<StowRecord, MyCubeGrid>(new StowRecord
                {
                    SuspensionId = s.EntityId,
                    WheelGridId = wg.EntityId,
                    WheelBlockId = s.Top.EntityId,
                    Rel = ToArray(rel),
                    GridName = (s.CubeGrid as MyCubeGrid)?.DisplayName ?? "",
                    Utc = DateTime.UtcNow.ToString("o"),
                    Wheel = ob
                }, wg));
            }

            // Hold the vehicle in place: every body grid that is not a station becomes one.
            var converted = new List<MyCubeGrid>();
            foreach (var g in bodies)
            {
                if (g.IsStatic) continue;
                if (!MakeStatic(g))
                {
                    foreach (var c in converted) MakeDynamic(c);
                    why = "could not hold " + g.DisplayName + " in place";
                    return -1;
                }
                converted.Add(g);
            }
            foreach (var c in converted) _madeStatic.Add(c.EntityId);

            // Now the wheels come off.
            int n = 0;
            foreach (var kv in records)
            {
                try
                {
                    _bySuspension[kv.Key.SuspensionId] = kv.Key;
                    kv.Value.Close();
                    n++;
                }
                catch (Exception e)
                {
                    Log.Error(e, "GwWheelStow: closing a wheel on " + kv.Key.GridName + " failed");
                }
            }
            _dirty = true;
            Log.Info("GwWheelStow: stowed " + n + " wheels on '" + (bodies.FirstOrDefault()?.DisplayName ?? "?") + "' (" + converted.Count + " grids held as stations).");
            return n;
        }

        private static bool MakeStatic(MyCubeGrid g)
        {
            try
            {
                g.Physics?.SetSpeeds(Vector3.Zero, Vector3.Zero);
                g.ConvertToStatic();
                MyMultiplayer.RaiseEvent(g, x => x.ConvertToStatic);
                return g.IsStatic;
            }
            catch (Exception e)
            {
                Log.Error(e, "GwWheelStow: converting " + g.DisplayName + " to a station failed");
                return g.IsStatic;
            }
        }

        private static bool MakeDynamic(MyCubeGrid g)
        {
            try
            {
                // Same as ConvertToStatic: run it here on the server, then send it to every client.
                g.OnConvertToDynamic();
                MyMultiplayer.RaiseEvent(g, x => x.OnConvertToDynamic);
                if (!g.IsStatic) { g.Physics?.SetSpeeds(Vector3.Zero, Vector3.Zero); return true; }
                Log.Warn("GwWheelStow: " + g.DisplayName + " is still a station after asking to turn it back into a ship.");
                return false;
            }
            catch (Exception e)
            {
                Log.Error(e, "GwWheelStow: converting " + g.DisplayName + " back to a ship failed");
                return !g.IsStatic;
            }
        }

        // ---------------------------------------------------------------- restoring

        // Puts the wheels back on one vehicle. The vehicle becomes a ship again a few ticks later,
        // once every wheel is confirmed attached.
        public int RestoreGroup(long anyGridId, Dictionary<long, object> concealed, bool fromCommand)
        {
            var start = MyEntities.GetEntityById(anyGridId) as MyCubeGrid;
            if (start == null || start.Closed) return 0;
            var grids = GroupOf(start);
            if (_pending.Any(p => grids.Any(g => g.EntityId == p.AnyGridId))) return 0;   // already being put back
            var ids = new HashSet<long>(grids.Select(g => g.EntityId));

            var mine = new List<KeyValuePair<StowRecord, IMyMotorSuspension>>();
            foreach (var r in _bySuspension.Values.ToList())
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                if (s == null || s.Closed) { _bySuspension.Remove(r.SuspensionId); _dirty = true; Log.Info("GwWheelStow: suspension on " + r.GridName + " is gone; dropped its stowed wheel."); continue; }
                if (!ids.Contains(s.CubeGrid.EntityId)) continue;
                if (s.Top != null) { _bySuspension.Remove(r.SuspensionId); _dirty = true; continue; }   // someone already put a wheel on
                if (!fromCommand && r.Fails > 0 && (DateTime.UtcNow - r.LastTry).TotalSeconds < 60 * Math.Min(r.Fails, 10)) continue;   // wait before trying again
                mine.Add(new KeyValuePair<StowRecord, IMyMotorSuspension>(r, s));
            }
            bool heldHere = grids.Any(g => _madeStatic.Contains(g.EntityId));
            if (mine.Count == 0 && !heldHere) return 0;

            if (concealed == null) concealed = _conceal.ConcealedGrids();
            _conceal.RevealAll(grids, concealed);

            var check = new PendingCheck { DueTick = _tick + 10, AnyGridId = start.EntityId };
            if (fromCommand) foreach (var kv in mine) _hold.Remove(kv.Key.SuspensionId);
            foreach (var kv in mine)
            {
                kv.Key.LastTry = DateTime.UtcNow;
                var placed = PlaceWheel(kv.Key, kv.Value);
                if (placed != null) check.Placed.Add(new KeyValuePair<StowRecord, long>(kv.Key, placed.EntityId));
                else kv.Key.Fails++;
            }
            _pending.Add(check);
            return check.Placed.Count;
        }

        // Builds the wheel grid again where it was, relative to its suspension, and attaches it.
        private IMyCubeGrid PlaceWheel(StowRecord r, IMyMotorSuspension s)
        {
            try
            {
                var ob = (MyObjectBuilder_CubeGrid)r.Wheel.Clone();
                var world = FromArray(r.Rel) * s.WorldMatrix;
                ob.PositionAndOrientation = new MyPositionAndOrientation(world);
                ob.LinearVelocity = Vector3.Zero;
                ob.AngularVelocity = Vector3.Zero;
                ob.IsStatic = false;

                // Keep the old ids when they are still free (block groups and scripts keep working).
                bool idsFree = !MyEntities.EntityExists(ob.EntityId);
                if (idsFree && ob.CubeBlocks != null)
                    foreach (var b in ob.CubeBlocks)
                        if (b.EntityId != 0 && MyEntities.EntityExists(b.EntityId)) { idsFree = false; break; }
                if (!idsFree) MyAPIGateway.Entities.RemapObjectBuilder(ob);

                var ent = MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(ob) as IMyCubeGrid;
                if (ent == null) { Log.Warn("GwWheelStow: could not rebuild a wheel for " + r.GridName); return null; }
                var top = FindTop(ent);
                if (top == null) { Log.Warn("GwWheelStow: rebuilt wheel for " + r.GridName + " has no wheel block"); ent.Close(); return null; }
                if (!s.IsAttached) s.Attach(top, true);
                return ent;
            }
            catch (Exception e)
            {
                Log.Error(e, "GwWheelStow: putting a wheel back on " + r.GridName + " failed");
                return null;
            }
        }

        private static IMyAttachableTopBlock FindTop(IMyCubeGrid g)
        {
            var list = new List<IMySlimBlock>();
            g.GetBlocks(list, b => b.FatBlock is IMyAttachableTopBlock);
            return list.Count > 0 ? (IMyAttachableTopBlock)list[0].FatBlock : null;
        }

        // A few ticks after wheels were placed: confirm each is attached; only then let the vehicle drive.
        private void RunPending()
        {
            for (int i = _pending.Count - 1; i >= 0; i--)
            {
                var p = _pending[i];
                if (_tick < p.DueTick) continue;
                _pending.RemoveAt(i);
                bool allOk = true;
                var retry = new List<KeyValuePair<StowRecord, long>>();
                foreach (var kv in p.Placed)
                {
                    var s = MyEntities.GetEntityById(kv.Key.SuspensionId) as IMyMotorSuspension;
                    var wg = MyEntities.GetEntityById(kv.Value) as IMyCubeGrid;
                    bool ok = s != null && wg != null && s.IsAttached && s.Top != null && s.Top.CubeGrid == wg;
                    if (ok) { _bySuspension.Remove(kv.Key.SuspensionId); _dirty = true; continue; }
                    if (!p.Retried && s != null && wg != null && !s.IsAttached)
                    {
                        var top = FindTop(wg);
                        if (top != null) s.Attach(top, true);
                        retry.Add(kv);
                        continue;
                    }
                    // Could not attach: take the loose wheel away again and keep the record for later.
                    allOk = false;
                    kv.Key.Fails++;
                    if (wg != null && !wg.Closed && (s == null || s.Top == null || s.Top.CubeGrid != wg)) wg.Close();
                    Log.Warn("GwWheelStow: a wheel on " + kv.Key.GridName + " did not attach (try " + kv.Key.Fails + "); the vehicle stays held in place.");
                }
                if (retry.Count > 0)
                {
                    _pending.Add(new PendingCheck { DueTick = _tick + 10, AnyGridId = p.AnyGridId, Placed = retry, Retried = true });
                    continue;
                }

                var start = MyEntities.GetEntityById(p.AnyGridId) as MyCubeGrid;
                if (start == null || start.Closed) continue;
                var grids = GroupOf(start);
                var ids = new HashSet<long>(grids.Select(g => g.EntityId));
                bool stillMissing = _bySuspension.Values.Any(r =>
                {
                    var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                    return s != null && ids.Contains(s.CubeGrid.EntityId);
                });
                if (!allOk || stillMissing) continue;   // stays a station until every wheel is back

                int freed = 0;
                foreach (var g in grids)
                {
                    if (!_madeStatic.Contains(g.EntityId)) continue;
                    if (!g.IsStatic || MakeDynamic(g)) { _madeStatic.Remove(g.EntityId); freed++; _dirty = true; }
                }
                Log.Info("GwWheelStow: wheels back on '" + start.DisplayName + "' (" + p.Placed.Count + " wheels, " + freed + " grids are ships again).");
            }
        }

        // ---------------------------------------------------------------- commands

        public int StowNear(Vector3D pos, double radius, out string report)
        {
            var concealed = _conceal.ConcealedGrids();
            var done = new HashSet<long>();
            int vehicles = 0, wheels = 0;
            var notes = new List<string>();
            foreach (var e in MyEntities.GetEntities().OfType<MyCubeGrid>().ToList())
            {
                if (e.Closed || done.Contains(e.EntityId)) continue;
                if (Distance(e.PositionComp.WorldAABB, pos) > radius) continue;
                var grids = GroupOf(e);
                foreach (var g in grids) done.Add(g.EntityId);
                if (!grids.Any(IsWheelGrid)) continue;
                string why;
                int n = StowGroup(e.EntityId, concealed, true, out why);
                if (n > 0)
                {
                    vehicles++; wheels += n;
                    foreach (var g in grids) foreach (var b in g.GetFatBlocks()) if (_bySuspension.ContainsKey(b.EntityId)) _hold.Add(b.EntityId);
                }
                else if (why != null && notes.Count < 3) notes.Add(e.DisplayName + ": " + why);
            }
            report = "Stowed " + wheels + " wheels on " + vehicles + " vehicles within " + radius + " m. They stay off until '!wheels restorehere' (or a restart and a player coming near)." +
                     (notes.Count > 0 ? " Skipped " + string.Join("; ", notes) + "." : "");
            return wheels;
        }

        public int RestoreNear(Vector3D? pos, double radius)
        {
            var concealed = _conceal.ConcealedGrids();
            var roots = new HashSet<long>();
            foreach (var r in _bySuspension.Values.ToList())
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                var g = s?.CubeGrid as MyCubeGrid;
                if (g != null && (pos == null || Distance(g.PositionComp.WorldAABB, pos.Value) <= radius)) roots.Add(g.EntityId);
            }
            foreach (var id in _madeStatic)
            {
                var g = MyEntities.GetEntityById(id) as MyCubeGrid;
                if (g != null && (pos == null || Distance(g.PositionComp.WorldAABB, pos.Value) <= radius)) roots.Add(g.EntityId);
            }
            int n = 0;
            var done = new HashSet<long>();
            foreach (var id in roots)
            {
                if (done.Contains(id)) continue;
                var g = MyEntities.GetEntityById(id) as MyCubeGrid;
                if (g == null) continue;
                foreach (var x in GroupOf(g)) done.Add(x.EntityId);
                n += RestoreGroup(id, concealed, true);
            }
            return n;
        }

        public IEnumerable<StowRecord> Records { get { return _bySuspension.Values; } }
    }
}
