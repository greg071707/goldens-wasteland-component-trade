# GW planet ore layers (ore mod for the Season 4 planet)

`build_oremod.py` turns ore layers (`layers/*.json`) into one ore mod for the GW Wasteland Season 4 planet
(GWWastelandS4, mod.io 6577441). First layer: **Crude Oil** for the GW Oil Industry mod.

## Why layers
Space Engineers keeps one definition per planet, so two separate ore mods for the same planet replace each
other (only the higher one counts). To combine ore mods, each ore is a layer file here and the tool merges all
layers into one mod: every layer gets the next free ore value in the blue channel of the `*_mat.png` maps,
and the planet's own 11 ore mappings stay untouched. Adding an ore later = add a layer file, rebuild.

## Crude Oil layer (`layers/crude_oil.json`)
- Wells are 50 m radius cylinders, from the surface (Start 0) down 1,000 m (Depth 1000): `CrudeOil_01`.
- Seen on the surface: the well's surface material is also Crude Oil (a custom material, 3 m deep), so it shows
  as a dark patch and drops Crude Oil when drilled from the top.
- 24 oil fields with 3-6 wells each (250-700 m apart, about 100 wells), on flat ground (under 12 degrees),
  weighted to low ground like real oil basins, but above the lowest 20% of the planet (possible water),
  not on pond ice, radioactive glass, lava or mountain rock, 3 pixels clear of other ores, and away from face seams.
- Ore maps are 2048 px per cube face, so a well is drawn as the map pixels within 50 m of its centre
  (pixels are 28-59 m on a 120 km planet). The pixel size scales with the planet size: `--diameter`.

## Build
```
python3 oremod/build_oremod.py <unpacked planet mod> <out>/mod [--diameter 120000] [--version 0.1]
```
Writes `<out>/mod` (planet definition copy + heightmaps + edited material maps), `<out>/wells.csv`
(face, pixel, pixel size of every well) and `<out>/ore-preview.png`.

## Load order
Needs the planet mod and the GW Oil Industry mod (defines the CrudeOil_01 voxel material). Put this mod
**above** the planet mod in the mod list so its planet definition wins. It only changes ore placement on
newly generated or untouched voxels: already mined or edited terrain keeps what it had.
If the planet mod is updated, rebuild this mod from the new planet version.
