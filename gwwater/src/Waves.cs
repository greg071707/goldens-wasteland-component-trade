// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GoldensWasteland.Water;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities;
using Sandbox.Game.Replication;
using Sandbox.Game.World;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Network;
using VRage.ObjectBuilders;
using VRageMath;

namespace GwWater
{
    // The moving sea (1.6).
    //
    // An Xbox can't run a mod's scripts, so the waves are blocks: the GW Ballast Tank mod has six hidden ones that are
    // nothing but a very large picture. "GW_Wave_<size>" is a round patch of real waves, 1,200 m across, and
    // "GW_WaveFar_<size>" the flat sea around it out to the horizon with the same waves painted on. This class puts them
    // around the players and moves them, and every player's game shows them like any other moving ship. Without this
    // plugin the blocks never appear.
    //
    // The shape repeats every 256 m both ways and slides along as a whole (gwwater-pc/waves/pattern.py), so a patch can
    // hand over to a second one some whole cells away: the second one comes up out of the water in exactly the same
    // shape, then the first one goes down. That is how the waves stay around a moving ship and nobody sees a jump.
    //
    // Ships ride on the shape of the very model that is shown (it is read from the mod), so what a player sees is what
    // moves his boat.
    //
    // A piece has no body: nothing can hit it, stand on it or find it with a ray, and it is never saved. Its block hangs
    // 1,250 m below the waves, inside the rock under the deepest sea floor, because an explosion next to a block without a
    // body would crash the players' games.
    public class Waves : ISeaWaves
    {
        public const string Prefix = "GW_Wave";
        private static readonly string[] Names = { "calm", "normal", "storm" };

        private const int Cell = 256;                        // metres, as in gwwater-pc/waves/mesh.py
        private const double Full = 340, Rim = 600;          // full waves up to here, gone from there
        private const double SheetSize = 11776;
        private const double Over = 0.35, OverMore = 0.15;   // a sheet lies this far above the planet mod's water, the next stretch of sea a little more
        private const double RiseSeconds = 2.4;
        private const int SettleTicks = 45, NewTicks = 200;  // before a piece comes up: time to reach every player's game
        private const int PlanTicks = 30;
        private const double SameSea = 8000;                 // players this close together share one stretch of sea
        private const int MaxSeas = 3;
        private const double SameCrowd = 250;                // ... and this close one patch
        private const double TopHeight = 300, TopDepth = 40, TopSpeed = 80;
        private const int KeepTicks = 600;

        // One size of waves.
        private class Look
        {
            public string Name, Near, Far;
            public float[] H;                                // the model's height above its sheet, every metre of one cell
            public double Top, Under;                        // highest crest; how far the block hangs below its model
        }

        // A stretch of sea whose waves all move together: it turns around the planet's middle like a wheel.
        private class Sea
        {
            public long Ocean;
            public Vector3D Center;
            public double Radius;                            // of the planet mod's own water
            public int Index;
            public Vector3D A, W;                            // the middle of cell 0,0 and the way the waves go (unit, at right angles)
            public Vector3D Focus;                           // where its players are (unit)
            public double Height;                            // the highest of them
            public int Seen, Turned;
            public double Base;
            public readonly Pair Sheet = new Pair { Once = true };
            public double Lift { get { return Base + Over + Index * OverMore; } }
        }

        // One block: its grid, the cell it lies on and how far it is sunk.
        private class Piece
        {
            public MyCubeGrid Grid;
            public IMyStateGroup Net;
            public Sea Sea;
            public Look Look;
            public bool Far;
            public int I, J;
            public double Down = 1;                          // 0 = where it belongs, 1 = out of sight
            public double Deep;                              // metres from the one to the other
            public Vector3D X, Up, Z;
            public double Share { get { return 1 - Ease(Down); } }
        }

        // The piece that is shown, and the one that takes over from it.
        private class Pair
        {
            public bool Once;                                // the old piece is thrown away and not kept for the next time
            public Piece Shown, Next;
            public int Step;                                 // 0 at rest, 1 Next waits, 2 Next comes up, 3 the old one goes down
            public int Until;
        }

        private class Crowd
        {
            public Sea Sea;
            public WaterEngine.Ocean Ocean;
            public Pair Patch = new Pair();
            public Vector3D Middle, Speed;
            public int Count, Seen, Looked = -100000;
            public bool Shallow, Land;
        }

        public struct Viewer
        {
            public Vector3D At, Speed;
            internal WaterEngine.Ocean Ocean;
            internal double Height;
        }

        private struct Local { public double X, Z, Ax, Az, Bx, Bz, Share, Add; public float[] H; }

        private readonly WaterEngine _e;
        private readonly Action<string> _info, _warn;
        private WaterSettings S { get { return _e.Settings; } }

        private readonly List<Look> _looks = new List<Look>();
        private string _missing;                             // why there can be no waves in this world; null = there can
        private bool _looked;
        private readonly List<Sea> _seas = new List<Sea>();
        private readonly List<Crowd> _crowds = new List<Crowd>();
        private readonly List<Pair> _leaving = new List<Pair>();
        private readonly List<Viewer> _viewers = new List<Viewer>();
        private readonly List<IMyPlayer> _players = new List<IMyPlayer>();
        private Piece[] _near = new Piece[0];                // replaced, never changed in place: read by the oxygen patch
        private readonly Local[] _local = new Local[16];
        private int _tick, _faults, _lost, _lostFrom;
        private double _mid, _shift;
        private string _why = "";

        // How far the highest corners of the planet mod's own sea stand out of the sphere that ships float on.
        public double Base;

        // CI only: players that are not there.
        public readonly List<Viewer> Pretend = new List<Viewer>();
        public int Spawned, Swaps;
        public int Faults { get { return _faults; } }

        public Waves(WaterEngine engine, Action<string> info, Action<string> warn) { _e = engine; _info = info; _warn = warn; }

        // ---------------------------------------------------------------- what the water asks

        public double Highest { get; private set; }
        public double Shift { get { return _shift; } }
        public int Patches { get { return _near.Length; } }

        public double At(long ocean, Vector3D p, out double rise)
        {
            rise = 0;
            var near = _near;
            double sum = 0, high = 0, up = 0;
            for (int n = 0; n < near.Length; n++)
            {
                var q = near[n];
                if (q.Sea.Ocean != ocean) continue;
                double x = Vector3D.Dot(p, q.X), z = Vector3D.Dot(p, q.Z), r2 = x * x + z * z;
                if (r2 >= Rim * Rim || Vector3D.Dot(p, q.Up) < 0) continue;
                double s = Fade(Math.Sqrt(r2)) * q.Share;
                if (s <= 0) continue;
                double slope, h = Table(q.Look.H, x, z, out slope), w = s * s;
                w *= w;                                      // where two overlap, the one that is up counts
                sum += w;
                high += w * s * (h - _mid + q.Sea.Index * OverMore);
                up -= w * s * slope * S.WaveSpeed;
            }
            if (sum <= 0) return 0;
            rise = up / sum;
            return high / sum;
        }

        public bool Under(long ocean, Vector3D middle, Vector3D along, Vector3D across, int points, out double lift, out Vector3D tilt)
        {
            lift = 0; tilt = Vector3D.Zero;
            var near = _near;
            double la = Math.Max(0.25, along.Length()), lb = Math.Max(0.25, across.Length()), reach = Rim + la + lb;
            int count = 0;
            for (int n = 0; n < near.Length && count < _local.Length; n++)
            {
                var q = near[n];
                if (q.Sea.Ocean != ocean || q.Down >= 1) continue;
                double x = Vector3D.Dot(middle, q.X), z = Vector3D.Dot(middle, q.Z);
                if (x * x + z * z >= reach * reach || Vector3D.Dot(middle, q.Up) < 0) continue;
                _local[count++] = new Local
                {
                    X = x, Z = z, H = q.Look.H, Share = q.Share, Add = q.Sea.Index * OverMore - _mid,
                    Ax = Vector3D.Dot(along, q.X), Az = Vector3D.Dot(along, q.Z), Bx = Vector3D.Dot(across, q.X), Bz = Vector3D.Dot(across, q.Z)
                };
            }
            if (count == 0) return false;
            double total = 0, sa = 0, sb = 0, uu = 0;
            bool any = false;
            for (int i = 0; i < points; i++)
                for (int j = 0; j < points; j++)
                {
                    // the outermost points a little inside the ship's sides
                    double u = (2.0 * i / (points - 1) - 1) * 0.88, v = (2.0 * j / (points - 1) - 1) * 0.88, sum = 0, high = 0;
                    for (int k = 0; k < count; k++)
                    {
                        double x = _local[k].X + u * _local[k].Ax + v * _local[k].Bx, z = _local[k].Z + u * _local[k].Az + v * _local[k].Bz, r2 = x * x + z * z;
                        if (r2 >= Rim * Rim) continue;
                        double s = Fade(Math.Sqrt(r2)) * _local[k].Share, slope, w = s * s;
                        w *= w;
                        sum += w;
                        high += w * s * (Table(_local[k].H, x, z, out slope) + _local[k].Add);
                    }
                    uu += u * u;
                    if (sum <= 0) continue;
                    any = true;
                    double h = high / sum;
                    total += h; sa += h * u; sb += h * v;
                }
            if (!any) return false;
            lift = total / (points * points);
            tilt = along * (sa / (uu * la * la)) + across * (sb / (uu * lb * lb));
            return true;
        }

        // 1 = waves of full height at this place, 0 = flat water.
        public double Strength(long ocean, Vector3D p)
        {
            double best = 0;
            foreach (var q in _near)
            {
                double x = Vector3D.Dot(p, q.X), z = Vector3D.Dot(p, q.Z);
                if (q.Sea.Ocean == ocean && Vector3D.Dot(p, q.Up) > 0) best = Math.Max(best, Fade(Math.Sqrt(x * x + z * z)) * q.Share);
            }
            return best;
        }

        private static double Fade(double r)
        {
            double t = (Rim - r) / (Rim - Full);
            return t >= 1 ? 1 : t <= 0 ? 0 : t * t * t * (t * (6 * t - 15) + 10);
        }

        private static double Ease(double t) { return t <= 0 ? 0 : t >= 1 ? 1 : t * t * (3 - 2 * t); }

        public bool Ahead(long ocean, Vector3D middle, Vector3D along, int points, Vector3D speed, double seconds, double[] heights, out Vector3D meets)
        {
            meets = speed;
            var near = _near;
            int count = 0, half = heights.Length / 2;
            double most = 0, reach = Rim + along.Length() + (speed.Length() + S.WaveSpeed) * seconds * half;
            for (int n = 0; n < near.Length && count < _local.Length; n++)
            {
                var q = near[n];
                if (q.Sea.Ocean != ocean || q.Down >= 1) continue;
                double x = Vector3D.Dot(middle, q.X), z = Vector3D.Dot(middle, q.Z);
                if (x * x + z * z >= reach * reach || Vector3D.Dot(middle, q.Up) < 0) continue;
                // the waves run along X as they are, so a ship that stays where it is goes backwards over them
                _local[count++] = new Local
                {
                    X = x, Z = z, H = q.Look.H, Share = q.Share, Add = q.Sea.Index * OverMore - _mid,
                    Ax = Vector3D.Dot(along, q.X), Az = Vector3D.Dot(along, q.Z), Bx = (Vector3D.Dot(speed, q.X) - S.WaveSpeed) * seconds, Bz = Vector3D.Dot(speed, q.Z) * seconds
                };
                if (q.Share > most) { most = q.Share; meets = speed - q.X * S.WaveSpeed; }
            }
            if (count == 0) return false;
            bool any = false;
            for (int i = 0; i < heights.Length; i++)
            {
                double total = 0;
                for (int j = 0; j < points; j++)
                {
                    double u = points > 1 ? (2.0 * j / (points - 1) - 1) * 0.7 : 0, v = i - half, sum = 0, high = 0;
                    for (int k = 0; k < count; k++)
                    {
                        double x = _local[k].X + u * _local[k].Ax + v * _local[k].Bx, z = _local[k].Z + u * _local[k].Az + v * _local[k].Bz, r2 = x * x + z * z;
                        if (r2 >= Rim * Rim) continue;
                        double s = Fade(Math.Sqrt(r2)) * _local[k].Share, slope, w = s * s;
                        w *= w;
                        sum += w;
                        high += w * s * (Table(_local[k].H, x, z, out slope) + _local[k].Add);
                    }
                    if (sum <= 0) continue;
                    any = true;
                    total += high / sum;
                }
                heights[i] = total / points;
            }
            return any;
        }

        private static double Table(float[] h, double x, double z, out double slope)
        {
            double fx = Math.Floor(x), fz = Math.Floor(z), u = x - fx, v = z - fz;
            int i = (int)fx & (Cell - 1), j = (int)fz & (Cell - 1), i1 = (i + 1) & (Cell - 1), j1 = (j + 1) & (Cell - 1);
            double a = h[j * Cell + i], b = h[j * Cell + i1], c = h[j1 * Cell + i], d = h[j1 * Cell + i1];
            slope = (b - a) * (1 - v) + (d - c) * v;
            double p = a + (b - a) * u, q = c + (d - c) * u;
            return p + (q - p) * v;
        }

        // ---------------------------------------------------------------- the mod's blocks

        // The waves in a patch's model as a table: its height above the sheet for every metre of one cell.
        public static float[] ReadShape(byte[] model, double radius)
        {
            Vector3D[] v; int[] t;
            SeaSurface.ReadMwm(model, out v, out t);
            var h = new float[Cell * Cell];
            for (int i = 0; i < h.Length; i++) h[i] = float.NaN;
            for (int n = 0; n + 2 < t.Length; n += 3)
            {
                Vector3D a = v[t[n]], b = v[t[n + 1]], c = v[t[n + 2]];
                int x0 = (int)Math.Ceiling(Math.Max(-Cell / 2, Math.Min(a.X, Math.Min(b.X, c.X)))), x1 = (int)Math.Floor(Math.Min(Cell / 2 - 1, Math.Max(a.X, Math.Max(b.X, c.X))));
                int z0 = (int)Math.Ceiling(Math.Max(-Cell / 2, Math.Min(a.Z, Math.Min(b.Z, c.Z)))), z1 = (int)Math.Floor(Math.Min(Cell / 2 - 1, Math.Max(a.Z, Math.Max(b.Z, c.Z))));
                if (x0 > x1 || z0 > z1) continue;
                double area = (b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X);
                if (Math.Abs(area) < 1e-9) continue;
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        double q = ((x - a.X) * (c.Z - a.Z) - (z - a.Z) * (c.X - a.X)) / area, r = ((b.X - a.X) * (z - a.Z) - (b.Z - a.Z) * (x - a.X)) / area;
                        if (q < -1e-6 || r < -1e-6 || q + r > 1 + 1e-6) continue;
                        double y = a.Y + (b.Y - a.Y) * q + (c.Y - a.Y) * r;
                        // the model bends with the planet: that is not a wave
                        h[(z & (Cell - 1)) * Cell + (x & (Cell - 1))] = (float)(y + (double)(x * x + z * z) / (2 * radius));
                    }
            }
            foreach (var y in h) if (float.IsNaN(y)) throw new InvalidDataException("the wave model has holes");
            return h;
        }

        private void LookForBlocks()
        {
            _looked = true;
            _missing = null;
            _looks.Clear();
            try
            {
                foreach (var name in Names)
                {
                    var word = "_" + char.ToUpperInvariant(name[0]) + name.Substring(1);
                    MyCubeBlockDefinition near, far;
                    if (!MyDefinitionManager.Static.TryGetCubeBlockDefinition(new MyDefinitionId(typeof(MyObjectBuilder_CubeBlock), "GW_Wave" + word), out near) ||
                        !MyDefinitionManager.Static.TryGetCubeBlockDefinition(new MyDefinitionId(typeof(MyObjectBuilder_CubeBlock), "GW_WaveFar" + word), out far))
                    {
                        _missing = "this world's GW Ballast Tank mod has no waves (version 1.3 or newer has them)";
                        return;
                    }
                    var look = new Look { Name = name, Near = near.Id.SubtypeName, Far = far.Id.SubtypeName, Under = near.ModelOffset.Y, H = ReadShape(ServerWater.ReadFile(near.Model), 60000) };
                    foreach (var h in look.H) look.Top = Math.Max(look.Top, h);
                    _looks.Add(look);
                }
                // the middle of normal waves is where the calm sea is: ships keep their waterline when waves come and go
                double sum = 0;
                var n = _looks[1].H;
                foreach (var h in n) sum += h;
                _mid = sum / n.Length;
                _info(string.Format(CultureInfo.InvariantCulture, "GwWater: wave models read: calm up to {0:0.0} m, normal {1:0.0} m, storm {2:0.0} m above the sea level.",
                    _looks[0].Top - _mid, _looks[1].Top - _mid, _looks[2].Top - _mid));
            }
            catch (Exception ex)
            {
                _missing = "the wave models can't be read: " + ex.Message;
                _looks.Clear();
            }
        }

        // How far a sheet may lie aside of its players, and how high they may be, so that its block is still inside the part
        // of the world that the server shows them.
        private void Reach(out double side, out double height)
        {
            double far = MyLayers.GetSyncDistance();
            if (far < 1) far = MySession.Static.Settings.SyncDistance;
            side = Math.Min(4000, far * 0.5);
            height = Math.Sqrt(far * far * 0.96 - side * side) - (_looks.Count > 0 ? _looks[0].Under : 1250);
        }

        private string WhyNot()
        {
            if (!S.Waves) return "off";
            if (!S.Enabled || _e.Suspended) return "the water is off";
            if (_faults >= 5) return "stopped after 5 errors (see the Torch log)";
            if (_e.Surface != null) return "this world's planet mod draws a sea with flat plates (planet 1.9 or newer has a round one)";
            if (!_looked) LookForBlocks();
            if (_missing != null) return _missing;
            double side, height;
            Reach(out side, out height);
            return height < 50 ? "the server shows players too small a part of the world" : null;
        }

        // ---------------------------------------------------------------- every tick

        public void SessionLoaded()
        {
            _looked = false; _faults = 0; _lost = 0; _shift = 0; _why = "";
            Forget();
            // pieces are never saved, but a world may have been copied while the server ran
            var old = new List<MyCubeGrid>();
            foreach (var e in MyEntities.GetEntities())
            {
                var g = e as MyCubeGrid;
                if (g != null && IsPiece(g)) old.Add(g);
            }
            foreach (var g in old) g.Close();
        }

        public void SessionUnloading() { Clear(); _e.Waves = null; }

        // A grid that is a piece of the sea and not somebody's ship.
        public static bool IsPiece(MyCubeGrid g)
        {
            if (g == null || g.BlocksCount != 1) return false;
            foreach (var b in g.GetFatBlocks())
                return b.BlockDefinition.Id.SubtypeName.StartsWith(Prefix, StringComparison.Ordinal);
            return false;
        }

        public void Update()
        {
            _tick++;
            try
            {
                if (_tick % PlanTicks == 1) Plan();
                if (_why == null || _shift > 0)
                {
                    double want = _why == null ? Base + Over + _mid : 0, step = 0.25 * WaterEngine.Dt;
                    _shift = _shift < want ? Math.Min(want, _shift + step) : Math.Max(want, _shift - step);
                }
                Move();
                _e.Waves = _why == null || _shift > 0 || _near.Length > 0 ? this : null;
            }
            catch (Exception ex)
            {
                _faults++;
                _warn("GwWater: waves failed (" + _faults + " of 5, then they stay off until a restart): " + ex);
                try { Clear(); } catch (Exception) { Forget(); }
                _e.Waves = null;
            }
        }

        private void Move()
        {
            if (_seas.Count == 0 && _leaving.Count == 0) return;
            foreach (var s in _seas) { Turn(s); Run(s.Sheet); }
            foreach (var p in _leaving) Turn(p.Next.Sea);
            foreach (var c in _crowds) Run(c.Patch);
            bool left = false;
            for (int i = _leaving.Count - 1; i >= 0; i--)
            {
                Run(_leaving[i]);
                if (_leaving[i].Next == null) { _leaving.RemoveAt(i); left = true; }
            }
            if (left) Refresh();
            var net = MyMultiplayer.ReplicationLayer as MyReplicationServer;
            foreach (var s in _seas) { Put(s.Sheet.Shown, net); Put(s.Sheet.Next, net); }
            foreach (var c in _crowds) { Put(c.Patch.Shown, net); Put(c.Patch.Next, net); }
            foreach (var p in _leaving) Put(p.Next, net);
        }

        private void Turn(Sea s)
        {
            if (s.Turned == _tick) return;
            s.Turned = _tick;
            double turn = S.WaveSpeed * WaterEngine.Dt / s.Radius, c = Math.Cos(turn), n = Math.Sin(turn);
            var a = s.A * c + s.W * n;
            s.W = Vector3D.Normalize(s.W * c - s.A * n);
            s.A = Vector3D.Normalize(a - s.W * Vector3D.Dot(a, s.W));
        }

        private void Run(Pair p)
        {
            double step = WaterEngine.Dt / RiseSeconds;
            if (p.Step == 1 && _tick >= p.Until) p.Step = 2;
            else if (p.Step == 2)
            {
                p.Next.Down = Math.Max(0, p.Next.Down - step);
                if (p.Next.Down > 0) return;
                var old = p.Shown;
                p.Shown = p.Next; p.Next = old;
                p.Step = old == null ? 0 : 3;
                Swaps++;
            }
            else if (p.Step == 3)
            {
                p.Next.Down = Math.Min(1, p.Next.Down + step);
                if (p.Next.Down < 1) return;
                p.Step = 0;
                // a patch is soon needed again and stays under water; a sheet only after minutes
                if (p.Once) { Remove(p.Next); p.Next = null; }
            }
        }

        // Where a cell of this sea is right now: along a circle around the planet the way the waves go, then aside of it.
        private static void Frame(Sea s, double i, double j, out Vector3D x, out Vector3D up, out Vector3D z)
        {
            double t = i * Cell / s.Radius, f = j * Cell / s.Radius, ct = Math.Cos(t), st = Math.Sin(t), cf = Math.Cos(f), sf = Math.Sin(f);
            var side = Vector3D.Cross(s.W, s.A);
            var a = s.A * ct + s.W * st;
            x = s.W * ct - s.A * st;
            up = a * cf + side * sf;
            z = side * cf - a * sf;
        }

        private static void Where(Sea s, Vector3D dir, out double i, out double j)
        {
            var side = Vector3D.Cross(s.W, s.A);
            j = Math.Asin(MathHelper.Clamp(Vector3D.Dot(dir, side), -1, 1)) * s.Radius / Cell;
            i = Math.Atan2(Vector3D.Dot(dir, s.W), Vector3D.Dot(dir, s.A)) * s.Radius / Cell;
        }

        private static MatrixD Matrix(Piece p)
        {
            var m = MatrixD.Identity;
            m.Right = p.X; m.Up = p.Up; m.Backward = p.Z;
            m.Translation = p.Sea.Center + p.Up * (p.Sea.Radius + p.Sea.Lift - p.Deep * Ease(p.Down) - p.Look.Under);
            return m;
        }

        private void Put(Piece p, MyReplicationServer net)
        {
            if (p == null) return;
            Frame(p.Sea, p.I, p.J, out p.X, out p.Up, out p.Z);
            if (p.Grid == null || p.Grid.Closed || p.Grid.MarkedForClose) return;    // Plan replaces it
            if ((_tick & 1) == 0)
            {
                var m = Matrix(p);
                p.Grid.PositionComp.SetWorldMatrix(ref m, null, false, true, true, true);
            }
            // a grid without a body never tells the players' games by itself that it moved
            if (net == null) return;
            if (p.Net == null)
            {
                var r = MyExternalReplicable.FindByObject(p.Grid);
                if (r != null) p.Net = r.PhysicsSync;
            }
            if (p.Net != null) net.AddToDirtyGroups(p.Net);
        }

        // ---------------------------------------------------------------- twice a second: what is needed where

        private void Plan()
        {
            var why = WhyNot();
            if (why != _why)
            {
                _info("GwWater: waves " + (why == null ? "ON (" + S.WaveSize + ")." : "off: " + why + "."));
                _why = why;
            }
            if (_why != null)
            {
                foreach (var s in _seas) Retire(s.Sheet);
                foreach (var c in _crowds) Retire(c.Patch);
                _seas.Clear(); _crowds.Clear();
                Refresh();
                return;
            }
            double side, height;
            Reach(out side, out height);
            Gather(height);
            Seas();
            Crowds();
            for (int i = _crowds.Count - 1; i >= 0; i--)
            {
                var c = _crowds[i];
                if (_tick - c.Seen > KeepTicks || !_seas.Contains(c.Sea)) { Retire(c.Patch); _crowds.RemoveAt(i); continue; }
                PlanPatch(c);
            }
            for (int i = _seas.Count - 1; i >= 0; i--)
            {
                var s = _seas[i];
                if (_tick - s.Seen > KeepTicks) { Retire(s.Sheet); _seas.RemoveAt(i); continue; }
                PlanSheet(s, side);
            }
            Refresh();
        }

        // The patches that lift ships: a new list, because other threads may be reading the old one.
        private void Refresh()
        {
            var near = new List<Piece>();
            double top = 0;
            foreach (var c in _crowds) { near.Add(c.Patch.Shown); near.Add(c.Patch.Next); }
            foreach (var p in _leaving) near.Add(p.Next);
            near.RemoveAll(p => p == null || p.Far);
            foreach (var p in near) top = Math.Max(top, p.Look.Top - _mid + 1);
            _near = near.ToArray();
            Highest = top;
        }

        private void Gather(double height)
        {
            _viewers.Clear();
            _players.Clear();
            MyAPIGateway.Players.GetPlayers(_players);
            foreach (var p in _players)
            {
                if (p == null || p.IsBot || p.Controller == null || p.Controller.ControlledEntity == null || p.Controller.ControlledEntity.Entity == null) continue;
                var e = p.Controller.ControlledEntity.Entity;
                var top = e.GetTopMostParent();
                Add(new Viewer { At = e.GetPosition(), Speed = top == null || top.Physics == null ? Vector3D.Zero : (Vector3D)top.Physics.LinearVelocity }, height);
            }
            _players.Clear();
            foreach (var v in Pretend) Add(v, height);
        }

        private void Add(Viewer v, double height)
        {
            if (!v.At.IsValid() || !v.Speed.IsValid()) return;
            v.Ocean = _e.OceanAt(v.At);
            if (v.Ocean == null || v.Ocean.DryZoneAt(v.At) != null) return;
            v.Height = v.Ocean.Calm(v.At, null);
            if (v.Height < height && v.Height > -TopDepth * 2) _viewers.Add(v);
        }

        private void Seas()
        {
            foreach (var s in _seas) { s.Focus = s.Focus * 1e-6; s.Height = -1000; }
            foreach (var v in _viewers)
            {
                var dir = Vector3D.Normalize(v.At - v.Ocean.Center);
                Sea best = null;
                double near = Math.Cos(SameSea / v.Ocean.SeaRadius);
                foreach (var s in _seas)
                {
                    double d = s.Ocean == v.Ocean.Id ? Vector3D.Dot(dir, Vector3D.Normalize(s.Focus)) : -1;
                    if (d > near) { near = d; best = s; }
                }
                if (best == null)
                {
                    if (_seas.Count >= MaxSeas) continue;
                    int index = 0;
                    while (_seas.Exists(x => x.Index == index)) index++;
                    best = new Sea { Ocean = v.Ocean.Id, Center = v.Ocean.Center, Index = index, A = dir, W = Wind(v.Ocean, dir), Height = -1000 };
                    _seas.Add(best);
                }
                best.Seen = _tick;
                best.Focus += dir;
                best.Height = Math.Max(best.Height, v.Height);
                best.Center = v.Ocean.Center;
                best.Radius = v.Ocean.SeaRadius;
                best.Base = Base;
            }
            foreach (var s in _seas)
            {
                s.Focus = Vector3D.Normalize(s.Focus);
                // keep cell 0,0 near the players: far from it the cells no longer fit the flat pieces exactly
                double fi, fj;
                Where(s, s.Focus, out fi, out fj);
                int i = Math.Abs(fi) < 2 ? 0 : (int)Math.Round(fi), j = Math.Abs(fj) < 2 ? 0 : (int)Math.Round(fj);
                if (i == 0 && j == 0) continue;
                Vector3D x, up, z;
                Frame(s, i, j, out x, out up, out z);
                s.A = up; s.W = x;
                foreach (var p in PiecesOf(s)) { p.I -= i; p.J -= j; }
            }
        }

        private IEnumerable<Piece> PiecesOf(Sea s)
        {
            if (s.Sheet.Shown != null) yield return s.Sheet.Shown;
            if (s.Sheet.Next != null) yield return s.Sheet.Next;
            foreach (var c in _crowds)
            {
                if (c.Patch.Shown != null && c.Patch.Shown.Sea == s) yield return c.Patch.Shown;
                if (c.Patch.Next != null && c.Patch.Next.Sea == s) yield return c.Patch.Next;
            }
            foreach (var p in _leaving) if (p.Next != null && p.Next.Sea == s) yield return p.Next;
        }

        // Waves roll towards the nearest shore; far out they follow a wind that is the same everywhere.
        private Vector3D Wind(WaterEngine.Ocean o, Vector3D dir)
        {
            var east = Vector3D.Cross(Math.Abs(dir.Y) < 0.95 ? Vector3D.Up : Vector3D.Right, dir);
            east.Normalize();
            var north = Vector3D.Cross(dir, east);
            var land = Vector3D.Zero;
            for (int k = 0; k < 16; k++)
            {
                double a = k * Math.PI / 8;
                var way = east * Math.Cos(a) + north * Math.Sin(a);
                foreach (var m in new[] { 300.0, 800.0, 1600.0 })
                    land += way * MathHelper.Clamp(_e.TerrainHeight(o, Vector3D.Normalize(dir + way * (m / o.SeaRadius))), -80, 40) / 24;
            }
            return Vector3D.Normalize(land.Length() > 8 ? land : east * 0.8 + north * 0.6);
        }

        private void Crowds()
        {
            foreach (var c in _crowds) c.Count = 0;
            var sums = new Dictionary<Crowd, Vector3D[]>();
            foreach (var v in _viewers)
            {
                if (v.Height > TopHeight || v.Height < -TopDepth || v.Speed.LengthSquared() > TopSpeed * TopSpeed) continue;
                Crowd best = null;
                double near = SameCrowd;
                foreach (var c in _crowds)
                {
                    double d = c.Ocean.Id == v.Ocean.Id ? Vector3D.Distance(c.Middle, v.At) : 1e9;
                    if (d < near) { near = d; best = c; }
                }
                if (best == null)
                {
                    if (_crowds.Count >= S.WavePatches) continue;
                    var sea = Nearest(v.Ocean.Id, Vector3D.Normalize(v.At - v.Ocean.Center));
                    if (sea == null) continue;
                    best = new Crowd { Ocean = v.Ocean, Sea = sea, Middle = v.At };
                    _crowds.Add(best);
                }
                Vector3D[] sum;
                if (!sums.TryGetValue(best, out sum)) { sum = new Vector3D[2]; sums[best] = sum; }
                sum[0] += v.At; sum[1] += v.Speed;
                best.Count++;
                best.Seen = _tick;
                best.Ocean = v.Ocean;
            }
            foreach (var kv in sums) { kv.Key.Middle = kv.Value[0] / kv.Key.Count; kv.Key.Speed = kv.Value[1] / kv.Key.Count; }
            // two crowds that met become one
            for (int i = _crowds.Count - 1; i > 0; i--)
                for (int k = 0; k < i; k++)
                    if (_crowds[i].Count > 0 && _crowds[k].Count > 0 && Vector3D.Distance(_crowds[i].Middle, _crowds[k].Middle) < SameCrowd * 0.6)
                    {
                        Retire(_crowds[i].Patch);
                        _crowds.RemoveAt(i);
                        break;
                    }
            // a crowd that sailed out of its stretch of sea goes over to the next one
            foreach (var c in _crowds)
            {
                var dir = Vector3D.Normalize(c.Middle - c.Ocean.Center);
                if (_seas.Contains(c.Sea) && c.Sea.Ocean == c.Ocean.Id && Vector3D.Dot(dir, c.Sea.Focus) > Math.Cos(SameSea * 1.25 / c.Ocean.SeaRadius)) continue;
                c.Sea = Nearest(c.Ocean.Id, dir) ?? c.Sea;
            }
        }

        private Sea Nearest(long ocean, Vector3D dir)
        {
            Sea best = null;
            double most = 0.9;
            foreach (var s in _seas)
            {
                double d = s.Ocean == ocean ? Vector3D.Dot(dir, s.Focus) : -1;
                if (d > most && Math.Acos(Math.Min(1, d)) * s.Radius < SameSea * 1.5) { most = d; best = s; }
            }
            return best;
        }

        // How deep the sea is around a crowd: calm waves near a shore, no patch far inland.
        private void Sound(Crowd c)
        {
            if (_tick - c.Looked < 120) return;
            c.Looked = _tick;
            var up = Vector3D.Normalize(c.Middle - c.Ocean.Center);
            var side = Vector3D.CalculatePerpendicularVector(up);
            var other = Vector3D.Cross(up, side);
            double high = -1e9, low = 1e9;
            for (int k = 0; k < 17; k++)
            {
                double a = k * Math.PI / 4, m = k == 16 ? 0 : k < 8 ? 150 : 300;
                double h = _e.TerrainHeight(c.Ocean, Vector3D.Normalize(up + (side * Math.Cos(a) + other * Math.Sin(a)) * (m / c.Ocean.SeaRadius)));
                high = Math.Max(high, h); low = Math.Min(low, h);
            }
            c.Land = low > 6;
            c.Shallow = S.WaveShoreDepth > 0 && high > -S.WaveShoreDepth - (c.Shallow ? 4 : 0);
        }

        private Look LookOf(string name) { return _looks.Find(x => x.Name == name) ?? _looks[1]; }

        private void PlanPatch(Crowd c)
        {
            var p = c.Patch;
            Lost(p);
            Sound(c);
            if (c.Land)
            {
                if (p.Shown != null || p.Next != null) { Retire(p); c.Patch = new Pair(); }
                return;
            }
            if (c.Count == 0 || p.Step != 0) return;
            var s = c.Sea;
            var look = LookOf(c.Shallow ? "calm" : S.WaveSize);
            // a little ahead of a moving ship, so it does not run out of its waves
            var up = Vector3D.Normalize(c.Middle - s.Center);
            var ahead = c.Speed - up * Vector3D.Dot(c.Speed, up);
            double far = ahead.Length() * 4;
            var spot = Vector3D.Normalize(c.Middle - s.Center + (far > 160 ? ahead * (160 / far * 4) : ahead * 4));
            double i, j;
            Where(s, spot, out i, out j);
            if (p.Shown != null && p.Shown.Look == look && p.Shown.Sea == s)
            {
                double di = (p.Shown.I - i) * Cell, dj = (p.Shown.J - j) * Cell;
                if (di * di + dj * dj < 170 * 170) return;
            }
            // the waves carry a patch along, so the next one starts a little upstream
            int ni = (int)Math.Round(i - 40.0 / Cell), nj = (int)Math.Round(j);
            if (p.Shown != null && p.Shown.Look == look && p.Shown.Sea == s && p.Shown.I == ni && p.Shown.J == nj) return;
            if (OverPit(c.Ocean, s, ni, nj, Rim)) return;
            Start(p, s, look, ni, nj);
        }

        private void PlanSheet(Sea s, double side)
        {
            var p = s.Sheet;
            Lost(p);
            if (p.Step != 0) return;
            var o = OceanOf(s.Ocean);
            if (o == null) return;
            var look = LookOf(S.WaveSize);
            double i, j;
            Where(s, s.Focus, out i, out j);
            // out of the way of the three deep pits that have no sea: a sheet would lie over them like a lid
            var spot = s.Focus;
            foreach (var z in o.Zones)
            {
                if (!z.Active) continue;
                double need = (z.RadiusMeters + SheetSize + 300) / s.Radius, have = Math.Acos(MathHelper.Clamp(Vector3D.Dot(spot, z.Dir), -1, 1));
                if (have >= need) continue;
                var away = spot - z.Dir * Vector3D.Dot(spot, z.Dir);
                if (away.LengthSquared() < 1e-12) { spot = z.Dir; break; }
                away.Normalize();
                spot = z.Dir * Math.Cos(need) + away * Math.Sin(need);
            }
            double ti, tj;
            Where(s, spot, out ti, out tj);
            double aside = Math.Sqrt((ti - i) * (ti - i) + (tj - j) * (tj - j)) * Cell;
            bool room = aside < side * 0.7;
            if (p.Shown != null)
            {
                double di = (p.Shown.I - i) * Cell, dj = (p.Shown.J - j) * Cell;
                bool pit = OverPit(o, s, p.Shown.I, p.Shown.J, SheetSize);
                if (di * di + dj * dj < side * side * 0.8 && p.Shown.Look == look && !pit) return;
                if (!room)
                {
                    if (pit || di * di + dj * dj > side * side) Sink(p);
                    return;
                }
            }
            if (!room) return;
            int ni = (int)Math.Round(ti - (aside > 1 ? 0 : side * 0.4 / Cell)), nj = (int)Math.Round(tj);
            if (p.Shown != null && p.Shown.Look == look && p.Shown.I == ni && p.Shown.J == nj) return;
            if (OverPit(o, s, ni, nj, SheetSize)) return;
            Start(p, s, look, ni, nj);
        }

        private WaterEngine.Ocean OceanOf(long id)
        {
            foreach (var o in _e.OceansNow) if (o.Id == id) return o;
            return null;
        }

        private static bool OverPit(WaterEngine.Ocean o, Sea s, int i, int j, double size)
        {
            Vector3D x, up, z;
            Frame(s, i, j, out x, out up, out z);
            foreach (var pit in o.Zones)
                if (pit.Active && Math.Acos(MathHelper.Clamp(Vector3D.Dot(up, pit.Dir), -1, 1)) * s.Radius < pit.RadiusMeters + size) return true;
            return false;
        }

        // ---------------------------------------------------------------- pieces

        // Brings a piece to a new cell, out of sight, and lets it come up there.
        private void Start(Pair p, Sea s, Look look, int i, int j)
        {
            bool fresh = p.Next == null || p.Next.Look != look || p.Next.Sea != s;
            if (fresh)
            {
                Remove(p.Next);
                p.Next = Spawn(s, look, p == s.Sheet, i, j);
                if (p.Next == null) return;
            }
            p.Next.I = i; p.Next.J = j;
            p.Next.Down = 1;
            p.Step = 1;
            p.Until = _tick + (fresh ? NewTicks : SettleTicks);
        }

        private Piece Spawn(Sea s, Look look, bool far, int i, int j)
        {
            var p = new Piece { Sea = s, Look = look, Far = far, I = i, J = j, Deep = far ? 1.5 : look.Top + 1.2 };
            Frame(s, i, j, out p.X, out p.Up, out p.Z);
            var m = Matrix(p);
            var ob = new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = MyCubeSize.Large, IsStatic = false,       // players' games never move a station
                DisplayName = "GW waves (the sea, leave it)",
                PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled,
                PositionAndOrientation = new MyPositionAndOrientation(m.Translation, m.Forward, m.Up),
                CreatePhysics = false, Immune = true, DestructibleBlocks = false, Editable = false, GridGeneralDamageModifier = 0,
                DampenersEnabled = false, IsPowered = false
            };
            ob.CubeBlocks.Add(new MyObjectBuilder_CubeBlock { SubtypeName = far ? look.Far : look.Near, Min = new SerializableVector3I(0, 0, 0) });
            var g = MyEntities.CreateFromObjectBuilderAndAdd(ob, false) as MyCubeGrid;
            if (g == null || g.BlocksCount != 1) throw new InvalidOperationException("the game did not make the block " + (far ? look.Far : look.Near));
            g.Save = false;
            p.Grid = g;
            Spawned++;
            return p;
        }

        private static bool Gone(Piece p) { return p != null && (p.Grid == null || p.Grid.Closed || p.Grid.MarkedForClose); }

        // Somebody deleted a piece (an admin tool or a clean-up plugin): start again, but not for ever.
        private void Lost(Pair p)
        {
            if (!Gone(p.Shown) && !Gone(p.Next)) return;
            Drop(p);
            if (_tick - _lostFrom > 36000) { _lostFrom = _tick; _lost = 0; }
            if (++_lost <= 20) return;
            _faults = 5;
            _info("GwWater: something on this server keeps deleting the waves. They stay off until a restart.");
        }

        // It goes down and nothing takes its place.
        private static void Sink(Pair p)
        {
            p.Next = p.Shown;
            p.Shown = null;
            p.Step = 3;
        }

        private static void Remove(Piece p) { if (p != null && p.Grid != null && !p.Grid.Closed && !p.Grid.MarkedForClose) p.Grid.Close(); }

        private static void Drop(Pair p)
        {
            Remove(p.Shown); Remove(p.Next);
            p.Shown = p.Next = null;
            p.Step = 0;
        }

        // Nobody needs these any more: what is shown goes down before it is taken away.
        private void Retire(Pair p)
        {
            if (p.Step == 3) { Remove(p.Next); p.Next = null; }
            else if (p.Shown != null || p.Step != 2) Remove(p.Next);
            else p.Shown = p.Next;
            p.Next = null;
            if (p.Shown == null) return;
            var last = new Pair { Once = true, Shown = p.Shown };
            Sink(last);
            _leaving.Add(last);
            p.Shown = null;
            p.Step = 0;
        }

        private void Forget() { _seas.Clear(); _crowds.Clear(); _leaving.Clear(); _near = new Piece[0]; Highest = 0; }

        public void Clear()
        {
            foreach (var s in _seas) Drop(s.Sheet);
            foreach (var c in _crowds) Drop(c.Patch);
            foreach (var p in _leaving) Drop(p);
            Forget();
        }

        // ---------------------------------------------------------------- text

        public string StatusText()
        {
            if (!S.Waves) return "Waves: off.";
            if (_why == "") return "Waves: starting.";
            if (_why != null) return "Waves: can't be shown, " + _why + ".";
            int sheets = 0, shallow = 0;
            foreach (var s in _seas) if (s.Sheet.Shown != null) sheets++;
            foreach (var c in _crowds) if (c.Shallow) shallow++;
            return string.Format(CultureInfo.InvariantCulture, "Waves: ON, {0}, around {1} group{2} of players{3}, {4} far sea{5}.",
                S.WaveSize, _crowds.Count, _crowds.Count == 1 ? "" : "s", shallow > 0 ? " (" + shallow + " near a shore: calm)" : "", sheets, sheets == 1 ? "" : "s");
        }

        // CI only: every piece there is.
        public IEnumerable<MyCubeGrid> Grids()
        {
            foreach (var s in _seas) foreach (var p in PiecesOf(s)) yield return p.Grid;
            foreach (var p in _leaving) if (p.Next != null && !_seas.Contains(p.Next.Sea)) yield return p.Next.Grid;
        }

        public string Describe()
        {
            var t = "";
            foreach (var s in _seas)
                foreach (var p in PiecesOf(s))
                    t += string.Format(CultureInfo.InvariantCulture, "{0}{1} {2},{3} down {4:0.00}", t.Length > 0 ? "; " : "", p.Far ? p.Look.Far : p.Look.Near, p.I, p.J, p.Down);
            return t;
        }
    }
}
