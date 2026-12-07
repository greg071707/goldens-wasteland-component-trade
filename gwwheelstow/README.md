# GW Wheel Stow (Torch plugin) v0.2.1

Takes the wheels off parked vehicles that no player is near, so the one-block wheel grids
(about 815 of the server's ~1,280 grids) are not simulated or saved. The wheels go back on,
exactly as they were, when a player comes near.

## How it keeps vehicles safe

1. **Held in place first.** Before any wheel comes off, every grid of the vehicle that is not
   already a station is turned into a station, in place. A station cannot fall, slide or sink, so
   the vehicle stays exactly where it was parked. Only vehicles that are completely still are
   touched, and never one resting on another grid that can move.
2. **Exact copy of each wheel.** Each wheel grid is copied in full (wheel type, size, colour, skin,
   owner, damage, ids) together with its position relative to its suspension, then removed.
   The suspension is left alone, with all its settings.
3. **A few at a time, nearest first.** When a player comes near, wheels go back on at most 2 per
   game tick and 15 in any one second (a sliding one-second window, so there is no burst), nearest
   vehicle first, and at most one vehicle turns back into a ship every 6 ticks. No more than 40
   vehicles are in progress at once. A crowd of parked vehicles comes back over a few seconds instead
   of in one tick. Taking wheels off is limited the same way (one vehicle per tick, 60 wheels per second).
4. **Back on, then checked.** Each wheel is rebuilt at the same spot relative to its suspension
   (the vehicle is still a station, so nothing moves) and attached. Half a second later the plugin
   checks every wheel really is attached, physically linked and in the right place, and that the
   ground under the wheels is there again (the planet only builds its collision around moving
   things, so the plugin builds it under the wheels first). Only then does the vehicle turn back
   into a ship, sitting on its wheels exactly as before.
5. **Never dropped.** If a wheel will not attach, or something was built where a wheel goes, the
   vehicle stays a station and the plugin tries again later; `!wheels problems` says why. It never
   turns a vehicle back into a ship with a wheel missing. If something else turns a held vehicle
   back into a ship (an admin command, another plugin), its wheels go on straight away.
6. **Watched after release.** For 10 s after a vehicle gets its wheels back, a vehicle nobody is
   driving that moves faster than 20 m/s is stopped and its GPS is written to the log.
7. **Survives restarts and crashes.** The list of stowed wheels is written into the world save
   itself while the world saves, so a save and its list always match and every backup carries its
   own list. It is never sent to players who join. Copies also go to the world folder and to
   `Instance/GwWheelStow/` (used only if the save has no list). At start-up anything that no
   longer matches the world is dropped, for example a wheel that is already back on after a rollback.
8. **Concealment.** Vehicles hidden by the Concealment plugin are never touched, and the plugin
   keeps its own distances inside Concealment's, so a vehicle is stowed and restored while it is
   still shown.
9. **Cut and paste, hangars.** A vehicle that disappears with wheels stowed is remembered for 7
   days. If it comes back with the same name (paste, hangar), its wheels are found again and go back on.

Skipped: vehicles not owned by a real player, grid names with `[NoStow]`, projections, groups of
more than 40 grids or more than 15,000 blocks to hold. Bases with wheels (already stations) only
lose the wheels; nothing is converted.

## Commands (admin)

| Command | What it does |
|---|---|
| `!wheels status` | Wheels stowed, grids held, vehicles being put back, rate limits, settings |
| `!wheels list` | Up to 15 vehicles with stowed wheels |
| `!wheels problems` | Stowed wheels that could not go back on yet, and why |
| `!wheels stowhere [m]` | Test: stow vehicles within m metres of you (default 30), even though you are near. They stay off until `!wheels restorehere` |
| `!wheels restorehere [m]` | Put wheels back within m metres (default 200), a few at a time |
| `!wheels restoreall` | Turn auto stow off and put every wheel back |
| `!wheels auto on\|off` | Automatic stowing on or off. Off puts every stowed wheel back |

## Settings (`Instance/GwWheelStow/config.json`, edit while the server is off)

| Setting | Default | Meaning |
|---|---|---|
| `AutoStow` | **false** | Stow automatically. Off until tested with `!wheels stowhere` |
| `StowDistance` | 2500 | Wheels come off when no player is within this (kept inside Concealment's distance) |
| `StowDelaySeconds` | 30 | ...for this long, and the vehicle is still |
| `RestoreDistance` | 2200 | Wheels go back on when a player is within this |
| `StowOnStartup` | true | Stow parked vehicles right after the world loads (only with AutoStow) |
| `PlayerOwnedOnly` | true | Only vehicles owned by a real player |
| `ExcludeNameTags` | `[NoStow]` | Grid names with these are skipped |
| `MaxGridsInGroup` / `MaxBlocksToHold` | 40 / 15000 | Bigger vehicles are skipped |
| `MaxWheelsPerTick` / `MaxWheelsPerSecond` | 2 / 15 | Rate limits for putting wheels back |
| `TicksBetweenVehicles` | 6 | At most one vehicle turns back into a ship per this many ticks |
| `MaxStowWheelsPerSecond` | 60 | Rate limit for taking wheels off |
| `GroundWaitSeconds` | 20 | How long to wait for the ground under the wheels before trying again later |
| `OrphanDays` | 7 | How long wheels of a vanished vehicle are kept |
| `FollowFlagsMinutes` | 60 | After a wheel goes back on, its "can be damaged / edited" flags follow the vehicle's this long (offline protection) |
| `Enabled` | true | Master switch. Only set false after `!wheels auto off` has put every wheel back |

## For other plugins

`GwWheelStow.WheelStowPlugin.IsHeld(long gridId)` is true while a grid is held as a station by this
plugin (offline protection should not count it as a base). `IsStowed(long suspensionId)` is true
while that suspension's wheel is stowed. Game thread only. Look them up by reflection so your plugin
works with or without this one.

## Test plan on the live server

1. Park a test rover on flat ground and one on a slope. `!wheels stowhere 30`. Wheels vanish, the
   rovers do not move. `!wheels status` shows the count.
2. `!wheels restorehere`. Wheels come back, same type and colour, rovers drive normally.
3. Stow again, save, restart. The rovers are still parked without wheels; walk up to them (or
   `!wheels restorehere`) and they get them back.
4. Then `!wheels auto on`.

## Removing the plugin

`!wheels auto off` (or `!wheels restoreall`), wait until `!wheels status` shows 0 stowed and 0 held,
save the world, then remove the plugin. Removing it with wheels stowed leaves those vehicles as
wheel-less stations (players can still convert them back and add wheels by hand).
