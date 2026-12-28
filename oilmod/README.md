# GW Oil Industry (mod) — v0.11

Crude oil as a new power source for Golden's Wasteland. Data-only mod (no scripts), so it works on Xbox and PC.
Everything lives in the build menu under **GW Oil Industry**, with one G-menu slot per block family.

Built by `mod-src/make_mod.py` from the game's own base-game (non-DLC) block definitions in `vanilla/`
(fetched by the workflow "Oil mod - fetch vanilla data"). Vanilla blocks are never changed.

## The chain

```
Crude Oil (mined like ice, solid ore)
  └─ Oil Distillation Tower / Oil Field Still   (100 kg Crude Oil in →)
       ├─ 35 kg Refined Diesel ── Diesel Pump ── Diesel (fuel) ─┬─ Diesel Tanks
       │                                                        ├─ Diesel Thrusters (like hydrogen thrusters)
       │                                                        └─ Diesel Generator (like hydrogen engine)
       ├─ 30 kg Fuel Oil ── Fuel Oil Heater ── Marine Diesel Engine ══ shaft ══ Shaft Generator (reactor-size power)
       ├─ 15 kg Bitumen ───────── back into the tower: coking → Refined Diesel + Fuel Oil + gravel
       └─ 10 kg Naphtha ───────── Assembler ── Plastic (component)
       (10 kg lost as gas)
```

## Items
| Item | Type | Made by | Used for |
|---|---|---|---|
| Crude Oil | Ore | Drilling Crude Oil deposits (voxel `CrudeOil_01`) | Distillation |
| Refined Diesel | Ore (so pumps pull it over conveyors) | Distillation | Diesel Pump |
| Fuel Oil | Ore (so the engine pulls it over conveyors) | Distillation, Bitumen coking | Marine Diesel Engine fuel (0.25 MWh/kg) |
| Naphtha | Ingot | Distillation | Plastic |
| Bitumen | Ingot | Distillation | Coking in the tower: 10 kg → 3 Refined Diesel + 4 Fuel Oil + 2 Gravel |
| Shaft Power | Gas (internal) | Fuel Oil Heater (passed through the Marine Diesel Engine and Drive Shafts) | Shaft Generator |
| GW Caged Ladder | large, small (same size as the game's ladder) | Yellow stringers, knurled rungs, wall brackets, U-shaped safety cage | none | Ladder block (climbable, new in 0.6). Ladders drawn on other blocks were removed because only ladder blocks can be climbed |
| Plastic | Component | Assembler, 3 Naphtha each | Pumps, thrusters, jet engines, marine engine, generators, cracker, jerry can |
| Diesel | Gas | Diesel Pump | Diesel Tanks, Thrusters, Jet Engines, Generator, Jerry Can |
| Diesel Jerry Can | Gas container (like a hydrogen bottle) | Assembler: 20 iron + 2 Plastic | Carry 150 L of Diesel by hand. Optional: nothing needs it |

## Blocks (35)
All models are our own (v0.4 redesign), built to look like real equipment rather than copies of the vanilla blocks.
Conveyor ports use the game's own conveyor port shape (cut from the vanilla conveyor model), at least 2 per block.
Build-menu icons are 3D renders of the models. Parts marked (moves) animate in game without scripts.
| Block | Grids / sizes | Look | Ports | Game behaviour |
|---|---|---|---|---|
| Oil Distillation Tower | large | Fractionating column on a fired feed heater (burner ports), flue stack, finned overhead condenser, draw-off downcomers with valves, platforms; service wall on the back with 8 upgrade sockets | 2 bottom, 1 each side (all at the heater) | Refinery: only Crude Oil; Catalytic Crackers plug into the back |
| Oil Field Still | large | Brick firebox with fire door, polished pot still + column, swan neck, worm-tub condenser, receiver drum, chimney | bottom, back | Cheap early still: 0.5 speed, 75% yield |
| Catalytic Cracker | large (upgrade module) | Slim reactor + fat regenerator, U-bend riser, standpipe with slide valve, cyclone heads, catalyst hopper; two upgrade flanges on +X | none (upgrade modules don't use conveyors) | +15% output per kg, more power |
| Diesel Pump | large, small | Fuel dispenser (display, nozzle holster, hose) in a frame with canopy light bar, plus transfer pump, finned motor and filter pot | large: top + bottom; small: bottom + back | Refined Diesel → Diesel; fills jerry cans |
| Diesel Tank (big) | large 3x3x3, small 5x5x5 | Vertical storage tank: cone roof, roof railing, ladder, float level gauge, stiffener rings, two valve manifolds | bottom + both sides | Half the litres of hydrogen tanks (1.5x the energy) |
| Diesel Tank | large 1x2x1, small 2x2x1 | Large: upright day tank in a frame with sight tube; small: strapped fuel cell in a cradle with filler cap | large: top + bottom; small: both ends | as above |
| Diesel Thruster / Large Diesel Thruster | large, small | Turbo-rocket: armoured back housing, window band showing the compressor (moves), combustor cans, bell nozzle | 2 on the back (mount) face, small ones also bottom | Same thrust as hydrogen, 1/3 the litres |
| Diesel Jet Engine / Large Diesel Jet Engine | large, small | Intake housing with scoops and louvres, nacelle, petal nozzle; compressor + turbine rotor (moves) | 2 on the back / bottom | Atmosphere only, 25% more push |
| Fuel Oil Heater | large 1x2x1, small 1x2x1 | Purifier skid: steam heater shell, disc-stack separator with motor, sludge tank | bottom (Fuel Oil in) + top (to the engine) | Gas-generator type: turns Fuel Oil into the engine's working fuel (shaft power), one heater per engine (new in 0.5) |
| Marine Diesel Engine | large, small (3x4x6) | V16 on a skid: closed crankcase with doors, two banks of 8 cylinders with the 16 crossheads + piston rods exposed (move), camshaft in an open trough in the V (turns), twin turbochargers with visible compressor wheels (turn), front damper with a belt drive to the alternator and water pump (all turn), flyball governor on the gear case (turns), two charge-air fans and the flywheel (turn), walkway with control stand | bottom + both sides at the front (from the heater), shaft flange at the back | Hydrogen-engine type since 0.5 so the parts move; passes the heater's output through to the Shaft Generator |
| Marine V16 Engines: Front End V16 / Link V16 / Back End V16 (0.12) | large, small (3x4x5 / 3x4x4 / 3x4x5) | Every block is a whole working V16 (16 cylinders, crossheads move, 2 camshafts turn). Link V16 chains front to back into longer engines; Front End V16 has the closed front (gear case, damper + belt drive, governor, twin turbos, all turn); Back End V16 has the flywheel, cooler fans (turn) and output flange. Front End + Link x N + Back End looks like one long engine. Walkways at catwalk height; style A | joint faces: shaft port (crank axis) one block above the conveyor port, centred (Link both ends, Front End back, Back End front); Front End: fuel inlets bottom + sides; Back End: shaft flange | Hydrogen-engine type, each 300 MW large / 15 MW small from shaft power; shaft power flows through the row and out of the flange |
| Shaft Generator | large, small (3x3x4) | Finned drum stator, end bells, cooler with a big and a small fan (both move), terminal cabinet with lights, brake-disc couplings (move, both now turn the same way as the engine), yellow calipers, yellow direction arrows on the skid | both shaft ends | 300 MW large / 15 MW small |
| Drive Shaft / Drive Shaft (3 long) | large, small | Base frame, bearing pedestals, open yellow cage, shaft with flanges (moves), yellow direction arrows on the base rails | both ends | Carries shaft power from engine to generator and spins while it flows |
| Diesel Generator | large, small | Genset: skid, engine with 8 valve springs (move up and down), front belt drive with crank, water pump and charging alternator pulleys (turn), exhaust + turbo, radiator fan (moves), alternator | large: bottom + back; small: 2 bottom | 2x hydrogen engine output |

## Balance numbers
- Diesel energy: 0.0047 MWh per litre (hydrogen 0.001556, so 3x).
- Fuel Oil: 0.25 MWh per kg (uranium 1 MWh). A large Marine Diesel Engine driving a 300 MW Shaft Generator at full load burns
  0.33 kg/s = 1,200 kg Fuel Oil an hour ≈ 3,400 kg Crude Oil an hour (with Bitumen coked back). Small: 15 MW, 0.017 kg/s.
- How engine and generator link: the engine is a gas-generator block that turns Fuel Oil into "Shaft Power" (900 L per kg);
  the generator is a hydrogen-engine block that burns 1 L of Shaft Power per MW-second (decompiled game code:
  fuel L/s = output MW / FuelProductionToCapacityMultiplier, set to 1). Shaft Power moves like gas through conveyor ports, so
  the generator works bolted straight to the engine's shaft flange (same floor level, ports line up) or through Drive Shafts.
  A normal conveyor between them also works; the Drive Shaft is the themed version. One engine can feed several generators
  up to its fuel rate. The generator keeps 10 s of shaft power as a buffer (flywheel).
- Per kg of Crude Oil: ~0.08 MWh through either the diesel or the fuel-oil route. Ice through an H2 generator gives
  ~0.03 MWh per kg, so oil is worth ~2.6x ice, paid for with the distillation step.
- Modular Marine Diesel Engine (0.11): each Middle Section is its own generator, 150 MW large / 7.5 MW small from 1 L of
  shaft power per MW-second, so Front + 2 Middles + Back = 300 MW = the V16 with its Shaft Generator, from the same fuel
  (one Fuel Oil Heater per two sections). Shaft power the sections don't burn goes on out of the Back End's flange.
- All change in one place: the constants at the top of `make_mod.py`.

## Not tested yet (needs an in-game check)
- Whole mod is untested in game. All models (27 blocks x 4 incl. build stages, + jerry can) are written by the game's own
  model exporter in the build workflow.
- Shaft Power through Drive Shafts: since 0.4 the Drive Shaft is a hydrogen-engine type block (so the shaft can spin; it keeps
  0.001 MW for itself). Check that shaft power passes through its two flanges to the generator. If not, a plain conveyor works.
- 0.5: Fuel Oil Heater -> Marine Engine -> Shaft Generator relies on the gas passing through the engine block (same as Drive Shafts).
  Players could pipe the heater straight to the generator; the engine is the themed, moving part (Greg chose this 2026-12-16).
- 0.6: V16 pistons lean 30 degrees with their bank; the game moves pistons along their own up axis (checked in the decompiled
  MyTranslationRecurringAnimator), so they should slide along the bank. Ladder climb uses the vanilla ladder's climb points.
- Moving parts: spin axes, speeds and the valve-spring travel need a look in game (settings in `make_mod.py`: propeller() for
  thrusters/jets, AnimationSpeed / PistonAnimation* for generators and shafts).
- 0.10: shaft direction: all shaft-line parts spin about block +Z; check one engine -> drive shaft -> generator line with the
  yellow arrows all pointing away from the engine. The new pulleys, governor and fans are Propeller subparts like the others.
- 0.11 Modular Marine Engine: shaft power through a row of hydrogen-engine blocks (as the V16 and Drive Shafts) with
  real output on the middle sections; deck height against vanilla / Decorative Pack catwalks (taken from their mount
  points); the V8 piston pattern of the middle sections.
- All conveyor ports are placed by our script (v0.4 drops the vanilla models' port positions).
- Models have no custom collision shape, so blocks collide as their full box.
- Diesel Generator fuel use with the new gas (it keeps the hydrogen engine's fuel settings).
- The Catalytic Cracker also fits vanilla refineries' upgrade ports (the game can't limit an upgrade module to one block).
- The crude oil deposit uses base-game dark stone textures as a placeholder look.
- Crude Oil spawns in asteroids. On a planet it only appears once the planet's ore map lists `CrudeOil_01`.

## 0.15 (2026-12-28): Fuel Oil Tanks
- Greg picked "Fuel Oil tanks": four lagged, steam-heated tanks (`design_fueloil.py`): 3x3x3 horizontal tank on saddles with walkway (large grid; scaled copy on small grid), 1x2x1 upright service tank, 2x2x1 small cell.
- They store the gas the Fuel Oil Heater makes (id `GWShaftPower`, now shown as "Heated Fuel Oil"); engines and Shaft Generators draw from them. Capacity 0.3x the hydrogen tank (large 4.5M L = 1,250 MWh).

## 0.14 (2026-12-28): nothing pokes out of its block space
- Six-angle check found parts past the block edge on 8 blocks; `geom.settle_inside()` pulls them back on every build.

## 0.11 (2026-12-21): modular Marine Diesel Engine (details in `MODULAR-NOTES.md` at the repo root)
- New family in one G-menu slot: Marine Engine Front End, Middle Section and Back End (large and small). Front + any number
  of middles + back in a row looks like one engine; every joint face has a shaft port and a conveyor port that line up.
- Middle sections burn shaft power and make power themselves (half a V16 each); the ends only turn. Yellow arrows show the
  direction: all pointing to the Back End.
- Walkways at the vanilla catwalk deck height, on the outer half cells, so full and half catwalks continue them; a GW Caged
  Ladder from the floor reaches them.
- Three looks to choose from: A classic (in the mod), B modern enclosed, C wasteland. One setting (`MARINE_STYLE` in
  `models-src/design_marine.py`) switches the models; pictures with `design.py --marine-styles <dir>`.
- The one-piece V16 is unchanged.

## 0.10 (2026-12-21): polish (details in `POLISH-NOTES.md` at the repo root)
- Shaft line: every shaft part (engine flywheel and damper, drive shafts, both generator couplings) now spins about the
  block's +Z, so a line turns the same way all along. The Shaft Generator's input coupling used to turn backwards. Drive
  Shafts and the Shaft Generator carry yellow arrows: lay the line with all arrows pointing away from the engine.
- No more blinking faces: every model and build stage is checked by `models-src/check_coplanar.py` (main model and
  subparts together) and comes out at zero faces closer than 4 mm; `design.py` separates them automatically.
- New moving parts: V16 belt drive (crank pulley, alternator with fan, water pump) and flyball governor; second cooler
  fan on the Shaft Generator; belt drive with three pulleys on the Diesel Generator.
- Rounder round parts (at least 16 sides on anything 10 cm across or more), new detail on the shaft-line blocks.
- Same block ids, recipes, balance and ports.

## 0.9 (2026-12-21): Xbox performance
- Every block model and build stage over 1,500 triangles now has two distance detail levels (LODs), like the base-game
  blocks. Before, the game drew every Oil Industry block at full detail (10-60k triangles each) at any distance, which is
  heavy on Xbox once a base has a few of them. Now: LOD1 about 45 % of the triangles from ~7x the block's size
  (12-60 m), LOD2 about 10 % from ~20x its size (35-160 m). Overall a far-away block costs about a tenth of before.
- Made by `models-src/make_lods.py` (quadric mesh reduction with pyfqmr, tiny separate parts like bolts and signs
  dropped, open edges kept in place for LOD1) and linked by the model writer the same way the base game links its LODs
  (`Models\<name>_LOD1`, resolved next to the block's own model; checked against the game's MyLODDescriptor).
- Nothing else changed: same block ids, recipes, balance and data files, so existing grids keep working.
- Build: the workflow now reads the game's reference shapes on the runner instead of from the repo (they are game
  files and are no longer kept here).

## Greg's decisions on the idea list (2026-12-09)
Made: Catalytic Cracker, Diesel Jet Engine, Diesel Jerry Can (optional), own models for everything approved.
2026-12-13: thrusters redone in vanilla style with conveyor ports on the back; Oil Power Plant replaced by a Marine Diesel Engine
that drives a separate Shaft Generator, directly or through Drive Shafts.
2026-12-15: all models redone (v0.4): game-style conveyor ports, at least 2 per block, own designs instead of vanilla look-alikes,
spinning / moving parts where the block type allows it without scripts.
2026-12-16 (v0.8, Greg: "go all out on the models, more smooth and fleshed out, like they belong in Space Engineers"):
every housing is plated with chamfered panels, dark seams, bolt heads and dark corner trims; detail kit
(`models-src/design_kit.py`): hatches, dial gauges, junction boxes with conduit, light strips, maker's plates,
geometry warning signs (high voltage / flame / hot / !), hydraulic actuators, flanged valves, beacons, lifting lugs.
Per block: thruster fuel manifolds, nozzle ribs and actuators; jet nozzle-petal actuators, intake danger band, nacelle
hatches; diesel generator base frame, injection lines, radiator core with a fan you can now see (the radiator, shaft
generator cooler and small alternator fans sat inside their housings before), control box screen and gauges; V16
starting-air bottles, common-rail fuel lines, door handles, walkway lights; tank plate seams, anchor chairs, manway, roof
hatch, foam chambers; pump bollards; tower cladding seams and transmitters. Round parts get more segments (no edge longer
than 11 cm). Model writer fix: every face was wound the opposite way to the game's own models (checked on vanilla mesh
dumps: the game draws a face when (b-a)x(c-a) points away from the viewer), so in game our faces were lit from behind and
the one-sided faces of the 0.5 flicker fix were invisible from outside. Faces of closed solids, pipes, rings and domes are
now written one-sided (outward), the rest double-sided, so the extra detail costs fewer triangles than before.
2026-12-16 (v0.7): thruster and jet conveyor ports in the hydrogen thruster's places (large: back, bottom, both sides;
small-grid large: back + bottom + both sides), intake fans on the V16's charge-air cooler and the diesel generator's air intake,
own synthesised sounds (sounds-src/make_sounds.py -> mod/Audio/GWOil, GWOil_Audio.sbc) for the engine, generators, shafts,
tower/still, pump and heater. Refinery, gas generator, tank and upgrade blocks still can't animate without scripts.
2026-12-16 (v0.6): textures upright (no more upside-down symbols), see-through panels fixed (they used a decal material),
thruster/jet back ports were covered by a plate (now visible) and the big ones got a bottom port, V16 marine engine,
GW Caged Ladder block (Greg chose it on a card: no jetpacks on the server).
2026-12-16 (v0.5): flicker fix (overlapping faces), ports keep the game's texture layout, item drop models + 3D item icons,
Fuel Oil Heater + open-frame engine with moving crossheads/crankshaft/flywheel.
Plastic stays a plain component. Not making: pumpjack/derrick, asphalt blocks, silo, flare stack, plastic armor,
rubber track pads, incendiary ammo, lubricant.

## Rebuilding
1. Models: edit `models-src/design_v4.py` (v0.4+ shapes; `design_marine.py` the modular Marine Engine and its styles; `design_kit.py` the v0.8 detail kit and plated housings; `design.py`
   holds the helpers, older shapes and the build loop) and push; workflow "Oil mod - build models" runs the design on GitHub,
   writes `mod/Models/*.mwm` with the game's exporter (`modelmaker/`) and commits them. Port positions come from the
   vanilla models listed in `models-src/probe-models.txt` (`models-probe/dummies.txt`).
   `models-src/make_lods.py gwm-out` then adds the LOD files (needs `pip install pyfqmr scipy numpy`).
2. Icons: `python3 models-src/design.py /tmp/gwm --icons models-src/icons` renders the build-menu icons
   (add `--jobs 8` to build 8 models at once). Without the game's port meshes (`models-probe/meshes`, only on the GitHub
   runner) it draws stand-in ports and says so.
   Z-fighting check: `python3 models-src/check_coplanar.py /tmp/gwm` (must say `TOTAL 0`; `-v` lists the places).
3. `python3 mod-src/make_mod.py` writes `mod/Data`, `mod/Textures`, `thumb.jpg`, `metadata.mod`.
