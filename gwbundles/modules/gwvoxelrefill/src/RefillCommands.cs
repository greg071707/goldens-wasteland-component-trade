// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwVoxelRefill
{
    [Category("refill")]
    [GwBundles.Core.GwLateCommands]
    internal class RefillCommands : CommandModule
    {
        [Command("status", "Shows how many dug areas are waiting and when ore comes back.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var p = RefillPlugin.Instance;
            int maps, holes, ore;
            p.Worker.Counts(out maps, out holes, out ore);
            var now = DateTime.UtcNow;
            var last = p.Saved.LastOreResetUtc == DateTime.MinValue ? "never" : p.Saved.LastOreResetUtc.ToLocalTime().ToString("ddd yyyy-MM-dd HH:mm");
            Context.Respond(
                "Voxel refill " + (p.Config.Enabled ? "ON" : "OFF") +
                ". Holes waiting to be filled: " + holes + " area(s) of 16 m. Areas whose ore comes back on reset day: " + ore +
                ". Last ore reset: " + last + " (server time). Next: first restart on " + p.Config.OreResetDay +
                " from " + p.NextResetMomentUtc(now).ToLocalTime().ToString("yyyy-MM-dd HH:mm") +
                (p.OreResetDue(now) ? " (due now: happens at the next restart)" : "") + ".");
        }

        [Command("now", "Fills holes right now while the server runs. Players near them should rejoin to see it. Add confirm.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Now()
        {
            if (!Confirmed("!refill now confirm")) return;
            var p = RefillPlugin.Instance;
            // Running live: no quiet-time wait except holes dug in the last 10 minutes.
            var r = p.Worker.Refill(Math.Min(p.Config.QuietHours, 1.0 / 6));
            p.SaveState();
            Context.Respond("Refill: " + r + " Players near these areas should leave and rejoin to see the filled ground.");
        }

        [Command("orereset", "Puts every dug area back with its ore right now, not waiting for reset day. Add confirm.")]
        [Permission(MyPromoteLevel.Admin)]
        public void OreReset()
        {
            if (!Confirmed("!refill orereset confirm")) return;
            var p = RefillPlugin.Instance;
            var r = p.Worker.OreReset();
            p.Saved.LastOreResetUtc = DateTime.UtcNow;
            p.SaveState();
            Context.Respond("Ore reset: " + r + " Players near these areas should leave and rejoin to see it.");
        }

        [Command("on", "Turns the refill plugin on.")]
        [Permission(MyPromoteLevel.Admin)]
        public void On() { Set(true); }

        [Command("off", "Turns the refill plugin off (stops recording digs and stops filling).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off() { Set(false); }

        private void Set(bool on)
        {
            var p = RefillPlugin.Instance;
            p.Config.Enabled = on;
            p.SaveConfig();
            Context.Respond("Voxel refill is now " + (on ? "ON." : "OFF."));
        }

        private bool Confirmed(string full)
        {
            if (Context.Args.Count > 0 && Context.Args[0].Equals("confirm", StringComparison.OrdinalIgnoreCase)) return true;
            Context.Respond("This changes the ground while players are online; anyone close by must rejoin to see it. " +
                            "Normally this happens by itself at restart. To do it now, type: " + full);
            return false;
        }
    }
}
