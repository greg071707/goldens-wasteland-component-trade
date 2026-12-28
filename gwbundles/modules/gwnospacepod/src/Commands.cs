// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Linq;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwNoSpacePod
{
    [Category("spacepod")]
    [GwBundles.Core.GwLateCommands]
    internal class Commands : CommandModule
    {
        SpacePodConfig C { get { return NoSpacePodPlugin.Instance.Config; } }

        [Command("status", "Shows whether space pods are blocked.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            Context.Respond("Space pods " + (C.Enabled ? "BLOCKED" : "allowed (plugin off)") +
                            ". Hidden from respawn screen: " + (C.HideFromRespawnScreen ? "yes" : "no") +
                            ". Space pod requests: " + (C.RedirectToPlanetPod ? "sent to a planet drop pod" + (string.IsNullOrEmpty(C.RedirectPlanetName) ? "" : " on " + C.RedirectPlanetName) : "refused") +
                            ". Since start: " + RespawnPatches.Redirected + " redirected, " + RespawnPatches.Refused + " refused. Commands: !spacepod status | list | on | off");
        }

        [Command("list", "Lists every respawn ship and whether it counts as a space pod.")]
        [Permission(MyPromoteLevel.Admin)]
        public void List()
        {
            Context.Respond(string.Join("\n", RespawnPatches.DescribeShips()));
        }

        [Command("on", "Blocks space pods (saved).")]
        [Permission(MyPromoteLevel.Admin)]
        public void On() { C.Enabled = true; NoSpacePodPlugin.Instance.SaveConfig(); Context.Respond("Space pods are now blocked. Players see the change next time their respawn screen refreshes."); }

        [Command("off", "Allows space pods again (saved).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off() { C.Enabled = false; NoSpacePodPlugin.Instance.SaveConfig(); Context.Respond("Space pods are allowed again (game default)."); }
    }
}
