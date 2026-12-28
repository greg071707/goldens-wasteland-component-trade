// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Newtonsoft.Json;
using NLog;
using Sandbox.Definitions;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Torch;
using Torch.API;
using VRage;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Game.ObjectBuilders.Definitions;
using VRageMath;

namespace GwStore
{
    // One preset trade. Type is "Offer" (the store sells it to players) or "Order" (the store buys it from players).
    // Item is short form, for example "Ingot/Uranium", "Component/SteelPlate", "Ore/Iron", "AmmoMagazine/NATO_25x184mm".
    public class StoreTrade
    {
        public string Type = "Offer";
        public string Item = "";
        public int Amount = 0;
        public int Price = 0;
    }

    public class StoreProfile
    {
        public List<StoreTrade> Trades = new List<StoreTrade>();
    }

    public class StoreConfig
    {
        // How often linked stores are put back to their preset trades.
        public int RefillMinutes = 60;

        // How often the world is checked for newly built or pasted linked stores (they get filled straight away).
        public int NewStoreCheckSeconds = 60;

        // true: listings on a linked store that are not in its preset are removed at each refill,
        // so the store always shows exactly the preset.
        public bool RemoveOtherListings = true;

        // Say "Admin stores restocked" in server chat after each automatic refill.
        public bool Announce = false;

        public Dictionary<string, StoreProfile> Profiles = new Dictionary<string, StoreProfile>();
    }

    public class GwStorePlugin : GwBundles.Core.GwModule
    {
        public static GwStorePlugin Instance;
        public StoreConfig Config = new StoreConfig();

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private string _cfgPath;
        private DateTime _nextRefill = DateTime.MaxValue;

        public DateTime LastRefill = DateTime.MinValue;
        public string LastResult = "Not run yet.";

        public override void Init(ITorchBase torch)
        {
            base.Init(torch);
            Instance = this;
            _cfgPath = Path.Combine(StoragePath, "GwStore.json");
            LoadConfig();
            // First refill 2 minutes after start, once the world has loaded.
            _nextRefill = DateTime.UtcNow.AddMinutes(2);
            Log.Info("GwStore loaded. " + Config.Profiles.Count + " preset(s).");
            StorePatches.Apply(torch);
        }

        public string LoadConfig()
        {
            string note = "Loaded.";
            if (File.Exists(_cfgPath))
            {
                try { Config = JsonConvert.DeserializeObject<StoreConfig>(File.ReadAllText(_cfgPath)) ?? new StoreConfig(); }
                catch (Exception e)
                {
                    Log.Error(e, "GwStore.json could not be read. Fix the file; the old settings stay in use.");
                    return "GwStore.json has an error (see Torch log). Nothing changed.";
                }
            }
            if (Config.Profiles == null) Config.Profiles = new Dictionary<string, StoreProfile>();
            // Preset names are not case sensitive.
            Config.Profiles = Config.Profiles.ToDictionary(k => k.Key.Trim().ToLowerInvariant(), v => v.Value ?? new StoreProfile());
            foreach (var p in Config.Profiles.Values) if (p.Trades == null) p.Trades = new List<StoreTrade>();
            SaveConfig();
            return note;
        }

        public void SaveConfig()
        {
            try { File.WriteAllText(_cfgPath, JsonConvert.SerializeObject(Config, Formatting.Indented)); }
            catch (Exception e) { Log.Warn(e, "GwStore could not save its config."); }
        }

        public void ScheduleNext()
        {
            _nextRefill = DateTime.UtcNow.AddMinutes(Math.Max(1, Config.RefillMinutes));
        }

        public DateTime NextRefill { get { return _nextRefill; } }

        private DateTime _nextNewCheck = DateTime.UtcNow.AddMinutes(2);
        private readonly HashSet<long> _seen = new HashSet<long>();

        // Called by Torch on the game thread, every tick.
        public override void Update()
        {
            var now = DateTime.UtcNow;
            if (now >= _nextRefill)
            {
                ScheduleNext();
                _nextNewCheck = now.AddSeconds(Math.Max(10, Config.NewStoreCheckSeconds));
                try
                {
                    var text = RefillAll();
                    Log.Info("Auto refill: " + text.Replace('\n', ' '));
                    if (Config.Announce)
                        MyVisualScriptLogicProvider.SendChatMessage("Admin stores restocked.", "Server", 0, "Green");
                }
                catch (Exception e) { Log.Error(e, "GwStore refill failed."); }
                return;
            }
            if (now >= _nextNewCheck)
            {
                _nextNewCheck = now.AddSeconds(Math.Max(10, Config.NewStoreCheckSeconds));
                try
                {
                    // Stores built from a blueprint or pasted since the last look get filled straight away.
                    foreach (var store in LinkedStores())
                        if (_seen.Add(store.EntityId)) RefillOne(store);
                }
                catch (Exception e) { Log.Error(e, "GwStore new store check failed."); }
            }
        }

        // ---------- helpers shared with the commands ----------

        public static string ShortId(MyDefinitionId id)
        {
            var t = id.TypeId.ToString();
            if (t.StartsWith("MyObjectBuilder_")) t = t.Substring("MyObjectBuilder_".Length);
            return t + "/" + id.SubtypeName;
        }

        public static bool TryParseItem(string text, out MyDefinitionId id, out string display)
        {
            id = default(MyDefinitionId);
            display = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var s = text.Trim();
            if (!s.StartsWith("MyObjectBuilder_")) s = "MyObjectBuilder_" + s;
            MyPhysicalItemDefinition def;
            if (!MyDefinitionId.TryParse(s, out id)) return false;
            if (!MyDefinitionManager.Static.TryGetPhysicalItemDefinition(id, out def)) return false;
            display = def.DisplayNameText;
            return true;
        }

        public static bool IsOffer(StoreTrade t)
        {
            return !string.Equals((t.Type ?? "").Trim(), "Order", StringComparison.OrdinalIgnoreCase);
        }

        public static Sandbox.ModAPI.IMyStoreBlock FindStore(long entityId)
        {
            MyEntity e;
            if (!MyEntities.TryGetEntityById(entityId, out e)) return null;
            var store = e as Sandbox.ModAPI.IMyStoreBlock;
            if (store == null || store.Closed || store.MarkedForClose) return null;
            return store;
        }

        // Nearest store block to a point, within range metres.
        public static Sandbox.ModAPI.IMyStoreBlock NearestStore(Vector3D pos, double range)
        {
            Sandbox.ModAPI.IMyStoreBlock best = null;
            double bestDist = range;
            foreach (var entity in GwBundles.Core.GwShared.Grids)
            {
                var grid = entity as MyCubeGrid;
                if (grid == null || grid.Closed) continue;
                var vol = grid.PositionComp.WorldVolume;
                if (Vector3D.Distance(vol.Center, pos) > range + vol.Radius) continue;
                foreach (var block in grid.GetFatBlocks())
                {
                    var store = block as Sandbox.ModAPI.IMyStoreBlock;
                    if (store == null) continue;
                    double d = Vector3D.Distance(block.PositionComp.GetPosition(), pos);
                    if (d <= bestDist) { bestDist = d; best = store; }
                }
            }
            return best;
        }

        // Only stores owned by an NPC or by an admin (moderator and below don't count) may be refilled.
        public static bool OwnerAllowed(long ownerId)
        {
            if (ownerId == 0) return false;
            if (MySession.Static.Players.IdentityIsNpc(ownerId)) return true;
            ulong steam = MySession.Static.Players.TryGetSteamId(ownerId);
            if (steam == 0) return false;
            return MySession.Static.GetUserPromoteLevel(steam) >= MyPromoteLevel.Admin;
        }

        // The link lives in the block's Custom Data as a line "gwstore:<preset>", so copies, pastes and
        // blueprints of a linked store are linked too.
        private static readonly System.Text.RegularExpressions.Regex TagRx =
            new System.Text.RegularExpressions.Regex(@"^\s*gwstore\s*:\s*([A-Za-z0-9_\-]+)\s*$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Multiline);

        public static string PresetOf(Sandbox.ModAPI.IMyStoreBlock store)
        {
            var data = store.CustomData;
            if (string.IsNullOrEmpty(data) || data.IndexOf("gwstore", StringComparison.OrdinalIgnoreCase) < 0) return null;
            var m = TagRx.Match(data);
            return m.Success ? m.Groups[1].Value.ToLowerInvariant() : null;
        }

        public static string SetTag(string data, string preset)
        {
            var line = "gwstore:" + preset;
            if (string.IsNullOrEmpty(data)) return line;
            if (TagRx.IsMatch(data)) return TagRx.Replace(data, line, 1);
            return line + "\n" + data;
        }

        public static string RemoveTag(string data)
        {
            if (string.IsNullOrEmpty(data)) return data;
            return TagRx.Replace(data, "").Trim('\r', '\n');
        }

        // True when this store's trades run on GwStore rules: tagged, owner allowed, preset exists.
        public bool IsActive(Sandbox.ModAPI.IMyStoreBlock store)
        {
            var preset = PresetOf(store);
            return preset != null && Config.Profiles.ContainsKey(preset) && OwnerAllowed(store.OwnerId);
        }

        public static List<Sandbox.ModAPI.IMyStoreBlock> LinkedStores()
        {
            var list = new List<Sandbox.ModAPI.IMyStoreBlock>();
            foreach (var entity in GwBundles.Core.GwShared.Grids)
            {
                var grid = entity as MyCubeGrid;
                if (grid == null || grid.Closed || grid.Physics == null) continue; // skip projections
                foreach (var block in grid.GetFatBlocks())
                {
                    var store = block as Sandbox.ModAPI.IMyStoreBlock;
                    if (store != null && !store.Closed && PresetOf(store) != null) list.Add(store);
                }
            }
            return list;
        }

        // Lets players use the store without being in the owner's faction.
        public static void OpenToEveryone(Sandbox.ModAPI.IMyStoreBlock store)
        {
            try
            {
                var prop = store.GetType().GetProperty("AnyoneCanUse", BindingFlags.Public | BindingFlags.Instance);
                if (prop != null && prop.CanWrite && !(bool)prop.GetValue(store)) prop.SetValue(store, true);
            }
            catch (Exception e) { Log.Warn(e, "GwStore could not switch on 'anyone can use'."); }
        }

        // ---------- refill ----------

        public string RefillAll()
        {
            int ok = 0;
            var problems = new List<string>();
            foreach (var store in LinkedStores())
            {
                _seen.Add(store.EntityId);
                string err = RefillOne(store);
                if (err == null) ok++;
                else problems.Add((store.CustomName ?? "store") + ": " + err);
            }
            LastRefill = DateTime.UtcNow;
            var sb = new StringBuilder("Refilled " + ok + " of " + (ok + problems.Count) + " linked store(s).");
            foreach (var p in problems.Take(6)) sb.Append("\n- ").Append(p);
            if (problems.Count > 6) sb.Append("\n...and " + (problems.Count - 6) + " more");
            LastResult = sb.ToString();
            return LastResult;
        }

        // Returns null when fine, otherwise a short reason.
        public string RefillOne(Sandbox.ModAPI.IMyStoreBlock store)
        {
            var preset = PresetOf(store);
            if (preset == null) return "not linked";
            if (!OwnerAllowed(store.OwnerId)) return "owner isn't an admin or NPC; skipped";
            if (MySession.Static.Factions.TryGetPlayerFaction(store.OwnerId) == null)
                return "owner isn't in a faction, so players can't trade with it (put the owner in a faction)";
            OpenToEveryone(store);

            StoreProfile profile;
            if (!Config.Profiles.TryGetValue(preset, out profile))
                return "preset '" + preset + "' doesn't exist";

            // 1. Work out the preset as game items.
            var wanted = new List<KeyValuePair<StoreTrade, MyDefinitionId>>();
            var bad = new List<string>();
            foreach (var t in profile.Trades)
            {
                MyDefinitionId id; string disp;
                if (t.Amount <= 0 || t.Price <= 0 || !TryParseItem(t.Item, out id, out disp)) { bad.Add(t.Item); continue; }
                wanted.Add(new KeyValuePair<StoreTrade, MyDefinitionId>(t, id));
            }

            // 2. Listings: put each preset trade back to full amount and price.
            var current = new List<IMyStoreItem>();
            store.GetStoreItems(current);
            var used = new HashSet<long>();
            foreach (var w in wanted)
            {
                var type = IsOffer(w.Key) ? StoreItemTypes.Offer : StoreItemTypes.Order;
                var match = current.FirstOrDefault(i => !used.Contains(i.Id) && i.StoreItemType == type &&
                                                        i.Item.HasValue && (MyDefinitionId)i.Item.Value == w.Value);
                if (match != null)
                {
                    used.Add(match.Id);
                    if (match.Amount == w.Key.Amount && match.PricePerUnit == w.Key.Price && match.IsCustomStoreItem) continue;
                    // Replace instead of editing in place, so every client sees the new numbers.
                    store.RemoveStoreItem(match);
                }
                var item = store.CreateStoreItem(w.Value, w.Key.Amount, w.Key.Price, type);
                // "Custom" items are the game's server-side kind: offers are created from nothing for the buyer,
                // and what players sell to orders is simply removed. No cargo is involved. StorePatches makes
                // sure no credits end up with the owner or their faction.
                item.IsCustomStoreItem = true;
                store.InsertStoreItem(item);
            }
            if (Config.RemoveOtherListings)
                foreach (var i in current)
                    // Anything not matched to a preset trade (including extra copies) goes.
                    if (!used.Contains(i.Id) && store.GetStoreItemById(i.Id) != null)
                        store.RemoveStoreItem(i);

            if (bad.Count > 0)
                return "refilled, but skipped unknown or zero items: " + string.Join(", ", bad.Take(5));
            return null;
        }
    }
}
