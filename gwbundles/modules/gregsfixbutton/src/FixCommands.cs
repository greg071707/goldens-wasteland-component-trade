// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GregsFixButton
{
    [GwBundles.Core.GwLateCommands]
    internal class FixCommands : CommandModule
    {
        [Command("gregfix", "Greg's Fix Button: switches ON every block that is off, except projectors, programmable blocks, LCDs, antennas, beacons, thrusters, ore detectors and ship tools (welders, grinders, drills). '!gregfix check' only counts.")]
        [Permission(MyPromoteLevel.Admin)]
        public void GregFix()
        {
            var arg = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "";
            var who = Context.Player != null ? Context.Player.DisplayName : "console";
            if (arg == "") Context.Respond(FixPlugin.Instance.Start(who));
            else if (arg == "check") Context.Respond(FixPlugin.Instance.Check());
            else Context.Respond("Unknown option '" + arg + "'. Use !gregfix to switch everything on or !gregfix check to count. Nothing changed.");
        }
    }
}
