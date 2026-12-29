# The base sea

The planet draws its sea as a cloud layer. Everything here is data only (no scripts), so it works on Xbox. The moving
waves that ships rock on lie on top of it; they are in `../waves` and belong to the Ballast Tank mod.

The sea is one smooth ball without edges, drawn as three cloud layers that lie in the same place, one over the other:

| Sheet | What it shows |
|---|---|
| `GW_SeaSphere` (tones) | the whole planet's sea in one picture: sand in the shallows, then green, then dark. All there is far away |
| `GW_SeaWaves` | swells with wind ripples over deep water. They vanish by themselves where they would be smaller than a few pixels |
| `GW_SeaCoast` | the same swells in sixteen steps from sand to deep water, cut along the lines of equal colour |

- `sea_layout.py` holds what the other tools share: how the ball is cut into cells, the colours by depth, the planet's
  height maps and the colours of its ground.
- `make_round_sea.py` builds the three models, with holes over the planet's three dry pits, and checks them. The plugin
  reads `GW_SeaSphere` to know where the drawn water lies.
- `paint_round_sea.py` paints their pictures. Original art, made from maths and from the real depth at every shore.
- `make_haze.py` writes the haze under water: 78 steps from the surface into the dark, for ten kinds of view, as weather
  definitions (`ZGwHaze_*`). They never show by themselves: the plugin (1.7 or newer) gives every player under water the
  one for his depth. Without the plugin there is no haze and nothing else changes. `build_planet.py` runs it, because the
  strength of the haze depends on the planet's air.
- `set_round_sea.py` puts the three layers into the planet definition.
- `build_planet.py` does all of it to a downloaded planet mod, adds the ownership notice and checks the result.
- `find_dry_cuts.py` holds the places of the three dry pits.

```
python -I make_round_sea.py ../planetdata out
python -I paint_round_sea.py ../planetdata out
python -I build_planet.py <newest planet zip> out <new zip> <new version>
```

Always start from the newest planet that is live: other people work on it too. `../planetdata` has to hold the maps of that
same planet. `build_planet.py` stops when they differ: put the new ones there and run the first two tools again.

Planet 1.9 had the round ball with one painted picture. Its bright net of lines looked like the bottom of a clear pool, and
far out the back of the ball was drawn over the front. The three sheets are sorted so that the front always wins.

Before planet 1.9 the sea was the game's own cloud ball: 4,000 flat plates of up to 5.9 km (`GW_SeaSphere_original.mwm`,
`make_sea.py`, `make_textures.py`, `set_sea_look.py`). Their edges were a hard line on the water, the sea between them lay
up to 149 m too low, and the far foam layer made white blotches. These tools are kept to look things up; nothing
uses them any more.

Limits, from the game: this sea alone is flat, it goes dark with the sun, and it fades out in the last few metres in
front of the player (the waves do not). A tunnel or shaft that crosses sea level shows a sheet of water there.
