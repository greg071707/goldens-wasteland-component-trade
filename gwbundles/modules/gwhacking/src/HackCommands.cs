// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwHacking
{
    // !hack            any player: what your hacking computers are doing
    // !hack status     admin: every hacking computer
    // !hack reload     admin: re-read GwHacking.json
    [GwBundles.Core.GwLateCommands]
    internal class HackCommands : CommandModule
    {
        [Command("hack", "Shows what your hacking computers are doing. Admins: !hack status | reload")]
        [Permission(MyPromoteLevel.None)]
        public void Hack()
        {
            var p = HackingPlugin.Instance;
            var arg = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "";
            bool admin = Context.Player == null || Context.Player.PromoteLevel >= MyPromoteLevel.Admin;
            if (arg == "")
            {
                if (Context.Player == null) { Context.Respond(p.Hacker.AdminStatus()); return; }
                Context.Respond(p.Hacker.PlayerReport(Context.Player.IdentityId));
                return;
            }
            if (!admin) { Context.Respond("Only admins can use !hack " + arg + ". Type !hack to see your own hacking computers."); return; }
            if (arg == "status") Context.Respond(p.Hacker.AdminStatus());
            else if (arg == "reload")
            {
                string err;
                Context.Respond(p.TryLoad(out err) ? "Reloaded GwHacking.json. Enabled=" + p.Config.Enabled + "." : "Could not read GwHacking.json (" + (err ?? "missing") + "). Old settings kept.");
            }
            else Context.Respond("Use !hack, !hack status or !hack reload.");
        }
    }
}
