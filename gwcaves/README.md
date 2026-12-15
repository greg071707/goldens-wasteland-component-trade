# GwCaves (Season 4)

Torch plugin. Carves cave systems into the GW Wasteland S4 planet by itself, so players get
underground places to build bases. Nobody has to carve anything by hand.

## What it makes (default settings)
- **14 cave systems**, spread over the land at least 4 km apart and never within 500 m of an existing base.
- Each system: **1-2 large chambers** (90-140 m across, 30-45 m floor to roof) and **3-5 small chambers**
  (28-48 m across, 10-16 m high), all with **flat floors** for building.
- **Tunnels** link every chamber in a system (plus one extra link for a loop). They are 12-16 m wide with a flat floor,
  so rovers and small ships fit, and they follow the terrain so the roof stays at least ~12 m thick.
- **2-3 entrances** per system: drivable ramps (about 17 degrees) from a chamber up to daylight.
- Everything stays **above sea level** (at least 25 m), so GwWater never makes anything float inside a cave.
- About 10-11 million m3 of rock removed in total. The same seed always gives the same caves.

## How it works
1. On the first start with the plugin, it plans the caves from the seed, saves the plan in `Instance/GwCavesState.json`,
   and writes `Instance/GwCaves.cells.json` (the 16 m cells the caves use).
2. It then carves them straight into the planet's voxels while the server starts (expect 1-3 minutes, once).
   If it takes longer than `MaxCarveSecondsPerStartup` it carries on at the next restart.
3. It asks Torch to save the world, and logs how big the planet's voxel changes are now (players download this on join).
4. Every later start it checks a few cave spots are still open. If many are solid (e.g. the server crashed before saving),
   it carves them again by itself.

Carving happens at startup on purpose: Space Engineers does not send ground changes to players who are already
connected. Players who join afterwards get the caves. Works for Xbox and PC players, nothing to install on their side.

## Works with GwVoxelRefill
GwVoxelRefill (v1.1.0 and newer) reads `GwCaves.cells.json` and never records, refills or ore-resets anything inside a
cave, so voxel regen can't fill the caves in. Use GwVoxelRefill v1.1.0 or newer together with this plugin.
Digging done by players inside a cave is also left alone (it is not refilled).

## Commands
| Command | Who | What |
|---|---|---|
| `!caves nearest` | everyone | Adds a GPS marker to the nearest cave entrance |
| `!caves status` | admin | Systems, chambers, entrances, carve progress |
| `!caves list` | admin | GPS markers for every entrance |
| `!caves recarve confirm` | admin | Carves everything again now (players near a cave must rejoin) |

## Settings (`Instance/GwCaves.json`)
Layout settings (seed, counts, sizes) only matter **before** the first carve. After that the saved plan is used.
To start over on a fresh world, delete `GwCavesState.json` and `GwCaves.cells.json` before starting it.
- `Planets` (["GWWastelandS4"]), `Seed` (4242), `CaveSystems` (14)
- `LargeChambersMin/Max` (1/2), `SmallChambersMin/Max` (3/5), radius and height ranges, `TunnelRadiusMin/Max` (6/8)
- `EntrancesMin/Max` (2/3), `EntranceSlope` (0.3)
- `SeaLevelMeters` (0, same as GwWater), `MinFloorAboveSea` (25), `MinLandAboveSea` (120), `RoofThickness` (20)
- `SystemSpacing` (4000), `KeepAwayFromGrids` (500)
- `MaxCarveSecondsPerStartup` (300), `VerifyOnStartup` (true), `PlayersCanFindCaves` (true)

Fewer/smaller caves = smaller download when players join. If the logged size is too big for Xbox join times,
lower `CaveSystems` on a fresh world.
