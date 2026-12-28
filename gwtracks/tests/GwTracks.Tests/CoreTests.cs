// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.IO;
using GwTracks.Core;
using Newtonsoft.Json;
using Xunit;

namespace GwTracks.Tests
{
    public class CoreTests
    {
        [Fact]
        public void NoTurnInputLeavesWheelsToTheGame()
        {
            float l, r;
            Assert.False(Drive.Mix(1, 0, 0.8f, false, out l, out r));
            Assert.False(Drive.Mix(0, 0.04f, 0.8f, false, out l, out r));
        }

        [Fact]
        public void PivotRightStandingStill()
        {
            float l, r;
            Assert.True(Drive.Mix(0, 1, 0.8f, false, out l, out r));
            Assert.Equal(0.8f, l, 3);
            Assert.Equal(-0.8f, r, 3);
        }

        [Fact]
        public void PivotLeftStandingStill()
        {
            float l, r;
            Assert.True(Drive.Mix(0, -1, 1f, false, out l, out r));
            Assert.Equal(-1f, l, 3);
            Assert.Equal(1f, r, 3);
        }

        [Fact]
        public void ForwardAndRightKeepsTheDifferenceAndStaysInRange()
        {
            float l, r;
            Assert.True(Drive.Mix(1, 1, 0.5f, false, out l, out r));
            Assert.Equal(1f, l, 3);              // 1.5 / 1.5
            Assert.Equal(0.35f, r, 3);           // 0.5 / 1.5 = 0.333 -> 0.35 step
            Assert.True(l > r);
        }

        [Fact]
        public void ReverseAndRightTurnsTheOtherWay()
        {
            float l, r;
            Assert.True(Drive.Mix(-1, 1, 0.5f, false, out l, out r));
            Assert.True(l > r);                  // same stick, same rule: left track pushes more
            Assert.InRange(l, -1f, 1f);
            Assert.InRange(r, -1f, 1f);
        }

        [Fact]
        public void SwapTurnMirrors()
        {
            float l, r, l2, r2;
            Drive.Mix(0, 1, 0.8f, false, out l, out r);
            Drive.Mix(0, 1, 0.8f, true, out l2, out r2);
            Assert.Equal(l, r2, 3);
            Assert.Equal(r, l2, 3);
        }

        [Theory]
        [InlineData(2.0, 2.5, 1)]
        [InlineData(1.0, 2.5, 0)]
        [InlineData(1.3, 2.5, 1)]
        [InlineData(-1.3, 2.5, -1)]
        [InlineData(0.3, 0.5, 1)]
        [InlineData(-0.2, 0.5, 0)]
        public void SideFromSidewaysDistance(double sideways, double gridSize, int expected)
        {
            Assert.Equal(expected, Drive.Side(sideways, gridSize));
        }

        [Fact]
        public void WheelValuesAndFixUps()
        {
            Assert.Equal(-0.8f, Drive.ForWheel(1, 0, 0.8f, -0.8f, OverrideModes.Relative), 3);
            Assert.Equal(0.8f, Drive.ForWheel(-1, 0, 0.8f, -0.8f, OverrideModes.Relative), 3);
            Assert.Equal(0.8f, Drive.ForWheel(1, 0, 0.8f, -0.8f, OverrideModes.InvertRight), 3);
            Assert.Equal(-0.8f, Drive.ForWheel(-1, 0, 0.8f, -0.8f, OverrideModes.InvertLeft), 3);
            Assert.Equal(0.5f, Drive.ForWheel(0, 0.5f, 0.8f, -0.8f, OverrideModes.Relative), 3);
        }

        static VehicleKind K(int[] sides, bool[] steers) { return Classify.Of(sides, steers, 2); }

        [Fact]
        public void NormalCarIsLeftAlone()
        {
            // 2 steering front wheels, 2 fixed rear wheels: a common car setup must not become a tank.
            Assert.Equal(VehicleKind.Wheeled, K(new[] { -1, 1, -1, 1 }, new[] { true, true, false, false }));
            // all wheels steering
            Assert.Equal(VehicleKind.Wheeled, K(new[] { -1, 1, -1, 1, -1, 1 }, new[] { true, true, true, true, true, true }));
        }

        [Fact]
        public void FixedWheelsBothSidesIsATank()
        {
            Assert.Equal(VehicleKind.Tank, K(new[] { -1, 1, -1, 1 }, new[] { false, false, false, false }));
            Assert.Equal(VehicleKind.Tank, K(new[] { -1, 1, -1, 1, 0 }, new[] { false, false, false, false, false }));
        }

        [Fact]
        public void SteeringFrontPlusTracksIsAHalfTrack()
        {
            Assert.Equal(VehicleKind.HalfTrack, K(new[] { -1, 1, -1, 1, -1, 1 }, new[] { true, true, false, false, false, false }));
        }

        [Fact]
        public void OneSidedOrTooFewFixedWheelsIsNotATank()
        {
            Assert.Equal(VehicleKind.Wheeled, K(new[] { -1, -1, -1, 1 }, new[] { false, false, false, false }));
            Assert.Equal(VehicleKind.Wheeled, K(new int[0], new bool[0]));
            Assert.Equal(VehicleKind.Tank, Classify.Of(new[] { -1, 1 }, new[] { false, false }, 1));
        }

        [Theory]
        [InlineData("GWTrackRoadwheelLarge", true)]
        [InlineData("gwtracksprocketsmall", true)]
        [InlineData("Suspension3x3", false)]
        [InlineData("OffroadSmallSuspension3x3", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void OnlyModTrackBlocksAreDriven(string subtype, bool expected)
        {
            Assert.Equal(expected, TrackBlocks.IsTrack(subtype, "GWTrack"));
        }

        [Fact]
        public void AutoTankUsesFallbackTurn()
        {
            Assert.Equal(0.7f, Drive.TurnFor(null, null, 0.7f), 3);
        }

        [Fact]
        public void TurnLevelBeatsModeDefault()
        {
            var p = new Preset("x", "x", 1, 1, 1, 1, 0.6f);
            Assert.Equal(0.6f, Drive.TurnFor(new TankEntry(), p), 3);
            Assert.Equal(0.3f, Drive.TurnFor(new TankEntry { TurnLevel = 3 }, p), 3);
            Assert.Equal(0.8f, Drive.TurnFor(null, null), 3);
        }

        [Fact]
        public void ModesCycleAndWrap()
        {
            var c = new TracksConfig();
            Assert.Equal("heavy", c.Default.Name);
            Assert.Equal("fast", c.Next("heavy").Name);
            Assert.Equal("climb", c.Next("fast").Name);
            Assert.Equal("heavy", c.Next("climb").Name);
            Assert.Equal("heavy", c.Next("gone").Name);
            Assert.Equal("climb", c.Find(" CLIMB ").Name);
        }

        [Fact]
        public void ConfigNormalizesBadValues()
        {
            var path = Path.GetTempFileName();
            File.WriteAllText(path, "{ \"DriveEveryTicks\": 0, \"OverrideMode\": \"nonsense\", \"Presets\": [ { \"Name\": \"Mud\", \"Friction\": 400, \"Turn\": 5, \"SpeedLimit\": 0 }, { \"Name\": \"mud\" } ] }");
            var c = TracksConfig.LoadOrCreate(path);
            Assert.Equal(1, c.DriveEveryTicks);
            Assert.Equal(OverrideModes.Relative, c.OverrideMode);
            Assert.Single(c.Presets);
            Assert.Equal("mud", c.Presets[0].Name);
            Assert.Equal(100f, c.Presets[0].Friction);
            Assert.Equal(1f, c.Presets[0].Turn);
            Assert.Equal(1f, c.Presets[0].SpeedLimit);
            File.Delete(path);
        }

        [Fact]
        public void TankBookRoundTrips()
        {
            var path = Path.Combine(Path.GetTempPath(), "gwtracks-test-" + System.Guid.NewGuid() + ".json");
            var b = new TankBook();
            b.Tanks[123456789012L] = new TankEntry { Mode = "fast", TurnLevel = 7, Drive = false, Name = "Rhino" };
            b.Save(path);
            b.Save(path);   // overwrite works
            var back = TankBook.Load(path);
            var e = back.Get(123456789012L);
            Assert.Equal("fast", e.Mode);
            Assert.Equal(7, e.TurnLevel);
            Assert.False(e.Drive);
            Assert.Null(back.Get(1));
            File.Delete(path);
            Assert.Empty(TankBook.Load(path).Tanks);
        }
    }
}
