// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using VRageMath;

namespace ModelMaker
{
    /// <summary>
    /// The shapes. Wheels: axle along Y (same as the vanilla wheel models), r = outer radius, wheel spans -hw..+hw,
    /// stub = how far the axle reaches towards the suspension (negative Y). Links: one grid cell of size s, centred on 0,
    /// the track belt lies on the block's bottom face (-Y) and runs along Z; rotate the block to put it where you want.
    /// </summary>
    static class Designs
    {
        const string P = "PaintedMetal_Colorable";
        const string D = "PaintedMetal_VeryDark";
        const int Seg = 32;

        static Mesh New(float size) { return new Mesh { UvScale = 1f / Math.Max(0.5f, size) }; }

        static void Hub(Mesh m, float r, float hw, float stub)
        {
            m.CylY(P, P, 0.32f * r, -hw * 1.06f, hw * 1.06f, Seg);         // hub
            m.CylY(D, D, 0.14f * r, stub, -hw, 16);                         // axle stub into the suspension
            for (int i = 0; i < 6; i++)                                      // wheel nuts
            {
                double a = Math.PI * 2 * i / 6;
                var c = new Vector3((float)Math.Cos(a) * 0.22f * r, hw * 1.08f, (float)Math.Sin(a) * 0.22f * r);
                m.Box(D, c - new Vector3(0.03f * r, 0.02f * r, 0.03f * r), c + new Vector3(0.03f * r, 0.02f * r, 0.03f * r));
            }
        }

        /// <summary>Twin road wheels with rubber tyres, like a real tank's bogie wheel.</summary>
        public static Mesh RoadWheel(float r, float hw, float stub) { var m = RoadWheelCore(r * 0.86f, hw, stub, r); Tread(m, r, hw); return m; }

        static Mesh RoadWheelCore(float r, float hw, float stub, float rFull)
        {
            var m = New(rFull);
            foreach (var sgn in new[] { 1f, -1f })
            {
                float a = sgn * 0.12f * hw, b = sgn * hw;
                float y0 = Math.Min(a, b), y1 = Math.Max(a, b);
                m.CylY(D, P, r, y0, y1, Seg);                                // disc: rubber edge, painted faces
                m.RingY(D, 0.78f * r, r, sgn > 0 ? y1 + 0.002f * r : y0 - 0.002f * r, Seg);   // rubber band on the outer face
                m.RingY(D, 0.50f * r, 0.56f * r, sgn > 0 ? y1 + 0.003f * r : y0 - 0.003f * r, Seg); // pressed rib
            }
            Hub(m, r, hw, stub);
            return m;
        }

        /// <summary>Drive sprocket: toothed ring that the track wraps round. Gives the pull.</summary>
        public static Mesh Sprocket(float r, float hw, float stub) { var m = SprocketCore(r * 0.86f, hw, stub, r); Tread(m, r, hw); return m; }

        static Mesh SprocketCore(float r, float hw, float stub, float rFull)
        {
            var m = New(rFull);
            m.CylY(P, P, 0.80f * r, -0.55f * hw, 0.55f * hw, Seg);          // core
            m.CylY(D, P, 0.62f * r, -0.95f * hw, 0.95f * hw, Seg);          // inner drum
            const int teeth = 13;
            for (int i = 0; i < teeth; i++)
            {
                double a = Math.PI * 2 * i / teeth;
                var radial = new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a));
                var tangent = new Vector3(-(float)Math.Sin(a), 0, (float)Math.Cos(a));
                m.OBox(D, radial * 0.88f * r, radial * 0.11f * r, Vector3.Up * 0.45f * hw, tangent * 0.075f * r);
            }
            foreach (var y in new[] { 0.55f * hw, -0.55f * hw })            // flanges
                m.RingY(D, 0.62f * r, 0.80f * r, y + (y > 0 ? 0.002f : -0.002f) * r, Seg);
            Hub(m, r, hw, stub);
            return m;
        }

        /// <summary>Idler: plain wheel at the other end of the track that keeps it tight. Little or no drive.</summary>
        public static Mesh Idler(float r, float hw, float stub) { var m = IdlerCore(r * 0.86f, hw, stub, r); Tread(m, r, hw); return m; }

        static Mesh IdlerCore(float r, float hw, float stub, float rFull)
        {
            var m = New(rFull);
            m.CylY(D, P, 0.95f * r, -0.8f * hw, 0.8f * hw, Seg);
            m.CylY(P, P, 0.60f * r, -0.9f * hw, 0.9f * hw, Seg);
            for (int i = 0; i < 5; i++)                                      // lightening holes look: raised bosses
            {
                double a = Math.PI * 2 * i / 5;
                foreach (var y in new[] { 0.8f * hw, -0.8f * hw })
                {
                    var c = new Vector3((float)Math.Cos(a) * 0.78f * r, y, (float)Math.Sin(a) * 0.78f * r);
                    m.Box(D, c - new Vector3(0.07f * r, 0.02f * r, 0.07f * r), c + new Vector3(0.07f * r, 0.02f * r, 0.07f * r));
                }
            }
            Hub(m, r, hw, stub);
            return m;
        }

        /// <summary>
        /// Ring of track links round the rim. It is part of the wheel, so it turns with the wheel and the links roll
        /// along the ground like a real track (works on Xbox: no scripts). Outer edge = the wheel's real radius.
        /// </summary>
        public static void Tread(Mesh m, float r, float hw)
        {
            const int links = 20;
            float w = hw * 1.12f, tIn = 0.87f * r, tOut = 0.96f * r;
            double step = Math.PI * 2 / links;
            for (int i = 0; i < links; i++)
            {
                double a = step * i;
                var radial = new Vector3((float)Math.Cos(a), 0, (float)Math.Sin(a));
                var tangent = new Vector3(-(float)Math.Sin(a), 0, (float)Math.Cos(a));
                float half = (float)(Math.Tan(step / 2) * tOut) * 0.94f;
                m.OBox(D, radial * (tIn + tOut) / 2, radial * (tOut - tIn) / 2, Vector3.Up * w, tangent * half);           // link plate
                m.OBox(D, radial * (tOut + 0.02f * r), radial * 0.02f * r, Vector3.Up * w * 0.96f, tangent * half * 0.3f);  // grouser (tip = r)
                m.OBox(P, radial * (tIn - 0.03f * r), radial * 0.03f * r, Vector3.Up * w * 0.12f, tangent * half * 0.4f);  // guide horn
                foreach (var sy in new[] { -1f, 1f })                                                                       // pin ends
                    m.OBox(P, radial * (tIn + tOut) / 2 + tangent * half + Vector3.Up * sy * w * 1.01f, radial * 0.025f * r, Vector3.Up * w * 0.02f, tangent * 0.025f * r);
            }
        }

        // ---------------------------------------------------------------- track links

        const float BeltIn = 0.33f, BeltOut = 0.45f, GrouserOut = 0.5f, HalfWidth = 0.45f;

        static void Grouser(Mesh m, float s, Vector3 ctr, Vector3 outward, Vector3 along)
        {
            m.OBox(D, ctr, Vector3.Right * HalfWidth * s, outward * 0.025f * s, along * 0.035f * s);
        }

        static void Horn(Mesh m, float s, Vector3 ctr, Vector3 inward, Vector3 along)
        {
            m.OBox(P, ctr, Vector3.Right * 0.05f * s, inward * 0.045f * s, along * 0.06f * s);
        }

        /// <summary>Flat run of track links along the bottom face.</summary>
        public static Mesh LinkStraight(float s)
        {
            var m = New(s);
            m.Box(D, new Vector3(-HalfWidth * s, -BeltOut * s, -0.5f * s), new Vector3(HalfWidth * s, -BeltIn * s, 0.5f * s));
            for (int k = 0; k < 5; k++)
            {
                float z = (-0.5f + (k + 0.5f) / 5f) * s;
                Grouser(m, s, new Vector3(0, -(BeltOut + 0.025f) * s, z), Vector3.Down, Vector3.Backward);
                Horn(m, s, new Vector3(0, -(BeltIn - 0.045f) * s, z), Vector3.Up, Vector3.Backward);
                // link joints: thin lines across the belt
                float zj = (-0.5f + k / 5f) * s;
                m.Box(P, new Vector3(-HalfWidth * s, -BeltIn * s, zj - 0.008f * s), new Vector3(HalfWidth * s, -(BeltIn - 0.012f) * s, zj + 0.008f * s));
            }
            return m;
        }

        /// <summary>Track wrapping round a corner: from the bottom face up to the front face (+Z).</summary>
        public static Mesh LinkCurve(float s)
        {
            var m = New(s);
            // straight bits so it meets straight links flush at both cell faces
            m.Box(D, new Vector3(-HalfWidth * s, -BeltOut * s, -0.5f * s), new Vector3(HalfWidth * s, -BeltIn * s, 0));
            m.Box(D, new Vector3(-HalfWidth * s, 0, BeltIn * s), new Vector3(HalfWidth * s, 0.5f * s, BeltOut * s));
            m.ArcShellX(D, BeltIn * s, BeltOut * s, -HalfWidth * s, HalfWidth * s, 0, Math.PI / 2, 12);
            for (int k = 0; k < 5; k++)
            {
                double a = Math.PI / 2 * (k + 0.5) / 5;
                var outward = new Vector3(0, -(float)Math.Cos(a), (float)Math.Sin(a));
                var along = new Vector3(0, (float)Math.Sin(a), (float)Math.Cos(a));
                Grouser(m, s, outward * (BeltOut + 0.025f) * s, outward, along);
                Horn(m, s, outward * (BeltIn - 0.045f) * s, -outward, along);
            }
            Grouser(m, s, new Vector3(0, -(BeltOut + 0.025f) * s, -0.25f * s), Vector3.Down, Vector3.Backward);
            Grouser(m, s, new Vector3(0, 0.25f * s, (BeltOut + 0.025f) * s), Vector3.Backward, Vector3.Up);
            return m;
        }

        /// <summary>Track run at 45 degrees: from the bottom-back edge to the top-front edge, for sloped track ends.</summary>
        public static Mesh LinkSlope(float s)
        {
            var m = New(s);
            var along = Vector3.Normalize(new Vector3(0, 1, 1));
            var outward = Vector3.Normalize(new Vector3(0, -1, 1));
            float off = (BeltIn + BeltOut) / 2f * s * 0.0f;                  // belt centred on the diagonal
            var ctr = outward * off;
            float len = (float)Math.Sqrt(2) * 0.5f * s;
            m.OBox(D, ctr, Vector3.Right * HalfWidth * s, outward * 0.06f * s, along * len * 0.98f);
            for (int k = 0; k < 6; k++)
            {
                float t = (-1f + (2f * k + 1f) / 6f) * len;
                Grouser(m, s, ctr + along * t + outward * 0.085f * s, outward, along);
                Horn(m, s, ctr + along * t - outward * 0.105f * s, -outward, along);
            }
            return m;
        }
    }
}
