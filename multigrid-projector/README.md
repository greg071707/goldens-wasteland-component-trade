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
- No changes to the projection code itself.
- **gw3:** fixes projections not welding with ship welders and mod welders (gw1/gw2 refused every server-side build as if it were a client RPC). Same fix as upstream v1.7.1.
- **gw2:** `!mgp` chat commands that load a full multigrid blueprint on the server (see below).

## What players get (crossplay notes)

- **Why picking a blueprint in the projector gives only the largest grid:** the game itself, on the
  player's PC or Xbox, keeps only the largest grid of a blueprint and sends just that to the
  server (`MyProjectorBase.InitFromObjectBuilder`, client side, shows the "multiple grids"
  warning). A server plugin never sees the other grids. Only PC players with the client plugin
  (Pulsar) send the full blueprint.
- **Fix for everyone else (gw2):** the server loads the full blueprint itself with a chat command,
  then sends it to every player the way the game does:
  - `!mgp copy "ship name" ["projector name"]` copies a ship you own, with every rotor, hinge and
    piston subgrid, into your projector. Works on Xbox.
  - `!mgp list` and `!mgp load "blueprint" ["projector name"]` load a blueprint file that Greg
    put on the server: `Instance/MultigridBlueprints/<name>/bp.sbc` (the folder a PC blueprint is
    saved in) or `Instance/MultigridBlueprints/<name>.sbc`.
  - `!mgp help` prints these. Without a projector name, the nearest projector you can use within
    15 m is used. It must be on, powered and have no blueprint loaded.
- **Ship welders** (welder walls, printers) are run by the server, so once the full blueprint is
  loaded they build every subgrid for **all players, Xbox included**.
- **Hand welding:** players without the client plugin can hand weld the main grid only. Use ship
  welders for subgrids.
- Block limits, PCU limits and component checks are enforced by the server (from Viktor 1.0.5).
  Scripts in programmable blocks are removed from loaded blueprints for players who may not use
  scripts, like the game does.

## Build

GitHub Actions workflow **Build GW Multigrid Projector plugin** builds on every push to
`multigrid-projector/**`. The artifact `GwMultigridProjector` is the plugin folder:
`manifest.xml`, `GwMultigridProjector.dll`, `0Harmony.dll`, `LICENSE.txt`.

## Install (only when Greg says go)

About 10 minutes plus a restart. Do it when few players are on.

**Get the files**
1. GitHub > Actions > "Build GW Multigrid Projector plugin" > newest green run on branch
   `multigrid-projector` > Artifacts > **GwMultigridProjector**. Unzip it. You should have 4 files:
   `manifest.xml`, `GwMultigridProjector.dll`, `0Harmony.dll`, `LICENSE.txt`.

**Back up the old plugin (Qonzer File Manager)**
2. Stop the server.
3. Download the whole `Plugins/MultigridProjector/` folder to your PC and keep it. Also download
   `Instance/MultigridProjector.cfg` if it exists (old settings).
4. Delete `Plugins/MultigridProjector/` from the server. **Two copies must never run at once**;
   they patch the same game code. Also check `Plugins/` has no loose `MultigridProjector*.zip` or `.dll`.

**Install ours**
5. Create `Plugins/GwMultigridProjector/` and upload the 4 files into it.
6. Leave `Instance/MultigridProjector.cfg` where it is. Ours reads the same file name; if it is
   missing, defaults are used (welding in voxels on, no projection PCU limit).
7. Start the server.

**Check the log** (Torch log, search "Multigrid" or "Config loaded")
8. Good: `Config loaded from ...MultigridProjector.cfg` then `Loaded server plugin`.
9. Bad: `Disabled the plugin due to potentially incompatible code changes`. The plugin stays off
   and nothing else breaks; send me the lines under it.
10. Torch's Plugins tab should list **GW Multigrid Projector v1.7.0-gw3**, and not the old one.

**Test in game** (10 minutes)
11. Build or find a small ship with a rotor or hinge subgrid, named e.g. `MGP Test`.
12. Stand next to a projector (on, powered, no blueprint) by a welder wall and type
    `!mgp copy "MGP Test"`. The reply should say `2 grids` (or more). The Torch log shows
    `loaded ship "MGP Test" ... grids`.
13. Xbox player: welders build the main grid, the rotor head, then the subgrid blocks.
14. Check the finished subgrid is attached to its rotor/hinge (not floating free) and the
    projector's block count goes down as subgrids get built.

**Roll back** (if anything is wrong)
15. Stop the server, delete `Plugins/GwMultigridProjector/`, upload the backed-up
    `Plugins/MultigridProjector/` folder (and the old `.cfg` if you changed it), start.
