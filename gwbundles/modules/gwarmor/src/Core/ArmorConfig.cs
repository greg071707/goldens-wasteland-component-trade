// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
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

        /// <summary>Skin put on blocks that become one of the 6 basic GW_LG_ concrete shapes (they look like heavy
        /// armor without it). "auto" = the loaded skin whose name contains "Concrete" (see !armor admin skins);
        /// a skin subtype = that skin; "" or "none" = keep each block's current skin.</summary>
        public string ConcreteSkin = "auto";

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
            ConcreteSkin = ConcreteSkin.Trim();
        }
    }

    public static class Skins
    {
        /// <summary>True for the blocks the concrete skin is put on: the 6 basic GW_LG_ concrete shapes.</summary>
        public static bool NeedsConcreteSkin(string blockId)
        {
            var sub = blockId ?? "";
            int i = sub.IndexOf('/');
            if (i >= 0) sub = sub.Substring(i + 1);
            return sub.StartsWith("GW_LG_");
        }

        /// <summary>The skin to use for the ConcreteSkin setting, given the skins the server has loaded. Null = keep skins.</summary>
        public static string Pick(string setting, IEnumerable<string> loaded)
        {
            var s = (setting ?? "").Trim();
            if (s.Length == 0 || s.Equals("none", StringComparison.OrdinalIgnoreCase)) return null;
            var list = new List<string>(loaded ?? new string[0]);
            if (!s.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var k in list) if (k.Equals(s, StringComparison.OrdinalIgnoreCase)) return k;
                return null;
            }
            var concrete = list.FindAll(k => k.IndexOf("Concrete", StringComparison.OrdinalIgnoreCase) >= 0);
            if (concrete.Count == 0) return null;
            concrete.Sort((a, b) =>
            {
                // Golden's own skin first, then the shortest (plainest) name
                int ga = a.StartsWith("GW", StringComparison.OrdinalIgnoreCase) ? 0 : 1, gb = b.StartsWith("GW", StringComparison.OrdinalIgnoreCase) ? 0 : 1;
                if (ga != gb) return ga - gb;
                if (a.Length != b.Length) return a.Length - b.Length;
                return string.CompareOrdinal(a, b);
            });
            return concrete[0];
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
