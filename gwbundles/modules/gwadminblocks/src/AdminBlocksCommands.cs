// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Linq;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwAdminBlocks
{
    [Category("adminblocks")]
    [GwBundles.Core.GwLateCommands]
    internal class AdminBlocksCommands : CommandModule
    {
        AdminBlocksPlugin P { get { return AdminBlocksPlugin.Instance; } }

        [Command("status", "Shows whether the admin-only block lock is on and what it has removed.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var c = P.Config;
            Context.Respond("Admin-only blocks: " + (c.Enabled ? "ON" : "OFF") + ", " + c.Blocks.Count + " id(s), min rank " + P.MinRank() +
                            ". Removed since restart: " + P.Removed + ". Last: " + P.LastRemoved);
        }

        [Command("list", "Lists the admin-only block ids.")]
        [Permission(MyPromoteLevel.Admin)]
        public void List()
        {
            var b = P.Config.Blocks;
            Context.Respond(b.Count == 0 ? "No admin-only blocks listed. Add one with !adminblocks add <id>." : "Admin-only: " + string.Join(", ", b));
        }

        [Command("add", "Adds an admin-only block id: SubtypeId or TypeId/SubtypeId. See !adminblocks ids.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Add(string id)
        {
            id = (id ?? "").Trim();
            if (id.Length == 0) { Context.Respond("Type: !adminblocks add <SubtypeId or TypeId/SubtypeId>"); return; }
            if (P.Config.Blocks.Any(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase))) { Context.Respond(id + " is already listed."); return; }
            P.Config.Blocks.Add(id);
            P.SaveConfig();
            Context.Respond("Added " + id + ". New builds of it by non-staff are now removed. Blocks already in the world are left alone (see !adminblocks scan).");
        }

        [Command("remove", "Removes an admin-only block id from the list.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Remove(string id)
        {
            int n = P.Config.Blocks.RemoveAll(x => string.Equals(x.Trim(), (id ?? "").Trim(), StringComparison.OrdinalIgnoreCase));
            if (n == 0) { Context.Respond(id + " is not in the list. See !adminblocks list."); return; }
            P.SaveConfig();
            Context.Respond("Removed " + id + " from the admin-only list.");
        }

        [Command("ids", "Shows the ids of blocks within 10 m of you, to copy into !adminblocks add.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Ids()
        {
            var ch = Context.Player == null ? null : Context.Player.Character;
            if (ch == null) { Context.Respond("Use this in game, standing next to the block."); return; }
            var ids = P.IdsNear(ch.GetPosition(), 10);
            Context.Respond(ids.Count == 0 ? "No blocks within 10 m." : string.Join("\n", ids.Take(25)) + (ids.Count > 25 ? "\n...and " + (ids.Count - 25) + " more" : ""));
        }

        [Command("scan", "Lists admin-only blocks in the world and who built them. Removes nothing.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Scan()
        {
            var lines = P.Scan();
            Context.Respond(lines.Count == 0 ? "No admin-only blocks in the world." : lines.Count + " found:\n" + string.Join("\n", lines.Take(25)) + (lines.Count > 25 ? "\n...and " + (lines.Count - 25) + " more" : ""));
        }

        [Command("on", "Turns the admin-only block lock on.")]
        [Permission(MyPromoteLevel.Admin)]
        public void On() { P.Config.Enabled = true; P.SaveConfig(); Context.Respond("Admin-only block lock ON."); }

        [Command("off", "Turns the admin-only block lock off (anyone may build the listed blocks).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off() { P.Config.Enabled = false; P.SaveConfig(); Context.Respond("Admin-only block lock OFF."); }
    }
}
