# GwWater (Torch plugin)

A simple ocean for Golden's Wasteland Season 4 ("GW Wasteland S4" planet, subtype `GWWastelandS4`).

- Ships, rovers, debris, players and dropped items that go below sea level float back up.
- Ships move with their normal thrusters. No new blocks, no propellers.
- Water drag slows everything down in the water, so a ship comes to a stop when the thrusters stop.
- Runs only on the server. Xbox and PC players need nothing extra, because the server is in charge of
  ship and player physics in Space Engineers multiplayer.

Sea level is the planet's coastline: 0 m on the GW Wasteland S4 height maps, which is the planet's
base radius. The ocean floor is about 880 to 1000 m below it.

## Install

1. Download the `GwWater` artifact from the latest "Build GwWater plugin" run on the `gwwater` branch.
2. Upload `GwWater.zip` (as it is, not unzipped) to the Torch server's `Plugins` folder.
3. Restart. The first start writes `Instance/GwWater.json`.

## Commands

| Command | Who | What |
|---|---|---|
| `!water here` | everyone | How high above (or deep under) sea level you are |
| `!water status` | admin | On/off, what is floating, cost per tick |
| `!water sealevel <m>` | admin | Moves sea level (0 = coastline) |
| `!water set <name> <value>` | admin | Changes a setting live, e.g. `!water set Buoyancy 2.5`. `!water set` alone lists them |
| `!water on` / `!water off` | admin | Switches the water on or off |
| `!water reload` | admin | Re-reads `GwWater.json` after editing it |

## Settings (`GwWater.json`)

| Setting | Default | Meaning |
|---|---|---|
| `Planets` | `["GWWastelandS4"]` | Planets that have the ocean. Empty = every planet |
| `SeaLevelMeters` | 0 | Sea level above the planet's base radius |
| `Buoyancy` | 2.0 | Lift at full depth, times the grid's weight. 2 = floats half under water |
| `SelfRighting` | 0.5 | Share of the lift spread over the grid's corners, which keeps boats upright |
| `LinearDrag` | 0.6 | Share of speed lost per second at full depth |
| `QuadraticDrag` | 0.02 | Extra drag per m/s. Ordinary boats top out around 15 to 20 m/s |
| `VerticalDrag` | 0.8 | Extra damping on bobbing up and down |
| `AngularDrag` | 1.5 | Share of spin lost per second |
| `MinGridHeight` | 2.5 | Smallest height used for flat rafts, so they don't bounce |
| `MaxFloatingMassKg` | 0 | Grids heavier than this sink. 0 = everything floats |
| `FloatPlayers` | true | Players float up and feel water drag |
| `PlayerBuoyancy` | 1.3 | Player lift, times their weight. Just above 1 = slow rise |
| `PlayerDrag` | 1.5 | Water drag on players |
| `TopUpHydrogenInWater` | false | Keep jetpack hydrogen full while in water |
| `FloatItems` | true | Dropped items and ore float |
| `ScanIntervalTicks` | 60 | How often it looks for new things near the sea (60 = once a second) |

## How it works (cost)

Once a second the plugin lists moving grids and items within 150 m of the sea surface. Each tick it
works out how deep each one sits from the 8 corners of its bounding box, pushes it up in proportion
(spread over the corners, so a tilted boat rights itself), and applies drag. That is a few dozen
multiplications per grid, so even hundreds of boats cost a fraction of a millisecond.
`!water status` shows the real cost.

Static grids (stations) are never moved.

## Things to test in game

- Pilot a boat: it should float and slow to a stop. Server physics corrects the pilot's own
  screen, so a slight wobble for the pilot is possible; other players see it smoothly.
- Swim: a player in the water should drift up to the surface, with or without the jetpack.
- Run `!water here` on a beach to check that 0 m matches the coastline.

## The visible sea (planet mod 0.9)

The water players see is part of the planet mod (GW Wasteland S4 0.9): a planet "cloud layer" at
sea level, drawn with the game's own sky-sphere model and a murky sea texture. It is data only, so
Xbox loads it.

That sphere is made of about 4000 flat triangles, so the visible water sits up to ~150 m below a
perfect sphere in the middle of each triangle (about 80 m on average on the 120 km planet). The plugin
reads the same model (`Content/Models/Environment/Sky/CloudSphere.mwm` on the server) and floats things
on exactly those triangles, so boats always sit on the water you see. The catch: in many places the sea
starts at the edge of the shallow shelf instead of the 0 m coastline, leaving a strip of mudflat. The
water is never above 0 m (at most +8 m), so no land or coastal base is flooded.

`SeaLevelMeters` must match the layer's `RelativeAltitude` in the planet mod
(`RelativeAltitude = -1 + SeaLevelMeters / 700` on the 120 km planet). Leave both at their defaults
unless you change them together.
