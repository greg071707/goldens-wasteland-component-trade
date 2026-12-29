// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// CI ONLY. Never shipped. Runs on a dedicated server with the GW planet (test copy), the PC water script and
// the GW Ballast Tank mod loaded, plus a stand-in for the GwWater server plugin (see ci/harness/CiHost.cs).
// Results go to the game log as lines starting with "GWTEST".
//
// Phase P: the plugin stand-in runs the water; the PC script must stand by (no double lift).
// Phase S: the plugin stand-in is off; the PC script runs the water.
// 1.3: only Ballast Tanks float a grid (a bare hull sinks), a tank lifts at most its BallastLift, a 3x3x3 tank
//      lifts 64 times a 1x1x1 tank, thrusters stop under water and propellers only run in water. The phases use
//      test-size tank lift (a 1x1x1 tank lifts 1,000 t) so the 1.2 float/dive/hold numbers still apply.
// Phase L: like S, with lag protection forced on (grids updated every 4th tick with a 4x push), so a busy
//          server's boats and submarines must still behave the same. Speeds there are 1 s averages.
// In both: rafts float at the waterline, submarines with Ballast Tanks hold depth / dive / surface,
// a tank that is switched off floats, the open-pit mine is dry, a block inside a closed hull stays dry.
using System;
using System.Collections.Generic;
using System.Linq;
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
        private bool _done, _partDone, _ok = true;
        // The parts of the test, in this order. "hull" is the list of times in Step, the others run in the plugin's
        // stand-in, one after the other. A run can be told to do only some of them.
        private static readonly string[] Hosted = { "deep", "waves", "float", "props", "haze", "controls" };
        private string[] _parts = { "hull", "deep", "waves", "float", "props", "haze", "controls" };
        private string _part;
        private int _partFrom;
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
            if (_t == 4 * Sec)
            {
                MyAPIGateway.Utilities.RegisterMessageHandler(WaterEngine.ModMessageId, Heard);
                Setup();
                return;
            }
            if (_t == 5 * Sec)
            {
                MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|set BallastLift " + TestLift);
                MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|on");
                MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|only?");
                if (_parts.Length < Hosted.Length + 1) Log("only these parts this time: " + string.Join(", ", _parts));
                return;
            }
            bool hull = _parts.Contains("hull");
            if (_t >= (hull ? 193 : 10) * Sec) { NextPart(); return; }
            if (!hull) return;
            if (_t == 6 * Sec) { StartCalibration(); return; }
            if (_t == 8 * Sec) { StartPhaseP(); return; }
            if (_t == 49 * Sec) { MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|smooth"); EndPhase(); MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|status"); return; }
            if (_t == 50 * Sec) { MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|off"); return; }
            if (_t == 54 * Sec) { StartPhaseS(); return; }
            if (_t == 95 * Sec) { EndPhase(); return; }
            if (_t == 96 * Sec) { StartPhaseL(); return; }
            if (_t == 137 * Sec) { EndPhase(); W.Engine.Settings.MaxGridsEveryTick = _savedMaxGrids; return; }
            if (_t == 138 * Sec) { StartPhaseD(); return; }
            if (_phase == "D" && _phaseStart >= 0) StepPhaseD();
            if (_t == 190 * Sec)
            {
                EndPhaseD();
                MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|on");
                return;
            }
            if (_calibStart >= 0) Calibrate();
            if (_phaseStart >= 0 && (_t - _phaseStart) % Sec == 0) Observe();
            if (_phase == "S" && _t - _phaseStart == 6 * Sec) EngineChecksS();
            if (_phase == "S" && _t - _phaseStart == 3 * Sec) ShelterChecks();
            if (_phase == "L" && _t - _phaseStart == 6 * Sec) LagChecks();
            if (_phase == "S" && _t - _phaseStart == 3 * Sec) ThrusterChecks(1);
            if (_phase == "S" && _t - _phaseStart == 4 * Sec) ThrusterChecks(2);
            if (_phase == "S" && _t - _phaseStart == 6 * Sec) ThrusterChecks(3);
        }

        private void Heard(object message)
        {
            var s = message as string;
            if (s == "GwWater.CiFail") _ok = false;
            else if (s == "GwWater.PartDone") _partDone = true;
            else if (s != null && s.StartsWith("GwWater.Only|")) _parts = s.Substring("GwWater.Only|".Length).Split(' ');
        }

        private void NextPart()
        {
            if (_part != null && !_partDone)
            {
                if (_t - _partFrom > 200 * Sec) Finish("the " + _part + " test did not finish");
                return;
            }
            int at = _part == null ? 0 : Array.IndexOf(Hosted, _part) + 1;
            while (at < Hosted.Length && !_parts.Contains(Hosted[at])) at++;
            if (at == Hosted.Length) { Finish(null); return; }
            _part = Hosted[at];
            _partDone = false;
            _partFrom = _t;
            MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.Ci|" + _part);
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
                SelfRighting = -3, SurfaceModel = "../../evil.mwm", MaxFloatingItems = -5, SurfaceDamping = double.NaN,
                ExtraDryZones = new List<DryZone> { new DryZone(), new DryZone { X = 1, RadiusMeters = double.NaN } }
            };
            bad.Clamp();
            Check(bad.Buoyancy == 2.0 && bad.LinearDrag == 0.6 && bad.SeaLevelMeters == 5000 && bad.ScanIntervalTicks == 1 &&
                  bad.SelfRighting == 0 && bad.SurfaceModel == "Models/Environment/Sky/CloudSphere.mwm" && bad.MaxFloatingItems == 0 &&
                  bad.ExtraDryZones.Count == 1 && bad.ExtraDryZones[0].RadiusMeters == 1000 && bad.SurfaceDamping == 3.0,
                  string.Format("bad settings are made safe: buoyancy {0}, linear drag {1}, sea level {2}, scan {3}, self-righting {4}, model {5}, items {6}, dry areas {7}, surface damping {8}",
                      bad.Buoyancy, bad.LinearDrag, bad.SeaLevelMeters, bad.ScanIntervalTicks, bad.SelfRighting, bad.SurfaceModel, bad.MaxFloatingItems, bad.ExtraDryZones.Count, bad.SurfaceDamping));
            LiftChecks();
            var te = new WaterEngine();
            te.Settings.Clamp();
            string e1 = te.SetValue("Buoyancy", "NaN"), e2 = te.SetValue("LinearDrag", "Infinity"), e3 = te.SetValue("Buoyancy", "2.5");
            Check(te.SetValue("SurfaceDamping", "4") == null && te.Settings.SurfaceDamping == 4 && te.ListSettings().Contains("SurfaceDamping 4"),
                  "the 1.3 wave damping can be set and is listed (" + te.Settings.SurfaceDamping + ")");
            Check(e1 != null && e2 != null && e3 == null && te.Settings.Buoyancy == 2.5 && te.Settings.LinearDrag == 0.6,
                  "set refuses NaN and Infinity, takes a normal number (buoyancy " + te.Settings.Buoyancy + ", linear drag " + te.Settings.LinearDrag + ")");
        }

        private static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-6; }

        // test-size tank lift (1,000 t for a 1x1x1 tank), so the test hulls behave like the 1.2 numbers
        private static readonly string[] Looks = { "DE", "US", "UK", "SU", "JP", "NL" };
        private const string TestLift = "GW_BallastTankLarge=1000,GW_BallastTank3x3Large=64000,GW_BallastTankSmall=50,GW_BallastTank3x3Small=3200";

        private void LiftChecks()
        {
            // the shipped numbers: 3x3x3 = 64 x 1x1x1, both grid sizes; hulls without tanks sink
            var d = new WaterSettings();
            d.Clamp();
            Check(Near(d.LiftKgOf("GW_BallastTank3x3Large"), 64 * d.LiftKgOf("GW_BallastTankLarge")) &&
                  Near(d.LiftKgOf("GW_BallastTank3x3Small"), 64 * d.LiftKgOf("GW_BallastTankSmall")) &&
                  Near(d.LiftKgOf("GW_BallastTankLarge"), 40000) && d.HullBuoyancy == 0,
                  string.Format("default lift: large 1x1x1 {0:0} kg, 3x3x3 {1:0} kg, small 1x1x1 {2:0} kg, 3x3x3 {3:0} kg, hull {4}",
                      d.LiftKgOf("GW_BallastTankLarge"), d.LiftKgOf("GW_BallastTank3x3Large"), d.LiftKgOf("GW_BallastTankSmall"),
                      d.LiftKgOf("GW_BallastTank3x3Small"), d.HullBuoyancy));
            // 1.7.1: the country looks lift exactly like the plain tank of their size, also with other numbers in BallastLift
            var mixed = new WaterSettings { BallastLift = new List<string> { "GW_BallastTankLarge=50", "GW_BallastTank_DE_S1=7" } };
            mixed.Clamp();
            bool same = Near(mixed.LiftKgOf("GW_BallastTank_US_L1"), 50000) && Near(mixed.LiftKgOf("GW_BallastTank_DE_S1"), 7000);
            foreach (var land in Looks)
                same &= Near(d.LiftKgOf("GW_BallastTank_" + land + "_L1"), 40000) && Near(d.LiftKgOf("GW_BallastTank_" + land + "_L3"), 2560000) &&
                        Near(d.LiftKgOf("GW_BallastTank_" + land + "_S1"), 1000) && Near(d.LiftKgOf("GW_BallastTank_" + land + "_S3"), 64000);
            Check(same && WaterSettings.PlainTankOf("GW_BallastTankLarge") == null && WaterSettings.PlainTankOf(null) == null, "country looks lift like the plain tanks");
            // a 1.2 config (two tank types listed) gets the 3x3x3 tanks added; bad lift entries are dropped
            var old = new WaterSettings { BallastSubtypes = new List<string> { "GW_BallastTankLarge", "GW_BallastTankSmall" },
                                          BallastLift = new List<string> { "GW_BallastTankLarge=40", "junk", "X=NaN", "Y=-5" } };
            old.Clamp();
            Check(old.BallastSubtypes.Contains("GW_BallastTank3x3Large") && old.BallastSubtypes.Contains("GW_BallastTank3x3Small") && old.BallastLift.Count == 1,
                  "1.2 config upgraded: subtypes " + string.Join(",", old.BallastSubtypes) + ", lift entries " + string.Join(",", old.BallastLift));
            // 1.6: a file saved by 1.5 gets the new crush numbers, but keeps what an admin changed; only once
            var was = new WaterSettings { CrushDepth = true, CrushZoneMeters = 200, CrushMinutes = 10, CrushWarnMeters = 100 };
            var own = new WaterSettings { CrushZoneMeters = 150, CrushMinutes = 5, CrushWarnMeters = 100 };
            was.Clamp(); own.Clamp();
            var again = new WaterSettings { SettingsVersion = WaterSettings.CurrentSettingsVersion, CrushZoneMeters = 200, CrushWhere = " Depth " };
            again.Clamp();
            Check(was.CrushDepth && was.CrushZoneMeters == 50 && was.CrushMinutes == 2 && was.CrushWarnMeters == 30 && was.CrushWhere == "floor" &&
                  own.CrushZoneMeters == 150 && own.CrushMinutes == 5 && own.CrushWarnMeters == 30 && again.CrushZoneMeters == 200 && again.CrushWhere == "depth",
                  string.Format("1.5 crush settings upgraded: zone {0} m, {1} min, warned {2} m above; an admin's own {3} m and {4} min stay",
                      was.CrushZoneMeters, was.CrushMinutes, was.CrushWarnMeters, own.CrushZoneMeters, own.CrushMinutes));
            var te = new WaterEngine();
            te.Settings.Clamp();
            Check(te.SetValue("BallastLift", "GW_BallastTankLarge=abc") != null && te.SetValue("BallastLift", TestLift) == null &&
                  Near(te.Settings.LiftKgOf("GW_BallastTankLarge"), 1e6), "set BallastLift checks every entry");

            // the generated blocks are in the game
            foreach (var sub in new[] { "GW_BallastTank3x3Large", "GW_BallastTank3x3Small" })
            {
                var def = Sandbox.Definitions.MyDefinitionManager.Static.GetCubeBlockDefinition(new MyDefinitionId(typeof(MyObjectBuilder_SpaceBall), sub));
                Check(def != null && def.Size == new Vector3I(3, 3, 3), sub + " is loaded and 3x3x3: " + (def == null ? "missing" : def.Size.ToString()));
            }
            foreach (var sub in new[] { "GW_PropellerLarge", "GW_PropellerSmall" })
            {
                var def = Sandbox.Definitions.MyDefinitionManager.Static.GetCubeBlockDefinition(new MyDefinitionId(typeof(MyObjectBuilder_Thrust), sub)) as Sandbox.Definitions.MyThrustDefinition;
                Check(def != null && def.ForceMagnitude > 0, sub + " is loaded: " + (def == null ? "missing" : "force " + def.ForceMagnitude + " N, type " + def.ThrusterType +
                      ", size " + def.Size + ", power " + def.MaxPowerConsumption + " MW, influence " + def.MinPlanetaryInfluence + ".." + def.MaxPlanetaryInfluence +
                      ", effectiveness " + def.EffectivenessAtMinInfluence + ".." + def.EffectivenessAtMaxInfluence));
            }

            // the phases use the test-size lift (the script's own settings; the plugin stand-in gets it at 5 s)
            W.Engine.SetValue("BallastLift", TestLift);
            W.Engine.Settings.Clamp();
            W.Engine.Revision++;
        }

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
            // (1.3: it has a Ballast Tank at 100, so it would float up if the mine had water in it)
            Spawn("P mine raft", _c + mine.Dir * (_ocean.SeaRadius + floor + 30), mf, mine.Dir, 3, 1, 3, false, 100, true, Expect.NoRise);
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
            // a big heavy hull (1,335 t): one tank (test size 1,000 t) cannot lift it, so it sinks
            Spawn("S heavy", o - _dir * 25 + _fwd * 150, _fwd, _dir, 9, 5, 9, false, 100, true, Expect.Sink, "LargeHeavyBlockArmorBlock");
            // 1.3: a hull without Ballast Tanks sinks
            Spawn("S bare hull", o - _dir * 3 - _fwd * 200, _fwd, _dir, 5, 1, 7, false, -1, true, Expect.Sink);
            // 1.3: thrusters and propellers, under water (sub holding depth) and in the air above the sea
            _thrustUnder = BuildThrusterGrid("S thrusters under water", o - _dir * 20 - _side * 200);
            _thrustAir = BuildThrusterGrid("S thrusters in the air", o + _dir * 200 - _side * 260);
            // 1.3: a powered propeller really pushes a ship under water (battery + propeller beside a holding plate)
            _propSub = BuildPropellerSub("S propeller sub", AtDepth(o - _side * 320, -25));
            // 1.3: the generated 3x3x3 tanks spawn as working blocks and float a ship (large and small grid)
            SpawnSingle("S big tank large", o - _dir * 25 + _side * 300, MyCubeSize.Large, "GW_BallastTank3x3Large", Expect.Surface);
            SpawnSingle("S big tank small", o - _dir * 10 + _side * 360, MyCubeSize.Small, "GW_BallastTank3x3Small", Expect.Surface);
            // Ballast Tank mod 1.4: every country look spawns with its own model and floats like the plain tank of its size
            int look = 0;
            foreach (var land in Looks)
                foreach (var tag in new[] { "L1", "L3", "S1", "S3" })
                {
                    SpawnSingle("S look " + land + " " + tag, AtDepth(o + _fwd * (420 + 40 * (look % 4)) + _side * (50 * (look / 4) - 125), -15),
                        tag[0] == 'L' ? MyCubeSize.Large : MyCubeSize.Small, "GW_BallastTank_" + land + "_" + tag, Expect.Surface);
                    look++;
                }
            // 1.3.1: a tank as a player builds it (the game's default slider, not set by the test) floats like a boat.
            // The live server's first tank sat at slider 200 (full dive): this shows the default is not the cause.
            SpawnSingle("S default tank", AtDepth(o + _fwd * 260, -15), MyCubeSize.Large, "GW_BallastTankLarge", Expect.Surface, false);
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

        private IMyCubeGrid _thrustUnder, _thrustAir, _propSub;
        private Vector3D _propStart;
        private double _propStartDepth;

        // The visible sea is a mesh of flat triangles, so a few hundred metres from "o" the real water can be several
        // metres higher or lower (in the 1.3 run the propeller sub, put "20 m down", was only about 7 m deep).
        // This moves a point straight up or down to the wanted depth under the real surface there.
        private Vector3D AtDepth(Vector3D p, double depth)
        {
            string n;
            double h = W.HeightAboveSea(p, out n);
            if (double.IsNaN(h) || double.IsInfinity(h)) return p;
            return p + Vector3D.Normalize(p - _c) * (depth - h);
        }

        // Degrees between a grid's own up and straight up.
        private double TiltDeg(IMyCubeGrid g)
        {
            var up = Vector3D.Normalize(g.WorldMatrix.Translation - _c);
            return Math.Acos(MathHelper.Clamp(Vector3D.Dot(g.WorldMatrix.Up, up), -1, 1)) * 180.0 / Math.PI;
        }

        // A 3 x 1 x 3 plate holding depth, with a battery on one side and a GW propeller on the other, both in the
        // plate's own layer and centred front to back, so the ship is balanced and the push goes through its middle
        // (the 1.3 run had the propeller one block forward: the ship tipped nose up and drove itself to the surface).
        private IMyCubeGrid BuildPropellerSub(string name, Vector3D pos)
        {
            var orient = new SerializableBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Up);
            var extra = new List<MyObjectBuilder_CubeBlock>
            {
                new MyObjectBuilder_BatteryBlock { SubtypeName = "LargeBlockBatteryBlock", Min = new SerializableVector3I(-2, 0, 0), BlockOrientation = orient,
                                                   Enabled = true, CurrentStoredPower = 3f, ProducerEnabled = true },
                new MyObjectBuilder_Thrust { SubtypeName = "GW_PropellerLarge", Min = new SerializableVector3I(2, 0, -1), BlockOrientation = orient, Enabled = true },
            };
            var g = Build(name, pos, _fwd, _dir, 3, 1, 3, false, 150, true, "LargeBlockArmorBlock", false, extra);
            if (g != null) _statics.Add(g); // closed with the phase
            else _ok = false;
            return g;
        }

        // A grid that is a single block (the 3x3x3 Ballast Tank at slider 100), watched like the other probes.
        private void SpawnSingle(string name, Vector3D pos, MyCubeSize size, string subtype, Expect expect, bool setSlider = true)
        {
            var ob = new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = size,
                IsStatic = false,
                PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled,
                PositionAndOrientation = new MyPositionAndOrientation(pos, _fwd, _dir),
                DisplayName = "GWTEST " + name,
            };
            var tank = new MyObjectBuilder_SpaceBall
            {
                SubtypeName = subtype, Min = new SerializableVector3I(0, 0, 0),
                BlockOrientation = new SerializableBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Up),
                Enabled = true
            };
            if (setSlider) tank.VirtualMass = 100; // else: the object builder's default, as for a block a player builds
            ob.CubeBlocks.Add(tank);
            MyAPIGateway.Entities.RemapObjectBuilder(ob);
            var grid = MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(ob) as IMyCubeGrid;
            var mg = grid as MyCubeGrid;
            Log("spawned " + name + ": " + (grid == null ? "FAILED" : "ok, mass " + (grid.Physics == null ? 0 : grid.Physics.Mass) + " kg, blocks " + (mg == null ? -1 : mg.BlocksCount)));
            if (grid != null && grid.Physics != null)
                Log(string.Format("{0}: box {1}, centre of mass {2:0.00} m from the box centre ({3})", name, grid.LocalAABB.Size,
                    (grid.Physics.CenterOfMassLocal - grid.LocalAABB.Center).Length(), grid.Physics.CenterOfMassLocal - grid.LocalAABB.Center));
            Check(grid != null && mg != null && mg.BlocksCount == 1 && grid.Physics != null, name + ": the tank spawns as a one-block grid with physics");
            if (grid == null) return;
            string ocean;
            _probes.Add(new Probe { Name = name, Grid = grid, Expect = expect, Phase = _phase, SpawnH = W.HeightAboveSea(pos, out ocean) });
        }

        private static IMyThrust PropellerOf(IMyCubeGrid g)
        {
            var mg = g as MyCubeGrid;
            if (mg == null) return null;
            foreach (var b in mg.GetFatBlocks())
            {
                var t = b as IMyThrust;
                if (t != null && t.BlockDefinition.SubtypeName == "GW_PropellerLarge") return t;
            }
            return null;
        }

        private static List<IMyThrust> PropellersOf(IMyCubeGrid g)
        {
            var found = new List<IMyThrust>();
            var mg = g as MyCubeGrid;
            if (mg == null) return found;
            foreach (var b in mg.GetFatBlocks())
            {
                var t = b as IMyThrust;
                if (t != null && t.BlockDefinition.SubtypeName == "GW_PropellerLarge") found.Add(t);
            }
            return found;
        }

        // How far a grid moved across the sea (not up or down) since a point.
        private Vector3D Flat(Vector3D from, Vector3D to)
        {
            var d = to - from;
            var up = Vector3D.Normalize(to - _c);
            return d - up * Vector3D.Dot(d, up);
        }

        // A 3 x 1 x 3 plate with a Ballast Tank (hold depth) and, on top, a vanilla ion thruster and a GW propeller.
        private IMyCubeGrid BuildThrusterGrid(string name, Vector3D pos)
        {
            var orient = new SerializableBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Up);
            var extra = new List<MyObjectBuilder_CubeBlock>
            {
                new MyObjectBuilder_Thrust { SubtypeName = "LargeBlockSmallThrust", Min = new SerializableVector3I(-1, 1, 0), BlockOrientation = orient, Enabled = true },
                new MyObjectBuilder_Thrust { SubtypeName = "GW_PropellerLarge", Min = new SerializableVector3I(1, 1, 0), BlockOrientation = orient, Enabled = true },
            };
            var g = Build(name, pos, _fwd, _dir, 3, 1, 3, false, 150, true, "LargeBlockArmorBlock", false, extra);
            if (g != null) _statics.Add(g); // closed with the phase
            else _ok = false;
            return g;
        }

        private static void ThrustersOf(IMyCubeGrid g, out IMyThrust normal, out IMyThrust prop)
        {
            normal = null; prop = null;
            var mg = g as MyCubeGrid;
            if (mg == null) return;
            foreach (var b in mg.GetFatBlocks())
            {
                var t = b as IMyThrust;
                if (t == null) continue;
                if (t.BlockDefinition.SubtypeName == "GW_PropellerLarge") prop = t; else normal = t;
            }
        }

        private void ThrusterChecks(int step)
        {
            var e = W.Engine;
            IMyThrust un, up, an, ap;
            ThrustersOf(_thrustUnder, out un, out up);
            ThrustersOf(_thrustAir, out an, out ap);
            if (un == null || up == null || an == null || ap == null) { Check(false, "thruster test grids have both blocks"); return; }
            string h1, h2;
            double hu = W.HeightAboveSea(un.GetPosition(), out h1), ha = W.HeightAboveSea(an.GetPosition(), out h2);
            string what = string.Format("under water ({0:0} m): thruster {1}, propeller {2}; in the air ({3:0} m): thruster {4}, propeller {5}",
                hu, un.Enabled ? "on" : "off", up.Enabled ? "on" : "off", ha, an.Enabled ? "on" : "off", ap.Enabled ? "on" : "off");
            if (step == 1)
            {
                Check(hu < 0 && !un.Enabled && up.Enabled, "under water the thruster is switched off and the propeller runs: " + what);
                Check(ha > 0 && an.Enabled && !ap.Enabled, "in the air the thruster runs and the propeller is switched off: " + what);
                Check(e.ThrustersOffCount >= 2, "the water remembers what it switched off (" + e.ThrustersOffCount + ")");
                e.Settings.ThrustersWorkUnderwater = true;   // admin allows thrusters under water: they come back on
                var pp = PropellerOf(_propSub);
                if (pp == null) Check(false, "propeller sub has its propeller");
                else
                {
                    Check(pp.Enabled && pp.IsWorking, "under water the powered propeller is on and working (enabled " + pp.Enabled + ", working " + pp.IsWorking + ")");
                    _propStart = _propSub.Physics.CenterOfMassWorld;
                    string ph0;
                    _propStartDepth = W.HeightAboveSea(_propStart, out ph0);
                    Log(string.Format("propeller sub before the run: {0:0.0} m, tilt {1:0} deg, mass {2:0} kg", _propStartDepth, TiltDeg(_propSub), _propSub.Physics.Mass));
                    pp.ThrustOverridePercentage = 1f;          // full ahead for 3 s
                }
            }
            else if (step == 2)
            {
                Check(un.Enabled, "ThrustersWorkUnderwater on: the thruster under water is switched back on: " + what);
                e.Settings.ThrustersWorkUnderwater = false;
                an.Enabled = false;                          // a thruster the player switched off himself
            }
            else
            {
                Check(!un.Enabled, "ThrustersWorkUnderwater off again: switched off again: " + what);
                Check(ha > 0 && !an.Enabled, "a thruster the player switched off is left off (still in the air): " + what);
                var pp = PropellerOf(_propSub);
                if (pp != null && _propSub.Physics != null)
                {
                    var com = _propSub.Physics.CenterOfMassWorld;
                    double moved = Flat(_propStart, com).Length();
                    string ph;
                    double depth = W.HeightAboveSea(com, out ph);
                    // the sea is flat triangles, so 70 m of travel can change the depth by up to about 3 m
                    Check(moved > 3 && depth < -5 && Math.Abs(depth - _propStartDepth) < 5,
                        string.Format("a powered propeller pushes the ship under water: moved {0:0.0} m in 3 s, depth {1:0.0} m -> {2:0.0} m, {3:0.0} m/s, tilt {4:0} deg, propeller {5}",
                        moved, _propStartDepth, depth, _propSub.Physics.LinearVelocity.Length(), TiltDeg(_propSub), pp.IsWorking ? "working" : "NOT working"));
                    pp.ThrustOverridePercentage = 0f;
                }
            }
        }

        // ------------------------------------------------------------------ 1.4

        // Phase D: propeller ships with the shipped settings. Each is a slab with enough tanks, a battery and one
        // propeller through its middle, run flat out for 20 s.
        private class Drive { public string Name; public IMyCubeGrid Grid; public List<IMyThrust> Props; public double Min, Max; public int Offs, OnTicks, Ticks; public bool WasOn; public Vector3D Start; }
        private readonly List<Drive> _drives = new List<Drive>();

        private void StartPhaseD()
        {
            _phase = "D"; _phaseStart = _t;
            var o = _c + _dir * _seaR;
            AddDrive("D 100 t", o - _side * 500, 1, 5, 5, "LargeHeavyBlockArmorBlock", 20, 34);
            AddDrive("D 500 t", o + _side * 500, 3, 7, 7, "LargeHeavyBlockArmorBlock", 14, 21);
            // a real capital ship and a tiny overpowered boat: the first must reach 30 m/s, the second stay steerable
            AddDrive("D 6000 t", o - _side * 1100, 7, 13, 21, "LargeHeavyBlockArmorBlock", 30, 40, 10);
            AddDrive("D light boat", o + _side * 1000, 1, 3, 5, "LargeBlockArmorBlock", 35, 55, 3);
            var s = W.Engine.Settings;
            Check(Math.Abs(WaterEngine.TopSpeed(s, 1200000, 500000, 0.5) - 17.7) < 1 && Math.Abs(WaterEngine.TopSpeed(s, 12000000, 6000000, 0.5) - 33.6) < 1 && WaterEngine.TopSpeed(s, 24000000, 6000000, 1) > 30 && WaterEngine.TopSpeed(s, 12000000, 30000, 0.5) == 45 && Math.Abs(WaterEngine.TopSpeed(s, 1200000, 100000, 0.5) - 29) < 3,
                string.Format("top speed estimate: 500 t {0:0.0} m/s, 100 t {1:0.0} m/s", WaterEngine.TopSpeed(s, 1200000, 500000, 0.5), WaterEngine.TopSpeed(s, 1200000, 100000, 0.5)));
            // a propeller whose middle is at the waterline keeps running, and nothing flickers around it
            Check(!WaterEngine.KeepOff(s, true, false, 0.3, 2.5) && !WaterEngine.KeepOff(s, true, true, 0.3, 2.5) && WaterEngine.KeepOff(s, true, false, 1.3, 2.5) &&
                  WaterEngine.KeepOff(s, true, true, 0.8, 2.5) && !WaterEngine.KeepOff(s, true, false, 0.8, 2.5) && !WaterEngine.KeepOff(s, true, false, 6, 17.5),
                  "propellers run while part of them is in the water and don't flicker at the waterline");
            Check(WaterEngine.KeepOff(s, false, false, -0.1, 2.5) && WaterEngine.KeepOff(s, false, true, 0.3, 2.5) && !WaterEngine.KeepOff(s, false, true, 1, 2.5) && !WaterEngine.KeepOff(s, false, false, 0.3, 2.5),
                  "thrusters stop under water and come back a little above it");
            var te = new WaterEngine();
            te.Settings.Clamp();
            Check(te.SetValue("ForwardDrag", "0.4") == null && te.SetValue("CalmPlayers", "off") == null &&
                  te.SetValue("SmoothPilotInWater", "off") == null && te.ListSettings().Contains("ForwardDrag 0.4, CalmPlayers False, SmoothPilotInWater False"),
                  "the 1.4 settings can be set and are listed");
        }

        private void AddDrive(string name, Vector3D pos, int tall, int w, int l, string armor, double min, double max, int props = 1)
        {
            var orient = new SerializableBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Up);
            var extra = new List<MyObjectBuilder_CubeBlock>
            {
                new MyObjectBuilder_BatteryBlock { SubtypeName = "LargeBlockBatteryBlock", Min = new SerializableVector3I(-w / 2 - 1, 0, 0), BlockOrientation = orient,
                                                   Enabled = true, CurrentStoredPower = 3f, ProducerEnabled = true },
                // a battery on the other side too, so the ship is balanced; the propeller sits behind, on the centre line
                new MyObjectBuilder_BatteryBlock { SubtypeName = "LargeBlockBatteryBlock", Min = new SerializableVector3I(w / 2 + 1, 0, 0), BlockOrientation = orient,
                                                   Enabled = true, CurrentStoredPower = 3f, ProducerEnabled = true },
            };
            // the propellers sit behind, evenly around the centre line; ten of them in two rows low on a tall hull
            int rows = props > 5 ? 2 : 1, perRow = props / rows, step = rows > 1 ? 2 : 1;
            for (int i = 0; i < props; i++)
                extra.Add(new MyObjectBuilder_Thrust { SubtypeName = "GW_PropellerLarge", BlockOrientation = orient, Enabled = true,
                    Min = new SerializableVector3I((i % perRow - perRow / 2) * step, rows > 1 ? -tall / 2 + i / perRow : 0, l / 2 + 1) });
            _tankCells.Clear();
            if (props > 5)
            {
                foreach (int z in new[] { -1, 1 })
                    foreach (int x in new[] { -w / 2 - 1, w / 2 + 1 })
                        extra.Add(new MyObjectBuilder_BatteryBlock { SubtypeName = "LargeBlockBatteryBlock", Min = new SerializableVector3I(x, 0, z), BlockOrientation = orient,
                                                                    Enabled = true, CurrentStoredPower = 3f, ProducerEnabled = true });
                for (int x = -6; x <= 6; x += 4)
                    for (int z = -8; z <= 8; z += 4) _tankCells.Add(new Vector3I(x, -tall / 2, z));
            }
            var g = Build(name, AtDepth(pos, -0.5), _fwd, _dir, w, tall, l, false, 100, true, armor, false, extra);
            _tankCells.Clear();
            var made = PropellersOf(g);
            if (made.Count != props) { Check(false, name + ": built with its " + props + " propellers, got " + made.Count); return; }
            _drives.Add(new Drive { Name = name, Grid = g, Props = made, Min = min, Max = max });
        }

        private void StepPhaseD()
        {
            int since = _t - _phaseStart;
            foreach (var d in _drives)
            {
                if (d.Grid.Physics == null) continue;
                if (since == 8 * Sec) { foreach (var p in d.Props) p.ThrustOverridePercentage = 1f; d.Start = d.Grid.Physics.CenterOfMassWorld; d.WasOn = true; }
                if (since > 8 * Sec)
                {
                    d.Ticks++;
                    bool on = true;
                    foreach (var p in d.Props) if (!p.IsWorking) on = false;
                    if (on) d.OnTicks++;
                    if (d.WasOn && !on) d.Offs++;
                    d.WasOn = on;
                }
                if (since % (5 * Sec) == 0)
                {
                    string n;
                    Log(string.Format("D t={0}s {1}: {2:0.0} m/s, mass {3:0} t, height {4:0.0} m, propeller {5:0.0} m, tilt {6:0} deg | {7}", since / Sec, d.Name,
                        d.Grid.Physics.LinearVelocity.Length(), d.Grid.Physics.Mass / 1000, W.HeightAboveSea(d.Grid.Physics.CenterOfMassWorld, out n),
                        W.HeightAboveSea(d.Props[0].GetPosition(), out n), TiltDeg(d.Grid), W.Engine.SubText(d.Grid)));
                }
            }
        }

        private void EndPhaseD()
        {
            foreach (var d in _drives)
            {
                if (d.Grid.Physics == null) { Check(false, d.Name + ": gone"); continue; }
                Vector3D vel = d.Grid.Physics.LinearVelocity, up = Vector3D.Normalize(d.Grid.Physics.CenterOfMassWorld - _c);
                double v = (vel - up * Vector3D.Dot(vel, up)).Length();
                Check(v >= d.Min && v <= d.Max, string.Format("{0}: {6} large propeller(s) reach {1:0.0} m/s with {2:0} t (want {3:0}..{4:0}), moved {5:0} m, tilt {7:0} deg",
                    d.Name, v, d.Grid.Physics.Mass / 1000, d.Min, d.Max, (d.Grid.Physics.CenterOfMassWorld - d.Start).Length(), d.Props.Count, TiltDeg(d.Grid)));
                Check(TiltDeg(d.Grid) < 30, string.Format("{0}: stays upright flat out: tilt {1:0} deg", d.Name, TiltDeg(d.Grid)));
                Check(d.Offs <= 1 && d.OnTicks > d.Ticks * 0.9, string.Format("{0}: the propellers keep running: on {1} of {2} ticks, switched off {3} times", d.Name, d.OnTicks, d.Ticks, d.Offs));
                d.Grid.Close();
            }
            Check(_drives.Count == 4, "all four propeller ships were built");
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
                    Check(bg != null && bg.Working == 1 && Near2(bg.Authority, 1) && Near2(bg.Target, 1.0) && Near2(bg.CapFull, 1e6),
                          "hold sub: 1 tank (test lift 1,000 t), target lift 1.0: " + Describe(bg));
                if (p.Name == "S big tank large" || p.Name == "S big tank small")
                {
                    double want = p.Name.EndsWith("large") ? 64e6 : 3.2e6; // test-size lift of one 3x3x3 tank
                    Check(bg != null && bg.Tanks == 1 && bg.Functional == 1 && Math.Abs(bg.CapFull - want) < 1,
                          p.Name + ": the water sees one working 3x3x3 tank with its own lift (" + want / 1000 + " t test size): " + Describe(bg));
                }
                if (p.Name == "S bare hull")
                    Check(bg != null && bg.Functional == 0 && bg.Target == 0, "bare hull: no tanks, no lift: " + Describe(bg));
                if (p.Name == "S dive 180")
                {
                    Check(bg != null && Near2(bg.Target, 0.5), "dive sub at 180: target lift 0.5: " + Describe(bg));
                    var txt = e.SubText(p.Grid);
                    Check(txt.Contains("drag the slider down to 100"), "sub text at slider 180 says how to float: " + txt);
                }
                if (p.Name == "S default tank")
                {
                    var t = FirstTank(p.Grid);
                    float vm = t == null ? -1 : t.VirtualMass;
                    Check(t != null && Math.Abs(vm - 100) < 0.01 && bg != null && Near2(bg.Slider, 100) && Near2(bg.Target, e.Settings.Buoyancy),
                          "a tank with the game's default settings starts at slider 100 (normal boat): virtual mass " + vm + " kg, " + Describe(bg));
                    var txt = e.SubText(p.Grid);
                    Check(txt.Contains("NORMAL"), "sub text for the default tank says NORMAL: " + txt);
                    var near = e.NearestTankGrid(p.Grid.WorldAABB.Center + _fwd * 20, WaterEngine.NearbyTankMeters);
                    Check(near == p.Grid, "sub next to a lone tank (20 m away) finds it: " + (near == null ? "none" : near.DisplayName));
                    var far = e.NearestTankGrid(_c + _dir * (_seaR + 3000), WaterEngine.NearbyTankMeters);
                    Check(far == null, "sub 3 km from any tank finds none: " + (far == null ? "none" : far.DisplayName));
                }
                if (p.Name == "S heavy")
                {
                    double expectAuth = bg == null || bg.Mass <= 0 ? 0 : Math.Min(1, 1000000.0 / (2.0 * bg.Mass));
                    Check(bg != null && bg.Mass > 1100000 && Near2(bg.CapFull, 1e6) && Near2(bg.Authority, expectAuth) && !bg.Holding,
                          string.Format("heavy hull: the tank lifts 1,000 t of {0:0} t (expect authority {1:0.00}): {2}", bg == null ? 0 : bg.Mass / 1000, expectAuth, Describe(bg)));
                }
            }
        }

        private static bool Near2(double a, double b) { return Math.Abs(a - b) < 0.02; }

        private static SpaceEngineers.Game.ModAPI.IMySpaceBall FirstTank(IMyCubeGrid g)
        {
            var mg = g as MyCubeGrid;
            if (mg == null) return null;
            foreach (var b in mg.GetFatBlocks())
            {
                var t = b as SpaceEngineers.Game.ModAPI.IMySpaceBall;
                if (t != null) return t;
            }
            return null;
        }

        private static string Describe(WaterEngine.BallastGroup bg)
        {
            if (bg == null) return "no ballast data";
            return string.Format("tanks {0}/{1}, slider {2:0.0}, authority {3:0.000}, mass {4:0} kg, target {5:0.000}, current {6:0.000}, holding {7}, trim {8:0.0000}, tank virtual mass {9:0} kg, tank lift {10:0} kg (now {11:0})",
                bg.Working, bg.Tanks, bg.Slider, bg.Authority, bg.Mass, bg.Target, bg.Current, bg.Holding, bg.Trim, bg.VirtualKg, bg.CapFull, bg.CapAvail);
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
                if (p.Name.StartsWith("S big tank") && since >= 4)
                    Log(string.Format("diag {0} t={1}s: height {2:0.00} m, vertical {3:0.00} m/s, spin {4:0.00} rad/s, tilt {5:0} deg",
                        p.Name, since, h, v, p.Grid.Physics.AngularVelocity.Length(), TiltDeg(p.Grid)));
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
                        if (p.Name == "S heavy" || p.Name == "S bare hull")
                        {
                            Check(p.LastH < p.StartH - 20, "sinks (1.3: tanks too small or none): " + what); break;
                        }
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
            Spawn(name, pos, _fwd, _dir, 5, 1, 7, false, 100, true, expect); // 1.3: a raft needs a Ballast Tank to float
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
            // (1.3: the loose block is a Ballast Tank at 100, which would float up in open water)
            Spawn(name + " loose block", pos, _fwd, _dir, 1, 1, 1, false, 100, true, Expect.NoRise);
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

        private readonly HashSet<Vector3I> _tankCells = new HashSet<Vector3I>();   // more tanks for the next Build

        private IMyCubeGrid Build(string name, Vector3D pos, Vector3D forward, Vector3D up, int sx, int sy, int sz, bool isStatic,
                                  float slider, bool tankOn, string armor, bool hollow, List<MyObjectBuilder_CubeBlock> extra = null)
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
                        if (slider >= 0 && (x == 0 && y == 0 && z == 0 || _tankCells.Contains(new Vector3I(x, y, z))))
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
            if (extra != null) ob.CubeBlocks.AddRange(extra);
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
