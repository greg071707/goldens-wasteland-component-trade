// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Linq;
using System.Text;
using Sandbox.Game.World;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;

namespace GwFactionIcons
{
    // Short words on purpose: most players type these with an Xbox controller.
    [Category("icon")]
    [GwBundles.Core.GwLateCommands]
    internal class IconCommands : CommandModule
    {
        private IconsPlugin P { get { return IconsPlugin.Instance; } }
        private string Arg(int i) { return Context.Args.Count > i ? Context.Args[i].Trim() : ""; }
        private string Rest(int from) { return string.Join(" ", Context.Args.Skip(from)).Trim(); }
        private string StaffName { get { return Context.Player == null ? "console" : Context.Player.DisplayName; } }

        private string Money(long v) { return v.ToString("N0") + " SC"; }

        // The caller's faction, or null with a message.
        private IMyFaction MyFaction(bool needLeader)
        {
            if (Context.Player == null) { Context.Respond("Use this in game."); return null; }
            var f = MySession.Static.Factions.TryGetPlayerFaction(Context.Player.IdentityId);
            if (f == null) { Context.Respond("You need to be in a faction first."); return null; }
            if (needLeader && P.Config.LeadersOnly && !f.IsFounder(Context.Player.IdentityId) && !f.IsLeader(Context.Player.IdentityId))
            { Context.Respond("Only your faction's founder or a leader can do this."); return null; }
            return f;
        }

        [Command("help", "Custom faction icons: how it works.")]
        [Permission(MyPromoteLevel.None)]
        public void Help()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Custom faction icon: your own picture as your faction's icon, for " + Money(P.Config.Price) + ".");
            sb.AppendLine("1. Faction leader types !icon buy (credits are taken, you get a code).");
            sb.AppendLine("2. Post your picture in our Discord with the code: " + P.Config.DiscordLink);
            sb.AppendLine("3. Staff check it. If it's OK it is added to the GW Faction Icons mod and set as your icon after the next restart.");
            sb.AppendLine("   If it's rejected you get your credits back and can send a different one.");
            sb.AppendLine("!icon status: where your order is.  !icon cancel: cancel before it's approved (refund).  !icon use: switch back to your paid icon.");
            if (Context.Player == null || FactionIconApi.IsStaff(Context.Player.SteamUserId))
                sb.AppendLine("Staff: !icon list, approve <code> [picture link], picture <code> <link>, reject <code> [reason], give <tag>, revoke <code>, move <code> <tag>, refresh, check, price <SC>, reload");
            Context.Respond(sb.ToString());
        }

        [Command("buy", "Pay for a custom faction icon and get an order code.")]
        [Permission(MyPromoteLevel.None)]
        public void Buy()
        {
            var f = MyFaction(true);
            if (f == null) return;
            var open = P.Book.Orders.FirstOrDefault(o => o.FactionId == f.FactionId && IconsPlugin.IsOpen(o));
            if (open != null)
            {
                Context.Respond("Your faction already has order " + open.Code + " (" + open.Status + "). " +
                    (open.Status == OrderStatus.Paid ? P.Instructions(open.Code) : "It goes live after the next server restart once staff add it to the mod."));
                return;
            }
            var me = Context.Player.IdentityId;
            long price = Math.Max(0, P.Config.Price);
            if (price > 0)
            {
                var bal = FactionIconApi.Balance(me);
                if (bal < price) { Context.Respond("You need " + Money(price) + " on you (you have " + Money(Math.Max(0, bal)) + ")."); return; }
                if (!FactionIconApi.ChangeBalance(me, -price)) { Context.Respond("Payment failed, nothing was taken. Try again in a moment."); return; }
            }
            var order = new IconOrder
            {
                Code = P.NewCode(),
                FactionId = f.FactionId,
                FactionTag = f.Tag,
                BuyerId = me,
                BuyerName = Context.Player.DisplayName,
                Paid = price
            };
            P.Book.Orders.Add(order);
            P.SaveOrders();
            Context.Respond("Paid " + Money(price) + ". Your order code is " + order.Code + ".\n" + P.Instructions(order.Code));
            P.Staff("New order **" + order.Code + "** from " + order.BuyerName + " [" + order.FactionTag + "], paid " + Money(price) +
                ". Check their picture in Discord, then `!icon approve " + order.Code + "` or `!icon reject " + order.Code + " <reason>`.");
        }

        [Command("status", "Shows your faction's icon orders.")]
        [Permission(MyPromoteLevel.None)]
        public void Status()
        {
            var f = MyFaction(false);
            if (f == null) return;
            var list = P.Book.Orders.Where(o => o.FactionId == f.FactionId).OrderByDescending(o => o.Created).Take(5).ToList();
            if (list.Count == 0) { Context.Respond("No icon orders for [" + f.Tag + "]. Type !icon help."); return; }
            var sb = new StringBuilder();
            foreach (var o in list)
            {
                sb.Append(o.Code).Append(": ").Append(o.Status);
                if (o.Status == OrderStatus.Paid) sb.Append(" (waiting for your picture and a staff check)");
                if (o.Status == OrderStatus.Approved) sb.Append(" (approved, goes live after staff update the mod and the server restarts)");
                if (!string.IsNullOrEmpty(o.Note)) sb.Append(" - ").Append(o.Note);
                sb.AppendLine();
            }
            Context.Respond(sb.ToString());
        }

        [Command("cancel", "Cancels your faction's open order (refund) before staff approve it.")]
        [Permission(MyPromoteLevel.None)]
        public void Cancel()
        {
            var f = MyFaction(true);
            if (f == null) return;
            var o = P.Book.Orders.FirstOrDefault(x => x.FactionId == f.FactionId && x.Status == OrderStatus.Paid);
            if (o == null) { Context.Respond("Nothing to cancel. Approved orders can't be cancelled."); return; }
            o.Status = OrderStatus.Cancelled;
            o.Decided = DateTime.UtcNow;
            o.DecidedBy = Context.Player.DisplayName;
            Refund(o, Context.Player.IdentityId);
            P.SaveOrders();
            Context.Respond("Order " + o.Code + " cancelled, " + Money(o.Paid) + " refunded.");
            P.Staff("Order " + o.Code + " [" + o.FactionTag + "] was cancelled by the player (refunded).");
        }

        [Command("use", "Sets your faction's paid icon again.")]
        [Permission(MyPromoteLevel.None)]
        public void Use()
        {
            var f = MyFaction(true);
            if (f == null) return;
            var o = P.Book.Orders.Where(x => x.FactionId == f.FactionId && x.Status == OrderStatus.Live).OrderByDescending(x => x.Created).FirstOrDefault();
            if (o == null) { Context.Respond("Your faction has no live custom icon yet. Type !icon status."); return; }
            SerializableDefinitionId g;
            int i;
            if (!FactionIconApi.TryFindIcon(o.Code, P.Config.IconFolder, out g, out i)) { Context.Respond("Icon " + o.Code + " isn't in the loaded mod. Tell staff."); return; }
            Context.Respond(FactionIconApi.SetIcon(f.FactionId, g, i, P.Config.ForceWhiteIconColor) ? "Icon " + o.Code + " set." : "Couldn't set the icon. Tell staff.");
        }

        // ---------- staff ----------

        [Command("list", "Staff: open icon orders (add 'all' for every order).")]
        [Permission(MyPromoteLevel.Admin)]
        public void List()
        {
            bool all = Arg(0).Equals("all", StringComparison.OrdinalIgnoreCase);
            var list = P.Book.Orders.Where(o => all || IconsPlugin.IsOpen(o)).OrderBy(o => o.Created).ToList();
            if (list.Count == 0) { Context.Respond(all ? "No orders yet." : "No open orders. (!icon list all for history)"); return; }
            var sb = new StringBuilder();
            foreach (var o in list)
                sb.AppendLine(o.Code + "  [" + o.FactionTag + "] " + o.BuyerName + "  " + o.Status + "  " + o.Created.ToString("MM-dd HH:mm") + " UTC" +
                    (string.IsNullOrEmpty(o.Note) ? "" : "  " + o.Note));
            Context.Respond(sb.ToString());
        }

        [Command("approve", "Staff: the picture for <code> is OK. !icon approve <code> [picture link]")]
        [Permission(MyPromoteLevel.Admin)]
        public void Approve()
        {
            var o = P.Find(Arg(0));
            if (o == null) { Context.Respond("No order with code '" + Arg(0) + "'."); return; }
            if (o.Status != OrderStatus.Paid) { Context.Respond(o.Code + " is " + o.Status + ", not waiting for a check."); return; }
            o.Status = OrderStatus.Approved;
            o.Decided = DateTime.UtcNow;
            o.DecidedBy = StaffName;
            P.SaveOrders();
            FactionIconApi.Tell(o.BuyerId, "Your faction icon " + o.Code + " was approved! It goes live after the next server restart.");
            P.Staff(o.Code + " [" + o.FactionTag + "] approved by " + StaffName + ". Add the picture to the mod as `" + o.Code + ".png` and upload the new mod version.");
            P.PromoteApproved();
            if (o.Status == OrderStatus.Live) { Context.Respond(o.Code + " approved and it's already in the mod: now live."); return; }
            var link = Rest(1);
            if (link.Length > 0 && PictureUpload.Configured(P.Config))
            {
                Context.Respond(o.Code + " approved. Saving the picture...");
                SavePicture(o.Code, link);
                return;
            }
            Context.Respond(o.Code + " approved. Next: " + (PictureUpload.Configured(P.Config)
                ? "!icon picture " + o.Code + " <picture link>"
                : "save the picture as " + o.Code + ".png in the mod's icons folder") + ". It goes live by itself after the mod updates and the server restarts.");
        }

        [Command("picture", "Staff: save the picture for an approved order. !icon picture <code> <picture link>")]
        [Permission(MyPromoteLevel.Admin)]
        public void Picture()
        {
            var o = P.Find(Arg(0));
            if (o == null || (o.Status != OrderStatus.Approved && o.Status != OrderStatus.Live)) { Context.Respond("Approve the order first: !icon approve <code> <picture link>"); return; }
            if (!PictureUpload.Configured(P.Config)) { Context.Respond("No GitHubToken in GwFactionIcons.json, so pictures are added by hand."); return; }
            if (Rest(1).Length == 0) { Context.Respond("Type: !icon picture " + o.Code + " <picture link>"); return; }
            Context.Respond("Saving the picture for " + o.Code + "...");
            SavePicture(o.Code, Rest(1));
        }

        private void SavePicture(string code, string link)
        {
            long staff = Context.Player == null ? 0 : Context.Player.IdentityId;
            var who = StaffName;
            var plugin = P;
            PictureUpload.Upload(plugin.Config, code, link, who, (ok, msg) =>
                plugin.Torch.Invoke(() =>
                {
                    if (staff != 0) FactionIconApi.Tell(staff, code + ": " + msg);
                    plugin.Staff(code + ": " + msg);
                }));
        }

        [Command("reject", "Staff: the picture for <code> is not allowed. !icon reject <code> [reason]")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reject()
        {
            var o = P.Find(Arg(0));
            if (o == null) { Context.Respond("No order with code '" + Arg(0) + "'."); return; }
            if (o.Status != OrderStatus.Paid && o.Status != OrderStatus.Approved) { Context.Respond(o.Code + " is " + o.Status + "."); return; }
            var reason = Rest(1);
            o.Status = OrderStatus.Rejected;
            o.Decided = DateTime.UtcNow;
            o.DecidedBy = StaffName;
            o.Note = reason;
            bool refunded = P.Config.RefundOnReject && Refund(o, o.BuyerId);
            P.SaveOrders();
            FactionIconApi.Tell(o.BuyerId, "Your faction icon " + o.Code + " was not accepted" + (reason.Length > 0 ? ": " + reason : ".") +
                (refunded ? " Your " + Money(o.Paid) + " was refunded." : ""));
            P.Staff(o.Code + " [" + o.FactionTag + "] rejected by " + StaffName + (reason.Length > 0 ? " (" + reason + ")" : "") + (refunded ? ", refunded." : "."));
            Context.Respond(o.Code + " rejected" + (refunded ? " and refunded." : "."));
        }

        [Command("give", "Staff: free icon order for a faction. !icon give <tag>")]
        [Permission(MyPromoteLevel.Admin)]
        public void Give()
        {
            var f = MySession.Static.Factions.TryGetFactionByTag(Arg(0));
            if (f == null) { Context.Respond("No faction with tag '" + Arg(0) + "'."); return; }
            var o = new IconOrder { Code = P.NewCode(), FactionId = f.FactionId, FactionTag = f.Tag, BuyerId = f.FounderId, BuyerName = "(gift from " + StaffName + ")", Paid = 0 };
            P.Book.Orders.Add(o);
            P.SaveOrders();
            FactionIconApi.Tell(o.BuyerId, "Staff gave your faction a free custom icon! Code " + o.Code + ". " + P.Instructions(o.Code));
            Context.Respond("Free order " + o.Code + " for [" + f.Tag + "]. Approve it when you have their picture.");
        }

        [Command("revoke", "Staff: take a live icon away (no refund). !icon revoke <code> [reason]")]
        [Permission(MyPromoteLevel.Admin)]
        public void Revoke()
        {
            var o = P.Find(Arg(0));
            if (o == null) { Context.Respond("No order with code '" + Arg(0) + "'."); return; }
            o.Status = OrderStatus.Revoked;
            o.Decided = DateTime.UtcNow;
            o.DecidedBy = StaffName;
            o.Note = Rest(1);
            P.SaveOrders();
            var cur = FactionIconApi.CurrentIconPath(o.FactionId);
            if (string.Equals(FactionIconApi.CodeFromPath(cur, P.Config.IconFolder), o.Code, StringComparison.OrdinalIgnoreCase))
                FactionIconApi.SetIcon(o.FactionId, null, 0, false);
            if (PictureUpload.Configured(P.Config)) { PictureUpload.DeleteAll(P.Config, o.Code); Context.Respond(o.Code + " revoked; its picture leaves the mod at the next automatic update."); }
            else Context.Respond(o.Code + " revoked. Also delete " + o.Code + ".png from the mod at the next mod update.");
        }

        [Command("move", "Staff: give an order to another faction. !icon move <code> <tag>")]
        [Permission(MyPromoteLevel.Admin)]
        public void Move()
        {
            var o = P.Find(Arg(0));
            var f = MySession.Static.Factions.TryGetFactionByTag(Arg(1));
            if (o == null || f == null) { Context.Respond("Type: !icon move <code> <faction tag>"); return; }
            o.FactionId = f.FactionId;
            o.FactionTag = f.Tag;
            if (o.Status == OrderStatus.Live) o.Status = OrderStatus.Approved; // re-applied to the new faction on the next check
            P.SaveOrders();
            P.PromoteApproved();
            Context.Respond(o.Code + " now belongs to [" + f.Tag + "].");
        }

        [Command("refresh", "Staff: send every live paid icon to all players again.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Refresh()
        {
            P.PromoteApproved();
            Context.Respond("Sent " + P.Resend(0) + " icon(s).");
        }

        [Command("check", "Staff: is everything working?")]
        [Permission(MyPromoteLevel.Admin)]
        public void Check()
        {
            Context.Respond(
                "Icon lock: " + (IconPatches.Applied ? "on" : "OFF (see Torch log)") + "\n" +
                "Setting icons: " + (FactionIconApi.Ready ? "ok" : "BROKEN (see Torch log)") + "\n" +
                "Pictures in the GW Faction Icons mod: " + FactionIconApi.CountModIcons(P.Config.IconFolder) + "\n" +
                "Price: " + Money(P.Config.Price) + "\n" +
                "Open orders: " + P.Book.Orders.Count(IconsPlugin.IsOpen) + ", live: " + P.Book.Orders.Count(o => o.Status == OrderStatus.Live));
        }

        [Command("price", "Staff: set the price in Space Credits. !icon price <SC>")]
        [Permission(MyPromoteLevel.Admin)]
        public void Price()
        {
            long v;
            if (!long.TryParse(Arg(0).Replace(",", ""), out v) || v < 0) { Context.Respond("Type: !icon price 1000000"); return; }
            P.Config.Price = v;
            P.SaveConfig();
            Context.Respond("Price is now " + Money(v) + ".");
        }

        [Command("reload", "Staff: reload GwFactionIcons.json and the orders file.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reload()
        {
            P.LoadAll();
            Context.Respond("Reloaded. " + P.Book.Orders.Count + " order(s).");
        }

        private bool Refund(IconOrder o, long to)
        {
            if (o.Paid <= 0) return false;
            if (FactionIconApi.ChangeBalance(to, o.Paid)) return true;
            if (to != o.BuyerId && FactionIconApi.ChangeBalance(o.BuyerId, o.Paid)) return true;
            P.Staff("Refund of " + Money(o.Paid) + " for " + o.Code + " FAILED (no bank account?). Pay it back by hand.");
            return false;
        }
    }
}
