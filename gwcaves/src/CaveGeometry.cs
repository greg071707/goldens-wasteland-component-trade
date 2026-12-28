// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;

namespace GwCaves
{
    // Pure maths, no game types, so the layout can be tested offline.
    // All positions are relative to the planet centre, in metres.
    public struct V3
    {
        public double X, Y, Z;
        public V3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static V3 operator *(V3 a, double s) { return new V3(a.X * s, a.Y * s, a.Z * s); }
        public static V3 operator *(double s, V3 a) { return new V3(a.X * s, a.Y * s, a.Z * s); }
        public static double Dot(V3 a, V3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public static V3 Cross(V3 a, V3 b) { return new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
        public double Length() { return Math.Sqrt(X * X + Y * Y + Z * Z); }
        public V3 Normalized() { var l = Length(); return l > 1e-12 ? this * (1.0 / l) : new V3(0, 1, 0); }
        public double[] ToArray() { return new[] { X, Y, Z }; }
        public static V3 From(double[] a) { return a == null || a.Length < 3 ? new V3() : new V3(a[0], a[1], a[2]); }
        public override string ToString() { return X.ToString("0") + "," + Y.ToString("0") + "," + Z.ToString("0"); }
    }

    // One carved shape. Kind 0 = chamber (ellipsoid with a flat floor), 1 = tunnel (capsule with a flat floor).
    public class Prim
    {
        public int Kind;
        public int System;      // index of the cave system it belongs to
        public double[] A;      // chamber: centre. tunnel: start of the axis
        public double[] B;      // tunnel: end of the axis
        public double[] U;      // "up" (away from the planet centre)
        public double[] E;      // chamber: east axis
        public double Rx, Ry, Rz; // chamber semi-axes (east, up, north). tunnel: Rx = radius
        public double Floor;    // chamber: floor is this far below the centre. tunnel: floor this far below the axis

        // Cached for speed (not saved).
        [NonSerialized] private bool _ready;
        [NonSerialized] private V3 _a, _b, _u, _e, _n, _ab;
        [NonSerialized] private double _abLen2;

        private void Ready()
        {
            if (_ready) return;
            _a = V3.From(A); _b = V3.From(B); _u = V3.From(U).Normalized();
            if (Kind == 0)
            {
                _e = V3.From(E).Normalized();
                _n = V3.Cross(_u, _e).Normalized();
            }
            else
            {
                _ab = _b - _a;
                _abLen2 = Math.Max(1e-9, V3.Dot(_ab, _ab));
            }
            _ready = true;
        }

        // Signed distance in metres: negative = inside the cave (air), positive = rock.
        public double Sdf(V3 p)
        {
            Ready();
            if (Kind == 0)
            {
                var d = p - _a;
                double qx = V3.Dot(d, _e), qy = V3.Dot(d, _u), qz = V3.Dot(d, _n);
                double ax = qx / Rx, ay = qy / Ry, az = qz / Rz;
                double k0 = Math.Sqrt(ax * ax + ay * ay + az * az);
                double bx = qx / (Rx * Rx), by = qy / (Ry * Ry), bz = qz / (Rz * Rz);
                double k1 = Math.Sqrt(bx * bx + by * by + bz * bz);
                double ell = k1 < 1e-12 ? -Math.Min(Rx, Math.Min(Ry, Rz)) : k0 * (k0 - 1.0) / k1;
                double floor = -Floor - qy; // > 0 below the floor = rock
                return Math.Max(ell, floor);
            }
            else
            {
                var ap = p - _a;
                double t = V3.Dot(ap, _ab) / _abLen2;
                if (t < 0) t = 0; else if (t > 1) t = 1;
                var q = _a + _ab * t;
                var qp = p - q;
                double cap = qp.Length() - Rx;
                double floor = -Floor - V3.Dot(qp, _u);
                return Math.Max(cap, floor);
            }
        }

        // A sphere that holds the whole shape: true if p is within (bound + margin).
        public bool Near(V3 p, double margin)
        {
            Ready();
            if (Kind == 0)
            {
                double r = Math.Max(Rx, Math.Max(Ry, Rz)) + margin;
                var d = p - _a;
                return V3.Dot(d, d) <= r * r;
            }
            var ap = p - _a;
            double t = V3.Dot(ap, _ab) / _abLen2;
            if (t < 0) t = 0; else if (t > 1) t = 1;
            var qp = p - (_a + _ab * t);
            double rr = Rx + margin;
            return V3.Dot(qp, qp) <= rr * rr;
        }

        public void Bounds(out V3 min, out V3 max)
        {
            Ready();
            if (Kind == 0)
            {
                double r = Math.Max(Rx, Math.Max(Ry, Rz));
                min = _a - new V3(r, r, r); max = _a + new V3(r, r, r);
            }
            else
            {
                min = new V3(Math.Min(_a.X, _b.X) - Rx, Math.Min(_a.Y, _b.Y) - Rx, Math.Min(_a.Z, _b.Z) - Rx);
                max = new V3(Math.Max(_a.X, _b.X) + Rx, Math.Max(_a.Y, _b.Y) + Rx, Math.Max(_a.Z, _b.Z) + Rx);
            }
        }

        // A point that must be air once carved (used to check the carving survived a restart).
        public V3 Probe()
        {
            Ready();
            if (Kind == 0) return _a - _u * (Floor * 0.5);
            return (_a + _b) * 0.5;
        }

        public double Volume()
        {
            if (Kind == 0)
            {
                // ellipsoid minus the part under the floor (spherical cap on the normalised sphere)
                double h = 1.0 - Floor / Ry; // cap height on a unit sphere
                double cap = Math.PI * h * h * (3 - h) / 3.0;
                return (4.0 / 3.0 * Math.PI - cap) * Rx * Ry * Rz;
            }
            double len = (V3.From(B) - V3.From(A)).Length();
            double c = Floor / Rx; // segment of a circle above the floor chord
            double area = Rx * Rx * (Math.PI - Math.Acos(c) + c * Math.Sqrt(1 - c * c));
            return area * len;
        }
    }

    public class CaveSystem
    {
        public string Name;
        public double[] Surface;            // surface point above the middle
        public List<double[]> Entrances = new List<double[]>();
        public List<double[]> Chambers = new List<double[]>(); // floor-centre of each chamber
        public int Large, Small, Tunnels;
    }

    public class CavePlan
    {
        public List<CaveSystem> Systems = new List<CaveSystem>();
        public List<Prim> Prims = new List<Prim>();
    }

    public interface ISurface
    {
        // Distance from the planet centre to the ground in this direction (unit vector).
        double SurfaceRadius(V3 dir);
        // True when a grid or player is within `meters` of this planet-relative point.
        bool Occupied(V3 p, double meters);
    }

    public class PlanSettings
    {
        public int Seed = 4242;
        public int CaveSystems = 14;
        public double SeaRadius;
        public int LargeMin = 1, LargeMax = 2, SmallMin = 3, SmallMax = 5;
        public double LargeRadiusMin = 45, LargeRadiusMax = 70, LargeHeightMin = 30, LargeHeightMax = 45;
        public double SmallRadiusMin = 14, SmallRadiusMax = 24, SmallHeightMin = 10, SmallHeightMax = 16;
        public double TunnelRadiusMin = 6, TunnelRadiusMax = 8;
        public int EntrancesMin = 2, EntrancesMax = 3;
        public double EntranceSlope = 0.3, MaxEntranceLength = 700;
        public double MinFloorAboveSea = 25, MinLandAboveSea = 120, RoofThickness = 20;
        public double SystemSpacing = 4000, SystemRadius = 450, KeepAwayFromGrids = 500;
    }

    public static class CavePlanner
    {
        private static readonly string[] Names =
        {
            "Ashfall Hollow", "Rattler's Den", "Hollow Crown", "Gutter Deep", "Saltbone Caverns", "The Undercroft",
            "Blackwater Vault", "Dustmaw", "Iron Throat", "Scorpion Warren", "Echo Halls", "Rustgut Pits",
            "Cinder Burrow", "Widowmaker Run", "Bonefire Grotto", "The Sump", "Lantern Hollows", "Dead Man's Cellar",
            "Smuggler's Belly", "Vulture Roost", "Gravel King's Hall", "The Long Dark", "Hushed Galleries", "Coyote Holes"
        };

        private static double Range(Random r, double a, double b) { return a + (b - a) * r.NextDouble(); }
        private static int RangeI(Random r, int a, int b) { return b <= a ? a : r.Next(a, b + 1); }

        private static V3 RandomDir(Random r)
        {
            double z = 2 * r.NextDouble() - 1, phi = 2 * Math.PI * r.NextDouble(), s = Math.Sqrt(1 - z * z);
            return new V3(s * Math.Cos(phi), z, s * Math.Sin(phi));
        }

        public static void Basis(V3 up, out V3 east, out V3 north)
        {
            var pole = Math.Abs(up.Y) > 0.95 ? new V3(1, 0, 0) : new V3(0, 1, 0);
            east = V3.Cross(pole, up).Normalized();
            north = V3.Cross(up, east).Normalized();
        }

        // Direction of the point `dx` m east and `dz` m north of `up` along the ground (small offsets).
        private static V3 Offset(V3 up, double R, double dx, double dz)
        {
            V3 e, n; Basis(up, out e, out n);
            return (up * R + e * dx + n * dz).Normalized();
        }

        private static double Arc(V3 a, V3 b, double R)
        {
            double c = Math.Max(-1, Math.Min(1, V3.Dot(a, b)));
            return Math.Acos(c) * R;
        }

        private class Chamber
        {
            public V3 Dir; public double FloorR, Rx, Rz, H; public bool Large;
            public V3 FloorPoint(double up) { return Dir * (FloorR + up); }
        }

        public static CavePlan Plan(PlanSettings s, ISurface surf, Action<string> log)
        {
            var rng = new Random(s.Seed);
            var plan = new CavePlan();
            var centres = new List<V3>();
            double R = s.SeaRadius;
            int tries = 0;
            while (plan.Systems.Count < s.CaveSystems && tries < 6000)
            {
                tries++;
                var d0 = RandomDir(rng);
                double alt = surf.SurfaceRadius(d0) - R;
                if (alt < s.MinLandAboveSea) continue;
                bool ok = true;
                foreach (var c in centres) if (Arc(c, d0, R) < s.SystemSpacing) { ok = false; break; }
                if (!ok) continue;
                for (int k = 0; k < 8 && ok; k++)
                {
                    double a = k * Math.PI / 4;
                    var d = Offset(d0, R, Math.Cos(a) * s.SystemRadius, Math.Sin(a) * s.SystemRadius);
                    if (surf.SurfaceRadius(d) - R < s.MinLandAboveSea * 0.5) ok = false;
                }
                if (!ok) continue;
                if (surf.Occupied(d0 * surf.SurfaceRadius(d0), s.KeepAwayFromGrids + s.SystemRadius)) continue;

                var sys = BuildSystem(s, surf, rng, d0, plan.Systems.Count, plan.Prims);
                if (sys == null) continue;
                sys.Name = Names[plan.Systems.Count % Names.Length] + (plan.Systems.Count >= Names.Length ? " " + (plan.Systems.Count / Names.Length + 1) : "");
                plan.Systems.Add(sys);
                centres.Add(d0);
                if (log != null) log("Cave system '" + sys.Name + "': " + sys.Large + " large + " + sys.Small + " small chambers, " +
                                     sys.Tunnels + " tunnels, " + sys.Entrances.Count + " entrances.");
            }
            return plan;
        }

        private static CaveSystem BuildSystem(PlanSettings s, ISurface surf, Random rng, V3 d0, int index, List<Prim> outPrims)
        {
            double R = s.SeaRadius;
            var prims = new List<Prim>();
            var chambers = new List<Chamber>();
            int nl = RangeI(rng, s.LargeMin, s.LargeMax), ns = RangeI(rng, s.SmallMin, s.SmallMax);
            for (int i = 0; i < nl + ns; i++)
            {
                bool large = i < nl;
                for (int t = 0; t < 40; t++)
                {
                    var ch = new Chamber { Large = large };
                    ch.Rx = large ? Range(rng, s.LargeRadiusMin, s.LargeRadiusMax) : Range(rng, s.SmallRadiusMin, s.SmallRadiusMax);
                    ch.Rz = ch.Rx * Range(rng, 0.7, 1.3);
                    ch.H = large ? Range(rng, s.LargeHeightMin, s.LargeHeightMax) : Range(rng, s.SmallHeightMin, s.SmallHeightMax);
                    double spread = (large ? 0.55 : 1.0) * s.SystemRadius;
                    double ang = rng.NextDouble() * 2 * Math.PI, dist = Math.Sqrt(rng.NextDouble()) * spread;
                    ch.Dir = Offset(d0, R, Math.Cos(ang) * dist, Math.Sin(ang) * dist);
                    double rmax = Math.Max(ch.Rx, ch.Rz);
                    bool clash = false;
                    foreach (var o in chambers)
                        if (Arc(o.Dir, ch.Dir, R) < rmax + Math.Max(o.Rx, o.Rz) + 30) { clash = true; break; }
                    if (clash) continue;
                    // Lowest ground over the chamber, so the roof never breaks out.
                    double surfMin = surf.SurfaceRadius(ch.Dir);
                    for (int k = 0; k < 8; k++)
                    {
                        double a = k * Math.PI / 4;
                        surfMin = Math.Min(surfMin, surf.SurfaceRadius(Offset(ch.Dir, R, Math.Cos(a) * (ch.Rx + 10), Math.Sin(a) * (ch.Rz + 10))));
                    }
                    double floorR = surfMin - s.RoofThickness - ch.H - Range(rng, 0, large ? 40 : 25);
                    if (floorR < R + s.MinFloorAboveSea) continue;
                    ch.FloorR = floorR;
                    chambers.Add(ch);
                    break;
                }
            }
            if (chambers.Count < 2 || !chambers[0].Large) return null;

            foreach (var ch in chambers)
            {
                double ry = ch.H / 1.4, floorOff = 0.4 * ry;
                V3 e, n; Basis(ch.Dir, out e, out n);
                double rot = rng.NextDouble() * Math.PI;
                var e2 = (e * Math.Cos(rot) + n * Math.Sin(rot)).Normalized();
                prims.Add(new Prim
                {
                    Kind = 0, System = index, A = ch.FloorPoint(floorOff).ToArray(), U = ch.Dir.ToArray(), E = e2.ToArray(),
                    Rx = ch.Rx, Ry = ry, Rz = ch.Rz, Floor = floorOff
                });
            }

            // Tunnels: minimum spanning tree over the chambers, plus one extra link for a loop.
            int m = chambers.Count;
            var edges = new List<Tuple<double, int, int>>();
            for (int i = 0; i < m; i++)
                for (int j = i + 1; j < m; j++)
                    edges.Add(Tuple.Create(Arc(chambers[i].Dir, chambers[j].Dir, R), i, j));
            edges.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            var parent = new int[m];
            for (int i = 0; i < m; i++) parent[i] = i;
            Func<int, int> find = null;
            find = x => parent[x] == x ? x : (parent[x] = find(parent[x]));
            var links = new List<Tuple<int, int>>();
            Tuple<int, int> extra = null;
            foreach (var ed in edges)
            {
                int a = find(ed.Item2), b = find(ed.Item3);
                if (a != b) { parent[a] = b; links.Add(Tuple.Create(ed.Item2, ed.Item3)); }
                else if (extra == null && m >= 4) extra = Tuple.Create(ed.Item2, ed.Item3);
            }
            if (extra != null) links.Add(extra);

            int tunnels = 0;
            foreach (var l in links)
            {
                var ca = chambers[l.Item1]; var cb = chambers[l.Item2];
                double r = Range(rng, s.TunnelRadiusMin, s.TunnelRadiusMax);
                var pa = ca.FloorPoint(r * 0.55); var pb = cb.FloorPoint(r * 0.55);
                double len = (pb - pa).Length();
                int segs = Math.Max(1, (int)Math.Ceiling(len / 120));
                var pts = new List<V3> { pa };
                for (int k = 1; k < segs; k++)
                {
                    double t = (double)k / segs;
                    var mid = pa + (pb - pa) * t;
                    var up = mid.Normalized();
                    V3 e, n; Basis(up, out e, out n);
                    mid = mid + e * Range(rng, -18, 18) + n * Range(rng, -18, 18);
                    double rad = mid.Length() + Range(rng, -5, 5);
                    double ceil = surf.SurfaceRadius(up) - r - 12;
                    if (rad > ceil) rad = ceil;
                    double floorMin = R + s.MinFloorAboveSea + r * 0.55;
                    if (rad < floorMin) rad = floorMin;
                    pts.Add(mid.Normalized() * rad);
                }
                pts.Add(pb);
                // Densify every ~30 m and keep each point under the ground, so the tunnel follows dips in the terrain.
                var fine = new List<V3> { pts[0] };
                for (int k = 0; k + 1 < pts.Count; k++)
                {
                    int sub = Math.Max(1, (int)Math.Ceiling((pts[k + 1] - pts[k]).Length() / 30));
                    for (int q = 1; q <= sub; q++)
                    {
                        var pt = pts[k] + (pts[k + 1] - pts[k]) * ((double)q / sub);
                        bool end = k + 1 == pts.Count - 1 && q == sub;
                        if (!end)
                        {
                            var up = pt.Normalized();
                            double rad = Math.Min(pt.Length(), surf.SurfaceRadius(up) - r - 12);
                            rad = Math.Max(rad, R + s.MinFloorAboveSea + r * 0.55);
                            pt = up * rad;
                        }
                        fine.Add(pt);
                    }
                }
                for (int k = 0; k + 1 < fine.Count; k++)
                    prims.Add(Tunnel(index, fine[k], fine[k + 1], r));
                tunnels++;
            }

            // Entrances: sloped tunnels from a chamber up to daylight.
            var sys = new CaveSystem { Surface = (d0 * surf.SurfaceRadius(d0)).ToArray(), Tunnels = tunnels };
            int want = RangeI(rng, s.EntrancesMin, s.EntrancesMax);
            var used = new List<V3>();
            for (int i = 0; i < want; i++)
            {
                var ch = chambers[i % chambers.Count];
                for (int t = 0; t < 16; t++)
                {
                    double r = Range(rng, s.TunnelRadiusMin, s.TunnelRadiusMax);
                    double ang = rng.NextDouble() * 2 * Math.PI;
                    var pts = EntranceWalk(s, surf, ch, ang, r);
                    if (pts == null) continue;
                    var exit = pts[pts.Count - 1];
                    bool close = false;
                    foreach (var u in used) if ((u - exit).Length() < 150) { close = true; break; }
                    if (close) continue;
                    if (surf.Occupied(exit, s.KeepAwayFromGrids)) continue;
                    for (int k = 0; k + 1 < pts.Count; k++) prims.Add(Tunnel(index, pts[k], pts[k + 1], r));
                    used.Add(exit);
                    sys.Entrances.Add((exit.Normalized() * surf.SurfaceRadius(exit.Normalized())).ToArray());
                    break;
                }
            }
            if (sys.Entrances.Count == 0) return null;

            foreach (var ch in chambers)
            {
                sys.Chambers.Add(ch.FloorPoint(1).ToArray());
                if (ch.Large) sys.Large++; else sys.Small++;
            }
            outPrims.AddRange(prims);
            return sys;
        }

        private static Prim Tunnel(int sys, V3 a, V3 b, double r)
        {
            return new Prim
            {
                Kind = 1, System = sys, A = a.ToArray(), B = b.ToArray(), U = ((a + b) * 0.5).Normalized().ToArray(),
                Rx = r, Floor = r * 0.55
            };
        }

        // Walks outwards from a chamber, climbing at EntranceSlope, until the tunnel reaches the ground.
        private static List<V3> EntranceWalk(PlanSettings s, ISurface surf, Chamber ch, double ang, double r)
        {
            double R = s.SeaRadius;
            double step = 10;
            double axis0 = ch.FloorR + r * 0.55;
            var pts = new List<V3> { ch.Dir * axis0 };
            double lastKept = 0;
            for (double d = step; d <= s.MaxEntranceLength; d += step)
            {
                var dir = Offset(ch.Dir, R, Math.Cos(ang) * d, Math.Sin(ang) * d);
                double axis = axis0 + Math.Max(0, d - Math.Max(ch.Rx, ch.Rz) * 0.6) * s.EntranceSlope;
                double ground = surf.SurfaceRadius(dir);
                if (axis + r * 0.45 >= ground)
                {
                    if (ground < R + 3) return null; // would open into the sea
                    if (d < Math.Max(ch.Rx, ch.Rz)) return null; // chamber is too close to daylight here
                    // Punch through: carry on a little above ground.
                    var exitDir = Offset(ch.Dir, R, Math.Cos(ang) * (d + 25), Math.Sin(ang) * (d + 25));
                    pts.Add(dir * axis);
                    pts.Add(exitDir * Math.Max(axis + 25 * s.EntranceSlope, surf.SurfaceRadius(exitDir) + r * 0.6));
                    return pts;
                }
                if (d - lastKept >= 60) { pts.Add(dir * axis); lastKept = d; }
            }
            return null;
        }
    }
}
