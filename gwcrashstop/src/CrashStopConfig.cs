// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;

namespace GwCrashStop
{
    // Instance/GwCrashStop.json. Edit, then !crashstop reload.
    public class CrashStopConfig
    {
        // Master switch for the whole server.
        public bool Enabled = true;

        // When a player disconnects (game crash, lost connection, or leaving) while sitting in a grid, that grid and
        // everything attached to it is stopped, like an admin pressing Stop in the entity list. Nothing else is changed:
        // no dampeners, overrides or other block settings are touched.
        // The stop is repeated for this many seconds, so late network updates or held thrust can't start it moving again.
        // 0 = stop once only (exactly like the entity list button).
        public double HoldSeconds = 3;

        // Don't stop a grid if another online player is still flying it (sitting in a seat that can control it).
        public bool SkipIfSomeoneElseFlying = true;

        // How often to check who is online and seated, in game ticks (60 = 1 second).
        public int CheckEveryTicks = 10;
    }

    // Instance/GwCrashStop-players.json: players who switched it off for themselves (default is ON for everyone).
    public class CrashStopPlayers
    {
        public List<ulong> OptedOut = new List<ulong>();
    }
}
