# The sea's look

The planet draws its sea as a cloud layer. Everything here is data only (no scripts), so it works on Xbox.

- `make_textures.py` paints the three looks (`tropical`, `storm`, `wasteland`). Original art, made from maths.
- `find_dry_cuts.py` finds where the sea needs holes over the planet's three dry pits (result: `dry_cuts.json`).
- `make_sea.py` builds the models and DDS textures.
- `build_planet.py <newest planet zip> out <look> <new zip>` does the whole job on a downloaded planet mod and checks it.
- `set_sea_look.py` puts the sea into the planet definition, and switches the look by name.

```
python -I make_textures.py paint 2048
python -I make_sea.py GW_SeaSphere_original.mwm paint out
python -I set_sea_look.py <planet mod>/Data/GW_PlanetGeneratorDefinitions.sbc tropical
```

Copy `out/Models` and `out/Textures` into the planet mod. `GW_SeaSphere_original.mwm` is the model with its first texture
coordinates; never feed `make_sea.py` its own output.

Limits, from the game: the surface is flat (painted waves, no rolling ones), it goes dark with the sun, and it fades out
in the last few metres in front of the player. A tunnel or shaft that crosses sea level shows a sheet of water there.
