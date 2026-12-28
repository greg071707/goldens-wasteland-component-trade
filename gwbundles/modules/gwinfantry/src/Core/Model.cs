// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;

// Game-free code: no Sandbox/VRage references here, so it can be unit-tested anywhere.
namespace GwInfantry.Core
{
    public struct Pos
    {
        public double X, Y, Z;

        public Pos(double x, double y, double z) { X = x; Y = y; Z = z; }

        public double DistanceTo(Pos o)
        {
            double dx = X - o.X, dy = Y - o.Y, dz = Z - o.Z;
            return Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public override string ToString()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0:0},{1:0},{2:0}", X, Y, Z);
        }

        public static Pos operator +(Pos a, Pos b) { return new Pos(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Pos operator -(Pos a, Pos b) { return new Pos(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Pos operator *(Pos a, double k) { return new Pos(a.X * k, a.Y * k, a.Z * k); }
    }

    public class ItemStack
    {
        /// <summary>"TypeId/SubtypeId" without the MyObjectBuilder_ prefix, e.g. "PhysicalGunObject/AutomaticRifleItem".</summary>
        public string ItemId;
        /// <summary>Ore and ingots can be fractional (kg), so this is not a whole number.</summary>
        public double Amount;

        public ItemStack() { }
        public ItemStack(string itemId, double amount) { ItemId = itemId; Amount = amount; }
    }

    public class InfantryConfig
    {
        /// <summary>Settings format; older files are updated to new defaults on load.</summary>
        public int ConfigVersion;
        public bool Enabled = true;
        public int MaxPerPlayer = 2;
        public int MaxPerServer = 20;
        /// <summary>Soldiers per faction, all members together; 0 = no faction limit.</summary>
        public int MaxPerFaction = 10;
        public long HirePrice = 100000;
        /// <summary>Credits per NPC per full day; 0 = no upkeep.</summary>
        public long UpkeepPerDay = 0;
        public int RespawnSeconds = 30;
        /// <summary>
        /// Seconds between soldier spawns. Deploy, respawn, hire and uncryo bring soldiers in one at a time, this far
        /// apart, instead of all at once (a crowd spawning in the same tick could crash the server).
        /// </summary>
        public double SpawnIntervalSeconds = 3;
        /// <summary>False: downed soldiers wait for !npc respawn / !npc deploy instead of coming back by themselves.</summary>
        public bool AutoRespawn = false;
        /// <summary>
        /// True: at the next start-up every hired soldier (bodies and records) is deleted, no refunds, then this turns
        /// itself off. Set once by the 1.10.0 update (config version 4), on Greg's request after the cryo crash.
        /// </summary>
        public bool PurgeAllOnStart = false;
        public double MedRoomRange = 300;
        public int RifleMagazines = 30;
        /// <summary>How far from the soldier or the owner soldiers take rifles, ammo and weld parts from your containers.</summary>
        public double CargoRange = 150;
        public double BackpackFetchRange = 150;
        public double WeldRange = 20;
        /// <summary>Foxhole: a pit about chest deep, so a soldier in it can still see and shoot over the edge.</summary>
        public double FoxholeRadius = 1.0;
        public double FoxholeDepth = 1.2;
        public double FoxholeForeignGridClearance = 30;
        public int NeutralProvokedSeconds = 300;
        public double CryoSearchRange = 300;
        /// <summary>Seconds soldiers stay on duty after their owner goes offline (game crashes), before they pack up.</summary>
        public int OfflineGraceSeconds = 300;
        /// <summary>Follow: NPCs stay this far from the owner.</summary>
        public double FollowDistance = 4;
        /// <summary>Follow: an NPC fighting farther than this from its owner drops the fight and comes back.</summary>
        public double FollowLeash = 120;
        /// <summary>A soldier whose AI came unplugged is only replaced (packed up) when a player is this close; farther away it is left alone.</summary>
        public double DetachedRepairRange = 250;
        /// <summary>!npc attack: how far you can aim to give a target, and how far soldiers chase it before giving up.</summary>
        public double AttackRange = 1200;
        /// <summary>Metres between soldiers in a formation (follow columns, hold/goto spread).</summary>
        public double FormationSpacing = 3;
        /// <summary>Hostile mode: how far from itself a soldier looks for enemy players, NPCs and grids to attack.</summary>
        public double HostileRange = 1200;
        /// <summary>Gap between soldiers in !npc fanout (metres).</summary>
        public double FanOutSpacing = 8;
        /// <summary>!npc spread: metres between soldiers (rings round you, or a line with "line").</summary>
        public double SpreadSpacing = 6;
        /// <summary>!npc dig: metres between foxholes, so each soldier gets its own pit.</summary>
        public double FoxholeSpacing = 3.5;
        /// <summary>Soldiers open their owner's (or faction's) closed doors within this many metres while walking, and close them again after.</summary>
        public double DoorOpenRange = 2.5;
        /// <summary>Near a door soldiers go single file, this many metres apart, so they don't jam it.</summary>
        public double DoorSpacing = 3;
        /// <summary>Soldiers' health (a player has 100).</summary>
        public float Health = 300;
        /// <summary>
        /// The world's bot limit (Total bot limit in the world settings), counting every bot on the server: hired
        /// soldiers, station NPCs, wolves and spiders. 0 = leave the world's setting alone; above 0 = set it at start-up.
        /// </summary>
        public int WorldBotLimit = 0;
        public string BotDefinition = "MyObjectBuilder_HumanoidBot/CombatAstronaut";
        public string StarterWelder = "PhysicalGunObject/WelderItem";
        public string StarterDrill = "PhysicalGunObject/HandDrillItem";
        /// <summary>Rifle every soldier spawns with when it has none (empty = spawn unarmed). Kept out of death backpacks.</summary>
        public string StarterRifle = "PhysicalGunObject/AutomaticRifleItem";
        /// <summary>
        /// Give new soldiers the starter rifle (+ StarterMagazines) when they bring no gun. Off by default since 1.11.4:
        /// soldiers spawn unarmed and take guns from your containers (!npc arm, and automatically after spawning).
        /// </summary>
        public bool GiveStarterRifle = false;
        /// <summary>Magazines for the starter rifle.</summary>
        public int StarterMagazines = 5;
        /// <summary>
        /// Soldiers only pull the trigger when their aim is within this many degrees of the target (the game uses 3,
        /// which is about 2.6 m off at 50 m). Smaller = fewer wasted rounds, but a bit slower to open fire. Restart to apply.
        /// </summary>
        public float AimToleranceDeg = 2.5f;
        /// <summary>Soldiers fire in bursts this long (ms) instead of holding the trigger, so rifle recoil can't walk their aim off. 0 = off.</summary>
        public int BurstMs = 250;
        /// <summary>Soldiers aim at players/NPCs themselves, leading moving targets by the real flight time of their round (rockets included).</summary>
        public bool LeadAim = true;
        /// <summary>Pause between bursts (ms). Never shorter than the gun's own recoil reset time, so each burst starts on target.</summary>
        public int BurstPauseMs = 350;
        /// <summary>!npc arm: how many different guns (rifles, pistols; launchers not counted) a soldier carries.</summary>
        public int ArmGuns = 3;
        /// <summary>!npc arm: magazines taken per gun.</summary>
        public int ArmMagazinesPerGun = 10;
        /// <summary>Seconds a soldier keeps the weapon it just drew before the game's AI may switch it again (it never switches mid-reload).</summary>
        public double WeaponSwitchCooldownSeconds = 6;
        /// <summary>Rockets a soldier keeps with its launcher (!npc arm takes up to this many, !npc stash leaves them).</summary>
        public int LauncherRockets = 6;
        /// <summary>Soldiers fire rockets at enemy grids only from at least this far (metres; they're hurt by their own blast).</summary>
        public double LauncherMinRange = 15;
        /// <summary>...and at most this far. 0 = as far as the rocket flies (its ammo's max trajectory).</summary>
        public double LauncherMaxRange = 0;
        /// <summary>Optional cap (metres) on how far rifles and pistols open fire; 0 = the gun's full reach (default, Greg wants full range).</summary>
        public double RifleEngageRange = 0;
        /// <summary>Extra rifle item ids (mods). Vanilla rifles are always allowed.</summary>
        public List<string> RifleItemIds = new List<string>();

        // ---- Command map (top-down RTS control from the website). Off until CommandUrl and CommandKey are set. ----
        /// <summary>The gw-command worker, e.g. https://gw-command.example.workers.dev (no trailing path).</summary>
        public string CommandUrl = "";
        /// <summary>Same value as the worker's GW_KEY secret.</summary>
        public string CommandKey = "";
        /// <summary>Command map page shown by !npc link.</summary>
        public string CommandMapUrl = "https://greg071707.github.io/goldens-wasteland-hub/command/";
        /// <summary>Seconds between updates while someone has the command map open (nothing is sent for players who don't).</summary>
        public double CommandPushSeconds = 2;
        /// <summary>Seconds between checks for new map viewers and orders while nobody is watching.</summary>
        public double CommandIdleSeconds = 6;
        /// <summary>Enemy and neutral players, NPCs and grids show on your map only within this many metres of you or one of your soldiers.</summary>
        public double CommandSightRange = 400;
        /// <summary>Your own and your faction's grids show on the map within this many metres of you or your soldiers (to board them).</summary>
        public double CommandGridRange = 2500;
        /// <summary>Most grids listed per player.</summary>
        public int CommandMaxGrids = 60;
        /// <summary>Grids with more blocks than this are drawn only partly on the map.</summary>
        public int CommandMaxGridBlocks = 150000;
        /// <summary>Farthest (metres from the soldier) the map can send a soldier in one order.</summary>
        public double CommandMaxOrderDistance = 5000;
        /// <summary>Embark: a soldier gets into a seat once it has walked this close to it.</summary>
        public double EmbarkSeatRange = 6;
        /// <summary>Terrain shown round the squad in the map's close-up view: samples per side and metres between them.</summary>
        public int CommandTerrainSamples = 41;
        public double CommandTerrainStep = 10;

        public static InfantryConfig LoadOrCreate(string path)
        {
            InfantryConfig c = null;
            if (File.Exists(path))
            {
                try { c = JsonConvert.DeserializeObject<InfantryConfig>(File.ReadAllText(path)); }
                catch (Exception) { File.Copy(path, path + ".bad", true); }
            }
            if (c == null) c = new InfantryConfig();
            if (c.RifleItemIds == null) c.RifleItemIds = new List<string>();
            if (c.ConfigVersion < 2)
            {
                // 1.2.0: soldiers pull gear from any of your inventories, so the old 50 m reach was too short.
                if (c.CargoRange < 150) c.CargoRange = 150;
                c.ConfigVersion = 2;
            }
            if (c.ConfigVersion < 3)
            {
                // 1.5.0: the old 2 m deep, 1.5 m radius pit was too deep to shoot out of.
                if (c.FoxholeDepth >= 2.0) c.FoxholeDepth = 1.2;
                if (c.FoxholeRadius >= 1.5) c.FoxholeRadius = 1.0;
                c.ConfigVersion = 3;
            }
            if (c.ConfigVersion < 4)
            {
                // 1.10.0: clean slate. Soldiers left in cryo pods crashed the server when deployed; delete them all once.
                c.PurgeAllOnStart = true;
                c.ConfigVersion = 4;
            }
            if (c.ConfigVersion < 5)
            {
                // 1.11.4: Greg asked for no default weapon; soldiers arm from the base instead.
                c.GiveStarterRifle = false;
                c.ConfigVersion = 5;
            }
            if (c.ConfigVersion < 6)
            {
                // 1.11.6: Greg asked for hostile mode out to 1.2 km; 1.5 deg aim tolerance made firing patchy.
                if (c.HostileRange < 1200) c.HostileRange = 1200;
                if (c.AttackRange < 1200) c.AttackRange = 1200;
                if (c.AimToleranceDeg < 2.5f) c.AimToleranceDeg = 2.5f;
                c.ConfigVersion = 6;
            }
            if (c.ConfigVersion < 7)
            {
                // 1.11.7: rockets use their full range; shorter rifle bursts for accuracy.
                if (c.LauncherMaxRange == 300) c.LauncherMaxRange = 0;
                if (c.BurstMs == 400) c.BurstMs = 250;
                if (c.BurstPauseMs == 300) c.BurstPauseMs = 350;
                c.ConfigVersion = 7;
            }
            if (c.ConfigVersion < 8)
            {
                // 1.11.8: no range cut at all; rifles fire as far as they reach.
                c.RifleEngageRange = 0;
                c.ConfigVersion = 8;
            }
            File.WriteAllText(path, JsonConvert.SerializeObject(c, Formatting.Indented));
            return c;
        }
    }

    public enum NpcState { Active, Dead, AwaitingRespawnCommand, InCryo, Stored }

    /// <summary>New kinds go at the end: saved records store the number.</summary>
    public enum OrderKind { Follow, Hold, Goto, Attack, Board, Exit, Weld, Dig, Recall, Embark }

    public class Order
    {
        public OrderKind Kind;
        public Pos Point;
        public long TargetEntityId;
        /// <summary>Metres between soldiers sent to the same point; 0 = FormationSpacing. Tighter inside stations.</summary>
        public double Spacing;
    }

    public class NpcRecord
    {
        public Guid Id;
        public ulong OwnerSteamId;
        public long OwnerIdentityId;
        public string Name;
        public NpcState State;
        public long CharacterEntityId;
        public long CryoBlockEntityId;
        public DateTime? DiedAtUtc;
        public double RespawnSecondsLeft;
        public long BackpackEntityId;
        public Pos? BackpackPos;
        public DateTime LastUpkeepUtc;
        public Order Order = new Order { Kind = OrderKind.Follow };
        /// <summary>Hostile mode (!npc hostile): seeks out and attacks enemy players, NPCs and grids nearby.</summary>
        public bool Hostile;
        /// <summary>Follow in formation (!npc ffollow) rather than single file along the owner's path (!npc follow).</summary>
        public bool Formation;
        /// <summary>Wears the owner's current armor skins (set by !npc copysuit).</summary>
        public bool CopySkins;
        /// <summary>
        /// The owner's armor-skin proof saved by !npc copysuit (base64). Soldiers keep wearing these skins even after the
        /// owner changes theirs; null while waiting for the owner's game to send it. Unused with SkinsLive.
        /// </summary>
        public string SkinProof;
        /// <summary>!npc copysuit live: the armor skins follow whatever the owner wears now (the old behaviour).</summary>
        public bool SkinsLive;
        /// <summary>Follow in a wide line abreast (!npc fanout).</summary>
        public bool FanOut;
        /// <summary>Faction mate this soldier is lent to (follows and takes orders from them); 0 = with its owner.</summary>
        public long LeaderIdentityId;
        /// <summary>Put in cryo on purpose (!npc cryo): stays switched off until !uncryo, even when the owner logs in.</summary>
        public bool Stowed;
        /// <summary>Packed up while the owner was offline: !npc deploy brings it back next to the owner with its gear.</summary>
        public bool Parked;
        /// <summary>Saved suit from !npc copysuit (character model and HSV colour); null = the bot's own.</summary>
        public string SuitModel;
        public double SuitH, SuitS, SuitV;
        /// <summary>Gear kept while Stored (despawned while the owner was offline or sent home for upkeep).</summary>
        public List<ItemStack> StoredItems = new List<ItemStack>();
        /// <summary>True while sent home for unpaid upkeep; deploy charges what is owed first.</summary>
        public bool UpkeepUnpaid;
    }

    public class NpcRegistry
    {
        [JsonProperty] private List<NpcRecord> m_records = new List<NpcRecord>();

        [JsonIgnore] public IReadOnlyList<NpcRecord> All { get { return m_records; } }

        public void Add(NpcRecord r) { m_records.Add(r); }

        public bool Remove(Guid id) { return m_records.RemoveAll(r => r.Id == id) > 0; }

        public IReadOnlyList<NpcRecord> ForOwner(ulong steamId) { return m_records.FindAll(r => r.OwnerSteamId == steamId); }

        public NpcRecord FindByName(ulong steamId, string name)
        {
            return m_records.Find(r => r.OwnerSteamId == steamId && string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        public NpcRecord FindByCharacter(long entityId)
        {
            if (entityId == 0) return null;
            return m_records.Find(r => r.CharacterEntityId == entityId);
        }

        public string NextFreeName(ulong steamId)
        {
            for (int i = 1; ; i++)
            {
                var n = "Soldier " + i;
                if (FindByName(steamId, n) == null) return n;
            }
        }

        /// <summary>After a world load: NPCs whose character (or cryo pod) is gone become Stored, keeping their gear record.</summary>
        public void Reconcile(Func<long, bool> entityExists)
        {
            foreach (var r in m_records)
            {
                if (r.State == NpcState.Active && !entityExists(r.CharacterEntityId)) { r.State = NpcState.Stored; r.CharacterEntityId = 0; }
                else if (r.State == NpcState.InCryo && (!entityExists(r.CharacterEntityId) || !entityExists(r.CryoBlockEntityId))) { r.State = NpcState.Stored; r.CharacterEntityId = 0; r.CryoBlockEntityId = 0; }
            }
        }

        public void Save(string path)
        {
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonConvert.SerializeObject(this, Formatting.Indented));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        /// <summary>True when the last Load found an unreadable file (kept as .bad).</summary>
        public static bool LastLoadFailed;

        public static NpcRegistry Load(string path)
        {
            LastLoadFailed = false;
            if (!File.Exists(path)) return new NpcRegistry();
            try
            {
                var r = JsonConvert.DeserializeObject<NpcRegistry>(File.ReadAllText(path));
                if (r == null || r.m_records == null) throw new InvalidDataException("empty");
                return r;
            }
            catch (Exception)
            {
                File.Copy(path, path + ".bad", true);
                File.Delete(path);
                LastLoadFailed = true;
                return new NpcRegistry();
            }
        }
    }
}
