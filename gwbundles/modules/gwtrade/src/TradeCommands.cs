// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Sandbox.Definitions;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.World;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwTrade
{
    [GwBundles.Core.GwLateCommands]
    internal class TradeCommands : CommandModule
    {
        // Short on purpose: Xbox players type these with a controller.
        [Command("pb", "Pay a trade bill from your base's cargo near you. Type: !pb <number>")]
        [Permission(MyPromoteLevel.None)]
        public void PayBase() { Pay(false); }

        [Command("pt", "Pay a trade bill from nearby cargo boxes named TRADE. Type: !pt <number>")]
        [Permission(MyPromoteLevel.None)]
        public void PayTrade() { Pay(true); }

        private void Pay(bool trade)
        {
            var plugin = GwTradePlugin.Instance;
            var ctx = Context;
            var player = ctx.Player;
            if (player == null) { ctx.Respond("Use this in game."); return; }

            var id = (ctx.Args.FirstOrDefault() ?? "").Trim().TrimStart('#').ToUpperInvariant();
            if (!Regex.IsMatch(id, "^[A-Z0-9]{6,12}$"))
            {
                ctx.Respond(trade
                    ? "!pt <number> pays your bill from cargo named TRADE near you."
                    : "!pb <number> pays your bill from your base cargo near you.");
                return;
            }
            if (plugin.IsPaid(id)) { ctx.Respond("#" + id + " is already paid."); return; }

            long identity = player.IdentityId;
            string name = player.DisplayName;
            var character = player.Character;

            // The web request must not run on the game thread.
            Task.Run(async () =>
            {
                Bill bill = null;
                string err = null;
                try
                {
                    bill = await plugin.FetchBill(id);
                    if (bill == null) err = "No bill #" + id + " yet. Wait 2 min after it posts.";
                }
                catch (Exception) { err = "Couldn't reach the bill site. Try again."; }

                ctx.Torch.Invoke(() =>
                {
                    if (err != null) { ctx.Respond(err); return; }
                    string msg;
                    string log = Take(plugin, bill, trade, identity, name, character, out msg);
                    ctx.Respond(msg);
                    if (log != null) Task.Run(() => plugin.Notify(log));
                });
            });
        }

        // Runs on the game thread, in one go, so nothing can change between the check and the removal.
        private static string Take(GwTradePlugin plugin, Bill bill, bool trade, long identity, string name, IMyCharacter character, out string msg)
        {
            var cfg = plugin.Config;

            if (plugin.IsPaid(bill.Id)) { msg = "#" + bill.Id + " is already paid."; return null; }

            if (character == null || character.Closed || character.IsDead)
            { msg = "You need to be alive and standing near your cargo."; return null; }
            Vector3D pos = character.GetPosition();

            var faction = MySession.Static.Factions.TryGetPlayerFaction(identity);
            double range = trade
                ? cfg.TradeRange
                : (cfg.BaseRange > 0 ? cfg.BaseRange : MySession.Static.Settings.SyncDistance);

            // 1. Cargo containers in range that this player may use.
            var inventories = new List<MyInventory>();
            foreach (var entity in GwBundles.Core.GwShared.Grids)
            {
                var grid = entity as MyCubeGrid;
                if (grid == null || grid.Closed || grid.Physics == null) continue;
                var vol = grid.PositionComp.WorldVolume;
                if (Vector3D.Distance(vol.Center, pos) > range + vol.Radius) continue;

                foreach (var block in grid.GetFatBlocks())
                {
                    var cargo = block as MyCargoContainer;
                    if (cargo == null) continue;
                    if (Vector3D.Distance(cargo.PositionComp.GetPosition(), pos) > range) continue;

                    bool mine = cargo.OwnerId == identity;
                    if (!mine && faction != null && cargo.OwnerId != 0)
                    {
                        var f = MySession.Static.Factions.TryGetPlayerFaction(cargo.OwnerId);
                        mine = f != null && f.FactionId == faction.FactionId;
                    }

                    if (trade)
                    {
                        var label = cargo.CustomName == null ? "" : cargo.CustomName.ToString();
                        if (label.IndexOf(cfg.TradeLabel, StringComparison.OrdinalIgnoreCase) < 0) continue;
                        if (!cfg.TradeAnyOwner && !mine && cargo.OwnerId != 0) continue;
                    }
                    else if (!mine) continue;

                    var inv = cargo.GetInventory(0) as MyInventory;
                    if (inv != null) inventories.Add(inv);
                }
            }
            if (inventories.Count == 0)
            {
                msg = trade ? "No TRADE cargo of yours in range." : "No cargo of yours in range.";
                return null;
            }

            // 2. What the bill asks for, as game items.
            var need = new List<KeyValuePair<MyDefinitionId, long>>();
            var names = new Dictionary<MyDefinitionId, string>();
            foreach (var row in bill.Rows)
            {
                MyDefinitionId def;
                MyPhysicalItemDefinition item;
                if (!MyDefinitionId.TryParse("MyObjectBuilder_Component/" + row.Key, out def) ||
                    !MyDefinitionManager.Static.TryGetPhysicalItemDefinition(def, out item))
                {
                    msg = "Bill has an item this server doesn't know: " + row.Key + ". Tell an admin.";
                    return null;
                }
                need.Add(new KeyValuePair<MyDefinitionId, long>(def, row.Value));
                names[def] = item.DisplayNameText;
            }
            if (bill.Fee > 0)
            {
                MyDefinitionId fdef;
                MyPhysicalItemDefinition fitem;
                if (!MyDefinitionId.TryParse(cfg.FeeType + "/" + cfg.FeeSubtype, out fdef) ||
                    !MyDefinitionManager.Static.TryGetPhysicalItemDefinition(fdef, out fitem))
                {
                    msg = "Fee item isn't set up right. Tell an admin.";
                    return null;
                }
                need.Add(new KeyValuePair<MyDefinitionId, long>(fdef, bill.Fee));
                names[fdef] = fitem.DisplayNameText;
            }

            // 3. All or nothing: check everything before removing anything.
            var shorts = new List<string>();
            foreach (var n in need)
            {
                long have = 0;
                foreach (var inv in inventories) have += (long)(decimal)inv.GetItemAmount(n.Key);
                if (have < n.Value) shorts.Add(names[n.Key] + " " + (n.Value - have).ToString("N0"));
            }
            if (shorts.Count > 0)
            {
                var shown = string.Join(", ", shorts.Take(4));
                msg = "Short: " + shown + (shorts.Count > 4 ? " +" + (shorts.Count - 4) + " more" : "") + ". Nothing taken.";
                return null;
            }

            // 4. Take it. Mark paid first so a repeat command can't pay twice.
            plugin.MarkPaid(bill.Id, new PaidEntry
            {
                Player = name,
                Faction = faction != null ? faction.Tag : "",
                Via = trade ? "trade boxes" : "base cargo",
                Time = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            });

            long total = 0;
            foreach (var n in need)
            {
                long left = n.Value;
                foreach (var inv in inventories)
                {
                    if (left <= 0) break;
                    long here = (long)(decimal)inv.GetItemAmount(n.Key);
                    long take = Math.Min(here, left);
                    if (take <= 0) continue;
                    inv.RemoveItemsOfType((MyFixedPoint)(decimal)take, n.Key);
                    left -= take;
                    total += take;
                }
            }

            msg = "Paid #" + bill.Id + ". Took " + total.ToString("N0") + " items. Admin told.";
            return "PAID #" + bill.Id + " | " + bill.Name + " | " + name +
                   (faction != null ? " [" + faction.Tag + "]" : "") +
                   " | from " + (trade ? "trade boxes" : "base cargo") +
                   " | spawn it, then post the picture.";
        }
    }
}
