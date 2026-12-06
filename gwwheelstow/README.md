# GW Wheel Stow (Torch plugin) v0.1.0

Takes the wheels off parked vehicles that no player is near, so the one-block wheel grids
(about 815 of the server's ~1,280 grids) are not simulated or saved. The wheels go back on,
exactly as they were, when a player comes near.

## How it keeps vehicles safe

1. **Held in place first.** Before any wheel comes off, every grid of the vehicle that is not
   already a station is turned into a station, in place, with its speed set to zero. A station
   cannot fall, slide or sink, so the vehicle stays exactly where it was parked.
2. **Exact copy of each wheel.** Each wheel grid is copied in full (wheel type, size, colour, skin,
   owner, damage, ids) together with its position relative to its suspension, then removed.
   The suspension is left alone, with all its settings.
3. **Back on, then checked.** When a player comes near, each wheel is rebuilt at the same spot
   relative to its suspension (still a station, so nothing moves) and attached. A few ticks later
   the plugin checks every wheel really is attached. Only when all of them are does the vehicle
   turn back into a ship, so it sits on its wheels exactly as before.
4. **Never dropped.** If a wheel will not attach, the loose copy is removed again, the vehicle
   stays a station and the plugin tries again later (waiting longer each time). It never turns a
   vehicle back into a ship with a wheel missing.
5. **Survives restarts and crashes.** The list of stowed wheels is written into the world folder
   while the world saves (so it always matches the save, and world backups carry it), and into
   `Instance/GwWheelStow/` whenever it changes. At start-up anything that no longer matches the
   world is dropped (for example a wheel that is already back on after a rollback).
6. **Concealment.** A group hidden by the Concealment plugin is revealed through Concealment
   before it is touched (Concealment re-hides it on its next pass). Without that, Concealment would
   reveal the group by itself halfway through.

Vehicles are skipped when they move faster than 0.3 m/s, have `[NoStow]` in a grid name, are
projections, or join more than 60 grids. Bases with wheels (already stations) only lose the
wheels; nothing is converted.

## Commands (admin)

| Command | What it does |
|---|---|
| `!wheels status` | Wheels stowed, grids held in place, failures, settings |
| `!wheels list` | Up to 15 vehicles with stowed wheels |
| `!wheels stowhere [m]` | Test: stow vehicles within m metres of you (default 30), even though you are near. They stay off until `!wheels restorehere` |
| `!wheels restorehere [m]` | Put wheels back within m metres (default 200) |
| `!wheels restoreall` | Put every wheel back and turn auto stow off. Run before removing the plugin |
| `!wheels auto on\|off` | Turn automatic stowing on or off |

## Settings (`Instance/GwWheelStow/config.json`)

| Setting | Default | Meaning |
|---|---|---|
| `AutoStow` | **false** | Stow automatically. Off until tested with `!wheels stowhere` |
| `StowDistance` | 2500 | Wheels come off when no player is within this (keep below Concealment's 3000) |
| `StowDelaySeconds` | 20 | ...for this long |
| `RestoreDistance` | 2200 | Wheels go back on when a player is within this |
| `StowConcealed` | true | Also stow vehicles Concealment already hid |
| `StowOnStartup` | true | Stow every parked vehicle right after the world loads (with AutoStow on) |
| `MaxSpeed` | 0.3 | Faster vehicles are never stowed |
| `ExcludeNameTags` | `[NoStow]` | Grid names with these are skipped |
| `MaxGridsInGroup` | 60 | Bigger groups are skipped |

## Test plan

1. Park a test rover on flat ground and on a slope. `!wheels stowhere 30`. Wheels vanish, rover does
   not move. `!wheels status` shows the count.
2. `!wheels restorehere`. Wheels come back, same type and colour, rover drives normally.
3. Stow again, save, restart. The rover is still parked without wheels; walk up to it (or
   `!wheels restorehere`) and it gets them back.
4. Then `!wheels auto on`.

## Removing the plugin

`!wheels restoreall`, check `!wheels status` shows 0 stowed and 0 held, save the world, then
remove the plugin. Removing it with wheels stowed leaves those vehicles as wheel-less stations
(players can still convert them back and add wheels by hand).
