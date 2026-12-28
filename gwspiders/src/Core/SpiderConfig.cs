// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

// Game-free code: no Sandbox/VRage references here, so it can be unit-tested anywhere.
namespace GwSpiders.Core
{
    public class SpiderTier
    {
        public string Type;
        public double MinEvolution;
    }

    public class LootItem
    {
        public string Item;
        public double Min, Max;
    }

    public class SpiderConfig
    {
        public const int CurrentVersion = 3;
        public int ConfigVersion;

        // ------------------------------------------------------------- join fix (works even with spawning off)
        /// <summary>
        /// Players joining get a world without the server's bot "brains" (clients never use them), and a bot that can't
        /// be written no longer breaks the world download or a world save. This is the fix for "version mismatch" on join.
        /// </summary>
        public bool JoinFix = true;
        /// <summary>Wildlife (spiders, wolves) left without a behavior tree get their tree back, or are removed if that fails.</summary>
        public bool RepairBrokenWildlife = true;
        public int RepairCheckSeconds = 30;

        /// <summary>
        /// The planet's own spiders (planet AnimalSpawnInfo + world Enable spiders) are refused while the plugin runs,
        /// so only GwSpiders' spiders are out. The world setting isn't changed: without the plugin they come back.
        /// </summary>
        public bool TakeOverVanillaSpiders = true;

        // ------------------------------------------------------------- spiders
        /// <summary>Master switch for spawning (the join fix stays on).</summary>
        public bool Enabled = true;
        public List<string> SpiderTypes = new List<string> { "SpaceSpider", "SpaceSpiderBlack", "SpaceSpiderBrown", "SpaceSpiderGreen" };
        /// <summary>All spiders on the server, ambient and nest ones together.</summary>
        public int MaxSpiders = 16;
        /// <summary>World bot slots always left free for other bots (hired soldiers, station crews).</summary>
        public int ReserveBotSlots = 4;
        /// <summary>Only players on foot or in a vehicle within this height of the ground get ambient spiders.</summary>
        public double MaxPlayerHeightAboveGround = 60;
        /// <summary>No spider spawns this close to any grid (bases, parked rovers).</summary>
        public double NoSpawnNearGridMeters = 50;
        /// <summary>
        /// No spiders or nests closer than this to the planet's centre, in metres (e.g. the sea-level radius, to keep
        /// them off the ocean floor). 0 = off. "!spiders here" shows your own distance from the centre.
        /// </summary>
        public double NoSpawnBelowPlanetRadius = 0;

        public bool AmbientEnabled = true;
        public int AmbientCheckSeconds = 90;
        /// <summary>Chance (0..1) per eligible player per check that a group spawns near them.</summary>
        public double AmbientChance = 0.2;
        public double AmbientChanceAtNight = 0.35;
        public int AmbientGroupMin = 1;
        public int AmbientGroupMax = 3;
        public double AmbientMinDistance = 60;
        public double AmbientMaxDistance = 120;
        /// <summary>No ambient spawn for a player who already has this many spiders within 300 m.</summary>
        public int AmbientMaxNearPlayer = 4;

        /// <summary>Spiders with no player within this distance for DespawnAfterSeconds are removed.</summary>
        public double DespawnDistance = 800;
        public int DespawnAfterSeconds = 60;
        /// <summary>Spiders older than this are removed once no player is within 150 m. 0 = never.</summary>
        public int MaxLifetimeMinutes = 30;
        /// <summary>Seconds a dead spider's body stays before it is removed.</summary>
        public int CorpseSeconds = 45;

        // ------------------------------------------------------------- nests
        public bool NestsEnabled = true;
        public int MaxNests = 6;
        /// <summary>Minutes between automatic new nests (one at a time, up to MaxNests). 0 = admins place them only.</summary>
        public int NestAutoMinutes = 45;
        public double NestMinDistanceFromPlayer = 700;
        public double NestMaxDistanceFromPlayer = 1500;
        public double NestMinDistanceFromGrids = 400;
        public double NestMinDistanceBetween = 1000;
        /// <summary>Radius of the main rock in metres; two smaller rocks are added beside it.</summary>
        public double NestRadius = 4.0;
        /// <summary>Voxel material of the nest rock. Empty = the ground's own material at that spot.</summary>
        public string NestMaterial = "";
        /// <summary>A nest spawns spiders only while a player is within this distance.</summary>
        public double NestActiveRange = 350;
        public int NestSpawnSeconds = 40;
        public int NestGroupMin = 1;
        public int NestGroupMax = 2;
        /// <summary>Most living spiders from one nest at a time.</summary>
        public int NestMaxAlive = 5;
        /// <summary>The nest counts as destroyed when this share (0..1) of its rock or less is left.</summary>
        public double NestDestroyedAt = 0.35;
        public int NestCheckSeconds = 10;
        public bool NestGps = true;
        public double NestGpsRange = 600;
        public string NestGpsName = "Spider Nest";
        public bool AnnounceNestDestroyed = true;
        /// <summary>
        /// A destroyed or removed nest's leftover rock is put back to the planet's original ground (once nobody and no
        /// grid is within 30 m), so no lumps or half-dug piles are left behind.
        /// </summary>
        public bool CleanUpDestroyedNests = true;

        // ------------------------------------------------------------- raids
        /// <summary>A nest left alive this long sends a raid at nearby players, and again every RaidEveryHours after.</summary>
        public bool RaidsEnabled = true;
        public double RaidAfterHours = 24;
        public double RaidEveryHours = 24;
        /// <summary>Online players within this distance of the nest are raided; with nobody in range the raid waits.</summary>
        public double RaidTargetRange = 4000;
        /// <summary>Chat warnings to players in range this many minutes before a raid.</summary>
        public List<int> RaidWarningMinutes = new List<int> { 60, 10, 1 };
        /// <summary>How long waves keep coming.</summary>
        public double RaidMinutes = 8;
        public int RaidWaveSeconds = 8;
        /// <summary>Spiders per wave per raided player.</summary>
        public int RaidWaveSize = 12;
        /// <summary>Most raid spiders alive at once, all raids together. This is the "bugs everywhere" number.</summary>
        public int RaidMaxAlive = 150;
        /// <summary>Most raid spiders alive at once round one player (more players share RaidMaxAlive).</summary>
        public int RaidMaxAlivePerPlayer = 60;
        public double RaidSpawnMinDistance = 70;
        public double RaidSpawnMaxDistance = 160;
        /// <summary>Waves pause while the server's sim speed is below this (0..1), so a raid can't sink the server.</summary>
        public double RaidMinSimSpeed = 0.7;
        /// <summary>After a raid ends, its spiders more than 150 m from every player go after this many minutes.</summary>
        public double RaidCleanupMinutes = 3;

        // ------------------------------------------------------------- base noise (Factorio pollution)
        /// <summary>
        /// Busy player bases make noise. Noise builds "heat" in 500 m areas; an area whose heat reaches AttackHeat
        /// draws an attack party from the nearest nest within NoiseReach. Nests near loud areas also raid sooner.
        /// </summary>
        public bool NoiseEnabled = true;
        /// <summary>Noise per minute for each working block of a kind.</summary>
        public Dictionary<string, double> NoisePerMinute = new Dictionary<string, double>
        {
            { "Refinery", 4 }, { "Assembler", 2 }, { "Drill", 3 }, { "Reactor", 1 }, { "Thruster", 0.5 }, { "GasGenerator", 1 }
        };
        public double HeatCellSize = 500;
        /// <summary>Share of heat lost per hour (0..1), so a base that goes quiet calms the spiders down again.</summary>
        public double HeatDecayPerHour = 0.25;
        public double AttackHeat = 600;
        public double NoiseReach = 3000;
        public int AttackCooldownMinutes = 20;
        public int AttackPartyBase = 8;
        public int AttackPartyMax = 40;
        /// <summary>A nest within NoiseReach of an area at half AttackHeat or more counts down to its raid this much faster (1 = twice as fast).</summary>
        public double NoiseRaidSpeedup = 1.0;
        /// <summary>Grids looked at per second (spreads the scan out).</summary>
        public int NoiseGridsPerSecond = 25;

        // ------------------------------------------------------------- evolution
        public bool EvolutionEnabled = true;
        /// <summary>Evolution goes 0..1; each source adds its share of what's left (like Factorio).</summary>
        public double EvoPerHour = 0.0006;
        public double EvoPerNoise = 0.00000005;
        public double EvoPerNestKill = 0.004;
        /// <summary>Spider kinds and the evolution they appear at; newer kinds are picked more often.</summary>
        public List<SpiderTier> SpiderTiers = new List<SpiderTier>
        {
            new SpiderTier { Type = "SpaceSpiderGreen", MinEvolution = 0 },
            new SpiderTier { Type = "SpaceSpider", MinEvolution = 0.15 },
            new SpiderTier { Type = "SpaceSpiderBlack", MinEvolution = 0.35 },
            new SpiderTier { Type = "SpaceSpiderBrown", MinEvolution = 0.6 },
        };
        /// <summary>At evolution 1: spider health x(1+this), waves x(1+EvoWaveBonus), raids and expansion (1-EvoFaster) of the time apart.</summary>
        public double EvoHealthBonus = 1.5;
        public double EvoWaveBonus = 1.0;
        public double EvoFaster = 0.5;

        // ------------------------------------------------------------- expansion
        public bool ExpansionEnabled = true;
        public double ExpansionHours = 3;
        public int ExpansionPartySize = 4;
        public double ExpansionMinDistance = 1000;
        public double ExpansionMaxDistance = 3000;
        /// <summary>Minutes the party needs to build; kill all of it first and there's no new nest.</summary>
        public double ExpansionBuildMinutes = 10;
        public double ExpansionAlertRange = 800;

        // ------------------------------------------------------------- nest loot
        public bool NestLoot = true;
        /// <summary>Items dropped at a destroyed nest ("Ore/Iron", "Ingot/Gold", "Component/SteelPlate" ...), more at higher evolution.</summary>
        public List<LootItem> NestLootItems = new List<LootItem>
        {
            new LootItem { Item = "Ingot/Silver", Min = 50, Max = 150 },
            new LootItem { Item = "Ingot/Gold", Min = 20, Max = 60 },
            new LootItem { Item = "Ingot/Uranium", Min = 10, Max = 30 },
        };
        /// <summary>Space credits to each player within NestLootCreditRange when a nest is destroyed.</summary>
        public long NestLootCredits = 20000;
        public double NestLootCreditRange = 300;
        public double LootEvoBonus = 1.0;

                public static SpiderConfig LoadOrCreate(string path)
        {
            SpiderConfig c = null;
            try
            {
                // Replace: lists in the file replace the defaults instead of being added to them.
                if (File.Exists(path)) c = JsonConvert.DeserializeObject<SpiderConfig>(File.ReadAllText(path), new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace });
            }
            catch (Exception) { c = null; }
            if (c == null) c = new SpiderConfig();
            c.Clamp();
            c.ConfigVersion = CurrentVersion;
            try { File.WriteAllText(path, JsonConvert.SerializeObject(c, Formatting.Indented)); } catch (Exception) { }
            return c;
        }

        /// <summary>Keeps every value in a range that can't break the server.</summary>
        public void Clamp()
        {
            if (SpiderTypes == null || SpiderTypes.Count == 0) SpiderTypes = new List<string> { "SpaceSpider" };
            MaxSpiders = Range(MaxSpiders, 0, 100);
            ReserveBotSlots = Range(ReserveBotSlots, 0, 100);
            RepairCheckSeconds = Range(RepairCheckSeconds, 5, 3600);
            AmbientCheckSeconds = Range(AmbientCheckSeconds, 10, 3600);
            AmbientChance = Range(AmbientChance, 0, 1);
            AmbientChanceAtNight = Range(AmbientChanceAtNight, 0, 1);
            AmbientGroupMin = Range(AmbientGroupMin, 1, 10);
            AmbientGroupMax = Range(AmbientGroupMax, AmbientGroupMin, 10);
            AmbientMinDistance = Range(AmbientMinDistance, 15, 1000);
            AmbientMaxDistance = Range(AmbientMaxDistance, AmbientMinDistance, 1000);
            DespawnDistance = Range(DespawnDistance, 200, 10000);
            DespawnAfterSeconds = Range(DespawnAfterSeconds, 5, 3600);
            CorpseSeconds = Range(CorpseSeconds, 5, 600);
            MaxNests = Range(MaxNests, 0, 50);
            NestRadius = Range(NestRadius, 1.5, 12);
            NestMinDistanceFromPlayer = Range(NestMinDistanceFromPlayer, 50, 20000);
            NestMaxDistanceFromPlayer = Range(NestMaxDistanceFromPlayer, NestMinDistanceFromPlayer, 20000);
            NestActiveRange = Range(NestActiveRange, 50, 5000);
            NestSpawnSeconds = Range(NestSpawnSeconds, 5, 3600);
            NestGroupMin = Range(NestGroupMin, 1, 10);
            NestGroupMax = Range(NestGroupMax, NestGroupMin, 10);
            NestMaxAlive = Range(NestMaxAlive, 1, 30);
            NestDestroyedAt = Range(NestDestroyedAt, 0.01, 0.95);
            NestCheckSeconds = Range(NestCheckSeconds, 2, 600);
            if (RaidWarningMinutes == null) RaidWarningMinutes = new List<int>();
            RaidAfterHours = Range(RaidAfterHours, 0.05, 24 * 30);
            RaidEveryHours = Range(RaidEveryHours, 0.05, 24 * 30);
            RaidTargetRange = Range(RaidTargetRange, 200, 50000);
            RaidMinutes = Range(RaidMinutes, 0.5, 60);
            RaidWaveSeconds = Range(RaidWaveSeconds, 2, 300);
            RaidWaveSize = Range(RaidWaveSize, 1, 100);
            RaidMaxAlive = Range(RaidMaxAlive, 1, 900);
            RaidMaxAlivePerPlayer = Range(RaidMaxAlivePerPlayer, 1, RaidMaxAlive);
            RaidSpawnMinDistance = Range(RaidSpawnMinDistance, 20, 1000);
            RaidSpawnMaxDistance = Range(RaidSpawnMaxDistance, RaidSpawnMinDistance, 1000);
            RaidMinSimSpeed = Range(RaidMinSimSpeed, 0, 1);
            RaidCleanupMinutes = Range(RaidCleanupMinutes, 0, 120);
            if (NoisePerMinute == null) NoisePerMinute = new Dictionary<string, double>();
            HeatCellSize = Range(HeatCellSize, 100, 5000);
            HeatDecayPerHour = Range(HeatDecayPerHour, 0, 1);
            AttackHeat = Range(AttackHeat, 1, 1e9);
            NoiseReach = Range(NoiseReach, 100, 50000);
            AttackCooldownMinutes = Range(AttackCooldownMinutes, 1, 10000);
            AttackPartyBase = Range(AttackPartyBase, 1, 200);
            AttackPartyMax = Range(AttackPartyMax, AttackPartyBase, 500);
            NoiseRaidSpeedup = Range(NoiseRaidSpeedup, 0, 20);
            NoiseGridsPerSecond = Range(NoiseGridsPerSecond, 1, 1000);
            EvoPerHour = Range(EvoPerHour, 0, 1);
            EvoPerNoise = Range(EvoPerNoise, 0, 1);
            EvoPerNestKill = Range(EvoPerNestKill, 0, 1);
            if (SpiderTiers == null) SpiderTiers = new List<SpiderTier>();
            EvoHealthBonus = Range(EvoHealthBonus, 0, 20);
            EvoWaveBonus = Range(EvoWaveBonus, 0, 20);
            EvoFaster = Range(EvoFaster, 0, 0.9);
            ExpansionHours = Range(ExpansionHours, 0.1, 24 * 30);
            ExpansionPartySize = Range(ExpansionPartySize, 1, 30);
            ExpansionMinDistance = Range(ExpansionMinDistance, 100, 20000);
            ExpansionMaxDistance = Range(ExpansionMaxDistance, ExpansionMinDistance, 20000);
            ExpansionBuildMinutes = Range(ExpansionBuildMinutes, 0.5, 600);
            if (NestLootItems == null) NestLootItems = new List<LootItem>();
            NestLootCredits = Math.Max(0, NestLootCredits);
            LootEvoBonus = Range(LootEvoBonus, 0, 20);
            if (string.IsNullOrWhiteSpace(NestGpsName)) NestGpsName = "Spider Nest";
        }

        static int Range(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }
        static double Range(double v, double lo, double hi) { return double.IsNaN(v) ? lo : v < lo ? lo : v > hi ? hi : v; }
    }
}
