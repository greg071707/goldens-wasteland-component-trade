// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Reflection;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwCrashStop
{
    // Players: !crashstop | !crashstop on | !crashstop off
    // Admins:  !crashstop status | reload | server on | server off | set <name> <value>
    [GwBundles.Core.GwLateCommands]
    internal class CrashStopCommands : CommandModule
    {
        [Command("crashstop", "Stops your ship if your game crashes or you disconnect while seated. !crashstop on | off")]
        [Permission(MyPromoteLevel.None)]
        public void CrashStop()
        {
            var p = CrashStopPlugin.Instance;
            var arg = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "";
            var player = Context.Player;
            bool admin = player == null || player.PromoteLevel >= MyPromoteLevel.Admin;

            switch (arg)
            {
                case "":
                case "me":
                    if (player == null) { Context.Respond(Status(p)); return; }
                    Context.Respond("Crash stop is " + (p.IsOnFor(player.SteamUserId) ? "ON" : "OFF") + " for you."
                        + (p.Config.Enabled ? "" : " (Switched off server-wide right now.)")
                        + " If your game crashes or you disconnect while sitting in a ship, it stops dead. Use !crashstop on or !crashstop off.");
                    return;
                case "on":
                case "off":
                    if (player == null) { Context.Respond("Players use this in game. From the console use !crashstop server on|off."); return; }
                    p.SetFor(player.SteamUserId, arg == "on");
                    Context.Respond(arg == "on"
                        ? "Crash stop ON: if your game crashes or you disconnect while seated, your ship stops."
                        : "Crash stop OFF: your ship keeps going if you disconnect. Turn it back on with !crashstop on");
                    return;
            }

            if (!admin) { Context.Respond("Use !crashstop on or !crashstop off."); return; }
            switch (arg)
            {
                case "status": Context.Respond(Status(p)); break;
                case "reload":
                    string err;
                    Context.Respond(p.TryLoad(out err) ? "Reloaded GwCrashStop.json. " + Status(p) : "Could not read GwCrashStop.json (" + (err ?? "missing") + "). Old settings kept.");
                    break;
                case "server":
                    var v = Context.Args.Count > 1 ? Context.Args[1].ToLowerInvariant() : "";
                    if (v != "on" && v != "off") { Context.Respond("Use !crashstop server on or !crashstop server off."); break; }
                    p.Config.Enabled = v == "on"; p.SaveConfig();
                    Context.Respond("Crash stop is now " + (p.Config.Enabled ? "ON" : "OFF") + " for the whole server.");
                    break;
                case "set":
                    Context.Respond(Set(p, Context.Args.Count > 1 ? Context.Args[1] : null, Context.Args.Count > 2 ? Context.Args[2] : null));
                    break;
                default:
                    Context.Respond("Admin: !crashstop status | reload | server on|off | set <name> <value>. Players: !crashstop on|off");
                    break;
            }
        }

        private static string Status(CrashStopPlugin p)
        {
            var c = p.Config;
            return "Crash stop: " + (c.Enabled ? "ON" : "OFF") + " server-wide. Players who turned it off: " + p.OptedOutCount
                + ". Seated players now: " + p.SeatedCount + ", grids held now: " + p.HoldingCount
                + ", stops since restart: " + p.StopsThisSession + ", last: " + p.LastStop
                + ". Hold " + c.HoldSeconds + " s.";
        }

        private static string Set(CrashStopPlugin p, string name, string value)
        {
            var fields = typeof(CrashStopConfig).GetFields(BindingFlags.Public | BindingFlags.Instance);
            if (name == null)
            {
                var s = "Settings:";
                foreach (var f in fields) s += " " + f.Name + "=" + f.GetValue(p.Config);
                return s;
            }
            foreach (var f in fields)
            {
                if (!string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) continue;
                if (value == null) return f.Name + " = " + f.GetValue(p.Config);
                try
                {
                    object val = Convert.ChangeType(value, f.FieldType, System.Globalization.CultureInfo.InvariantCulture);
                    f.SetValue(p.Config, val);
                    p.SaveConfig();
                    return f.Name + " set to " + val + ".";
                }
                catch { return "Could not set " + f.Name + " to '" + value + "'."; }
            }
            return "No setting called '" + name + "'. Use !crashstop set to list them.";
        }
    }
}
