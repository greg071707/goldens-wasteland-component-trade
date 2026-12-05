# GW Multigrid Projector (Torch)

Golden's Wasteland build of **Multigrid Projector**: lets a projector build and repair blueprints
with subgrids (rotors, hinges, pistons, wheels, connectors), so mechs, turrets and articulated
ships can be printed in survival.

## Credits and license

- Original plugin: **Viktor Ferenczi**, [se-multigrid-projector](https://github.com/viktor-ferenczi/se-multigrid-projector)
  (MIT), with contributions from SpaceGT, mkaito and Pas2704.
- Torch port this is built from: **endslay3r**, [MultigridProjectorTorch](https://github.com/endslay3r/MultigridProjectorTorch)
  v1.7.0 (MIT), which carries Viktor's 1.0.2 to 1.0.7 fixes over to Torch and updates the
  game-version checks for SE 1.211.19.
- `LICENSE.txt` is the original MIT license and ships inside the plugin zip.

Viktor's current releases only load under Magnetar/Quasar; Torch support was dropped upstream,
which is why we build from the Torch fork.

## What we changed

- Own name and plugin GUID (`GW Multigrid Projector`, `bc62040b-504a-43c3-8196-d3e2a9104ab4`), so
  Torch's plugin updater can never swap it for an old public build.
- Project file rewritten to build in our GitHub Actions the same way as GwCleanup/GwTrade.
- CI check (`Verify/`): after building, it runs the plugin's own startup safety check against the
  freshly downloaded game DLLs and does a Harmony dry run. A green build means the plugin will
  load on the current game version; a red one means it would switch itself off.
- No gameplay code changes.

## What players get (crossplay notes)

- **Ship welders** (welder walls, printers) are run by the server, so they build every subgrid of
  the projection for **all players, Xbox included**. This is the main way to use it.
- **Hand welding:** a player's own game draws the hologram. Xbox and PC players without the client
  plugin only see the main grid's hologram, so they can hand weld the main grid only; subgrids
  appear as the welders build their rotor/hinge/piston heads. PC players with the client plugin
  (Pulsar) see and hand weld everything.
- Block limits, PCU limits and component checks are enforced by the server (from Viktor 1.0.5).

## Build

GitHub Actions workflow **Build GW Multigrid Projector plugin** builds on every push to
`multigrid-projector/**`. The artifact `GwMultigridProjector` is the plugin folder:
`manifest.xml`, `GwMultigridProjector.dll`, `0Harmony.dll`, `LICENSE.txt`.

## Install (only when Greg says go)

1. Qonzer File Manager: download a backup of the existing `Plugins/MultigridProjector/` folder,
   then remove it from `Plugins/`. **Two copies must never run at once**; they patch the same
   game code.
2. Create `Plugins/GwMultigridProjector/` and upload the four files from the artifact.
3. Restart. The log should show `Loaded server plugin` and no `Refusing to load` error.
4. Test: project a blueprint with a rotor turret onto a grid with a welder wall; check the
   subgrid gets built, as a PC player and as an Xbox player.

To go back: remove `Plugins/GwMultigridProjector/`, put the old folder back, restart.
