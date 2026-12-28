// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Globalization;
using System.Reflection;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwWater
{
    [Category("water")]
    public class WaterCommands : CommandModule
    {
        [Command("status", "Shows the water settings and what is floating right now.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var p = WaterPlugin.Instance;
            var c = p.Config;
            Context.Respond("Water " + (c.Enabled ? "ON" : "OFF") + ". Sea level " + c.SeaLevelMeters + " m. In water now: " +
                p.GridsInWater + " grid(s), " + p.PlayersInWater + " player(s), " + p.ItemsInWater + " item(s) (" + p.Candidates +
                " near the sea). Cost " + p.AvgMs.ToString("0.000") + " ms per tick. Buoyancy " + c.Buoyancy + ", drag " + c.LinearDrag +
                " + " + c.QuadraticDrag + " x speed, players float: " + c.FloatPlayers + ". Surface: " + p.SurfaceInfo + ".");
        }

        [Command("here", "Tells you how high above (or deep below) sea level you are.")]
        [Permission(MyPromoteLevel.None)]
        public void Here()
        {
            var ch = Context.Player?.Character;
            if (ch == null) { Context.Respond("Run this in game while spawned."); return; }
            string planet;
            double h = WaterPlugin.Instance.HeightAboveSea(ch.GetPosition(), out planet);
            if (double.IsNaN(h)) { Context.Respond("No ocean planet near you."); return; }
            Context.Respond(h >= 0 ? "You are " + h.ToString("0.0") + " m above sea level." : "You are " + (-h).ToString("0.0") + " m under water.");
        }

        [Command("sealevel", "Moves sea level: !water sealevel <metres> (0 = the planet's coastline). Use !water here to check.")]
        [Permission(MyPromoteLevel.Admin)]
        public void SeaLevel(double meters)
        {
            var p = WaterPlugin.Instance;
            p.Config.SeaLevelMeters = meters;
            p.SaveConfig();
            p.Scan();
            Context.Respond("Sea level is now " + meters + " m.");
        }

        [Command("on", "Turns the water on.")]
        [Permission(MyPromoteLevel.Admin)]
        public void On() { Switch(true); }

        [Command("off", "Turns the water off (nothing floats).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off() { Switch(false); }

        private void Switch(bool on)
        {
            var p = WaterPlugin.Instance;
            p.Config.Enabled = on;
            p.SaveConfig();
            if (on) p.Scan();
            Context.Respond("Water " + (on ? "ON" : "OFF") + ".");
        }

        [Command("set", "Changes a setting: !water set <name> <value>, e.g. !water set Buoyancy 2.5. !water set lists the names.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Set(string name = null, string value = null)
        {
            var p = WaterPlugin.Instance;
            var fields = typeof(WaterConfig).GetFields(BindingFlags.Public | BindingFlags.Instance);
            if (string.IsNullOrEmpty(name) || value == null)
            {
                var names = "";
                foreach (var f in fields)
                    if (f.FieldType == typeof(double) || f.FieldType == typeof(bool) || f.FieldType == typeof(int))
                        names += f.Name + "=" + Convert.ToString(f.GetValue(p.Config), CultureInfo.InvariantCulture) + " ";
                Context.Respond("Settings: " + names);
                return;
            }
            foreach (var f in fields)
            {
                if (!string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) continue;
                try
                {
                    object v;
                    if (f.FieldType == typeof(double)) v = double.Parse(value, CultureInfo.InvariantCulture);
                    else if (f.FieldType == typeof(int)) v = int.Parse(value, CultureInfo.InvariantCulture);
                    else if (f.FieldType == typeof(bool)) v = value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase) || value.Equals("on", StringComparison.OrdinalIgnoreCase);
                    else { Context.Respond(f.Name + " can only be changed in GwWater.json."); return; }
                    f.SetValue(p.Config, v);
                    p.SaveConfig();
                    p.Scan();
                    Context.Respond(f.Name + " = " + Convert.ToString(v, CultureInfo.InvariantCulture));
                }
                catch (Exception) { Context.Respond("Could not read '" + value + "' for " + f.Name + "."); }
                return;
            }
            Context.Respond("No setting called " + name + ". Type !water set to list them.");
        }

        [Command("reload", "Reloads GwWater.json after editing it.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reload()
        {
            var p = WaterPlugin.Instance;
            p.LoadConfig();
            p.ReloadSurface();
            p.Scan();
            Context.Respond("GwWater settings reloaded.");
        }
    }
}
