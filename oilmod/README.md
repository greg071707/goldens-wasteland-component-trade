# GW Oil Industry (mod) — v0.1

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
| Fuel Oil | Ingot | Distillation | Oil Power Plant fuel |
| Bitumen | Ingot | Distillation | Nothing yet (asphalt blocks idea) |
| Naphtha | Ingot | Distillation | Plastic |
| Plastic | Component | Assembler, 3 Naphtha each | Diesel Pump, thrusters, power plants, generators |
| Diesel | Gas | Diesel Pump | Diesel Tanks, Thrusters, Generator |

## Blocks (18)
| Block | Grids / sizes | Cloned from | What's different |
|---|---|---|---|
| Oil Distillation Tower | large | Refinery | Only refines Crude Oil, 0.8 MW |
| Oil Field Still | large | Blast Furnace | Cheap early still: 0.5 speed, 75% yield |
| Diesel Pump | large, small | O2/H2 Generator | Refined Diesel → Diesel gas (50 L per kg); large uses 10 kg/s |
| Diesel Tank / Small Diesel Tank | large, small | Hydrogen tanks | Half the litres of hydrogen tanks (1.5x the energy) |
| Diesel Thruster / Large Diesel Thruster | large, small | Hydrogen thrusters | Burns Diesel, same thrust, 1/3 the litres, orange flame |
| Oil Power Plant / Large Oil Power Plant | large, small | Reactors | Burns Fuel Oil, same MW as reactors, no Reactor Components |
| Diesel Generator | large, small | Hydrogen engine | Burns Diesel, 2x hydrogen engine output (10 MW / 1 MW) |

## Balance numbers
- Diesel energy: 0.0047 MWh per litre (hydrogen 0.001556, so 3x).
- Fuel Oil: 0.25 MWh per kg (uranium 1 MWh). Large Oil Power Plant at full 300 MW burns 0.33 kg/s = 1,200 kg Fuel Oil
  an hour ≈ 4,000 kg Crude Oil an hour.
- Per kg of Crude Oil: ~0.08 MWh through either the diesel or the fuel-oil route. Ice through an H2 generator gives
  ~0.03 MWh per kg, so oil is worth ~2.6x ice, paid for with the distillation step.
- All change in one place: the constants at the top of `make_mod.py`.

## Not tested yet (needs an in-game check)
- Whole mod is untested in game. XML is well formed and every block is a retuned base-game definition.
- Fuel Oil energy assumes the game's default reactor multiplier of 3600 (1 kg uranium = 1 MWh).
- Diesel Generator fuel use with the new gas (it keeps the hydrogen engine's fuel settings).
- The crude oil deposit uses base-game dark stone textures as a placeholder look.
- Crude Oil spawns in asteroids. On a planet it only appears once the planet's ore map lists `CrudeOil_01`
  (the Season 4 planet mod needs that change). Admins can spawn Crude Oil from the admin menu to test.
- Models are base-game models (the tower looks like a refinery, the power plant like a reactor, etc.).

## Ideas for more blocks
1. **Oil Pumpjack / Derrick**: a drill-type block with its own model that sits on a deposit (custom model needed).
2. **Asphalt road blocks** using Bitumen (could live in Golden's Building Blocks next to the concrete).
3. **Crude Oil Silo**: big storage block that only takes oil items.
4. **Catalytic Cracker**: upgrade module for the tower that raises its diesel yield.
5. **Flare stack**: decorative burn-off chimney for oil bases.
6. **Diesel Jet Engine**: atmosphere-only thruster with high thrust that burns Diesel.
7. **Plastic armor**: light, cheap, weak armor blocks made from Plastic.
8. **Rubber track pads**: Plastic in the GW Tank Tracks recipes, tying tanks to oil.
9. **Fuel Oil incendiary ammo** for artillery/mortars.
10. **Diesel bottles** for refuelling small vehicles by hand.
11. **Lubricant** (another fraction) for a faster rotor/piston variant.
12. **Own models** for the tower, pump, power plant and thrusters, made with the same model maker as the tank tracks.

## Rebuilding
`python3 mod-src/make_mod.py` writes `mod/Data`, `mod/Textures`, `thumb.jpg`, `metadata.mod`.
