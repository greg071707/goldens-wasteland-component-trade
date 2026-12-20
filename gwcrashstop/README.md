# GwCrashStop (Torch plugin)

If your game crashes, your connection drops, or you leave the server while **sitting in a ship or rover**, that grid
stops dead, together with everything attached to it (rotors, hinges, pistons, wheels, docked ships). It is the same as an
admin pressing **Stop** in the entity list: speed and spin go to zero. Nothing else is changed (no dampeners, overrides
or block settings are touched).

On for every player by default. Each player can turn it off for themselves. Runs only on the server; Xbox and PC players need nothing extra.

## Players

| Command | What |
|---|---|
| `!crashstop` | Shows whether it is on or off for you |
| `!crashstop off` | Turn it off for yourself (saved, stays off after restarts) |
| `!crashstop on` | Turn it back on |

If someone else is still flying the same ship when you drop, it is not stopped.

## How it works

Every 10 ticks (1/6 s) the plugin notes which online players are seated and in which grid. When a seated player is gone
from the online list, their grid gets stopped, and the stop is repeated for 3 s (`HoldSeconds`) so late network updates
can't start it moving again. After that the ship behaves normally (gravity, its own dampeners, etc.).

Timing: when a game crashes, the server only finds out when the connection times out, which takes some seconds.
The stop happens at that moment, the same moment the player disappears from the player list.

## Admin (Admin rank, or the Torch console)

| Command | What |
|---|---|
| `!crashstop status` | On/off, how many players turned it off, stops since restart, the last one |
| `!crashstop server on` / `off` | Whole-server switch |
| `!crashstop set` | Lists settings. `!crashstop set HoldSeconds 0` changes one live |
| `!crashstop reload` | Re-reads `GwCrashStop.json` |

## Settings (`Instance/GwCrashStop.json`, made on first start)

| Setting | Default | Meaning |
|---|---|---|
| `Enabled` | true | Whole-server switch |
| `HoldSeconds` | 3 | Keep the grid stopped this long. 0 = stop once only, exactly like the entity list button |
| `SkipIfSomeoneElseFlying` | true | Don't stop it if another online player is still piloting it |
| `CheckEveryTicks` | 10 | How often it checks who is seated (60 = once a second) |

Players who turned it off are kept in `Instance/GwCrashStop-players.json`. The Torch log has a line for every stop.

## Install

1. GitHub, Actions, "Build GwCrashStop plugin", newest run on branch `gwcrashstop`, Artifacts, `GwCrashStop`.
2. Put `GwCrashStop.zip` (as it is) in the Torch server's `Plugins` folder (replace the old one).
3. Restart. Check the Torch log for `GwCrashStop running`.

## Test in game

- Fly a ship, then close the game with Alt+F4 (or pull the network): an admin should see the ship stop once the server drops you.
- `!crashstop off`, do it again: the ship should keep going.
