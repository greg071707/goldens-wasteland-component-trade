# GwTracks: tank tracks for Golden's Wasteland (server plugin)

A Torch plugin. It runs only on the server, so it does nothing in single-player or anyone's own world, and players (Xbox or PC) install nothing.

It turns any wheeled vehicle into a "tank": the wheels stop steering, and turning pushes the left and right wheels against each other like real tracks. Standing still, a tank turns on the spot.

v0.1.0, untested in game. Everything marked GUESS needs checking on a test run.

## For players (works with a controller)

Sit in the tank's cockpit or seat first.

| Do this | What it does |
|---|---|
| `!tracks setup` | Makes this vehicle a tank (heavy mode) and sets every wheel at once |
| `!tracks heavy` / `fast` / `climb` | Changes mode |
| `!tracks turn 1`-`10` | How sharp it turns |
| `!tracks on` / `off` | Track turning on or off (off = normal wheel steering) |
| `!tracks info` | Shows the tank's settings |
| `!tracks remove` | Back to a normal vehicle |

Xbox players open chat and type with the on-screen keyboard. After that it's all on the toolbar, with no typing:

1. In the terminal, rename any small block on the tank (a timer block is cheap) to `[Tracks]`.
2. Rename another one to `[Tracks Mode]`.
3. Drag each block's "On/Off" action onto the cockpit toolbar.
4. While driving, the `[Tracks]` button turns track turning on and off. The `[Tracks Mode]` button cycles heavy, fast, climb. A message shows on screen each time.

A vehicle with a `[Tracks]` block sets itself up the first time its owner drives it, even without `!tracks setup`.

Driving: W/S or the stick forward and back drive normally. A/D or the stick left and right turn by pushing one side forward and the other back.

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

Only the vehicle's owner, or their faction (`FactionMayUse`), can set it up. Admins can set up any vehicle. Tanks with more than `MaxWheels` (60) wheels are refused, to protect server performance.

## Install (only when Greg says go)

1. Download the "GwTracks" artifact from the green "Build GwTracks plugin" run.
2. Upload `manifest.xml` and `GwTracks.dll` to `Plugins/GwTracks/`.
3. Restart. The log should say `GwTracks loaded.`

## First test checklist

1. Build a small 6-wheel rover, sit in it, and type `!tracks setup`. The wheels should lose steering, and the message should say 6 wheels.
2. Hold D while standing still. It should spin right on the spot. If it spins left, `!tracks admin swap`. If it just shudders or creeps forward, `!tracks admin flip` and try again (up to 3 tries).
3. Drive forward and steer: it should curve smoothly.
4. Let go of the stick: wheels should coast and brake like normal.
5. Get out mid-turn: the tank must stop turning.
6. Toolbar: test `[Tracks]` and `[Tracks Mode]` as above, from an Xbox if you can.
7. Speed limit: check the wheel terminal shows the mode's speed limit. If not, the "Speed Limit" property name is a GUESS that needs fixing.
8. `!tracks remove`: steering comes back.

## How it works

Every 6 game ticks the plugin reads each driver's stick from their seat. When there's a turn input, it sets each wheel's "propulsion override": the left wheels get forward plus turn, and the right wheels get forward minus turn. With no turn input it clears the overrides, so the game drives normally. It sends a change only when a value actually changes, to keep network traffic low. It uses only the game's own wheel settings, so nothing is needed on players' machines.

GUESS: a propulsion override counts "forward" from the driver's seat, the same way the game's own W key does. If that's wrong, `!tracks admin flip` fixes it without a new build.
