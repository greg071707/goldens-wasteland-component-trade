using System.Collections.Generic;

namespace GwOfflineProtection
{
    // Saved as Instance/GwOfflineProtection.json. Edit it, then run !protection reload.
    public class OpConfig
    {
        // true: only works out and logs who WOULD be protected. Nothing is made invulnerable
        // and no block is switched off. Use this to check the rule next to the old plugin first.
        public bool TestMode = true;

        // An owner (and, with FactionShares, every member of their faction) must be offline this long.
        public int OfflineMinutes = 10;

        // THE BASE RULE: a grid is only protected if it is a friendly station itself,
        // or is within this many metres of one. Ships, debris and combat grids left out in the
        // open get no protection.
        public double BaseRadiusMeters = 2000;

        // A static grid needs at least this many blocks to count as a base.
        // Stops "one armor block made static next to my warship" tricks.
        public int MinStationBlocks = 50;

        // Grids that belong to a faction stay unprotected while any faction member is online,
        // and a faction mate's station counts as a friendly base.
        public bool FactionShares = true;

        // A grid that was shot or ground in the last CombatMinutes does not get protection yet
        // (stops logging off in the middle of a fight). It gets it once nothing hit it for that long.
        public int CombatMinutes = 10;

        // How often grids are checked.
        public int ScanSeconds = 30;

        // While protected, these kinds of blocks are switched off (and kept off) so an
        // invulnerable base can't shoot back. Exactly those blocks come back on when an owner logs in.
        public bool OffWeapons = true;      // every turret and fixed gun, mod weapons included
        public bool OffAutomation = true;   // timers, programmable blocks, sensors, event controllers, AI blocks, custom turret controllers
        public bool OffShipTools = true;    // welders, grinders, drills
        public bool OffProduction = false;  // refineries, assemblers (survival kits are never touched)
        public bool OffProjectors = false;

        // Any other block types to switch off, by type id ("Searchlight") or type/subtype ("Decoy/LargeDecoyBlock").
        public List<string> ExtraOffTypes = new List<string> { "Searchlight" };

        // Tell a player at login which of their grids were outside base range (and so had no protection).
        public bool LoginReport = true;
    }
}
