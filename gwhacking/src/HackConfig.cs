// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;

namespace GwHacking
{
    // Saved as Instance/GwHacking.json. Edit it, then run !hack reload.
    public class HackConfig
    {
        public bool Enabled = true;

        // Mod.io id of "Hacking Computer v3" in the world's mod list. Its own script is not loaded on the
        // server (this plugin does the hacking instead), but its blocks, models and the PC players' lights/info stay.
        public string HackingModId = "2955368";

        // Block subtypes from that mod.
        public List<string> HackerSubtypes = new List<string> { "LargeHackingBlock", "SmallHackingBlock" };
        public List<string> FirewallSubtypes = new List<string> { "LargeFirewallBlock", "SmallFirewallBlock" };

        // One hack attempt every AttemptSeconds per working hacking computer (the mod did one about every 1.7 s).
        public double AttemptSeconds = 2.0;

        // New hacking computers are found when they are placed or their grid appears. This full scan of every block on
        // the server is only a safety net (it was every 15 s in 0.1.0).
        public int FullScanSeconds = 300;

        // Chance of one attempt = 1 in (Computer components in the target block x ChanceMultiplier),
        // never easier than 1 in MinChance. Blocks on a subgrid (rotor/piston/landing-gear-attached grid) are
        // SubgridMultiplier times harder. Same rule as the mod, with the divide-by-zero and doubling bugs fixed.
        public double ChanceMultiplier = 1.0;
        public int MinChance = 2;
        public int SubgridMultiplier = 2;

        // The mod could never hack a block with no Computer components in it (doors, plain conveyors...).
        // Kept that way; set true to allow them at 1 in MinChance.
        public bool HackBlocksWithoutComputers = false;

        // After this many failed tries on one block it picks another (a working firewall is never skipped).
        public int AttemptsBeforeSwitch = 10;

        // Only this many hacking computers work at once on one connected group of grids.
        // Stops "weld 20 hacking computers onto their base" from being 20x faster.
        public int MaxActivePerGroup = 1;

        // The hacking computer's owner must be online. Stops leaving hacking computers to work while you're away.
        public bool RequireHackerOnline = true;

        // Never hack a grid that offline protection has made invulnerable (old plugin or GwOfflineProtection).
        public bool RespectOfflineProtection = true;

        // Each hack counts as an attack on the target grid (a tiny hit, about once a minute), so the defender
        // can't log off in the middle of a hack to get offline protection.
        public bool CountAsCombat = true;
        public int CombatTagSeconds = 60;

        // Block types that can never be hacked (matched as part of the block type id).
        public List<string> NeverHackTypes = new List<string> { "StoreBlock", "ContractBlock", "VendingMachine", "SafeZoneBlock" };

        // Chat warnings (Xbox players see these too).
        public bool WarnDefenders = true;          // online owners of the target grid
        public int WarnDefenderEverySeconds = 120;
        public bool TellHacker = true;             // the hacking computer's owner, on each block taken
    }
}
