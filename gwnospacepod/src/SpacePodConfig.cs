// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.IO;
using Newtonsoft.Json;

namespace GwNoSpacePod
{
    // Settings, kept in Instance/GwNoSpacePod/config.json. Edit while the server is off, or use !spacepod in game.
    public class SpacePodConfig
    {
        // Master switch. false = the game's normal respawn behaviour (space pods allowed and listed).
        public bool Enabled = true;

        // Take the space pod choices off everyone's respawn screen (works for PC and Xbox, no client mod).
        // The server tells each player's game that all of space is "inside a planet", so the game lists no space options.
        public bool HideFromRespawnScreen = true;

        // If a space pod request still reaches the server (an old screen, a fixed-position ship), send that player
        // down in a planet drop pod instead. false = refuse the request and leave them on the respawn screen.
        public bool RedirectToPlanetPod = true;

        // Planet used for redirects: the first planet whose name contains this text (case ignored).
        // Empty = a random planet that has drop pods.
        public string RedirectPlanetName = "";

        // Respawn ship subtype ids (see !spacepod list) that are still allowed to spawn in space.
        public string[] AllowedShips = new string[0];

        // Chat line the player gets when their space pod is turned into a planet drop pod.
        public string RedirectMessage = "Space pods are off on Golden's Wasteland. You were sent down in a drop pod on {planet}.";
        public string RefusedMessage = "Space pods are off on Golden's Wasteland. Pick a planet drop pod or a medical room.";

        public static SpacePodConfig Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var c = JsonConvert.DeserializeObject<SpacePodConfig>(File.ReadAllText(path));
                    if (c != null) { if (c.AllowedShips == null) c.AllowedShips = new string[0]; c.Save(path); return c; }
                }
            }
            catch (Exception) { }
            var d = new SpacePodConfig();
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
