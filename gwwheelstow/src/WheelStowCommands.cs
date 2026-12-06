using System;
using System.Linq;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;
using VRageMath;

namespace GwWheelStow
{
    [Category("wheels")]
    public class WheelStowCommands : CommandModule
    {
        private WheelStowPlugin P { get { return WheelStowPlugin.Instance; } }

        [Command("status", "Shows how many wheels are stowed and the settings.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var c = P.Config;
            Context.Respond("GW Wheel Stow: " + P.StowedCount + " wheels stowed, " + P.StaticCount + " grids held in place" +
                            (P.FailedCount > 0 ? ", " + P.FailedCount + " wheels failed to go back on (will retry)" : "") +
                            ". Auto stow " + (c.AutoStow ? "ON" : "OFF") + ": off beyond " + c.StowDistance + " m after " + c.StowDelaySeconds +
                            " s, back on within " + Math.Min(c.RestoreDistance, c.StowDistance) + " m. Concealment " +
                            (P.Concealment.Found ? "found" : "not found") + ".");
        }

        [Command("list", "Lists up to 15 vehicles that have wheels stowed.")]
        [Permission(MyPromoteLevel.Admin)]
        public void List()
        {
            var groups = P.Records.GroupBy(r => r.GridName).OrderByDescending(g => g.Count()).ToList();
            if (groups.Count == 0) { Context.Respond("No wheels are stowed."); return; }
            Context.Respond(groups.Count + " vehicles: " + string.Join(", ", groups.Take(15).Select(g => g.Key + " (" + g.Count() + ")")) +
                            (groups.Count > 15 ? ", ..." : ""));
        }

        [Command("stowhere", "Test: takes the wheels off vehicles within N metres of you (default 30), even though you are near. They stay off until !wheels restorehere.")]
        [Permission(MyPromoteLevel.Admin)]
        public void StowHere(double radius = 30)
        {
            if (Context.Player == null) { Context.Respond("Use this in game."); return; }
            string report;
            P.StowNear(Context.Player.GetPosition(), Math.Max(1, Math.Min(radius, 1000)), out report);
            Context.Respond(report);
        }

        [Command("restorehere", "Puts the wheels back on stowed vehicles within N metres of you (default 200).")]
        [Permission(MyPromoteLevel.Admin)]
        public void RestoreHere(double radius = 200)
        {
            if (Context.Player == null) { Context.Respond("Use this in game."); return; }
            int n = P.RestoreNear(Context.Player.GetPosition(), Math.Max(1, radius));
            Context.Respond(n + " wheels are being put back on within " + radius + " m. Vehicles turn back into ships once every wheel is attached.");
        }

        [Command("restoreall", "Puts every stowed wheel back on, everywhere. Run this, then save, before removing the plugin.")]
        [Permission(MyPromoteLevel.Admin)]
        public void RestoreAll()
        {
            bool wasAuto = P.Config.AutoStow;
            P.Config.AutoStow = false;
            P.SaveConfig();
            int n = P.RestoreNear(null, 0);
            Context.Respond(n + " wheels are being put back on. Auto stow is now OFF" + (wasAuto ? " (turn it on again with !wheels auto on)" : "") +
                            ". Check '!wheels status' shows 0, then save the world before removing the plugin.");
        }

        [Command("auto", "Turns automatic stowing on or off: !wheels auto on|off")]
        [Permission(MyPromoteLevel.Admin)]
        public void Auto(string onOff = "")
        {
            var v = onOff.ToLowerInvariant();
            if (v != "on" && v != "off") { Context.Respond("Auto stow is " + (P.Config.AutoStow ? "ON" : "OFF") + ". Use !wheels auto on or !wheels auto off."); return; }
            P.Config.AutoStow = v == "on";
            P.SaveConfig();
            Context.Respond("Auto stow is now " + (P.Config.AutoStow ? "ON" : "OFF") + ". Wheels already stowed still go back on when players come near.");
        }
    }
}
