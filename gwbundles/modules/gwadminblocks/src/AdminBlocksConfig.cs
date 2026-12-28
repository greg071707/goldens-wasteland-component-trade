// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace GwAdminBlocks
{
    // Settings, kept in Instance/GwAdminBlocks/config.json. Edit while the server is off, or use !adminblocks in game.
    public class AdminBlocksConfig
    {
        // Master switch. false = anyone may build the listed blocks.
        public bool Enabled = true;

        // The admin-only blocks. Each entry is either a SubtypeId ("GW_AdminStore") or TypeId/SubtypeId
        // ("StoreBlock/StoreBlock", "SafeZoneBlock/SafeZoneBlock"). TypeId may be written with or without
        // "MyObjectBuilder_". Case is ignored. Stand next to a block and type !adminblocks ids to see its exact id.
        public List<string> Blocks = new List<string>();

        // Lowest rank that may build them. Creative tools need SpaceMaster or higher, so SpaceMaster means
        // "anyone who is allowed to switch creative tools on". Options: Moderator, SpaceMaster, Admin, Owner.
        public string MinRank = "SpaceMaster";

        // Blocks with no builder (0) or built by an NPC identity (encounters, trade stations, other plugins) are allowed.
        public bool AllowNpcAndServer = true;

        // true = also check whole grids that appear (hangar loads, grid splits, merges). Only the builder's rank
        // counts there, so an admin-placed block is never removed later because the admin has creative tools off.
        public bool CheckNewGrids = true;

        // Chat line the builder gets when a block is removed. {block} = the block's name.
        public string RemovedMessage = "{block} is an admin-only block and was removed.";

        public static AdminBlocksConfig Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var c = JsonConvert.DeserializeObject<AdminBlocksConfig>(File.ReadAllText(path));
                    if (c != null) { if (c.Blocks == null) c.Blocks = new List<string>(); c.Save(path); return c; }
                }
            }
            catch (Exception) { }
            var d = new AdminBlocksConfig();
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
