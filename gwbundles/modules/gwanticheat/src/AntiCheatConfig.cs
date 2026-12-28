// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;

namespace GwAntiCheat
{
    // Instance/GwAntiCheat.json. Edit, then !anticheat reload.
    public class AntiCheatConfig
    {
        public bool Enabled = true;

        // Players at this rank or higher are never punished for flying or speed (they can still show in the
        // staff audit). None, Scripter, Moderator, SpaceMaster, Admin, Owner.
        public string ExemptRank = "Moderator";
        // Steam/Xbox ids that are never punished, whatever their rank.
        public List<ulong> ExemptSteamIds = new List<ulong>();
        // Your real staff. If this list has ids in it, any OTHER account with a rank above None gets reported
        // ("unknown staff account") when it joins or gets promoted. Leave empty to only report rank changes.
        public List<ulong> KnownStaffSteamIds = new List<ulong>();

        // How often to check every online player, in game ticks (60 = 1 second).
        public int CheckEveryTicks = 30;

        // 1. Jetpack. The jetpack is admin-only on this server (mod "Admin Jetpack only"), so a non-staff
        //    player with the jetpack on, or in the "Flying" state, is cheating.
        public bool CheckJetpack = true;
        // Action: Alert (report only), Stop (switch the jetpack off), Kill (switch it off, kill if still flying
        // after GraceSeconds), Kick (as Kill, then kick).
        public string JetpackAction = "Kill";
        public double GraceSeconds = 3;

        // 2. Hovering without a jetpack (noclip / fly hacks that fake the walking state). In gravity, not seated,
        //    not on a ladder, nothing under the feet within GroundCheckMeters, and not falling, for HoverSeconds.
        public bool CheckHover = true;
        public string HoverAction = "Alert";
        public double HoverSeconds = 4;
        public double GroundCheckMeters = 6;
        public double MinGravityG = 0.1;

        // 3. Speed and teleports (on foot only, never while seated or for a few seconds after leaving a seat).
        public bool CheckSpeed = true;
        public string SpeedAction = "Alert";
        // Fastest a character should go on foot (world max speed for characters is ~110 m/s falling with mods).
        public double MaxCharacterSpeed = 140;
        // A jump bigger than this between two checks, more than speed allows, counts as a teleport.
        public double TeleportMeters = 250;

        // 4. Staff tools audit: creative tools, invulnerable (god mode), untargetable, ignore safe zones,
        //    ignore PCU, show all players. Non-staff with any of these is cheating; staff use is just logged.
        public bool CheckAdminTools = true;
        // Switch these off again for non-staff (Alert only reports).
        public string AdminToolsAction = "Stop";
        // Also post when real staff switch these on (audit trail, catches a stolen staff account).
        public bool ReportStaffAdminTools = true;
        // Report rank changes (someone promoted while online).
        public bool ReportRankChanges = true;

        // Kick a player after this many punished violations in one session (0 = never kick automatically).
        public int KickAfterStrikes = 3;

        // Where reports go.
        public string WebhookUrl = "";
        public bool TellAdminsInChat = true;
        // Tell the cheater why they died / were kicked.
        public bool TellPlayer = true;
        // Seconds before the same player+check is reported again.
        public double ReportCooldownSeconds = 60;
    }
}
