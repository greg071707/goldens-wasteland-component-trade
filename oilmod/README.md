# GW Oil Industry (mod) — v0.2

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
       ├─ 30 kg Fuel Oil ──────── Oil Power Plant (like a reactor)
       ├─ 15 kg Bitumen ───────── (for future asphalt / road blocks)
       └─ 10 kg Naphtha ───────── Assembler ── Plastic (component)
       (10 kg lost as gas)
```

## Items
| Item | Type | Made by | Used for |
|---|---|---|---|
| Crude Oil | Ore | Drilling Crude Oil deposits (voxel `CrudeOil_01`) | Distillation |
| Refined Diesel | Ore (so pumps pull it over conveyors) | Distillation | Diesel Pump |
| Fuel Oil | Ingot | Distillation | Oil Power Plant fuel (best: 0.25 MWh/kg) |
| Naphtha | Ingot | Distillation | Plastic; also Oil Power Plant fuel (0.2 MWh/kg) |
| Bitumen | Ingot | Distillation | Oil Power Plant fuel (heavy residue, 0.1 MWh/kg) |
| Plastic | Component | Assembler, 3 Naphtha each | Pumps, thrusters, jet engines, power plants, generators, cracker, jerry can |
| Diesel | Gas | Diesel Pump | Diesel Tanks, Thrusters, Jet Engines, Generator, Jerry Can |
| Diesel Jerry Can | Gas container (like a hydrogen bottle) | Assembler: 20 iron + 2 Plastic | Carry 150 L of Diesel by hand. Optional: nothing needs it |

## Blocks (23)
All models are our own, built to look like real equipment (no vanilla models). Build-menu icons are 3D renders of the models.
| Block | Grids / sizes | Real-world look | Game behaviour |
|---|---|---|---|
| Oil Distillation Tower | large | Crude column with trays, platforms, caged ladder, side draws, fired heater, reflux drum | Refinery: only Crude Oil; 4 upgrade ports on the back |
| Oil Field Still | large | Fire-heated pot still, swan neck, worm-tub condenser, chimney | Cheap early still: 0.5 speed, 75% yield |
| Catalytic Cracker | large (upgrade module) | Reactor + regenerator vessels with riser, standpipes, cyclones | +15% output per kg, uses more power (fits the tower's back ports) |
| Diesel Pump | large, small | Vertical in-line pump with motor, valves, strainer / pump skid | Refined Diesel → Diesel; fills jerry cans |
| Diesel Tank / Small Diesel Tank | large, small | Horizontal fuel tank on saddles with walkway / vertical tank | Half the litres of hydrogen tanks (1.5x the energy); fills jerry cans |
| Diesel Thruster / Large Diesel Thruster | large, small | Liquid rocket engine: bell nozzle, chamber, turbopump, thrust frame | Same thrust as hydrogen, 1/3 the litres |
| Diesel Jet Engine / Large Diesel Jet Engine | large, small | Turbofan nacelle with fan, spinner and exhaust cone | Atmosphere only, 25% more push than atmospheric thrusters, low fuel use |
| Oil Power Plant / Large Oil Power Plant | large, small | Steam power station (boiler house, stacks, turbine hall) / packaged boiler | Same MW as reactors; burns Fuel Oil, Naphtha or Bitumen |
| Diesel Generator | large, small | Diesel genset: radiator, engine, turbo, silencer, alternator | 2x hydrogen engine output |

## Balance numbers
- Diesel energy: 0.0047 MWh per litre (hydrogen 0.001556, so 3x).
- Fuel Oil: 0.25 MWh per kg (uranium 1 MWh). Naphtha 0.2, Bitumen 0.1 in the same power plants. Large Oil Power Plant at full 300 MW burns 0.33 kg/s = 1,200 kg Fuel Oil
  an hour ≈ 4,000 kg Crude Oil an hour.
- Per kg of Crude Oil: ~0.08 MWh through either the diesel or the fuel-oil route. Ice through an H2 generator gives
  ~0.03 MWh per kg, so oil is worth ~2.6x ice, paid for with the distillation step.
- All change in one place: the constants at the top of `make_mod.py`.

## Not tested yet (needs an in-game check)
- Whole mod is untested in game. All 93 models (23 blocks x 4 incl. build stages, + jerry can) were written and read back by
  the game's own model code without errors.
- Models have no custom collision shape, so blocks collide as their full box.
- Fuel Oil energy assumes the game's default reactor multiplier of 3600 (1 kg uranium = 1 MWh).
- Diesel Generator fuel use with the new gas (it keeps the hydrogen engine's fuel settings).
- The Catalytic Cracker also fits vanilla refineries' upgrade ports (the game can't limit an upgrade module to one block).
- The crude oil deposit uses base-game dark stone textures as a placeholder look.
- Crude Oil spawns in asteroids. On a planet it only appears once the planet's ore map lists `CrudeOil_01`.

## Greg's decisions on the idea list (2026-12-09)
Made: Catalytic Cracker, Diesel Jet Engine, Diesel Jerry Can (optional), own models for everything approved.
Plastic stays a plain component. Not making: pumpjack/derrick, asphalt blocks, silo, flare stack, plastic armor,
rubber track pads, incendiary ammo, lubricant.

## Rebuilding
1. Models: edit `models-src/design.py` (shapes) and push; workflow "Oil mod - build models" runs the design on GitHub,
   writes `mod/Models/*.mwm` with the game's exporter (`modelmaker/`) and commits them. Port positions come from the
   vanilla models listed in `models-src/probe-models.txt` (`models-probe/dummies.txt`).
2. Icons: `python3 models-src/design.py /tmp/gwm --icons models-src/icons` renders the build-menu icons.
3. `python3 mod-src/make_mod.py` writes `mod/Data`, `mod/Textures`, `thumb.jpg`, `metadata.mod`.
