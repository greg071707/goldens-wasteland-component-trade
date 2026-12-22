# GW Oil Industry 0.11: modular Marine Diesel Engine + three style sets

Done for `TASK-marine-modular.md`, on top of the 0.10 polish commit. Space Engineers mod only, data-only (no scripts) so it
stays Xbox-safe. Same rules as the polish:
- the winding rules in `write_gwm` are untouched;
- no DECAL_CUTOUT atlas materials or Doodads;
- every new model is z-fighting checked.

The one-piece V16 (`GWMarineEngineLarge/Small`) is unchanged and still in the game. The modular family is new blocks next
to it, so existing grids keep working.

## 1. The family (large and small grid, like the V16)

| Block | Subtype (large / small) | Cells | What it is |
|---|---|---|---|
| Marine Engine Front End | `GWMarineFrontLarge` / `GWMarineFrontSmall` | 3x4x1 | Gear case with torsional damper and crank pulley, belt drive to the alternator (with fan) and water pump, flyball governor, twin turbochargers in the V, fuel inlet ports (bottom + both sides), control panel with the terminal |
| Marine Engine Middle Section | `GWMarineMidLarge` / `GWMarineMidSmall` | 3x4x2 | A V8 slice: 4 cylinders a bank at 1.25 m pitch with heads, injectors, crossheads, piston rods and connecting rods (move), camshaft (turns), crankcase doors |
| Marine Engine Back End | `GWMarineBackLarge` / `GWMarineBackSmall` | 3x4x1 | Flywheel (turns), output shaft with the flange port, charge-air cooler with two fans (turn), roof nameplate and beacons |

- **One continuous engine.** Front End + Middle + Middle + Back End is 3x4x6, the size of the V16, and reads as one
  engine. Every piece builds its outside from the same cross-section code (`m_low` and `m_banks` in
  `design_marine.py`), so these line up exactly at every joint:
  - bedplate, sump and crankcase profile;
  - bank frames, cylinder blocks, rocker covers;
  - exhaust manifolds, fuel rails, charge-air mains;
  - cam trough, walkways, edge trim, handrails.

  Parts that cross a joint stop 6 mm short of it (6 mm on the finished block on both grids). Each joint shows a pair of
  bolted joint flanges, like the split line of a real built-up engine, and no face lies in the port plane.

  The cylinder pitch is the same across joints: a middle section's first and last cylinders sit half a pitch from its
  ends. The banks start and end with end plates in the end pieces.
- **Ports line up.** Every joint face has the same two large ports:
  - the **shaft port** on the crank axis (centre cell, 2nd row, y = -1.25 m);
  - a **conveyor port** under it (centre cell, bottom row).

  Middle sections have them on both ends, the Front End on its back, the Back End on its front. Blocks placed in a row
  on the same floor connect through both. The Front End also has the V16's three fuel inlets (bottom and both sides).
  The Back End has the output shaft port on its back face, at the same height as the V16's, so the Shaft Generator and
  the Drive Shafts fit it exactly as before.
- **Shaft direction.** Every turning part spins about block +Z:
  - damper, alternator, water pump, turbochargers;
  - camshaft, flywheel, cooler fans.

  The governor is the exception: it turns about the vertical, as on the V16. Each piece carries yellow arrows on both
  crankcase sides above the walkway, pointing to +Z, i.e. to the Back End and the output flange. With all arrows
  pointing the same way, the whole line turns the same way, and so does a Drive Shaft or Shaft Generator laid with its
  arrows pointing away from the engine (the 0.10 rule).
- **Radial menu.** The six blocks are one BlockVariantGroup, "Modular Marine Diesel Engine" (`GWMarineModular`), one
  G-menu slot.

## 2. Game behaviour (decisions)

- All three pieces are HydrogenEngine-type blocks: the only type that moves parts without scripts, and it takes gas over
  conveyor ports.
- **Middle Section** burns Shaft Power (the Fuel Oil Heater's output gas) and makes electricity itself:
  - 150 MW large / 7.5 MW small: half a V16 + Shaft Generator each;
  - 1 L of Shaft Power per MW-second, the same as the Shaft Generator (`FuelProductionToCapacityMultiplier` 1);
  - 10 s of buffer;
  - the V16's sound;
  - the crossheads move with a V8 firing pattern: `PistonL0-3`, `PistonR0-3`, offsets 0, ½, ¼, ¾ on the left bank and
    the right bank one eighth later.
- **Front End and Back End** keep a token output (0.01 MW large / 0.001 MW small) so their parts turn while shaft power
  flows. They make no engine sound of their own: the sections are the loud part.
- **Shaft power passes through everything.** Every port of a block is on the same conveyor network, so the heated fuel
  goes in at the Front End, through all the sections and out of the Back End's flange, like gas through conveyors.
  Sections take what they burn; the rest goes on to Drive Shafts or a Shaft Generator on the flange.
- **Balance per engine length is the V16's:**
  - Front + 2 Middles + Back is the V16's size and gives 300 MW large / 15 MW small. That is the V16 + Shaft Generator
    output, from the same fuel: 1 L of Shaft Power per MW-second either way, so a kg of Fuel Oil still makes 0.25 MWh
    whatever burns it.
  - One Fuel Oil Heater feeds two sections at full load, the same as one V16.
  - Longer engines give more power but need more heaters.
  - A Shaft Generator on the flange can only use what the sections leave, so nothing is doubled.
- **Build cost:**
  - a Middle Section is about 40% of a V16's components;
  - each end about 15%;
  - a V16-sized modular engine costs about 110% of a V16 (it has more casing).
- **Ladders and catwalks are game blocks, not part of the models** (see 3).

## 3. Catwalks and the ladder

- **Deck height.** The vanilla Steel Catwalk (`LargeSteelCatwalk`, `vanilla/CubeBlocks/CubeBlocks_Interiors.sbc`) has
  its deck in the bottom of its cell: side mount points `EndY 0.1`, i.e. the bottom 0.25 m. The engine's decks match:
  - the top of the grating is 0.25 m above the bottom of the 2nd cell row (y = -2.25 m in block space, 2.75 m above the
    engine's floor);
  - on small grid: 0.05 m above the bottom of its 2nd row.
- **Deck position.**
  - Each side has one deck on the outer half of the outer cell column. A Decorative Pack half catwalk (`CatwalkHalf`)
    covers the same half.
  - The decks run the full length of every piece and stop 6 mm short of the joints, so the walkway is continuous along
    the engine.
  - The outer edge is open, with only a flush yellow edge strip and no railing.
- **What a player can place:**
  - a vanilla full catwalk, or a half catwalk, beside the engine in the 2nd row: walk straight across;
  - a catwalk or half catwalk in front of the Front End or behind the Back End in the outer columns: walk straight on
    along the engine.

  The handrail is on the engine side of the deck, out of the way.
- **Headroom.** Over the outer half cell (x from 2.5 m out) nothing hangs lower than 2 m above the deck in any style.
  The style B hood sill comes down to 1.9 m only right at the crankcase edge, and the exhaust manifolds sit well higher.
- **GW Caged Ladder.** One GW Caged Ladder placed against the engine side, in the bottom row next to a Middle Section or
  the Back End, climbs the 2.5 m to the deck: its top is 0.25 m below the deck top, a normal step. The engine sides
  take mount points on every face, as before. Don't put the ladder on the Front End's sides: the fuel inlet ports are
  there.

## 4. Three style sets (`MARINE_STYLE` in `oilmod/models-src/design_marine.py`)

Pictures of each set assembled (Front End + 2 Middle Sections + Back End): `~/Downloads/gw-oil-mod-styles/style-A.png`,
`style-B.png`, `style-C.png`. Make them again with `python3 design.py --marine-styles <dir>`.

- **A: Classic heavy marine diesel (default, in the mod now).** The V16 look refined into sections:
  - player-colourable castings, dark rocker covers and exhaust manifolds;
  - exposed crossheads with bright guides, cylinder heads with bolt rings, injectors and fuel lines;
  - bolted crankcase doors with handrails, joint flanges, soot-black exhaust stacks on the turbochargers;
  - yellow handrails and edge strips.
- **B: Modern enclosed power module.** A sealed hood over both banks:
  - sloped sills, straight side walls, roof slopes with louvres, a flat top with a spine light strip;
  - clean trim bands and green light strips along the top edges;
  - a status screen per section;
  - inspection windows over every cylinder, through which you see the crossheads move;
  - clean painted crankcase doors;
  - the governor under a glass dome, the turbochargers poking out of the hood front;
  - only the frames and crossheads are built under the hood, so B is the lightest set.
- **C: Wasteland rig.** Same engine, lived-in:
  - scratched paint, worn frames, soot-black exhaust manifolds with heat-wrap bands;
  - stub exhaust stacks with blackened tips and flap caps on both banks and the back end;
  - rivet rows on the crankcase, cylinder blocks and rocker covers;
  - riveted patch plates between the doors, odd yellow spare doors;
  - service pipes and a rubber hose run along both sides on clamps;
  - plain soot turbo stacks.

**Switching (one setting):** set `MARINE_STYLE = "B"` (or `"C"`) at the top of `design_marine.py` and push. The model
build writes the same block models in that style; the block ids, sbc and recipes don't change. For one local run without
editing: `GWOIL_MARINE_STYLE=B python3 design.py ...`. Then re-render the icons (`--icons models-src/icons`) and run
`make_mod.py` so the build-menu icons match.

**Triangles (main model; the moving parts come on top, as for the V16):**

| Style | Front End | Middle Section | Back End | Front + 2 Middles + Back (large) |
|---|---|---|---|---|
| A (large / small) | 10,236 / 10,140 | 10,364 / 10,364 | 8,776 / 7,264 | 39,740 (V16: 50,524) |
| B (large / small) | 9,172 / 9,076 | 8,296 / 8,296 | 8,792 / 7,280 | 34,556 |
| C (large / small) | 11,172 / 10,644 | 16,476 / 12,480 | 9,896 / 7,952 | 54,020 |

Every block stays far under the V16 on its own, and the LOD step (`make_lods.py`) covers them like every other model.

## 5. No blinking

- `check_coplanar.py` on all six new block models and their build stages: **0 problems** in every style. Each style was
  built with `GWOIL_MARINE_STYLE=A/B/C design.py ... --only GWMarine...` and checked: A 0, B 0, C 0 (24 files each).
- `geom.separate()` handles the few touching faces left in the new pieces as for every other model.
- Fixes on the way:
  - **joint gap on small grid:** the joint gap is now scaled, so it is 6 mm on the small-grid blocks too, not 1.2 mm;
  - **bank end plates** in the end pieces now sit fully past the end of the bank (they half overlapped the bank
    frame);
  - **`design.py` counts with a margin:** it counts the fights left on the finished meshes with a 4.2 mm margin, a
    little over the checker's 3.95 mm, because the written file rounds vertices and could tip a pair sitting at
    3.9 mm.
  - **0.10 leftovers:** with this, the 0.10 leftovers listed in `POLISH-NOTES.md` (17 pairs in 4 small-grid files)
    drop to 1 when those models are rebuilt: Shaft Generator, small, a 3.8 mm pair of two near-black trims at
    (0.12, 0.66, -0.10).

## Files

- `oilmod/models-src/design_marine.py` (new): the family, the three styles, `marine_assembly()` and
  `marine_style_previews()`.
- `oilmod/models-src/design.py`:
  - loads `design_marine.py`;
  - `--marine-styles <dir>` renders the style pictures;
  - the fight count after each separation round has a 4.2 mm margin.
- `oilmod/mod-src/make_mod.py`:
  - `marine_section()` (hydrogen-engine settings for the sections and ends);
  - the six blocks, the descriptions (build order, arrows, catwalks, ladder) and the components;
  - the `GWMarineModular` variant group, the V16 sound on the middle sections;
  - mod version 0.11.
- `oilmod/models-src/icons/GWMarine{Front,Mid,Back}{Large,Small}.png` (new build-menu icons, style A), `mod/Data`,
  `mod/Textures` regenerated.
- `oilmod/README.md`: block table, balance, not-tested list, 0.11 section.

## Not checked (needs the game)

- Gas pass-through and power from a row of hydrogen-engine blocks: the same mechanism the V16 and the Drive Shafts
  already rely on (0.4 / 0.5), here with real output on the middle sections.
- Exact deck height against the catwalk models: taken from the catwalk mount points, not from the catwalk mesh, so it
  may be a few cm off. A step that small is walkable.
- The V8 piston pattern on the middle sections uses the same naming as the V16 (`PistonL*`, `PistonR*`, offsets in that
  order).

## 0.12: full V16 blocks (Greg, 2026-12-22)

Greg wanted whole engines that link, not slices. The three blocks keep the 0.11 ids but each is now a full working V16
built from the sections above (`marine_v16` in `models-src/design_marine.py`):

| Block | Id | Size | Built from | Ports |
|---|---|---|---|---|
| Marine V16 Engine (Front End) | `GWMarineFrontLarge` / `Small` | 3x4x5 | front + 2 middles | fuel inlets bottom + sides; shaft + conveyor at the back |
| Marine V16 Engine (Link) | `GWMarineMidLarge` / `Small` | 3x4x4 | 2 middles | shaft + conveyor on both ends |
| Marine V16 Engine (Back End) | `GWMarineBackLarge` / `Small` | 3x4x5 | 2 middles + back | shaft + conveyor at the front; output shaft flange at the back |

Each makes 300 MW large / 15 MW small. Inside a block the section joints get a shaft coupling and a conveyor duct
instead of ports. Pistons are PistonL0-7 / PistonR0-7 with the one-piece V16 firing order; camshafts Camshaft, Camshaft2.
