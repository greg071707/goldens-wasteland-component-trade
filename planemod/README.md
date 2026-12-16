# GW Plane Parts (decorative props, rotors and jets) v0.2

Space Engineers block mod, data only (no scripts), so it works on Xbox and PC and on crossplay servers.

**DECORATION ONLY: every block in this mod adds zero propulsion (1 newton, nothing you could ever notice) and uses
almost no power (0.000001 MW). Real thrusters still have to move your ship.** The jet exhaust flame does no damage.

## Blocks (small grid and large grid, 18 in all)

Every block takes **one block space** (1x1x1) on its grid. The model keeps its full size and reaches through the
blocks around it (it is only decoration). Collision and build space are just that one block.

| Block | Small grid size | Large grid size | Attach by |
|---|---|---|---|
| Propeller, 2 / 3 / 4 Blades | 2.4-2.6 m disc | 7.5-8 m disc | back of the housing (Front face) |
| Pusher Propeller | 2.4 m | 7.5 m | back of the housing (Back face) |
| Radial Engine with Propeller | 1.5 m cowl, 3 m prop | 2.5 m cowl, 6.5 m prop | firewall end |
| Helicopter Main Rotor (4 / 5 blades) | 9 m rotor | 26 m rotor | mast foot (sits on the roof) |
| Helicopter Tail Rotor | 1.6 m | 5 m | either end |
| Jet Engine (turbofan) | 1.5 x 3.5 m | 2.5 x 7.5 m | any of its four sides (block = nacelle centre) |
| VTOL Lift Fan | 1.5 m | 2.5 m | any of its four sides |

Propellers have no base plate: the housing meets the block face directly.
Find them in the G menu under **GW Plane Parts (Decor)**, or search "Decor".

## How the animation works

Each block is a thruster-type block that uses the game's own propeller system (the same one that spins the fan in a
vanilla atmospheric thruster), so it needs no script:

* On and nobody throttling its way: the blades turn slowly (idle speed).
* While there is throttle in its direction (W for a nose prop, climbing/hovering for a main rotor, dampeners
  holding the ship up count too), the blades spin up to full speed over a few seconds and slow back down when you let go.
* Jet engines: the intake fan spins up the same way, and the exhaust flame grows and shrinks with how much
  throttle you give (analog stick, thrust override slider).
* Like vanilla atmospheric thrusters they only spin up inside a planet's atmosphere.
* Point the block the same way you would point a thruster that pushes your ship forward (exhaust/airflow to the back).

The game's propeller system has two speeds (idle and full) with a smooth spin-up/spin-down between them; it does not
scale blade speed with the exact throttle percentage. A per-percent blade speed would need a script, and scripted mods
don't run for Xbox players. The jet flame does follow the exact throttle.

| Part | idle / full (turns per second) | spin up / down (s) |
|---|---|---|
| Propellers, radial | 0.5-0.6 / 4-4.5 | 3 / 5-6 |
| Main rotor | 0.9 / 2.2 | 6 / 10 |
| Tail rotor | 2.5 / 6 | 4 / 8 |
| Jet fan | 1.2 / 7 | 4 / 8 |
| Lift fan | 0.5 / 6 | 2 / 4 |

## Lag

* The spinning is done only on each player's own screen, never on the server (the game skips it on dedicated servers),
  and only within 150 m (small grid) / 400 m (large grid) of the camera.
* Golden's Wasteland's server plugin **GwDecoLimit** keeps at most 6 of these parts switched on per ship (a ship counts
  with its rotor/hinge/piston subgrids). Extra ones are switched off: they stay on the ship as decoration and just
  don't spin. `!decolimit info` shows the limit; admins: `!decolimit status | set <n> | on | off`.

## Build files

* `models-src/design.py` - all shapes (Python, uses oilmod/models-src/geom.py), icons
* `mod-src/make_mod.py` - block definitions, category, variant groups, thumbnail
* workflow "Plane parts mod - models and game code check" (planemod-build.yml) turns designs into .mwm with the
  game's exporter (oilmod/modelmaker) and decompiles the thruster code it relies on into `vanilla/decomp`.
* `../gwdecolimit/` - the server plugin; workflow "Build GwDecoLimit plugin".
