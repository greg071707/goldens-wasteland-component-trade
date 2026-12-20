using System.Collections.Generic;

namespace GwCrashStop
{
    // Instance/GwCrashStop.json. Edit, then !crashstop reload.
    public class CrashStopConfig
    {
        // Master switch for the whole server.
        public bool Enabled = true;

        // A crash = the grid you sit in loses at least this much speed (m/s) in one game tick (1/60 s).
        // Thrusters and dampeners can't brake that hard; only hitting something can. 10 m/s in one tick = ~60 g.
        public double SpeedDropTrigger = 10;

        // Also a crash: the grid takes collision damage (blocks deform) AND loses at least this much speed in one tick
        // AND was going at least MinCrashSpeed before. Catches slower crashes that still break blocks.
        public bool UseCollisionDamage = true;
        public double DamageSpeedDrop = 3;

        // Never trigger below this speed (m/s), so parking, docking and bumping into things gently never freeze you.
        public double MinCrashSpeed = 5;

        // After a crash the grid (and everything attached: rotors, pistons, wheels, connectors) is held still for this long.
        public double HoldSeconds = 1.5;
        // After a hold ends, the same grid can't be stopped again for this long, so you can back away from the wall.
        public double CooldownSeconds = 5;

        // What else to do on a crash.
        public bool TurnOnDampeners = true;
        public bool ClearThrustOverride = true;
        public bool ClearGyroOverride = true;

        // Tell the player when their grid was stopped.
        public bool TellPlayer = true;

        // Grids with this many blocks or fewer are ignored (0 = no limit). E.g. 1 = ignore single-block grids.
        public int MinBlocks = 0;
        // Ignore large-grid or small-grid ships.
        public bool LargeGrids = true;
        public bool SmallGrids = true;
    }

    // Instance/GwCrashStop-players.json: players who switched it off for themselves (default is ON for everyone).
    public class CrashStopPlayers
    {
        public List<ulong> OptedOut = new List<ulong>();
    }
}
