// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using VRageMath;

namespace ModelMaker
{
    /// <summary>
    /// Track belt drawn as part of the suspension block, round the wheel. Suspension model space: X = along the track,
    /// Y = axle (wheel sits at +Y), +Z = towards the ground. The wheel centre is at (0, wy, zc).
    /// </summary>
    static class Belts
    {
        const string P = "PaintedMetal_Colorable";
        const string D = "PaintedMetal_VeryDark";

        public class Fit
        {
            public float R;        // wheel radius
            public float Wy;       // wheel centre along the axle, from the suspension block centre
            public float Zc;       // wheel centre towards the ground (= -Height)
            public float HalfW;    // belt half width
            public float Len;      // belt length of a middle piece (= wheel spacing)
            public Vector3 MountMin, MountMax;
        }

        static float T(Fit f) { return f.R * 0.09f; }      // plate thickness
        static float G(Fit f) { return f.R * 0.05f; }      // grouser height

        /// <summary>Centre-line distance of the belt from the wheel centre: at the top it rests on the wheel,
        /// at the bottom its grouser tips line up with the bottom of the wheel so it doesn't dig in.</summary>
        static float Rad(Fit f, double fromTop) // 0 = top, 1 = bottom
        {
            // sits just outside the wheels' own rolling tread
            return f.R * 1.02f + T(f) / 2;
        }

        static Vector2 At(Fit f, double ang) // ang 0 = top (-Z), PI/2 = +X, PI = bottom (+Z)
        {
            float r = Rad(f, ang / Math.PI);
            return new Vector2((float)Math.Sin(ang) * r, f.Zc - (float)Math.Cos(ang) * r);
        }

        static void Path(Mesh m, Fit f, List<Vector2> pts, int outwardSign)
        {
            float t = T(f), g = G(f), hw = f.HalfW;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[i + 1];
                var d = b - a; float len = d.Length(); if (len < 1e-5f) continue;
                var along = new Vector3(d.X / len, 0, d.Y / len);
                // outward = along rotated so it points away from the wheel
                var outward = new Vector3(along.Z, 0, -along.X) * outwardSign;
                var mid = new Vector3((a.X + b.X) / 2, f.Wy, (a.Y + b.Y) / 2);
                m.OBox(D, mid, along * (len / 2 + t * 0.15f), Vector3.Up * hw, outward * (t / 2));                    // plate
                m.OBox(D, mid + outward * (t / 2 + g / 2), along * (len * 0.18f), Vector3.Up * hw * 0.98f, outward * (g / 2)); // grouser
                foreach (var sy in new[] { -1f, 1f })                                                                   // guide horns inside
                    m.OBox(P, mid - outward * (t / 2 + g * 0.6f) + Vector3.Up * sy * hw * 0.25f, along * (len * 0.2f), Vector3.Up * hw * 0.06f, outward * (g * 0.6f));
                m.OBox(P, mid + Vector3.Up * hw * 1.01f, along * (len * 0.12f), Vector3.Up * hw * 0.02f, outward * (t * 0.35f)); // pin ends
                m.OBox(P, mid - Vector3.Up * hw * 1.01f, along * (len * 0.12f), Vector3.Up * hw * 0.02f, outward * (t * 0.35f));
            }
        }

        static List<Vector2> Straight(float x0, float x1, float z, int n)
        {
            var l = new List<Vector2>();
            for (int i = 0; i <= n; i++) l.Add(new Vector2(x0 + (x1 - x0) * i / n, z));
            return l;
        }

        static int Links(Fit f, float len) { return Math.Max(2, (int)Math.Round(len / (f.R * 0.4f))); }

        static Mesh Mount(Fit f)
        {
            var m = new Mesh { UvScale = 1f / Math.Max(0.5f, f.R) };
            m.Box(P, f.MountMin, f.MountMax);
            // a dark arm from the mount out to the axle line, so the belt looks carried by the block
            var c = new Vector3(0, (f.MountMax.Y + f.Wy - f.HalfW) / 2, f.Zc / 2);
            m.OBox(D, c, Vector3.Right * f.R * 0.12f, Vector3.Up * Math.Max(0.01f, (f.Wy - f.HalfW - f.MountMax.Y) / 2 + f.R * 0.05f), Vector3.Backward * (Math.Abs(f.Zc) / 2 + f.R * 0.12f));
            return m;
        }

        /// <summary>Middle piece: straight belt over the top and under the bottom of the wheel.</summary>
        public static Mesh Middle(Fit f)
        {
            var m = Mount(f);
            int n = Links(f, f.Len);
            // top run only: underneath, the wheels' own tread rolls on the ground
            Path(m, f, Straight(-f.Len / 2, f.Len / 2, f.Zc - Rad(f, 0), n), 1);
            return m;
        }

        /// <summary>End piece: half a straight run on the inside, then the belt wraps round the wheel on the +X side (sign 1) or -X side (sign -1).</summary>
        public static Mesh End(Fit f, int sign)
        {
            var m = Mount(f);
            int n = Links(f, f.Len / 2);
            var pts = Straight(-sign * f.Len / 2, 0, f.Zc - Rad(f, 0), n);
            // guard wraps from the top round the end, stopping above the ground so the rolling tread shows below it
            int arc = Math.Max(8, Links(f, (float)Math.PI * 0.7f * f.R));
            for (int i = 1; i <= arc; i++)
            {
                var p = At(f, Math.PI * 0.7 * i / arc);
                pts.Add(new Vector2(p.X * sign, p.Y));
            }
            Path(m, f, pts, sign);
            return m;
        }
    }
}
