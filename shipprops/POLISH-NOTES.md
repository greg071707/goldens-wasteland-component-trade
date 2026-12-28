# Ship propellers: model polish pass

Models only (`models-src/design.py`). Thrust, power, components, subtype names (`make_mod.py`) and the 8 variant
groups are unchanged. All 153 models still pass the box check (rotor swept through a full turn included); the
largest is the Pump-Jet L7 at about 12.9k triangles (limit ~25k). New parts use only PaintedMetal*, Metal_Dull and
the existing materials.

## Shared parts (all designs that use them)

* **Blades**: rounded elliptic tips (chord tapers to ~3 % over the outer 22 % of the span) and two extra span
  sections bunched towards the tip, so the tips read as smooth curves instead of square cut-offs. The airfoil sections
  and thickness laws are unchanged. Chord is still normalised to each design's blade area ratio. The Cleaver keeps
  its square surface-piercing tip.
* **Hubs** (new `boss`): a revolved boss with a slight barrel, chamfered fore edge and a weld seam where it meets the
  cone nut (replaces the plain cylinder).
* **Stern tube**: one smooth revolved fairing (cosine-bulged outline) instead of three stacked cones, with a weld seam
  between the courses, a steel rope-guard collar over the hub joint (replaces the small lip disc), two zinc anodes
  on the flanks, and four corner bolts on the mounting flange as well as the bolt ring.
* New helpers: `seam` (weld bead ring), `anode` (chamfered zinc slab with two strap bolts), `flange_bolts`,
  `strut_root`, `boss`.

## Per design

* **Screw3 / Screw4 / Screw5 / Skew5 / TipRaked4 / Scimitar7**: rounded tips, new boss, new stern tube.
* **ScrewCP**: rounded tips and the new stern tube; the round CP hub and its bolted blade palms are unchanged.
* **Cleaver3**: new boss and stern tube; square tips kept on purpose.
* **Contra4**: both screws now spin (front set and its hub moved into the rotor, see the README). Both hubs use the
  new boss, and a steel shaft with a seam ring now fills the gap between them (it used to be open air between a
  still hub and a turning one). Cleaned up the front set's skew expression (`-sk*f**1.7*0 + sk*f**1.7` became
  `sk*f**1.7`, same value).
* **Kort4**: new boss, rounded tips, two weld seams round the nozzle shell, anodes on both nozzle flanks, chamfered
  headbox.
* **PumpJet**: weld seams round the shroud and anodes on both flanks (rotor and stators unchanged apart from the
  shared blade tip rounding).
* **ZDrive**: bolted top flange, flared strut root bracket under the slewing ring, new boss, seams on the gear pod and
  nozzle, anodes on the gear pod.
* **Azipod**: bolted top flange, flared strut root bracket, weld seams on the motor pod casing, anodes low on the pod
  flanks, seam ring at the spinner joint.
* **Tunnel**: proper grating at both ends: flat vertical bars, round cross bars just inside them, and a dark frame
  ring in the mouth (replaces the bars and single cross bar). Rounded tips on the rotor.
* **RimDrive**: weld seams on the ring, corner gusset plates with bolts on the back frame.
* **VoithSchneider**: weld seam under the steel recess ring.
* **PaddleWheel**: corner bolts on both side flanges.

## Not done

* Icons in `models-src/icons` were not regenerated (they are binary and would not carry in a text patch). Regenerate
  with `python3 design.py <out> --icons models-src/icons -j 4` after applying.
* `.mwm` files in `mod/Models` are rebuilt by the "Ship propellers mod - models" workflow, not here.
* `oilmod/models-src/design_kit.py` is not in this clone; the detail style follows `geom.py` and the existing
  helpers instead.

# 0.3: smooth surfaces, versions for a distance

* **Smooth normals** (`smooth_normals`): surfaces meeting at less than 42 degrees are shaded as one round surface, so
  hubs, nozzles and blades no longer show flat strips. Real edges stay sharp.
* **No flickering faces**: 543 pairs of faces lay exactly in the same plane (seams, flanges, straps); now 0.
* **LOD1 and LOD2** for every block and every rotor, built by the same code with fewer sides (`DETAIL` 1 and 2) and
  without bolts, seams and anodes. No edge collapse, so nothing folds.
* **Round blade tips**: evenly turned stations over the last 22 % of the blade instead of a cut corner.
* **Tunnel**: edge frame, ribs, hatches, anodes, bolted mouth rings and corner plates on the housing.
* **RimDrive**: wide bolted ring with webs, feet, a power box and cables.
* **VoithSchneider**: the blades are rooted in the rotor plate. **PaddleWheel**: the arch ends inside its rail.
* Icons: no coloured dots along the edges any more (`save_icon` in `make_mod.py`).
* Checked on the written files, back faces culled as in the game: six angles of every design, the simpler versions,
  and the box check for all 153 models with the rotor turning.
