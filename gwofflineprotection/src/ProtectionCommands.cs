// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwOfflineProtection
{
    // !protection                 any player: which of your grids are protected when you're offline
    // !protection status          admin: counts
    // !protection reload          admin: re-read GwOfflineProtection.json and check again now
    // !protection import          admin: take over the old plugin's state file now
    // !unprotected                any player: bases not protected right now
    // !protect list               admin: who is protected
    // !protection restoreall      admin: switch back on every block this plugin switched off (before removing it)
    public class ProtectionCommands : CommandModule
    {
        [Command("protection", "Shows which of your grids get offline protection (only grids near a friendly base do). Admins: !protection status | reload | restoreall")]
        [Permission(MyPromoteLevel.None)]
        public void Protection()
        {
            var p = OfflineProtectionPlugin.Instance;
            var arg = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "";
            bool admin = Context.Player == null || Context.Player.PromoteLevel >= MyPromoteLevel.Admin;

            if (arg == "")
            {
                if (Context.Player == null) { Context.Respond(p.Protector.AdminStatus()); return; }
                Context.Respond(p.Protector.PlayerReport(Context.Player.IdentityId));
                return;
            }
            if (!admin) { Context.Respond("Only admins can use !protection " + arg + ". Type !protection to check your own grids."); return; }

            if (arg == "status") Context.Respond(p.Protector.AdminStatus());
            else if (arg == "reload")
            {
                string err;
                if (p.TryLoad(out err)) {
                    if (!p.Config.TestMode && p.Config.ImportOldState) p.Protector.ImportOld(p.OldStatePath, false);
                    p.Protector.RequestScan(); Context.Respond("Reloaded. TestMode=" + p.Config.TestMode + ", base radius " + Protector.Km(p.Config.BaseRadiusMeters) + ". Checking now."); }
                else Context.Respond("Could not read GwOfflineProtection.json (" + (err ?? "missing") + "). Old settings kept.");
            }
            else if (arg == "import") Context.Respond("Old OfflineProtection state: " + p.Protector.ImportOld(p.OldStatePath, Context.Args.Count > 1 && Context.Args[1] == "force") + ".");
            else if (arg == "restoreall") Context.Respond("Switched back on " + p.Protector.RestoreAll() + " blocks and forgot every record.");
            else Context.Respond("Unknown option '" + arg + "'. Use !protection, !protection status, !protection reload, !protection import or !protection restoreall.");
        }

        [Command("unprotected", "Lists factions and players whose bases are NOT offline-protected right now.")]
        [Permission(MyPromoteLevel.None)]
        public void Unprotected()
        {
            Context.Respond(OfflineProtectionPlugin.Instance.Protector.UnprotectedReport());
        }

        [Command("protect", "Admin: !protect list shows factions/players whose grids are offline-protected right now.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Protect()
        {
            var arg = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "list";
            if (arg == "list") Context.Respond(OfflineProtectionPlugin.Instance.Protector.ProtectedList());
            else Context.Respond("Use !protect list.");
        }
    }
}
