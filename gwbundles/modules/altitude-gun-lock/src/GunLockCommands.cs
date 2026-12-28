// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Sandbox.Game.Entities;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;
using VRageMath;

namespace AltitudeGunLock
{
    [Category("gunlock")]
    [GwBundles.Core.GwLateCommands]
    internal class GunLockCommands : CommandModule
    {
        private static AltitudeGunLockPlugin P { get { return AltitudeGunLockPlugin.Instance; } }
        private static GunLockConfig Cfg { get { return AltitudeGunLockPlugin.Instance.Settings; } }

        // ---------- everyone ----------

        [Command("help", "Lists the Altitude Gun Lock commands.")]
        [Permission(MyPromoteLevel.None)]
        public void Help()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Altitude Gun Lock: guns switch off above " + F(Cfg.AltitudeLimitMeters) + " m. AI blocks are never touched.");
            sb.AppendLine("!gunlock check - your altitude and whether your guns are locked");
            if (Context.Player == null || Context.Player.PromoteLevel >= MyPromoteLevel.Admin)
            {
                sb.AppendLine("Admin:");
                sb.AppendLine("!gunlock status - show all settings");
                sb.AppendLine("!gunlock height <meters> - set the altitude limit");
                sb.AppendLine("!gunlock buffer <meters> - how far below the limit guns unlock");
                sb.AppendLine("!gunlock on | off - turn the plugin on/off (off = all guns back on)");
                sb.AppendLine("!gunlock space on|off - lock guns in space (no gravity)");
                sb.AppendLine("!gunlock stations on|off - also check static grids");
                sb.AppendLine("!gunlock npc on|off - also check NPC grids");
                sb.AppendLine("!gunlock notify on|off - chat messages to pilots");
                sb.AppendLine("!gunlock reenable on|off - turn guns back on when below");
                sb.AppendLine("!gunlock interval <seconds> - how often grids are checked");
                sb.AppendLine("!gunlock addweapon | removeweapon <TypeId, SubtypeId or TypeId/SubtypeId> - modded weapons to also lock");
                sb.AppendLine("!gunlock allow | disallow <TypeId, SubtypeId or TypeId/SubtypeId> - guns that are never locked");
                sb.AppendLine("!gunlock locked - list grids whose guns are locked right now");
                sb.AppendLine("!gunlock reload - reload AltitudeGunLock.cfg after editing it");
            }
            Context.Respond(sb.ToString());
        }

        [Command("check", "Shows your altitude above the ground and whether your grid's guns are locked.")]
        [Permission(MyPromoteLevel.None)]
        public void Check()
        {
            var player = Context.Player;
            if (player == null)
            {
                Context.Respond("Use this in game.");
                return;
            }

            MyCubeGrid grid = null;
            var controlled = player.Controller != null && player.Controller.ControlledEntity != null
                ? player.Controller.ControlledEntity.Entity
                : null;
            var block = controlled as MyCubeBlock;
            if (block != null) grid = block.CubeGrid;

            Vector3D position;
            if (grid != null) position = grid.PositionComp.WorldAABB.Center;
            else if (player.Character != null) position = player.Character.GetPosition();
            else
            {
                Context.Respond("You have no character right now.");
                return;
            }

            double altitude;
            bool inGravity = AltitudeHelper.TryGetSurfaceAltitude(position, out altitude);
            string where = inGravity ? F(altitude) + " m above the ground" : "in space (no planet gravity)";
            string limit = "Limit: " + F(Cfg.AltitudeLimitMeters) + " m.";

            if (!Cfg.Enabled)
            {
                Context.Respond("You are " + where + ". Altitude Gun Lock is switched off right now.");
                return;
            }
            if (grid == null)
            {
                Context.Respond("You are " + where + ". " + limit + " Sit in a cockpit or remote to check a grid.");
                return;
            }

            string state;
            if (P.Service.IsGridLocked(grid.EntityId))
                state = "Guns on " + grid.DisplayName + " are LOCKED (off). They come back below " + F(Math.Max(0, Cfg.AltitudeLimitMeters - Cfg.UnlockBufferMeters)) + " m.";
            else if (grid.IsStatic && !Cfg.ApplyToStations)
                state = grid.DisplayName + " is a station: not restricted.";
            else
                state = "Guns on " + grid.DisplayName + " are allowed.";

            Context.Respond(grid.DisplayName + " is " + where + ". " + limit + " " + state);
        }

        // ---------- admin ----------

        [Command("status", "Shows all Altitude Gun Lock settings.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var c = Cfg;
            var sb = new StringBuilder();
            sb.AppendLine("Altitude Gun Lock is " + (c.Enabled ? "ON" : "OFF"));
            sb.AppendLine("Limit: " + F(c.AltitudeLimitMeters) + " m, unlock buffer: " + F(c.UnlockBufferMeters) + " m (guns come back below " + F(Math.Max(0, c.AltitudeLimitMeters - c.UnlockBufferMeters)) + " m)");
            sb.AppendLine("Lock in space: " + OnOff(c.LockInSpace) + ", stations: " + OnOff(c.ApplyToStations) + ", NPC grids: " + OnOff(c.ApplyToNpcGrids));
            sb.AppendLine("Re-enable when below: " + OnOff(c.ReEnableGunsWhenBelow) + ", pilot messages: " + OnOff(c.NotifyPilots) + ", check every " + F2(c.CheckIntervalSeconds) + " s");
            sb.AppendLine("Extra weapons: " + (c.ExtraWeapons.Count == 0 ? "(none)" : string.Join(", ", c.ExtraWeapons)));
            sb.AppendLine("Allowed guns: " + (c.AllowedGuns.Count == 0 ? "(none)" : string.Join(", ", c.AllowedGuns)));
            sb.AppendLine("Locked grids right now: " + P.Service.GetLockedGrids().Count + ", guns switched off by the plugin: " + P.Service.DisabledGunCount);
            sb.AppendLine("Config file: " + P.ConfigPath);
            Context.Respond(sb.ToString());
        }

        [Command("height", "Sets the altitude limit in meters. Example: !gunlock height 800")]
        [Permission(MyPromoteLevel.Admin)]
        public void Height(string meters = null)
        {
            double value;
            if (!TryMeters(meters, out value)) { Context.Respond("Usage: !gunlock height <meters>   (now " + F(Cfg.AltitudeLimitMeters) + " m)"); return; }
            Cfg.AltitudeLimitMeters = value;
            Save("Altitude limit set to " + F(Cfg.AltitudeLimitMeters) + " m.");
        }

        [Command("buffer", "How many meters below the limit a grid must drop before its guns unlock. Example: !gunlock buffer 25")]
        [Permission(MyPromoteLevel.Admin)]
        public void Buffer(string meters = null)
        {
            double value;
            if (!TryMeters(meters, out value)) { Context.Respond("Usage: !gunlock buffer <meters>   (now " + F(Cfg.UnlockBufferMeters) + " m)"); return; }
            Cfg.UnlockBufferMeters = value;
            Save("Unlock buffer set to " + F(Cfg.UnlockBufferMeters) + " m (guns come back below " + F(Math.Max(0, Cfg.AltitudeLimitMeters - Cfg.UnlockBufferMeters)) + " m).");
        }

        [Command("interval", "How often grids are checked, in seconds (0.25 to 60).")]
        [Permission(MyPromoteLevel.Admin)]
        public void Interval(string seconds = null)
        {
            double value;
            if (!TryMeters(seconds, out value)) { Context.Respond("Usage: !gunlock interval <seconds>   (now " + F2(Cfg.CheckIntervalSeconds) + " s)"); return; }
            Cfg.CheckIntervalSeconds = value;
            Save("Grids are now checked every " + F2(Cfg.CheckIntervalSeconds) + " s.");
        }

        [Command("on", "Turns Altitude Gun Lock on.")]
        [Permission(MyPromoteLevel.Admin)]
        public void TurnOn()
        {
            Cfg.Enabled = true;
            Save("Altitude Gun Lock is ON.");
        }

        [Command("off", "Turns Altitude Gun Lock off. Guns it switched off are switched back on.")]
        [Permission(MyPromoteLevel.Admin)]
        public void TurnOff()
        {
            Cfg.Enabled = false;
            Save("Altitude Gun Lock is OFF. Guns it switched off will be switched back on" + (Cfg.ReEnableGunsWhenBelow ? "." : " only if reenable is on (it is off)."));
        }

        [Command("space", "on = grids in space (no planet gravity) have their guns locked.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Space(string onOff = null)
        {
            Toggle(onOff, "space", v => Cfg.LockInSpace = v, Cfg.LockInSpace, "Guns in space are locked", "Guns in space are allowed");
        }

        [Command("stations", "on = static grids (stations) are also checked.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Stations(string onOff = null)
        {
            Toggle(onOff, "stations", v => Cfg.ApplyToStations = v, Cfg.ApplyToStations, "Stations are checked too", "Stations are never touched");
        }

        [Command("npc", "on = NPC-owned grids are also checked.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Npc(string onOff = null)
        {
            Toggle(onOff, "npc", v => Cfg.ApplyToNpcGrids = v, Cfg.ApplyToNpcGrids, "NPC grids are checked too", "NPC grids are never touched");
        }

        [Command("notify", "on = pilots and owners get a chat message when their guns lock or unlock.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Notify(string onOff = null)
        {
            Toggle(onOff, "notify", v => Cfg.NotifyPilots = v, Cfg.NotifyPilots, "Pilot messages are on", "Pilot messages are off");
        }

        [Command("reenable", "on = guns the plugin switched off come back on when the grid is below the limit.")]
        [Permission(MyPromoteLevel.Admin)]
        public void ReEnable(string onOff = null)
        {
            Toggle(onOff, "reenable", v => Cfg.ReEnableGunsWhenBelow = v, Cfg.ReEnableGunsWhenBelow, "Guns come back on below the limit", "Guns stay off; players turn them on themselves");
        }

        [Command("addweapon", "Also lock a modded weapon block. Example: !gunlock addweapon ConveyorSorter/MyCannon")]
        [Permission(MyPromoteLevel.Admin)]
        public void AddWeapon(string block = null)
        {
            ListAdd(block, Cfg.ExtraWeapons, "addweapon", "will now be locked when flying");
        }

        [Command("removeweapon", "Remove a block from the extra weapons list.")]
        [Permission(MyPromoteLevel.Admin)]
        public void RemoveWeapon(string block = null)
        {
            ListRemove(block, Cfg.ExtraWeapons, "removeweapon", "extra weapons");
        }

        [Command("allow", "Never lock this gun block. Example: !gunlock allow LargeInteriorTurret")]
        [Permission(MyPromoteLevel.Admin)]
        public void Allow(string block = null)
        {
            ListAdd(block, Cfg.AllowedGuns, "allow", "will never be locked");
        }

        [Command("disallow", "Remove a block from the allowed guns list.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Disallow(string block = null)
        {
            ListRemove(block, Cfg.AllowedGuns, "disallow", "allowed guns");
        }

        [Command("locked", "Lists grids whose guns are locked right now.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Locked()
        {
            var grids = P.Service.GetLockedGrids();
            if (grids.Count == 0)
            {
                Context.Respond("No grids are locked right now.");
                return;
            }
            var sb = new StringBuilder();
            sb.AppendLine(grids.Count + " locked grid(s):");
            foreach (var kv in grids.OrderBy(k => k.Value.Name))
            {
                string alt = double.IsNaN(kv.Value.Altitude) ? "space" : F(kv.Value.Altitude) + " m";
                sb.AppendLine("- " + kv.Value.Name + " (" + alt + ", " + kv.Value.Guns + " guns, id " + kv.Key + ")");
            }
            Context.Respond(sb.ToString());
        }

        [Command("reload", "Reloads AltitudeGunLock.cfg after you edit it.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reload()
        {
            string error;
            if (P.ReloadSettings(out error))
                Context.Respond("Settings reloaded. Limit " + F(Cfg.AltitudeLimitMeters) + " m, plugin " + (Cfg.Enabled ? "ON" : "OFF") + ".");
            else
                Context.Respond("Could not read the config file, old settings kept: " + error);
        }

        // ---------- helpers ----------

        private void Save(string message)
        {
            P.SaveSettings();
            Context.Respond(message + " (saved)");
        }

        private void Toggle(string text, string name, Action<bool> set, bool current, string onText, string offText)
        {
            bool value;
            if (!GunLockConfig.TryParseBool(text, out value))
            {
                Context.Respond("Usage: !gunlock " + name + " on|off   (now " + OnOff(current) + ")");
                return;
            }
            set(value);
            Save(value ? onText + "." : offText + ".");
        }

        private void ListAdd(string block, System.Collections.Generic.List<string> list, string name, string what)
        {
            if (string.IsNullOrWhiteSpace(block)) { Context.Respond("Usage: !gunlock " + name + " <TypeId, SubtypeId or TypeId/SubtypeId>"); return; }
            block = block.Trim();
            if (list.Any(s => string.Equals(s, block, StringComparison.OrdinalIgnoreCase))) { Context.Respond(block + " is already on the list."); return; }
            list.Add(block);
            Save(block + " " + what + ".");
        }

        private void ListRemove(string block, System.Collections.Generic.List<string> list, string name, string listName)
        {
            if (string.IsNullOrWhiteSpace(block)) { Context.Respond("Usage: !gunlock " + name + " <entry>   (" + listName + ": " + (list.Count == 0 ? "none" : string.Join(", ", list)) + ")"); return; }
            int removed = list.RemoveAll(s => string.Equals(s, block.Trim(), StringComparison.OrdinalIgnoreCase));
            if (removed == 0) { Context.Respond(block + " is not on the " + listName + " list."); return; }
            Save(block.Trim() + " removed from " + listName + ".");
        }

        private static bool TryMeters(string text, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim().TrimEnd('m', 'M', 's', 'S').Trim();
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= 0 && !double.IsInfinity(value);
        }

        private static string F(double v) { return v.ToString("0", CultureInfo.InvariantCulture); }
        private static string F2(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
        private static string OnOff(bool v) { return v ? "on" : "off"; }
    }
}
