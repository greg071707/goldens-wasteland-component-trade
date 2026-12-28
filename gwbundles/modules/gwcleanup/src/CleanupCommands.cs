// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwCleanup
{
    [Category("debris")]
    [GwBundles.Core.GwLateCommands]
    internal class CleanupCommands : CommandModule
    {
        [Command("status", "Shows the debris cleanup mode and what it is tracking.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var p = CleanupPlugin.Instance;
            var c = p.Config;
            Context.Respond(
                "Debris cleanup: " + (c.TestMode ? "TEST (reports only)" : "LIVE (deletes)") +
                ". Tiny rule " + (c.TinyEnabled ? c.TinyMaxBlocks + " blocks or fewer, " + c.TinyMinutes + " min" : "off") +
                ". Wreck rule " + (c.WreckEnabled ? "on" : "off") +
                ". Large scrap rule " + (c.LargeEnabled ? "on" : "off") +
                ". Tracking " + p.LastTracked + " loose grids; last scan flagged " + p.LastCandidates + ".");
        }

        [Command("scan", "Shows tiny loose grids that a purge would delete right now. Deletes nothing.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Scan()
        {
            Context.Respond(CleanupPlugin.Instance.RunNow(false));
        }

        [Command("purge", "Deletes tiny loose grids now, without waiting. Type !debris purge to preview, then !debris purge confirm.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Purge()
        {
            var arg = (Context.Args.Count > 0 ? Context.Args[0] : "").ToLowerInvariant();
            if (arg != "confirm")
            {
                Context.Respond(CleanupPlugin.Instance.RunNow(false) + "\nTo delete these now, type: !debris purge confirm");
                return;
            }
            Context.Respond(CleanupPlugin.Instance.RunNow(true));
        }

        [Command("off", "One time: switch blocks OFF. Type !debris off cosmetic|vents|production|all to preview, add confirm to do it.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off() { Switch(false); }

        [Command("on", "One time: switch blocks ON (for example production after PvP). Type !debris on production to preview, add confirm to do it.")]
        [Permission(MyPromoteLevel.Admin)]
        public void On() { Switch(true); }

        private void Switch(bool enable)
        {
            var verb = enable ? "on" : "off";
            var group = (Context.Args.Count > 0 ? Context.Args[0] : "").ToLowerInvariant();
            if (group != "cosmetic" && group != "vents" && group != "production" && group != "all")
            {
                Context.Respond("Type: !debris " + verb + " cosmetic (lights, sound, LCD panels), vents, production (assemblers and refineries), or all. Add confirm to really do it.");
                return;
            }
            var confirm = Context.Args.Count > 1 && Context.Args[1].ToLowerInvariant() == "confirm";
            var text = CleanupPlugin.Instance.SwitchBlocks(group, enable, confirm);
            Context.Respond(confirm ? text : text + " To do it, type: !debris " + verb + " " + group + " confirm");
        }

        [Command("mode", "Type: !debris mode test  or  !debris mode live")]
        [Permission(MyPromoteLevel.Admin)]
        public void Mode()
        {
            var p = CleanupPlugin.Instance;
            var arg = (Context.Args.Count > 0 ? Context.Args[0] : "").ToLowerInvariant();
            if (arg == "test") p.Config.TestMode = true;
            else if (arg == "live") p.Config.TestMode = false;
            else { Context.Respond("Type: !debris mode test  or  !debris mode live"); return; }
            p.SaveConfig();
            Context.Respond("Debris cleanup is now " + (p.Config.TestMode ? "TEST (reports only)." : "LIVE (it will delete)."));
        }
    }
}
