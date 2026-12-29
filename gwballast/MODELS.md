# The Ballast Tank models (1.4)

Seven designs, each in four sizes (large and small grid, 1x1x1 and 3x3x3), with two distance models and two build stages.
A design changes only the look: lift, parts, PCU and mount points are those of the plain tank of the same size.

| Id part | Look | From real boats | Our own |
|---|---|---|---|
| (plain) | Tank in a carrying frame | nothing in particular | all of it |
| DE | Germany, Type VII | saddle tanks outside a round pressure hull, flooding openings below, vents on top with lever gear, high pressure air to blow them [1][2] | bottles outside the casing, places of the fittings |
| US | USA, fleet boat | full double hull, no Kingston valves, one row of half round limber holes along the foot of the superstructure, small holes at the deck edge [3][4] | places of the vents and pipes |
| UK | Britain, T class | saddle tanks, riveted plating on the early boats [5] | valve wheels on top of the tanks |
| SU | Soviet Union, double hull | tanks and air bottles between the inner and outer hull, black rubber tiles that fall off [6][7] | number and places of the bottles, hinged vent covers |
| JP | Japan, I-400 | two pressure hulls side by side (a lying figure eight), dark coat from the waterline to the bilge keel, two parallel cables along the deck edge [8] | bottles, keel, bilge webs |
| NL | Netherlands, Dolfijn | three pressure hulls in a triangle [9][10] | open frames at the sides, yellow bottles, where the ballast sits |

Sources: [1] uboatarchive.net/KTB/KTBNotesDiving.htm, [2] en.wikipedia.org/wiki/Saddle_tank_(submarine),
[3] en.wikipedia.org/wiki/Vent_(submarine), [4] pigboats.com (Gato visual guide),
[5] naval-encyclopedia.com/ww2/uk/triton-class-submersibles.php, [6] en.wikipedia.org/wiki/Submarine_hull,
[7] en.wikipedia.org/wiki/Kilo-class_submarine, [8] en.wikipedia.org/wiki/I-400-class_submarine,
[9] en.wikipedia.org/wiki/Dolfijn-class_submarine_(1959), [10] archive.navalsubleague.org/?p=1593

No plans or models of others were copied: every shape is written in `models-src/tanks.py`.

## Build

    cd models-src
    python3 design.py /tmp/gwm --icons /tmp/icons -j 4      # models as text, icons, checks that all stays inside the block
    python3 check_flicker.py /tmp/gwm <name>,...            # faces lying in the same place
    python3 ../tools/make_tank_looks.py /tmp/icons          # icons and block files

The workflow `ballast-models.yml` turns the text models into `mod/Models/GW_Ballast_*.mwm` with the game's own exporter
and takes doubled corners and padding out. A Space Ball block has no conveyor and no moving parts, so the
models have no ports and nothing on them turns; only the lamp follows the block's state.
