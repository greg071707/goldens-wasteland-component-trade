# The base sea

The planet draws its sea as a cloud layer. Everything here is data only (no scripts), so it works on Xbox. The moving
waves that ships rock on lie on top of it; they are in `../waves` and belong to the Ballast Tank mod.

- `make_round_sea.py` builds the model: a smooth ball without edges, with holes over the planet's three dry pits.
- `paint_round_sea.py` paints its picture. Original art, made from maths. Its colour is matched to the waves seen from
  far away, so nobody sees where the waves end (12 km out).
- `set_round_sea.py` puts the sea into the planet definition.
- `build_planet.py` does the last step on a downloaded planet mod and checks the result. `build_planet.js` does the same
  in a browser page.
- `find_dry_cuts.py` holds the places of the three dry pits.

```
python -I make_round_sea.py ../planetdata out/Models/GW/GW_SeaSphere.mwm
python paint_round_sea.py out storm
python -I build_planet.py <newest planet zip> out <new zip> <new version>
```

The look that is live is `storm` (Heavy weather, steel grey). `ocean` and `lagoon` work the same way; the waves of the
Ballast Tank mod must then be built with the same look (`../waves/build.py`).

Before planet 1.9 the sea was the game's own cloud ball: 4,000 flat plates of up to 5.9 km (`GW_SeaSphere_original.mwm`,
`make_sea.py`, `make_textures.py`, `set_sea_look.py`). Their edges were a hard line on the water, the sea between them lay
up to 149 m too low, and the far foam layer made white blotches. These tools are kept to look things up; planet 1.9 does
not use them.

Limits, from the game: this sea alone is flat, it goes dark with the sun, and it fades out in the last few metres in
front of the player (the waves do not). A tunnel or shaft that crosses sea level shows a sheet of water there.
