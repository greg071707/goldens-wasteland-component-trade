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
10. Torch's Plugins tab should list **GW Multigrid Projector v1.7.0-gw1**, and not the old one.

**Test in game** (10 minutes)
11. Load a blueprint with a rotor turret or hinge arm into a projector next to a welder wall.
12. PC player: the projector shows the subgrid holograms if you have the client plugin; welders
    build the rotor head and then the subgrid blocks.
13. Xbox player: same blueprint, welders only. The subgrid should get built even though the Xbox
    player only sees the main grid hologram.
14. Check the projector's block count goes down as subgrids get built, and the finished grid
    has its rotor/hinge attached (not floating free).

**Roll back** (if anything is wrong)
15. Stop the server, delete `Plugins/GwMultigridProjector/`, upload the backed-up
    `Plugins/MultigridProjector/` folder (and the old `.cfg` if you changed it), start.
