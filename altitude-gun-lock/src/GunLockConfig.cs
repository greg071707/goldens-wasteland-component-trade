// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace AltitudeGunLock
{
    /// <summary>
    /// Settings, stored as a commented XML file (AltitudeGunLock.cfg) in the Torch instance folder.
    /// The file is written by this class so every setting carries an explanation.
    /// </summary>
    public class GunLockConfig
    {
        public bool Enabled = true;
        public double AltitudeLimitMeters = 800;
        public double UnlockBufferMeters = 25;
        public double CheckIntervalSeconds = 1;
        public bool LockInSpace = true;
        public bool ApplyToStations = false;
        public bool ApplyToNpcGrids = false;
        public bool ReEnableGunsWhenBelow = true;
        public bool NotifyPilots = true;
        public string LockMessage = "{grid} is above {limit} m: its guns are switched off. Aircraft may only fight with custom missiles.";
        public string UnlockMessage = "{grid} is back below {limit} m: its guns are back on.";
        public List<string> ExtraWeapons = new List<string>();
        public List<string> AllowedGuns = new List<string> { "Searchlight" };

        public void Clamp()
        {
            if (double.IsNaN(AltitudeLimitMeters) || AltitudeLimitMeters < 0) AltitudeLimitMeters = 0;
            if (double.IsNaN(UnlockBufferMeters) || UnlockBufferMeters < 0) UnlockBufferMeters = 0;
            if (double.IsNaN(CheckIntervalSeconds) || CheckIntervalSeconds < 0.25) CheckIntervalSeconds = 0.25;
            if (CheckIntervalSeconds > 60) CheckIntervalSeconds = 60;
            if (ExtraWeapons == null) ExtraWeapons = new List<string>();
            if (AllowedGuns == null) AllowedGuns = new List<string>();
            if (LockMessage == null) LockMessage = "";
            if (UnlockMessage == null) UnlockMessage = "";
        }

        // ---------- load / save ----------

        public static GunLockConfig LoadOrCreate(string path, out string error)
        {
            error = null;
            if (!File.Exists(path))
            {
                var fresh = new GunLockConfig();
                fresh.Save(path);
                return fresh;
            }

            GunLockConfig loaded;
            if (!TryLoad(path, out loaded, out error))
                return new GunLockConfig(); // keep the broken file untouched so the admin can fix it

            loaded.Save(path); // adds any settings that are missing from an older file
            return loaded;
        }

        public static bool TryLoad(string path, out GunLockConfig config, out string error)
        {
            config = new GunLockConfig();
            error = null;
            try
            {
                var root = XDocument.Load(path).Root;
                if (root == null) throw new InvalidDataException("the file is empty");

                config.Enabled = ReadBool(root, "Enabled", config.Enabled);
                config.AltitudeLimitMeters = ReadDouble(root, "AltitudeLimitMeters", config.AltitudeLimitMeters);
                config.UnlockBufferMeters = ReadDouble(root, "UnlockBufferMeters", config.UnlockBufferMeters);
                config.CheckIntervalSeconds = ReadDouble(root, "CheckIntervalSeconds", config.CheckIntervalSeconds);
                config.LockInSpace = ReadBool(root, "LockInSpace", config.LockInSpace);
                config.ApplyToStations = ReadBool(root, "ApplyToStations", config.ApplyToStations);
                config.ApplyToNpcGrids = ReadBool(root, "ApplyToNpcGrids", config.ApplyToNpcGrids);
                config.ReEnableGunsWhenBelow = ReadBool(root, "ReEnableGunsWhenBelow", config.ReEnableGunsWhenBelow);
                config.NotifyPilots = ReadBool(root, "NotifyPilots", config.NotifyPilots);
                config.LockMessage = ReadString(root, "LockMessage", config.LockMessage);
                config.UnlockMessage = ReadString(root, "UnlockMessage", config.UnlockMessage);
                config.ExtraWeapons = ReadList(root, "ExtraWeapons", config.ExtraWeapons);
                config.AllowedGuns = ReadList(root, "AllowedGuns", config.AllowedGuns);
                config.Clamp();
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }

        public void Save(string path)
        {
            Clamp();
            var root = new XElement("AltitudeGunLock");

            Add(root, "Enabled", Enabled,
                "true = the plugin is active. false = nothing is locked and every gun the plugin switched off is switched back on.");
            Add(root, "AltitudeLimitMeters", AltitudeLimitMeters,
                "Height above the ground (planet surface, in meters) above which guns are switched off.");
            Add(root, "UnlockBufferMeters", UnlockBufferMeters,
                "A locked grid must drop this many meters BELOW the limit before its guns come back. Stops guns flickering on/off at the limit (800 limit + 25 buffer = unlock below 775 m).");
            Add(root, "CheckIntervalSeconds", CheckIntervalSeconds,
                "How often grids are checked, in seconds (0.25 to 60). Turning a locked gun back on by hand is blocked instantly regardless.");
            Add(root, "LockInSpace", LockInSpace,
                "true = grids outside planet gravity (space) count as flying and have their guns switched off. false = space is not restricted.");
            Add(root, "ApplyToStations", ApplyToStations,
                "true = static grids (stations) are also checked. false = stations are never touched.");
            Add(root, "ApplyToNpcGrids", ApplyToNpcGrids,
                "true = NPC-owned grids (pirates, drones, etc.) are also checked. false = NPC grids are never touched.");
            Add(root, "ReEnableGunsWhenBelow", ReEnableGunsWhenBelow,
                "true = when a grid comes back down, the guns this plugin switched off are switched back on. Guns the player had off already stay off.");
            Add(root, "NotifyPilots", NotifyPilots,
                "true = pilots and owners get a chat message when their grid's guns are locked or unlocked.");
            Add(root, "LockMessage", LockMessage,
                "Chat message when guns are switched off. Placeholders: {grid} {limit} {altitude}. Leave empty for no message.");
            Add(root, "UnlockMessage", UnlockMessage,
                "Chat message when guns come back on. Placeholders: {grid} {limit} {altitude}. Leave empty for no message.");

            root.Add(new XComment(" ExtraWeapons: blocks to ALSO treat as guns, for modded weapons the plugin does not detect on its own (for example WeaponCore weapons). " +
                                  "Each <Block> is a block TypeId (ConveyorSorter), a SubtypeId (MyCoolCannon) or TypeId/SubtypeId (ConveyorSorter/MyCoolCannon). "));
            root.Add(new XElement("ExtraWeapons", ExtraWeapons.Select(s => new XElement("Block", s))));

            root.Add(new XComment(" AllowedGuns: gun blocks that are NEVER switched off, even when flying. Same format as ExtraWeapons. " +
                                  "AI blocks (offensive, defensive, flight, task, recorder, event controller, turret controller), cockpits, remote controls, " +
                                  "programmable blocks, timers, warheads, merge blocks, connectors, thrusters and gyros are always protected and never touched. "));
            root.Add(new XElement("AllowedGuns", AllowedGuns.Select(s => new XElement("Block", s))));

            var doc = new XDocument(
                new XComment(" Altitude Gun Lock settings. Edit, save, then type !gunlock reload in game (or restart). Every setting can also be changed with !gunlock commands. "),
                root);

            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            doc.Save(path);
        }

        private static void Add(XElement root, string name, object value, string comment)
        {
            root.Add(new XComment(" " + comment.Replace("--", "-") + " "));
            if (value is bool) root.Add(new XElement(name, (bool)value ? "true" : "false"));
            else if (value is double) root.Add(new XElement(name, ((double)value).ToString("0.##", CultureInfo.InvariantCulture)));
            else root.Add(new XElement(name, value ?? ""));
        }

        private static bool ReadBool(XElement root, string name, bool fallback)
        {
            bool value;
            var e = root.Element(name);
            return e != null && TryParseBool(e.Value, out value) ? value : fallback;
        }

        public static bool TryParseBool(string text, out bool value)
        {
            value = false;
            if (text == null) return false;
            switch (text.Trim().ToLowerInvariant())
            {
                case "true": case "yes": case "on": case "1": case "enable": case "enabled":
                    value = true; return true;
                case "false": case "no": case "off": case "0": case "disable": case "disabled":
                    value = false; return true;
                default:
                    return false;
            }
        }

        private static double ReadDouble(XElement root, string name, double fallback)
        {
            double value;
            var e = root.Element(name);
            return e != null && double.TryParse(e.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : fallback;
        }

        private static string ReadString(XElement root, string name, string fallback)
        {
            var e = root.Element(name);
            return e != null ? e.Value.Trim() : fallback;
        }

        private static List<string> ReadList(XElement root, string name, List<string> fallback)
        {
            var e = root.Element(name);
            if (e == null) return new List<string>(fallback);
            return e.Elements("Block")
                    .Select(x => x.Value.Trim())
                    .Where(x => x.Length > 0)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
        }
    }
}
