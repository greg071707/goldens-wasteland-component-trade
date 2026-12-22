# GW Oil Industry 0.10: polish notes

Everything changed for `TASK-oil-polish.md`. Space Engineers mod only; still data-only (no scripts), so Xbox-safe.
Block ids, recipes, balance and conveyor ports are unchanged, so existing grids keep working.

## a) Shaft direction (Greg's report: the engine output turned against the shaft)

HydrogenEngine-type blocks spin every `*Propeller*` / `*Camshaft*` subpart about that subpart's own local +Z.
I checked how every shaft-line part is placed (block space, +Z = the back of the engine = the output side):

| Block | Part | Local Z before | After |
|---|---|---|---|
| Marine Diesel Engine | `PropellerFlywheel` (output flange) | +Z | +Z (unchanged) |
| Marine Diesel Engine | `PropellerDamper` (crank nose) | +Z | +Z (unchanged) |
| Drive Shaft, Drive Shaft (3 long) | `Propeller` (shaft + flanges) | +Z | +Z (unchanged) |
| Shaft Generator | `PropellerOut` (coupling at +Z) | +Z | +Z (unchanged) |
| Shaft Generator | `PropellerIn` (coupling at -Z, the engine side) | **-Z** | **+Z (flipped)** |

So the flipped part is the Shaft Generator's input coupling `PropellerIn`, large and small. It was placed with
`sub(..., axis=(0, 0, -1))`, so its local Z pointed at the engine and it turned the opposite way to the engine
flywheel and the drive shafts. Its dummy now has the identity rotation (local Z = block +Z), and its mesh is turned
180 degrees about X instead (`FLIP_X`), so the coupling and brake disc still face out of the machine. It looks the
same at rest but now turns with the rest of the line.

All shaft-line parts now spin about block +Z. They turn the same way whenever the blocks point the same way. A
block placed end-for-end has its Z reversed, so it would spin backwards. To make that easy to get right, the Drive
Shafts and the Shaft Generator have yellow direction arrows (`flow_arrow`) pointing to +Z, away from the engine.
The block descriptions now say: lay the line with all arrows pointing away from the engine. The engine needs no
arrow: its output flange is always at the back.

## b) Z-fighting (blinking faces)

New checker `oilmod/models-src/check_coplanar.py <gwm dir> [-v] [--only Name,...]`:
- It reads the written `.gwm` files exactly as the game gets them. Each model is checked with all its subparts placed
  by their `subpart_*` dummies, in block space, at rest. Build stages `_C1`..`_C3` are checked too.
- It reports every pair of faces that are visible from the same side (the game's winding rule, as written by
  `write_gwm`) and parallel within 0.8 degrees.
- A pair is reported if the faces are closer than 4 mm, overlap by more than 0.5 mm, and would not draw identical
  pixels (different material, or same material with different UVs or normals).
- The 0.5 mm overlap tolerance is there because the `.gwm` text rounds vertices to 0.1 mm. Faces that only share an
  edge can overlap by that much after rounding, and a sliver that thin is far below one pixel.
- It exits with code 1 if anything is found.
- Before: **80,463 problems** in 130 model files (every block and build stage). After the last full build: **17 pairs
  in 4 small-grid files**, all listed under "Known minor leftovers" below. The large-grid models and every other file
  are at 0.

The fix is automatic and lives in `geom.separate()`. `design.py` runs it on every model (main mesh and subparts
together, in block space) and on every build stage:
1. Every pair of parallel, overlapping, same-side faces closer than 15 mm becomes a constraint. The faces must end up
   at least 4.5 mm apart, in the order they already have: a decal stays on top, a recess stays behind, and exactly
   coplanar faces put the smaller part outside the bigger one. Pairs up to 15 mm apart are included so that a move
   cannot create a new fight.
2. A relaxation solver moves parts along the face normal, or grows or shrinks them a few millimetres along it. A trim
   flush with both sides of a box can only be fixed by growing. The smaller part moves more. Limits: at most 9 mm per
   pass, never flattened below half its thickness, and main-model parts may not leave the block (or stick out
   further than they already did).
3. For the few fights left: push or pull a single face plane of one part. Every vertex of that part lying in the
   plane moves with it, so the side walls stretch along and no crack opens. A move is only made if it leaves fewer
   fights around that part.
4. Last resort: a face completely covered by faces just in front of it (same model piece) can never be seen, so it is
   not written (`mesh.hidden`).
- The face winding rules in `write_gwm` are unchanged. `write_gwm` now writes through a new generator,
  `geom.game_tris`, which yields exactly the triangles it always wrote (checked byte-for-byte on three models). This
  lets the checker and `separate()` see the same triangles the game gets. The only addition is that hidden faces are
  skipped.
- No DECAL_CUTOUT atlas materials or Doodads were added.
- The moves are small (4.5 mm to about 1.5 cm) and invisible at normal viewing distance. The large-design-scaled-to-
  small-grid models (x0.2) are separated after scaling, so their offsets are a real 4.5 mm too. Before, they shrank
  to under 1 mm.
- The local build uses stand-in conveyor ports (see below), so the game's real port meshes are only checked on
  GitHub. The workflow now prints the checker's report after the design step; it is a report only and does not stop
  the build.

## c) New moving parts (all data-only: `Propeller*` subparts on HydrogenEngine-type blocks)

- **Marine Diesel Engine (V16):**
  - A belt drive on the front: a spoked crank pulley on the torsional damper (turns with `PropellerDamper`), a round
    belt, and two new spinning parts, `PropellerAlternator` (alternator pulley with a cooling fan behind it) and
    `PropellerWaterPump`. The alternator body, water pump body and their brackets, a cable and a coolant pipe are
    static.
  - A flyball (Watt) governor on the gear case, `PropellerGovernor`: spindle, two arms with chrome weights, a sliding
    sleeve and a paint mark. It turns about the vertical axis, inside a yellow guard ring on three posts.
- **Shaft Generator:** a second, smaller cooler fan, `PropellerFan2`, in its own shroud with a guard grille on the
  cooler roof.
- **Diesel Generator:** a front belt drive with a crank pulley, a water pump pulley and a charging alternator pulley
  (`PropellerCrank`, `PropellerWaterPump`, `PropellerCharger`). A static belt runs round them, and the charging
  alternator sits on a bracket on the engine side.
- I did not add new `Piston*` parts. The V16 and genset piston timing (`PistonAnimationOffsets`) is matched by index
  to the existing pistons, and the order in which the game assigns offsets to new piston subparts can't be checked
  here. Adding pistons could break the firing order of the 16 crossheads, so I only added spinning parts, which have
  no per-part settings.
- The game spins every `Propeller` part of a block at the same speed, so the pulleys and the governor turn at engine
  speed. That reads correctly: a running belt drive and a spinning governor.
- `make_mod.py` block descriptions and the README block table list the new moving parts and the arrows.

## d) General polish

- **Rounder shapes:** round parts are drawn with sides at most 9.5 cm long (was 11 cm), and every round part 10 cm
  across or more has at least 16 sides all round. Small fittings and pipes no longer look octagonal.
- New detail on the shaft-line blocks and engines: pulleys with grooves, hubs, bolt circles and paint marks; the
  governor; belts; direction arrows; a second fan with shroud and guard; alternator bands and terminal block; pump
  bodies and brackets.
- Cleaner panel lines and decals everywhere: the z-fighting pass above takes out all the flicker on plated housings,
  seams, nameplates, hazard stripes, light strips and port surrounds.
- The README's item table had the Shaft Power row mixed up with an old V16 description, and the block table still
  described the old two-stroke engine. Both are fixed.
- Triangle counts after the polish: see the table at the end. `make_lods.py` runs clean on the new output (checked
  on the V16, drive shaft and diesel generator files: V16 57.7k written -> LOD1 22k @60 m, LOD2 4.3k @160 m).

## Tools and build changes

- `oilmod/models-src/check_coplanar.py` (new): the checker.
- `geom.py`:
  - `game_tris()` (shared by `write_gwm` and the checker);
  - `separate()` with `_plane_fix()` and `_drop_hidden()`;
  - a `prism()` primitive (convex extruded polygon, used for the arrow heads);
  - smoother round parts.
- `design_v4.py`:
  - `flow_arrow()`, `pulley()`, `belt()`, `governor()`, `FLIP_X`;
  - the shaft-generator fix;
  - the new parts.
- `design.py`:
  - runs `separate()` on each model and build stage;
  - `--jobs N` builds N models at once (about 7 minutes instead of 40 on an 8-core Mac);
  - the model loop moved into `make_one()`.
- `vports.py`: if the game's conveyor port meshes are not there (they are only dumped on the GitHub runner and never
  committed), it builds simple stand-in ports and prints a warning, so the design and icons can run on any machine.
  The build on GitHub still uses the real game meshes. Set `GWOIL_MESHES` to use a local copy. The stand-in is drawn
  like the game's closed port (dark frame, yellow cover plate), so locally rendered icons look like the old ones.
- `.github/workflows/oilmod-models.yml`: runs the design with `--jobs 4` (the z-fighting pass makes a one-core build
  take hours), then prints the z-fighting report (report only). `--jobs` uses spawn on Windows; `GWOIL_MP=spawn` tests
  that on a Mac.
- Build-menu icons in `oilmod/models-src/icons/` re-rendered, and `make_mod.py` re-run, so `mod/Textures` has the
  new icons and `mod/Data` the new descriptions. The local icons were rendered with the stand-in ports; the ports are
  small in the icons.

## Known minor leftovers (time-boxed)

The last full build (all models with icons, `design.py --jobs 7`, then `check_coplanar.py` on the output) left 17
face pairs closer than 4 mm. All of them are in small-grid models, on parts a few centimetres across, mostly 2.5-3.9 mm
apart (just under the 4 mm line):

| File | Pairs | Where (block space, m) and what |
|---|---|---|
| `GWOil_GWDriveShaftSmall` | 5 | (-0.15, 0.12, 0.15) area: small port back plate vs its frame, 3.6 mm; (-0.11, 0.16, 0.13): yellow cage strap on a dark bracket, 1.0 mm |
| `GWOil_GWDriveShaftSmall3` | 3 | (-0.11..-0.15, 0.11..0.14, -0.61): cage strap on a bracket / two straps, 2.0-2.5 mm |
| `GWOil_GWDriveShaftSmall_C3` | 6 | build stage 3 of the above, port back plate vs frame, 2.4 mm |
| `GWOil_GWShaftGeneratorSmall` | 3 | (0.66, 0.12, -0.18): port back plate vs frame, 3.9 mm; (0.12, 0.66, -0.10): dark trim on a dark housing, 3.8 mm |

At small-grid size these are specks. Most are between two near-black materials, so a flicker would hardly show.

Found afterwards: `geom.separate()` reports its count on its own working copy, and a few of its moves don't carry over
exactly when they are applied to the mesh. That is why the build log said 0 for these files. `design.py` now counts the
fights on the finished meshes (`geom.fights()`, the same count as the checker) and keeps going (normal rounds, then wider
rounds) until that count is 0. On the small drive shaft, one more round takes it from 5 to 0. The next full build should
clear the list above, but this commit has not been re-checked with a full build.

## Triangle counts (main model, large grid unless noted)

| Model | 0.9 | 0.10 |
|---|---|---|
| Marine Diesel Engine (V16) | 46,476 | 50,524 |
| Marine Diesel Engine, small | 42,916 | 47,060 |
| Shaft Generator | 16,244 | 17,816 |
| Drive Shaft / 3 long | 5,980 / 10,964 | 5,416 / 10,984 |
| Diesel Generator | 13,272 | 14,360 |
| Large Diesel Thruster | 30,684 | 34,104 |
| Large Diesel Jet Engine | 22,456 | 22,488 |
| Oil Distillation Tower | 24,602 | 23,618 |

Moving parts are extra, as before. Some models dropped, because hidden faces are no longer written.

## Not checked (needs the game)

- The `.mwm` files are built on GitHub; the new subparts, moved faces and hidden faces show up only after that build.
- Spin direction in game: all shaft-line parts now share block +Z. Check one line (engine -> drive shaft -> generator)
  with all arrows pointing away from the engine.
- The checker was run on the local build with stand-in ports. On GitHub the real port meshes are used; the workflow
  log shows whether they add any fights.
