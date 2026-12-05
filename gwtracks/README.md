# GwTracks: tank tracks for Golden's Wasteland (server plugin)

A Torch plugin. It runs only on the server, so it does nothing in single-player or anyone's own world, and players (Xbox or PC) install nothing.

No setup needed. Any vehicle with at least 2 wheels on each side that have **Steering turned off** (the normal checkbox in each wheel's terminal) drives like a tank by itself. The normal left/right input (A/D or the controller's left stick) turns it by pushing one side forward and the other back, like real tracks. Standing still, it turns on the spot. Forward and back work as usual.

v0.2.1, untested in game. Everything marked GUESS needs checking on a test run.

## What counts as what

| Vehicle | Wheels | How it drives |
|---|---|---|
| Normal car | Any steering wheels, and fewer than 2 fixed wheels per side (for example 2 fixed rear wheels) | Untouched, exactly like now |
| Tank | 2+ fixed wheels on each side, none steering | Left/right pushes the sides against each other. Spins on the spot when standing still |
| Half-track | Steering front wheels plus 2+ fixed wheels on each side | Front wheels steer as normal, and the fixed "track" wheels push at half strength to help it round. It turns tighter than a car but can't spin on the spot as cleanly as a full tank (GUESS) |

Wheels near the middle line (under the centre) count for neither side and are never pushed.

## Optional extras for players (sit in the vehicle first)

| Do this | What it does |
|---|---|
| `!tracks setup` | Turns Steering off on all wheels (makes a car a tank) and applies heavy mode |
| `!tracks heavy` / `fast` / `climb` | Sets every wheel's grip, power, stiffness and speed limit at once. Steering is left as it is |
| `!tracks turn 1`-`10` | How sharp it turns |
| `!tracks off` / `on` | Stop or restart tank turning for this vehicle |
| `!tracks info` | Says whether it's a tank, a half-track or a normal vehicle, and why |
| `!tracks remove` | Forget its mode and turn settings |

Toolbar (no typing): a block on the vehicle named `[Tracks]` works as an on/off switch for tank turning, and a block named `[Tracks Mode]` cycles heavy, fast and climb each time it's toggled. Put their On/Off actions on the toolbar. A message shows on screen each time.

## Modes (server defaults, all GUESSES, changeable in `Instance/GwTracks.json`)

| Mode | Grip | Power | Stiffness | Speed limit | Turn |
|---|---|---|---|---|---|
| heavy | 100% | 100% | 40% | 50 km/h | 0.8 |
| fast | 70% | 100% | 25% | 100 km/h | 0.6 |
| climb | 100% | 100% | 60% | 30 km/h | 1.0 |

Admins can add more modes (for example "mud") in the JSON and run `!tracks admin reload`.

## Admin

- `!tracks admin reload`: re-read `GwTracks.json`.
- `!tracks admin list`: tanks the plugin knows, and how many are turning right now.
- `!tracks admin flip`: if a test shows one side spinning the wrong way, this cycles a fix (relative, invertright, invertleft). Put the one that works in `GwTracks.json` as `OverrideMode`.
- `!tracks admin swap`: if A turns right and D turns left, this swaps them (`SwapTurn` in the JSON).

`AutoDetect` (on by default) can be switched off in the JSON so only vehicles set up with `!tracks setup` drive like tanks. `MinTrackWheelsPerSide` (2) and `HalfTrackTurnFactor` (0.5) tune the detection and half-track turning. Only the vehicle's owner, or their faction (`FactionMayUse`), can change its mode. Admins can set up any vehicle. Tanks with more than `MaxWheels` (60) wheels are refused, to protect server performance.

## Install (only when Greg says go)

1. Download the "GwTracks" artifact from the green "Build GwTracks plugin" run.
2. Upload `manifest.xml` and `GwTracks.dll` to `Plugins/GwTracks/`.
3. Restart. The log should say `GwTracks loaded.` and, about 2 seconds after the world loads, `GwTracks: cleared N leftover wheel overrides` (N is normally 0).

To uninstall: delete `Plugins/GwTracks/` and restart. The plugin clears its wheel pushes when the server shuts down, so nothing is left behind. Vehicles keep their Steering settings, so players with all-fixed wheels will need to turn Steering back on.

## First test checklist

1. Build a 6-wheel rover, turn Steering off on all 6 wheels, and sit in it. `!tracks info` should say "tank".
2. Hold D while standing still. It should spin right on the spot. If it spins left, `!tracks admin swap`. If it just shudders or creeps forward, `!tracks admin flip` and try again (up to 3 tries).
3. Drive forward and steer: it should curve smoothly.
4. Let go of the stick: wheels should coast and brake like normal.
5. Get out mid-turn: the tank must stop turning.
6. Toolbar: test `[Tracks]` and `[Tracks Mode]` as above, from an Xbox if you can.
7. Speed limit: check the wheel terminal shows the mode's speed limit. If not, the "Speed Limit" property name is a GUESS that needs fixing.
8. Half-track: turn Steering back on for the 2 front wheels. `!tracks info` should say "half-track", and it should turn tighter than before.
9. A normal car with 2 fixed rear wheels must drive exactly as before.

## How it works

Every 6 game ticks the plugin reads each driver's stick from their seat. When there's a turn input, it sets each wheel's "propulsion override": the left wheels get forward plus turn, and the right wheels get forward minus turn. With no turn input it clears the overrides, so the game drives normally. It sends a change only when a value actually changes, to keep network traffic low. It uses only the game's own wheel settings, so nothing is needed on players' machines.

GUESS: a propulsion override counts "forward" from the driver's seat, the same way the game's own W key does. If that's wrong, `!tracks admin flip` fixes it without a new build.
