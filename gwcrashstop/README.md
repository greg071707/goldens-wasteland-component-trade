# GwCrashStop (Torch plugin)

When the ship or rover you are **sitting in** crashes, it stops dead, together with everything attached to it
(rotors, hinges, pistons, wheels, docked ships). On for every player by default. Each player can turn it off for themselves.

Runs only on the server. Xbox and PC players need nothing extra.

## Players

| Command | What |
|---|---|
| `!crashstop` | Shows whether it is on or off for you |
| `!crashstop off` | Turn it off for yourself (saved, stays off after restarts) |
| `!crashstop on` | Turn it back on |

Who decides: the pilot (anyone in a seat that can fly the ship). If nobody is in a pilot seat, a passenger who has it on decides.

## What counts as a crash

- The grid loses 10 m/s or more of speed in one game tick (1/60 s). Thrusters and dampeners can't brake that hard, only hitting something can.
- Or: blocks take collision damage and the grid loses 3 m/s or more in that tick.
- Never below 5 m/s, so parking, docking and gentle bumps do nothing.

On a crash: speed and spin are set to zero and held there for 1.5 s, dampeners go on, thrust and gyro overrides are cleared,
and the player gets a chat message. Then the same grid can't be stopped again for 5 s, so you can back away.

## Admin (Admin rank, or the Torch console)

| Command | What |
|---|---|
| `!crashstop status` | On/off, how many players turned it off, stops since restart, cost per tick |
| `!crashstop server on` / `off` | Whole-server switch |
| `!crashstop set` | Lists settings. `!crashstop set SpeedDropTrigger 8` changes one live |
| `!crashstop reload` | Re-reads `GwCrashStop.json` |

## Settings (`Instance/GwCrashStop.json`, made on first start)

| Setting | Default | Meaning |
|---|---|---|
| `Enabled` | true | Whole-server switch |
| `SpeedDropTrigger` | 10 | m/s lost in one tick that counts as a crash |
| `UseCollisionDamage` | true | Also count collision damage plus a smaller drop |
| `DamageSpeedDrop` | 3 | m/s lost in one tick needed together with collision damage |
| `MinCrashSpeed` | 5 | Never trigger below this speed |
| `HoldSeconds` | 1.5 | How long the grid is held still |
| `CooldownSeconds` | 5 | Wait before the same grid can be stopped again |
| `TurnOnDampeners` | true | Switch dampeners on after a crash |
| `ClearThrustOverride` / `ClearGyroOverride` | true | Clear overrides so it doesn't fly off again |
| `TellPlayer` | true | Chat message on a crash |
| `MinBlocks` | 0 | Ignore grids with this many blocks or fewer |
| `LargeGrids` / `SmallGrids` | true | Which grid sizes it works on |

Players who turned it off are kept in `Instance/GwCrashStop-players.json`.

## Install

1. GitHub, Actions, "Build GwCrashStop plugin", newest run on branch `gwcrashstop`, Artifacts, `GwCrashStop`.
2. Put `GwCrashStop.zip` (as it is) in the Torch server's `Plugins` folder.
3. Restart. Check the Torch log for `GwCrashStop running`.

## Test in game

- Fly a small ship into a wall at 30+ m/s: it should stop dead and you get the chat message.
- `!crashstop off`, crash again: it should bounce/keep going like normal.
- Drive a rover fast over rough ground: it should NOT stop on bumps. If it does, raise `SpeedDropTrigger` (e.g. 15).
