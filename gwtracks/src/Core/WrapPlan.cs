using System;
using System.Collections.Generic;
using System.Linq;

namespace GwTracks.Core
{
    /// <summary>Directions in the tank's own frame (from the driver's seat).</summary>
    public enum TankDir { Up, Down, Forward, Back }

    /// <summary>A track wheel as seen from the seat, in grid cells: F forward, U up, L to the right. R = wheel radius in cells.</summary>
    public struct WheelSpan
    {
        public double F, U, L, R;
        public WheelSpan(double f, double u, double l, double r) { F = f; U = u; L = l; R = r; }
    }

    /// <summary>One track link to place. Straight: belt on the Out1 side, running along Along. Curve: belt on the Out1 and Out2 sides.</summary>
    public struct LinkPlace
    {
        public int F, U, L;
        public bool Curve;
        public TankDir Out1, Out2, Along;
        public override string ToString() { return (Curve ? "Curve " : "Straight ") + F + "," + U + "," + L + " " + Out1 + (Curve ? "+" + Out2 : " along " + Along); }
    }

    /// <summary>
    /// Plans a ring of track links round each side's wheels: a run over the top, the two ends, curves at the corners,
    /// and (only if asked) a run underneath. Links go in the cells just outside the wheels so they never touch the wheels.
    /// </summary>
    public static class WrapPlan
    {
        public static int Lo(double c, double r) { return (int)Math.Ceiling(c - r - 0.5 + 0.01); }
        public static int Hi(double c, double r) { return (int)Math.Floor(c + r + 0.5 - 0.01); }

        /// <summary>Splits wheels into left and right by their sideways position.</summary>
        public static List<List<WheelSpan>> Sides(IList<WheelSpan> wheels)
        {
            var res = new List<List<WheelSpan>>();
            if (wheels.Count == 0) return res;
            double mid = (wheels.Min(w => w.L) + wheels.Max(w => w.L)) / 2;
            var left = wheels.Where(w => w.L < mid).ToList();
            var right = wheels.Where(w => w.L >= mid).ToList();
            if (left.Count > 0) res.Add(left);
            if (right.Count > 0) res.Add(right);
            return res;
        }

        public static List<LinkPlace> ForSide(IList<WheelSpan> side, bool underneath)
        {
            var list = new List<LinkPlace>();
            if (side.Count == 0) return list;
            int f0 = side.Min(w => Lo(w.F, w.R)), f1 = side.Max(w => Hi(w.F, w.R));
            int u0 = side.Min(w => Lo(w.U, w.R)), u1 = side.Max(w => Hi(w.U, w.R));
            var ls = side.Select(w => w.L).OrderBy(x => x).ToList();
            int l = (int)Math.Round(ls[ls.Count / 2]);

            // end links stop a quarter cell above the lowest wheel bottom, so they never drag on the ground
            int ue = Math.Max(u0, (int)Math.Ceiling(side.Min(w => w.U - w.R) + 0.75));
            for (int f = f0; f <= f1; f++) list.Add(Straight(f, u1 + 1, l, TankDir.Up, TankDir.Forward));
            for (int u = ue; u <= u1; u++)
            {
                list.Add(Straight(f1 + 1, u, l, TankDir.Forward, TankDir.Up));
                list.Add(Straight(f0 - 1, u, l, TankDir.Back, TankDir.Up));
            }
            list.Add(Curve(f1 + 1, u1 + 1, l, TankDir.Up, TankDir.Forward));
            list.Add(Curve(f0 - 1, u1 + 1, l, TankDir.Up, TankDir.Back));
            if (underneath)
            {
                for (int f = f0; f <= f1; f++) list.Add(Straight(f, u0 - 1, l, TankDir.Down, TankDir.Forward));
                list.Add(Curve(f1 + 1, u0 - 1, l, TankDir.Down, TankDir.Forward));
                list.Add(Curve(f0 - 1, u0 - 1, l, TankDir.Down, TankDir.Back));
            }
            return list;
        }

        public static List<LinkPlace> Plan(IList<WheelSpan> wheels, bool underneath)
        {
            return Sides(wheels).SelectMany(s => ForSide(s, underneath)).ToList();
        }

        static LinkPlace Straight(int f, int u, int l, TankDir o, TankDir along) { return new LinkPlace { F = f, U = u, L = l, Out1 = o, Along = along }; }
        static LinkPlace Curve(int f, int u, int l, TankDir o1, TankDir o2) { return new LinkPlace { F = f, U = u, L = l, Curve = true, Out1 = o1, Out2 = o2 }; }

        public static TankDir Opposite(TankDir d)
        {
            switch (d) { case TankDir.Up: return TankDir.Down; case TankDir.Down: return TankDir.Up; case TankDir.Forward: return TankDir.Back; default: return TankDir.Forward; }
        }

        /// <summary>
        /// Block orientation (its Forward and Up, as tank directions) for a link. The link models have the belt on the
        /// model's bottom face (-Y) running along Z; the curve also has belt on +Z, which is the block's Backward side.
        /// </summary>
        public static void Orientation(LinkPlace p, out TankDir forward, out TankDir up)
        {
            up = Opposite(p.Out1);
            forward = p.Curve ? Opposite(p.Out2) : p.Along;
        }
    }
}
