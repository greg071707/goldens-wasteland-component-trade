// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities;
using Sandbox.Game.GameSystems;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace GwWheelStow
{
    public partial class WheelStowPlugin
    {
        private const int VerifyTicks = 30;          // wait half a second after the last wheel before checking
        private const long RetryTicks = 60 * 60;     // wait before trying a failed vehicle again (grows with failures)

        private class Expect
        {
            public long SuspensionId;
            public long WheelGridId;
            public int Ground;
            public long GroundGridId;
        }

        private class Placed
        {
            public StowRecord Rec;
            public long WheelGridId;
            public bool Retried;
            public bool Done;
        }

        // Putting one vehicle's wheels back. Stages: 0 place wheels (rate limited), 1 check them,
        // 2 wait for the ground, 3 turn the vehicle back into a ship (one vehicle every few ticks).
        private class RestoreJob
        {
            public long Anchor;                      // a grid of the vehicle
            public HashSet<long> Grids = new HashSet<long>();
            public string Name = "";
            public bool Urgent;
            public double Distance;
            public int Stage;
            public long StageTick;
            public long GroundDeadline;
            public long NextGroundCheck;
            public List<StowRecord> ToPlace = new List<StowRecord>();
            public List<Placed> Placed = new List<Placed>();
            public List<Expect> Expects = new List<Expect>();
            public bool AnyFailed;
            public string Why = "";
        }

        private class FollowEntry { public long WheelGridId, SuspensionId, UntilTick; }

        private class Monitor
        {
            public string Name = "";
            public List<long> Grids = new List<long>();
            public Vector3D Start;
            public long UntilTick, NextTick;
            public bool Warned;
        }

        private readonly Dictionary<long, RestoreJob> _jobs = new Dictionary<long, RestoreJob>();   // by anchor
        private readonly HashSet<long> _placing = new HashSet<long>();                              // suspensions with a wheel being checked
        private readonly Dictionary<long, long> _heldRetry = new Dictionary<long, long>();          // grid id -> tick before which no new job starts
        private readonly List<FollowEntry> _follow = new List<FollowEntry>();
        private readonly List<Monitor> _monitors = new List<Monitor>();
        private long _lastReleaseTick = -100000;

        // ---------------------------------------------------------------- finding work

        private bool InJob(long gridId)
        {
            foreach (var j in _jobs.Values) if (j.Grids.Contains(gridId)) return true;
            return false;
        }

        private const int MaxActiveJobs = 40;

        private void ScanForRestore()
        {
            if (_records.Count == 0 && _held.Count == 0) { _revealWanted.Clear(); return; }
            if (_jobs.Count >= MaxActiveJobs) return;
            var watchers = Watchers();
            bool everywhere = !Config.AutoStow;
            var byGrid = RecordsByGrid();
            var seen = new HashSet<long>();
            var due = new List<KeyValuePair<double, List<MyCubeGrid>>>();
            var hiddenDue = new List<KeyValuePair<double, List<MyCubeGrid>>>();
            foreach (var g in RootGrids())
            {
                if (seen.Contains(g.EntityId)) continue;
                var grids = GroupOf(g);
                foreach (var x in grids) seen.Add(x.EntityId);
                if (grids.Any(x => InJob(x.EntityId))) continue;
                var recs = RecordsIn(grids, byGrid);
                if (recs.Any(r => _manual.Contains(r.SuspensionId))) continue;              // admin test hold
                double d = watchers.Count > 0 ? Nearest(Box(grids), watchers) : double.MaxValue;
                bool wanted = grids.Any(x => _revealWanted.Contains(x.EntityId));
                if (!everywhere && !wanted && d > _restoreDistance) continue;
                if (recs.Any(r => r.NextTryTick > _tick)) continue;                        // waiting after a failure
                long until;
                bool waiting = grids.Any(x => _heldRetry.TryGetValue(x.EntityId, out until) && until > _tick);
                if (grids.Any(ConcealmentBridge.LooksConcealed))
                {
                    // Hidden: Concealment shows it when a player comes near. With auto stow off (or when an admin
                    // asked) it is shown through Concealment instead, a few at a time (below).
                    if ((everywhere || wanted) && _conceal.CanReveal && !waiting) hiddenDue.Add(new KeyValuePair<double, List<MyCubeGrid>>(d, grids));
                    continue;
                }
                if (recs.Count == 0 && waiting) continue;
                due.Add(new KeyValuePair<double, List<MyCubeGrid>>(d, grids));
            }
            foreach (var id in _revealWanted.Where(id => !seen.Contains(id)).ToList()) _revealWanted.Remove(id);

            // Nearest vehicles first; only a limited number of vehicles in progress at once.
            foreach (var kv in due.OrderBy(k => k.Key))
            {
                if (_jobs.Count >= MaxActiveJobs) break;
                StartJob(kv.Value, RecordsIn(kv.Value, byGrid), false, kv.Key);
                foreach (var x in kv.Value) _revealWanted.Remove(x.EntityId);
            }

            // Hidden vehicles: shown a few a second, and only while the wheels already waiting can go on within
            // about a second, so each one is finished long before Concealment's next pass hides it again.
            foreach (var kv in hiddenDue.OrderBy(k => k.Key))
            {
                if (_jobs.Count >= MaxActiveJobs || !RevealBudget() || WheelsQueued() >= Math.Max(1, Config.MaxWheelsPerSecond)) break;
                string why;
                if (!RevealForWork(kv.Value, true, out why))
                {
                    foreach (var x in kv.Value) _heldRetry[x.EntityId] = _tick + Ticks(120);
                    Stats.HiddenSkipped++;
                    if (Stats.HiddenSkipped <= 20 || Stats.HiddenSkipped % 100 == 0)
                        Log.Info("GwWheelStow: could not show hidden vehicle '" + NameOf(kv.Value) + "' to put its wheels back: " + why + ". Trying again in 2 minutes (or when a player comes near).");
                    continue;
                }
                Stats.HiddenShown++;
                StartJob(kv.Value, RecordsIn(kv.Value, byGrid), true, kv.Key);
                foreach (var x in kv.Value) _revealWanted.Remove(x.EntityId);
            }
        }

        // Grid id -> stowed wheels whose suspension is on that grid.
        private Dictionary<long, List<StowRecord>> RecordsByGrid()
        {
            var map = new Dictionary<long, List<StowRecord>>();
            foreach (var r in _records.Values)
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                if (s == null || s.CubeGrid == null) continue;
                List<StowRecord> list;
                if (!map.TryGetValue(s.CubeGrid.EntityId, out list)) map[s.CubeGrid.EntityId] = list = new List<StowRecord>();
                list.Add(r);
            }
            return map;
        }

        private static List<StowRecord> RecordsIn(List<MyCubeGrid> grids, Dictionary<long, List<StowRecord>> byGrid)
        {
            var list = new List<StowRecord>();
            foreach (var g in grids)
            {
                List<StowRecord> l;
                if (byGrid.TryGetValue(g.EntityId, out l)) list.AddRange(l);
            }
            return list;
        }

        private IEnumerable<MyCubeGrid> RootGrids()
        {
            foreach (var r in _records.Values.ToList())
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                var g = s?.CubeGrid as MyCubeGrid;
                if (g != null && !g.Closed) yield return g;
            }
            foreach (var h in _held.Values.ToList())
            {
                var g = MyEntities.GetEntityById(h.GridId) as MyCubeGrid;
                if (g != null && !g.Closed) yield return g;
            }
        }

        private List<StowRecord> RecordsIn(List<MyCubeGrid> grids)
        {
            var ids = new HashSet<long>(grids.Select(g => g.EntityId));
            var list = new List<StowRecord>();
            foreach (var r in _records.Values)
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                if (s != null && s.CubeGrid != null && ids.Contains(s.CubeGrid.EntityId)) list.Add(r);
            }
            return list;
        }

        private RestoreJob StartJob(List<MyCubeGrid> grids, List<StowRecord> recs, bool urgent, double distance)
        {
            var job = new RestoreJob
            {
                Anchor = grids.OrderByDescending(g => g.BlocksCount).First().EntityId,
                Name = grids.OrderByDescending(g => g.BlocksCount).First().DisplayName ?? "",
                Urgent = urgent,
                Distance = distance,
                StageTick = _tick
            };
            foreach (var g in grids) job.Grids.Add(g.EntityId);
            foreach (var r in recs)
            {
                job.ToPlace.Add(r);
                job.Expects.Add(new Expect { SuspensionId = r.SuspensionId, Ground = r.Ground, GroundGridId = r.GroundGridId });
            }
            // Wheels already back on (an earlier try that timed out, or a restart before the release) keep what
            // they stood on, so the ground under every wheel is still checked before the vehicle is let go.
            foreach (var g in grids)
            {
                HeldGrid h;
                if (!_held.TryGetValue(g.EntityId, out h) || h.Grounds == null) continue;
                foreach (var k in h.Grounds)
                    if (k.Length == 4 && !job.Expects.Any(x => x.SuspensionId == k[0]))
                        job.Expects.Add(new Expect { SuspensionId = k[0], WheelGridId = k[1], Ground = (int)k[2], GroundGridId = k[3] });
            }
            job.Stage = recs.Count > 0 ? 0 : 2;
            job.GroundDeadline = _tick + Ticks(Config.GroundWaitSeconds);
            _jobs[job.Anchor] = job;
            return job;
        }

        // ---------------------------------------------------------------- running jobs

        private void RunJobs()
        {
            if (_jobs.Count == 0) return;
            // Rate limits: a sliding one-second window (the last 60 ticks), so no second ever has more than
            // MaxWheelsPerSecond wheels placed, plus MaxWheelsPerTick in any one tick.
            int perSecond = Math.Max(1, Config.MaxWheelsPerSecond);
            int perTick = Math.Max(1, Config.MaxWheelsPerTick);
            foreach (var job in _jobs.Values.OrderByDescending(j => j.Urgent).ThenBy(j => j.Distance).ToList())
            {
                // Cheap checks first, so a long queue of vehicles costs nothing while it waits its turn.
                if (job.Stage == 0 && (Stats.WheelsThisTick >= perTick || Stats.RecentPlacements.Count >= perSecond)) continue;
                if (job.Stage == 1 && _tick - job.StageTick < VerifyTicks) continue;
                if (job.Stage == 2 && _tick < job.NextGroundCheck) continue;
                if (job.Stage == 3 && _tick - _lastReleaseTick < Math.Max(1, Config.TicksBetweenVehicles)) continue;
                try { Step(job); }
                catch (Exception e)
                {
                    Error(e, "putting wheels back on '" + job.Name + "' failed");
                    EndJob(job, "an error: " + e.Message);
                }
            }
        }

        private void EndJob(RestoreJob job, string why)
        {
            _jobs.Remove(job.Anchor);
            foreach (var p in job.Placed)
            {
                _placing.Remove(p.Rec.SuspensionId);
                if (p.Done) continue;
                // Placed but never checked (the job ended early, for example because Concealment hid the vehicle):
                // take that wheel away again, so it goes back on cleanly and is checked next time. Its record
                // is still there and the vehicle is still held as a station.
                p.Done = true;
                var wg = MyEntities.GetEntityById(p.WheelGridId) as MyCubeGrid;
                if (wg != null && !wg.Closed && !wg.MarkedForClose && Geometry.IsWheelGrid(wg))
                {
                    try { wg.Close(); Stats.UncheckedRemoved++; } catch (Exception e) { Error(e, "taking an unchecked wheel off '" + job.Name + "' failed"); }
                }
            }
            if (!string.IsNullOrEmpty(why))
            {
                job.Why = why;
                foreach (var id in job.Grids) _heldRetry[id] = _tick + RetryTicks / 2;
            }
        }

        private void Step(RestoreJob job)
        {
            var anchor = MyEntities.GetEntityById(job.Anchor) as MyCubeGrid;
            if (anchor == null || anchor.Closed) { EndJob(job, null); return; }
            var grids = GroupOf(anchor);
            foreach (var g in grids) job.Grids.Add(g.EntityId);
            if (grids.Any(ConcealmentBridge.LooksConcealed)) { EndJob(job, "Concealment hid it"); return; }

            if (job.Stage == 0)
            {
                int perTick = Math.Max(1, Config.MaxWheelsPerTick);
                int perSecond = Math.Max(1, Config.MaxWheelsPerSecond);
                while (job.ToPlace.Count > 0 && Stats.WheelsThisTick < perTick && Stats.RecentPlacements.Count < perSecond)
                {
                    var r = job.ToPlace[0];
                    job.ToPlace.RemoveAt(0);
                    long wheelId;
                    string why;
                    if (PlaceWheel(r, out wheelId, out why))
                    {
                        job.Placed.Add(new Placed { Rec = r, WheelGridId = wheelId });
                        _placing.Add(r.SuspensionId);
                        foreach (var e in job.Expects) if (e.SuspensionId == r.SuspensionId) e.WheelGridId = wheelId;
                        Stats.WheelsThisTick++;
                        Stats.RecentPlacements.Enqueue(_tick);
                        Stats.MaxWheelsInOneTick = Math.Max(Stats.MaxWheelsInOneTick, Stats.WheelsThisTick);
                        Stats.MaxWheelsInOneSecond = Math.Max(Stats.MaxWheelsInOneSecond, Stats.RecentPlacements.Count);
                    }
                    else if (why != null)
                    {
                        Fail(r, why);
                        job.AnyFailed = true;
                    }
                }
                if (job.ToPlace.Count == 0) { job.Stage = 1; job.StageTick = _tick; }
                return;
            }

            if (job.Stage == 1)
            {
                if (_tick - job.StageTick < VerifyTicks) return;
                bool waitMore = false;
                foreach (var p in job.Placed)
                {
                    if (p.Done) continue;
                    var s = MyEntities.GetEntityById(p.Rec.SuspensionId) as IMyMotorSuspension;
                    var wg = MyEntities.GetEntityById(p.WheelGridId) as IMyCubeGrid;
                    string why;
                    if (Verify(p.Rec, s, wg, out why))
                    {
                        p.Done = true;
                        KeepGround(p.Rec, s, p.WheelGridId);
                        _placing.Remove(p.Rec.SuspensionId);
                        _records.Remove(p.Rec.SuspensionId);
                        _manual.Remove(p.Rec.SuspensionId);
                        Stats.WheelsRestored++;
                        _follow.Add(new FollowEntry { WheelGridId = p.WheelGridId, SuspensionId = p.Rec.SuspensionId, UntilTick = _tick + Ticks(Config.FollowFlagsMinutes * 60) });
                        MarkDirty();
                        continue;
                    }
                    var top = wg != null ? FindTop(wg) : null;
                    if (!p.Retried && s != null && !s.Closed && top != null && !s.IsAttached)
                    {
                        p.Retried = true;
                        s.Attach(top, true);
                        waitMore = true;
                        continue;
                    }
                    // Could not attach properly: take the loose wheel away again and keep the record for later.
                    p.Done = true;
                    _placing.Remove(p.Rec.SuspensionId);
                    if (wg != null && !wg.Closed) wg.Close();
                    Stats.AttachFailures++;
                    Fail(p.Rec, why);
                    job.AnyFailed = true;
                }
                if (waitMore) { job.StageTick = _tick; return; }
                if (job.AnyFailed || RecordsIn(grids).Count > 0)
                {
                    EndJob(job, "a wheel could not go back on; the vehicle stays held and is tried again later");
                    return;
                }
                job.Stage = 2;
                job.StageTick = _tick;
                job.GroundDeadline = _tick + Ticks(Config.GroundWaitSeconds);
                return;
            }

            if (job.Stage == 2)
            {
                if (_tick < job.NextGroundCheck) return;
                job.NextGroundCheck = _tick + 15;
                if (RecordsIn(grids).Count > 0) { EndJob(job, null); return; }   // a wheel is still off (stowed again?)
                string why;
                if (GroundReady(job, grids, out why)) { job.Stage = 3; return; }
                if (_tick > job.GroundDeadline)
                {
                    Stats.GroundWaits++;
                    if (Stats.GroundWaits <= 20 || Stats.GroundWaits % 50 == 0)
                        Log.Warn("GwWheelStow: '" + job.Name + "' has its wheels back but stays held as a station for now: " + why + ". Trying again in 30 s.");
                    EndJob(job, why);
                }
                return;
            }

            if (job.Stage == 3)
            {
                if (_tick - _lastReleaseTick < Math.Max(1, Config.TicksBetweenVehicles)) return;
                if (RecordsIn(grids).Count > 0) { EndJob(job, null); return; }
                string notYet;
                if (!GroundReady(job, grids, out notYet)) { job.Stage = 2; job.NextGroundCheck = _tick + 15; return; }   // checked again right before letting go
                var mine = grids.Where(g => _held.ContainsKey(g.EntityId)).ToList();
                int stuck = 0;
                foreach (var g in mine)
                {
                    var h = _held[g.EntityId];
                    _held.Remove(g.EntityId);
                    _heldRetry.Remove(g.EntityId);
                    if (g.IsStatic) MyMultiplayer.RaiseEvent(g, x => x.OnConvertToDynamic);
                    if (g.IsStatic) { _held[g.EntityId] = h; stuck++; }     // the game refused: keep holding it
                }
                // The game's parking brake does not hold wheels attached while it was already on: a vehicle
                // parked facing downhill crept away after its wheels went back. Switching it off and on again
                // makes it hold every wheel (tested on the test server).
                foreach (var g in grids)
                    if (!Geometry.IsWheelGrid(g)) Geometry.ReapplyHandbrake(g);
                _lastReleaseTick = _tick;
                MarkDirty();
                EndJob(job, null);
                if (mine.Count > 0)
                {
                    Stats.VehiclesReleased++;
                    var m = new Monitor { Name = job.Name, Start = anchor.PositionComp.GetPosition(), UntilTick = _tick + 600, NextTick = _tick + 30 };
                    m.Grids.Add(anchor.EntityId);
                    foreach (var g in grids) if (g != anchor) m.Grids.Add(g.EntityId);
                    _monitors.Add(m);
                }
                Log.Info("GwWheelStow: wheels back on '" + job.Name + "' (" + job.Placed.Count + " wheels; " + (mine.Count - stuck) + " grids are ships again" +
                         (stuck > 0 ? ", " + stuck + " refused and stay held" : "") + ").");
            }
        }

        private void Fail(StowRecord r, string why)
        {
            r.Fails++;
            r.Problem = why ?? "";
            r.NextTryTick = _tick + RetryTicks * Math.Min(r.Fails, 10);
            MarkDirty();
            if (r.Fails <= 3 || r.Fails % 10 == 0)
                Log.Warn("GwWheelStow: a wheel of '" + r.GridName + "' could not go back on (" + why + ", try " + r.Fails + "); the vehicle stays held and is tried again later.");
        }

        // ---------------------------------------------------------------- one wheel

        private bool PlaceWheel(StowRecord r, out long wheelId, out string why)
        {
            wheelId = 0;
            why = null;
            var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
            if (s == null || s.Closed) { why = null; return false; }          // gone: the watchdog files it as an orphan
            if (s.Top != null || s.IsAttached)
            {
                // Somebody put a wheel on by hand: the stowed one is not needed any more.
                _records.Remove(r.SuspensionId);
                _manual.Remove(r.SuspensionId);
                MarkDirty();
                return false;
            }
            var body = s.CubeGrid as MyCubeGrid;
            if (body == null || ConcealmentBridge.LooksConcealed(body)) { why = "the vehicle is hidden"; return false; }

            var world = Geometry.FromArray(r.Rel) * s.WorldMatrix;
            if (r.WheelBox != null && r.WheelBox.Length == 6)
            {
                // Is anything in the wheel's space now that was not there when it came off?
                var wbox = Geometry.WorldBox(r.WheelBox, world);
                var own = new HashSet<long>(GroupOf(body).Select(x => x.EntityId));
                var now = Geometry.Footprint(r.WheelBox, world, own, _conceal.HiddenNear(wbox, _tick, null));
                foreach (var kv in now)
                {
                    if (kv.Value < 0) continue;
                    long before = 0;
                    foreach (var o in r.Occ) if (o.Length == 2 && o[0] == kv.Key) before = o[1];
                    if (kv.Value > before)
                    {
                        var other = MyEntities.GetEntityById(kv.Key) as MyCubeGrid;
                        Stats.Obstructed++;
                        why = "something is in the wheel's place (" + (other?.DisplayName ?? "a grid") + ")";
                        return false;
                    }
                }
            }

            var ob = (MyObjectBuilder_CubeGrid)r.Wheel.Clone();
            ob.PositionAndOrientation = new MyPositionAndOrientation(world);
            ob.LinearVelocity = Vector3.Zero;
            ob.AngularVelocity = Vector3.Zero;
            ob.IsStatic = false;
            ob.DestructibleBlocks = body.DestructibleBlocks;
            ob.Editable = body.Editable;
            if (ob.CubeBlocks != null)
                foreach (var b in ob.CubeBlocks)
                {
                    var tb = b as MyObjectBuilder_AttachableTopBlockBase;
                    if (tb != null) tb.ParentEntityId = 0;      // attached below, not by the game's own search
                }

            // Keep the old ids when they are still free (so anything that remembers the wheel still finds it).
            bool free = ob.EntityId != 0 && !MyEntities.EntityExists(ob.EntityId);
            if (free && ob.CubeBlocks != null)
                foreach (var b in ob.CubeBlocks)
                    if (b.EntityId != 0 && MyEntities.EntityExists(b.EntityId)) { free = false; break; }
            if (!free) MyAPIGateway.Entities.RemapObjectBuilder(ob);

            var ent = MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(ob) as IMyCubeGrid;
            if (ent == null) { why = "the game could not rebuild the wheel"; return false; }
            var top = FindTop(ent);
            if (top == null) { ent.Close(); why = "the rebuilt wheel has no wheel block"; return false; }
            s.Attach(top, true);
            wheelId = ent.EntityId;
            return true;
        }

        private static IMyAttachableTopBlock FindTop(IMyCubeGrid g)
        {
            var list = new List<IMySlimBlock>();
            g.GetBlocks(list, b => b.FatBlock is IMyAttachableTopBlock);
            return list.Count > 0 ? (IMyAttachableTopBlock)list[0].FatBlock : null;
        }

        // Attached to the right suspension, physically linked, and where it was.
        private static bool Verify(StowRecord r, IMyMotorSuspension s, IMyCubeGrid wg, out string why)
        {
            why = null;
            if (s == null || s.Closed) { why = "the suspension is gone"; return false; }
            if (wg == null || wg.Closed) { why = "the wheel was removed"; return false; }
            if (!s.IsAttached || s.Top == null || s.Top.CubeGrid != wg) { why = "the wheel did not attach"; return false; }
            bool couldCheck;
            if (!Geometry.HasPhysicalLink(s, out couldCheck)) { why = "the wheel attached without a physical link"; return false; }
            if (r.RelCenter != null && r.RelCenter.Length == 3)
            {
                double along, sideways;
                Geometry.Offset(s, s.Top, r.RelCenter, out along, out sideways);
                if (sideways > 0.5 || Math.Abs(along) > 4) { why = "the wheel is out of place (" + sideways.ToString("0.00") + " m sideways)"; return false; }
            }
            return true;
        }

        // Before a vehicle may drive again: nothing next to it hidden by Concealment, every wheel that stood on
        // the planet finds the planet again, every wheel that stood on a station finds it, and at least one
        // wheel touches something.
        private bool GroundReady(RestoreJob job, List<MyCubeGrid> grids, out string why)
        {
            why = null;
            var ids = new HashSet<long>(grids.Select(g => g.EntityId));
            if (HiddenFloors(grids).Count > 0)
            {
                why = "a station next to it is hidden by Concealment";
                // Auto stow off (or an admin asked): show it through Concealment; otherwise Concealment shows it
                // when a player comes near.
                bool show = (!Config.AutoStow || job.Urgent) && _conceal.CanReveal && RevealBudget();
                string why2;
                if (show && !RevealForWork(grids, true, out why2)) why += " (" + why2 + ")";
                return false;   // checked again in a moment
            }
            if (grids.Any(g => g.IsStatic && !_held.ContainsKey(g.EntityId))) return true;   // a station holds it anyway

            var wheels = grids.Where(Geometry.IsWheelGrid).ToList();
            bool inGravity = false, anyHit = false;
            var result = new Dictionary<long, int>();
            foreach (var w in wheels)
            {
                if (MyGravityProviderSystem.CalculateNaturalGravityInPoint(w.PositionComp.WorldAABB.Center).LengthSquared() > 0.01f) inGravity = true;
                long gid;
                int ground = Geometry.Probe(w, ids, out gid);
                result[w.EntityId] = ground;
                if (ground != Geometry.GroundNone) anyHit = true;
            }
            if (!inGravity) return true;
            foreach (var e in job.Expects)
            {
                int now;
                if (e.WheelGridId == 0 || !result.TryGetValue(e.WheelGridId, out now)) continue;
                if (e.Ground == Geometry.GroundVoxel && now == Geometry.GroundNone) { why = "the planet's ground under a wheel is not loaded yet"; return false; }
                if (e.Ground == Geometry.GroundVoxel && now == Geometry.GroundMoving) { why = "a ship or vehicle is now under a wheel"; return false; }
                if (e.Ground == Geometry.GroundStation && now == Geometry.GroundNone && MyEntities.EntityExists(e.GroundGridId))
                { why = "the station under a wheel is not solid yet"; return false; }
            }
            if (!anyHit) { why = "no wheel touches the ground yet"; return false; }
            return true;
        }

        // ---------------------------------------------------------------- safety nets

        // Every 10 ticks: a held grid somebody turned back into a ship gets its wheels at once; a held grid or
        // suspension that disappeared is filed as an orphan (its vehicle may come back by cut and paste).
        private void Watchdog()
        {
            string now = DateTime.UtcNow.ToString("o");
            foreach (var h in _held.Values.ToList())
            {
                var g = MyEntities.GetEntityById(h.GridId) as MyCubeGrid;
                if (g == null || g.Closed || g.MarkedForClose)
                {
                    _held.Remove(h.GridId);
                    h.OrphanUtc = now;
                    _heldOrphans.Add(h);
                    MarkDirty();
                    continue;
                }
                if (ConcealmentBridge.LooksConcealed(g)) continue;      // looked at again once Concealment shows it
                if (!g.IsStatic && !InJob(g.EntityId))
                {
                    _held.Remove(h.GridId);
                    MarkDirty();
                    var grids = GroupOf(g);
                    var recs = RecordsIn(grids);
                    Log.Warn("GwWheelStow: '" + h.Name + "' was turned back into a ship by something else" + (recs.Count > 0 ? "; putting its " + recs.Count + " wheels on now." : "."));
                    if (recs.Count > 0) StartJob(grids, recs, true, 0);
                }
            }
            if (_tick % 60 != 0) return;
            foreach (var r in _records.Values.ToList())
            {
                if (_placing.Contains(r.SuspensionId)) continue;
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                if (s == null || s.Closed)
                {
                    _records.Remove(r.SuspensionId);
                    _manual.Remove(r.SuspensionId);
                    r.OrphanUtc = now;
                    _orphans.Add(r);
                    MarkDirty();
                    continue;
                }
                if (s.Top != null || s.IsAttached)
                {
                    _records.Remove(r.SuspensionId);
                    _manual.Remove(r.SuspensionId);
                    MarkDirty();
                    Log.Info("GwWheelStow: a suspension on '" + r.GridName + "' got a wheel by other means; its stowed wheel is no longer needed.");
                    continue;
                }
                var g = s.CubeGrid as MyCubeGrid;
                if (g != null && !g.IsStatic && !InJob(g.EntityId) && !ConcealmentBridge.LooksConcealed(g))
                {
                    var grids = GroupOf(g);
                    Log.Warn("GwWheelStow: '" + r.GridName + "' is a ship again but has stowed wheels; putting them on now.");
                    StartJob(grids, RecordsIn(grids), true, 0);
                }
            }
        }

        // Remembers, on the held grid the suspension belongs to, what a wheel that is back on stood on.
        private void KeepGround(StowRecord r, IMyMotorSuspension s, long wheelGridId)
        {
            HeldGrid h;
            if (s == null || s.CubeGrid == null || !_held.TryGetValue(s.CubeGrid.EntityId, out h)) return;
            if (h.Grounds == null) h.Grounds = new List<long[]>();
            h.Grounds.RemoveAll(k => k.Length != 4 || k[0] == r.SuspensionId);
            h.Grounds.Add(new[] { r.SuspensionId, wheelGridId, (long)r.Ground, r.GroundGridId });
        }

        // A grid of the vehicle got a new id (pasted, or loaded from a hangar): blocks it had in a wheel's
        // space are its own, not something new in the way.
        private void RemapOcc(long oldId, long newId)
        {
            if (oldId == 0 || oldId == newId) return;
            foreach (var r in _records.Values.Concat(_orphans))
                if (r.Occ != null)
                    foreach (var o in r.Occ)
                        if (o.Length == 2 && o[0] == oldId) o[0] = newId;
        }

        // A vehicle that comes back by cut and paste or from a hangar gets new ids. Its stowed wheels are found
        // again by grid name, suspension position and suspension type.
        private void MatchOrphans()
        {
            if (_orphans.Count == 0 && _heldOrphans.Count == 0)
            {
                long ig; while (_newGrids.TryDequeue(out ig)) { }
                return;
            }
            long id;
            var fresh = new List<MyCubeGrid>();
            while (_newGrids.TryDequeue(out id))
            {
                var g = MyEntities.GetEntityById(id) as MyCubeGrid;
                if (g != null && !g.Closed && !g.IsPreview) fresh.Add(g);
            }
            foreach (var g in fresh)
            {
                var name = g.DisplayName ?? "";
                int matched = 0;
                var batches = new HashSet<long>();
                foreach (var r in _orphans.Where(o => o.GridName == name && o.SusPos != null && o.SusPos.Length == 3).ToList())
                {
                    var slim = g.GetCubeBlock(new Vector3I(r.SusPos[0], r.SusPos[1], r.SusPos[2]));
                    var s = slim?.FatBlock as IMyMotorSuspension;
                    if (s == null || s.Top != null || s.IsAttached || _records.ContainsKey(s.EntityId)) continue;
                    if ((s.BlockDefinition.SubtypeId ?? "") != r.SusSubtype) continue;
                    _orphans.Remove(r);
                    r.OrphanUtc = "";
                    r.SuspensionId = s.EntityId;
                    long oldBody = r.BodyGridId;
                    r.BodyGridId = g.EntityId;
                    if (r.Occ != null)
                        foreach (var o in r.Occ)
                            if (o.Length == 2 && o[0] == oldBody) o[0] = g.EntityId;
                    r.NextTryTick = 0;
                    _records[s.EntityId] = r;
                    batches.Add(r.Batch);
                    matched++;
                }
                if (matched == 0) continue;
                var group = GroupOf(g);
                foreach (var h in _heldOrphans.Where(x => batches.Contains(x.Batch)).ToList())
                {
                    var hit = group.FirstOrDefault(x => x.IsStatic && !_held.ContainsKey(x.EntityId) && (x.DisplayName ?? "") == h.Name && x.BlocksCount == h.Blocks);
                    if (hit == null) continue;
                    _heldOrphans.Remove(h);
                    h.OrphanUtc = "";
                    RemapOcc(h.GridId, hit.EntityId);
                    h.GridId = hit.EntityId;
                    _held[hit.EntityId] = h;
                }
                MarkDirty();
                Log.Info("GwWheelStow: found '" + name + "' again (pasted or loaded with new ids); " + matched + " stowed wheels belong to it again.");
            }
        }

        private void ExpireOrphans()
        {
            var cutoff = DateTime.UtcNow.AddDays(-Math.Max(0.1, Config.OrphanDays));
            int a = _orphans.RemoveAll(r => Old(r.OrphanUtc, cutoff));
            int b = _heldOrphans.RemoveAll(h => Old(h.OrphanUtc, cutoff));
            if (a + b > 0) { MarkDirty(); Log.Info("GwWheelStow: forgot " + a + " stowed wheels whose vehicle has been gone for " + Config.OrphanDays + " days."); }
        }

        private static bool Old(string utc, DateTime cutoff)
        {
            DateTime t;
            return DateTime.TryParse(utc, null, System.Globalization.DateTimeStyles.RoundtripKind, out t) && t.ToUniversalTime() < cutoff;
        }

        // For a while after a wheel goes back on, its damage/edit flags follow the vehicle's.
        private void FollowFlags()
        {
            for (int i = _follow.Count - 1; i >= 0; i--)
            {
                var f = _follow[i];
                var wg = MyEntities.GetEntityById(f.WheelGridId) as MyCubeGrid;
                var s = MyEntities.GetEntityById(f.SuspensionId) as IMyMotorSuspension;
                if (_tick > f.UntilTick || wg == null || wg.Closed || s == null || s.Closed) { _follow.RemoveAt(i); continue; }
                var body = s.CubeGrid as MyCubeGrid;
                if (body == null || s.Top == null || s.Top.CubeGrid != wg) continue;
                if (wg.DestructibleBlocks != body.DestructibleBlocks) wg.DestructibleBlocks = body.DestructibleBlocks;
                if (wg.Editable != body.Editable) wg.Editable = body.Editable;
            }
        }

        // For 10 s after a vehicle drives again: if it shoots off (something went wrong), stop it once and log where.
        private void RunMonitors()
        {
            for (int i = _monitors.Count - 1; i >= 0; i--)
            {
                var m = _monitors[i];
                if (_tick < m.NextTick) continue;
                m.NextTick = _tick + 30;
                if (_tick > m.UntilTick) { _monitors.RemoveAt(i); continue; }
                var first = MyEntities.GetEntityById(m.Grids[0]) as MyCubeGrid;
                if (first != null && !m.Warned && Vector3D.Distance(first.PositionComp.GetPosition(), m.Start) > 5)
                {
                    m.Warned = true;
                    Stats.LaunchWarnings++;
                    var q = first.PositionComp.GetPosition();
                    Log.Warn("GwWheelStow: '" + m.Name + "' moved " + Vector3D.Distance(q, m.Start).ToString("0.0") + " m within 10 s of getting its wheels back. GPS:" +
                             m.Name + ":" + q.X.ToString("0") + ":" + q.Y.ToString("0") + ":" + q.Z.ToString("0") + ":");
                }
                foreach (var id in m.Grids)
                {
                    var g = MyEntities.GetEntityById(id) as MyCubeGrid;
                    if (g == null || g.Closed || g.IsStatic || g.Physics == null) continue;
                    if (g.Physics.LinearVelocity.Length() < 20f || m.Warned) continue;
                    m.Warned = true;
                    Stats.LaunchWarnings++;
                    bool piloted = g.GetFatBlocks().OfType<IMyShipController>().Any(c => c.IsUnderControl);
                    if (!piloted)
                        foreach (var x in m.Grids.Select(k => MyEntities.GetEntityById(k) as MyCubeGrid).Where(x => x != null && !x.IsStatic && x.Physics != null))
                            x.Physics.SetSpeeds(Vector3.Zero, Vector3.Zero);
                    var p = g.PositionComp.GetPosition();
                    Log.Warn("GwWheelStow: '" + m.Name + "' moved fast (" + g.Physics.LinearVelocity.Length().ToString("0") + " m/s) right after getting its wheels back" +
                             (piloted ? " (someone is driving it)" : "; it was stopped") + ". GPS:" + m.Name + ":" + p.X.ToString("0") + ":" + p.Y.ToString("0") + ":" + p.Z.ToString("0") + ":");
                }
            }
        }

        // ---------------------------------------------------------------- commands

        // Admin command: put wheels back within radius of pos (pos null: everywhere). Rate limits still apply.
        // Vehicles Concealment hides are shown through it a few at a time (see ScanForRestore).
        public int RestoreNear(Vector3D? pos, double radius)
        {
            int hidden;
            return RestoreNear(pos, radius, out hidden);
        }

        public int RestoreNear(Vector3D? pos, double radius, out int hiddenVehicles)
        {
            hiddenVehicles = 0;
            var seen = new HashSet<long>();
            int wheels = 0;
            foreach (var g in RootGrids().ToList())
            {
                if (seen.Contains(g.EntityId)) continue;
                var grids = GroupOf(g);
                foreach (var x in grids) seen.Add(x.EntityId);
                if (pos.HasValue && Geometry.DistanceTo(Box(grids), pos.Value) > radius) continue;
                var recs = RecordsIn(grids);
                foreach (var r in recs) { _manual.Remove(r.SuspensionId); r.NextTryTick = 0; }
                foreach (var x in grids) _heldRetry.Remove(x.EntityId);
                if (grids.Any(x => InJob(x.EntityId))) continue;
                if (grids.Any(ConcealmentBridge.LooksConcealed))
                {
                    foreach (var x in grids) _revealWanted.Add(x.EntityId);
                    hiddenVehicles++;
                    wheels += recs.Count;
                    continue;
                }
                StartJob(grids, recs, false, pos.HasValue ? Geometry.DistanceTo(Box(grids), pos.Value) : 0);
                wheels += recs.Count;
            }
            return wheels;
        }

        // Start-up check: drops what no longer fits the loaded world.
        private void Reconcile(bool log)
        {
            string now = DateTime.UtcNow.ToString("o");
            int gone = 0, haveWheel = 0, heldGone = 0, ships = 0;
            foreach (var r in _records.Values.ToList())
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                if (s == null || s.Closed) { _records.Remove(r.SuspensionId); r.OrphanUtc = now; _orphans.Add(r); gone++; continue; }
                if (s.Top != null || s.IsAttached) { _records.Remove(r.SuspensionId); haveWheel++; }
            }
            foreach (var h in _held.Values.ToList())
            {
                var g = MyEntities.GetEntityById(h.GridId) as MyCubeGrid;
                if (g == null || g.Closed) { _held.Remove(h.GridId); h.OrphanUtc = now; _heldOrphans.Add(h); heldGone++; continue; }
                if (!g.IsStatic) { _held.Remove(h.GridId); ships++; }
            }
            if (log && gone + haveWheel + heldGone + ships > 0)
                Log.Info("GwWheelStow: start-up check: " + gone + " stowed wheels and " + heldGone + " held grids belong to vehicles that are not in the world (kept " +
                         Config.OrphanDays + " days in case they come back), " + haveWheel + " suspensions already have a wheel, " + ships + " held grids are already ships.");
            MarkDirty();
        }
    }
}
