// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Sandbox.ModAPI;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwWater
{
    [Category("water")]
    public class WaterCommands : CommandModule
    {
        private static ServerWater W { get { return WaterPlugin.Instance.Water; } }

        // players' commands that write the settings file are limited to one every 3 s each (no disk spam)
        private static readonly System.Collections.Generic.Dictionary<ulong, System.DateTime> LastHud =
            new System.Collections.Generic.Dictionary<ulong, System.DateTime>();

        [Command("help", "Lists the water commands.")]
        [Permission(MyPromoteLevel.None)]
        public void Help()
        {
            Context.Respond("!water here - how high above (or deep under) the sea you are. " +
                            "!water sub - ballast tanks of the grid you sit in (or the nearest one with tanks). " +
                            "!water hud on|off - the Submarine panel while you pilot a grid with ballast tanks. " +
                            "!water cob - markers at your ship's center of buoyancy and center of gravity. " +
                            "Admins: !water status, deep, waves on|off|calm|normal|storm, haze on|off|light|normal|thick, on, off, sealevel <m>, set <name> <value>, reload, dryzones, dryhere <radius m> [name], dryremove <number>.");
        }

        [Command("status", "Shows the water settings and what is floating right now.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            Context.Respond(W.StatusText());
        }

        [Command("here", "Tells you how high above (or deep below) sea level you are.")]
        [Permission(MyPromoteLevel.None)]
        public void Here()
        {
            var ch = Context.Player == null ? null : Context.Player.Character;
            if (ch == null) { Context.Respond("Run this in game while spawned."); return; }
            Context.Respond(W.Here(ch.WorldAABB.Center));
        }

        [Command("deep", "Lists the grids that are in the crush zone at the bottom of the sea.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Deep() { Context.Respond(W.Deep.ListText()); }

        [Command("waves", "Moving waves that rock ships: !water waves on|off|calm|normal|storm")]
        [Permission(MyPromoteLevel.Admin)]
        public void Waves(string what = "") { Context.Respond(W.SetWaves(what)); }

        [Command("haze", "Haze under water, thicker and darker with depth: !water haze on|off|light|normal|thick")]
        [Permission(MyPromoteLevel.Admin)]
        public void Haze(string what = "") { Context.Respond(W.SetHaze(what)); }

        [Command("sub", "Shows the ballast tanks of the grid you are sitting in, or of the nearest grid with tanks.")]
        [Permission(MyPromoteLevel.None)]
        public void Sub()
        {
            var p = Context.Player;
            var seat = p == null || p.Controller == null || p.Controller.ControlledEntity == null ? null : p.Controller.ControlledEntity.Entity as IMyShipController;
            if (seat != null) { Context.Respond(W.Sub(seat.CubeGrid)); return; }
            var ch = p == null ? null : p.Character;
            Context.Respond(ch == null ? W.Sub(null) : W.SubNear(ch.WorldAABB.Center));
        }

        [Command("hud", "Turns the Submarine panel on or off for you: !water hud on|off")]
        [Permission(MyPromoteLevel.None)]
        public void Hud(string onOff = "")
        {
            var p = Context.Player;
            if (p == null) { Context.Respond("Run this in game."); return; }
            if (!string.IsNullOrEmpty(onOff))
            {
                System.DateTime last;
                var now = System.DateTime.UtcNow;
                if (LastHud.TryGetValue(p.SteamUserId, out last) && (now - last).TotalSeconds < 3) { Context.Respond("Wait a moment and try again."); return; }
                if (LastHud.Count > 2000) LastHud.Clear();
                LastHud[p.SteamUserId] = now;
            }
            Context.Respond(W.Hud(p.SteamUserId, p.IdentityId, onOff));
        }

        [Command("cob", "Shows the center of buoyancy and the center of gravity of your ship: !water cob (again to switch it off)")]
        [Permission(MyPromoteLevel.None)]
        public void Cob(string onOff = "")
        {
            var p = Context.Player;
            if (p == null) { Context.Respond("Run this in game."); return; }
            Context.Respond(W.Marks.Command(p, onOff));
        }

        [Command("sealevel", "Moves sea level: !water sealevel <metres> (0 = the planet's coastline). Use !water here to check.")]
        [Permission(MyPromoteLevel.Admin)]
        public void SeaLevel(double meters)
        {
            if (double.IsNaN(meters) || double.IsInfinity(meters)) { Context.Respond("Give a number of metres, e.g. !water sealevel 0"); return; }
            W.Settings.SeaLevelMeters = meters;
            W.SettingsChanged(false);
            Context.Respond("Sea level is now " + W.Settings.SeaLevelMeters + " m (allowed -5000 to 5000). The visible water layer does not move with it.");
        }

        [Command("on", "Turns the water on.")]
        [Permission(MyPromoteLevel.Admin)]
        public void On() { Switch(true); }

        [Command("off", "Turns the water off (nothing floats).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off() { Switch(false); }

        private void Switch(bool on)
        {
            W.ResetFaults(); // an admin's own on/off is what counts (and "off" is saved as off)
            W.Settings.Enabled = on;
            W.SettingsChanged(false);
            Context.Respond("Water " + (on ? "ON" : "OFF") + ".");
        }

        [Command("set", "Changes a setting: !water set <name> <value>, e.g. !water set Buoyancy 2.5. !water set lists them.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Set(string name = null, string value = null)
        {
            if (string.IsNullOrEmpty(name) || value == null) { Context.Respond("Settings: " + W.Engine.ListSettings()); return; }
            var err = W.Engine.SetValue(name, value);
            if (err != null) { Context.Respond(err); return; }
            W.SettingsChanged(name.Equals("MatchVisibleSurface", System.StringComparison.OrdinalIgnoreCase) ||
                              name.Equals("SurfaceModel", System.StringComparison.OrdinalIgnoreCase));
            Context.Respond(name + " set. Values outside the safe range are pulled back into it. Now: " + W.Engine.ListSettings());
        }

        [Command("reload", "Reloads GwWater.json after editing it.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reload()
        {
            W.ResetFaults(); // a reload is a fresh start: the file decides whether the water is on
            W.LoadConfig();
            W.SettingsChanged(true);
            Context.Respond("GwWater settings reloaded. " + W.StatusText());
        }

        [Command("dryzones", "Lists the places where the sea has no effect (mines and pits below sea level).")]
        [Permission(MyPromoteLevel.Admin)]
        public void DryZones()
        {
            Context.Respond(W.Engine.ZonesText());
        }

        [Command("dryhere", "Adds a dry area centred where you stand: !water dryhere <radius m> [name]")]
        [Permission(MyPromoteLevel.Admin)]
        public void DryHere(double radius, string name = "")
        {
            var ch = Context.Player == null ? null : Context.Player.Character;
            if (ch == null) { Context.Respond("Run this in game while spawned."); return; }
            var msg = W.Engine.AddDryZoneHere(ch.GetPosition(), radius, name ?? "");
            W.SettingsChanged(false);
            Context.Respond(msg);
        }

        [Command("dryremove", "Removes an extra dry area: !water dryremove <number> (see !water dryzones)")]
        [Permission(MyPromoteLevel.Admin)]
        public void DryRemove(int number)
        {
            var msg = W.Engine.RemoveDryZone(number);
            W.SettingsChanged(false);
            Context.Respond(msg);
        }
    }
}
