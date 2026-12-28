// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using Newtonsoft.Json;

namespace GwWheelStow
{
    // Settings, kept in Instance/GwWheelStow/config.json. Edit the file while the server is off,
    // or use "!wheels auto on|off" in game.
    public class StowConfig
    {
        // Master switch. When false the plugin does nothing at all, not even putting wheels back,
        // so only set it false after "!wheels auto off" has put every wheel back.
        public bool Enabled = true;

        // Take wheels off parked vehicles automatically. Off by default so the admin can test with
        // "!wheels stowhere" first. While this is off, every stowed wheel is put back (a few at a time).
        public bool AutoStow = false;

        // A vehicle's wheels come off once no player has been within StowDistance metres of it for
        // StowDelaySeconds; they go back on when a player comes within RestoreDistance. When the
        // Concealment plugin is installed both are kept inside its conceal distance automatically
        // (vehicles it hides are handled as described at StowConcealed).
        public double StowDistance = 2500;
        public double RestoreDistance = 2200;
        public double StowDelaySeconds = 30;

        // Stow parked vehicles right after the world loads (before anybody is online). Only with AutoStow.
        public bool StowOnStartup = true;

        // With the Concealment plugin: also take the wheels off vehicles Concealment is hiding. Such a vehicle
        // is shown (through Concealment) for one tick, held as a station and its wheels taken off in that same
        // tick; Concealment hides it again on its next pass. A hidden station right next to it (its floor) is
        // shown too; if a hidden ship or vehicle is next to it, it is left alone. At most MaxRevealsPerSecond
        // hidden vehicles are shown per second (for stowing, and for putting wheels back when auto stow is off).
        public bool StowConcealed = true;
        public int MaxRevealsPerSecond = 4;

        // Vehicles whose grid name contains one of these (any case) are never stowed.
        public string[] ExcludeNameTags = { "[NoStow]" };

        // Only vehicles owned by a real player are stowed (not NPC, pirate or unowned grids).
        public bool PlayerOwnedOnly = true;

        // Groups bigger than this (grids joined by rotors, pistons, hinges, connectors) are left alone,
        // and so are groups that would need more than MaxBlocksToHold blocks turned into stations.
        public int MaxGridsInGroup = 40;
        public int MaxBlocksToHold = 15000;

        // How often the plugin looks for work (seconds).
        public double StowScanSeconds = 10;
        public double RestoreScanSeconds = 1;

        // Rate limits, so wheels never come back all at once: at most MaxWheelsPerTick wheels in one
        // game tick and MaxWheelsPerSecond in one second, nearest vehicles first. At most one vehicle
        // is turned back into a ship every TicksBetweenVehicles ticks. Stowing is limited the same way.
        public int MaxWheelsPerTick = 2;
        public int MaxWheelsPerSecond = 15;
        public int TicksBetweenVehicles = 6;
        public int MaxStowWheelsPerSecond = 60;

        // Before a vehicle turns back into a ship, the ground under every wheel that stood on ground
        // must be there again (the planet builds its collision only around moving things). The plugin
        // waits up to this long, then keeps the vehicle held and tries again later.
        public double GroundWaitSeconds = 20;

        // A stowed wheel whose vehicle disappeared (cut and pasted, hangar) is kept this many days in
        // case the vehicle comes back with the same name, then forgotten.
        public double OrphanDays = 7;

        // For this many minutes after a wheel goes back on, its "can be damaged/edited" flags follow
        // the vehicle's (so offline protection unlocking the vehicle unlocks its wheels too).
        public double FollowFlagsMinutes = 60;

        public static StowConfig Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var c = JsonConvert.DeserializeObject<StowConfig>(File.ReadAllText(path));
                    if (c != null) { c.Save(path); return c; }
                }
            }
            catch (Exception) { }
            var d = new StowConfig();
            d.Save(path);
            return d;
        }

        public void Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonConvert.SerializeObject(this, Formatting.Indented));
            }
            catch (Exception) { }
        }
    }
}
