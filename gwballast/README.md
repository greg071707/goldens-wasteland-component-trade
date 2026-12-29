# GW Ballast Tank (submarines) 1.4

**1.4** (country looks need GwWater 1.7.1): the tanks have their own models, and there are 24 new tanks that look like those of
German, American, British, Soviet, Japanese and Dutch submarines. They lift exactly as much as the plain tank of the same size.
An older GwWater does not know the new ids: those tanks then give no lift. See `MODELS.md`.

With GwWater 1.8 a **timer block** sets the tanks through its name. When it goes off, all Ballast Tanks of its ship that its
owner may use get the new slider value (a ship docked to it does not):

| In the timer's name | Slider |
|---|---|
| `[Ballast 150]` | that number, 0 to 200 |
| `[Ballast +20]`, `[Ballast -20]` | that much more or less |
| `[Blow]`, `[Float]`, `[Hold]`, `[Dive]` | 0, 100, 150, 200 |

The slider's own +/- toolbar actions still work with timers, buttons and cockpits. `!water cob` in chat shows markers at the
center of buoyancy and the center of gravity of your ship.

**1.3** (for GwWater 1.6):

* **Real waves.** `Data/GW_Waves.sbc` and the models `Models/GW/GW_Wave*.mwm` are the moving water that the GwWater
  plugin puts around players (three sizes: calm, normal, storm). Nobody can build these blocks. Without the plugin
  they never appear. Their pictures are too big for git: `gwwater-pc/waves/build.py <mod folder> storm 2048` makes
  them right before packing.
* **17 ship propeller designs** in 5 sizes for both grids (170 blocks), made in `shipprops/` on the branch
  `ship-props-mod`. `shipprops/mod-src/make_mod.py --into <this mod folder>` puts them here; change them there, not
  here. The plain Propeller stays as it was.

**1.2**: stronger propellers (large 1,200 kN, small 180 kN, same power), for GwWater 1.4.

**1.1** adds the **3x3x3 Ballast Tank** (large and small grid, 64 times the lift of a 1x1x1 tank) and the electric
**Propeller** (large and small grid, a copy of the small atmospheric thruster with 1.85 times the force and the vanilla atmosphere curve,
so it does nothing in space), the only thruster that works under water with GwWater 1.3. With GwWater 1.3
Ballast Tanks are the only blocks that make a ship float. They are written to `mod/Data/GW_WaterBlocks_Generated.sbc` by
`python -I tools/make_water_blocks.py <Space Engineers Content folder> mod/Data/GW_WaterBlocks_Generated.sbc`
(the CI test runs it against the dedicated server's Content); run it before `make_ballast_mod.py` packs the upload.

`mod/COPYRIGHT.txt` says who owns the mod: it is `LICENSE.txt` without the lines that are only about this repository. The
packing tool stops without it, and the planet mod gets the same file.

A data-only block mod (works on Xbox, PlayStation and PC) that adds a **Ballast Tank** in large and small grid
sizes. It works like the vanilla Space Ball: no power needed, a **Virtual Mass** slider in the
terminal and +/- toolbar actions. The GwWater water (the Torch plugin on the server, or the PC water planet's
mod script) reads that slider and changes how much the grid floats.

Without GwWater the block does nothing useful (it is just a Space Ball with a different name).

## The slider (0 to 200, shown in kg by the game)

| Slider | Meaning | Lift (times the grid's weight) |
|---|---|---|
| 0 | BLOW TANKS: rises fast, rides high | 3.0 |
| 1 to 99 | RISE: extra lift | 3.0 down to 2.0 |
| **100** (default) | NORMAL: floats like any boat, half under water | 2.0 |
| 101 to 139 | LESS LIFT: sits lower and lower | 2.0 down to 1.0 |
| **140 to 160** | HOLD DEPTH: neutral; the tanks trim themselves (up to 15% of the weight) so the sub neither rises nor sinks | 1.0 |
| 161 to 199 | DIVE: sinks, faster the higher | 1.0 down to 0 |
| 200 | DIVE (full): no lift at all | 0 |
| tank switched off | keeps its air: floats like a normal boat (if the tanks can lift the ship) | 2.0 |
| tank wrecked | floods: gives no lift at all (shoot a sub's tanks to sink it) | 0 from that tank |

The lift changes smoothly (0.5 x weight per second), like water being pumped. Several tanks on one ship (or
on grids joined by rotors, pistons or connectors) are averaged by size.

**Lift (GwWater 1.3).** Ballast Tanks are the only blocks that make a ship float, and each tank lifts a fixed
weight when it is under water: Ballast Tank 1x1x1 large 40 t, **3x3x3 large 2,560 t**, 1x1x1 small 1 t,
**3x3x3 small 64 t**. A 3x3x3 tank fills 27 times the space of a 1x1x1 but lifts 64 times as much, so one big
tank beats many small ones. The slider never gives more than the tanks hold: a ship heavier than its tanks sinks
(the readout says "TOO HEAVY, add tanks"), and holding depth needs tanks that can carry the whole ship. A tank
near the surface only gives the part of its lift that is under water. The tonnes are server settings
(`BallastLift`).

**Propellers.** Under water GwWater 1.3 switches off every other thruster, so boats and subs need the
**Propeller** (large: 1,200 kN for 2.4 MW, small: 180 kN for 0.6 MW, a copy of the small atmospheric thruster
that runs on power). Near the sea it only runs in the water; away from the sea it is an ordinary atmospheric thruster
and in space it does nothing.

**Readout.** While seated in a grid with tanks in the water, players get a small "Submarine" panel (the game's
quest log, top right): depth and sea floor below, slider meaning, lift, rising or sinking, tanks and % control.
`!water hud off` (plugin) or `/water hud off` (PC planet) hides it for that player.

The game itself also pulls each working Space Ball down with its "virtual mass" as if it were weight
(that is how Space Balls react to gravity). In the water GwWater cancels that pull, so the slider means the
same on a 2 t mini sub and on a 2,000 t one.

## Files

- `mod/Data/GW_BallastTank.sbc`: the two blocks, a block variant group and the "GW Submarine" G-menu category.
- `mod/Data/GW_BallastTank_Countries.sbc`, `mod/Models/GW_Ballast_*.mwm`, `mod/Textures/GUI/Icons/GW_BallastTank*.dds`: the looks (generated, see `MODELS.md`).
- `mod/thumb.jpg`, `mod/metadata.mod`: written by `tools/make_ballast_mod.py`.
- `mod/Data/GW_Propeller_*.sbc`, `mod/Models/GW_Propeller_*.mwm`, `mod/Textures/GUI/Icons/GW_Propeller*.dds`: the ship
  propellers (generated, see above).
- `mod/Data/GW_Waves.sbc`, `mod/Models/GW/`: the waves (generated by `gwwater-pc/waves`).
- `tools/make_ballast_mod.py <gwballast> <out> <version> <icons>`: draws the thumbnail and mod.io logo and builds
  `GW-Ballast-Tank-<version>-modio-upload.zip` (mod files at the zip root).

Components: large 70 steel plates, 20 construction, 20 small tubes, 8 motors, 6 computers (small: 8/4/4/2/2).
PCU 25. Not airtight.

## Tested

The GitHub workflow `test-gwwater-sub.yml` runs a real Space Engineers dedicated server with this mod, the
GW Wasteland S4 planet and GwWater, spawns submarines with a tank at different settings and checks that they
hold depth, dive, surface and ride high as the table says (both with the plugin and with the PC script).
