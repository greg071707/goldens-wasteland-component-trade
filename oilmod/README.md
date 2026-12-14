# GW Oil Industry (mod) — v0.3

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
       ├─ 30 kg Fuel Oil ──────── Marine Diesel Engine ══ shaft ══ Shaft Generator (reactor-size power)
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
| Shaft Power | Gas (internal) | Marine Diesel Engine | Shaft Generator. 1 L = 1 MW for one second |
| Plastic | Component | Assembler, 3 Naphtha each | Pumps, thrusters, jet engines, marine engine, generators, cracker, jerry can |
| Diesel | Gas | Diesel Pump | Diesel Tanks, Thrusters, Jet Engines, Generator, Jerry Can |
| Diesel Jerry Can | Gas container (like a hydrogen bottle) | Assembler: 20 iron + 2 Plastic | Carry 150 L of Diesel by hand. Optional: nothing needs it |

## Blocks (27)
All models are our own, built to look like real equipment (no vanilla models). Build-menu icons are 3D renders of the models.
| Block | Grids / sizes | Real-world look | Game behaviour |
|---|---|---|---|
| Oil Distillation Tower | large | Crude column with trays, platforms, caged ladder, side draws, fired heater, reflux drum | Refinery: only Crude Oil; 4 upgrade ports on the back |
| Oil Field Still | large | Fire-heated pot still, swan neck, worm-tub condenser, chimney | Cheap early still: 0.5 speed, 75% yield |
| Catalytic Cracker | large (upgrade module) | Reactor + regenerator vessels with riser, standpipes, cyclones | +15% output per kg, uses more power (fits the tower's back ports) |
| Diesel Pump | large, small | Vertical in-line pump with motor, valves, strainer / pump skid | Refined Diesel → Diesel; fills jerry cans |
| Diesel Tank / Small Diesel Tank | large, small | Horizontal fuel tank on saddles with walkway / vertical tank | Half the litres of hydrogen tanks (1.5x the energy); fills jerry cans |
| Diesel Thruster / Large Diesel Thruster | large, small | Vanilla-style: square armoured housing, ribbed shroud, bell nozzle | Same thrust as hydrogen, 1/3 the litres. Conveyor port on the back (mount) face |
| Diesel Jet Engine / Large Diesel Jet Engine | large, small | Vanilla-style: square intake housing with grilles, round nacelle, petal nozzle | Atmosphere only, 25% more push than atmospheric thrusters, low fuel use. Conveyor port on the back face (new in 0.3: 0.2 jets had none, so they could not get fuel) |
| Marine Diesel Engine | large, small (3x4x6) | Cargo-ship two-stroke: bedplate, crankcase doors, 6 cylinder covers + exhaust valves, exhaust and scavenge receivers, turbocharger, walkway, flywheel | Burns Fuel Oil (ports: bottom and both sides at the front), puts shaft power out of the flange at the back |
| Shaft Generator | large, small (3x3x4) | Ribbed alternator on a bedplate, bearing pedestals, air cooler, terminal box | 300 MW large / 15 MW small (same as the large reactor). Flanges at both ends |
| Drive Shaft / Drive Shaft (3 long) | large, small | Shaft on bearing pedestals with guard and coupling flanges | Links engine and generator at a distance |
| Diesel Generator | large, small | Diesel genset: radiator, engine, turbo, silencer, alternator | 2x hydrogen engine output |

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
- All change in one place: the constants at the top of `make_mod.py`.

## Not tested yet (needs an in-game check)
- Whole mod is untested in game. All models (27 blocks x 4 incl. build stages, + jerry can) are written by the game's own
  model exporter in the build workflow.
- Shaft Power over conveyors and Drive Shafts (conveyor-tube type with ports on the two shaft ends) needs an in-game check.
- Port dummies for the jets, engine, generator and shafts are placed by our script (no vanilla model has them in these spots).
- Models have no custom collision shape, so blocks collide as their full box.
- Diesel Generator fuel use with the new gas (it keeps the hydrogen engine's fuel settings).
- The Catalytic Cracker also fits vanilla refineries' upgrade ports (the game can't limit an upgrade module to one block).
- The crude oil deposit uses base-game dark stone textures as a placeholder look.
- Crude Oil spawns in asteroids. On a planet it only appears once the planet's ore map lists `CrudeOil_01`.

## Greg's decisions on the idea list (2026-12-09)
Made: Catalytic Cracker, Diesel Jet Engine, Diesel Jerry Can (optional), own models for everything approved.
2026-12-13: thrusters redone in vanilla style with conveyor ports on the back; Oil Power Plant replaced by a Marine Diesel Engine
that drives a separate Shaft Generator, directly or through Drive Shafts.
Plastic stays a plain component. Not making: pumpjack/derrick, asphalt blocks, silo, flare stack, plastic armor,
rubber track pads, incendiary ammo, lubricant.

## Rebuilding
1. Models: edit `models-src/design.py` (shapes) and push; workflow "Oil mod - build models" runs the design on GitHub,
   writes `mod/Models/*.mwm` with the game's exporter (`modelmaker/`) and commits them. Port positions come from the
   vanilla models listed in `models-src/probe-models.txt` (`models-probe/dummies.txt`).
2. Icons: `python3 models-src/design.py /tmp/gwm --icons models-src/icons` renders the build-menu icons.
3. `python3 mod-src/make_mod.py` writes `mod/Data`, `mod/Textures`, `thumb.jpg`, `metadata.mod`.
