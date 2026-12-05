using System.Collections.Generic;
using System.Linq;
using GwTracks.Core;
using Xunit;

namespace GwTracks.Tests
{
    public class WrapTests
    {
        static List<WheelSpan> Row(double l, double r, params double[] fs) { return fs.Select(f => new WheelSpan(f, 0, l, r)).ToList(); }

        [Fact]
        public void SmallWheelsGetTopEndsAndCorners()
        {
            var p = WrapPlan.ForSide(Row(3, 0.5, 0, 1, 2, 3), false);
            Assert.Equal(4 + 2, p.Count);   // 1x1 wheels: ends would touch the ground, so only top + corners
            Assert.Equal(4, p.Count(x => !x.Curve && x.Out1 == TankDir.Up && x.U == 1));
            Assert.Contains(p, x => x.Curve && x.F == 4 && x.U == 1 && x.Out2 == TankDir.Forward);
            Assert.Contains(p, x => x.Curve && x.F == -1 && x.U == 1 && x.Out2 == TankDir.Back);
            Assert.All(p, x => Assert.Equal(3, x.L));
        }

        [Fact]
        public void UnderneathAddsBottomRun()
        {
            Assert.Equal(6 + 4 + 2, WrapPlan.ForSide(Row(0, 0.5, 0, 1, 2, 3), true).Count);
        }

        [Fact]
        public void BigWheelsCoverThreeCells()
        {
            Assert.Equal(-1, WrapPlan.Lo(0, 1.5));
            Assert.Equal(1, WrapPlan.Hi(0, 1.5));
            var p = WrapPlan.ForSide(Row(0, 1.5, 0, 3), false);   // wheels span f -1..4, u -1..1
            Assert.Equal(6 + 2 + 2 + 2, p.Count);   // ends skip the bottom row (u -1)
            Assert.DoesNotContain(p, x => x.U == -1);
            Assert.All(p.Where(x => x.Out1 == TankDir.Up), x => Assert.Equal(2, x.U));
            // nothing inside the wheels
            Assert.DoesNotContain(p, x => x.F >= -1 && x.F <= 4 && x.U >= -1 && x.U <= 1);
        }

        [Fact]
        public void TwoSidesSplit()
        {
            var w = Row(-3, 0.5, 0, 1, 2).Concat(Row(3, 0.5, 0, 1, 2)).ToList();
            var p = WrapPlan.Plan(w, false);
            Assert.Equal(2 * (3 + 2), p.Count);
            Assert.Equal(new[] { -3, 3 }, p.Select(x => x.L).Distinct().OrderBy(x => x));
        }

        [Fact]
        public void OrientationPutsBeltOutside()
        {
            TankDir f, u;
            WrapPlan.Orientation(new LinkPlace { Out1 = TankDir.Up, Along = TankDir.Forward }, out f, out u);
            Assert.Equal(TankDir.Down, u); Assert.Equal(TankDir.Forward, f);
            WrapPlan.Orientation(new LinkPlace { Out1 = TankDir.Forward, Along = TankDir.Up }, out f, out u);
            Assert.Equal(TankDir.Back, u); Assert.Equal(TankDir.Up, f);
            WrapPlan.Orientation(new LinkPlace { Curve = true, Out1 = TankDir.Up, Out2 = TankDir.Forward }, out f, out u);
            Assert.Equal(TankDir.Down, u); Assert.Equal(TankDir.Back, f);
        }
    }
}
