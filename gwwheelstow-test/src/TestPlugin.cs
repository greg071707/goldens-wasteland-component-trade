// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using GwWheelStow;
using Newtonsoft.Json;
using NLog;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using Torch;
using Torch.API;
using Torch.API.Managers;
using VRage;
using VRage.Game;
using VRage.Game.Entity;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;

namespace GwWheelStowTest
{
    // Test harness for GwWheelStow, run only on a throwaway CI test server (never on a real one).
    // Phase 1 spawns wheeled vehicles on a planet and tests stow/restore, rate limits, nearest-first order,
    // the watchdog and the obstruction check, then saves and kills the server (a crash). Phase 2 checks the
    // held vehicles came back from the save exactly, then puts every wheel back and saves. Phase 3 runs with
    // the real Concealment plugin (downloaded by the workflow, used only through its public members): hidden
    // vehicles are stowed, hidden again, shown and restored, and the removal procedure works while hidden.
    public class TestPlugin : TorchPluginBase
    {
        private static readonly Logger Log = LogManager.GetLogger("GWTEST");
        private string _dir;
        private int _phase = 1;
        private long _tick, _wake, _deadline;
        private IEnumerator<int> _script;
        private bool _done;
        private readonly List<string> _results = new List<string>();
        private int _fails;
        private readonly List<Vector3D> _watch = new List<Vector3D>();
        private readonly List<Vehicle> _vehicles = new List<Vehicle>();

        private class Vehicle
        {
            public string Name = "";
            public long Anchor;
            public int Susp;
            public Vector3D Pos;
            public bool Settled;
            public int Ground;
        }

        private class Expectation
        {
            public string Name; public long Anchor; public double[] Pos; public int Susp;
        }

        private class Expectations
        {
            public int Records; public int Held; public List<Expectation> Vehicles = new List<Expectation>();
        }

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            _dir = Path.Combine(StoragePath, "GwWheelStowTest");
            Directory.CreateDirectory(_dir);
            var pf = Path.Combine(_dir, "phase.txt");
            if (File.Exists(pf)) int.TryParse(File.ReadAllText(pf).Trim(), out _phase);
            Log.Info("GWTEST loaded, phase " + _phase);
        }

        public override void Update()
        {
            if (_done || MySession.Static == null || !MySession.Static.Ready) return;
            _tick++;
            if (_script == null)
            {
                _script = (_phase == 1 ? Phase1() : _phase == 2 ? Phase2() : Phase3()).GetEnumerator();
                _deadline = _tick + 60 * 60 * 20;
            }
            if (_tick > _deadline) { Fail("the test ran out of time"); Finish(); return; }
            if (_tick < _wake) return;
            bool more;
            try { more = _script.MoveNext(); }
            catch (Exception e) { Fail("exception: " + e); more = false; }
            if (!more) { Finish(); return; }
            _wake = _tick + Math.Max(1, _script.Current);
        }

        // ---------------------------------------------------------------- reporting

        private bool Check(bool ok, string what)
        {
            var line = (ok ? "PASS " : "FAIL ") + what;
            _results.Add(line);
            if (ok) Log.Info("GWTEST " + line); else { _fails++; Log.Error("GWTEST " + line); }
            return ok;
        }

        private void Fail(string what) { Check(false, what); }

        private void Finish()
        {
            if (_done) return;
            _done = true;
            var summary = "GWTEST RESULT phase " + _phase + ": " + (_fails == 0 ? "PASS" : "FAIL (" + _fails + " failed)") + ", " + _results.Count + " checks";
            Log.Info(summary);
            try { File.AppendAllLines(Path.Combine(_dir, "results.txt"), _results.Concat(new[] { summary })); } catch (Exception) { }
            if (_fails > 0) try { File.WriteAllText(Path.Combine(_dir, "failed.txt"), "1"); } catch (Exception) { }
            Exit();
        }

        private static void Exit()
        {
            LogManager.Flush();
            System.Threading.Thread.Sleep(500);
            Process.GetCurrentProcess().Kill();
        }

        // ---------------------------------------------------------------- helpers

        private static MyCubeGrid G(long id) { return MyEntities.GetEntityById(id) as MyCubeGrid; }

        private static List<MyCubeGrid> Group(Vehicle v)
        {
            var g = G(v.Anchor);
            return g == null ? new List<MyCubeGrid>() : WheelStowPlugin.GroupOf(g);
        }

        private static bool Held(Vehicle v) { return WheelStowPlugin.IsHeld(v.Anchor); }

        private static int WheelGrids(Vehicle v) { return Group(v).Count(Geometry.IsWheelGrid); }

        private static int Attached(Vehicle v)
        {
            int n = 0;
            foreach (var g in Group(v))
                foreach (var b in g.GetFatBlocks())
                {
                    var s = b as IMyMotorSuspension;
                    bool could;
                    if (s != null && s.IsAttached && s.Top != null && Geometry.HasPhysicalLink(s, out could)) n++;
                }
            return n;
        }

        private static double Moved(Vehicle v)
        {
            var g = G(v.Anchor);
            return g == null ? 9999 : Vector3D.Distance(g.PositionComp.GetPosition(), v.Pos);
        }

        private static double Speed(Vehicle v)
        {
            double m = 0;
            foreach (var g in Group(v))
                if (!g.IsStatic && g.Physics != null) m = Math.Max(m, g.Physics.LinearVelocity.Length());
            return m;
        }

        // Same test as the plugin: every non-station grid except the wheels is still (speed squared <= 1e-5).
        private static bool Still(Vehicle v)
        {
            foreach (var g in Group(v))
            {
                if (g.IsStatic || Geometry.IsWheelGrid(g)) continue;
                if (g.Physics == null) return false;
                if (g.Physics.LinearVelocity.LengthSquared() > 1e-5f || g.Physics.AngularVelocity.LengthSquared() > 1e-5f) return false;
            }
            return G(v.Anchor) != null;
        }

        // Wheels that have planet or station ground right under them (the vehicle stands on its wheels).
        private static int OnGround(Vehicle v)
        {
            var grids = Group(v);
            var ids = new HashSet<long>(grids.Select(x => x.EntityId));
            int n = 0;
            foreach (var g in grids)
            {
                if (!Geometry.IsWheelGrid(g)) continue;
                long hit;
                int ground = Geometry.Probe(g, ids, out hit);
                if (ground == Geometry.GroundVoxel || ground == Geometry.GroundStation) n++;
            }
            return n;
        }

        // Suspensions of the vehicle that have a wheel on them right now (attached or not).
        private static int WheelsOn(Vehicle v)
        {
            int n = 0;
            foreach (var g in Group(v))
                foreach (var b in g.GetFatBlocks())
                {
                    var s = b as IMyMotorSuspension;
                    if (s != null && s.Top != null) n++;
                }
            return n;
        }

        // Stowed wheels whose suspension is on this vehicle.
        private static int RecordsOf(Vehicle v)
        {
            var ids = new HashSet<long>(Group(v).Select(x => x.EntityId));
            int n = 0;
            foreach (var r in P.Records)
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                if (s != null && s.CubeGrid != null && ids.Contains(s.CubeGrid.EntityId)) n++;
            }
            return n;
        }

        // Counted by the test itself, not by the plugin: wheels that appeared (+) or disappeared (-) on the
        // test vehicles, per tick. MaxPerWindow gives the most in any window of that many ticks.
        private class WheelCounter
        {
            public readonly List<KeyValuePair<long, int>> Added = new List<KeyValuePair<long, int>>();
            public readonly List<KeyValuePair<long, int>> Removed = new List<KeyValuePair<long, int>>();
            private readonly Dictionary<Vehicle, int> _last = new Dictionary<Vehicle, int>();

            public void Sample(IEnumerable<Vehicle> vehicles, long tick)
            {
                foreach (var v in vehicles)
                {
                    int on = WheelsOn(v), before;
                    if (_last.TryGetValue(v, out before))
                    {
                        if (on > before) Added.Add(new KeyValuePair<long, int>(tick, on - before));
                        if (on < before) Removed.Add(new KeyValuePair<long, int>(tick, before - on));
                    }
                    _last[v] = on;
                }
            }

            public static int MaxPerWindow(List<KeyValuePair<long, int>> events, int ticks)
            {
                int best = 0, sum = 0, i = 0;
                for (int j = 0; j < events.Count; j++)
                {
                    sum += events[j].Value;
                    while (events[i].Key <= events[j].Key - ticks) { sum -= events[i].Value; i++; }
                    best = Math.Max(best, sum);
                }
                return best;
            }
        }

        private void CheckRestoreRate(string test, WheelCounter wc)
        {
            int perTick = WheelCounter.MaxPerWindow(wc.Added, 1), perSecond = WheelCounter.MaxPerWindow(wc.Added, 60);
            int total = wc.Added.Sum(x => x.Value);
            Check(perTick <= P.Config.MaxWheelsPerTick, test + " counted by the test: never more than " + P.Config.MaxWheelsPerTick + " wheels back in one tick (most " + perTick + ", " + total + " wheels)");
            Check(perSecond <= P.Config.MaxWheelsPerSecond, test + " counted by the test: never more than " + P.Config.MaxWheelsPerSecond + " wheels back in any one second (most " + perSecond + ")");
        }

        private void CheckStowRate(string test, WheelCounter wc, IEnumerable<Vehicle> vehicles)
        {
            int perSecond = WheelCounter.MaxPerWindow(wc.Removed, 60);
            int biggest = vehicles.Select(v => v.Susp).DefaultIfEmpty(0).Max();
            int limit = Math.Max(P.Config.MaxStowWheelsPerSecond, biggest);
            Check(perSecond <= limit, test + " counted by the test: never more than " + limit + " wheels off in any one second (most " + perSecond + ", " + wc.Removed.Sum(x => x.Value) + " wheels)");
        }

        private static string Problems()
        {
            var list = P.Records.Where(r => !string.IsNullOrEmpty(r.Problem)).Select(r => r.GridName + ": " + r.Problem).Distinct().Take(10).ToList();
            return list.Count == 0 ? "no problems listed" : string.Join("; ", list);
        }

        private static Vector3D Pos(Vehicle v) { var g = G(v.Anchor); return g == null ? Vector3D.Zero : g.PositionComp.GetPosition(); }

        private static WheelStowPlugin P { get { return WheelStowPlugin.Instance; } }

        private void Configure(bool autoStow)
        {
            var c = P.Config;
            c.AutoStow = autoStow;
            c.PlayerOwnedOnly = false;      // spawned test vehicles have no player owner
            c.StowDelaySeconds = 4;
            c.StowScanSeconds = 2;
            c.RestoreScanSeconds = 1;
            c.StowOnStartup = false;
            c.MaxStowWheelsPerSecond = 12;  // low, so the 44 test wheels need several seconds and the limit is exercised
            P.SaveConfig();
            WheelStowPlugin.ExtraWatchers = () => new List<Vector3D>(_watch);
        }

        private string Status()
        {
            var s = P.Stats;
            return "stowed " + P.StowedCount + ", held " + P.HeldCount + ", jobs " + P.JobCount + ", max/tick " + s.MaxWheelsInOneTick + ", max/s " + s.MaxWheelsInOneSecond +
                   ", restored " + s.WheelsRestored + ", attach failures " + s.AttachFailures + ", blocked " + s.Obstructed + ", ground waits " + s.GroundWaits + ", launch warnings " + s.LaunchWarnings;
        }

        // ---------------------------------------------------------------- phase 1

        private IEnumerable<int> Phase1()
        {
            yield return 60 * 15;
            if (!Check(P != null && P.Ready, "GwWheelStow is running")) yield break;
            Configure(false);

            foreach (var w in SpawnAll()) yield return w;
            if (_spawnError != null) { Fail("spawning test vehicles: " + _spawnError); yield break; }
            Log.Info("GWTEST spawned " + _vehicles.Count + " vehicles: " + string.Join(", ", _vehicles.Select(v => v.Name)));

            for (int i = 0; i < 120; i++) { yield return 60; if (i >= 10 && _vehicles.All(Still)) break; }
            yield return 120;
            foreach (var v in _vehicles)
            {
                v.Settled = Still(v);
                v.Susp = Attached(v);
                v.Ground = OnGround(v);
                v.Pos = Pos(v);
                Log.Info("GWTEST vehicle " + v.Name + ": still " + v.Settled + ", wheels attached " + v.Susp + ", wheels on the ground " + v.Ground + ", grids " + Group(v).Count);
            }
            var ok = _vehicles.Where(v => v.Settled && v.Susp >= 2 && v.Ground >= 2).ToList();
            if (!Check(ok.Count >= 4, "at least 4 vehicles parked still on their wheels (" + ok.Count + " of " + _vehicles.Count + ")")) yield break;
            int totalWheels = ok.Sum(v => v.Susp);
            Log.Info("GWTEST testing with " + ok.Count + " vehicles, " + totalWheels + " wheels: " + string.Join(", ", ok.Select(v => v.Name + " (" + v.Susp + ")")));

            // T1: admin stow and restore of one vehicle.
            var a = ok[0];
            Log.Info("GWTEST T1 " + P.StowNear(a.Pos, 3));
            yield return 10;
            Check(Held(a), "T1 the stowed vehicle is held as a station");
            Check(WheelGrids(a) == 0, "T1 all its wheels are off (" + WheelGrids(a) + " left)");
            Check(RecordsOf(a) == a.Susp, "T1 one record per wheel (" + RecordsOf(a) + " for " + a.Susp + ")");
            yield return 180;
            Check(Moved(a) < 0.05, "T1 it did not move while held (" + Moved(a).ToString("0.000") + " m)");
            P.OnGameThread(() => P.RestoreNear(a.Pos, 10));
            for (int i = 0; i < 60 && Held(a); i++) yield return 30;
            Check(!Held(a), "T1 restorehere released it");
            yield return 180;
            Check(Attached(a) == a.Susp, "T1 every wheel is back, attached and physically linked (" + Attached(a) + " of " + a.Susp + ")");
            Check(Moved(a) < 0.6, "T1 it sits where it was (" + Moved(a).ToString("0.00") + " m)");
            Check(Speed(a) < 0.5, "T1 it is not moving (" + Speed(a).ToString("0.00") + " m/s)");
            a.Pos = Pos(a);

            // T2: automatic stowing of every parked vehicle (nobody near).
            _watch.Clear();
            P.Config.AutoStow = true;
            var wc2 = new WheelCounter();
            wc2.Sample(ok, _tick);
            for (int t = 0; t < 60 * 150; t++) { yield return 1; wc2.Sample(ok, _tick); if (t % 30 == 0 && ok.All(Held)) break; }
            Check(ok.All(Held), "T2 auto stow held every parked vehicle (" + ok.Count(Held) + " of " + ok.Count + ") - " + Status());
            CheckStowRate("T2", wc2, ok);
            Check(P.Stats.MaxStowWheelsInOneSecond <= Math.Max(P.Config.MaxStowWheelsPerSecond, ok.Max(v => v.Susp)),
                  "T2 the plugin's own count: at most " + P.Config.MaxStowWheelsPerSecond + " wheels off per second (most " + P.Stats.MaxStowWheelsInOneSecond + ")");
            Check(ok.All(v => WheelGrids(v) == 0), "T2 their wheels are off");
            Check(ok.Sum(RecordsOf) == totalWheels, "T2 " + ok.Sum(RecordsOf) + " wheels stowed of " + totalWheels);
            yield return 120;
            Check(ok.All(v => Moved(v) < 0.05), "T2 no held vehicle moved (max " + ok.Max(v => Moved(v)).ToString("0.000") + " m)");

            // T3: a player comes near: wheels come back a few at a time, nearest vehicle first.
            var watchPos = ok[0].Pos;
            _watch.Add(watchPos);
            var firstWheel = new Dictionary<Vehicle, long>();
            var released = new Dictionary<Vehicle, long>();
            double worstSpeed = 0;
            var wc3 = new WheelCounter();
            wc3.Sample(ok, _tick);
            for (int t = 0; t < 60 * 180; t++)
            {
                yield return 1;
                wc3.Sample(ok, _tick);
                foreach (var v in ok)
                {
                    if (!firstWheel.ContainsKey(v) && WheelsOn(v) > 0) firstWheel[v] = _tick;
                    if (!released.ContainsKey(v) && !Held(v)) released[v] = _tick;
                    if (released.ContainsKey(v) && _tick - released[v] < 600) worstSpeed = Math.Max(worstSpeed, Speed(v));
                }
                if (released.Count == ok.Count && released.Values.All(r => _tick - r > 600)) break;
            }
            Check(released.Count == ok.Count, "T3 every vehicle got its wheels back (" + released.Count + " of " + ok.Count + ") - " + Status() + " - " + Problems());
            Check(P.Stats.MaxWheelsInOneTick <= P.Config.MaxWheelsPerTick, "T3 never more than " + P.Config.MaxWheelsPerTick + " wheels in one tick (most: " + P.Stats.MaxWheelsInOneTick + ")");
            Check(P.Stats.MaxWheelsInOneSecond <= P.Config.MaxWheelsPerSecond, "T3 never more than " + P.Config.MaxWheelsPerSecond + " wheels in one second (most: " + P.Stats.MaxWheelsInOneSecond + ")");
            CheckRestoreRate("T3", wc3);
            if (firstWheel.Count == ok.Count)
            {
                var order = ok.OrderBy(v => firstWheel[v]).ToList();
                Log.Info("GWTEST T3 order of first wheel: " + string.Join(", ", order.Select(v => v.Name + " @" + Vector3D.Distance(v.Pos, watchPos).ToString("0") + "m t+" + (firstWheel[v] - firstWheel[order[0]]))));
                int inversions = 0;
                foreach (var x in ok)
                    foreach (var y in ok)
                        if (firstWheel[x] < firstWheel[y] && Vector3D.Distance(x.Pos, watchPos) > Vector3D.Distance(y.Pos, watchPos) + 1) inversions++;
                Check(inversions == 0, "T3 wheels came back nearest vehicle first (" + inversions + " out of order)");
                // Every wheel of the earlier vehicles went on before the last vehicle's first wheel, so that took at least
                // (wheels before it - one second's allowance) / per-second limit, and (wheels before it) / per-tick limit ticks.
                long spread = firstWheel.Values.Max() - firstWheel.Values.Min();
                int before = totalWheels - order[order.Count - 1].Susp;
                double minTicks = Math.Max(60.0 * (before - P.Config.MaxWheelsPerSecond) / P.Config.MaxWheelsPerSecond, (double)before / P.Config.MaxWheelsPerTick - 1) - 2;
                Check(spread >= minTicks, "T3 the wheels were spread over time, not all at once (" + totalWheels + " wheels; first to last vehicle " +
                      (spread / 60.0).ToString("0.00") + " s, at least " + (Math.Max(0, minTicks) / 60.0).ToString("0.00") + " s expected)");
            }
            else Fail("T3 some vehicles never got a wheel (" + firstWheel.Count + " of " + ok.Count + ")");
            if (released.Count == ok.Count)
            {
                var rel = ok.OrderBy(v => released[v]).ToList();
                Log.Info("GWTEST T3 release order: " + string.Join(", ", rel.Select(v => v.Name + " @" + Vector3D.Distance(v.Pos, watchPos).ToString("0") + "m t+" + (released[v] - released[rel[0]]))));
            }
            Check(worstSpeed < 3, "T3 no vehicle moved fast in the 10 s after release (worst " + worstSpeed.ToString("0.00") + " m/s)");
            Check(P.Stats.AttachFailures == 0, "T3 no wheel failed to attach (" + P.Stats.AttachFailures + ")");
            Check(P.Stats.LaunchWarnings == 0, "T3 no vehicle jumped or slid after release (" + P.Stats.LaunchWarnings + " warnings)");
            yield return 120;
            foreach (var v in ok)
            {
                Check(Attached(v) == v.Susp, "T3 " + v.Name + ": every wheel attached (" + Attached(v) + " of " + v.Susp + ")");
                Check(Moved(v) < 0.6, "T3 " + v.Name + ": sits where it was (" + Moved(v).ToString("0.00") + " m)");
                v.Pos = Pos(v);
            }

            // T4: something else turns a held vehicle back into a ship: the watchdog puts its wheels on at once.
            P.Config.AutoStow = false;
            _watch.Clear();
            for (int i = 0; i < 60 && (P.StowedCount > 0 || P.HeldCount > 0 || P.JobCount > 0); i++) yield return 60;
            Log.Info("GWTEST before T4: " + Status());
            var b = ok[1];
            Log.Info("GWTEST T4 " + P.StowNear(b.Pos, 3));
            yield return 60;
            Check(Held(b), "T4 vehicle held");
            var body = G(b.Anchor);
            MyMultiplayer.RaiseEvent(body, x => x.OnConvertToDynamic);
            for (int i = 0; i < 90 && Attached(b) < b.Susp; i++) yield return 10;
            Check(Attached(b) == b.Susp, "T4 the watchdog put every wheel back after an outside conversion (" + Attached(b) + " of " + b.Susp + ")");
            yield return 180;
            Check(Moved(b) < 1.0, "T4 the vehicle did not fall (" + Moved(b).ToString("0.00") + " m)");
            Check(!Held(b), "T4 it is no longer listed as held");
            b.Pos = Pos(b);

            // T5: something is in a wheel's place: that wheel waits, the vehicle stays held, then it all comes back.
            var c = ok[2];
            Log.Info("GWTEST T5 " + P.StowNear(c.Pos, 3));
            yield return 30;
            var cGroup = new HashSet<long>(Group(c).Select(x => x.EntityId));
            StowRecord rec = null;
            IMyMotorSuspension recS = null;
            foreach (var r in P.Records)
            {
                var s = MyEntities.GetEntityById(r.SuspensionId) as IMyMotorSuspension;
                if (s != null && cGroup.Contains(s.CubeGrid.EntityId)) { rec = r; recS = s; break; }
            }
            if (Check(rec != null, "T5 found a stowed wheel of the vehicle"))
            {
                var box = Geometry.WorldBox(rec.WheelBox, Geometry.FromArray(rec.Rel) * recS.WorldMatrix);
                var blocker = SpawnBlock(box.Center, rec.Wheel.GridSizeEnum, recS.WorldMatrix);
                Check(blocker != null, "T5 placed a block where the wheel goes");
                yield return 30;
                P.OnGameThread(() => P.RestoreNear(c.Pos, 10));
                yield return 60 * 6;
                Check(Held(c), "T5 the vehicle stays held while a wheel's place is taken");
                var after = P.Records.FirstOrDefault(r => r.SuspensionId == rec.SuspensionId);
                Check(after != null && after.Problem.Contains("in the wheel's place"), "T5 the blocked wheel is reported (" + (after == null ? "no record" : after.Problem) + ")");
                if (blocker != null) blocker.Close();
                yield return 30;
                P.OnGameThread(() => P.RestoreNear(c.Pos, 10));
                for (int i = 0; i < 60 && Held(c); i++) yield return 30;
                Check(!Held(c), "T5 once the place is free the vehicle is released");
                yield return 180;
                Check(Attached(c) == c.Susp, "T5 every wheel attached (" + Attached(c) + " of " + c.Susp + ")");
                Check(Moved(c) < 0.6, "T5 it sits where it was (" + Moved(c).ToString("0.00") + " m)");
                c.Pos = Pos(c);
            }

            // S: slopes and small grids.
            foreach (var w in SlopeTest(_vehicles.Select(v => v.Pos).ToList())) yield return w;

            // T6: stow everything, save, then crash the server. Phase 2 checks what comes back.
            _watch.Clear();
            P.Config.AutoStow = true;
            P.SaveConfig();
            for (int i = 0; i < 150; i++) { yield return 60; if (ok.All(Held)) break; }
            Check(ok.All(Held), "T6 every vehicle held before the save (" + ok.Count(Held) + " of " + ok.Count + ") - " + Status());
            var exp = new Expectations { Records = P.StowedCount, Held = P.HeldCount };
            foreach (var v in ok) { var p = Pos(v); exp.Vehicles.Add(new Expectation { Name = v.Name, Anchor = v.Anchor, Pos = new[] { p.X, p.Y, p.Z }, Susp = v.Susp }); }
            File.WriteAllText(Path.Combine(_dir, "expect.json"), JsonConvert.SerializeObject(exp));
            bool saved = MySession.Static.Save();
            Check(saved, "T6 the world saved");
            yield return 300;
            var sbc = Path.Combine(MySession.Static.CurrentPath, "Sandbox.sbc");
            Check(File.Exists(sbc) && File.ReadAllText(sbc).Contains(StowStore.VariableName), "T6 the save itself carries the stowed wheel list");
            string live;
            Check(!MyAPIGateway.Utilities.GetVariable<string>(StowStore.VariableName, out live), "T6 the list is not left in the live world variables (players joining never get it)");
            try { File.Delete(Path.Combine(MySession.Static.CurrentPath, "GwWheelStow", StowStore.StateFile)); } catch (Exception) { }
            try { File.Delete(Path.Combine(StoragePath, "GwWheelStow", StowStore.StateFile)); } catch (Exception) { }
            File.WriteAllText(Path.Combine(_dir, "phase.txt"), "2");
            Log.Info("GWTEST " + Status());
            var summary = "GWTEST RESULT phase 1: " + (_fails == 0 ? "PASS" : "FAIL (" + _fails + " failed)") + ", " + _results.Count + " checks";
            Log.Info(summary);
            File.AppendAllLines(Path.Combine(_dir, "results.txt"), _results.Concat(new[] { summary }));
            if (_fails > 0) File.WriteAllText(Path.Combine(_dir, "failed.txt"), "1");
            Log.Info("GWTEST phase 1 done; crashing the server on purpose (no save on the way out).");
            _done = true;
            Exit();
        }

        // ---------------------------------------------------------------- phase 2

        private IEnumerable<int> Phase2()
        {
            yield return 60 * 15;
            if (!Check(P != null && P.Ready, "GwWheelStow is running after the crash")) yield break;
            Configure(true);
            Check(P.LoadedFrom == "the world save", "T7 the list came from inside the save (" + P.LoadedFrom + ")");
            var exp = JsonConvert.DeserializeObject<Expectations>(File.ReadAllText(Path.Combine(_dir, "expect.json")));
            Check(P.StowedCount == exp.Records, "T7 every stowed wheel is known again (" + P.StowedCount + " of " + exp.Records + ")");
            Check(P.HeldCount == exp.Held, "T7 every held grid is known again (" + P.HeldCount + " of " + exp.Held + ")");
            foreach (var e in exp.Vehicles)
            {
                var v = new Vehicle { Name = e.Name, Anchor = e.Anchor, Susp = e.Susp, Pos = new Vector3D(e.Pos[0], e.Pos[1], e.Pos[2]) };
                _vehicles.Add(v);
                var g = G(v.Anchor);
                Check(g != null && g.IsStatic, "T7 " + v.Name + " is still held as a station after the crash");
                Check(Moved(v) < 0.05, "T7 " + v.Name + " is exactly where it was (" + Moved(v).ToString("0.000") + " m)");
                Check(WheelGrids(v) == 0, "T7 " + v.Name + " still has no wheels (none came back on their own)");
                Check(RecordsOf(v) == v.Susp, "T7 " + v.Name + " has its " + v.Susp + " wheels on the list (" + RecordsOf(v) + ")");
            }

            // A player comes near: everything comes back.
            _watch.Add(_vehicles[0].Pos);
            double worst = 0;
            var wc8 = new WheelCounter();
            wc8.Sample(_vehicles, _tick);
            for (int i = 0; i < 60 * 180; i++)
            {
                yield return 1;
                wc8.Sample(_vehicles, _tick);
                foreach (var v in _vehicles) if (!Held(v)) worst = Math.Max(worst, Speed(v));
                if (_vehicles.All(v => !Held(v)) && i > 600) break;
            }
            Check(_vehicles.All(v => !Held(v)), "T8 every vehicle got its wheels back after the restart (" + _vehicles.Count(v => !Held(v)) + " of " + _vehicles.Count + ") - " + Status() + " - " + Problems());
            Check(worst < 3, "T8 no vehicle moved fast after release (worst " + worst.ToString("0.00") + " m/s)");
            CheckRestoreRate("T8", wc8);
            Check(P.Stats.AttachFailures == 0, "T8 no wheel failed to attach (" + P.Stats.AttachFailures + ")");
            Check(P.Stats.LaunchWarnings == 0, "T8 no vehicle jumped or slid after release (" + P.Stats.LaunchWarnings + " warnings)");
            Check(P.Stats.MaxWheelsInOneTick <= P.Config.MaxWheelsPerTick && P.Stats.MaxWheelsInOneSecond <= P.Config.MaxWheelsPerSecond,
                  "T8 rate limits held after the restart (most per tick " + P.Stats.MaxWheelsInOneTick + ", per second " + P.Stats.MaxWheelsInOneSecond + ")");
            yield return 180;
            foreach (var v in _vehicles)
            {
                Check(Attached(v) == v.Susp, "T8 " + v.Name + ": every wheel attached (" + Attached(v) + " of " + v.Susp + ")");
                Check(Moved(v) < 0.6, "T8 " + v.Name + ": sits where it was (" + Moved(v).ToString("0.00") + " m)");
                v.Pos = Pos(v);
            }

            // Turning auto stow off puts every wheel back everywhere (the way to remove the plugin).
            _watch.Clear();
            var wc9 = new WheelCounter();
            wc9.Sample(_vehicles, _tick);
            for (int t = 0; t < 60 * 150; t++) { yield return 1; wc9.Sample(_vehicles, _tick); if (t % 30 == 0 && _vehicles.All(Held)) break; }
            Check(_vehicles.All(Held), "T9 stowed again with nobody near (" + _vehicles.Count(Held) + " of " + _vehicles.Count + ")");
            CheckStowRate("T9", wc9, _vehicles);
            P.Config.AutoStow = false;
            var wc9b = new WheelCounter();
            wc9b.Sample(_vehicles, _tick);
            for (int t = 0; t < 60 * 150; t++) { yield return 1; wc9b.Sample(_vehicles, _tick); if (t % 30 == 0 && _vehicles.All(v => !Held(v)) && P.StowedCount == 0 && P.HeldCount == 0) break; }
            CheckRestoreRate("T9", wc9b);
            Check(_vehicles.All(v => !Held(v)), "T9 auto stow off put every wheel back with nobody near (" + _vehicles.Count(v => !Held(v)) + " of " + _vehicles.Count + ") - " + Problems());
            Check(P.StowedCount == 0 && P.HeldCount == 0, "T9 nothing left stowed or held anywhere (" + P.StowedCount + " wheels, " + P.HeldCount + " grids) - " + Problems());
            yield return 180;
            foreach (var v in _vehicles)
                Check(Attached(v) == v.Susp && Moved(v) < 0.6, "T9 " + v.Name + ": wheels attached " + Attached(v) + " of " + v.Susp + ", moved " + Moved(v).ToString("0.00") + " m");
            Log.Info("GWTEST final " + Status());

            // Hand over to phase 3 (with the real Concealment plugin): save the world with every wheel on.
            P.Config.AutoStow = false;
            P.SaveConfig();
            var exp3 = new Expectations();
            foreach (var v in _vehicles) { var p = Pos(v); exp3.Vehicles.Add(new Expectation { Name = v.Name, Anchor = v.Anchor, Pos = new[] { p.X, p.Y, p.Z }, Susp = v.Susp }); }
            File.WriteAllText(Path.Combine(_dir, "expect3.json"), JsonConvert.SerializeObject(exp3));
            Check(MySession.Static.Save(), "T9 the world saved for phase 3");
            yield return 120;
            File.WriteAllText(Path.Combine(_dir, "phase.txt"), "3");
        }

        // ---------------------------------------------------------------- phase 3: the real Concealment plugin

        private object _cp;      // the Concealment plugin
        private object _cData;   // its settings (Settings.Data)

        private static bool Hidden(Vehicle v) { return ConcealmentBridge.LooksConcealed(G(v.Anchor)); }

        // What the game says about a vehicle's main grid (for the log).
        private static string Describe(Vehicle v)
        {
            var g = G(v.Anchor);
            if (g == null) return v.Name + ": gone";
            return v.Name + ": flags " + (int)g.Flags + ", physics " + (g.Physics == null ? "none" : g.Physics.Enabled ? "on" : "off") +
                   ", station " + g.IsStatic + ", in scene " + g.InScene + ", grids " + Group(v).Count + ", wheels " + WheelGrids(v);
        }

        // Found through Torch's plugin list; only public members are used.
        private bool FindConcealment()
        {
            var pm = Torch.Managers.GetManager<IPluginManager>();
            _cp = pm == null ? null : pm.Plugins.Values.FirstOrDefault(p => p != null && p.GetType().Name == "ConcealmentPlugin");
            if (_cp == null) return false;
            var t = _cp.GetType();
            try
            {
                var settings = t.GetProperty("Settings")?.GetValue(_cp);
                _cData = settings?.GetType().GetProperty("Data")?.GetValue(settings);
            }
            catch (Exception) { _cData = null; }
            Log.Info("GWTEST Concealment " + t.Assembly.GetName().Version + ", public methods: " +
                     string.Join(", ", t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name + "(" + string.Join(",", m.GetParameters().Select(p => p.ParameterType.Name)) + ")")) +
                     "; public properties: " + string.Join(", ", t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(p => p.Name)));
            LogConcealSettings();
            return true;
        }

        private void LogConcealSettings()
        {
            if (_cData == null) { Log.Info("GWTEST Concealment settings could not be read"); return; }
            var parts = new List<string>();
            foreach (var p in _cData.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (p.GetIndexParameters().Length > 0) continue;
                object v;
                try { v = p.GetValue(_cData); } catch (Exception) { v = "?"; }
                var e = v as System.Collections.IEnumerable;
                if (e != null && !(v is string)) v = "[" + string.Join(",", e.Cast<object>().Take(10)) + "]";
                parts.Add(p.Name + "=" + v);
            }
            Log.Info("GWTEST Concealment settings: " + string.Join(", ", parts));
        }

        private bool SetConceal(string name, object value)
        {
            if (_cData == null) return false;
            var p = _cData.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (p == null || !p.CanWrite) return false;
            try { p.SetValue(_cData, Convert.ChangeType(value, p.PropertyType)); return true; }
            catch (Exception e) { Log.Warn("GWTEST could not set Concealment " + name + ": " + e.Message); return false; }
        }

        // Concealment's public "hide far grids now", if it has one; otherwise its own timer does it.
        private void ForceConceal()
        {
            foreach (var m in _cp.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                var ps = m.GetParameters();
                if (m.Name != "ConcealGrids" || ps.Length != 1) continue;
                try
                {
                    var arg = Convert.ChangeType(3000.0, ps[0].ParameterType);
                    Log.Info("GWTEST Concealment.ConcealGrids(" + arg + ") -> " + m.Invoke(_cp, new[] { arg }));
                }
                catch (Exception e) { Log.Warn("GWTEST ConcealGrids failed: " + (e.InnerException ?? e).Message); }
                return;
            }
            Log.Info("GWTEST Concealment has no public ConcealGrids; waiting for its timer");
        }

        // Stands in for a player coming near: Concealment's own RevealGroup on the vehicles' groups. A player
        // arriving has the planet's collision built around them; here it is built under each vehicle first, so
        // a vehicle on its wheels does not sink in the first ticks after being shown (that is Concealment's own
        // behaviour, not what this test is about).
        private static int RevealVehicles(IEnumerable<Vehicle> vehicles)
        {
            int n = 0;
            foreach (var v in vehicles)
            {
                if (!Hidden(v)) continue;
                var grids = Group(v);
                foreach (var g in grids)
                {
                    var c = g.PositionComp.WorldAABB.Center;
                    var grav = Sandbox.Game.GameSystems.MyGravityProviderSystem.CalculateNaturalGravityInPoint(c);
                    if (grav.LengthSquared() > 0.01f) Geometry.PrefetchPlanet(c, c + Vector3D.Normalize(grav) * (g.PositionComp.WorldAABB.HalfExtents.Length() + 3));
                }
                foreach (var grp in P.Concealment.GroupsHolding(grids))
                    if (P.Concealment.Reveal(grp)) n++;
            }
            return n;
        }

        // Concealment puts a group it has just hidden on its list a moment later (not in the same tick), and it
        // can only be asked to show a group on that list. Waits (at most 30 s) until every vehicle is listed
        // and logs how long that took; _listedTicks is -1 if some were still not listed.
        private int _listedTicks;
        private IEnumerable<int> WaitListed(List<Vehicle> vs, string step)
        {
            _listedTicks = -1;
            for (int t = 0; t < 60 * 30; t++)
            {
                if (vs.All(Listed)) { _listedTicks = t; break; }
                yield return 1;
            }
            Log.Info("GWTEST " + step + " Concealment listed " + vs.Count(Listed) + " of " + vs.Count + " hidden vehicles" +
                     (_listedTicks >= 0 ? " after " + _listedTicks + " ticks" : " within 30 s"));
        }

        private static bool Listed(Vehicle v) { return P.Concealment.GroupsHolding(Group(v)).Count > 0; }

        // Shows the vehicles (see RevealVehicles), trying again every second until all are shown or the time is up.
        private int _shownGroups;
        private IEnumerable<int> ShowVehicles(List<Vehicle> vs, int seconds)
        {
            _shownGroups = 0;
            for (int s = 0; ; s++)
            {
                _shownGroups += RevealVehicles(vs);
                if (s >= seconds || vs.All(v => !Hidden(v))) yield break;
                yield return 60;
            }
        }

        // Wheel grids lying near a vehicle that are not on it (a wheel left behind would show up here).
        private static int LooseWheelsNear(Vehicle v)
        {
            var grids = Group(v);
            if (grids.Count == 0) return 0;
            var ids = new HashSet<long>(grids.Select(x => x.EntityId));
            var box = BoundingBoxD.CreateInvalid();
            foreach (var g in grids) box.Include(g.PositionComp.WorldAABB);
            box.Inflate(10);
            int n = 0;
            foreach (var e in MyEntities.GetEntities())
            {
                var g = e as MyCubeGrid;
                if (g == null || g.Closed || ids.Contains(g.EntityId) || !Geometry.IsWheelGrid(g)) continue;
                if (g.PositionComp.WorldAABB.Intersects(box)) n++;
            }
            return n;
        }

        // A running total sampled every tick; Max gives the most it grew in any window of that many ticks.
        private class CounterWindow
        {
            private readonly List<KeyValuePair<long, int>> _ev = new List<KeyValuePair<long, int>>();
            private int _last = -1;
            public void Sample(int total, long tick)
            {
                if (_last >= 0 && total > _last) _ev.Add(new KeyValuePair<long, int>(tick, total - _last));
                _last = total;
            }
            public int Max(int ticks) { return _ev.Count == 0 ? 0 : WheelCounter.MaxPerWindow(_ev, ticks); }
            public int Total { get { return _ev.Sum(x => x.Value); } }
        }

        private static string HiddenStatus()
        {
            var s = P.Stats;
            return "hidden vehicles shown " + s.HiddenShown + ", left alone " + s.HiddenSkipped + ", groups shown " + P.Concealment.GroupsShown +
                   ", refused by Concealment " + P.Concealment.ShowRefused + ", unchecked wheels taken off again " + s.UncheckedRemoved;
        }

        private IEnumerable<int> Phase3()
        {
            yield return 60 * 15;
            if (!Check(P != null && P.Ready, "GwWheelStow is running with Concealment installed")) yield break;
            Configure(false);
            if (!Check(FindConcealment(), "C0 the Concealment plugin is loaded")) yield break;
            Check(SetConceal("ConcealDistance", 3000.0), "C0 Concealment's distance set to 3000 m (as on the real server)");
            P.RefreshConcealment();
            LogConcealSettings();
            Check(P.Concealment.Found && Math.Abs(P.Concealment.ConcealDistance - 3000) < 1, "C0 GwWheelStow found Concealment (" + P.Concealment.ConcealDistance + " m)");
            if (!Check(P.Concealment.CanReveal, "C0 GwWheelStow can read Concealment's hidden list and ask it to show a group")) yield break;
            Log.Info("GWTEST distances: stow beyond " + P.EffectiveStowDistance + " m, back on within " + P.EffectiveRestoreDistance + " m");
            Check(P.Config.AutoStow == false && P.StowedCount == 0 && P.HeldCount == 0, "C0 nothing stowed or held at the start (" + P.StowedCount + " wheels, " + P.HeldCount + " grids)");

            var exp = JsonConvert.DeserializeObject<Expectations>(File.ReadAllText(Path.Combine(_dir, "expect3.json")));
            foreach (var e in exp.Vehicles)
            {
                var v = new Vehicle { Name = e.Name, Anchor = e.Anchor, Susp = e.Susp, Pos = new Vector3D(e.Pos[0], e.Pos[1], e.Pos[2]) };
                if (Check(G(v.Anchor) != null, "C0 " + v.Name + " is in the world")) _vehicles.Add(v);
            }

            // C1: nobody is online, so Concealment hides the parked vehicles.
            ForceConceal();
            for (int i = 0; i < 400 && !_vehicles.All(Hidden); i++) yield return 60;
            Log.Info("GWTEST C1 hidden: " + string.Join(", ", _vehicles.Select(v => v.Name + "=" + Hidden(v))));
            foreach (var v in _vehicles.Take(2)) Log.Info("GWTEST C1 " + Describe(v));
            var hv = _vehicles.Where(Hidden).ToList();
            if (!Check(hv.Count >= 4, "C1 Concealment hid the parked vehicles (" + hv.Count + " of " + _vehicles.Count + ")")) yield break;
            Log.Info("GWTEST C1 listed by Concealment in the same tick: " + hv.Count(Listed) + " of " + hv.Count);
            foreach (var w in WaitListed(hv, "C1")) yield return w;
            foreach (var v in hv) v.Pos = Pos(v);
            int total = hv.Sum(v => v.Susp);

            // C2: auto stow on: each hidden vehicle is shown through Concealment, held and stowed in the same tick.
            int shown0 = P.Concealment.GroupsShown;
            var rc2 = new CounterWindow();
            var wc2 = new WheelCounter();
            wc2.Sample(hv, _tick);
            rc2.Sample(P.Concealment.GroupsShown, _tick);
            P.Config.AutoStow = true;
            for (int t = 0; t < 60 * 180; t++)
            {
                yield return 1;
                wc2.Sample(hv, _tick);
                rc2.Sample(P.Concealment.GroupsShown, _tick);
                if (t % 30 == 0 && hv.All(Held)) break;
            }
            foreach (var v in hv.Take(2)) Log.Info("GWTEST C2 " + Describe(v));
            Check(hv.All(Held), "C2 every hidden vehicle had its wheels taken off (" + hv.Count(Held) + " of " + hv.Count + ") - " + Status() + " - " + HiddenStatus());
            Check(hv.All(v => WheelGrids(v) == 0), "C2 their wheels are off");
            Check(hv.Sum(RecordsOf) == total, "C2 " + hv.Sum(RecordsOf) + " wheels on the list of " + total);
            Check(P.Stats.HiddenSkipped == 0, "C2 no hidden vehicle was shown and then left alone (" + P.Stats.HiddenSkipped + ")");
            Check(rc2.Max(60) <= P.Config.MaxRevealsPerSecond, "C2 never more than " + P.Config.MaxRevealsPerSecond + " hidden groups shown in any one second (most " + rc2.Max(60) + ", " + (P.Concealment.GroupsShown - shown0) + " in all)");
            CheckStowRate("C2", wc2, hv);
            yield return 120;
            Check(hv.All(v => Moved(v) < 0.05), "C2 no vehicle moved while being shown and stowed (max " + hv.Max(v => Moved(v)).ToString("0.000") + " m)");

            // C3: Concealment hides the held vehicles again.
            ForceConceal();
            for (int i = 0; i < 400 && !hv.All(Hidden); i++) yield return 60;
            Check(hv.All(Hidden), "C3 Concealment hid the held vehicles again (" + hv.Count(Hidden) + " of " + hv.Count + ")");
            Check(hv.All(Held), "C3 they are still held");
            Check(hv.All(v => Moved(v) < 0.05), "C3 still exactly in place (max " + hv.Max(v => Moved(v)).ToString("0.000") + " m)");
            Log.Info("GWTEST C3 listed by Concealment in the same tick: " + hv.Count(Listed) + " of " + hv.Count);
            foreach (var w in WaitListed(hv, "C3")) yield return w;
            Check(_listedTicks >= 0, "C3 Concealment lists every hidden held vehicle (" + hv.Count(Listed) + " of " + hv.Count + ")");

            // C4: a player comes near. Concealment would show the vehicles; here its timer is paused and its own
            // RevealGroup shows them. The wheels then go back on the normal way.
            bool paused = SetConceal("Enabled", false);
            Log.Info("GWTEST Concealment timer paused: " + paused);
            int shownByTest = RevealVehicles(hv);
            foreach (var v in hv.Take(2)) Log.Info("GWTEST C4 right after RevealGroup: " + Describe(v));
            yield return 2;
            foreach (var v in hv.Take(2)) Log.Info("GWTEST C4 two ticks later: " + Describe(v));
            if (hv.Any(Hidden))
            {
                foreach (var w in ShowVehicles(hv, 10)) yield return w;
                shownByTest += _shownGroups;
            }
            Check(hv.All(v => !Hidden(v)), "C4 the vehicles are shown (" + hv.Count(v => !Hidden(v)) + " of " + hv.Count + ", " + shownByTest + " groups)");
            var watchPos = hv[0].Pos;
            _watch.Add(watchPos);
            var released = new Dictionary<Vehicle, long>();
            double worst = 0;
            var wc4 = new WheelCounter();
            wc4.Sample(hv, _tick);
            int reshown = 0;
            for (int t = 0; t < 60 * 240; t++)
            {
                yield return 1;
                wc4.Sample(hv, _tick);
                if (t % 60 == 0 && hv.Any(Hidden)) reshown += RevealVehicles(hv);     // a player nearby keeps them shown
                foreach (var v in hv)
                {
                    if (!released.ContainsKey(v) && !Held(v)) released[v] = _tick;
                    if (released.ContainsKey(v) && _tick - released[v] < 600) worst = Math.Max(worst, Speed(v));
                }
                if (released.Count == hv.Count && released.Values.All(r => _tick - r > 600)) break;
            }
            Log.Info("GWTEST C4 groups the test had to show again while the wheels went back (Concealment " + (paused ? "paused" : "running") + "): " + reshown);
            Check(released.Count == hv.Count, "C4 every vehicle got its wheels back once shown (" + released.Count + " of " + hv.Count + ") - " + Status() + " - " + Problems() + " - " + HiddenStatus());
            CheckRestoreRate("C4", wc4);
            Check(worst < 3, "C4 no vehicle moved fast after release (worst " + worst.ToString("0.00") + " m/s)");
            Check(P.Stats.AttachFailures == 0, "C4 no wheel failed to attach (" + P.Stats.AttachFailures + ")");
            Check(P.Stats.LaunchWarnings == 0, "C4 no vehicle jumped or slid after release (" + P.Stats.LaunchWarnings + " warnings)");
            yield return 120;
            foreach (var v in hv)
            {
                Check(Attached(v) == v.Susp, "C4 " + v.Name + ": every wheel attached (" + Attached(v) + " of " + v.Susp + ")");
                Check(Moved(v) < 0.6, "C4 " + v.Name + ": sits where it was (" + Moved(v).ToString("0.00") + " m)");
                Check(LooseWheelsNear(v) == 0, "C4 " + v.Name + ": no loose wheel next to it (" + LooseWheelsNear(v) + ")");
                v.Pos = Pos(v);
            }

            // C5: removing the plugin while Concealment hides everything. Stow again, let Concealment hide the held
            // vehicles, then turn auto stow off: each hidden vehicle is shown a few at a time and gets its wheels.
            _watch.Clear();
            for (int i = 0; i < 300 && !hv.All(Held); i++) yield return 60;
            Check(hv.All(Held), "C5 stowed again with nobody near (" + hv.Count(Held) + " of " + hv.Count + ") - " + HiddenStatus());
            SetConceal("Enabled", true);
            ForceConceal();
            for (int i = 0; i < 400 && !hv.All(Hidden); i++) yield return 60;
            Check(hv.All(Hidden), "C5 Concealment hid them (" + hv.Count(Hidden) + " of " + hv.Count + ")");
            foreach (var w in WaitListed(hv, "C5")) yield return w;
            int shown5 = P.Concealment.GroupsShown;
            var rc5 = new CounterWindow();
            rc5.Sample(P.Concealment.GroupsShown, _tick);
            P.Config.AutoStow = false;
            P.SaveConfig();
            for (int t = 0; t < 60 * 480; t++)
            {
                yield return 1;
                rc5.Sample(P.Concealment.GroupsShown, _tick);
                if (t % 60 == 0 && P.StowedCount == 0 && P.HeldCount == 0 && P.JobCount == 0) break;
            }
            Check(P.StowedCount == 0 && P.HeldCount == 0, "C5 auto stow off put every wheel back, hidden vehicles included (" + P.StowedCount + " wheels, " + P.HeldCount + " grids left) - " + Problems() + " - " + HiddenStatus());
            Check(rc5.Max(60) <= P.Config.MaxRevealsPerSecond, "C5 never more than " + P.Config.MaxRevealsPerSecond + " hidden groups shown in any one second (most " + rc5.Max(60) + ", " + (P.Concealment.GroupsShown - shown5) + " in all)");
            Check(P.Stats.AttachFailures == 0, "C5 no wheel failed to attach (" + P.Stats.AttachFailures + ")");
            Check(P.Stats.LaunchWarnings == 0, "C5 no vehicle jumped or slid after release (" + P.Stats.LaunchWarnings + " warnings)");

            // Look at every vehicle (shown again for the check, Concealment paused).
            SetConceal("Enabled", false);
            foreach (var w in ShowVehicles(_vehicles, 30)) yield return w;
            yield return 180;
            foreach (var v in hv)
            {
                Check(!Held(v) && !Hidden(v), "C5 " + v.Name + ": shown and not held");
                Check(Attached(v) == v.Susp && WheelGrids(v) == v.Susp, "C5 " + v.Name + ": every wheel on and attached (" + Attached(v) + " attached, " + WheelGrids(v) + " wheels, of " + v.Susp + ")");
                Check(Moved(v) < 0.6, "C5 " + v.Name + ": sits where it was (" + Moved(v).ToString("0.00") + " m)");
                Check(LooseWheelsNear(v) == 0, "C5 " + v.Name + ": no loose wheel next to it (" + LooseWheelsNear(v) + ")");
            }
            yield return 300;
            Check(hv.All(v => Speed(v) < 0.5 && Moved(v) < 0.6), "C5 every vehicle stays put (worst " + hv.Max(v => Speed(v)).ToString("0.00") + " m/s, " + hv.Max(v => Moved(v)).ToString("0.00") + " m)");
            Log.Info("GWTEST final " + Status() + " - " + HiddenStatus());
        }

        // ---------------------------------------------------------------- spawning

        private static Vector3D Surface(MyPlanet planet, Vector3D p)
        {
            return planet.GetClosestSurfacePointGlobal(ref p);
        }

        private string _spawnError;

        private class Kind
        {
            public string Name;
            public MyObjectBuilder_CubeGrid[] Prefab;     // null: the simple test rover
        }

        // Parks a row of vehicles on the flattest spot found on the largest planet: simple rovers built from
        // vanilla blocks (wheels added by the game's own "Add wheel"), plus copies of vanilla prefabs with wheels.
        private IEnumerable<int> SpawnAll()
        {
            _spawnError = null;
            var planet = MyEntities.GetEntities().OfType<MyPlanet>().OrderByDescending(p => p.AverageRadius).FirstOrDefault();
            if (planet == null) { _spawnError = "no planet in the world"; yield break; }
            var center = planet.PositionComp.GetPosition();
            double radius = planet.AverageRadius;

            var rnd = new Random(4242);
            double bestSpread = double.MaxValue;
            Vector3D basePos = Vector3D.Zero, tangent = Vector3D.Forward;
            for (int k = 0; k < 60; k++)
            {
                var dir = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                var p0 = Surface(planet, center + dir * radius * 1.2);
                var u = Vector3D.Normalize(p0 - center);
                var t = Vector3D.Normalize(Vector3D.Cross(u, Math.Abs(u.Y) < 0.9 ? Vector3D.Up : Vector3D.Right));
                var side = Vector3D.Cross(u, t);
                double min = double.MaxValue, max = double.MinValue;
                for (int i = -6; i <= 6; i++)
                    for (int j = -1; j <= 1; j++)
                    {
                        var q = Surface(planet, p0 + t * i * 40 + side * j * 15);
                        double h = (q - center).Length();
                        min = Math.Min(min, h); max = Math.Max(max, h);
                    }
                if (max - min < bestSpread) { bestSpread = max - min; basePos = p0; tangent = t; }
                if (k % 10 == 9) yield return 1;
            }
            Log.Info("GWTEST spawn spot: height spread " + bestSpread.ToString("0.0") + " m over 480 m");

            // Vanilla prefabs with wheels, loaded a few per tick so the server never stalls.
            var prefabs = new List<KeyValuePair<string, MyObjectBuilder_CubeGrid[]>>();
            var defs = MyDefinitionManager.Static.GetPrefabDefinitions().Values.ToList();
            int n = 0;
            foreach (var def in defs)
            {
                MyObjectBuilder_CubeGrid[] grids = null;
                try { grids = def.CubeGrids; } catch (Exception) { grids = null; }
                if (++n % 4 == 0) yield return 1;
                if (grids == null || grids.Length < 3 || grids.Length > 14) continue;
                if (grids.Any(g => g == null || g.CubeBlocks == null)) continue;
                int blocks = grids.Sum(g => g.CubeBlocks.Count);
                if (blocks > 700) continue;
                int susp = grids.Sum(g => g.CubeBlocks.Count(b => b is MyObjectBuilder_MotorSuspension && ((MyObjectBuilder_MotorSuspension)b).TopBlockId.HasValue));
                int wheels = grids.Count(g => g.CubeBlocks.Count == 1 && g.CubeBlocks[0] is MyObjectBuilder_Wheel);
                if (susp < 3 || wheels < 3) continue;
                prefabs.Add(new KeyValuePair<string, MyObjectBuilder_CubeGrid[]>(def.Id.SubtypeName, grids));
            }
            Log.Info("GWTEST " + defs.Count + " prefabs, with wheels: " + prefabs.Count + " (" + string.Join(", ", prefabs.Take(20).Select(p => p.Key)) + ")");

            var kinds = new List<Kind> { new Kind { Name = "GW rover" } };
            foreach (var pf in prefabs.OrderBy(p => p.Value.Sum(g => g.CubeBlocks.Count)).Take(3))
                kinds.Add(new Kind { Name = pf.Key, Prefab = pf.Value });
            int count = Math.Max(10, kinds.Count * 2);
            for (int i = 0; i < count; i++)
            {
                var kind = kinds[i % kinds.Count];
                var spot = Surface(planet, basePos + tangent * ((i - (count - 1) / 2.0) * 45));
                var u = Vector3D.Normalize(spot - center);
                var fwd = Vector3D.Normalize(tangent - u * Vector3D.Dot(tangent, u));
                Vehicle v = null;
                try { v = kind.Prefab == null ? SpawnRover(spot, u, fwd, kind.Name + " " + i) : SpawnPrefab(kind.Prefab, spot, u, fwd, kind.Name + " " + i); }
                catch (Exception e) { Log.Warn("GWTEST could not spawn " + kind.Name + ": " + e); }
                if (v != null) _vehicles.Add(v);
                yield return 2;
            }
            if (_vehicles.Count == 0) _spawnError = "nothing could be spawned";
        }

        // A spot on the planet whose ground is a plane tilted between minDeg and maxDeg (checked over 24 m
        // around it, every point within 0.6 m of that plane). Returns false if none is found.
        private static bool FindSlope(MyPlanet planet, Random rnd, double minDeg, double maxDeg, List<Vector3D> avoid,
                                      out Vector3D spot, out Vector3D normal, out Vector3D downhill, out double deg)
        {
            spot = normal = downhill = Vector3D.Zero; deg = 0;
            var center = planet.PositionComp.GetPosition();
            for (int k = 0; k < 400; k++)
            {
                var dir = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                var p0 = Surface(planet, center + dir * planet.AverageRadius * 1.2);
                if (avoid.Any(a => Vector3D.Distance(a, p0) < 200)) continue;
                var u = Vector3D.Normalize(p0 - center);
                var t = Vector3D.Normalize(Vector3D.Cross(u, Math.Abs(u.Y) < 0.9 ? Vector3D.Up : Vector3D.Right));
                var sd = Vector3D.Cross(u, t);
                var a1 = Surface(planet, p0 + t * 10) - Surface(planet, p0 - t * 10);
                var b1 = Surface(planet, p0 + sd * 10) - Surface(planet, p0 - sd * 10);
                var n = Vector3D.Normalize(Vector3D.Cross(a1, b1));
                if (Vector3D.Dot(n, u) < 0) n = -n;
                double d = Math.Acos(Math.Min(1, Vector3D.Dot(n, u))) * 180 / Math.PI;
                if (d < minDeg || d > maxDeg) continue;
                bool flat = true;
                for (int i = -2; i <= 2 && flat; i++)
                    for (int j = -2; j <= 2 && flat; j++)
                    {
                        var q = Surface(planet, p0 + t * i * 6 + sd * j * 6);
                        if (Math.Abs(Vector3D.Dot(q - p0, n)) > 0.6) flat = false;
                    }
                if (!flat) continue;
                spot = p0; normal = n; deg = d;
                var g = -u;
                downhill = Vector3D.Normalize(g - n * Vector3D.Dot(g, n));
                return true;
            }
            return false;
        }

        // Brake and suspension state of a vehicle, for the log (public members, read by reflection where needed).
        private static string BrakeInfo(Vehicle v)
        {
            var parts = new List<string>();
            foreach (var g in Group(v))
            {
                if (Geometry.IsWheelGrid(g)) continue;
                object hb = "?";
                try
                {
                    var ws = g.GridSystems.GetType().GetProperty("WheelSystem")?.GetValue(g.GridSystems);
                    hb = ws?.GetType().GetProperty("HandBrake")?.GetValue(ws) ?? "none";
                }
                catch (Exception e) { hb = "err " + e.Message; }
                parts.Add("grid static " + g.IsStatic + " handbrake " + hb);
                foreach (var s in g.GetFatBlocks().OfType<IMyMotorSuspension>())
                {
                    var top = s.Top as MyEntity;
                    parts.Add("susp on " + s.Enabled + " working " + s.IsWorking + " brake " + s.Brake + " friction " + s.Friction.ToString("0") + " strength " + s.Strength.ToString("0") +
                              " height " + s.Height.ToString("0.00") + " power " + s.Power.ToString("0") + " prop " + s.PropulsionOverride.ToString("0.00") +
                              " top " + (top == null ? "none" : (top.Physics == null ? "nophys" : "speed " + top.Physics.AngularVelocity.Length().ToString("0.000"))));
                }
            }
            return string.Join("; ", parts);
        }

        // S: small-grid and large-grid rovers parked on slopes, facing downhill and across the slope: stowed and
        // put back with the admin commands. Nothing may report "something is in the wheel's place", every wheel
        // must go back attached and the rover must stay where it was. They are removed again afterwards.
        private IEnumerable<int> SlopeTest(List<Vector3D> avoid)
        {
            var planet = MyEntities.GetEntities().OfType<MyPlanet>().OrderByDescending(p => p.AverageRadius).FirstOrDefault();
            if (planet == null) { Fail("S no planet"); yield break; }
            var rnd = new Random(777);
            var slope = new List<Vehicle>();
            var cases = new[]
            {
                new { Size = MyCubeSize.Small, Across = false, Min = 0.0, Max = 3.0, Name = "small rover flat" },
                new { Size = MyCubeSize.Small, Across = false, Min = 10.0, Max = 16.0, Name = "small rover downhill" },
                new { Size = MyCubeSize.Small, Across = true, Min = 10.0, Max = 16.0, Name = "small rover across slope" },
                new { Size = MyCubeSize.Small, Across = true, Min = 16.0, Max = 24.0, Name = "small rover steep across" },
                new { Size = MyCubeSize.Large, Across = false, Min = 10.0, Max = 16.0, Name = "large rover downhill" },
                new { Size = MyCubeSize.Large, Across = false, Min = 10.0, Max = 16.0, Name = "large rover downhill never stowed" },
                new { Size = MyCubeSize.Large, Across = true, Min = 10.0, Max = 16.0, Name = "large rover across slope" },
                new { Size = MyCubeSize.Large, Across = true, Min = 16.0, Max = 24.0, Name = "large rover steep across" },
            };
            var degs = new Dictionary<Vehicle, double>();
            foreach (var c in cases)
            {
                Vector3D spot, n, down; double deg;
                if (!FindSlope(planet, rnd, c.Min, c.Max, avoid, out spot, out n, out down, out deg))
                {
                    Log.Warn("GWTEST S no " + c.Min + "-" + c.Max + " degree spot found for " + c.Name);
                    continue;
                }
                avoid.Add(spot);
                var fwd = c.Across ? Vector3D.Normalize(Vector3D.Cross(n, down)) : down;
                Vehicle v = null;
                try { v = SpawnRover(spot, n, fwd, c.Name, c.Size); }
                catch (Exception e) { Log.Warn("GWTEST S could not spawn " + c.Name + ": " + e); }
                if (v != null) { slope.Add(v); degs[v] = deg; }
                yield return 5;
            }
            Check(slope.Count(v => G(v.Anchor).GridSizeEnum == MyCubeSize.Small) >= 3, "S small-grid rovers spawned (" + slope.Count(v => G(v.Anchor).GridSizeEnum == MyCubeSize.Small) + ")");
            Check(slope.Count(v => degs[v] >= 10) >= 4, "S rovers spawned on slopes of 10 degrees or more (" + slope.Count(v => degs[v] >= 10) + ")");

            for (int i = 0; i < 90; i++) { yield return 60; if (i >= 8 && slope.All(Still)) break; }
            yield return 120;
            var ok = new List<Vehicle>();
            foreach (var v in slope)
            {
                v.Settled = Still(v); v.Susp = Attached(v); v.Ground = OnGround(v); v.Pos = Pos(v);
                Log.Info("GWTEST S " + v.Name + ": slope " + degs[v].ToString("0.0") + " degrees, " + G(v.Anchor).GridSizeEnum + " grid, still " + v.Settled +
                         ", wheels attached " + v.Susp + ", on the ground " + v.Ground);
                if (v.Settled && v.Susp == 4 && v.Ground >= 3) ok.Add(v);
            }
            Check(ok.Count(v => G(v.Anchor).GridSizeEnum == MyCubeSize.Small && degs[v] >= 10) >= 2, "S at least 2 small rovers parked still on a slope (" + ok.Count(v => G(v.Anchor).GridSizeEnum == MyCubeSize.Small && degs[v] >= 10) + ")");
            Check(ok.Count(v => G(v.Anchor).GridSizeEnum == MyCubeSize.Large && degs[v] >= 10) >= 2, "S at least 2 large rovers parked still on a slope (" + ok.Count(v => G(v.Anchor).GridSizeEnum == MyCubeSize.Large && degs[v] >= 10) + ")");

            int obstructed0 = P.Stats.Obstructed, attach0 = P.Stats.AttachFailures, launch0 = P.Stats.LaunchWarnings;
            foreach (var v in ok) Log.Info("GWTEST S brakes before " + v.Name + ": " + BrakeInfo(v));
            foreach (var v in ok)
            {
                if (v.Name.Contains("never stowed")) continue;
                string tag = "S " + v.Name + " (" + degs[v].ToString("0") + " degrees)";
                Log.Info("GWTEST " + tag + " " + P.StowNear(v.Pos, 3));
                yield return 30;
                Check(Held(v) && WheelGrids(v) == 0, tag + ": held with its wheels off (" + WheelGrids(v) + " wheels left)");
                yield return 120;
                Check(Moved(v) < 0.05, tag + ": did not move while held (" + Moved(v).ToString("0.000") + " m)");
                P.OnGameThread(() => P.RestoreNear(v.Pos, 10));
                for (int i = 0; i < 40 && Held(v); i++) yield return 30;
                Check(!Held(v), tag + ": released after restorehere - " + Problems());
                yield return 240;
                Log.Info("GWTEST S brakes after " + v.Name + ": " + BrakeInfo(v));
                Check(Attached(v) == v.Susp, tag + ": every wheel back and attached (" + Attached(v) + " of " + v.Susp + ")");
                Check(Moved(v) < 0.6, tag + ": sits where it was (" + Moved(v).ToString("0.00") + " m)");
                Check(Speed(v) < 0.5, tag + ": not rolling away (" + Speed(v).ToString("0.00") + " m/s)");
            }
            // Ten more seconds: every rover has come to rest where it was put back (not creeping downhill).
            var settle = ok.ToDictionary(v => v, v => Pos(v));
            yield return 600;
            foreach (var v in ok) Log.Info("GWTEST S brakes 10 s later " + v.Name + ": " + BrakeInfo(v));
            foreach (var v in ok)
                Check(Speed(v) < 0.05 && Vector3D.Distance(Pos(v), settle[v]) < 0.3 && Moved(v) < 0.8,
                      "S " + v.Name + ": at rest 10 s later (" + Speed(v).ToString("0.000") + " m/s, " + Vector3D.Distance(Pos(v), settle[v]).ToString("0.00") +
                      " m more, " + Moved(v).ToString("0.00") + " m from where it was parked)");
            // Diagnosis: for a rover still creeping, does it stop by itself, or after the handbrake or the
            // suspensions' brakes are switched off and on again?
            foreach (var v in ok.Where(x => Speed(x) > 0.01).ToList())
            {
                var p0 = Pos(v);
                yield return 1800;
                Log.Info("GWTEST S diag " + v.Name + ": after 30 s more " + Speed(v).ToString("0.000") + " m/s, " + Vector3D.Distance(Pos(v), p0).ToString("0.00") + " m more");
                if (Speed(v) < 0.01) continue;
                foreach (var g in Group(v))
                {
                    try
                    {
                        var ws = g.GridSystems.GetType().GetProperty("WheelSystem")?.GetValue(g.GridSystems);
                        var hp = ws?.GetType().GetProperty("HandBrake");
                        Log.Info("GWTEST S diag handbrake settable " + (hp != null && hp.CanWrite));
                        if (hp != null && hp.CanWrite) { hp.SetValue(ws, false); hp.SetValue(ws, true); }
                    }
                    catch (Exception e) { Log.Info("GWTEST S diag handbrake toggle failed: " + e.Message); }
                }
                p0 = Pos(v);
                yield return 600;
                Log.Info("GWTEST S diag " + v.Name + ": 10 s after handbrake off/on " + Speed(v).ToString("0.000") + " m/s, " + Vector3D.Distance(Pos(v), p0).ToString("0.00") + " m more");
                if (Speed(v) < 0.01) continue;
                foreach (var g in Group(v))
                    foreach (var su in g.GetFatBlocks().OfType<IMyMotorSuspension>()) su.Brake = false;
                yield return 2;
                foreach (var g in Group(v))
                    foreach (var su in g.GetFatBlocks().OfType<IMyMotorSuspension>()) su.Brake = true;
                p0 = Pos(v);
                yield return 600;
                Log.Info("GWTEST S diag " + v.Name + ": 10 s after suspension brakes off/on " + Speed(v).ToString("0.000") + " m/s, " + Vector3D.Distance(Pos(v), p0).ToString("0.00") + " m more");
                foreach (var g in Group(v))
                    foreach (var w in g.GetFatBlocks().OfType<IMyMotorSuspension>().Where(x => x.Top != null))
                    {
                        var wg = (MyCubeGrid)w.Top.CubeGrid;
                        Log.Info("GWTEST S diag wheel " + w.CustomName + ": wheel spin " + (wg.Physics == null ? "?" : wg.Physics.AngularVelocity.Length().ToString("0.000")) +
                                 " rad/s, wheel speed " + (wg.Physics == null ? "?" : wg.Physics.LinearVelocity.Length().ToString("0.000")) + " m/s");
                    }
            }

            Check(P.Stats.Obstructed == obstructed0, "S no wheel on a slope was reported as blocked (" + (P.Stats.Obstructed - obstructed0) + ")");
            Check(P.Stats.AttachFailures == attach0, "S no wheel failed to attach (" + (P.Stats.AttachFailures - attach0) + ")");
            Check(P.Stats.LaunchWarnings == launch0, "S no rover jumped or slid after release (" + (P.Stats.LaunchWarnings - launch0) + ")");
            Check(P.StowedCount == 0 && P.HeldCount == 0, "S nothing left stowed or held (" + P.StowedCount + " wheels, " + P.HeldCount + " grids)");

            // Removed so the rest of the test (save, crash, restart) is unchanged.
            foreach (var v in slope)
                foreach (var g in Group(v)) g.Close();
            yield return 60;
        }

        private static MyCubeBlockDefinition FindBlock(Func<MyCubeBlockDefinition, bool> pick, Func<MyCubeBlockDefinition, int> rank)
        {
            MyCubeBlockDefinition best = null;
            int bestRank = int.MaxValue;
            foreach (var d in MyDefinitionManager.Static.GetAllDefinitions())
            {
                var cb = d as MyCubeBlockDefinition;
                if (cb == null || !cb.Public || !pick(cb)) continue;
                int r = rank(cb);
                if (r < bestRank) { best = cb; bestRank = r; }
            }
            return best;
        }

        private static MyObjectBuilder_CubeBlock Block(MyCubeBlockDefinition def, Vector3I at, Base6Directions.Direction fwd, Base6Directions.Direction up)
        {
            var ob = (MyObjectBuilder_CubeBlock)MyObjectBuilderSerializer.CreateNewObject(def.Id);
            ob.Min = at;
            ob.BlockOrientation = new SerializableBlockOrientation(fwd, up);
            ob.IntegrityPercent = 1f;
            ob.BuildPercent = 1f;
            var fb = ob as MyObjectBuilder_FunctionalBlock;
            if (fb != null) fb.Enabled = true;
            return ob;
        }

        // A simple rover: 3 x 5 armour body, a battery, four suspensions whose wheels the game adds itself.
        // Large grid by default; small grid on request.
        private Vehicle SpawnRover(Vector3D surface, Vector3D up, Vector3D fwd, string name, MyCubeSize size = MyCubeSize.Large)
        {
            bool small = size == MyCubeSize.Small;
            var armor = MyDefinitionManager.Static.GetCubeBlockDefinition(new MyDefinitionId(typeof(MyObjectBuilder_CubeBlock), small ? "SmallBlockArmorBlock" : "LargeBlockArmorBlock"));
            var susp = FindBlock(d => d is MyMotorSuspensionDefinition && d.CubeSize == size && d.Size == Vector3I.One && !d.Id.SubtypeName.ToLowerInvariant().Contains("mirror"),
                                 d => d.Id.SubtypeName == (small ? "SmallSuspension3x3" : "Suspension3x3") ? 0 : d.Id.SubtypeName.Contains("3x3") ? 1 : 2);
            var battery = FindBlock(d => d is MyBatteryBlockDefinition && d.CubeSize == size && d.Size == Vector3I.One,
                                    d => d.Id.SubtypeName == (small ? "SmallBlockSmallBatteryBlock" : "LargeBlockBatteryBlock") ? 0 : 1);
            if (armor == null || susp == null)
            {
                Log.Warn("GWTEST rover parts not found (armour " + (armor != null) + ", suspension " + (susp != null) + ")");
                return null;
            }
            var grid = new MyObjectBuilder_CubeGrid
            {
                EntityId = 1,
                GridSizeEnum = size,
                IsStatic = false,
                Handbrake = true,
                PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.CastShadows,
                PositionAndOrientation = new MyPositionAndOrientation(MatrixD.CreateWorld(surface + up * (small ? 1.9 : 5.25), fwd, up)),
                DisplayName = "GWTEST " + name
            };
            for (int x = -1; x <= 1; x++)
                for (int z = -2; z <= 2; z++)
                    grid.CubeBlocks.Add(Block(armor, new Vector3I(x, 0, z), Base6Directions.Direction.Forward, Base6Directions.Direction.Up));
            if (battery != null)
            {
                var bb = Block(battery, new Vector3I(0, 1, 0), Base6Directions.Direction.Forward, Base6Directions.Direction.Up);
                var bob = bb as MyObjectBuilder_BatteryBlock;
                if (bob != null) { bob.CurrentStoredPower = ((MyBatteryBlockDefinition)battery).MaxStoredPower; bob.ProducerEnabled = true; }
                grid.CubeBlocks.Add(bb);
            }
            foreach (int x in new[] { -2, 2 })
                foreach (int z in new[] { -2, 2 })
                    grid.CubeBlocks.Add(Block(susp, new Vector3I(x, 0, z), Base6Directions.Direction.Down, x < 0 ? Base6Directions.Direction.Left : Base6Directions.Direction.Right));
            MyAPIGateway.Entities.RemapObjectBuilder(grid);
            var e = MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(grid) as MyCubeGrid;
            if (e == null) { Log.Warn("GWTEST could not create rover " + name); return null; }
            int wheels = 0;
            string err = null;
            foreach (var s in e.GetFatBlocks().OfType<IMyMotorSuspension>().ToList())
            {
                string why;
                if (AddWheel(s, out why)) wheels++; else err = why;
            }
            Log.Info("GWTEST rover " + name + " (" + size + " grid): " + wheels + " of 4 wheels added (" + susp.Id.SubtypeName + ", battery " + (battery?.Id.SubtypeName ?? "none") + ")" + (err != null ? " - " + err : ""));
            return new Vehicle { Name = name, Anchor = e.EntityId };
        }

        private static MethodInfo _addTop;

        // The suspension's own "Add wheel" (the method the game runs when a suspension is built).
        private static bool AddWheel(IMyMotorSuspension s, out string why)
        {
            why = null;
            if (_addTop == null)
            {
                foreach (var name in new[] { "CreateTopPartAndAttach", "RecreateTop" })
                {
                    for (var t = s.GetType(); t != null && _addTop == null; t = t.BaseType)
                        _addTop = t.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly).FirstOrDefault(m => m.Name == name);
                    if (_addTop != null) break;
                }
                if (_addTop == null) { why = "no add-wheel method found"; return false; }
                Log.Info("GWTEST add wheel via " + _addTop.DeclaringType.Name + "." + _addTop.Name + "(" + string.Join(", ", _addTop.GetParameters().Select(p => p.ParameterType.Name)) + ")");
            }
            var ps = _addTop.GetParameters();
            var args = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                var pt = ps[i].ParameterType;
                if (pt == typeof(long) || pt == typeof(long?)) args[i] = 0L;
                else if (pt == typeof(bool)) args[i] = true;
                else if (pt.IsEnum) { try { args[i] = Enum.Parse(pt, "Normal"); } catch (Exception) { args[i] = Enum.ToObject(pt, 0); } }
                else args[i] = null;
            }
            try { _addTop.Invoke(s, args); }
            catch (Exception e) { why = "add wheel failed: " + (e.InnerException ?? e).Message; return false; }
            if (s.Top == null) { why = "the game did not add a wheel"; return false; }
            return true;
        }

        private static readonly HashSet<string> KeepOn = new HashSet<string> { "MyObjectBuilder_MotorSuspension", "MyObjectBuilder_BatteryBlock", "MyObjectBuilder_Reactor", "MyObjectBuilder_Cockpit" };

        private Vehicle SpawnPrefab(MyObjectBuilder_CubeGrid[] source, Vector3D surface, Vector3D up, Vector3D fwd, string name)
        {
            var grids = source.Select(g => (MyObjectBuilder_CubeGrid)g.Clone()).ToList();
            var main = grids.OrderByDescending(g => g.CubeBlocks.Count).First();
            var m0 = main.PositionAndOrientation.HasValue ? main.PositionAndOrientation.Value.GetMatrix() : MatrixD.Identity;
            var inv0 = MatrixD.Invert(m0);

            // Which way is down for this prefab: from the body's middle towards its wheels, snapped to an axis.
            var bodyC = Vector3D.Zero; int nb = 0;
            var wheelC = Vector3D.Zero; int nw = 0;
            var corners = new List<Vector3D>();
            foreach (var g in grids)
            {
                var rel = (g.PositionAndOrientation.HasValue ? g.PositionAndOrientation.Value.GetMatrix() : MatrixD.Identity) * inv0;
                float gs = MyDefinitionManager.Static.GetCubeSize(g.GridSizeEnum);
                bool isWheel = g.CubeBlocks.Count == 1 && g.CubeBlocks[0] is MyObjectBuilder_Wheel;
                foreach (var b in g.CubeBlocks)
                {
                    MyCubeBlockDefinition def;
                    var size = Vector3I.One;
                    if (MyDefinitionManager.Static.TryGetCubeBlockDefinition(b.GetId(), out def)) size = def.Size;
                    MyBlockOrientation o = b.BlockOrientation;
                    Matrix om; o.GetMatrix(out om);
                    var rs = Vector3I.Abs(Vector3I.Round(Vector3.TransformNormal(new Vector3(size), om)));
                    Vector3I mn = b.Min;
                    var mx = mn + rs - Vector3I.One;
                    var lo = (new Vector3D(mn) - 0.5) * gs;
                    var hi = (new Vector3D(mx) + 0.5) * gs;
                    for (int c = 0; c < 8; c++)
                        corners.Add(Vector3D.Transform(new Vector3D((c & 1) == 0 ? lo.X : hi.X, (c & 2) == 0 ? lo.Y : hi.Y, (c & 4) == 0 ? lo.Z : hi.Z), rel));
                    var mid = Vector3D.Transform((lo + hi) / 2, rel);
                    if (isWheel) { wheelC += mid; nw++; } else { bodyC += mid; nb++; }
                }
                g.IsStatic = false;
                g.LinearVelocity = Vector3.Zero;
                g.AngularVelocity = Vector3.Zero;
                g.Handbrake = true;
                g.PersistentFlags |= MyPersistentEntityFlags2.InScene;
                foreach (var b in g.CubeBlocks)
                {
                    var fb = b as MyObjectBuilder_FunctionalBlock;
                    if (fb != null && !KeepOn.Contains(b.TypeId.ToString())) fb.Enabled = false;
                }
            }
            if (nw == 0 || nb == 0) return null;
            var down = wheelC / nw - bodyC / nb;
            Vector3D localUp;
            var ad = new Vector3D(Math.Abs(down.X), Math.Abs(down.Y), Math.Abs(down.Z));
            if (ad.Y >= ad.X && ad.Y >= ad.Z) localUp = new Vector3D(0, -Math.Sign(down.Y), 0);
            else if (ad.X >= ad.Z) localUp = new Vector3D(-Math.Sign(down.X), 0, 0);
            else localUp = new Vector3D(0, 0, -Math.Sign(down.Z));
            var localFwd = Math.Abs(localUp.Y) > 0.5 ? Vector3D.Forward : Vector3D.Up;
            var bl = MatrixD.CreateWorld(Vector3D.Zero, localFwd, localUp);
            var bw = MatrixD.CreateWorld(Vector3D.Zero, fwd, up);
            var w0 = MatrixD.Transpose(bl) * bw;
            double lowest = corners.Min(c => Vector3D.Dot(c, localUp));
            w0.Translation = surface + up * (1.2 - lowest);

            foreach (var g in grids)
            {
                var rel = (g.PositionAndOrientation.HasValue ? g.PositionAndOrientation.Value.GetMatrix() : MatrixD.Identity) * inv0;
                var w = rel * w0;
                g.PositionAndOrientation = new MyPositionAndOrientation(w);
            }
            MyAPIGateway.Entities.RemapObjectBuilderCollection(grids);
            main.DisplayName = "GWTEST " + name;
            long anchor = 0;
            foreach (var g in grids)
            {
                var e = MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(g);
                if (e == null) { Log.Warn("GWTEST could not create a grid of " + name); continue; }
                if (g == main) anchor = e.EntityId;
            }
            if (anchor == 0) return null;
            return new Vehicle { Name = name, Anchor = anchor };
        }

        // A one-block station at a point (to block a wheel's place).
        private static MyCubeGrid SpawnBlock(Vector3D at, MyCubeSize size, MatrixD orient)
        {
            var ob = new MyObjectBuilder_CubeGrid
            {
                EntityId = 1,
                GridSizeEnum = size,
                IsStatic = true,
                PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.CastShadows,
                PositionAndOrientation = new MyPositionAndOrientation(at, (Vector3)orient.Forward, (Vector3)orient.Up),
                DisplayName = "GWTEST blocker"
            };
            ob.CubeBlocks.Add(new MyObjectBuilder_CubeBlock
            {
                SubtypeName = size == MyCubeSize.Large ? "LargeBlockArmorBlock" : "SmallBlockArmorBlock",
                Min = new SerializableVector3I(0, 0, 0),
                BlockOrientation = new SerializableBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Up)
            });
            MyAPIGateway.Entities.RemapObjectBuilder(ob);
            return MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(ob) as MyCubeGrid;
        }
    }
}
