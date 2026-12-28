// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using VRageMath;

namespace OilModelMaker
{
    /// <summary>A simple triangle mesh with one index list per material. Every face is written double-sided.</summary>
    public class Mesh
    {
        public readonly List<Vector3> Pos = new List<Vector3>();
        public readonly List<Vector3> Nrm = new List<Vector3>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        public readonly Dictionary<string, List<int>> Parts = new Dictionary<string, List<int>>();
        /// <summary>Distance detail levels (distance in metres, model name), from make_lods.py.</summary>
        public readonly List<KeyValuePair<float, string>> Lods = new List<KeyValuePair<float, string>>();
        /// <summary>Texture repeats per metre.</summary>
        public float UvScale = 0.5f;

        List<int> Part(string mat)
        {
            List<int> l;
            if (!Parts.TryGetValue(mat, out l)) { l = new List<int>(); Parts[mat] = l; }
            return l;
        }

        int V(Vector3 p, Vector3 n, Vector2 uv) { Pos.Add(p); Nrm.Add(n); Uv.Add(uv); return Pos.Count - 1; }

        static Vector2 Planar(Vector3 p, Vector3 n, float s)
        {
            var a = Vector3.Abs(n);
            if (a.X >= a.Y && a.X >= a.Z) return new Vector2(p.Z, p.Y) * s;
            if (a.Y >= a.X && a.Y >= a.Z) return new Vector2(p.X, p.Z) * s;
            return new Vector2(p.X, p.Y) * s;
        }

        /// <summary>Triangle a,b,c with a flat normal; also adds the back face.</summary>
        public void Tri(string mat, Vector3 a, Vector3 b, Vector3 c)
        {
            var n = Vector3.Cross(b - a, c - a);
            if (n.LengthSquared() < 1e-12f) return;
            n.Normalize();
            var l = Part(mat);
            int i0 = V(a, n, Planar(a, n, UvScale)), i1 = V(b, n, Planar(b, n, UvScale)), i2 = V(c, n, Planar(c, n, UvScale));
            l.Add(i0); l.Add(i1); l.Add(i2);
            var m = -n;
            int j0 = V(a, m, Planar(a, m, UvScale)), j1 = V(b, m, Planar(b, m, UvScale)), j2 = V(c, m, Planar(c, m, UvScale));
            l.Add(j0); l.Add(j2); l.Add(j1);
        }

        public void Quad(string mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(mat, a, b, c); Tri(mat, a, c, d); }

        /// <summary>Axis-aligned box.</summary>
        public void Box(string mat, Vector3 min, Vector3 max)
        {
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++) c[i] = new Vector3((i & 1) == 0 ? min.X : max.X, (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
            Quad(mat, c[0], c[1], c[3], c[2]); Quad(mat, c[4], c[6], c[7], c[5]);
            Quad(mat, c[0], c[4], c[5], c[1]); Quad(mat, c[2], c[3], c[7], c[6]);
            Quad(mat, c[0], c[2], c[6], c[4]); Quad(mat, c[1], c[5], c[7], c[3]);
        }

        /// <summary>Box given by a centre and three half-axes (any orientation).</summary>
        public void OBox(string mat, Vector3 ctr, Vector3 ax, Vector3 ay, Vector3 az)
        {
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++) c[i] = ctr + ((i & 1) == 0 ? -ax : ax) + ((i & 2) == 0 ? -ay : ay) + ((i & 4) == 0 ? -az : az);
            Quad(mat, c[0], c[1], c[3], c[2]); Quad(mat, c[4], c[6], c[7], c[5]);
            Quad(mat, c[0], c[4], c[5], c[1]); Quad(mat, c[2], c[3], c[7], c[6]);
            Quad(mat, c[0], c[2], c[6], c[4]); Quad(mat, c[1], c[5], c[7], c[3]);
        }

        /// <summary>Cylinder along Y from y0 to y1. sideMat for the round face, capMat for the flat ends (null = open).</summary>
        public void CylY(string sideMat, string capMat, float r, float y0, float y1, int seg)
        {
            for (int i = 0; i < seg; i++)
            {
                double a0 = 2 * Math.PI * i / seg, a1 = 2 * Math.PI * (i + 1) / seg;
                var p0 = new Vector3((float)Math.Cos(a0) * r, 0, (float)Math.Sin(a0) * r);
                var p1 = new Vector3((float)Math.Cos(a1) * r, 0, (float)Math.Sin(a1) * r);
                Quad(sideMat, p0 + Vector3.Up * y0, p1 + Vector3.Up * y0, p1 + Vector3.Up * y1, p0 + Vector3.Up * y1);
                if (capMat != null)
                {
                    Tri(capMat, new Vector3(0, y0, 0), p1 + Vector3.Up * y0, p0 + Vector3.Up * y0);
                    Tri(capMat, new Vector3(0, y1, 0), p0 + Vector3.Up * y1, p1 + Vector3.Up * y1);
                }
            }
        }

        /// <summary>Flat ring (washer) at height y between radius r0 and r1, facing ±Y.</summary>
        public void RingY(string mat, float r0, float r1, float y, int seg)
        {
            for (int i = 0; i < seg; i++)
            {
                double a0 = 2 * Math.PI * i / seg, a1 = 2 * Math.PI * (i + 1) / seg;
                Func<double, float, Vector3> P = (a, r) => new Vector3((float)Math.Cos(a) * r, y, (float)Math.Sin(a) * r);
                Quad(mat, P(a0, r0), P(a1, r0), P(a1, r1), P(a0, r1));
            }
        }

        /// <summary>Part of a tube around the X axis (track wrapping round a wheel), angles in radians measured from -Y towards +Z.</summary>
        public void ArcShellX(string mat, float rIn, float rOut, float x0, float x1, double a0, double a1, int seg)
        {
            Func<double, float, float, Vector3> P = (a, r, x) => new Vector3(x, -(float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
            for (int i = 0; i < seg; i++)
            {
                double b0 = a0 + (a1 - a0) * i / seg, b1 = a0 + (a1 - a0) * (i + 1) / seg;
                Quad(mat, P(b0, rOut, x0), P(b1, rOut, x0), P(b1, rOut, x1), P(b0, rOut, x1));
                Quad(mat, P(b0, rIn, x0), P(b0, rIn, x1), P(b1, rIn, x1), P(b1, rIn, x0));
                Quad(mat, P(b0, rIn, x0), P(b1, rIn, x0), P(b1, rOut, x0), P(b0, rOut, x0));
                Quad(mat, P(b0, rIn, x1), P(b0, rOut, x1), P(b1, rOut, x1), P(b1, rIn, x1));
            }
            Quad(mat, P(a0, rIn, x0), P(a0, rOut, x0), P(a0, rOut, x1), P(a0, rIn, x1));
            Quad(mat, P(a1, rIn, x0), P(a1, rIn, x1), P(a1, rOut, x1), P(a1, rOut, x0));
        }

        public BoundingBox Bounds()
        {
            var b = BoundingBox.CreateInvalid();
            foreach (var p in Pos) b.Include(p);
            return b;
        }

        public int TriangleCount { get { int n = 0; foreach (var l in Parts.Values) n += l.Count / 3; return n; } }
    }
}
