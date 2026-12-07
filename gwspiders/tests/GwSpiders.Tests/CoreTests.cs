using System;
using System.IO;
using GwSpiders.Core;
using Xunit;

public class SpawnRulesTests
{
    [Fact] public void NothingWanted() { Assert.Equal(0, SpawnRules.Allowed(0, 0, 16, 20, 4)); }
    [Fact] public void LimitedBySpiderCap() { Assert.Equal(1, SpawnRules.Allowed(3, 15, 16, 20, 4)); }
    [Fact] public void LimitedByBotSlotsKeptForSoldiers() { Assert.Equal(2, SpawnRules.Allowed(3, 0, 16, 6, 4)); }
    [Fact] public void NeverNegative() { Assert.Equal(0, SpawnRules.Allowed(3, 20, 16, 2, 4)); }
    [Fact] public void FullGroupWhenRoom() { Assert.Equal(3, SpawnRules.Allowed(3, 0, 16, 20, 4)); }

    [Theory]
    [InlineData(1, 3, 0.0, 1)]
    [InlineData(1, 3, 0.34, 2)]
    [InlineData(1, 3, 0.99, 3)]
    [InlineData(1, 3, 1.0, 3)]
    [InlineData(2, 2, 0.5, 2)]
    [InlineData(3, 1, 0.5, 3)]
    public void GroupSize(int min, int max, double roll, int expected) { Assert.Equal(expected, SpawnRules.GroupSize(min, max, roll)); }

    [Fact]
    public void NightChance()
    {
        var c = new SpiderConfig { AmbientChance = 0.1, AmbientChanceAtNight = 0.4 };
        Assert.Equal(0.4, SpawnRules.ChanceFor(c, true));
        Assert.Equal(0.1, SpawnRules.ChanceFor(c, false));
    }
}

public class DespawnRulesTests
{
    readonly SpiderConfig c = new SpiderConfig { DespawnDistance = 800, DespawnAfterSeconds = 60, MaxLifetimeMinutes = 30 };

    [Fact] public void StaysWhilePlayerNear() { Assert.False(DespawnRules.ShouldDespawn(c, 100, 0, 5)); }
    [Fact] public void StaysWhenFarOnlyBriefly() { Assert.False(DespawnRules.ShouldDespawn(c, 900, 30, 5)); }
    [Fact] public void GoesWhenFarLongEnough() { Assert.True(DespawnRules.ShouldDespawn(c, 900, 60, 5)); }
    [Fact] public void OldSpiderGoesWhenNobodyClose() { Assert.True(DespawnRules.ShouldDespawn(c, 400, 0, 31)); }
    [Fact] public void OldSpiderStaysInAFight() { Assert.False(DespawnRules.ShouldDespawn(c, 20, 0, 31)); }
    [Fact]
    public void NoLifetimeLimit()
    {
        var c2 = new SpiderConfig { MaxLifetimeMinutes = 0 };
        Assert.False(DespawnRules.ShouldDespawn(c2, 400, 0, 1000));
    }
}

public class NestRulesTests
{
    [Fact] public void FullNest() { Assert.Equal(1.0, NestRules.RockLeft(1000, 5000, 5000), 3); }
    [Fact] public void HalfDug() { Assert.Equal(0.5, NestRules.RockLeft(1000, 5000, 3000), 3); }
    [Fact] public void DugBelowGround() { Assert.Equal(0.0, NestRules.RockLeft(1000, 5000, 200), 3); }
    [Fact] public void NothingAddedNeverDestroyed() { Assert.Equal(1.0, NestRules.RockLeft(5000, 5000, 0), 3); }
    [Fact] public void MoreRockThanAtStartCountsAsFull() { Assert.Equal(1.0, NestRules.RockLeft(1000, 5000, 9000), 3); }

    [Fact]
    public void DestroyedAtThreshold()
    {
        var c = new SpiderConfig { NestDestroyedAt = 0.35 };
        var n = new NestRecord { ContentBefore = 0, ContentFull = 1000 };
        Assert.False(NestRules.IsDestroyed(c, n, 400));
        Assert.True(NestRules.IsDestroyed(c, n, 350));
        Assert.True(NestRules.IsDestroyed(c, n, 0));
    }

    [Fact]
    public void SpawnsOnlyWithPlayerNearRoomAndTimer()
    {
        var c = new SpiderConfig { NestActiveRange = 350, NestMaxAlive = 5, NestSpawnSeconds = 40 };
        Assert.True(NestRules.ShouldSpawn(c, 200, 2, 41));
        Assert.False(NestRules.ShouldSpawn(c, 400, 2, 41));   // nobody near
        Assert.False(NestRules.ShouldSpawn(c, 200, 5, 41));   // full
        Assert.False(NestRules.ShouldSpawn(c, 200, 2, 10));   // too soon
    }
}

public class StoreAndConfigTests
{
    [Fact]
    public void NestsRoundTrip()
    {
        var path = Path.Combine(Path.GetTempPath(), "gwspiders-test-" + Guid.NewGuid() + ".json");
        try
        {
            var s = new NestStore();
            var a = s.Add(1, 2, 3, 4, 99, "admin", DateTime.UtcNow);
            s.Add(5, 6, 7, 4, 99, "auto", DateTime.UtcNow);
            a.ContentBefore = 10; a.ContentFull = 20; a.Measured = true;
            s.Save(path);
            var t = NestStore.Load(path);
            Assert.Equal(2, t.Nests.Count);
            Assert.Equal(3, t.NextId);
            Assert.True(t.Find(1).Measured);
            Assert.Equal(20, t.Find(1).ContentFull);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void BadNestFileKeptAndStartsEmpty()
    {
        var path = Path.Combine(Path.GetTempPath(), "gwspiders-bad-" + Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(path, "{ not json");
            var s = NestStore.Load(path);
            Assert.True(NestStore.LastLoadFailed);
            Assert.Empty(s.Nests);
            Assert.True(File.Exists(path + ".bad"));
        }
        finally { File.Delete(path); File.Delete(path + ".bad"); }
    }

    [Fact]
    public void ConfigCreatedWithDefaultsAndClamped()
    {
        var path = Path.Combine(Path.GetTempPath(), "gwspiders-cfg-" + Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(path, "{ \"MaxSpiders\": 500, \"AmbientChance\": 3, \"AmbientGroupMin\": 4, \"AmbientGroupMax\": 2, \"SpiderTypes\": [] }");
            var c = SpiderConfig.LoadOrCreate(path);
            Assert.Equal(100, c.MaxSpiders);
            Assert.Equal(1.0, c.AmbientChance);
            Assert.Equal(4, c.AmbientGroupMax);
            Assert.NotEmpty(c.SpiderTypes);
            Assert.True(c.JoinFix);
            Assert.Equal(SpiderConfig.CurrentVersion, c.ConfigVersion);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void GpsText()
    {
        var n = new NestRecord { Id = 3, X = 1.25, Y = -2, Z = 3 };
        Assert.Equal("GPS:Spider Nest #3:1.3:-2.0:3.0:", n.Gps("Spider Nest"));
    }
}

public class RaidRulesTests
{
    readonly SpiderConfig c = new SpiderConfig();
    static readonly DateTime T0 = new DateTime(2026, 12, 7, 12, 0, 0, DateTimeKind.Utc);

    [Fact] public void FirstRaidAfterADay() { Assert.Equal(T0.AddHours(24), RaidRules.FirstRaid(c, T0)); }
    [Fact] public void ThenEveryDay() { Assert.Equal(T0.AddHours(24), RaidRules.NextAfter(c, T0)); }

    [Fact]
    public void WarningsInOrder()
    {
        var at = T0.AddHours(2);
        var sent = new System.Collections.Generic.HashSet<int>();
        Assert.Equal(0, RaidRules.WarningDue(c, T0, at, sent));                 // 2 h out: nothing yet
        Assert.Equal(60, RaidRules.WarningDue(c, at.AddMinutes(-59), at, sent));
        sent.Add(60);
        Assert.Equal(0, RaidRules.WarningDue(c, at.AddMinutes(-30), at, sent));
        Assert.Equal(10, RaidRules.WarningDue(c, at.AddMinutes(-9), at, sent));
        sent.Add(10);
        Assert.Equal(1, RaidRules.WarningDue(c, at.AddSeconds(-30), at, sent));
        sent.Add(1);
        Assert.Equal(0, RaidRules.WarningDue(c, at.AddSeconds(-10), at, sent));
        Assert.Equal(0, RaidRules.WarningDue(c, at.AddSeconds(5), at, sent));    // due: no warning, the raid starts
    }

    [Fact]
    public void LateStartSendsOnlyTheClosestWarning()
    {
        var at = T0.AddMinutes(5);
        Assert.Equal(10, RaidRules.WarningDue(c, T0, at, new System.Collections.Generic.HashSet<int>()));
    }

    [Fact] public void FullWave() { Assert.Equal(12, RaidRules.WaveFor(c, 0, 0, 900)); }
    [Fact] public void WaveStopsAtPlayerCap() { Assert.Equal(5, RaidRules.WaveFor(c, 55, 55, 900)); }
    [Fact] public void WaveStopsAtRaidCap() { Assert.Equal(2, RaidRules.WaveFor(c, 0, 148, 900)); }
    [Fact] public void WaveKeepsBotSlotsFree() { Assert.Equal(3, RaidRules.WaveFor(c, 0, 0, 7)); }
    [Fact] public void WaveNeverNegative() { Assert.Equal(0, RaidRules.WaveFor(c, 70, 200, 0)); }
    [Fact] public void LagPauses() { Assert.True(RaidRules.LagPause(c, 0.6)); Assert.False(RaidRules.LagPause(c, 0.9)); }

    [Fact]
    public void CountdownText()
    {
        Assert.Equal("less than a minute", RaidRules.Countdown(TimeSpan.FromSeconds(20)));
        Assert.Equal("10 min", RaidRules.Countdown(TimeSpan.FromMinutes(9.5)));
        Assert.Equal("23 h 5 min", RaidRules.Countdown(new TimeSpan(23, 5, 0)));
    }

    [Fact]
    public void CleanUpListSurvivesSave()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gwspiders-cu-" + Guid.NewGuid() + ".json");
        try
        {
            var s = new NestStore();
            var n = s.Add(1, 2, 3, 4, 9, "auto", T0);
            n.NextRaidUtc = T0.AddHours(24);
            s.Nests.Remove(n);
            s.CleanUp.Add(n);
            s.Save(path);
            var t = NestStore.Load(path);
            Assert.Empty(t.Nests);
            Assert.Single(t.CleanUp);
            Assert.Equal(2, t.NextId);
            Assert.Equal(T0.AddHours(24), t.CleanUp[0].NextRaidUtc);
        }
        finally { System.IO.File.Delete(path); }
    }
}
