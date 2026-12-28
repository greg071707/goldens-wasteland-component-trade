// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwCleanup
{
    // Top-level commands (no category): !pvp, !pvp status, !pvpoff
    [GwBundles.Core.GwLateCommands]
    internal class PvpCommands : CommandModule
    {
        [Command("pvp", "PvP lockdown ON: switches off welders, drills, refineries, assemblers, projectors, lights and pistons and keeps them off until !pvpoff. !pvp status shows the state.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Pvp()
        {
            var arg = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "";
            var pvp = CleanupPlugin.Instance.Pvp;
            if (arg == "") Context.Respond(pvp.Start());
            else if (arg == "status") Context.Respond(pvp.Status());
            else Context.Respond("Unknown option '" + arg + "'. Use !pvp to start the lockdown, !pvp status to check it, !pvpoff to end it. Nothing changed.");
        }

        [Command("pvpoff", "PvP lockdown OFF: switches back on only the blocks that were on before !pvp.")]
        [Permission(MyPromoteLevel.Admin)]
        public void PvpOff()
        {
            Context.Respond(CleanupPlugin.Instance.Pvp.Stop());
        }
    }
}
