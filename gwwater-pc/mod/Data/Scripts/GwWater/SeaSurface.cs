// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using VRageMath;

namespace GoldensWasteland.Water
{
    // The exact shape of the visible water surface.
    //
    // The planet draws its sea as a "cloud layer" at sea level using Models/GW/GW_SeaSphere.mwm, a sphere
    // made of about 4000 flat triangles. In the middle of each triangle the water sits a little below a
    // perfect sphere (up to ~150 m on this planet). So the script reads the same model from the mod and
    // floats things on exactly the triangles players see.
    public class SeaSurface
    {
        public int TriangleCount { get { return _n.Length; } }

        private Vector3D[] _n;    // outward unit normal per triangle (unit-sphere space)
        private double[] _d;      // plane offset: dot(n, x) = d for points on the triangle
        private Vector3D[] _a, _b, _c;
        private List<int>[] _cells;
        private const int Res = 32; // cube-map cells per face edge for the lookup table

        public static SeaSurface FromMwm(byte[] data)
        {
            Vector3D[] verts; int[] idx;
            ReadMwm(data, out verts, out idx);
            var s = new SeaSurface();
            s.Build(verts, idx);
            return s;
        }

        // 1.6: true when the model is a plain ball of small triangles: then there is nothing to look up, the sea is a sphere.
        // size: how large (1 = the planet's sea level), halfway between the corners and the middles of its triangles.
        // top: how large at the highest corner.
        public static bool IsRound(byte[] data, out double size, out double top)
        {
            Vector3D[] v; int[] t;
            ReadMwm(data, out v, out t);
            double low = double.MaxValue;
            top = 0;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3D a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                top = Math.Max(top, Math.Max(a.Length(), Math.Max(b.Length(), c.Length())));
                low = Math.Min(low, ((a + b + c) / 3).Length());
            }
            size = (low + top) / 2;
            return top - low < 5e-5;         // 3 m on a planet of 120 km
        }

        // ---- reading the model file (Space Engineers .mwm: a tag index, then tagged sections).
        // Parsed by hand from bytes, because mod scripts may not use streams.

        private class Cursor
        {
            public byte[] Data; public int Pos;
            public int Int()
            {
                if (Pos + 4 > Data.Length) throw new Exception("model file is cut short");
                int v = Data[Pos] | (Data[Pos + 1] << 8) | (Data[Pos + 2] << 16) | (Data[Pos + 3] << 24);
                Pos += 4; return v;
            }
            public ushort UShort()
            {
                if (Pos + 2 > Data.Length) throw new Exception("model file is cut short");
                int v = Data[Pos] | (Data[Pos + 1] << 8);
                Pos += 2; return (ushort)v;
            }
            // .NET BinaryWriter string: 7-bit encoded length, then UTF-8 bytes (tag names are ASCII)
            public string Str()
            {
                int len = 0, shift = 0;
                while (true)
                {
                    if (Pos >= Data.Length || shift > 28) throw new Exception("bad string in model file");
                    byte b = Data[Pos++];
                    len |= (b & 0x7f) << shift;
                    if ((b & 0x80) == 0) break;
                    shift += 7;
                }
                if (len < 0 || Pos + len > Data.Length) throw new Exception("bad string in model file");
                var chars = new char[len];
                for (int i = 0; i < len; i++) chars[i] = (char)Data[Pos + i];
                Pos += len;
                return new string(chars);
            }
        }

        public static void ReadMwm(byte[] data, out Vector3D[] verts, out int[] indices)
        {
            var r = new Cursor { Data = data, Pos = 0 };
            r.Str();                       // "Debug"
            int dbg = r.Int();
            for (int i = 0; i < dbg; i++) r.Str();
            int tags = r.Int();
            var offsets = new Dictionary<string, int>();
            for (int i = 0; i < tags; i++)
            {
                var name = r.Str();
                offsets[name] = r.Int();
            }
            if (!offsets.ContainsKey("Vertices") || !offsets.ContainsKey("MeshParts"))
                throw new Exception("model has no Vertices/MeshParts");

            r.Pos = offsets["Vertices"];
            r.Str();
            int nv = r.Int();
            if (nv <= 0 || nv > 1000000) throw new Exception("bad vertex count " + nv);
            verts = new Vector3D[nv];
            for (int i = 0; i < nv; i++)
            {
                double x = Half(r.UShort()), y = Half(r.UShort()), z = Half(r.UShort()), w = Half(r.UShort());
                if (w == 0) w = 1;
                verts[i] = new Vector3D(x * w, y * w, z * w);
            }

            r.Pos = offsets["MeshParts"];
            r.Str();
            int parts = r.Int();
            if (parts < 1) throw new Exception("model has no mesh parts");
            r.Int();                        // material hash
            int ni = r.Int();
            if (ni <= 0 || ni % 3 != 0 || ni > 3000000) throw new Exception("bad index count " + ni);
            indices = new int[ni];
            for (int i = 0; i < ni; i++)
            {
                indices[i] = r.Int();
                if (indices[i] < 0 || indices[i] >= nv) throw new Exception("bad index");
            }
        }

        // IEEE 754 half -> double (the model stores positions as 16-bit floats).
        public static double Half(ushort h)
        {
            int sign = (h >> 15) & 1, exp = (h >> 10) & 0x1f, man = h & 0x3ff;
            double v;
            if (exp == 0) v = man / 1024.0 * Math.Pow(2, -14);
            else if (exp == 31) v = man == 0 ? double.PositiveInfinity : double.NaN;
            else v = (1 + man / 1024.0) * Math.Pow(2, exp - 15);
            return sign == 1 ? -v : v;
        }

        // ---- lookup table

        private void Build(Vector3D[] v, int[] idx)
        {
            int nt = idx.Length / 3;
            var n = new List<Vector3D>(); var d = new List<double>();
            var a = new List<Vector3D>(); var b = new List<Vector3D>(); var c = new List<Vector3D>();
            for (int t = 0; t < nt; t++)
            {
                Vector3D p0 = v[idx[3 * t]], p1 = v[idx[3 * t + 1]], p2 = v[idx[3 * t + 2]];
                var nn = Vector3D.Cross(p1 - p0, p2 - p0);
                double len = nn.Length();
                if (len < 1e-12) continue; // degenerate (pole caps can have these)
                nn /= len;
                double dd = Vector3D.Dot(nn, p0);
                if (dd < 0) { nn = -nn; dd = -dd; }
                n.Add(nn); d.Add(dd); a.Add(p0); b.Add(p1); c.Add(p2);
            }
            if (n.Count == 0) throw new Exception("model has no triangles");
            _n = n.ToArray(); _d = d.ToArray(); _a = a.ToArray(); _b = b.ToArray(); _c = c.ToArray();

            _cells = new List<int>[6 * Res * Res];
            for (int i = 0; i < _cells.Length; i++) _cells[i] = new List<int>();
            var cellDir = new Vector3D[_cells.Length];
            double rcMax = 0;
            for (int i = 0; i < _cells.Length; i++)
            {
                int face = i / (Res * Res), j = (i / Res) % Res, k = i % Res;
                var center = CellPoint(face, (j + 0.5) / Res * 2 - 1, (k + 0.5) / Res * 2 - 1);
                cellDir[i] = center;
                for (int q = 0; q < 4; q++)
                {
                    var corner = CellPoint(face, (double)(j + (q & 1)) / Res * 2 - 1, (double)(k + (q >> 1)) / Res * 2 - 1);
                    rcMax = Math.Max(rcMax, Math.Acos(MathHelper.Clamp(Vector3D.Dot(center, corner), -1, 1)));
                }
            }
            for (int t = 0; t < _n.Length; t++)
            {
                var cen = Vector3D.Normalize(_a[t] + _b[t] + _c[t]);
                double tr = 0;
                tr = Math.Max(tr, Math.Acos(MathHelper.Clamp(Vector3D.Dot(cen, Vector3D.Normalize(_a[t])), -1, 1)));
                tr = Math.Max(tr, Math.Acos(MathHelper.Clamp(Vector3D.Dot(cen, Vector3D.Normalize(_b[t])), -1, 1)));
                tr = Math.Max(tr, Math.Acos(MathHelper.Clamp(Vector3D.Dot(cen, Vector3D.Normalize(_c[t])), -1, 1)));
                double limit = Math.Cos(Math.Min(Math.PI, tr + rcMax + 1e-3));
                for (int i = 0; i < _cells.Length; i++)
                    if (Vector3D.Dot(cen, cellDir[i]) >= limit) _cells[i].Add(t);
            }
        }

        private static Vector3D CellPoint(int face, double u, double v)
        {
            Vector3D p;
            switch (face)
            {
                case 0: p = new Vector3D(1, u, v); break;
                case 1: p = new Vector3D(-1, u, v); break;
                case 2: p = new Vector3D(u, 1, v); break;
                case 3: p = new Vector3D(u, -1, v); break;
                case 4: p = new Vector3D(u, v, 1); break;
                default: p = new Vector3D(u, v, -1); break;
            }
            return Vector3D.Normalize(p);
        }

        private int CellOf(Vector3D dir)
        {
            double ax = Math.Abs(dir.X), ay = Math.Abs(dir.Y), az = Math.Abs(dir.Z);
            int face; double u, v;
            if (ax >= ay && ax >= az) { face = dir.X > 0 ? 0 : 1; u = dir.Y / ax; v = dir.Z / ax; }
            else if (ay >= az) { face = dir.Y > 0 ? 2 : 3; u = dir.X / ay; v = dir.Z / ay; }
            else { face = dir.Z > 0 ? 4 : 5; u = dir.X / az; v = dir.Y / az; }
            int j = Math.Min(Res - 1, Math.Max(0, (int)((u + 1) * 0.5 * Res)));
            int k = Math.Min(Res - 1, Math.Max(0, (int)((v + 1) * 0.5 * Res)));
            return face * Res * Res + j * Res + k;
        }

        private bool Inside(int t, Vector3D dir)
        {
            const double eps = -1e-9;
            double s1 = Vector3D.Dot(dir, Vector3D.Cross(_a[t], _b[t]));
            double s2 = Vector3D.Dot(dir, Vector3D.Cross(_b[t], _c[t]));
            double s3 = Vector3D.Dot(dir, Vector3D.Cross(_c[t], _a[t]));
            return (s1 >= eps && s2 >= eps && s3 >= eps) || (s1 <= -eps && s2 <= -eps && s3 <= -eps);
        }

        // The water plane under a direction from the planet centre (unit-sphere space):
        // a point x (in planet radii) is on the water when dot(normal, x) == offset.
        public bool PlaneAt(Vector3D dir, ref int hint, out Vector3D normal, out double offset)
        {
            if (hint >= 0 && hint < _n.Length && Inside(hint, dir))
            {
                normal = _n[hint]; offset = _d[hint]; return true;
            }
            var list = _cells[CellOf(dir)];
            for (int i = 0; i < list.Count; i++)
            {
                int t = list[i];
                if (Vector3D.Dot(_n[t], dir) <= 0) continue;
                if (!Inside(t, dir)) continue;
                hint = t; normal = _n[t]; offset = _d[t]; return true;
            }
            normal = dir; offset = 1; return false;
        }

        // Water radius (in planet radii) straight above/below a direction. 1 = perfect sphere.
        public double RadiusAt(Vector3D dir)
        {
            int hint = -1; Vector3D n; double d;
            PlaneAt(dir, ref hint, out n, out d);
            double cos = Vector3D.Dot(n, dir);
            return cos > 1e-6 ? d / cos : 1;
        }
    }
}
