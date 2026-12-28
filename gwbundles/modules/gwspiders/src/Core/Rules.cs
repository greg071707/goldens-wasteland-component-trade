// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;

// Game-free code: no Sandbox/VRage references here, so it can be unit-tested anywhere.
namespace GwSpiders.Core
{
    public static class SpawnRules
    {
        /// <summary>
        /// How many of <paramref name="wanted"/> spiders may spawn now: never past the spider cap, and never into the
        /// world bot slots kept free for other bots. <paramref name="botRoom"/> = world bot limit minus bots that exist.
        /// </summary>
        public static int Allowed(int wanted, int spidersNow, int maxSpiders, int botRoom, int reserveSlots)
        {
            if (wanted <= 0) return 0;
            int bySpiderCap = maxSpiders - spidersNow;
            int byBotLimit = botRoom - reserveSlots;
            return Math.Max(0, Math.Min(wanted, Math.Min(bySpiderCap, byBotLimit)));
        }

        /// <summary>A whole number in [min, max] from a 0..1 roll.</summary>
        public static int GroupSize(int min, int max, double roll)
        {
            if (max < min) max = min;
            int n = min + (int)Math.Floor(roll * (max - min + 1));
            return n > max ? max : n < min ? min : n;
        }

        public static double ChanceFor(SpiderConfig c, bool night) { return night ? c.AmbientChanceAtNight : c.AmbientChance; }
    }

    public static class DespawnRules
    {
        public const double NearForLifetime = 150;

        /// <summary>
        /// True when the spider should go: nobody within DespawnDistance for DespawnAfterSeconds, or older than
        /// MaxLifetimeMinutes with nobody within 150 m (never pulled away from a fight).
        /// </summary>
        public static bool ShouldDespawn(SpiderConfig c, double nearestPlayer, double secondsFar, double ageMinutes)
        {
            if (nearestPlayer > c.DespawnDistance && secondsFar >= c.DespawnAfterSeconds) return true;
            if (c.MaxLifetimeMinutes > 0 && ageMinutes >= c.MaxLifetimeMinutes && nearestPlayer > NearForLifetime) return true;
            return false;
        }
    }

    public static class NestRules
    {
        /// <summary>
        /// Share (0..1) of the nest's rock still there. Content is the sum of voxel content over the nest's box:
        /// <paramref name="before"/> before the rock was placed, <paramref name="full"/> just after, <paramref name="now"/> now.
        /// </summary>
        public static double RockLeft(long before, long full, long now)
        {
            long added = full - before;
            if (added <= 0) return 1; // nothing measurable was added; never call it destroyed
            double left = (double)(now - before) / added;
            return left < 0 ? 0 : left > 1 ? 1 : left;
        }

        public static bool IsDestroyed(SpiderConfig c, NestRecord n, long now)
        {
            return RockLeft(n.ContentBefore, n.ContentFull, now) <= c.NestDestroyedAt;
        }

        /// <summary>Spawn timer: a nest spawns when a player is in range, it has room, and its timer is up.</summary>
        public static bool ShouldSpawn(SpiderConfig c, double nearestPlayer, int alive, double secondsSinceLast)
        {
            return nearestPlayer <= c.NestActiveRange && alive < c.NestMaxAlive && secondsSinceLast >= c.NestSpawnSeconds;
        }
    }

    public static class RaidRules
    {
        /// <summary>When a nest's first raid comes (its age reaches RaidAfterHours).</summary>
        public static DateTime FirstRaid(SpiderConfig c, DateTime created) { return created.AddHours(c.RaidAfterHours); }

        public static DateTime NextAfter(SpiderConfig c, DateTime raidStart) { return raidStart.AddHours(c.RaidEveryHours); }

        /// <summary>
        /// The warning (minutes before the raid) to send now, or 0 for none: the smallest listed warning whose time has
        /// come and that hasn't been sent. Sending the smallest skips older ones that are now pointless.
        /// </summary>
        public static int WarningDue(SpiderConfig c, DateTime now, DateTime raidAt, ICollection<int> sent)
        {
            double left = (raidAt - now).TotalMinutes;
            if (left <= 0) return 0;
            int best = 0;
            foreach (int m in c.RaidWarningMinutes)
            {
                if (m <= 0 || left > m || sent.Contains(m)) continue;
                if (best == 0 || m < best) best = m;
            }
            return best;
        }

        /// <summary>
        /// Spiders to send at one player this wave: a full wave, but never past the per-player cap, the all-raids cap,
        /// or the bot slots left (minus those kept free for other bots).
        /// </summary>
        public static int WaveFor(SpiderConfig c, int aliveNearPlayer, int raidAliveTotal, int botRoom)
        {
            int n = c.RaidWaveSize;
            n = Math.Min(n, c.RaidMaxAlivePerPlayer - aliveNearPlayer);
            n = Math.Min(n, c.RaidMaxAlive - raidAliveTotal);
            n = Math.Min(n, botRoom - c.ReserveBotSlots);
            return Math.Max(0, n);
        }

        public static bool LagPause(SpiderConfig c, double simSpeed) { return simSpeed < c.RaidMinSimSpeed; }

        public static string Countdown(TimeSpan left)
        {
            if (left.TotalMinutes < 1) return "less than a minute";
            if (left.TotalHours < 1) return ((int)Math.Ceiling(left.TotalMinutes)) + " min";
            return ((int)left.TotalHours) + " h " + left.Minutes + " min";
        }
    }

    public static class EvolutionRules
    {
        /// <summary>Adds <paramref name="amount"/> of what's left to 1 (Factorio-style: fast early, never reaches 1).</summary>
        public static double Add(double evo, double amount)
        {
            if (amount <= 0) return Clamp(evo);
            return Clamp(evo + (1 - Clamp(evo)) * Math.Min(1, amount));
        }

        public static double Clamp(double e) { return double.IsNaN(e) || e < 0 ? 0 : e > 0.9999 ? 0.9999 : e; }

        /// <summary>
        /// A spider kind for this evolution: among the unlocked tiers, newer ones weigh more (weight 1, 2, 3 ...).
        /// Falls back to <paramref name="fallback"/> when no tier is unlocked.
        /// </summary>
        public static string PickType(IList<SpiderTier> tiers, double evo, double roll, IList<string> fallback)
        {
            var open = new List<SpiderTier>();
            if (tiers != null) foreach (var t in tiers) if (t != null && !string.IsNullOrWhiteSpace(t.Type) && t.MinEvolution <= evo) open.Add(t);
            if (open.Count == 0)
                return fallback == null || fallback.Count == 0 ? "SpaceSpider" : fallback[Math.Min(fallback.Count - 1, (int)(roll * fallback.Count))];
            open.Sort((a, b) => a.MinEvolution.CompareTo(b.MinEvolution));
            int total = open.Count * (open.Count + 1) / 2;
            double pick = roll * total;
            for (int i = 0; i < open.Count; i++)
            {
                pick -= i + 1;
                if (pick < 0) return open[i].Type;
            }
            return open[open.Count - 1].Type;
        }

        public static double HealthFactor(SpiderConfig c, double evo) { return 1 + c.EvoHealthBonus * evo; }
        public static int Scale(int n, double bonus, double evo) { return (int)Math.Round(n * (1 + bonus * evo)); }
        public static double Faster(SpiderConfig c, double hours, double evo) { return hours * (1 - c.EvoFaster * evo); }
    }

    public static class NoiseRules
    {
        /// <summary>Heat after one minute: decays by its hourly share, then this minute's noise is added.</summary>
        public static double Step(double heat, double noiseThisMinute, double decayPerHour)
        {
            double keep = Math.Pow(1 - Math.Min(0.9999, Math.Max(0, decayPerHour)), 1.0 / 60);
            return heat * keep + Math.Max(0, noiseThisMinute);
        }

        public static string CellKey(double x, double y, double z, double size)
        {
            return ((long)Math.Floor(x / size)) + ":" + ((long)Math.Floor(y / size)) + ":" + ((long)Math.Floor(z / size));
        }

        public static int PartySize(SpiderConfig c, double heat, double evo)
        {
            double over = c.AttackHeat <= 0 ? 1 : heat / c.AttackHeat;
            int n = (int)Math.Round(c.AttackPartyBase * Math.Max(1, over) * (1 + c.EvoWaveBonus * evo));
            return Math.Max(1, Math.Min(n, c.AttackPartyMax));
        }

        /// <summary>0 calm .. 3 about to attack, for players.</summary>
        public static string Level(SpiderConfig c, double heat)
        {
            double f = c.AttackHeat <= 0 ? 0 : heat / c.AttackHeat;
            if (f < 0.25) return "calm";
            if (f < 0.5) return "the spiders are listening";
            if (f < 0.85) return "the spiders are restless";
            return "an attack is coming";
        }
    }

    public class HeatCell
    {
        public double Heat;
        public double X, Y, Z;     // where the noise comes from (loudest grid last scan)
        public DateTime LastAttackUtc;
    }

    public class NestRecord
    {
        public int Id;
        public double X, Y, Z;          // centre of the main rock
        public double Radius;
        public long PlanetEntityId;
        public long ContentBefore, ContentFull;
        public bool Measured;           // ContentFull taken after the rock was placed
        public DateTime CreatedUtc;
        public string CreatedBy;
        /// <summary>When this nest's next raid comes (set when the nest is made, moved on after each raid).</summary>
        public DateTime NextRaidUtc;
        public int Raids;

        public string Gps(string name)
        {
            return string.Format(CultureInfo.InvariantCulture, "GPS:{0} #{1}:{2:0.0}:{3:0.0}:{4:0.0}:", name, Id, X, Y, Z);
        }
    }

    public class NestStore
    {
        public int NextId = 1;
        public List<NestRecord> Nests = new List<NestRecord>();
        /// <summary>Destroyed or removed nests whose leftover rock still has to be put back to normal ground.</summary>
        public List<NestRecord> CleanUp = new List<NestRecord>();
        /// <summary>Server-wide evolution 0..1 (set back to 0 for a new season with !spiders evolution set 0).</summary>
        public double Evolution;
        public Dictionary<string, HeatCell> Heat = new Dictionary<string, HeatCell>();

        public static bool LastLoadFailed;

        public static NestStore Load(string path)
        {
            LastLoadFailed = false;
            try
            {
                if (!File.Exists(path)) return new NestStore();
                var s = JsonConvert.DeserializeObject<NestStore>(File.ReadAllText(path), new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
                if (s == null) return new NestStore();
                if (s.Nests == null) s.Nests = new List<NestRecord>();
                if (s.CleanUp == null) s.CleanUp = new List<NestRecord>();
                if (s.Heat == null) s.Heat = new Dictionary<string, HeatCell>();
                s.Evolution = EvolutionRules.Clamp(s.Evolution);
                foreach (var n in s.Nests) if (n.Id >= s.NextId) s.NextId = n.Id + 1;
                foreach (var n in s.CleanUp) if (n.Id >= s.NextId) s.NextId = n.Id + 1;
                return s;
            }
            catch (Exception)
            {
                LastLoadFailed = true;
                try { File.Copy(path, path + ".bad", true); } catch (Exception) { }
                return new NestStore();
            }
        }

        public void Save(string path)
        {
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(this, Formatting.Indented));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }

        public NestRecord Add(double x, double y, double z, double radius, long planet, string by, DateTime now)
        {
            var n = new NestRecord { Id = NextId++, X = x, Y = y, Z = z, Radius = radius, PlanetEntityId = planet, CreatedBy = by, CreatedUtc = now };
            Nests.Add(n);
            return n;
        }

        public NestRecord Find(int id) { return Nests.Find(n => n.Id == id); }
    }
}
