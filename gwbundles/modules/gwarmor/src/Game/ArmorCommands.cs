// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Linq;
using GwArmor.Core;
using Sandbox.Game.Entities;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwArmor.Game
{
    // !armor                      help
    // !armor <family>             quote for the grid you look at (cost, what's missing)
    // !armor <family> confirm     do it (needs a quote for the same grid in the last 2 minutes)
    // !armor admin ...            reload, backups, restore <n>
    [GwBundles.Core.GwLateCommands]
    internal class ArmorCommands : CommandModule
    {
        ArmorPlugin P { get { return ArmorPlugin.Instance; } }
        ArmorConfig C { get { return P.Config; } }

        string Arg(int i) { return Context.Args.Count > i ? Context.Args[i] : null; }

        bool IsAdmin { get { return Context.Player == null || Context.Player.PromoteLevel >= MyPromoteLevel.Admin; } }

        string Help()
        {
            var tiers = string.Join(", ", C.AllowedTiers);
            return "Change the armor of the base or vehicle you look at. Components come out of its cargo; the old armor's components go back in" +
                   (C.RefundPercent < 100 ? " (" + C.RefundPercent + "%)" : "") + ".\n" +
                   "!armor <type> - see the cost\n" +
                   "!armor <type> confirm - do it\n" +
                   "Types: " + tiers + ". Concrete types are large grid only.\n" +
                   "Damaged or unfinished blocks are skipped: weld them first. Get out of seats and undock ships first.";
        }

        [Command("armor", "Change a base's or vehicle's armor: light, heavy, condensedheavy, concrete, reinforced, condensedconcrete. !armor for help.")]
        [Permission(MyPromoteLevel.None)]
        public void Armor()
        {
            var first = (Arg(0) ?? "").ToLowerInvariant();
            if (first == "" || first == "help") { Context.Respond(Help()); return; }
            if (first == "admin") { Admin(); return; }

            var player = Context.Player;
            if (player == null) { Context.Respond("Use this in game."); return; }
            if (!C.Enabled) { Context.Respond("Armor changes are switched off right now."); return; }

            var tier = Tiers.Parse(first);
            if (tier == null) { Context.Respond("Unknown armor type '" + first + "'.\n" + Help()); return; }
            if (!C.AllowedTiers.Contains(tier)) { Context.Respond(Tiers.Label(tier) + " is switched off on this server."); return; }
            bool confirm = string.Equals(Arg(1), "confirm", StringComparison.OrdinalIgnoreCase);

            string why;
            var grid = P.Converter.LookedAt(player, out why);
            if (grid == null) { Context.Respond(why); return; }
            var group = Converter.Group(grid, GridLinkTypeEnum.Mechanical);
            var main = Converter.Main(group);

            var problem = P.Converter.Check(player, group, false);
            if (problem != null) { Context.Respond(problem); return; }

            var plan = P.Converter.PlanFor(group, tier);
            var invs = Converter.Inventories(group, player.IdentityId);
            var missing = Planner.Missing(plan, Converter.Available(invs, plan.ToPay.Select(kv => kv.Key)));

            if (!confirm)
            {
                var text = Planner.Describe(plan, main.DisplayName, missing, Defs.ComponentName);
                if (plan.Converted > 0 && missing.Count == 0)
                {
                    P.Quotes.Remember(player.SteamUserId, tier, main.EntityId, DateTime.UtcNow);
                    text += "\nType !armor " + first + " confirm within " + C.QuoteSeconds + " s to do it.";
                    int cd = P.Quotes.CooldownLeft(player.SteamUserId, DateTime.UtcNow, C.CooldownSeconds);
                    if (cd > 0) text += " (You can convert again in " + cd + " s.)";
                }
                Context.Respond(text);
                return;
            }

            if (!P.Quotes.HasFreshQuote(player.SteamUserId, tier, main.EntityId, DateTime.UtcNow, C.QuoteSeconds))
            { Context.Respond("Check the cost first: !armor " + first + " (then confirm within " + C.QuoteSeconds + " s)."); return; }
            int left = P.Quotes.CooldownLeft(player.SteamUserId, DateTime.UtcNow, C.CooldownSeconds);
            if (left > 0) { Context.Respond("Please wait " + left + " s before the next armor change."); return; }
            if (plan.Converted == 0) { Context.Respond(Planner.Describe(plan, main.DisplayName, missing, Defs.ComponentName)); return; }
            if (missing.Count > 0) { Context.Respond(Planner.Describe(plan, main.DisplayName, missing, Defs.ComponentName)); return; }

            var msg = P.Converter.Start(player, group, tier, plan);
            if (P.Converter.Busy) P.Quotes.Done(player.SteamUserId, DateTime.UtcNow);
            Context.Respond(msg);
        }

        void Admin()
        {
            if (!IsAdmin) { Context.Respond("Admins only."); return; }
            var sub = (Arg(1) ?? "").ToLowerInvariant();
            if (sub == "reload")
            {
                P.ReloadConfig();
                P.Catalog = null;
                Context.Respond("GwArmor settings reloaded. " + P.GetCatalog().Count + " armor blocks known.");
                return;
            }
            if (sub == "skins")
            {
                var names = Defs.SkinNames();
                var chosen = Skins.Pick(C.ConcreteSkin, names);
                Context.Respond("Concrete skin setting: '" + C.ConcreteSkin + "' -> " + (chosen ?? "none (blocks keep their skin)") + ".\n" +
                                "Loaded skins (" + names.Count + "): " + string.Join(", ", names) + "\n" +
                                "To pick one: set ConcreteSkin in Instance/GwArmor.json, then !armor admin reload.");
                return;
            }
                        if (sub == "backups")
            {
                var files = Backups.List(P).Take(15).ToList();
                if (files.Count == 0) { Context.Respond("No backups yet."); return; }
                Context.Respond("Newest first (restore with !armor admin restore <number>):\n" +
                                string.Join("\n", files.Select((f, i) => (i + 1) + ". " + System.IO.Path.GetFileName(f))));
                return;
            }
            if (sub == "restore")
            {
                int n;
                var files = Backups.List(P);
                if (!int.TryParse(Arg(2), out n) || n < 1 || n > files.Count) { Context.Respond("Usage: !armor admin restore <number from !armor admin backups>"); return; }
                string name;
                var grids = Backups.Load(files[n - 1], out name);
                if (grids == null) { Context.Respond("Could not read " + System.IO.Path.GetFileName(files[n - 1]) + "."); return; }
                Context.Respond(P.Converter.Restore(grids, name, Context.Player));
                return;
            }
            Context.Respond("!armor admin reload | skins | backups | restore <number>");
        }
    }
}
