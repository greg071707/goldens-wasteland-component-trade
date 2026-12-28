// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GoldensWasteland.Water;
using GwWater;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GameSystems;
using Sandbox.Game.Replication;
using Sandbox.Game.Replication.History;
using Sandbox.ModAPI;
using VRage;
using VRage.FileSystem;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace DsHarness
{
    // CI ONLY. The moving waves (1.6) on the real game server, with the blocks of the Ballast Tank mod, real ships and
    // made-up players (nobody can join this server).
    public static class WaveTests
    {
        private class Ship
        {
            public string Name;
            public MyCubeGrid Grid;
            public double Low, High, Tilt, GapLow, GapHigh, Fall;
            public int Seen;
            public void Reset() { Low = GapLow = double.MaxValue; High = GapHigh = double.MinValue; Tilt = Fall = 0; Seen = 0; }
            public double Range { get { return High - Low; } }
        }

        private static ServerWater _w;
        private static int _t = -1;
        private static WaterEngine.Ocean _o { get { return _w.Engine.OceansNow.First(); } }
        private static Vector3D _dir, _x, _beach, _pit, _was, _chase;
        private static readonly List<Ship> Ships = new List<Ship>();
        private static Ship _small, _long, _moored, _sub;
        private static double _jump, _lastH, _weakest, _cost;
        private static int _spawned, _swaps, _costs;
        private static MyCubeGrid _piece;

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("GWTEST waves: " + s); }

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
            catch (Exception e) { Check(false, "wave test at " + _t / 60 + " s: " + e); End(); }
        }

        private static void End()
        {
            _t = -1;
            _w.Waves.Pretend.Clear();
            foreach (var s in Ships) if (!s.Grid.Closed) s.Grid.Close();
            MyAPIGateway.Utilities.SendModMessage(WaterEngine.ModMessageId, "GwWater.PartDone");
        }

        private static void Step()
        {
            if (_t == 1) Setup();
            else if (_t == 180) Pieces();
            // once, after they are switched on, the whole sea comes up by about 3 m, a quarter of a metre per second
            else if (_t == 60 * 17) { Shape("normal waves", 0.12); _piece = Near(_dir); _was = _piece.PositionComp.GetPosition(); }
            else if (_t == 60 * 22) Moves();
            else if (_t == 60 * 25) foreach (var s in Ships) s.Reset();
            else if (_t == 60 * 55) { Rocking(); Log("storm: " + _w.SetWaves("storm")); }
            // a storm's crests are sharper than the plugin's table with its one height per metre
            else if (_t == 60 * 68) { Shape("storm waves", 0.25); foreach (var s in Ships) s.Reset(); }
            else if (_t == 60 * 83) { Storm(); Log("normal: " + _w.SetWaves("normal")); }
            else if (_t == 60 * 92) StartChase();
            else if (_t == 60 * 122) Chased();
            else if (_t == 60 * 123) Break();
            else if (_t == 60 * 131) { Mended(); Log("off: " + _w.SetWaves("off")); }
            else if (_t == 60 * 151) { Off(); End(); }
            if (_t > 60 * 25) Watch();
            if (_t > 60 * 92 && _t < 60 * 122) Chase();
            if (_t % 60 == 0) { _cost += _w.AvgMs; _costs++; }
        }

        private static Vector3D On(Vector3D dir, double x, double z)
        {
            var side = Vector3D.Normalize(Vector3D.Cross(Math.Abs(dir.X) < 0.9 ? Vector3D.Right : Vector3D.Up, dir));
            return Vector3D.Normalize(dir + (side * x + Vector3D.Cross(dir, side) * z) / _o.SeaRadius);
        }

        private static double Ground(Vector3D dir) { return _w.Engine.TerrainHeight(_o, dir); }

        // Metres from the edge of the nearest dry pit.
        private static double FromPits(Vector3D dir)
        {
            return _o.Zones.Min(z => Math.Acos(MathHelper.Clamp(Vector3D.Dot(z.Dir, dir), -1, 1)) * _o.SeaRadius - z.RadiusMeters);
        }

        private static Vector3D Find(Func<Vector3D, bool> good, int seed)
        {
            var rnd = new Random(seed);
            for (int i = 0; i < 80000; i++)
            {
                var d = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                if (FromPits(d) > 16000 && good(d)) return d;
            }
            throw new Exception("no such place on this planet");
        }

        private static void Setup()
        {
            var e = _w.Engine;
            // the planet's own sea model is a smooth ball, the game's old one is not
            double size, top;
            Check(e.Surface == null && e.SurfaceInfo.StartsWith("smooth sphere") && Math.Abs(_o.SeaRadius - 59997) < 1 && _w.Waves.Base > 0.3 && _w.Waves.Base < 1.5,
                  string.Format("the planet's round sea is read: {0}, radius {1:0.00}, corners {2:0.00} m above it", e.SurfaceInfo, _o.SeaRadius, _w.Waves.Base));
            bool old = SeaSurface.IsRound(File.ReadAllBytes(Path.Combine(MyFileSystem.ContentPath, _w.Settings.SurfaceModel)), out size, out top);
            Check(!old, string.Format("the game's own ball with flat plates is told apart ({0:0.00000} to {1:0.00000})", size, top));

            _dir = Find(d => Enumerable.Range(0, 24).All(k => Ground(On(d, Math.Cos(k) * 3000, Math.Sin(k) * 3000)) < -200) && Ground(d) < -300, 5);
            _beach = Find(d => Vector3D.Dot(d, _dir) < 0.9 && Ground(d) < -5 && Ground(d) > -9 && Ground(On(d, 200, 0)) < -2, 6);
            var pit = _o.Zones.First(z => z.BuiltIn);
            _pit = On(pit.Dir, pit.RadiusMeters + 1500, 0);
            Log(string.Format("open sea: ground {0:0} m; beach: ground {1:0.0} m; beside the pit: ground {2:0} m", Ground(_dir), Ground(_beach), Ground(_pit)));

            _small = Build("small boat", 40, 0, 0, 3, 1, 3, 100);
            _long = Build("long ship", -70, 40, 0, 7, 3, 25, 100);
            _moored = Build("docked boat", 0, 90, 0, 3, 1, 3, 100);
            _sub = Build("submarine", 0, -90, -60, 5, 3, 9, 150);
            var pier = Build("pier", 0, 100, 0, 1, 1, 1, -1);
            Ships.Remove(pier);
            MyCubeGridGroups.Static.CreateLink(GridLinkTypeEnum.Physical, 4711, pier.Grid, _moored.Grid);

            _w.Waves.Pretend.Add(new Waves.Viewer { At = _o.Center + _dir * (_o.SeaRadius + 2) });
            _w.Waves.Pretend.Add(new Waves.Viewer { At = _o.Center + _beach * (_o.SeaRadius + 1) });
            _w.Waves.Pretend.Add(new Waves.Viewer { At = _o.Center + _pit * (_o.SeaRadius + 30) });
            Check(_w.SetWaves("huge").StartsWith("Use ") && !_w.Settings.Waves, "a wrong word changes nothing");
            Log("on: " + _w.SetWaves("on"));
            Check(_w.Settings.Waves && _w.Settings.WaveSize == "normal", "!water waves on: " + _w.Settings.Waves + ", " + _w.Settings.WaveSize);
        }

        // ax/az metres aside of the place, high = metres above the calm sea, slider < 0: a station
        private static Ship Build(string name, double ax, double az, double high, int sx, int sy, int sz, float slider)
        {
            var up = On(_dir, ax, az);
            var ob = new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = MyCubeSize.Large, IsStatic = slider < 0, DisplayName = "WAVES " + name,
                PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled,
                PositionAndOrientation = new MyPositionAndOrientation(_o.Center + up * (_o.SeaRadius + high), Vector3D.CalculatePerpendicularVector(up), up)
            };
            for (int x = -sx / 2; x <= sx / 2; x++)
                for (int y = -sy / 2; y <= sy / 2; y++)
                    for (int z = -sz / 2; z <= sz / 2; z++)
                    {
                        var at = new SerializableVector3I(x, y, z);
                        if (x == 0 && y == 0 && z == 0 && slider >= 0)
                            ob.CubeBlocks.Add(new MyObjectBuilder_SpaceBall { SubtypeName = "GW_BallastTankLarge", Min = at, VirtualMass = slider, Enabled = true });
                        else ob.CubeBlocks.Add(new MyObjectBuilder_CubeBlock { SubtypeName = "LargeBlockArmorBlock", Min = at });
                    }
            var g = (MyCubeGrid)MyEntities.CreateFromObjectBuilderAndAdd(ob, false);
            var s = new Ship { Name = name, Grid = g };
            s.Reset();
            Ships.Add(s);
            Log(name + ": " + g.BlocksCount + " blocks, " + g.Physics.Mass / 1000 + " t");
            return s;
        }

        private static MySlimBlock Block(MyCubeGrid g) { return g.GetBlocks().First(); }
        private static string Kind(MyCubeGrid g) { return Block(g).BlockDefinition.Id.SubtypeName; }

        private static double Away(MyCubeGrid g, Vector3D dir)
        {
            return Math.Acos(MathHelper.Clamp(Vector3D.Dot(dir, Vector3D.Normalize(g.PositionComp.GetPosition() - _o.Center)), -1, 1)) * _o.SeaRadius;
        }

        // The patch of real waves that is up at a place (its partner waits under water).
        private static MyCubeGrid Near(Vector3D dir)
        {
            return _w.Waves.Grids().Where(g => !Kind(g).Contains("Far") && Away(g, dir) < 900)
                .OrderByDescending(g => (g.PositionComp.GetPosition() - _o.Center).Length()).First();
        }

        private static void Pieces()
        {
            var all = _w.Waves.Grids().ToList();
            Log(_w.Waves.StatusText() + " | " + _w.Waves.Describe());
            Check(all.Count >= 4 && all.Select(Kind).Contains("GW_WaveFar_Normal") && all.Select(Kind).Contains("GW_Wave_Normal"), "pieces of the sea: " + string.Join(", ", all.Select(Kind)));
            Check(all.All(g => g.Physics == null && !g.IsStatic && !g.Save && !g.DestructibleBlocks && !g.Editable && g.Immune && (float)g.GridGeneralDamageModifier == 0 && g.BigOwners.Count == 0 && g.BlocksCount == 1),
                  "they have no body, no owner, can't be changed or broken and are never saved");
            Check(all.All(g => Block(g).FatBlock != null && Math.Abs((Block(g).FatBlock.PositionComp.GetPosition() - g.PositionComp.GetPosition()).Length() - 1250) < 0.01), "the block hangs 1,250 m under its waves");
            var saved = (List<MyObjectBuilder_EntityBase>)typeof(MyEntities).GetMethod("Save", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).Invoke(null, null);
            int inFile = saved.OfType<MyObjectBuilder_CubeGrid>().Count(g => g.CubeBlocks.Any(b => b.SubtypeName.StartsWith("GW_Wave")));
            Check(saved.Count > 0 && inFile == 0, "a save of the world has none of them: " + inFile + " of " + saved.Count + " things");
            var nets = all.Select(g => MyExternalReplicable.FindByObject(g)).ToList();
            var layer = MyMultiplayer.ReplicationLayer;
            if (layer is MyReplicationServer)
                Check(nets.All(n => n != null && n.PhysicsSync != null), "the server knows how to send all of them to players: " + nets.Count(n => n != null && n.PhysicsSync != null) + " of " + nets.Count);
            else Log("not looked at how the pieces are sent, this test server has no players' network: " + layer);
            // what the server writes for a player's game, and what that game does with it
            foreach (var g in all)
            {
                var s = new MySnapshot(g, default(MyClientInfo));
                MatrixD m;
                s.GetMatrix(g, out m);
                s.ApplyPhysics(g);
                if ((m.Translation - g.PositionComp.GetPosition()).Length() > 0.02 || !s.Active)
                    Check(false, "the message to players about " + Kind(g) + " is " + (m.Translation - g.PositionComp.GetPosition()).Length() + " m off, active " + s.Active);
            }
            double nearest = all.Min(g => FromPits(Vector3D.Normalize(g.PositionComp.GetPosition() - _o.Center)) - (Kind(g).Contains("Far") ? 11776 : 600));
            Check(nearest > 0 && !all.Any(g => Away(g, _pit) < 3000), string.Format("no piece lies over a dry pit, not even for a player beside one; the nearest edge is {0:0} m away", nearest));
            Check(_w.Engine.StatusText() != null && _w.Engine.GridsNow.All(g => !Waves.IsPiece(g as MyCubeGrid)), "the water leaves its own waves alone");
        }

        // What a player sees is what moves his ship: the water the plugin works with against the triangles of the model,
        // where the game puts them.
        private static void Shape(string what, double most)
        {
            var g = Near(_dir);
            var fat = Block(g).FatBlock;
            Vector3D[] v; int[] t;
            SeaSurface.ReadMwm(ServerWater.ReadFile(Block(g).BlockDefinition.Model), out v, out t);
            var world = fat.PositionComp.WorldMatrixRef;
            var back = MatrixD.Invert(world);
            var rnd = new Random(3);
            double worst = 0, high = double.MinValue, low = double.MaxValue, far = 0;
            int hits = 0;
            Vector3D crest = Vector3D.Zero, trough = Vector3D.Zero;
            for (int k = 0; k < 160; k++)
            {
                double reach = k < 120 ? 300 : 580;
                var at = _o.Center + On(_dir, (rnd.NextDouble() * 2 - 1) * reach, (rnd.NextDouble() * 2 - 1) * reach) * _o.SeaRadius;
                var p = Vector3D.Transform(at, back);
                if (k < 120 && p.X * p.X + p.Z * p.Z > 330 * 330) continue;
                for (int n = 0; n + 2 < t.Length; n += 3)
                {
                    Vector3D a = v[t[n]], b = v[t[n + 1]], c = v[t[n + 2]];
                    double area = (b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X);
                    if (Math.Abs(area) < 1e-9) continue;
                    double q = ((p.X - a.X) * (c.Z - a.Z) - (p.Z - a.Z) * (c.X - a.X)) / area, r = ((b.X - a.X) * (p.Z - a.Z) - (b.Z - a.Z) * (p.X - a.X)) / area;
                    if (q < 0 || r < 0 || q + r > 1) continue;
                    var seen = Vector3D.Transform(new Vector3D(p.X, a.Y + (b.Y - a.Y) * q + (c.Y - a.Y) * r, p.Z), world);
                    double off = Math.Abs(_o.Height(seen, null)), h = _o.Calm(seen, null);
                    if (k >= 120) { far = Math.Max(far, off); break; }
                    hits++;
                    worst = Math.Max(worst, off);
                    if (h > high) { high = h; crest = seen; }
                    if (h < low) { low = h; trough = seen; }
                    break;
                }
            }
            Check(hits > 50 && worst < most, string.Format("{0} ({1}): the water ships float on is the water that is drawn, at most {2:0.000} m off at {3} places; crests {4:0.0} m, troughs {5:0.0} m; further out up to {6:0.00} m off; strength here {7:0.00}",
                what, Kind(g), worst, hits, high, low, far, _w.Waves.Strength(_o.Id, _dir * _o.SeaRadius)));
            var up = Vector3D.Normalize(crest - _o.Center);
            float inWave = MyOxygenProviderSystem.GetOxygenInPoint(crest - up * 2), inTrough = MyOxygenProviderSystem.GetOxygenInPoint(trough - Vector3D.Normalize(trough - _o.Center));
            Check(inWave == 0 && inTrough > 0.1f && high > 1 && low < -0.3, string.Format("a swimmer 2 m inside a crest has no air ({0:0.00}, his feet {1:0.0} m from the calm sea level), one with his feet 1 m deep in a trough has ({2:0.00})", inWave, high - 2, inTrough));
            double mean = (_o.SeaRadius + _w.Waves.Shift) - _w.Engine.OceansNow.First().Planet.AverageRadius;
            Check(Math.Abs(mean) < 0.5, string.Format("the middle of the waves is {0:0.00} m from the 0 m of the map", mean));
        }

        private static void Moves()
        {
            Log(_w.Waves.StatusText() + " | " + _w.Waves.Describe());
            var now = _piece.PositionComp.GetPosition();
            double way = (now - _was).Length() * (_o.SeaRadius / (now - _o.Center).Length());
            Check(Math.Abs(way - 30) < 1, string.Format("the waves run {0:0.00} m in 5 s (30 wanted)", way));
            Check(Kind(Near(_beach)) == "GW_Wave_Calm" && _w.Waves.StatusText().Contains("near a shore: calm"), "near a shore the waves are calm: " + Kind(Near(_beach)));
            Check(_w.Waves.Faults == 0, "no errors so far");
        }

        private static double Tilt(MyCubeGrid g)
        {
            var up = Vector3D.Normalize(g.PositionComp.GetPosition() - _o.Center);
            return Math.Acos(MathHelper.Clamp(Vector3D.Dot(g.WorldMatrix.Up, up), -1, 1)) * 57.29578;
        }

        private static void Watch()
        {
            foreach (var s in Ships)
            {
                if (s.Grid.Closed || s.Grid.Physics == null) continue;
                var com = s.Grid.Physics.CenterOfMassWorld;
                double h = _o.Calm(com, null), gap = _o.Height(com, null);
                s.Low = Math.Min(s.Low, h); s.High = Math.Max(s.High, h);
                s.GapLow = Math.Min(s.GapLow, gap); s.GapHigh = Math.Max(s.GapHigh, gap);
                s.Tilt = Math.Max(s.Tilt, Tilt(s.Grid));
                s.Fall = Math.Max(s.Fall, Math.Abs(Vector3D.Dot(s.Grid.Physics.LinearVelocity, Vector3D.Normalize(com - _o.Center))));
                s.Seen++;
            }
        }

        private static string Tell(Ship s)
        {
            return string.Format("{0}: {1:0.00} m up and down ({2:0.0} to {3:0.0}), tilts up to {4:0.0} degrees, up to {5:0.0} m/s, {6:0.0} to {7:0.0} m over the wave under it", s.Name, s.Range, s.Low, s.High, s.Tilt, s.Fall, s.GapLow, s.GapHigh);
        }

        private static void Rocking()
        {
            foreach (var s in Ships) Log(Tell(s));
            Check(_small.Range > 1 && _small.Range < 4 && _small.Tilt > 3 && _small.Tilt < 25, "a small boat rides the waves: " + Tell(_small));
            Check(_small.GapHigh - _small.GapLow < 1.5, "and stays on the water it is on");
            Check(_long.Range < _small.Range && _long.Tilt < _small.Tilt && _long.Tilt > 0.3 && _long.Tilt < 10, "a long ship rocks less: " + Tell(_long));
            Check(_moored.Range < 0.3 && _moored.Tilt < 1.5, "a boat tied to a pier stays still: " + Tell(_moored));
            Check(_sub.Tilt < 1.5 && _sub.Fall < 0.5 && _sub.High < -45, "a submarine 60 m down feels nothing: " + Tell(_sub));
            Check(_w.Engine.GridErrors == 0 && _w.Waves.Faults == 0, "no errors: " + _w.Engine.GridErrors + ", " + _w.Waves.Faults);
        }

        private static void Storm()
        {
            foreach (var s in Ships) Log("storm, " + Tell(s));
            Check(_small.Tilt < 40 && _small.Range > 1.2 && _small.Range < 8 && _long.Tilt < 16, "in a storm boats rock more and none turns over: " + Tell(_small));
        }

        private static void StartChase()
        {
            _chase = _dir; _spawned = _w.Waves.Spawned; _swaps = _w.Waves.Swaps; _jump = 0; _weakest = 1; _lastH = double.NaN;
            _x = Vector3D.Normalize(On(_dir, 1000, 700) - _dir * Vector3D.Dot(On(_dir, 1000, 700), _dir));
        }

        // A player on a ship that does 30 m/s: the waves have to come along, and nobody may see one jump.
        private static void Chase()
        {
            _chase = Vector3D.Normalize(_chase + _x * (30 / 60.0 / _o.SeaRadius));
            _x = Vector3D.Normalize(_x - _chase * Vector3D.Dot(_x, _chase));
            var at = _chase * _o.SeaRadius;
            _w.Waves.Pretend[0] = new Waves.Viewer { At = _o.Center + at + _chase * 2, Speed = _x * 30 };
            double rise, h = _w.Waves.At(_o.Id, at, out rise);
            if (!double.IsNaN(_lastH)) _jump = Math.Max(_jump, Math.Abs(h - _lastH));
            _lastH = h;
            _weakest = Math.Min(_weakest, _w.Waves.Strength(_o.Id, at));
        }

        private static void Chased()
        {
            Log(_w.Waves.StatusText() + " | " + _w.Waves.Describe());
            Check(_w.Waves.Swaps - _swaps >= 3 && _w.Waves.Spawned - _spawned <= 3, string.Format("over 900 m the patches took turns {0} times, {1} new pieces", _w.Waves.Swaps - _swaps, _w.Waves.Spawned - _spawned));
            Check(_weakest > 0.85, string.Format("the waves around the ship were never lower than {0:0.00} of their height", _weakest));
            Check(_jump < 0.32, string.Format("the water under it never moved more than {0:0.00} m from one tick to the next (at 30 m/s across the waves)", _jump));
        }

        // Somebody deletes a piece, and a bomb goes off at the waterline.
        private static void Break()
        {
            var g = Near(_chase);
            _spawned = _w.Waves.Spawned;
            MyVisualScriptLogicProvider.CreateExplosion(_o.Center + _chase * (_o.SeaRadius + 1), 15, 5000);
            g.Close();
        }

        private static void Mended()
        {
            var g = Near(_chase);
            Check(_w.Waves.Spawned > _spawned && !g.Closed && g.BlocksCount == 1 && _w.Waves.Strength(_o.Id, _chase * _o.SeaRadius) > 0.85 && _w.Waves.Faults == 0,
                  string.Format("a deleted piece came back after an explosion next to it: strength {0:0.00}", _w.Waves.Strength(_o.Id, _chase * _o.SeaRadius)));
            Log(string.Format("the whole water costs {0:0.000} ms per tick with waves", _cost / Math.Max(1, _costs)));
            Check(_cost / Math.Max(1, _costs) < 1.0, "the waves are cheap for the server");
        }

        private static void Off()
        {
            int left = MyEntities.GetEntities().OfType<MyCubeGrid>().Count(g => !g.MarkedForClose && Waves.IsPiece(g));
            Check(left == 0 && _w.Engine.Waves == null && _w.Waves.StatusText() == "Waves: off.", "waves off: " + left + " pieces left, " + _w.Waves.StatusText());
            Log(Tell(_small));
        }
    }
}
