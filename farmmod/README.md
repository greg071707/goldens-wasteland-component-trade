# GW Auto Farm (mod) — v0.1

An automatic farm block for Golden's Wasteland. Data-only mod (no scripts), so it works on Xbox and PC.
Build menu: **GW Farming** → **Auto Farm** (large grid, 1x1x1, own model: planter bed with a robot gantry).

## How players use it
1. Build an Auto Farm and connect it to cargo with a conveyor (ports on the **bottom** and the **back**, where the
   machinery panel is).
2. Put seeds and ice in that cargo. Seeds come from the vanilla Food Processor (Garden tab: 1 crop -> 1 seed).
3. Open the Auto Farm's production tab, queue the crop you want, and turn on **Repeat**.
4. Done: it plants a seed, grows it, harvests it into its output and pushes the crops to cargo, then plants the
   next seed, for as long as it has seeds, ice and power. No player needed.

## Balance (slower than vanilla farming)
| Crop | Vanilla Farm Plot | Auto Farm | Ice per seed | Vanilla crops/hour | Auto crops/hour |
|---|---|---|---|---|---|
| Mushrooms | 12 min, 2-3 crops | 18 min, 2 crops | 9 kg | 12.5 | 6.7 |
| Vegetables | 20 min, 2-3 crops | 30 min, 2 crops | 15 kg | 7.5 | 4.0 |
| Grain | 30 min, 2-3 crops | 45 min, 2 crops | 22.5 kg | 5.0 | 2.7 |
| Fruit | 35 min, 2-3 crops | 52.5 min, 2 crops | 26.2 kg | 4.3 | 2.3 |

- Vanilla numbers come from the game files: FarmPlot PlantGrowthMinutes 20 x each seed's GrowthTimeMultiplier,
  crops = Random.Next(2, 4) = 2 or 3 (decompiled MyFarmPlotLogic). Vanilla per hour assumes someone replants instantly.
- Each Auto Farm makes about 53% of what a tended Farm Plot makes. 1 seed is used per harvest, like vanilla.
- Power: 0.05 MW while growing, 0.002 MW idle.
- Timing is in real minutes **on our server**: the world runs assemblers at AssemblerSpeedMultiplier 18, so the block's
  AssemblySpeed is 1/18 (decompiled MyAssembler: time = blueprint seconds / (world multiplier x AssemblySpeed)).
  If the world setting changes, change `SERVER_SPEED` in `mod-src/make_mod.py` and rebuild.
- `IgnoreEfficiencyMultiplier` is on, so inputs are exactly 1 seed + the ice whatever the world's assembler efficiency
  (ours is 6, which would otherwise make seeds and ice 6x cheaper). `EnableDisassembly` is off, so crops can't be
  disassembled back into seeds and ice. Both flags are the ones the vanilla Food Processor uses.
- All numbers are constants at the top of `mod-src/make_mod.py`.

## Build
1. Model: edit `models-src/design.py` and push to branch `farm-mod`; workflow "Farm mod - vanilla data and models"
   writes `mod/Models/*.mwm` with the game's own exporter (reuses `oilmod/modelmaker` and `oilmod/models-src/geom.py`).
   Icon: `python3 models-src/design.py /tmp/gwm --icons models-src/icons`.
2. `python3 mod-src/make_mod.py` writes the SBC files, icon, thumbnail and metadata into `mod/`.

## Not tested yet (needs an in-game check)
- Whole mod is untested in game.
- Crops use the base-game pine foliage material on crossed cards; they may look like small pine bushes.
- Model has no custom collision shape (collides as a full box) and no LODs.
- Conveyor port dummies are placed by our script (bottom and back face centres).
