# GwOfflineProtection

Offline raid protection for Golden's Wasteland, with a base rule: **only grids at or near a friendly base are protected.**

## The rule
- When a grid's owners (and, by default, everyone in their faction) have been offline for 10 minutes, the grid becomes invulnerable, **but only if** it is
  - a friendly station itself (a static grid with 50+ blocks owned by the player or their faction), or
  - within **2 km** of such a station.
- Ships, combat grids and debris left anywhere else get **no protection**: they can be shot and ground like normal.
- Unowned debris and NPC grids are never protected.
- A grid that was hit in the last 10 minutes waits until 10 minutes pass with no hits before it gets protection (no logging off mid-fight).
- While protected, a grid is made indestructible and uneditable (like the old plugin) and every functional block is switched off except thrusters, power, tanks, gas generators, connectors, merge blocks, landing gear, rotors, suspensions, pistons, parachutes, medical rooms, survival kits, cockpits and cryo chambers (the old plugin's keep-on list), plus (Greg, Dec 6) weapons, searchlights, decoys, rotor/hinge heads, store/contract blocks, safe zones and doors. Blocks that were already off before protection are never switched on at login: only the ones the plugin switched off come back. Exactly the blocks it switched off come back on when an owner or faction mate logs in.
- Grids that the old plugin locked but that are no longer near a friendly base become destructible again on the first check.
- At login a player is told which of their grids were outside base range.

## Greg's answers (Dec 7) and anti-abuse
- Weapons stay on (bases may shoot). Turret controllers and defensive AI blocks are switched off and come back on at login (only if they were on). Thrusters, tanks, antennas, laser antennas and beacons stay on. Gyros go off.
- Ore detectors are switched off and stay off at login (players turn them on by hand).
- 10 minute wait after the last owner/faction member logs off.
- Groups are rotor/piston/hinge/suspension connections only: docking or locking landing gear onto a protected grid can't break its protection.
- A new station only counts as a base after 12 hours (`StationMinAgeHours`); bases that exist at install count at once.
- Ownership guard: if a block on a protected grid changes owner to someone outside the owners' faction (hacking computer), it's given back on the next check. Other plugins can call `GwOfflineProtection.OfflineProtectionPlugin.IsGridProtected(gridId)`.

## Drop-in replacement for the old OfflineProtection v1.2.0
Same commands (`!protection`, `!unprotected`, `!protect list`). At first start it takes over the old plugin's `Instance/OfflineProtection.state.txt` (last-seen times, 6,510 switched-off blocks and 927 locked grids as of Dec 6), so those blocks still come back on at login. The old file is not changed.

## Commands
- `!protection`: any player, lists their grids as SAFE or NOT PROTECTED with the distance to their nearest base.
- `!protection status`: admin, counts.
- `!protection reload`: admin, re-reads `Instance/GwOfflineProtection.json`.
- `!protection import`: admin, takes over the old plugin's state file now (normally automatic).
- `!unprotected`: anyone, lists who has a base that isn't protected right now.
- `!protect list`: admin, lists who is protected.
- `!protection restoreall`: admin, switches back on every block this plugin switched off (run before removing the plugin).

## Settings (`Instance/GwOfflineProtection.json`)
`TestMode` false (true = only logs), `OfflineMinutes` 10, `BaseRadiusMeters` 2000, `MinStationBlocks` 50, `FactionShares` true, `CombatMinutes` 10, `ScanSeconds` 30, `OffAllExceptKeepOn` true + `KeepOnTypes`, `ImportOldState` true, `LoginReport` true. With `OffAllExceptKeepOn` false, only the groups chosen by `OffWeapons`/`OffAutomation`/`OffShipTools`/`OffProduction`/`OffProjectors`/`ExtraOffTypes` are switched off.

## Swap (only on Greg's go)
Both plugins use the same commands, so don't run them side by side.
1. Stop the server.
2. Disable the old one: rename `Plugins/Offline Protection/manifest.xml` to `manifest-disabled` (DLL kept, easy to undo).
3. Upload `manifest.xml` + `GwOfflineProtection.dll` to `Plugins/GwOfflineProtection/`. Start.
4. Torch log should show "GwOfflineProtection loaded" and "old state imported ...". Then `!protection status`.
Undo: put the old manifest name back, rename ours to `manifest-disabled`, run `!protection restoreall` first if you want everything back on.

## Changes in 2.0.1 (overnight review, Dec 7)

- The protection check runs on the game thread every 30 s. It used to work out each block's on/off rule with string compares on every block of every protected grid, every check; it now works the rule out once per block type (cleared when the config is reloaded). Same results, much less work on big bases.
- Times each check: a warning in the Torch log when one takes over 50 ms (first 20 times), and `!protection status` shows how long the last one took.

## Changes in 2.0.2 (install fixes, Dec 7)
- Restart grace: players seen in the hour before a restart/crash get the full 10 minutes again from the start, so a restart no longer locks and switches off everyone's base while they reconnect.
- Logins are checked every 2 s: a player's grids unlock and switch back on within seconds of joining (the old plugin took 6-32 min).
- After taking over the old plugin's state, every player grid it left indestructible/uneditable that isn't protected is unlocked once.
- Online players' grids are never protected, so they can always be damaged, and owners can always build on their own grids.
