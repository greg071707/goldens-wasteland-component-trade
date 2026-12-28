// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game;
using VRageMath;

namespace GwWheelStow
{
    public partial class WheelStowPlugin
    {
        private class StowCandidate
        {
            public DateTime FarSince;
            public int StillScans;
            public long SeenTick;
        }

        private readonly Dictionary<long, StowCandidate> _stowCandidates = new Dictionary<long, StowCandidate>();
        private readonly Queue<long> _stowQueue = new Queue<long>();
        private readonly HashSet<long> _stowQueued = new HashSet<long>();
        private readonly Queue<KeyValuePair<long, int>> _recentStows = new Queue<KeyValuePair<long, int>>();   // (tick, wheels) in the last second
        private int _recentStowCount;
        private readonly Dictionary<long, long> _stowBackoff = new Dictionary<long, long>();   // group key -> tick before which it is not tried again

        // Finds parked vehicles nobody is near. A vehicle is queued once it has been still and alone for
        // StowDelaySeconds and for two scans in a row (or straight away in the start-up pass).
        private void ScanForStow(bool startup)
        {
            var watchers = Watchers();
            var now = DateTime.UtcNow;
            int queued = 0;
            foreach (var grp in MyCubeGridGroups.Static.Physical.Groups.ToList())
            {
                var grids = grp.Nodes.Select(n => n.NodeData).Where(x => x != null && !x.Closed && !x.MarkedForClose).ToList();
                if (grids.Count < 2 || grids.Count > Config.MaxGridsInGroup) continue;
                if (!grids.Any(Geometry.IsWheelGrid)) continue;
                if (grids.Any(g => _held.ContainsKey(g.EntityId))) continue;
                bool hidden = grids.Any(ConcealmentBridge.LooksConcealed);
                if (hidden && !(Config.StowConcealed && _conceal.CanReveal)) continue;
                if (Nearest(Box(grids), watchers) <= _stowDistance) continue;
                if (!hidden && !AllStill(grids)) continue;          // a hidden vehicle is not simulated; checked once shown
                long key = grids.Min(x => x.EntityId);
                long until;
                if (_stowBackoff.TryGetValue(key, out until))
                {
                    if (until > _tick) continue;
                    _stowBackoff.Remove(key);
                }
                StowCandidate c;
                if (!_stowCandidates.TryGetValue(key, out c)) { c = new StowCandidate { FarSince = now }; _stowCandidates[key] = c; }
                c.SeenTick = _tick;
                c.StillScans++;
                if (startup || ((now - c.FarSince).TotalSeconds >= Config.StowDelaySeconds && c.StillScans >= 2))
                {
                    if (_stowQueued.Add(key)) { _stowQueue.Enqueue(key); queued++; }
                }
            }
            foreach (var k in _stowCandidates.Keys.ToList())
                if (_stowCandidates[k].SeenTick != _tick) _stowCandidates.Remove(k);
            foreach (var k in _stowBackoff.Where(kv => kv.Value <= _tick).Select(kv => kv.Key).ToList()) _stowBackoff.Remove(k);
            if (startup) Log.Info("GwWheelStow: start-up pass queued " + queued + " parked vehicles.");
        }

        // Every grid that is not a station (wheels aside) is completely still. Same limit as the game's own
        // "convert to station" check, ten times stricter, so clients that see the vehicle agree it is still.
        private static bool AllStill(List<MyCubeGrid> grids)
        {
            foreach (var g in grids)
            {
                if (g.IsStatic || Geometry.IsWheelGrid(g)) continue;
                if (g.Physics == null || !g.Physics.Enabled) return false;
                if (g.Physics.LinearVelocity.LengthSquared() > 1e-5f || g.Physics.AngularVelocity.LengthSquared() > 1e-5f) return false;
            }
            return true;
        }

        // One vehicle per tick at most. Wheels taken off in any one second (the last 60 ticks) stay within
        // MaxStowWheelsPerSecond; a vehicle with more wheels than that still goes, but only on its own.
        // A vehicle Concealment hides (or with a hidden station next to it) is checked as far as possible
        // first, then shown through Concealment (see RevealForWork), held and stowed in that same tick.
        private void RunStowQueue()
        {
            int limit = Math.Max(1, Config.MaxStowWheelsPerSecond);
            while (_stowQueue.Count > 0)
            {
                var key = _stowQueue.Peek();
                var g = MyEntities.GetEntityById(key) as MyCubeGrid;
                if (g == null || g.Closed) { _stowQueue.Dequeue(); _stowQueued.Remove(key); continue; }
                var grids = GroupOf(g);
                int expect = grids.Count(Geometry.IsWheelGrid);
                if (_recentStowCount > 0 && _recentStowCount + expect > limit) break;     // wait for the last second to clear
                bool reveal = Config.StowConcealed && NeedsReveal(grids);
                if (reveal && !RevealBudget()) break;                                       // wait for the reveal limit
                _stowQueue.Dequeue();
                _stowQueued.Remove(key);
                string why;
                if (reveal)
                {
                    // Everything that can be checked while it is hidden is checked first, so nothing is shown for
                    // a vehicle that would be left alone anyway (not a player's, too big, [NoStow]...).
                    if (!PreCheck(grids, false, out why)) { _stowBackoff[key] = _tick + Ticks(10 * 60); _stowCandidates.Remove(key); continue; }
                    if (!RevealForWork(grids, false, out why)) { SkipHidden(key, grids, why, false); continue; }
                    Stats.HiddenShown++;
                }
                int n = StowGroup(g, false, false, out why);
                if (n > 0) { _stowCandidates.Remove(key); break; }
                if (reveal)
                {
                    // Shown for nothing (Concealment hides it again by itself): not shown again for a while.
                    SkipHidden(key, grids, why, true);
                    break;
                }
            }
        }

        private void SkipHidden(long key, List<MyCubeGrid> grids, string why, bool wasShown)
        {
            _stowBackoff[key] = _tick + Ticks(10 * 60);
            _stowCandidates.Remove(key);
            Stats.HiddenSkipped++;
            if (Stats.HiddenSkipped <= 20 || Stats.HiddenSkipped % 100 == 0)
                Log.Info("GwWheelStow: " + (wasShown ? "showed hidden vehicle '" + NameOf(grids) + "' but left its wheels on: "
                                                     : "left hidden vehicle '" + NameOf(grids) + "' alone for now: ") + (why ?? "?") + ". Trying again in 10 minutes.");
        }

        // Drops stows older than one second from the window. Called at the start of every tick.
        private void PruneStowWindow()
        {
            while (_recentStows.Count > 0 && _recentStows.Peek().Key <= _tick - 60) _recentStowCount -= _recentStows.Dequeue().Value;
        }

        private static bool PlayerOwned(List<MyCubeGrid> grids)
        {
            foreach (var g in grids)
                foreach (var owner in g.BigOwners)
                    if (owner != 0 && MyAPIGateway.Players.TryGetSteamId(owner) != 0) return true;
            return false;
        }

        // Checks that need no physics, so they can be made while Concealment still hides the vehicle.
        private bool PreCheck(List<MyCubeGrid> grids, bool force, out string why)
        {
            why = null;
            var ids = Ids(grids);
            if (grids.Count > Config.MaxGridsInGroup) { why = "it has more than " + Config.MaxGridsInGroup + " grids"; return false; }
            if (_jobs.Values.Any(j => j.Grids.Overlaps(ids))) { why = "its wheels are being put back"; return false; }
            foreach (var g in grids)
            {
                if (g.IsPreview || g.Projector != null) { why = "it is a projection"; return false; }
                var n = g.DisplayName ?? "";
                foreach (var tag in Config.ExcludeNameTags ?? new string[0])
                    if (!string.IsNullOrEmpty(tag) && n.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0) { why = "a grid name has " + tag; return false; }
            }
            if (Config.PlayerOwnedOnly && !PlayerOwned(grids)) { why = "it is not owned by a player"; return false; }
            if (!force && Nearest(Box(grids), Watchers()) <= _stowDistance) { why = "a player is near"; return false; }
            HashSet<long> wheelIds;
            var jobs = FindWheels(grids, ids, out wheelIds);
            if (jobs.Count == 0) { why = "it has no wheels to stow"; return false; }
            int toHold = grids.Where(g => !wheelIds.Contains(g.EntityId) && !g.IsStatic).Sum(g => g.BlocksCount);
            if (toHold > Config.MaxBlocksToHold) { why = "it has more than " + Config.MaxBlocksToHold + " blocks"; return false; }
            return true;
        }

        // Wheels to take off: attached to a suspension of this vehicle, alone on their grid.
        private List<KeyValuePair<IMyMotorSuspension, MyCubeGrid>> FindWheels(List<MyCubeGrid> grids, HashSet<long> ids, out HashSet<long> wheelIds)
        {
            var jobs = new List<KeyValuePair<IMyMotorSuspension, MyCubeGrid>>();
            wheelIds = new HashSet<long>();
            foreach (var g in grids)
            {
                if (Geometry.IsWheelGrid(g)) continue;
                foreach (var fat in g.GetFatBlocks())
                {
                    var s = fat as IMyMotorSuspension;
                    if (s == null || _records.ContainsKey(s.EntityId)) continue;
                    var wg = Geometry.StowableWheelGrid(s);
                    if (wg == null || !ids.Contains(wg.EntityId) || !wheelIds.Add(wg.EntityId)) continue;
                    jobs.Add(new KeyValuePair<IMyMotorSuspension, MyCubeGrid>(s, wg));
                }
            }
            return jobs;
        }

        // Takes the wheels off one vehicle (all in this tick). Returns how many came off, or -1 with a reason.
        // force: ignore player distance (admin command). manual: keep them off until an admin puts them back.
        public int StowGroup(MyCubeGrid start, bool force, bool manual, out string why)
        {
            why = null;
            if (start == null || start.Closed) { why = "the grid is gone"; return -1; }
            var grids = GroupOf(start);
            var ids = Ids(grids);
            var name = NameOf(grids);

            if (!PreCheck(grids, force, out why)) return -1;
            if (grids.Any(ConcealmentBridge.LooksConcealed)) { why = "Concealment is hiding it"; return -1; }
            if (HiddenFloors(grids).Count > 0) { why = "a station next to it is hidden by Concealment"; return -1; }
            if (HiddenMovers(grids).Count > 0) { why = "a hidden ship or vehicle is right next to it"; return -1; }

            HashSet<long> wheelIds;
            var jobs = FindWheels(grids, ids, out wheelIds);
            if (jobs.Count == 0) { why = "it has no wheels to stow"; return -1; }

            var bodies = grids.Where(g => !wheelIds.Contains(g.EntityId)).ToList();
            if (!AllStill(bodies)) { why = "it is moving"; return -1; }
            int toHold = bodies.Where(g => !g.IsStatic).Sum(g => g.BlocksCount);
            if (toHold > Config.MaxBlocksToHold) { why = "it has more than " + Config.MaxBlocksToHold + " blocks"; return -1; }
            bool heldByStation = bodies.Any(g => g.IsStatic);

            // What each wheel stands on. Never stow a vehicle standing on another grid that can move (a carrier
            // could fly away), and never one that touches no ground at all (unless a station holds it), because
            // then the ground could not be checked before letting it go again.
            var now = DateTime.UtcNow.ToString("o");
            long batch = _nextBatch;
            var records = new List<KeyValuePair<StowRecord, MyCubeGrid>>();
            bool anyGround = false, inGravity = false;
            foreach (var j in jobs)
            {
                var s = j.Key; var wg = j.Value;
                long groundId;
                int ground = Geometry.Probe(wg, ids, out groundId);
                if (ground == Geometry.GroundMoving) { why = "it stands on another grid that can move"; return -1; }
                if (ground != Geometry.GroundNone) anyGround = true;
                if (Sandbox.Game.GameSystems.MyGravityProviderSystem.CalculateNaturalGravityInPoint(wg.PositionComp.WorldAABB.Center).LengthSquared() > 0.01f) inGravity = true;

                var ob = wg.GetObjectBuilder(true) as MyObjectBuilder_CubeGrid;
                if (ob == null) { why = "a wheel could not be copied"; return -1; }
                ob.LinearVelocity = Vector3.Zero;
                ob.AngularVelocity = Vector3.Zero;
                string data;
                try { data = StowStore.EncodeGrid(ob); }
                catch (Exception e) { why = "a wheel could not be copied (" + e.Message + ")"; return -1; }

                var sm = s.WorldMatrix;
                var inv = MatrixD.Invert(sm);
                var rel = wg.WorldMatrix * inv;
                var center = Vector3D.Transform(s.Top.GetPosition(), inv);
                var lb = wg.PositionComp.LocalAABB;
                var box = new double[] { lb.Min.X, lb.Min.Y, lb.Min.Z, lb.Max.X, lb.Max.Y, lb.Max.Z };
                var foot = Geometry.Footprint(box, wg.WorldMatrix, ids);
                var body = s.CubeGrid as MyCubeGrid;
                records.Add(new KeyValuePair<StowRecord, MyCubeGrid>(new StowRecord
                {
                    SuspensionId = s.EntityId,
                    BodyGridId = body?.EntityId ?? 0,
                    WheelGridId = wg.EntityId,
                    WheelBlockId = s.Top.EntityId,
                    Batch = batch,
                    Rel = Geometry.ToArray(rel),
                    RelCenter = new[] { center.X, center.Y, center.Z },
                    WheelBox = box,
                    GridName = body?.DisplayName ?? "",
                    SusSubtype = s.BlockDefinition.SubtypeId ?? "",
                    SusPos = new[] { s.Min.X, s.Min.Y, s.Min.Z },
                    BodyBlocks = body?.BlocksCount ?? 0,
                    Utc = now,
                    Ground = ground,
                    GroundGridId = groundId,
                    Occ = foot.Select(kv => new[] { kv.Key, (long)kv.Value }).ToList(),
                    WheelData = data,
                    Wheel = ob
                }, wg));
            }
            if (inGravity && !anyGround && !heldByStation) { why = "no wheel is touching the ground"; return -1; }

            // Hold the vehicle in place: every grid that is not a station becomes one, in this same tick, through
            // the game's own network event (runs here and on every client). Undone if any grid refuses.
            var converted = new List<MyCubeGrid>();
            foreach (var g in bodies)
            {
                if (g.IsStatic) continue;
                MyMultiplayer.RaiseEvent(g, x => x.ConvertToStatic);
                if (!g.IsStatic)
                {
                    foreach (var c in converted) MyMultiplayer.RaiseEvent(c, x => x.OnConvertToDynamic);
                    why = "the game would not hold " + g.DisplayName + " in place";
                    return -1;
                }
                converted.Add(g);
            }
            _nextBatch++;
            foreach (var c in converted)
                _held[c.EntityId] = new HeldGrid { GridId = c.EntityId, Batch = batch, Name = c.DisplayName ?? "", Blocks = c.BlocksCount, Utc = now };

            // Now the wheels come off.
            int count = 0;
            foreach (var kv in records)
            {
                _records[kv.Key.SuspensionId] = kv.Key;
                if (manual) _manual.Add(kv.Key.SuspensionId);
                try { kv.Value.Close(); count++; }
                catch (Exception e) { Error(e, "closing a wheel on " + kv.Key.GridName + " failed"); }
            }
            Stats.WheelsStowed += count;
            Stats.VehiclesStowed++;
            Stats.StowWheelsThisTick += count;
            Stats.MaxStowWheelsInOneTick = Math.Max(Stats.MaxStowWheelsInOneTick, Stats.StowWheelsThisTick);
            if (count > 0)
            {
                _recentStows.Enqueue(new KeyValuePair<long, int>(_tick, count));
                _recentStowCount += count;
                Stats.MaxStowWheelsInOneSecond = Math.Max(Stats.MaxStowWheelsInOneSecond, _recentStowCount);
            }
            MarkDirty();
            Log.Info("GwWheelStow: stowed " + count + " wheels of '" + name + "' (" + converted.Count + " grids held as stations" + (manual ? ", by admin command" : "") + ").");
            return count;
        }

        // Admin command: stow every vehicle within radius of pos, even with players near.
        public string StowNear(Vector3D pos, double radius)
        {
            var done = new HashSet<long>();
            int vehicles = 0, wheels = 0;
            var notes = new List<string>();
            foreach (var e in MyEntities.GetEntities().OfType<MyCubeGrid>().ToList())
            {
                if (e.Closed || done.Contains(e.EntityId)) continue;
                if (Geometry.DistanceTo(e.PositionComp.WorldAABB, pos) > radius) continue;
                var grids = GroupOf(e);
                foreach (var g in grids) done.Add(g.EntityId);
                if (!grids.Any(Geometry.IsWheelGrid)) continue;
                string why;
                int n = StowGroup(e, true, true, out why);
                if (n > 0) { vehicles++; wheels += n; }
                else if (why != null && notes.Count < 3) notes.Add((e.DisplayName ?? "?") + ": " + why);
            }
            return "Stowed " + wheels + " wheels on " + vehicles + " vehicles within " + radius + " m. They stay off until !wheels restorehere." +
                   (notes.Count > 0 ? " Skipped " + string.Join("; ", notes) + "." : "");
        }
    }
}
