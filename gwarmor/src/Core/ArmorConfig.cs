using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace GwArmor.Core
{
    /// <summary>Instance/GwArmor.json. Written with these defaults on first start.</summary>
    public class ArmorConfig
    {
        public bool Enabled = true;

        /// <summary>Share (0–100) of the old blocks' components put back into the base. 100 = same as grinding them.</summary>
        public int RefundPercent = 100;

        /// <summary>Families players may convert to. Remove one to switch it off.</summary>
        public List<string> AllowedTiers = new List<string>(Tiers.All);

        /// <summary>How far away (metres) the grid you look at may be.</summary>
        public double LookRange = 60;

        /// <summary>Biggest group of connected grids (all blocks, not just armor) one command may rebuild.</summary>
        public int MaxBlocksInGroup = 40000;

        /// <summary>Seconds a player waits between conversions.</summary>
        public int CooldownSeconds = 300;

        /// <summary>A quote must be confirmed within this many seconds.</summary>
        public int QuoteSeconds = 120;

        /// <summary>Moving grids (ships) must be slower than this, in m/s. Stations always pass.</summary>
        public double MaxSpeed = 0.5;

        /// <summary>Owner only (false) or owner and the owner's faction (true).</summary>
        public bool FactionMayConvert = true;

        /// <summary>No conversions while GwCleanup's !pvp lockdown is on (reads Instance/GwCleanupPvp.json).</summary>
        public bool BlockDuringPvpLockdown = true;

        /// <summary>Skin subtype put on blocks converted to a concrete family, e.g. the mod's concrete skin.
        /// Empty = keep each block's current skin. (The 6 basic GW_LG_ shapes look like heavy armor without it.)</summary>
        public string ConcreteSkin = "";

        /// <summary>A copy of every grid group is saved here before it is rebuilt (relative to Instance/).</summary>
        public string BackupFolder = "GwArmorBackups";

        /// <summary>Oldest backups beyond this many are deleted.</summary>
        public int KeepBackups = 100;

        public static ArmorConfig LoadOrCreate(string path)
        {
            ArmorConfig cfg = null;
            try
            {
                if (File.Exists(path)) cfg = JsonConvert.DeserializeObject<ArmorConfig>(File.ReadAllText(path),
                    new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
            }
            catch (Exception) { cfg = null; }
            if (cfg == null) cfg = new ArmorConfig();
            cfg.Normalize();
            try { File.WriteAllText(path, JsonConvert.SerializeObject(cfg, Formatting.Indented)); } catch (Exception) { }
            return cfg;
        }

        public void Normalize()
        {
            RefundPercent = Math.Max(0, Math.Min(100, RefundPercent));
            if (AllowedTiers == null) AllowedTiers = new List<string>(Tiers.All);
            var clean = new List<string>();
            foreach (var t in AllowedTiers)
            {
                var p = Tiers.Parse(t);
                if (p != null && !clean.Contains(p)) clean.Add(p);
            }
            AllowedTiers = clean;
            if (LookRange <= 0) LookRange = 60;
            if (MaxBlocksInGroup <= 0) MaxBlocksInGroup = 40000;
            if (CooldownSeconds < 0) CooldownSeconds = 0;
            if (QuoteSeconds <= 0) QuoteSeconds = 120;
            if (MaxSpeed < 0) MaxSpeed = 0.5;
            if (string.IsNullOrWhiteSpace(BackupFolder)) BackupFolder = "GwArmorBackups";
            if (KeepBackups < 1) KeepBackups = 1;
            if (ConcreteSkin == null) ConcreteSkin = "";
        }
    }

    /// <summary>Remembers each player's last quote and conversion time. Game-free so it can be tested.</summary>
    public class QuoteBook
    {
        class Quote { public string Tier; public long GridId; public DateTime At; }

        readonly Dictionary<ulong, Quote> m_quotes = new Dictionary<ulong, Quote>();
        readonly Dictionary<ulong, DateTime> m_lastDone = new Dictionary<ulong, DateTime>();

        public void Remember(ulong steamId, string tier, long gridId, DateTime now)
        {
            m_quotes[steamId] = new Quote { Tier = tier, GridId = gridId, At = now };
        }

        /// <summary>True if this player was quoted this tier for this grid within <paramref name="seconds"/>.</summary>
        public bool HasFreshQuote(ulong steamId, string tier, long gridId, DateTime now, int seconds)
        {
            Quote q;
            return m_quotes.TryGetValue(steamId, out q) && q.Tier == tier && q.GridId == gridId && (now - q.At).TotalSeconds <= seconds;
        }

        public void Forget(ulong steamId) { m_quotes.Remove(steamId); }

        /// <summary>Seconds left on the player's cooldown, 0 if they may convert now.</summary>
        public int CooldownLeft(ulong steamId, DateTime now, int cooldownSeconds)
        {
            DateTime t;
            if (!m_lastDone.TryGetValue(steamId, out t)) return 0;
            var left = cooldownSeconds - (now - t).TotalSeconds;
            return left > 0 ? (int)Math.Ceiling(left) : 0;
        }

        public void Done(ulong steamId, DateTime now) { m_lastDone[steamId] = now; m_quotes.Remove(steamId); }
    }
}
