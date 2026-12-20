// CI ONLY. Never shipped. Runs on a dedicated server with the GW planet (test copy), the PC water script and
// the GW Ballast Tank mod loaded, plus a stand-in for the GwWater server plugin (see ci/harness/CiHost.cs).
// Results go to the game log as lines starting with "GWTEST".
//
// Phase P: the plugin stand-in runs the water; the PC script must stand by (no double lift).
// Phase S: the plugin stand-in is off; the PC script runs the water.
// Phase L: like S, with lag protection forced on (grids updated every 4th tick with a 4x push), so a busy
//          server's boats and submarines must still behave the same. Speeds there are 1 s averages.
// In both: rafts float at the waterline, submarines with Ballast Tanks hold depth / dive / surface,
// a tank that is switched off floats, the open-pit mine is dry, a block inside a closed hull stays dry.
using System;
using System.Collections.Generic;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace GoldensWasteland.Water
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public class GwWaterSelfTest : MySessionComponentBase
    {
        private const int Sec = 60;
        private int _t;
        private MyPlanet _planet;
        private WaterEngine.Ocean _ocean;
        private Vector3D _dir, _c, _fwd, _side;
        private double _seaR, _floorDepth;
        private bool _done, _ok = true;
        private readonly List<Probe> _probes = new List<Probe>();
        private int _phaseStart = -1;
        private string _phase = "";

        private enum Expect { Waterline, HoldDepth, Sink, Surface, FloatHigh, NoRise }

        private class Probe
        {
            public string Name; public IMyCubeGrid Grid; public Expect Expect; public string Phase;
            public double SpawnH = double.NaN, StartH = double.NaN, H10 = double.NaN, PrevH = double.NaN, LastH, LastV;
            public double MinLate = double.MaxValue, MaxLate = double.MinValue, MaxAbsVLate;
        }

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("GWTEST " + s); }

        private void Check(bool pass, string what)
        {
            Log((pass ? "PASS " : "FAIL ") + what);
            if (!pass) _ok = false;
        }

        public override void UpdateAfterSimulation()
        {
            if (_done || MyAPIGateway.Multiplayer == null || !MyAPIGateway.Multiplayer.IsServer) return;
            _t++;
            try { Step(); }
            catch (Exception e) { Log("RESULT FAIL exception " + e); Log("DONE"); _done = true; }
        }

        private static WaterSession W { get { return WaterSession.Instance; } }

        private void Step()
        {
            if (_t == 1 * Sec)
            {
                Log("water session " + (W == null ? "MISSING" : "present, version " + WaterEngine.Version) + ", surface " + (W == null ? "-" : W.SurfaceInfo));
                var p = MyAPIGateway.Session.VoxelMaps.SpawnPlanet("GWWastelandS4", 120000f, 4242, Vector3D.Zero);
                _planet = p as MyPlanet;
                Log("spawned planet: " + (_planet == null ? "NULL" : _planet.Generator.Id.SubtypeName + " avg radius " + _planet.AverageRadius));
                if (_planet == null || W == null) Finish("setup");
                return;
            }
            if (_t == 4 * Sec) { Setup(); return; }
            if (_t == 5 * Sec) { MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|on"); return; }
            if (_t == 6 * Sec) { StartCalibration(); return; }
            if (_t == 8 * Sec) { StartPhaseP(); return; }
            if (_t == 49 * Sec) { EndPhase(); MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|status"); return; }
            if (_t == 50 * Sec) { MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|off"); return; }
            if (_t == 54 * Sec) { StartPhaseS(); return; }
            if (_t == 95 * Sec) { EndPhase(); return; }
            if (_t == 96 * Sec) { StartPhaseL(); return; }
            if (_t == 137 * Sec) { EndPhase(); W.Engine.Settings.MaxGridsEveryTick = _savedMaxGrids; Finish(null); return; }
            if (_calibStart >= 0) Calibrate();
            if (_phaseStart >= 0 && (_t - _phaseStart) % Sec == 0) Observe();
            if (_phase == "S" && _t - _phaseStart == 6 * Sec) EngineChecksS();
            if (_phase == "S" && _t - _phaseStart == 3 * Sec) ShelterChecks();
            if (_phase == "L" && _t - _phaseStart == 6 * Sec) LagChecks();
        }

        // ------------------------------------------------------------------ setup and engine checks

        private void Setup()
        {
            _c = _planet.PositionComp.GetPosition();
            var e = W.Engine;
            _ocean = e.OceanAt(_c + Vector3D.Up * _planet.AverageRadius);
            if (_ocean == null) { Finish("no ocean"); return; }
            Log("planet centre " + _c + ", dry areas: " + e.ZonesText().Replace('\n', ' '));

            int active = 0;
            foreach (var z in _ocean.Zones)
            {
                if (!z.BuiltIn) continue;
                if (z.Active) active++;
                Check(z.Active && z.ProbeHeight < -1500, string.Format("built-in dry area {0}: on={1}, ground at probe {2:0} m (expect < -1500)", z.Name, z.Active, z.ProbeHeight));
            }
            Check(active == 3, "3 built-in dry areas on (got " + active + ")");

            // a spot well out at sea: sea floor at least 700 m below the water
            var rnd = new Random(7);
            double best = 0;
            for (int i = 0; i < 600; i++)
            {
                var d = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                double depth = -e.TerrainHeight(_ocean, d);
                if (depth > best) { best = depth; _dir = d; }
                if (depth > 800) break;
            }
            _floorDepth = best;
            Log(string.Format("test spot dir {0}, sea floor {1:0} m below 0 m", _dir, best));
            if (best < 400) { Finish("no deep ocean found"); return; }
            string name;
            double h0 = W.HeightAboveSea(_c + _dir * _planet.AverageRadius, out name);
            _seaR = _planet.AverageRadius - h0;
            Log(string.Format("visible water at r={0:0.0} ({1:0.0} m below the 0 m sphere)", _seaR, _planet.AverageRadius - _seaR));
            _fwd = Vector3D.Normalize(Vector3D.Cross(_dir, Math.Abs(_dir.X) < 0.9 ? Vector3D.Right : Vector3D.Up));
            _side = Vector3D.Cross(_fwd, _dir);

            // underground = dry; open water above the sea floor = wet
            var below = _c + _dir * (_planet.AverageRadius - best - 60);
            var above = _c + _dir * (_planet.AverageRadius - best + 60);
            Check(e.IsUnderground(_ocean, below), "60 m under the sea floor counts as underground (dry)");
            Check(!e.IsUnderground(_ocean, above), "60 m above the sea floor is open water");
            Check(e.DryReason(_ocean, above, _dir, null) == null, "open water is wet: " + (e.DryReason(_ocean, above, _dir, null) ?? "wet"));

            // inside the open-pit mine (20 m above its floor) = dry area
            var mine = _ocean.Zones[0];
            double mineFloor = e.TerrainHeight(_ocean, mine.Dir);
            var inMine = _c + mine.Dir * (_ocean.SeaRadius + mineFloor + 20);
            string why = e.DryReason(_ocean, inMine, mine.Dir, null);
            Check(why != null && why.Contains("mine"), string.Format("20 m above the floor of {0} (ground {1:0} m) is dry: {2}", mine.Name, mineFloor, why ?? "WET"));
            Check(mineFloor < -1500, string.Format("mine floor really is deep: {0:0} m", mineFloor));

            // diagnostic: the planet's gravity from the centre outwards (natural gravity the water engine uses)
            var gp = new System.Text.StringBuilder("gravity profile (natural g by distance from the centre):");
            foreach (double r in new double[] { 57000, 58000, 58300, 59000, 59500, 59900, 59950, 60000, 60500, 61500, 63000, 63700, 64500 })
            {
                float itf;
                gp.AppendFormat(" {0:0}m={1:0.0000}", r, MyAPIGateway.Physics.CalculateNaturalGravityAt(_c + _dir * r, out itf).Length());
            }
            gp.AppendFormat(" | planet min radius {0:0}, max radius {1:0}, surface gravity {2}, falloff {3}",
                _planet.MinimumRadius, _planet.MaximumRadius, _planet.Generator.SurfaceGravity, _planet.Generator.GravityFalloffPower);
            Log(gp.ToString());

            // the slider mapping
            Check(Near(e.MapSlider(0), 3.0) && Near(e.MapSlider(100), 2.0) && Near(e.MapSlider(150), 1.0) && Near(e.MapSlider(140), 1.0) &&
                  Near(e.MapSlider(160), 1.0) && Near(e.MapSlider(180), 0.5) && Near(e.MapSlider(200), 0.0) && Near(e.MapSlider(120), 1.5),
                  "slider mapping 0/100/120/140/150/160/180/200 -> 3/2/1.5/1/1/1/0.5/0");

            // 1.2: bad settings are pulled into a safe range, and "set" refuses NaN / Infinity
            var bad = new WaterSettings
            {
                Buoyancy = double.NaN, LinearDrag = double.PositiveInfinity, SeaLevelMeters = 1e9, ScanIntervalTicks = 0,
                SelfRighting = -3, SurfaceModel = "../../evil.mwm", MaxFloatingItems = -5,
                ExtraDryZones = new List<DryZone> { new DryZone(), new DryZone { X = 1, RadiusMeters = double.NaN } }
            };
            bad.Clamp();
            Check(bad.Buoyancy == 2.0 && bad.LinearDrag == 0.6 && bad.SeaLevelMeters == 5000 && bad.ScanIntervalTicks == 1 &&
                  bad.SelfRighting == 0 && bad.SurfaceModel == "Models/Environment/Sky/CloudSphere.mwm" && bad.MaxFloatingItems == 0 &&
                  bad.ExtraDryZones.Count == 1 && bad.ExtraDryZones[0].RadiusMeters == 1000,
                  string.Format("bad settings are made safe: buoyancy {0}, linear drag {1}, sea level {2}, scan {3}, self-righting {4}, model {5}, items {6}, dry areas {7}",
                      bad.Buoyancy, bad.LinearDrag, bad.SeaLevelMeters, bad.ScanIntervalTicks, bad.SelfRighting, bad.SurfaceModel, bad.MaxFloatingItems, bad.ExtraDryZones.Count));
            var te = new WaterEngine();
            te.Settings.Clamp();
            string e1 = te.SetValue("Buoyancy", "NaN"), e2 = te.SetValue("LinearDrag", "Infinity"), e3 = te.SetValue("Buoyancy", "2.5");
            Check(e1 != null && e2 != null && e3 == null && te.Settings.Buoyancy == 2.5 && te.Settings.LinearDrag == 0.6,
                  "set refuses NaN and Infinity, takes a normal number (buoyancy " + te.Settings.Buoyancy + ", linear drag " + te.Settings.LinearDrag + ")");
        }

        private static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-6; }

        // ------------------------------------------------------------------ phases

        private void StartPhaseP()
        {
            Check(W.PluginMode && W.Engine.Suspended, "phase P: PC script stands by while the plugin runs (pluginMode=" + W.PluginMode + ", suspended=" + W.Engine.Suspended + ")");
            _phase = "P"; _phaseStart = _t;
            var o = _c + _dir * _seaR;
            SpawnRaft("P raft", o - _dir * 8, Expect.Waterline);
            SpawnSub("P hold 150", o - _dir * 30 + _side * 90, 150, true, Expect.HoldDepth);
            SpawnSub("P dive 200", o - _dir * 15 + _side * 180, 200, true, Expect.Sink);
            SpawnSub("P surface 100", o - _dir * 30 - _side * 90, 100, true, Expect.Surface);
            SpawnSub("P blow 0", o - _dir * 30 - _side * 180, 0, true, Expect.FloatHigh);
            SpawnSub("P tank off", o - _dir * 15 + _fwd * 90, 200, false, Expect.Surface);
            SpawnShelter("P shelter", o - _dir * 40 - _fwd * 120);
            // a raft in the open-pit mine, 30 m above its floor: must fall, not float up 1,700 m
            var mine = _ocean.Zones[0];
            double floor = W.Engine.TerrainHeight(_ocean, mine.Dir);
            var mf = Vector3D.Normalize(Vector3D.Cross(mine.Dir, Vector3D.Up));
            Spawn("P mine raft", _c + mine.Dir * (_ocean.SeaRadius + floor + 30), mf, mine.Dir, 3, 1, 3, false, -1, true, Expect.NoRise);
        }

        private void StartPhaseS()
        {
            Check(!W.PluginMode && !W.Engine.Suspended, "phase S: PC script runs the water again after the plugin stops (pluginMode=" + W.PluginMode + ", suspended=" + W.Engine.Suspended + ")");
            _phase = "S"; _phaseStart = _t;
            var o = _c + _dir * _seaR;
            SpawnRaft("S raft", o - _dir * 8, Expect.Waterline);
            SpawnSub("S hold 150", o - _dir * 30 + _side * 90, 150, true, Expect.HoldDepth);
            SpawnSub("S dive 180", o - _dir * 15 + _side * 180, 180, true, Expect.Sink);
            SpawnSub("S surface 100", o - _dir * 30 - _side * 90, 100, true, Expect.Surface);
            SpawnShelter("S shelter", o - _dir * 40 - _fwd * 120);
            // a big heavy hull: one tank (1000 t) can only control part of it
            Spawn("S heavy", o - _dir * 25 + _fwd * 150, _fwd, _dir, 9, 5, 9, false, 200, true, Expect.Sink, "LargeHeavyBlockArmorBlock");
        }

        private int _savedMaxGrids = 120;

        private void StartPhaseL()
        {
            // force lag protection: more than 1 grid near the sea = updated in turns (every 4th tick at most)
            _savedMaxGrids = W.Engine.Settings.MaxGridsEveryTick;
            W.Engine.Settings.MaxGridsEveryTick = 1;
            _phase = "L"; _phaseStart = _t;
            var o = _c + _dir * _seaR;
            SpawnRaft("L raft", o - _dir * 8, Expect.Waterline);
            SpawnSub("L hold 150", o - _dir * 30 + _side * 90, 150, true, Expect.HoldDepth);
            SpawnSub("L dive 200", o - _dir * 15 + _side * 180, 200, true, Expect.Sink);
            SpawnSub("L surface 100", o - _dir * 30 - _side * 90, 100, true, Expect.Surface);
            SpawnSub("L blow 0", o - _dir * 30 - _side * 180, 0, true, Expect.FloatHigh);
        }

        private void LagChecks()
        {
            var e = W.Engine;
            Check(e.Stride == 4 && e.StrideWhy.Contains("grids near the sea"),
                  "lag protection on: grids updated every " + e.Stride + " ticks (" + e.StrideWhy + ")");
            Check(e.StatusText().Contains("Lag protection"), "status shows the lag protection: " + e.StatusText());
        }

        private void EngineChecksS()
        {
            var e = W.Engine;
            foreach (var p in _probes)
            {
                if (p.Phase != "S" || p.Grid == null) continue;
                var bg = e.BallastOf(p.Grid);
                if (p.Name == "S hold 150")
                    Check(bg != null && bg.Working == 1 && Near2(bg.Authority, 1) && Near2(bg.Target, 1.0), "hold sub: 1 tank, full control, target lift 1.0: " + Describe(bg));
                if (p.Name == "S dive 180")
                    Check(bg != null && Near2(bg.Target, 0.5), "dive sub at 180: target lift 0.5: " + Describe(bg));
                if (p.Name == "S heavy")
                {
                    double expectAuth = bg == null || bg.Mass <= 0 ? 0 : Math.Min(1, 1000000.0 / bg.Mass);
                    Check(bg != null && bg.Mass > 1100000 && Near2(bg.Authority, expectAuth) && Math.Abs(bg.Target - (2.0 - 2.0 * expectAuth)) < 0.02,
                          string.Format("heavy hull: tank controls only part of it (expect authority {0:0.00}, target {1:0.00}): {2}", expectAuth, 2.0 - 2.0 * expectAuth, Describe(bg)));
                }
            }
        }

        private static bool Near2(double a, double b) { return Math.Abs(a - b) < 0.02; }

        private static string Describe(WaterEngine.BallastGroup bg)
        {
            if (bg == null) return "no ballast data";
            return string.Format("tanks {0}/{1}, slider {2:0.0}, authority {3:0.000}, mass {4:0} kg, target {5:0.000}, current {6:0.000}, holding {7}, trim {8:0.0000}, tank virtual mass {9:0} kg",
                bg.Working, bg.Tanks, bg.Slider, bg.Authority, bg.Mass, bg.Target, bg.Current, bg.Holding, bg.Trim, bg.VirtualKg);
        }

        private void Observe()
        {
            int since = (_t - _phaseStart) / Sec;
            var e = W.Engine;
            foreach (var p in _probes)
            {
                if (p.Phase != _phase) continue;
                if (p.Grid == null || p.Grid.Physics == null || p.Grid.MarkedForClose) { Log(p.Name + ": gone"); continue; }
                var com = p.Grid.Physics.CenterOfMassWorld;
                string n;
                double h = W.HeightAboveSea(com, out n);
                var up = Vector3D.Normalize(com - _c);
                double v = Vector3D.Dot(p.Grid.Physics.LinearVelocity, up);
                // under lag protection the speed saw-tooths within each 4-tick turn: use the 1 s average there
                if (_phase == "L") v = double.IsNaN(p.PrevH) ? v : h - p.PrevH;
                p.PrevH = h;
                if (double.IsNaN(p.StartH)) p.StartH = h;
                if (since == 10) p.H10 = h;
                if (since >= 30)
                {
                    p.MinLate = Math.Min(p.MinLate, h); p.MaxLate = Math.Max(p.MaxLate, h);
                    p.MaxAbsVLate = Math.Max(p.MaxAbsVLate, Math.Abs(v));
                }
                p.LastH = h; p.LastV = v;
                if (since % 5 == 0 || since <= 3)
                    Log(string.Format("{0} t={1}s {2}: height {3:0.00} m, vertical {4:0.00} m/s{5}", _phase, since, p.Name, h, v,
                        e.Suspended ? "" : " | " + Describe(e.BallastOf(p.Grid)) + (e.DryReasonOf(p.Grid) != null ? " | dry: " + e.DryReasonOf(p.Grid) : "")));
            }
            if (since % 10 == 0) Log(string.Format("{0} t={1}s script engine: {2}", _phase, since, e.StatusText()));
        }

        private void EndPhase()
        {
            double surf = double.NaN, blow = double.NaN;
            foreach (var p in _probes)
            {
                if (p.Phase != _phase) continue;
                string what = string.Format("{0}: start {1:0.0} m, at 10 s {2:0.0} m, end {3:0.00} m (last 10 s {4:0.00}..{5:0.00}), vertical {6:0.00} m/s",
                    p.Name, p.StartH, p.H10, p.LastH, p.MinLate, p.MaxLate, p.LastV);
                switch (p.Expect)
                {
                    case Expect.Waterline:
                        Check(p.MinLate > -0.35 && p.MaxLate < 0.35 && p.MaxAbsVLate < 0.2, "floats at the waterline, no double lift: " + what); break;
                    case Expect.HoldDepth:
                        Check(p.LastH < -15 && Math.Abs(p.LastH - p.H10) < 1.0 && p.MaxAbsVLate < 0.06, "holds its depth: " + what);
                        Check(Math.Abs(p.StartH - p.SpawnH) < 1.5 && Math.Abs(p.LastH - p.SpawnH) < 2.0,
                              string.Format("a new submarine is caught at once and stays near where it was put: {0}: put at {1:0.00} m, after 1 s {2:0.00} m, end {3:0.00} m",
                                            p.Name, p.SpawnH, p.StartH, p.LastH));
                        if (!W.Engine.Suspended)
                        {
                            var hb = W.Engine.BallastOf(p.Grid);
                            Check(hb != null && hb.Holding && Math.Abs(hb.Trim) < 0.06, "hold-depth auto trim stays small (under 6% of the weight): " + Describe(hb));
                        }
                        break;
                    case Expect.Sink:
                        if (p.Name == "S heavy") break; // only the engine numbers are checked for this one
                        Check(p.LastH < p.StartH - 50 && p.LastV < -1.0, "dives: " + what); break;
                    case Expect.Surface:
                        Check(Math.Abs(p.LastH) < 1.5 && p.MaxAbsVLate < 0.4, "surfaces and floats: " + what);
                        if (p.Name.Contains("surface")) surf = p.LastH;
                        break;
                    case Expect.FloatHigh:
                        Check(p.LastH > 0.5 && p.LastH < 2.5, "blown tanks float higher: " + what); blow = p.LastH; break;
                    case Expect.NoRise:
                        Check(p.LastH < p.StartH + 1.0 && (!p.Name.Contains("mine") || p.LastH < -1000), "stays dry (does not float up): " + what); break;
                }
            }
            if (!double.IsNaN(surf) && !double.IsNaN(blow))
                Check(blow > surf + 0.5, string.Format("blown tanks ride higher than normal ({0:0.00} vs {1:0.00} m)", blow, surf));
            foreach (var p in _probes)
                if (p.Phase == _phase && p.Grid != null && !p.Grid.MarkedForClose) p.Grid.Close();
            foreach (var g in _statics)
                if (g != null && !g.MarkedForClose) g.Close();
            _statics.Clear();
            _phaseStart = -1;
        }

        private void Finish(string setupFailure)
        {
            if (setupFailure != null) { Log("FAIL setup: " + setupFailure); _ok = false; }
            Log("RESULT " + (_ok ? "PASS" : "FAIL"));
            Log("DONE");
            _done = true;
        }

        // ------------------------------------------------------------------ calibration (diagnostic only)
        // Identical small rafts 1,500 m up in the air, far from any water. Each tick the test pushes some of them up
        // with exactly their weight in the ways the water engine does. A raft that still speeds up downwards shows a
        // difference between the force the engine computes and what the game really applies.

        private class Calib { public string Name; public IMyCubeGrid Grid; public int Mode; public double V1 = double.NaN; }
        private readonly List<Calib> _calib = new List<Calib>();
        private int _calibStart = -1;

        private void StartCalibration()
        {
            _calibStart = _t;
            var o = _c + _dir * (_seaR + 1500);
            string[] names = { "free fall", "push m*g at COM", "push -m*gridGravity at COM", "push half at COM half at 8 corners",
                               "push m*g without a position", "tank at 200 + push m*g at COM", "tank off + push m*g at COM" };
            for (int i = 0; i < names.Length; i++)
            {
                float slider = i == 5 || i == 6 ? 200 : -1;
                var g = Build("C " + names[i], o + _side * (i - 3) * 70, _fwd, _dir, 3, 1, 3, false, slider, i != 6, "LargeBlockArmorBlock", false);
                if (g != null) _calib.Add(new Calib { Name = names[i], Grid = g, Mode = i });
            }
        }

        private void Calibrate()
        {
            int since = _t - _calibStart;
            foreach (var c in _calib)
            {
                var grid = c.Grid;
                if (grid == null || grid.Physics == null || grid.MarkedForClose) continue;
                var phys = grid.Physics;
                var com = phys.CenterOfMassWorld;
                float itf;
                Vector3 gn = MyAPIGateway.Physics.CalculateNaturalGravityAt(com, out itf);
                float m = phys.Mass;
                switch (c.Mode)
                {
                    case 1: case 5: case 6: phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, -gn * m, com, null); break;
                    case 2: phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, -phys.Gravity * m, com, null); break;
                    case 3:
                        phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, -gn * m * 0.5f, com, null);
                        var box = grid.LocalAABB;
                        var wm = grid.WorldMatrix;
                        for (int i = 0; i < 8; i++)
                        {
                            var local = new Vector3D((i & 1) == 0 ? box.Min.X : box.Max.X, (i & 2) == 0 ? box.Min.Y : box.Max.Y, (i & 4) == 0 ? box.Min.Z : box.Max.Z);
                            phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, -gn * m * (0.5f / 8), Vector3D.Transform(local, wm), null);
                        }
                        break;
                    case 4: phys.AddForce(MyPhysicsForceType.APPLY_WORLD_FORCE, -gn * m, null, null); break;
                }
                if (since % Sec == 0)
                {
                    var up = Vector3D.Normalize(com - _c);
                    double v = Vector3D.Dot(phys.LinearVelocity, up);
                    int s = since / Sec;
                    if (s == 1) c.V1 = v;
                    if (s == 1 || s == 6)
                        Log(string.Format("C t={0}s {1}: vertical {2:0.0000} m/s, natural g {3:0.0000}, grid gravity {4:0.0000}, mass {5:0.0} kg, accel {6:0.0000}",
                            s, c.Name, v, gn.Length(), phys.Gravity.Length(), m, Vector3D.Dot(phys.LinearAcceleration, up)));
                    if (s == 6)
                        Log(string.Format("C RESULT {0}: average vertical acceleration t=1..6 s = {1:0.0000} m/s2 (0 = the push cancels gravity exactly)",
                            c.Name, (v - c.V1) / 5.0));
                }
            }
            if (since >= 6 * Sec)
            {
                foreach (var c in _calib)
                    if (c.Grid != null && !c.Grid.MarkedForClose) c.Grid.Close();
                _calib.Clear();
                _calibStart = -1;
            }
        }

        // ------------------------------------------------------------------ spawning

        private void SpawnRaft(string name, Vector3D pos, Expect expect)
        {
            Spawn(name, pos, _fwd, _dir, 5, 1, 7, false, -1, true, expect);
        }

        // A closed 5 x 3 x 5 hull of light armour with one Ballast Tank in the middle.
        private void SpawnSub(string name, Vector3D pos, float slider, bool tankOn, Expect expect)
        {
            Spawn(name, pos, _fwd, _dir, 5, 3, 5, false, slider, tankOn, expect);
        }

        // A static hollow 7 x 5 x 7 box (an underwater base) with a loose armour block inside.
        private void SpawnShelter(string name, Vector3D pos)
        {
            Spawn(name + " base", pos, _fwd, _dir, 7, 5, 7, true, -1, true, Expect.NoRise, "LargeBlockArmorBlock", true);
            // the loose block starts in the middle of the inside, 2.5 m above the inner floor: it must fall, not float up
            Spawn(name + " loose block", pos, _fwd, _dir, 1, 1, 1, false, -1, true, Expect.NoRise);
        }

        private void Spawn(string name, Vector3D pos, Vector3D forward, Vector3D up, int sx, int sy, int sz, bool isStatic,
                           float slider, bool tankOn, Expect expect, string armor = "LargeBlockArmorBlock", bool hollow = false)
        {
            var grid = Build(name, pos, forward, up, sx, sy, sz, isStatic, slider, tankOn, armor, hollow);
            if (grid == null) { _ok = false; return; }
            string ocean;
            if (!isStatic) _probes.Add(new Probe { Name = name, Grid = grid, Expect = expect, Phase = _phase, SpawnH = W.HeightAboveSea(pos, out ocean) });
            else _statics.Add(grid);
            if (hollow) _shelterCheck.Add(new ShelterCheck { Base = grid, Center = pos, Up = up, Phase = _phase });
        }

        private IMyCubeGrid Build(string name, Vector3D pos, Vector3D forward, Vector3D up, int sx, int sy, int sz, bool isStatic,
                                  float slider, bool tankOn, string armor, bool hollow)
        {
            var ob = new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = MyCubeSize.Large,
                IsStatic = isStatic,
                PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled,
                PositionAndOrientation = new MyPositionAndOrientation(pos, forward, up),
                DisplayName = "GWTEST " + name,
            };
            int hx = sx / 2, hy = sy / 2, hz = sz / 2;
            for (int x = -hx; x <= hx; x++)
                for (int y = -hy; y <= hy; y++)
                    for (int z = -hz; z <= hz; z++)
                    {
                        bool shell = x == -hx || x == hx || y == -hy || y == hy || z == -hz || z == hz;
                        if (hollow && !shell) continue;
                        var at = new SerializableVector3I(x, y, z);
                        var orient = new SerializableBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Up);
                        if (slider >= 0 && x == 0 && y == 0 && z == 0)
                        {
                            ob.CubeBlocks.Add(new MyObjectBuilder_SpaceBall
                            {
                                SubtypeName = "GW_BallastTankLarge", Min = at, BlockOrientation = orient,
                                VirtualMass = slider, Enabled = tankOn
                            });
                            continue;
                        }
                        ob.CubeBlocks.Add(new MyObjectBuilder_CubeBlock { SubtypeName = armor, Min = at, BlockOrientation = orient });
                    }
            MyAPIGateway.Entities.RemapObjectBuilder(ob);
            var grid = MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(ob) as IMyCubeGrid;
            Log("spawned " + name + ": " + (grid == null ? "FAILED" : "ok, mass " + (grid.Physics == null ? 0 : grid.Physics.Mass) + " kg, static " + isStatic));
            return grid;
        }

        private readonly List<IMyCubeGrid> _statics = new List<IMyCubeGrid>();
        private class ShelterCheck { public IMyCubeGrid Base; public Vector3D Center, Up; public string Phase; public bool Done; }
        private readonly List<ShelterCheck> _shelterCheck = new List<ShelterCheck>();

        private void ShelterChecks()
        {
            var e = W.Engine;
            foreach (var sc in _shelterCheck)
            {
                if (sc.Done || sc.Phase != "S") continue;
                sc.Done = true;
                var inside = e.ShelterAt(sc.Center, sc.Up, null);
                var outside = e.ShelterAt(sc.Center + sc.Up * 40, sc.Up, null);
                Check(inside != null, "inside the closed base counts as dry: " + (inside == null ? "no" : inside.DisplayName));
                Check(outside == null, "40 m above the base is open water: " + (outside == null ? "yes" : "no, " + outside.DisplayName));
            }
        }
    }
}
