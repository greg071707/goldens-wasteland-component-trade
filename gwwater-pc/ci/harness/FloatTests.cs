// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using GoldensWasteland.Water;
using GwWater;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace DsHarness
{
    // CI ONLY. How real ships lie in the water (1.6): with a bridge, a mast, a crane, a propeller behind them or their
    // cargo on one side they have to float level, with their deck above the water, and stay upright in every sea.
    public static class FloatTests
    {
        private class Ship
        {
            public string Name;
            public readonly MyCubeSize Size;
            public readonly List<MyObjectBuilder_CubeBlock> Blocks = new List<MyObjectBuilder_CubeBlock>();
            private readonly HashSet<Vector3I> _taken = new HashSet<Vector3I>();
            public int Keel, Deck;                          // lowest and highest layer of the hull itself
            public MyCubeGrid Grid;
            public MyThrust Prop;
            public double Nose, Side, Low, High, KeelAt, DeckAt, Tilt, Deepest, Fall = double.NaN;
            public int Seen, On, Wet;
            public readonly List<double> Felt = new List<double>();     // how hard it is pushed up or down, in g
            public double Throttle = 1, AtLeast = 18;

            public Ship(string name, MyCubeSize size, int keel, int deck) { Name = name; Size = size; Keel = keel; Deck = deck; }

            // Armour from cell to cell; "shell" leaves the inside empty.
            public Ship Armour(int x0, int x1, int y0, int y1, int z0, int z1, bool shell = false, bool heavy = false)
            {
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                        for (int z = z0; z <= z1; z++)
                        {
                            if (shell && x > x0 && x < x1 && y > y0 && y < y1 && z > z0 && z < z1) continue;
                            if (_taken.Add(new Vector3I(x, y, z)))
                                Blocks.Add(new MyObjectBuilder_CubeBlock { SubtypeName = Size + (heavy ? "HeavyBlockArmorBlock" : "BlockArmorBlock"), Min = new SerializableVector3I(x, y, z) });
                        }
                return this;
            }

            public Ship Tank(int x, int y, int z, float slider = 100)
            {
                _taken.Add(new Vector3I(x, y, z));
                Blocks.Add(PropTests.Tank("GW_BallastTank" + Size, x, y, z, slider));
                return this;
            }

            // The 3x3x3 tank around a cell.
            public Ship BigTank(int x, int y, int z)
            {
                for (int i = 0; i < 27; i++) _taken.Add(new Vector3I(x - 1 + i % 3, y - 1 + i / 3 % 3, z - 1 + i / 9));
                Blocks.Add(PropTests.Tank("GW_BallastTank3x3" + Size, x - 1, y - 1, z - 1));
                return this;
            }

            // A propeller with its flange at its front, and what it needs to run.
            public Ship Propeller(string design, int x, int y, int z, int batteries = 0, int gyros = 0)
            {
                bool large = Size == MyCubeSize.Large;
                for (int i = 0; i < batteries; i++)
                {
                    var at = new Vector3I(i % 2 == 0 ? -1 - i / 14 : 1 + i / 14, Deck + 1, -3 + i / 2 % 7);
                    _taken.Add(at);
                    Blocks.Add(PropTests.Battery(large ? "LargeBlockBatteryBlock" : "SmallBlockSmallBatteryBlock", large ? 3f : 0.05f, at.X, at.Y, at.Z));
                }
                for (int i = 0; i < gyros; i++) Blocks.Add(PropTests.Gyro(large ? "LargeBlockGyro" : "SmallBlockGyro", 0, Deck + 1, i - gyros / 2));
                Blocks.Add(PropTests.Prop(WaterEngine.PropellerPrefix + design, new Vector3I(x, y, z)));
                return this;
            }
        }

        private static ServerWater _w;
        private static int _t = -1;
        private static Vector3D _dir, _x, _z;
        private static readonly List<Ship> Ships = new List<Ship>(), Fast = new List<Ship>();
        private static Ship _sub;
        private static WaterEngine.Ocean _o { get { return _w.Engine.OceansNow.First(); } }

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("GWTEST float: " + s); }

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
            catch (Exception e) { Check(false, "floating test at " + _t / 60 + " s: " + e); End(); }
        }

        private static void End()
        {
            _t = -1;
            _w.Waves.Pretend.Clear();
            _w.SetWaves("off");
            foreach (var s in Ships.Concat(Fast)) if (s.Grid != null && !s.Grid.Closed) s.Grid.Close();
            MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.PartDone");
        }

        private static void Step()
        {
            if (_t == 1) Build();
            else if (_t == 60 * 20) Again();
            else if (_t == 60 * 26) { Calm(); Log("on: " + _w.SetWaves("on") + " " + _w.SetWaves("normal")); }
            else if (_t == 60 * 41) Again();
            else if (_t == 60 * 66) { Rough("normal waves", 45); Log("storm: " + _w.SetWaves("storm")); }
            else if (_t == 60 * 72) Again();
            else if (_t == 60 * 97) { Rough("a storm", 60); Log("normal: " + _w.SetWaves("normal")); Ahead(); }
            else if (_t == 60 * 112) Again();
            else if (_t == 60 * 127) { Sailed("normal waves", 45); Log("storm: " + _w.SetWaves("storm")); }
            else if (_t == 60 * 132) Again();
            else if (_t == 60 * 147) { Sailed("a storm", 60); End(); }
            if (_t > 60 * 20) Watch();
            if (_t > 60 * 97) Follow();
        }

        private static double Ground(Vector3D dir) { return _w.Engine.TerrainHeight(_o, dir); }
        private static Vector3D On(double x, double z) { return Vector3D.Normalize(_dir + (_x * x + _z * z) / _o.SeaRadius); }

        private static void Build()
        {
            var rnd = new Random(21);
            for (int i = 0; ; i++)
            {
                if (i > 80000) throw new Exception("no open sea on this planet");
                _dir = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                _x = Vector3D.Normalize(Vector3D.Cross(Math.Abs(_dir.X) < 0.9 ? Vector3D.Right : Vector3D.Up, _dir));
                _z = Vector3D.Cross(_dir, _x);
                if (_o.Zones.All(p => Math.Acos(MathHelper.Clamp(Vector3D.Dot(p.Dir, _dir), -1, 1)) * _o.SeaRadius > p.RadiusMeters + 16000)
                    && Ground(_dir) < -300 && Enumerable.Range(0, 24).All(k => Ground(On(Math.Cos(k) * 3000, Math.Sin(k) * 3000)) < -200)) break;
            }
            const MyCubeSize L = MyCubeSize.Large, S = MyCubeSize.Small;
            Ships.Add(new Ship("freighter with bridge and mast", L, -1, 1).Tank(0, 0, 0).Armour(-3, 3, -1, 1, -10, 10, true).Armour(-2, 2, 2, 5, -9, -6, true).Armour(0, 0, 6, 11, -7, -7).Propeller("Screw4_L3", -1, -1, -13));
            Ships.Add(new Ship("tug with cabin and mast", S, -1, 1).Tank(0, 0, 0).Armour(-2, 2, -1, 1, -4, 4, true).Armour(-1, 1, 2, 5, 0, 2, true).Armour(0, 0, 6, 10, 1, 1).Propeller("Screw4_S3", -1, -1, -7));
            Ships.Add(new Ship("crane ship, arm ahead", L, -1, 1).Tank(0, 0, 0).Armour(-4, 4, -1, 1, -12, 12, true).Armour(0, 0, 2, 6, 11, 11).Armour(0, 0, 7, 7, 11, 28));
            Ships.Add(new Ship("high, narrow ship", L, -4, 4).Tank(0, -4, 0).Armour(-2, 2, -4, 4, -7, 7, true));
            Ships.Add(new Ship("raft", L, 0, 0).Tank(0, 0, 0).Armour(-4, 4, 0, 0, -4, 4));
            Ships.Add(new Ship("dinghy, half a metre high", S, 0, 0).Tank(0, 0, 0).Armour(-1, 1, 0, 0, -2, 2));
            Ships.Add(new Ship("small boat, one metre high", S, 0, 1).Tank(0, 0, 0).Armour(-2, 2, 0, 1, -4, 4));
            Ships.Add(new Ship("cargo on one side", L, -1, 1).Tank(0, 0, 0).Armour(-3, 3, -1, 1, -10, 10, true).Armour(3, 3, 2, 2, -10, 10, false, true));
            Ships.Add(new Ship("small boat, 7x7x7 propeller", S, -2, 2).BigTank(0, 0, 0).Armour(-6, 6, -2, 2, -8, 8, false, true).Propeller("Screw4_S7", -3, -3, -15));
            Ships.Add(new Ship("carrier with an island", L, -2, 2).Tank(0, 0, 0).Tank(0, 0, 8).Armour(0, 0, 0, 0, 1, 7).Armour(-5, 5, -2, 2, -15, 15, true).Armour(4, 5, 3, 7, -4, 4, true));
            Ships.Add(new Ship("two hulls under a deck", L, -1, 2).Tank(-4, 0, 0).Tank(4, 0, 0).Armour(-5, -3, -1, 1, -8, 8).Armour(3, 5, -1, 1, -8, 8).Armour(-5, 5, 2, 2, -8, 8));
            Ships.Add(new Ship("small cube, 3x3x3 propeller", S, -2, 2).Tank(0, 0, 0).Armour(-2, 2, -2, 2, -2, 2).Propeller("Screw4_S3", -1, -1, -5));
            _sub = new Ship("submarine with a tower", L, -1, 1).Tank(0, 0, 0, 150).Armour(-1, 1, -1, 1, -7, 7).Armour(0, 0, 2, 3, 1, 3).Propeller("Screw4_L1", 0, 0, -8);
            Ships.Add(_sub);
            for (int i = 0; i < Ships.Count; i++) Spawn(Ships[i], (i % 4 - 1.5) * 130, (i / 4 - 1.5) * 130, Ships[i] == _sub ? -40 : 0, 5);
            _w.Waves.Pretend.Add(new Waves.Viewer { At = _o.Center + _dir * (_o.SeaRadius + 2) });
        }

        // Put where the middle of its hull is at the waterline, tilted a little.
        private static void Spawn(Ship s, double ax, double az, double high, double tilt)
        {
            var up = On(ax, az);
            var front = Vector3D.Normalize(_z - up * Vector3D.Dot(_z, up));
            var turn = MatrixD.CreateFromAxisAngle(Vector3D.Normalize(front * 0.8 + Vector3D.Cross(front, up) * 0.6), MathHelper.ToRadians(tilt));
            double cell = s.Size == MyCubeSize.Large ? 2.5 : 0.5;
            var ob = new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = s.Size, DisplayName = "FLOAT " + s.Name, PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled, DampenersEnabled = false,
                PositionAndOrientation = new MyPositionAndOrientation(_o.Center + up * (_o.SeaRadius + high - (s.Keel + s.Deck) * 0.5 * cell), -Vector3D.TransformNormal(front, turn), Vector3D.TransformNormal(up, turn))
            };
            ob.CubeBlocks.AddRange(s.Blocks);
            s.Grid = (MyCubeGrid)MyEntities.CreateFromObjectBuilderAndAdd(ob, false);
            s.Prop = s.Grid.GetFatBlocks().OfType<MyThrust>().FirstOrDefault();
            if (s.Grid.BlocksCount != s.Blocks.Count) Check(false, s.Name + ": " + s.Grid.BlocksCount + " of " + s.Blocks.Count + " blocks");
            var box = s.Grid.PositionComp.LocalAABB;
            Log(string.Format("{0}: {1} blocks, {2:0.0} t, box {3}, centre of mass {4:0.0} m from its middle", s.Name, s.Grid.BlocksCount, s.Grid.Physics.Mass / 1000, box.Size, (s.Grid.Physics.CenterOfMassLocal - box.Center).Length()));
        }

        // ---------------------------------------------------------------------------------- what is measured

        private static double Deg(double r) { return r * 180 / Math.PI; }

        private static void Again()
        {
            foreach (var s in Ships.Concat(Fast)) { s.Low = s.KeelAt = double.MaxValue; s.High = s.DeckAt = double.MinValue; s.Tilt = s.Deepest = 0; s.Seen = s.On = s.Wet = 0; s.Felt.Clear(); }
        }

        private static void Watch()
        {
            foreach (var s in Ships.Concat(Fast))
            {
                if (s.Grid == null || s.Grid.Closed || s.Grid.Physics == null) continue;
                var m = s.Grid.WorldMatrix;
                Vector3D com = s.Grid.Physics.CenterOfMassWorld, up = Vector3D.Normalize(com - _o.Center);
                double cell = s.Grid.GridSize, h = _o.Calm(com, null);
                s.Nose = Deg(Math.Asin(MathHelper.Clamp(Vector3D.Dot(m.Backward, up), -1, 1)));
                s.Side = Deg(Math.Asin(MathHelper.Clamp(Vector3D.Dot(m.Right, up), -1, 1)));
                s.Tilt = Math.Max(s.Tilt, Deg(Math.Acos(MathHelper.Clamp(Vector3D.Dot(m.Up, up), -1, 1))));
                s.Low = Math.Min(s.Low, h); s.High = Math.Max(s.High, h);
                s.KeelAt = _o.Height(Vector3D.Transform(new Vector3D(0, (s.Keel - 0.5) * cell, 0), m), null);
                s.DeckAt = _o.Height(Vector3D.Transform(new Vector3D(0, (s.Deck + 0.5) * cell, 0), m), null);
                s.Seen++;
                if (s.Prop != null && s.Prop.IsWorking) s.On++;
                if (s.DeckAt < 0) { s.Wet++; s.Deepest = Math.Max(s.Deepest, -s.DeckAt); }
                double fall = Vector3D.Dot(s.Grid.Physics.LinearVelocity, up);
                if (!double.IsNaN(s.Fall)) s.Felt.Add(Math.Abs(fall - s.Fall) * 60 / 9.81);
                s.Fall = fall;
            }
        }

        private static void Calm()
        {
            var bad = new List<string>();
            foreach (var s in Ships)
            {
                string line = string.Format("{0}: nose {1:0.0}, side {2:0.0} degrees, keel at {3:0.00} m, deck at {4:0.00} m, bobbing {5:0.000} m", s.Name, s.Nose, s.Side, s.KeelAt, s.DeckAt, s.High - s.Low);
                Log(line);
                double tall = s.DeckAt - s.KeelAt;
                // deep under water nothing but its own weight turns a ship level, and a long one takes its time: that
                // leaves the pilot free to point it up or down
                double most = s == _sub ? 3 : 1.5;
                bool level = Math.Abs(s.Nose) < most && Math.Abs(s.Side) < most && s.High - s.Low < 0.05;
                if (!level || (s != _sub && (s.DeckAt < tall * 0.1 || s.KeelAt > -tall * 0.1))) bad.Add(line);
            }
            Check(bad.Count == 0, Ships.Count + " kinds of ship float level with their deck above the water: " + (bad.Count == 0 ? "all" : bad.Count + " do not: " + string.Join("; ", bad)));
        }

        private static void Rough(string sea, double most)
        {
            foreach (var s in Ships) Log(string.Format("{0}, {1}: {2:0.0} m up and down, tilts up to {3:0} degrees", sea, s.Name, s.High - s.Low, s.Tilt));
            var bad = Ships.Where(s => s.Tilt > most).Select(s => s.Name + " " + s.Tilt.ToString("0")).ToList();
            Check(bad.Count == 0, string.Format("in {0} no ship tilts more than {1} degrees: {2}", sea, most, bad.Count == 0 ? "the most is " + Ships.Max(s => s.Tilt).ToString("0") : string.Join(", ", bad)));
            Check(_sub.Tilt < 2 && _sub.High - _sub.Low < 1, string.Format("the submarine 40 m down lies still in {0}: {1:0.0} degrees, {2:0.00} m", sea, _sub.Tilt, _sub.High - _sub.Low));
        }

        // Boats under way through the waves, each with a player of its own, so that its patch of waves goes with it.
        private static void Ahead()
        {
            foreach (var s in Ships) s.Grid.Close();
            const MyCubeSize L = MyCubeSize.Large, S = MyCubeSize.Small;
            Fast.Add(new Ship("small boat, half speed", S, -1, 1) { Throttle = 0.25, AtLeast = 10 }.BigTank(0, 0, 0).Armour(-3, 3, -1, 1, -5, 5, false, true).Propeller("Screw4_S5", -2, -2, -10, 14, 2));
            Fast.Add(new Ship("small boat, full speed", S, -1, 1).BigTank(0, 0, 0).Armour(-3, 3, -1, 1, -5, 5, false, true).Propeller("Screw4_S5", -2, -2, -10, 14, 2));
            Fast.Add(new Ship("large boat, full speed", L, -1, 1).Tank(0, 0, 0).Armour(-2, 2, -1, 1, -6, 6, true).Propeller("Screw4_L2", 0, -1, -8, 1, 1));
            _w.Waves.Pretend.Clear();
            for (int i = 0; i < Fast.Count; i++)
            {
                Spawn(Fast[i], (i - 1) * 100, 0, 0, 0);
                Fast[i].Prop.ThrustOverride = (float)(Fast[i].Prop.BlockDefinition.ForceMagnitude * Fast[i].Throttle);
                _w.Waves.Pretend.Add(new Waves.Viewer { At = Fast[i].Grid.Physics.CenterOfMassWorld });
            }
        }

        private static void Follow()
        {
            for (int i = 0; i < Fast.Count; i++)
                if (!Fast[i].Grid.Closed) _w.Waves.Pretend[i] = new Waves.Viewer { At = Fast[i].Grid.Physics.CenterOfMassWorld, Speed = Fast[i].Grid.Physics.LinearVelocity };
        }

        private static void Sailed(string sea, double most)
        {
            foreach (var s in Fast)
            {
                double v = Vector3D.Dot(s.Grid.Physics.LinearVelocity, _z), wet = 100.0 * s.Wet / Math.Max(1, s.Seen), runs = 100.0 * s.On / Math.Max(1, s.Seen);
                s.Felt.Sort();
                double felt = s.Felt.Count > 0 ? s.Felt[s.Felt.Count * 99 / 100] : 0;
                Check(s.Tilt < most && v > s.AtLeast && runs > 80 && wet < 5 && felt < 1.5, string.Format("{0} in {1}: {2:0.0} t, {3:0.0} m/s, {4:0.0} m up and down, tilts up to {5:0} degrees, deck under water {6:0.0} % of the time (up to {7:0.0} m), pushed with up to {8:0.0} g, its propeller runs {9:0} % of the time",
                    s.Name, sea, s.Grid.Physics.Mass / 1000, v, s.High - s.Low, s.Tilt, wet, s.Deepest, felt, runs));
            }
        }
    }
}
