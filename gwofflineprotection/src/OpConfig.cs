// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;

namespace GwOfflineProtection
{
    // Saved as Instance/GwOfflineProtection.json. Edit it, then run !protection reload.
    public class OpConfig
    {
        // true: only works out and logs who WOULD be protected. Nothing is made invulnerable
        // and no block is switched off. Use this to check the rule next to the old plugin first.
        public bool TestMode = false;

        // An owner (and, with FactionShares, every member of their faction) must be offline this long.
        public int OfflineMinutes = 10;

        // After a restart or crash, players seen within this many minutes before the start get the full
        // OfflineMinutes again from the start (so restarts don't lock everyone's base while they reconnect).
        public int RestartGraceMinutes = 60;

        // THE BASE RULE: a grid is only protected if it is a friendly station itself,
        // or is within this many metres of one. Ships, debris and combat grids left out in the
        // open get no protection.
        public double BaseRadiusMeters = 2000;

        // A static grid needs at least this many blocks to count as a base.
        // Stops "one armor block made static next to my warship" tricks.
        public int MinStationBlocks = 50;

        // A NEW station only counts as a base after it has existed this long (stops dropping a quick
        // 50-block "base" next to a fight or an enemy to make ships invulnerable). Bases that exist when
        // the plugin is first installed count straight away.
        public double StationMinAgeHours = 12;

        // Grids that belong to a faction stay unprotected while any faction member is online,
        // and a faction mate's station counts as a friendly base.
        public bool FactionShares = true;

        // A grid that was shot or ground in the last CombatMinutes does not get protection yet
        // (stops logging off in the middle of a fight). It gets it once nothing hit it for that long.
        public int CombatMinutes = 10;

        // How often grids are checked.
        public int ScanSeconds = 30;

        // Same as the old OfflineProtection plugin: while protected, switch off EVERY functional block
        // except the types below (matched as part of the block type, e.g. "Thrust" covers all thrusters).
        // Set false to switch off only the groups chosen with the Off... settings below.
        public bool OffAllExceptKeepOn = true;
        public List<string> KeepOnTypes = new List<string>
        {
            "Thrust", "Battery", "Reactor", "HydrogenEngine", "SolarPanel", "WindTurbine", "GasTank", "OxygenTank",
            "GasGenerator", "OxygenGenerator", "ShipConnector", "MergeBlock", "LandingGear", "MotorStator",
            "MotorAdvancedStator", "MotorSuspension", "PistonBase", "ExtendedPistonBase", "Parachute",
            "MedicalRoom", "SurvivalKit", "Cockpit", "CryoChamber", "RadioAntenna", "LaserAntenna", "Beacon",
            // added for Greg 2026-12-06: mechanical parts and store blocks are left alone too
            "MotorRotor", "MotorAdvancedRotor", "StoreBlock", "ContractBlock", "VendingMachine",
            // shared log-off block list v2: decoys count as defence; safe zones, doors and defensive AI stay as they are
            "Decoy", "SafeZone", "Door"
        };

        // Greg 2026-12-06: weapons (turrets, fixed guns, custom turret controllers, searchlights) are left as they are.
        // Turret controllers are NOT covered by this: they are switched off and come back on at login.
        public bool KeepWeaponsOn = true;

        // Switched off while protected and NOT switched back on at login (players turn them on by hand).
        public List<string> OffNoRestoreTypes = new List<string> { "OreDetector" };

        // Take over the old plugin's Instance/OfflineProtection.state.txt at the first start with TestMode false,
        // so the blocks it switched off come back on at login and its locked grids are freed or kept by the new rule.
        public bool ImportOldState = true;

        // Used only when OffAllExceptKeepOn is false: these kinds of blocks are switched off (and kept off) so an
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
