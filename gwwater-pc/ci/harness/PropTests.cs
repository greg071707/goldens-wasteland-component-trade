// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GoldensWasteland.Water;
using GwWater;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Game.Models;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace DsHarness
{
    // CI ONLY. The ship propellers of the Ballast Tank mod (1.3) on the real game server: every block loads with its
    // models, every design pushes the right way in the water and is off in the air, and every size moves the ship it
    // is meant for.
    public static class PropTests
    {
        private const string Prefix = WaterEngine.PropellerPrefix;
        private static readonly int[] Sizes = { 1, 2, 3, 5, 7 };
        // Tonnes that one propeller of this size moves at 30 m/s, as written in the block's description.
        private static readonly Dictionary<string, double> GoodFor = new Dictionary<string, double>
        {
            { "L1", 25 }, { "L2", 120 }, { "L3", 800 }, { "L5", 6000 }, { "L7", 20000 }, { "S1", 1.5 }, { "S2", 7 }, { "S3", 17 }, { "S5", 50 }, { "S7", 120 }
        };

        private class Ship
        {
            public string Name, Tag;
            public MyCubeGrid Grid;
            public List<MyThrust> Props;
            public MyThrustDefinition Def;
            public Vector3D Start;
            public int Offs;
            public bool WasOn;
            public double Mass { get { return Grid.Physics.Mass; } }
            public double Along { get { return Vector3D.Dot(Grid.Physics.LinearVelocity, _z); } }
        }

        private static ServerWater _w;
        private static int _t = -1;
        private static Vector3D _dir, _x, _z;
        private static List<MyThrustDefinition> _defs;
        private static readonly List<Ship> Designs = new List<Ship>(), Series = new List<Ship>(), Boxes = new List<Ship>();
        private static Ship _rack;
        private static WaterEngine.Ocean _o { get { return _w.Engine.OceansNow.First(); } }

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("GWTEST props: " + s); }

        private static void Check(bool ok, string what)
        {
            MyLog.Default.WriteLineAndConsole("GWTEST " + (ok ? "PASS " : "FAIL ") + what);
            if (!ok) MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.CiFail");
        }

        public static void Start(ServerWater w) { _w = w; _t = 0; }

        public static void Tick()
        {
            if (_t < 0) return;
            _t++;
            try { Step(); }
            catch (Exception e) { Check(false, "propeller test at " + _t / 60 + " s: " + e); End(); }
        }

        private static void End()
        {
            _t = -1;
            foreach (var s in Designs.Concat(Series).Concat(Boxes).Concat(new[] { _rack })) if (s != null && !s.Grid.Closed) s.Grid.Close();
            MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.PartDone");
        }

        private static void Step()
        {
            if (_t == 1) Blocks();
            else if (_t == 60) Build();
            else if (_t == 60 * 4) InTheAir();
            else if (_t == 60 * 14) FullAhead();
            else if (_t == 60 * 16) Pushes();
            else if (_t == 60 * 20) InTheWater();
            else if (_t == 60 * 80) { Speeds(); End(); }
            if (_t > 60 * 14)
                foreach (var s in Series.Concat(Boxes))
                {
                    bool on = s.Props[0].IsWorking;
                    if (s.WasOn && !on) s.Offs++;
                    s.WasOn = on;
                    if (_t % 600 == 0 || (_t < 60 * 30 && _t % 120 == 0 && s.Def.CubeSize == MyCubeSize.Small)) Log(string.Format("at {0} s: {1}", _t / 60, How(s)));
                }
        }

        // -------------------------------------------------------------------------------- the blocks

        private static void Blocks()
        {
            _defs = MyDefinitionManager.Static.GetAllDefinitions().OfType<MyThrustDefinition>().Where(d => d.Id.SubtypeName.StartsWith(Prefix)).ToList();
            Check(_defs.Count == 170 && _defs.All(d => d.Public && d.Enabled), "ship propellers: " + _defs.Count + " blocks loaded (170 wanted)");
            var bad = new List<string>();
            string root = null;
            foreach (var d in _defs)
            {
                var name = d.Id.SubtypeName.Substring(Prefix.Length).Split('_');            // Screw4_L3
                bool large = name[1][0] == 'L';
                int n = name[1][1] - '0';
                double force = (large ? 400e3 : 24e3) * Math.Pow(n, 2.2), power = force * (large ? 2 : 10.0 / 3) * Math.Pow(n, -0.1) / 1e6;
                root = d.Context.ModPath;
                if (Math.Abs(d.ForceMagnitude / force - 1) > 0.01 || Math.Abs(d.MaxPowerConsumption / power - 1) > 0.01) bad.Add(name[0] + "_" + name[1] + ": force " + d.ForceMagnitude + ", power " + d.MaxPowerConsumption);
                if (d.CubeSize != (large ? MyCubeSize.Large : MyCubeSize.Small) || d.Size != new Vector3I(n)) bad.Add(d.Id.SubtypeName + ": size " + d.CubeSize + " " + d.Size);
                foreach (var f in new[] { d.Model, d.Model.Replace(".mwm", "_Rotor.mwm"), d.Model.Replace(".mwm", "_LOD1.mwm"), d.Model.Replace(".mwm", "_LOD2.mwm") }.Concat(d.Icons).Concat(d.BuildProgressModels.Select(b => b.File)))
                    if (!File.Exists(Path.IsPathRooted(f) ? f : Path.Combine(root, f))) bad.Add("no file " + f);
                var m = MyModels.GetModelOnlyDummies(d.Model);
                if (m == null || !m.Dummies.ContainsKey("subpart_Propeller")) bad.Add(d.Id.SubtypeName + ": no turning part in the model");
                var info = MyModels.GetModelOnlyModelInfo(d.Model).ModelInfo;
                if (info.TrianglesCount < 100 || info.BoundingBoxSize.Max() < 0.1f || info.BoundingBoxSize.Max() > n * (large ? 2.5f : 0.5f) + 0.02f)
                    bad.Add(d.Id.SubtypeName + ": " + info.TrianglesCount + " triangles in a box of " + info.BoundingBoxSize);
            }
            Check(bad.Count == 0, "ship propellers: numbers, sizes, icons, models, turning parts, versions for a distance: " + (bad.Count == 0 ? "all as they should be" : bad.Count + " wrong: " + string.Join("; ", bad.Take(8))));

            var groups = MyDefinitionManager.Static.GetBlockVariantGroupDefinitions();
            int g = 0, inside = 0;
            foreach (var v in groups.Values.Where(v => v.Id.SubtypeName.StartsWith("GW_PropellerGroup_"))) { g++; inside += v.Blocks.Length; }
            Check(g == 8 && inside == 170, "ship propellers: " + g + " places on the Xbox build wheel hold " + inside + " blocks (8 and 170 wanted)");
            // A dedicated server comes without the pictures of the base game, so those are always "not found" here.
            var basePictures = new HashSet<string>(MyDefinitionManager.Static.GetAllDefinitions().Where(d => d.Icons != null && d.Context != null && d.Context.IsBaseGame)
                .SelectMany(d => d.Icons).Where(i => i != null).Select(i => Path.GetFileName(i).ToLowerInvariant()));
            var errors = MyDefinitionErrors.GetErrors().Where(e => e.ModName != null && root != null && (e.ModName.Contains("Ballast") || root.Contains(e.ModName))
                && !(e.Message.Contains("Resource not found") && basePictures.Contains(e.Message.Substring(e.Message.LastIndexOf('\\') + 1).Trim().ToLowerInvariant()))).ToList();
            foreach (var e in errors.Take(10)) Log("mod message: " + e.Severity + " " + e.Message);
            Check(errors.All(e => e.Severity < TErrorSeverity.Error), "the game finds nothing wrong in the Ballast Tank mod: " + errors.Count + " messages");
        }

        // -------------------------------------------------------------------------------- the ships

        private static double Ground(Vector3D dir) { return _w.Engine.TerrainHeight(_o, dir); }
        private static Vector3D On(double x, double z) { return Vector3D.Normalize(_dir + (_x * x + _z * z) / _o.SeaRadius); }

        private static void Build()
        {
            var rnd = new Random(8);
            for (int i = 0; ; i++)
            {
                if (i > 80000) throw new Exception("no open sea on this planet");
                _dir = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                _x = Vector3D.Normalize(Vector3D.Cross(Math.Abs(_dir.X) < 0.9 ? Vector3D.Right : Vector3D.Up, _dir));
                _z = Vector3D.Cross(_dir, _x);
                if (_o.Zones.All(p => Math.Acos(MathHelper.Clamp(Vector3D.Dot(p.Dir, _dir), -1, 1)) * _o.SeaRadius > p.RadiusMeters + 6000)
                    && Ground(_dir) < -300 && Enumerable.Range(0, 24).All(k => Ground(On(Math.Cos(k) * 3000, Math.Sin(k) * 3000)) < -200)) break;
            }
            var first = _defs.Where(d => d.Id.SubtypeName.EndsWith("_L3")).OrderBy(d => d.Id.SubtypeName).ToList();
            for (int i = 0; i < first.Count; i++) Designs.Add(Make(first[i], (i - 8) * 90, -400, 9, 3, 11, true));
            int k2 = 0;
            foreach (var h in new[] { new[] { 1, 5, 1, 7, 0 }, new[] { 2, 5, 1, 7, 1 }, new[] { 3, 9, 3, 11, 1 }, new[] { 5, 13, 7, 21, 1 }, new[] { 7, 13, 11, 43, 1 } })
                Series.Add(Make(Def("Screw4_L" + h[0]), (k2++ - 5) * 150, 300, h[1], h[2], h[3], h[4] == 1));
            foreach (var h in new[] { new[] { 1, 3, 1, 5, 1 }, new[] { 2, 5, 3, 5, 1 }, new[] { 3, 7, 3, 9, 1 }, new[] { 5, 9, 5, 11, 2 }, new[] { 7, 13, 5, 17, 4 } })
                Series.Add(Make(Def("Screw4_S" + h[0]), (k2++ - 5) * 150, 300, h[1], h[2], h[3], true, h[4]));
            foreach (var h in new[] { new[] { 1, 3, 1, 5 }, new[] { 2, 5, 3, 5 }, new[] { 3, 5, 5, 5 }, new[] { 5, 7, 7, 9 }, new[] { 7, 9, 9, 13 } })
                Boxes.Add(Make(Def("Screw4_S" + h[0]), (k2++ - 5) * 150, 300, h[1], h[2], h[3], true));

            // all 17 designs under one beam, dropped from 90 m
            var ob = Grid("rack", On(0, -900), 90, MyCubeSize.Large);
            var small = _defs.Where(d => d.Id.SubtypeName.EndsWith("_L1")).OrderBy(d => d.Id.SubtypeName).ToList();
            for (int i = 0; i < 35; i++)
                ob.CubeBlocks.Add(i == 17 ? Tank("GW_BallastTankLarge", i, 0, 0) : i == 3 || i == 31 ? Battery("LargeBlockBatteryBlock", 3f, i, 0, 0)
                    : new MyObjectBuilder_CubeBlock { SubtypeName = "LargeBlockArmorBlock", Min = new SerializableVector3I(i, 0, 0) });
            for (int i = 0; i < small.Count; i++) ob.CubeBlocks.Add(Prop(small[i].Id.SubtypeName, new Vector3I(i * 2 + 1, -1, 0)));
            _rack = Spawn("rack", ob, small[0]);
            Check(_rack.Props.Count == 17, "17 propellers under a beam: " + _rack.Props.Count);
        }

        private static MyThrustDefinition Def(string sub) { return _defs.First(d => d.Id.SubtypeName == Prefix + sub); }

        private static MyObjectBuilder_CubeGrid Grid(string name, Vector3D up, double high, MyCubeSize size)
        {
            return new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = size, DisplayName = "PROPS " + name, PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled, DampenersEnabled = false,
                PositionAndOrientation = new MyPositionAndOrientation(_o.Center + up * (_o.SeaRadius + high), -Vector3D.Normalize(_z - up * Vector3D.Dot(_z, up)), up)
            };
        }

        public static MyObjectBuilder_CubeBlock Tank(string sub, int x, int y, int z, float slider = 100) { return new MyObjectBuilder_SpaceBall { SubtypeName = sub, Min = new SerializableVector3I(x, y, z), VirtualMass = slider, Enabled = true }; }
        public static MyObjectBuilder_CubeBlock Battery(string sub, float full, int x, int y, int z) { return new MyObjectBuilder_BatteryBlock { SubtypeName = sub, Min = new SerializableVector3I(x, y, z), Enabled = true, CurrentStoredPower = full, ProducerEnabled = true }; }
        public static MyObjectBuilder_CubeBlock Gyro(string sub, int x, int y, int z) { return new MyObjectBuilder_Gyro { SubtypeName = sub, Min = new SerializableVector3I(x, y, z), Enabled = true, GyroPower = 1 }; }
        public static MyObjectBuilder_CubeBlock Prop(string sub, Vector3I min, bool over = false)
        {
            return new MyObjectBuilder_Thrust { SubtypeName = sub, Min = min, Enabled = true, BlockOrientation = new SerializableBlockOrientation(Base6Directions.Direction.Forward, over ? Base6Directions.Direction.Down : Base6Directions.Direction.Up) };
        }

        // A box of armour with a tank in the middle and batteries on its deck, and the propeller where its flange fits.
        private static Ship Make(MyThrustDefinition d, double x, double z, int w, int h, int l, bool heavy, int gyros = 0)
        {
            bool large = d.CubeSize == MyCubeSize.Large;
            string tag = d.Id.SubtypeName.Substring(Prefix.Length);
            var ob = Grid(tag, On(x, z), -0.2, d.CubeSize);
            string armor = (large ? "Large" : "Small") + (heavy ? "HeavyBlockArmorBlock" : "BlockArmorBlock");
            int batteries = (int)Math.Ceiling(d.MaxPowerConsumption * 1.25 / (large ? 12 : 0.2));
            bool big = h >= 3;                                                                 // room for the 3x3x3 tank
            for (int i = -w / 2; i <= w / 2; i++)
                for (int j = -h / 2; j <= h / 2; j++)
                    for (int k = -l / 2; k <= l / 2; k++)
                    {
                        if (big && Math.Abs(i) <= 1 && Math.Abs(j) <= 1 && Math.Abs(k) <= 1) continue;
                        if (!big && i == 0 && j == 0 && k == 0) continue;
                        if (j == h / 2 && batteries > 0 && (k == -l / 2 || k == l / 2 || Math.Abs(i) == w / 2)) { batteries--; ob.CubeBlocks.Add(Battery(large ? "LargeBlockBatteryBlock" : "SmallBlockSmallBatteryBlock", large ? 3f : 0.05f, i, j, k)); }
                        else ob.CubeBlocks.Add(new MyObjectBuilder_CubeBlock { SubtypeName = armor, Min = new SerializableVector3I(i, j, k) });
                    }
            string size = large ? "Large" : "Small";
            ob.CubeBlocks.Add(big ? Tank("GW_BallastTank3x3" + size, -1, -1, -1) : Tank("GW_BallastTank" + size, 0, 0, 0));
            var side = d.MountPoints.First(m => m.Enabled).Normal;                             // where its flange is
            bool over = side.Y < 0;                                                            // a tunnel stands on its flange: here it hangs under the hull
            if (over) side = -side;
            var half = new Vector3I(w / 2, h / 2, l / 2);
            int n = d.Size.X;
            var min = new Vector3I(-(n - 1) / 2);
            for (int a = 0; a < 3; a++) if (side[a] != 0) min[a] = side[a] > 0 ? -half[a] - n : half[a] + 1;
            ob.CubeBlocks.Add(Prop(d.Id.SubtypeName, min, over));
            if (gyros > 0)                                                                     // every ship that somebody steers has them
                for (int i = 0; i < gyros; i++) ob.CubeBlocks.Add(Gyro(large ? "LargeBlockGyro" : "SmallBlockGyro", i - gyros / 2, h / 2 + 1, 0));
            return Spawn(tag + (gyros > 0 || large ? "" : " box without gyro"), ob, d);
        }

        private static Ship Spawn(string name, MyObjectBuilder_CubeGrid ob, MyThrustDefinition d)
        {
            var g = (MyCubeGrid)MyEntities.CreateFromObjectBuilderAndAdd(ob, false);
            var s = new Ship { Name = name, Tag = name.Split('_').Last(), Grid = g, Def = d, Props = g.GetFatBlocks().OfType<MyThrust>().ToList(), Start = g.PositionComp.GetPosition() };
            if (s.Props.Count == 0) throw new Exception(name + " has no propeller");
            Log(string.Format("{0}: {1} blocks, {2:0.0} t, flange {3}", name, g.BlocksCount, g.Physics.Mass / 1000, d.MountPoints[0].Normal));
            return s;
        }

        // -------------------------------------------------------------------------------- the checks

        // How a ship lies: its nose up or down, turned away from its course, leaning over, its share under water.
        private static string How(Ship s)
        {
            var m = s.Grid.WorldMatrix;
            Vector3D c = s.Grid.Physics.CenterOfMassWorld, up = Vector3D.Normalize(c - _o.Center), nose = m.Backward;
            var box = s.Grid.PositionComp.LocalAABB;
            double low = double.MaxValue, high = double.MinValue;
            foreach (var k in box.Corners) { double h = _o.Calm(Vector3D.Transform((Vector3D)k, m), _w.Engine.Surface); low = Math.Min(low, h); high = Math.Max(high, h); }
            var v = s.Grid.Physics.LinearVelocity;
            return string.Format("{0}: {1:0.0} m/s ({2:0.0} along its course, {3:0.0} up), nose {4:0} deg, course {5:0} deg off, leaning {6:0} deg, {7:0} % under water, middle at {8:0.0} m, propeller at {9:0.0} m, pushing {10:0.00}, turning {11:0.00} rad/s",
                s.Name, v.Length(), s.Along, Vector3D.Dot(v, up), Deg(Math.Asin(MathHelper.Clamp(Vector3D.Dot(nose, up), -1, 1))),
                Deg(Math.Atan2(Vector3D.Dot(nose, Vector3D.Cross(up, _z)), Vector3D.Dot(nose, _z))), Deg(Math.Acos(MathHelper.Clamp(Vector3D.Dot(m.Up, up), -1, 1))),
                100 * MathHelper.Clamp(-low / Math.Max(0.1, high - low), 0, 1), _o.Calm(c, _w.Engine.Surface), High(s.Props[0]), s.Props[0].CurrentStrength, s.Grid.Physics.AngularVelocity.Length());
        }

        private static double Deg(double r) { return r * 180 / Math.PI; }

        private static double High(MyThrust p) { return _o.Calm(p.PositionComp.GetPosition(), _w.Engine.Surface); }

        private static void InTheAir()
        {
            var on = _rack.Props.Where(p => p.Enabled).Select(p => p.BlockDefinition.Id.SubtypeName).ToList();
            Check(on.Count == 0 && High(_rack.Props[0]) > 5, string.Format("all 17 designs are off in the air ({0:0} m up): {1} still on {2}", High(_rack.Props[0]), on.Count, string.Join(", ", on)));
        }

        private static void InTheWater()
        {
            var off = _rack.Props.Where(p => !p.IsWorking).Select(p => p.BlockDefinition.Id.SubtypeName).ToList();
            Check(off.Count == 0, string.Format("all 17 designs run in the water ({0:0.0} m): {1} off {2}", High(_rack.Props[0]), off.Count, string.Join(", ", off)));
        }

        private static void FullAhead()
        {
            foreach (var s in Designs.Concat(Series).Concat(Boxes))
            {
                foreach (var p in s.Props) p.ThrustOverride = p.BlockDefinition.ForceMagnitude;
                s.WasOn = s.Props[0].IsWorking;
                if (!s.WasOn) Check(false, s.Name + " does not run: enabled " + s.Props[0].Enabled + ", functional " + s.Props[0].IsFunctional + ", height " + High(s.Props[0]));
            }
        }

        private static void Pushes()
        {
            var bad = new List<string>();
            foreach (var s in Designs)
            {
                double want = s.Def.ForceMagnitude / s.Mass * 2, got = s.Along;                 // m/s after 2 s, before the water's drag
                string line = string.Format("{0}: {1:0} t, {2:0.0} m/s after 2 s ({3:0.0} without drag), throttle {4:0.00}", s.Name, s.Mass / 1000, got, want, s.Props[0].CurrentStrength);
                Log(line);
                if (got < want * 0.55 || got > want * 1.05) bad.Add(line);
            }
            Check(Designs.Count == 17 && bad.Count == 0, "all 17 designs push their ship towards their flange side: " + (bad.Count == 0 ? "yes" : string.Join("; ", bad)));
            foreach (var s in Designs) s.Grid.Close();
        }

        private static void Speeds()
        {
            foreach (var s in Series)
            {
                double f = s.Def.ForceMagnitude, made = Math.Min(45, WaterEngine.TopSpeed(_w.Settings, f, s.Mass, 0.5)), said = WaterEngine.TopSpeed(_w.Settings, f, GoodFor[s.Tag] * 1000, 0.5);
                Check(said >= 30 && s.Along > made * 0.93 && s.Offs == 0, string.Format("one {0} moves {1:0.0} t at {2:0.0} m/s (worked out: {3:0.0}); its description says {4} t at 30 m/s, worked out {5:0.0}; went off {6} times",
                    s.Tag, s.Mass / 1000, s.Along, made, GoodFor[s.Tag], said, s.Offs));
            }
        }
    }
}
