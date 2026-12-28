// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwDecoLimit
{
    [Category("decolimit")]
    [GwBundles.Core.GwLateCommands]
    internal class Commands : CommandModule
    {
        DecoConfig C { get { return DecoLimitPlugin.Instance.Config; } }

        [Command("info", "Shows how many spinning decor parts a ship may run.")]
        [Permission(MyPromoteLevel.None)]
        public void Info()
        {
            Context.Respond(C.Enabled
                ? "Up to " + C.MaxPerShip + " GW Plane Parts decor blocks (props, rotors, jets, lift fans) can be switched on per ship" + (C.CountConnectedSubgrids ? ", counting subgrids on rotors/hinges/pistons" : "") + ". Extras are switched off; they stay as decoration."
                : "No limit on spinning decor parts right now.");
        }

        [Command("status", "Admin: limit settings and how many parts were switched off since start.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            Context.Respond("GwDecoLimit " + (C.Enabled ? "ON" : "OFF") + ", max " + C.MaxPerShip + " per ship, subgrids counted: " + C.CountConnectedSubgrids +
                            ", check every " + C.CheckSeconds + " s. Switched off since start: " + DecoLimitPlugin.Instance.SwitchedOffTotal +
                            ". Commands: !decolimit info | status | set <n> | on | off");
        }

        [Command("set", "Admin: sets the max spinning decor parts per ship (saved).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Set(int max)
        {
            if (max < 0) max = 0;
            C.MaxPerShip = max; DecoLimitPlugin.Instance.SaveConfig();
            Context.Respond("Max spinning decor parts per ship is now " + max + ". Parts switched off before stay off until players turn them on again.");
        }

        [Command("on", "Admin: turns the limit on (saved).")]
        [Permission(MyPromoteLevel.Admin)]
        public void On() { C.Enabled = true; DecoLimitPlugin.Instance.SaveConfig(); Context.Respond("Decor part limit is ON."); }

        [Command("off", "Admin: turns the limit off (saved).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off() { C.Enabled = false; DecoLimitPlugin.Instance.SaveConfig(); Context.Respond("Decor part limit is OFF."); }
    }
}
