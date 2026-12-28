// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Linq;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwWheelStow
{
    // Every command runs on the game thread (queued for the next tick), like the rest of the plugin.
    [Category("wheels")]
    [GwBundles.Core.GwLateCommands]
    internal class WheelStowCommands : CommandModule
    {
        private static WheelStowPlugin P { get { return WheelStowPlugin.Instance; } }

        private bool NotReady()
        {
            if (P != null && P.Ready) return false;
            Context.Respond("GW Wheel Stow is not running yet (the world is still loading, or it is turned off in its config).");
            return true;
        }

        [Command("status", "Shows how many wheels are stowed, the rate limits and the settings.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            if (NotReady()) return;
            var ctx = Context;
            P.OnGameThread(() =>
            {
                var c = P.Config;
                var s = P.Stats;
                int failing = P.Records.Count(r => r.Fails > 0);
                ctx.Respond("GW Wheel Stow: " + P.StowedCount + " wheels stowed, " + P.HeldCount + " grids held as stations, " + P.JobCount + " vehicles being put back" +
                            (failing > 0 ? ", " + failing + " wheels could not go back yet (see !wheels problems)" : "") +
                            (P.OrphanCount > 0 ? ", " + P.OrphanCount + " waiting for their vehicle to come back" : "") +
                            ". Auto stow " + (c.AutoStow ? "ON" : "OFF (everything stowed is being put back)") +
                            ": off beyond " + P.EffectiveStowDistance + " m after " + c.StowDelaySeconds + " s, back on within " + P.EffectiveRestoreDistance + " m." +
                            " Limits: " + c.MaxWheelsPerTick + " wheels a tick, " + c.MaxWheelsPerSecond + " a second, nearest first (most seen: " +
                            s.MaxWheelsInOneTick + " in a tick, " + s.MaxWheelsInOneSecond + " in a second); off at most " + c.MaxStowWheelsPerSecond +
                            " a second (most seen: " + s.MaxStowWheelsInOneSecond + ")." +
                            " Since start: " + s.WheelsStowed + " stowed, " + s.WheelsRestored + " put back, " + s.AttachFailures + " attach failures, " +
                            s.Obstructed + " blocked, " + s.GroundWaits + " ground waits, " + s.LaunchWarnings + " launch warnings." +
                            (P.Concealment.Found
                                ? " Concealment found (" + P.Concealment.ConcealDistance + " m): " +
                                  (P.Concealment.CanReveal ? (c.StowConcealed ? "hidden vehicles are stowed too, at most " + c.MaxRevealsPerSecond + " shown a second" : "hidden vehicles are left alone (StowConcealed off)")
                                                           : "its list could not be read, hidden vehicles are left alone") +
                                  "; " + s.HiddenShown + " hidden vehicles shown to work on, " + s.HiddenSkipped + " left alone for now, " +
                                  P.Concealment.GroupsShown + " groups shown" + (P.Concealment.ShowRefused > 0 ? " (" + P.Concealment.ShowRefused + " refused by Concealment)" : "") + "."
                                : ""));
            });
        }

        [Command("list", "Lists up to 15 vehicles that have wheels stowed.")]
        [Permission(MyPromoteLevel.Admin)]
        public void List()
        {
            if (NotReady()) return;
            var ctx = Context;
            P.OnGameThread(() =>
            {
                var groups = P.Records.GroupBy(r => r.GridName).OrderByDescending(g => g.Count()).ToList();
                if (groups.Count == 0) { ctx.Respond("No wheels are stowed."); return; }
                ctx.Respond(groups.Count + " vehicles: " + string.Join(", ", groups.Take(15).Select(g => g.Key + " (" + g.Count() + ")")) + (groups.Count > 15 ? ", ..." : ""));
            });
        }

        [Command("problems", "Lists stowed wheels that could not go back on yet, and why.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Problems()
        {
            if (NotReady()) return;
            var ctx = Context;
            P.OnGameThread(() =>
            {
                var bad = P.Records.Where(r => r.Fails > 0).OrderByDescending(r => r.Fails).Take(10).ToList();
                if (bad.Count == 0) { ctx.Respond("No problems: every wheel that was due went back on."); return; }
                ctx.Respond(string.Join(" | ", bad.Select(r => r.GridName + ": " + r.Problem + " (" + r.Fails + " tries)")));
            });
        }

        [Command("stowhere", "Test: takes the wheels off vehicles within N metres of you (default 30), even though you are near. They stay off until !wheels restorehere.")]
        [Permission(MyPromoteLevel.Admin)]
        public void StowHere(double radius = 30)
        {
            if (NotReady()) return;
            if (Context.Player == null) { Context.Respond("Use this in game."); return; }
            var ctx = Context;
            var pos = Context.Player.GetPosition();
            var r = Math.Max(1, Math.Min(radius, 1000));
            P.OnGameThread(() => ctx.Respond(P.StowNear(pos, r)));
        }

        [Command("restorehere", "Puts the wheels back on stowed vehicles within N metres of you (default 200), a few at a time.")]
        [Permission(MyPromoteLevel.Admin)]
        public void RestoreHere(double radius = 200)
        {
            if (NotReady()) return;
            if (Context.Player == null) { Context.Respond("Use this in game."); return; }
            var ctx = Context;
            var pos = Context.Player.GetPosition();
            var r = Math.Max(1, radius);
            P.OnGameThread(() =>
            {
                int hidden;
                int n = P.RestoreNear(pos, r, out hidden);
                ctx.Respond(n + " wheels are going back on within " + r + " m. Each vehicle turns back into a ship once all its wheels are on and the ground under them is checked." +
                            (hidden > 0 ? " " + hidden + " of the vehicles are hidden by Concealment; they are shown a few at a time first." : ""));
            });
        }

        [Command("restoreall", "Turns auto stow off and puts every stowed wheel back on, a few at a time. Do this before removing the plugin.")]
        [Permission(MyPromoteLevel.Admin)]
        public void RestoreAll()
        {
            if (NotReady()) return;
            var ctx = Context;
            P.OnGameThread(() =>
            {
                bool wasAuto = P.Config.AutoStow;
                P.Config.AutoStow = false;
                P.SaveConfig();
                int hidden;
                int n = P.RestoreNear(null, 0, out hidden);
                ctx.Respond(n + " wheels are going back on (a few at a time). Auto stow is now OFF" + (wasAuto ? " (turn it on again with !wheels auto on)" : "") + "." +
                            (hidden > 0 ? " " + hidden + " of the vehicles are hidden by Concealment; they are shown through it a few at a time first." : "") +
                            " Before removing the plugin, wait until !wheels status shows 0 stowed and 0 held, then save.");
            });
        }

        [Command("auto", "Turns automatic stowing on or off: !wheels auto on|off. Off puts every stowed wheel back.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Auto(string onOff = "")
        {
            if (NotReady()) return;
            var ctx = Context;
            var v = (onOff ?? "").ToLowerInvariant();
            P.OnGameThread(() =>
            {
                if (v != "on" && v != "off") { ctx.Respond("Auto stow is " + (P.Config.AutoStow ? "ON" : "OFF") + ". Use !wheels auto on or !wheels auto off."); return; }
                P.Config.AutoStow = v == "on";
                P.SaveConfig();
                ctx.Respond("Auto stow is now " + (P.Config.AutoStow ? "ON" : "OFF. Every stowed wheel is being put back, a few at a time") + ".");
            });
        }
    }
}
