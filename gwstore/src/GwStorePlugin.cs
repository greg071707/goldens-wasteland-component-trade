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

    // A store block that an admin linked with !gwstore link. Only linked stores are ever refilled.
    public class LinkedStore
    {
        public long EntityId;
        public string Profile = "";
        public long OwnerId;
        public string Name = "";
    }

    public class StoreConfig
    {
        // How often linked stores are put back to their preset trades.
        public int RefillMinutes = 60;

        // true: listings on a linked store that are not in its preset are removed at each refill,
        // so the store always shows exactly the preset.
        public bool RemoveOtherListings = true;

        // Player-owned stores sell from cargo on the same grid. true: before each refill, cargo containers on
        // the store's grid whose name contains StockTag are topped up so every offer has its full amount in stock.
        public bool StockOffers = true;
        public string StockTag = "[STOCK]";

        // true: items players sold to the store's orders are deleted from the [STOCK] cargo at each refill
        // (unless the same item is also an offer), so the cargo never fills up.
        public bool ClearOrderItems = true;

        // true: the store owner's credits are topped up so the store can always pay for every order in full.
        public bool TopUpOwnerCredits = true;

        // Extra credits kept on the owner above what the orders need.
        public long CreditBuffer = 0;

        // Say "Admin stores restocked" in server chat after each automatic refill.
        public bool Announce = false;

        public Dictionary<string, StoreProfile> Profiles = new Dictionary<string, StoreProfile>();
        public List<LinkedStore> Stores = new List<LinkedStore>();
    }

    public class GwStorePlugin : TorchPluginBase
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
            Log.Info("GwStore loaded. " + Config.Stores.Count + " linked store(s), " + Config.Profiles.Count + " preset(s).");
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
            if (Config.Stores == null) Config.Stores = new List<LinkedStore>();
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

        // Called by Torch on the game thread, every tick.
        public override void Update()
        {
            if (DateTime.UtcNow < _nextRefill) return;
            ScheduleNext();
            if (Config.Stores.Count == 0) return;
            try
            {
                var text = RefillAll();
                Log.Info("Auto refill: " + text.Replace('\n', ' '));
                if (Config.Announce)
                    MyVisualScriptLogicProvider.SendChatMessage("Admin stores restocked.", "Server", 0, "Green");
            }
            catch (Exception e) { Log.Error(e, "GwStore refill failed."); }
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
            foreach (var entity in MyEntities.GetEntities())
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

        // ---------- refill ----------

        public string RefillAll()
        {
            int ok = 0;
            var problems = new List<string>();
            foreach (var link in Config.Stores.ToList())
            {
                string err = RefillOne(link);
                if (err == null) ok++;
                else problems.Add((string.IsNullOrEmpty(link.Name) ? "#" + link.EntityId : link.Name) + ": " + err);
            }
            LastRefill = DateTime.UtcNow;
            var sb = new StringBuilder("Refilled " + ok + " of " + (ok + problems.Count) + " store(s).");
            foreach (var p in problems.Take(6)) sb.Append("\n- ").Append(p);
            if (problems.Count > 6) sb.Append("\n...and " + (problems.Count - 6) + " more");
            LastResult = sb.ToString();
            return LastResult;
        }

        // Returns null when fine, otherwise a short reason.
        public string RefillOne(LinkedStore link)
        {
            var store = FindStore(link.EntityId);
            if (store == null)
                // Could just be unloaded; the link is kept until an admin types !gwstore unlink.
                return "not loaded or destroyed";
            link.Name = store.CustomName ?? link.Name;

            if (store.OwnerId != link.OwnerId) return "owner changed since it was linked; skipped (relink it)";
            if (!OwnerAllowed(store.OwnerId)) return "owner is no longer an admin or NPC; skipped";

            StoreProfile profile;
            if (!Config.Profiles.TryGetValue((link.Profile ?? "").ToLowerInvariant(), out profile))
                return "preset '" + link.Profile + "' doesn't exist";

            // 1. Work out the preset as game items.
            var wanted = new List<KeyValuePair<StoreTrade, MyDefinitionId>>();
            var bad = new List<string>();
            foreach (var t in profile.Trades)
            {
                MyDefinitionId id; string disp;
                if (t.Amount <= 0 || t.Price <= 0 || !TryParseItem(t.Item, out id, out disp)) { bad.Add(t.Item); continue; }
                wanted.Add(new KeyValuePair<StoreTrade, MyDefinitionId>(t, id));
            }

            // 2. Stock cargo: top up offers, clear order-only items.
            string stockNote = null;
            if (Config.StockOffers || Config.ClearOrderItems)
                stockNote = Restock(store, wanted);

            // 3. Listings: put each preset trade back to full amount and price.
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
                    if (match.Amount == w.Key.Amount && match.PricePerUnit == w.Key.Price) continue;
                    // Replace instead of editing in place, so every client sees the new numbers.
                    store.RemoveStoreItem(match);
                }
                var item = store.CreateStoreItem(w.Value, w.Key.Amount, w.Key.Price, type);
                store.InsertStoreItem(item);
            }
            if (Config.RemoveOtherListings)
                foreach (var i in current)
                    // Anything not matched to a preset trade (including extra copies) goes.
                    if (!used.Contains(i.Id) && store.GetStoreItemById(i.Id) != null)
                        store.RemoveStoreItem(i);

            // 4. Credits for orders.
            if (Config.TopUpOwnerCredits)
            {
                long need = Config.CreditBuffer;
                foreach (var w in wanted) if (!IsOffer(w.Key)) need += (long)w.Key.Amount * w.Key.Price;
                if (need > 0 && !Banking.TopUp(store.OwnerId, need))
                    stockNote = (stockNote == null ? "" : stockNote + "; ") + "couldn't top up owner credits";
            }

            if (bad.Count > 0)
                return "refilled, but skipped unknown or zero items: " + string.Join(", ", bad.Take(5));
            return stockNote;
        }

        // Tops up [STOCK] cargo on the store's grid. Returns null when fine.
        private string Restock(Sandbox.ModAPI.IMyStoreBlock store, List<KeyValuePair<StoreTrade, MyDefinitionId>> wanted)
        {
            var grid = store.CubeGrid as MyCubeGrid;
            if (grid == null) return null;
            var boxes = new List<MyInventory>();
            foreach (var block in grid.GetFatBlocks())
            {
                var cargo = block as MyCargoContainer;
                if (cargo == null) continue;
                var name = cargo.CustomName == null ? "" : cargo.CustomName.ToString();
                if (name.IndexOf(Config.StockTag ?? "[STOCK]", StringComparison.OrdinalIgnoreCase) < 0) continue;
                var inv = cargo.GetInventory(0) as MyInventory;
                if (inv != null) boxes.Add(inv);
            }

            bool hasOffers = wanted.Any(w => IsOffer(w.Key));
            if (boxes.Count == 0)
            {
                if (hasOffers && Config.StockOffers && !MySession.Static.Players.IdentityIsNpc(store.OwnerId))
                    return "no cargo named " + Config.StockTag + " on its grid, so offers may show as out of stock";
                return null;
            }

            var offerIds = new HashSet<MyDefinitionId>(wanted.Where(w => IsOffer(w.Key)).Select(w => w.Value));
            bool full = false;

            if (Config.ClearOrderItems)
                foreach (var w in wanted)
                {
                    if (IsOffer(w.Key) || offerIds.Contains(w.Value)) continue;
                    foreach (var inv in boxes)
                    {
                        var have = inv.GetItemAmount(w.Value);
                        if (have > 0) inv.RemoveItemsOfType(have, w.Value);
                    }
                }

            if (Config.StockOffers)
            {
                // Offers of the same item add up.
                var need = new Dictionary<MyDefinitionId, long>();
                foreach (var w in wanted)
                    if (IsOffer(w.Key))
                    {
                        long n; need.TryGetValue(w.Value, out n);
                        need[w.Value] = n + w.Key.Amount;
                    }

                foreach (var kv in need)
                {
                    long have = 0;
                    foreach (var inv in boxes) have += (long)(decimal)inv.GetItemAmount(kv.Key);
                    long missing = kv.Value - have;
                    if (missing <= 0) continue;
                    var ob = VRage.ObjectBuilders.MyObjectBuilderSerializer.CreateNewObject(kv.Key);
                    foreach (var inv in boxes)
                    {
                        if (missing <= 0) break;
                        long fits = (long)Math.Floor((double)(decimal)inv.ComputeAmountThatFits(kv.Key));
                        long add = Math.Min(fits, missing);
                        if (add <= 0) continue;
                        inv.AddItems((MyFixedPoint)(decimal)add, ob);
                        missing -= add;
                    }
                    if (missing > 0) full = true;
                }
            }
            return full ? Config.StockTag + " cargo is full, some offers are short" : null;
        }
    }

    // Credits. Reached by reflection so a game update that renames an overload doesn't stop the plugin loading.
    public static class Banking
    {
        private static MethodInfo _get, _change;
        private static bool _looked;

        private static void Find()
        {
            if (_looked) return;
            _looked = true;
            var t = typeof(MySession).Assembly.GetType("Sandbox.Game.SessionComponents.MyBankingSystem");
            if (t == null) return;
            foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Static))
            {
                var p = m.GetParameters();
                if (m.Name == "GetBalance" && p.Length == 1 && p[0].ParameterType == typeof(long)) _get = m;
                if (m.Name == "ChangeBalance" && p.Length >= 2 && p[0].ParameterType == typeof(long) && p[1].ParameterType == typeof(long)
                    && p.Skip(2).All(x => x.IsOptional)) _change = m;
            }
        }

        public static long? Balance(long identityId)
        {
            Find();
            if (_get == null) return null;
            try { return Convert.ToInt64(_get.Invoke(null, new object[] { identityId })); }
            catch { return null; }
        }

        // Makes sure the identity has at least 'need' credits.
        public static bool TopUp(long identityId, long need)
        {
            Find();
            if (_get == null || _change == null) return false;
            try
            {
                var bal = Balance(identityId);
                if (bal == null) return false;
                if (bal.Value >= need) return true;
                var args = new object[_change.GetParameters().Length];
                args[0] = identityId;
                args[1] = need - bal.Value;
                for (int i = 2; i < args.Length; i++) args[i] = Type.Missing;
                _change.Invoke(null, BindingFlags.OptionalParamBinding, null, args, null);
                return true;
            }
            catch { return false; }
        }
    }
}
