# GW Ship Propellers v0.3

Space Engineers block mod for Golden's Wasteland, data only (no scripts), so it works on Xbox and PC and on crossplay
servers. 17 marine propeller designs, each in 5 cube sizes (1x1x1, 2x2x2, 3x3x3, 5x5x5, 7x7x7) for large grid and for
small grid: **170 blocks**.

**From version 1.3 on, the GW Ballast Tank mod contains all of these blocks.** The server loads that mod anyway, so
players on Xbox and PC get the propellers with it. Don't load this mod and Ballast Tank 1.3 in the same world: both
have the same block ids. This folder stays the place where the propellers are made (`make_mod.py --into <mod folder>`
puts them into another mod).

* **Electric ship propellers.** They need power and only push inside a planet's atmosphere (never in space). On
  Golden's Wasteland the GwWater plugin switches every `GW_Propeller_*` block off while it is out of water.
* **Same thrust for the same size.** Thrust, power, cost and PCU depend only on grid and size, never on the design.
  Pick the design for looks and for how it mounts.
* **Everything fits in its box.** The whole model (housing and the spinning blades) stays inside its n x n x n cubes.
* G menu category **GW Ship Propellers**. On the radial menu (Xbox "Modded" page) the mod uses **exactly 8 slots**,
  one per family; cycle the variants of a slot to pick design, size and grid. Icons show the size and the grid.

## Personal worlds (Xbox and PC) and the server

* The mod is **data only** (blocks, models, icons; no scripts), so it loads on Xbox and PC single-player and
  personal worlds with nothing else installed. Every server-side rule lives in the **GwWater** server plugin, not in
  this mod.
* **Without GwWater** (a personal world): the propellers work like electric atmospheric thrusters. They push wherever
  there is atmosphere (on a planet, in or out of water) and never in space. Nothing else to set up.
* **With GwWater** (Golden's Wasteland): the plugin counts every `GW_Propeller_*` block as a propeller, switches it off
  out of water, and switches normal thrusters off under water. No config needed (GwWater 1.3 or later).

## Families and designs

| Radial slot (variant group) | Design | Subtype key | Look | Attach by |
|---|---|---|---|---|
| Ship Screws | Ship Screw, 3 / 4 / 5 Blades | `Screw3`, `Screw4`, `Screw5` | fixed-pitch "bronze" screw, cast hub with cone nut | flange on the back |
| | Controllable Pitch Screw, 4 Blades | `ScrewCP` | big round hub, blades on bolted root flanges | flange on the back |
| Special Blades | Scimitar Screw, 7 Blades (Submarine) | `Scimitar7` | black, heavily skewed scimitar blades | flange on the back |
| | Highly Skewed Screw, 5 Blades | `Skew5` | wide skewed blades | flange on the back |
| | Tip-Raked Screw, 4 Blades | `TipRaked4` | blade tips bent forward (Kappel style) | flange on the back |
| | Surface-Piercing Cleaver, 3 Blades | `Cleaver3` | stainless wedge blades with blunt trailing edge | flange on the back |
| Ducted Propellers | Kort Nozzle Propeller, 4 Blades | `Kort4` | 4 blades in an airfoil-section nozzle ring on struts | flange on the back |
| | Pump-Jet | `PumpJet` | fat shroud, 9 rotor blades, 11 fixed stator vanes behind | flange on the back |
| Contra-Rotating Screws | Contra-Rotating Screws, 4+4 Blades | `Contra4` | two 4-blade screws on one shaft | flange on the back |
| Azimuth Pods | Z-Drive Azimuth Thruster | `ZDrive` | turntable, strut, gear pod, pusher screw in a nozzle | flange on **top** (hangs under the hull) |
| | Azipod (Pulling Propeller) | `Azipod` | strut, torpedo motor pod, pulling screw at the pod's nose | flange on **top** |
| Tunnel and Rim Thrusters | Tunnel Bow Thruster | `Tunnel` | tube through the block, screw inside, grates at both ends | any of the 4 sides of the tube (sits flush in a hull) |
| | Rim-Drive Thruster (Hubless) | `RimDrive` | thick ring, blades on the inner rim, open centre | back frame |
| Voith-Schneider Propellers | Voith-Schneider Propeller | `VoithSchneider` | rotor plate under the top, 5 vertical blades, guard ring | **top** plate (under a flat hull bottom) |
| Paddle Wheels | Paddle Wheel | `PaddleWheel` | 8-paddle wheel on a cross axle, half-cover paddle box | bearing flange on the **left or right** side |

Subtypes: `GW_Propeller_<key>_<L|S><n>`, e.g. `GW_Propeller_Screw4_L7` (large grid 7x7x7), `GW_Propeller_Tunnel_S2`.
Large and small versions of the same design and size are paired (BlockPairName), so the grid-size switch in the
build menu swaps between them. Small grid 5x5x5 is the same 2.5 m box as large grid 1x1x1, so they share the model.

### Which way they push ("directional")

Every thruster pushes the ship the opposite way to the water it blows out.
* Shaft designs (screws, special blades, ducted, contra, rim drive): water goes out past the blades, the ship is
  pushed towards the flange. Put them on the stern pointing aft for forward drive, or rotate them any way you like.
* Azimuth pods and the Voith-Schneider hang **under** the hull (mounted by their top) and push **sideways**
  (horizontally). Rotate them on the hull for forward, reverse or sideways thrust. A Z-drive pushes towards its gear
  pod, an Azipod towards the pulling screw at its nose.
* Tunnel thrusters are built **into** the hull (mount on any of the four tube sides) and push along the tube: put two
  facing opposite ways in the bow for left/right manoeuvring.
* Paddle wheels mount on the hull's **side** and push along the hull.

Space Engineers does not turn pods by itself: to steer with a pod, put it on a rotor (or use more than one block).

## Thrust, power and cost (all designs)

The numbers fit the water of GwWater 1.4 and later and follow the plain Propeller of the Ballast Tank mod (1,200 kN for
2.4 MW, small grid 180 kN for 0.6 MW). With n = 1, 2, 3, 5 or 7:

* thrust = 400 kN x n^2.2 on the large grid, 24 kN x n^2.2 on the small grid (a bigger disc moves more water);
* power = 2 W per newton x n^-0.1 (small grid 3.33 W);
* components and mass grow with n^2, PCU = 25 + 10 n.

"Moves" is the heaviest ship that one propeller of this size keeps at 30 m/s in the sea of Golden's Wasteland, rounded
down. Thrust needed for 30 m/s: 14.25 kN per tonne up to 100 t, 142.5 kN x sqrt(tonnes) above that.

| Size | Large thrust | Power | Moves | Small thrust | Power | Moves | PCU | Large cost (Constr. / Grid / L.Tube / Motor / Plate) | Small cost |
|---|---|---|---|---|---|---|---|---|---|
| 1x1x1 | 400 kN | 0.8 MW | 25 t | 24 kN | 0.08 MW | 1.5 t | 35 | 20 / 4 / 3 / 30 / 15 | 2 / 1 / 1 / 2 / 1 |
| 2x2x2 | 1.84 MN | 3.43 MW | 120 t | 110 kN | 0.342 MW | 7 t | 45 | 80 / 16 / 12 / 120 / 60 | 8 / 2 / 1 / 8 / 4 |
| 3x3x3 | 4.48 MN | 8.03 MW | 800 t | 269 kN | 0.803 MW | 17 t | 55 | 180 / 36 / 27 / 270 / 135 | 18 / 4 / 3 / 18 / 9 |
| 5x5x5 | 13.8 MN | 23.5 MW | 6,000 t | 828 kN | 2.35 MW | 50 t | 75 | 500 / 100 / 75 / 750 / 375 | 50 / 10 / 8 / 50 / 25 |
| 7x7x7 | 28.9 MN | 47.6 MW | 20,000 t | 1.74 MN | 4.77 MW | 120 t | 95 | 980 / 196 / 147 / 1470 / 735 | 98 / 20 / 15 / 98 / 49 |

Idle power is 1 % of full power. Thruster type is Atmospheric (MinPlanetaryInfluence 0.3, 0 % at that, 100 % at full
atmosphere, needs atmosphere): never works in space. No flame, no flame damage.

## Limits and anti-abuse

* One big propeller beats many small ones: for the thrust of one 5x5x5 you need about 35 of size 1x1x1, which cost
  about 16 times the PCU, 38 % more components and 18 % more power. GwWater also has a soft top speed (45 m/s), so more
  propellers stop helping there.
* Designs are pure cosmetics: no design is stronger, so there is nothing to min-max between designs.
* Every block occupies its full n x n x n box (you cannot overlap them), and the model never reaches outside it.
* Out of water they do nothing on Golden's Wasteland (GwWater), and nowhere in space. Without the plugin (personal
  worlds) they also push in the air, like any atmospheric thruster.
* The blades only spin on each player's own screen (never on the server) and only within 400 m (large) / 150 m
  (small) of the camera.
* Every model has two simpler versions for a distance (the game's own LOD system; a 3x3x3 large one switches at 52 m
  and 150 m), built from the same shapes with fewer sides and without bolts and seams. Nothing is collapsed or folded.

## Spin (the game's propeller system)

The game spins only one part per thruster (the subpart named "Propeller"), at idle speed while switched on and up to
full speed while there is thrust demand in its direction. Big propellers turn slowly.

| Size | Screws, pods, tunnels (rps full / idle) | Voith-Schneider | Paddle wheel | spin up / down (s) |
|---|---|---|---|---|
| 1 | 6.0 / 0.6 | 2.4 | 1.8 | 3.5 / 6 |
| 2 | 3.96 / 0.4 | 1.58 | 1.19 | 4 / 6.8 |
| 3 | 3.1 / 0.31 | 1.24 | 0.93 | 4.5 / 7.6 |
| 5 | 2.28 / 0.23 | 0.91 | 0.69 | 5.5 / 9.3 |
| 7 | 1.87 / 0.19 | 0.75 | 0.56 | 6 / 10.2 |

## Known limits

* **Contra-rotating screws: both screws spin together, in the same direction.** The game can only spin one part per
  thruster without scripts (and Xbox can't run scripts), so the forward screw (opposite blade hand, offset 45 degrees)
  is joined to the rear one and turns with it.
* Voith-Schneider blades keep a fixed angle each (they do not oscillate like the real cycloidal drive): the whole
  rotor turns about the vertical axis.
* "Bronze" blades use the game's worn yellow paint metal (there is no real bronze among the safe materials); hulls,
  housings and pods use the colourable paint, so they take your ship's colour.
* The game exporter rounds model files up to a power of two in size (zeros at the end); a mod download is zipped, so
  this costs little download size.

## Build files

* `models-src/design.py` - all shapes (Python, uses oilmod/models-src/geom.py), box-fit check, icon renderer
  (`python3 design.py <out> --icons models-src/icons -j 4`)
* `mod-src/make_mod.py` - block definitions, G-menu category, the 8 variant groups, icons (.dds), thumbnail
  (`--data-only` rewrites just the three .sbc files)
* `POLISH-NOTES.md` - what the model polish passes changed per design
* `SERVER-PLUGIN-NOTES.md` - what the GwWater server plugin does for these blocks
* workflow "Ship propellers mod - models" (`.github/workflows/shipprops-build.yml`) turns the designs into .mwm with
  the game's exporter (oilmod/modelmaker) and commits them to `mod/Models`.
* `showcase/export.py` - exports the models to JSON for the 3D showcase page.
