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

        public string Gps(string name)
        {
            return string.Format(CultureInfo.InvariantCulture, "GPS:{0} #{1}:{2:0.0}:{3:0.0}:{4:0.0}:", name, Id, X, Y, Z);
        }
    }

    public class NestStore
    {
        public int NextId = 1;
        public List<NestRecord> Nests = new List<NestRecord>();

        public static bool LastLoadFailed;

        public static NestStore Load(string path)
        {
            LastLoadFailed = false;
            try
            {
                if (!File.Exists(path)) return new NestStore();
                var s = JsonConvert.DeserializeObject<NestStore>(File.ReadAllText(path));
                if (s == null) return new NestStore();
                if (s.Nests == null) s.Nests = new List<NestRecord>();
                foreach (var n in s.Nests) if (n.Id >= s.NextId) s.NextId = n.Id + 1;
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
