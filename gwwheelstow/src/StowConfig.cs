using System;
using System.IO;
using Newtonsoft.Json;

namespace GwWheelStow
{
    // Settings, kept in Instance/GwWheelStow/config.json. Edit the file while the server is off,
    // or use "!wheels auto on|off" in game.
    public class StowConfig
    {
        // Master switch. When false the plugin does nothing at all (it does not even restore wheels),
        // so only turn it off after "!wheels restoreall" and a save.
        public bool Enabled = true;

        // Take wheels off parked vehicles automatically. Off by default so the admin can test
        // with "!wheels stowhere" first. Putting wheels back always works, even when this is off.
        public bool AutoStow = false;

        // A vehicle's wheels come off once no player has been within this many metres of it
        // for StowDelaySeconds. Keep it below the Concealment plugin's conceal distance (3000 m).
        public double StowDistance = 2500;
        public double StowDelaySeconds = 20;

        // Wheels go back on as soon as a player comes within this many metres.
        public double RestoreDistance = 2200;

        // Also take wheels off vehicles that Concealment has already hidden (it shows the vehicle
        // for a moment, then hides it again on its next pass). Needed to catch vehicles after a restart.
        public bool StowConcealed = true;

        // Stow every parked vehicle as soon as the world has loaded (nobody is online yet).
        public bool StowOnStartup = true;

        // A vehicle that moves faster than this (m/s) is never stowed.
        public double MaxSpeed = 0.3;

        // Vehicles whose grid name contains one of these are never stowed.
        public string[] ExcludeNameTags = { "[NoStow]", "[nostow]" };

        // Groups bigger than this (grids joined by rotors, pistons, connectors, landing gear) are left alone.
        public int MaxGridsInGroup = 60;

        // How often the plugin looks (seconds), and how much work it does per game tick.
        public double StowScanSeconds = 10;
        public double RestoreScanSeconds = 2;
        public int MaxGroupsPerTick = 4;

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
