// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Game.ObjectBuilders.Definitions;
using VRageMath;

namespace GwStore
{
    // Every command is admin only. Short words on purpose: Xbox admins type these with a controller.
    [Category("gwstore")]
    [GwBundles.Core.GwLateCommands]
    internal class StoreCommands : CommandModule
    {
        private const double Reach = 15; // metres from the admin to the store block

        private GwStorePlugin P { get { return GwStorePlugin.Instance; } }

        private string Arg(int i) { return Context.Args.Count > i ? Context.Args[i].Trim() : ""; }

        private Sandbox.ModAPI.IMyStoreBlock Nearby()
        {
            var ch = Context.Player == null ? null : Context.Player.Character;
            if (ch == null || ch.IsDead) { Context.Respond("Stand next to the store block (within " + Reach + " m) and try again."); return null; }
            var store = GwStorePlugin.NearestStore(ch.GetPosition(), Reach);
            if (store == null) Context.Respond("No store block within " + Reach + " m of you.");
            return store;
        }

        [Command("help", "Lists the admin store commands.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Help()
        {
            Context.Respond(
                "Admin store (stand within 15 m of the store):\n" +
                "!gwstore capture <preset>: save this store's current trades as a preset\n" +
                "!gwstore link <preset>: this store refills to that preset\n" +
                "!gwstore unlink: stop this store being an admin store\n" +
                "!gwstore refill: refill every linked store now\n" +
                "!gwstore list / show <preset> / presets\n" +
                "!gwstore add <preset> offer|order <Type/Subtype> <amount> <price>\n" +
                "!gwstore remove <preset> <line>\n" +
                "!gwstore every <minutes> / status / reload");
        }

        [Command("capture", "Saves the trades on the store next to you as a preset. Type !gwstore capture <preset>.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Capture()
        {
            var name = Arg(0).ToLowerInvariant();
            if (name.Length == 0) { Context.Respond("Type: !gwstore capture <preset name>"); return; }
            var store = Nearby();
            if (store == null) return;

            var items = new List<IMyStoreItem>();
            store.GetStoreItems(items);
            var profile = new StoreProfile();
            int skipped = 0;
            foreach (var i in items)
            {
                if (!i.Item.HasValue || i.ItemType != ItemTypes.PhysicalItem) { skipped++; continue; }
                profile.Trades.Add(new StoreTrade
                {
                    Type = i.StoreItemType == StoreItemTypes.Order ? "Order" : "Offer",
                    Item = GwStorePlugin.ShortId((MyDefinitionId)i.Item.Value),
                    Amount = i.Amount,
                    Price = i.PricePerUnit
                });
            }
            if (profile.Trades.Count == 0) { Context.Respond("That store has no item trades to copy. Set up its offers and orders first."); return; }

            bool existed = P.Config.Profiles.ContainsKey(name);
            P.Config.Profiles[name] = profile;
            P.SaveConfig();
            Context.Respond((existed ? "Replaced" : "Saved") + " preset '" + name + "' with " + profile.Trades.Count + " trade(s)" +
                            (skipped > 0 ? " (" + skipped + " gas or grid listing(s) skipped)" : "") +
                            ". Now type !gwstore link " + name + " at each store that should use it.");
        }

        [Command("link", "Makes the store next to you refill to a preset. Type !gwstore link <preset>.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Link()
        {
            var name = Arg(0).ToLowerInvariant();
            if (name.Length == 0 || !P.Config.Profiles.ContainsKey(name))
            {
                Context.Respond("Type: !gwstore link <preset>. Presets: " + Presets());
                return;
            }
            var store = Nearby();
            if (store == null) return;
            if (!GwStorePlugin.OwnerAllowed(store.OwnerId))
            {
                Context.Respond("This store must be owned by an admin or an NPC before it can be linked (players could exploit free trades otherwise).");
                return;
            }
            store.CustomData = GwStorePlugin.SetTag(store.CustomData, name);
            var result = P.RefillOne(store);
            Context.Respond("Linked '" + store.CustomName + "' to preset '" + name + "' and filled it. Copies and pastes of this store stay linked." +
                            (result != null ? "\nNote: " + result : ""));
        }

        [Command("unlink", "Stops the store next to you being an admin store.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Unlink()
        {
            var store = Nearby();
            if (store == null) return;
            if (GwStorePlugin.PresetOf(store) == null) { Context.Respond("That store isn't linked."); return; }
            var items = new List<IMyStoreItem>();
            store.GetStoreItems(items);
            foreach (var i in items) store.RemoveStoreItem(i);
            store.CustomData = GwStorePlugin.RemoveTag(store.CustomData);
            Context.Respond("Unlinked '" + store.CustomName + "' and cleared its listings (they traded from nothing, so they can't stay).");
        }

        [Command("refill", "Refills every linked store now.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Refill()
        {
            Context.Respond(P.RefillAll());
            P.ScheduleNext();
        }

        [Command("list", "Lists linked stores in the loaded world.")]
        [Permission(MyPromoteLevel.Admin)]
        public void List()
        {
            var stores = GwStorePlugin.LinkedStores();
            if (stores.Count == 0) { Context.Respond("No linked stores loaded. Stand at one and type !gwstore link <preset>."); return; }
            var sb = new StringBuilder("Linked stores (" + stores.Count + "):");
            foreach (var s in stores.Take(15))
            {
                var pos = s.GetPosition();
                sb.Append("\n- ").Append(s.CustomName).Append(" -> ").Append(GwStorePlugin.PresetOf(s))
                  .Append(P.IsActive(s) ? "" : " (NOT active: owner or preset problem)")
                  .Append(" at ").Append((int)pos.X).Append(", ").Append((int)pos.Y).Append(", ").Append((int)pos.Z);
            }
            if (stores.Count > 15) sb.Append("\n...and " + (stores.Count - 15) + " more");
            Context.Respond(sb.ToString());
        }

        [Command("presets", "Lists presets.")]
        [Permission(MyPromoteLevel.Admin)]
        public void PresetList() { Context.Respond("Presets: " + Presets()); }

        [Command("show", "Shows a preset's trades. Type !gwstore show <preset>.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Show()
        {
            StoreProfile p;
            var name = Arg(0).ToLowerInvariant();
            if (!P.Config.Profiles.TryGetValue(name, out p)) { Context.Respond("Presets: " + Presets()); return; }
            var sb = new StringBuilder("Preset '" + name + "':");
            for (int i = 0; i < p.Trades.Count; i++)
            {
                var t = p.Trades[i];
                MyDefinitionId id; string disp;
                bool ok = GwStorePlugin.TryParseItem(t.Item, out id, out disp);
                sb.Append("\n").Append(i + 1).Append(". ").Append(GwStorePlugin.IsOffer(t) ? "SELLS " : "BUYS ")
                  .Append(t.Amount.ToString("N0")).Append(" ").Append(ok ? disp : t.Item + " (UNKNOWN ITEM)")
                  .Append(" @ ").Append(t.Price.ToString("N0")).Append(" SC");
            }
            Context.Respond(sb.ToString());
        }

        [Command("add", "Adds a trade to a preset. Type !gwstore add <preset> offer|order <Type/Subtype> <amount> <price>.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Add()
        {
            var name = Arg(0).ToLowerInvariant();
            var kind = Arg(1).ToLowerInvariant();
            int amount, price;
            MyDefinitionId id; string disp;
            if (name.Length == 0 || (kind != "offer" && kind != "order") ||
                !int.TryParse(Arg(3).Replace(",", ""), out amount) || amount <= 0 ||
                !int.TryParse(Arg(4).Replace(",", ""), out price) || price <= 0)
            {
                Context.Respond("Type: !gwstore add <preset> offer|order <Type/Subtype> <amount> <price>\nExample: !gwstore add main offer Ingot/Uranium 500 2000\nOffer = store sells, order = store buys.");
                return;
            }
            if (!GwStorePlugin.TryParseItem(Arg(2), out id, out disp))
            {
                Context.Respond("Unknown item '" + Arg(2) + "'. Use Type/Subtype, e.g. Ingot/Uranium, Component/SteelPlate, Ore/Iron.");
                return;
            }
            StoreProfile p;
            if (!P.Config.Profiles.TryGetValue(name, out p)) { p = new StoreProfile(); P.Config.Profiles[name] = p; }
            p.Trades.Add(new StoreTrade { Type = kind == "order" ? "Order" : "Offer", Item = GwStorePlugin.ShortId(id), Amount = amount, Price = price });
            P.SaveConfig();
            Context.Respond("Added to '" + name + "': " + (kind == "order" ? "BUYS " : "SELLS ") + amount.ToString("N0") + " " + disp +
                            " @ " + price.ToString("N0") + " SC. Linked stores get it at the next refill (or type !gwstore refill).");
        }

        [Command("remove", "Removes line N from a preset. Type !gwstore remove <preset> <line>.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Remove()
        {
            StoreProfile p;
            int n;
            var name = Arg(0).ToLowerInvariant();
            if (!P.Config.Profiles.TryGetValue(name, out p) || !int.TryParse(Arg(1), out n) || n < 1 || n > p.Trades.Count)
            {
                Context.Respond("Type: !gwstore remove <preset> <line>. See line numbers with !gwstore show <preset>.");
                return;
            }
            var t = p.Trades[n - 1];
            p.Trades.RemoveAt(n - 1);
            P.SaveConfig();
            Context.Respond("Removed line " + n + " (" + t.Type + " " + t.Item + ") from '" + name + "'.");
        }

        [Command("every", "Sets how many minutes between automatic refills. Type !gwstore every <minutes>.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Every()
        {
            int m;
            if (!int.TryParse(Arg(0), out m) || m < 1) { Context.Respond("Type: !gwstore every <minutes> (now " + P.Config.RefillMinutes + ")."); return; }
            P.Config.RefillMinutes = m;
            P.SaveConfig();
            P.ScheduleNext();
            Context.Respond("Linked stores now refill every " + m + " minute(s).");
        }

        [Command("status", "Shows refill timing and the last result.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var next = P.NextRefill - DateTime.UtcNow;
            Context.Respond("Admin store: " + GwStorePlugin.LinkedStores().Count + " linked store(s) loaded, " + P.Config.Profiles.Count +
                            " preset(s), refill every " + P.Config.RefillMinutes + " min, next in " + Math.Max(0, (int)next.TotalMinutes) + " min." +
                            (StorePatches.Applied ? "" : "\nWARNING: money rules not active (see Torch log). Linked stores would pay their owner.") +
                            "\nLast: " + P.LastResult);
        }

        [Command("reload", "Reloads Instance/GwStore.json after editing it by hand.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reload()
        {
            Context.Respond(P.LoadConfig() + " " + P.Config.Profiles.Count + " preset(s).");
        }

        private string Presets()
        {
            return P.Config.Profiles.Count == 0 ? "(none yet; make one with !gwstore capture <name>)" : string.Join(", ", P.Config.Profiles.Keys);
        }
    }
}
