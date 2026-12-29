// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using GoldensWasteland.Water;
using VRageMath;

namespace GwWater
{
    // 1.7: how high the water is drawn at a place.
    //
    // The planet mod's sea is a ball of flat triangles, 600 m wide, so between two corners the water lies up to 1.5 m lower.
    // For ships a plain ball is good enough. The haze has to begin exactly where the eye goes through the surface: too
    // high and there is fog above the water, too low and the first metre is as clear as glass.
    public class SeaSkin
    {
        private const int Res = 256;                          // cells of the lookup table along the edge of a cube side
        private const double Slack = 1e-9;

        private readonly Vector3D[] _v;
        private readonly int[] _t;
        private readonly int[] _from, _list;                  // triangles over each cell of the table

        public int Triangles { get { return _t.Length / 3; } }

        public SeaSkin(byte[] model)
        {
            SeaSurface.ReadMwm(model, out _v, out _t);
            _from = new int[6 * Res * Res + 1];
            Fill(null);                                       // first count, then fill
            for (int i = 0; i < 6 * Res * Res; i++) _from[i + 1] += _from[i];
            _list = new int[_from[6 * Res * Res]];
            Fill((int[])_from.Clone());
        }

        private void Fill(int[] next)
        {
            for (int t = 0; t + 2 < _t.Length; t += 3)
                for (int side = 0; side < 6; side++)
                {
                    double u0 = 9, u1 = -9, v0 = 9, v1 = -9;
                    bool seen = true;
                    for (int k = 0; k < 3 && seen; k++)
                    {
                        double u, v, w;
                        On(_v[_t[t + k]], side, out u, out v, out w);
                        if (w < 0.4) { seen = false; break; } // more than 66 degrees off the middle of this side
                        u0 = Math.Min(u0, u / w); u1 = Math.Max(u1, u / w); v0 = Math.Min(v0, v / w); v1 = Math.Max(v1, v / w);
                    }
                    if (!seen || u1 < -1 || u0 > 1 || v1 < -1 || v0 > 1) continue;
                    for (int j = Cell(v0 - 1e-6); j <= Cell(v1 + 1e-6); j++)
                        for (int i = Cell(u0 - 1e-6); i <= Cell(u1 + 1e-6); i++)
                        {
                            int c = (side * Res + j) * Res + i;
                            if (next == null) _from[c + 1]++;
                            else _list[next[c]++] = t;
                        }
                }
        }

        private static int Cell(double x) { return Math.Min(Res - 1, Math.Max(0, (int)Math.Floor((x + 1) * 0.5 * Res))); }

        private static void On(Vector3D p, int side, out double u, out double v, out double w)
        {
            switch (side)
            {
                case 0: w = p.X; u = p.Y; v = p.Z; break;
                case 1: w = -p.X; u = p.Y; v = p.Z; break;
                case 2: w = p.Y; u = p.X; v = p.Z; break;
                case 3: w = -p.Y; u = p.X; v = p.Z; break;
                case 4: w = p.Z; u = p.X; v = p.Y; break;
                default: w = -p.Z; u = p.X; v = p.Y; break;
            }
        }

        // The water in this direction from the planet's middle, as a share of the ball's own size; NaN where none is drawn.
        public double At(Vector3D dir)
        {
            double x = Math.Abs(dir.X), y = Math.Abs(dir.Y), z = Math.Abs(dir.Z), u, v, w;
            int side = x >= y && x >= z ? (dir.X > 0 ? 0 : 1) : y >= z ? (dir.Y > 0 ? 2 : 3) : (dir.Z > 0 ? 4 : 5);
            On(dir, side, out u, out v, out w);
            if (!(w > 0)) return double.NaN;
            int c = (side * Res + Cell(v / w)) * Res + Cell(u / w);
            for (int k = _from[c]; k < _from[c + 1]; k++)
            {
                Vector3D a = _v[_t[_list[k]]], b = _v[_t[_list[k] + 1]], d = _v[_t[_list[k] + 2]];
                double s1 = Vector3D.Dot(dir, Vector3D.Cross(a, b)), s2 = Vector3D.Dot(dir, Vector3D.Cross(b, d)), s3 = Vector3D.Dot(dir, Vector3D.Cross(d, a));
                if (!((s1 >= -Slack && s2 >= -Slack && s3 >= -Slack) || (s1 <= Slack && s2 <= Slack && s3 <= Slack))) continue;
                var n = Vector3D.Cross(b - a, d - a);
                double across = Vector3D.Dot(n, dir);
                if (Math.Abs(across) < 1e-18) continue;
                double r = Vector3D.Dot(n, a) / across;
                if (r > 0) return r;
            }
            return double.NaN;
        }
    }
}
