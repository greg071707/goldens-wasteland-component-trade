# GW plugin bundles

The server's 23 Golden's Wasteland plugins, merged into **5 Torch plugins**. Each bundle runs its old plugins as
modules inside one plugin, so they share work instead of each doing it alone:

- **One world scan per tick.** Before, ~15 plugins each walked the whole entity list and the player list on their
  own timers. Now the first module to ask in a tick builds the list and every other module (in any GW bundle) reuses it.
- **Grids kept live.** "All grids" is a set the game updates as grids spawn and despawn, so asking for it is free.
- **Staggered timers.** Every module gets a start offset, so their once-a-second jobs don't all land on the same tick.
- **Patches only for modules that are on.** A switched-off module adds no game patches and no chat commands.
- **One loop, timed.** The bundle calls each module in turn, times it, and keeps one module's crash from stopping the others.
  `!gwadmin status` (and the other bundles) shows every module's average and peak ms per tick.

| Bundle | Modules (on the live server) | Also included, off until switched on |
|---|---|---|
| **GwAdmin** – staff tools, security, server health | AltitudeGunLock, GregsFixButton, GwOfflineProtection 2.0.4, GwPerfMonitor, GwNoSpacePod, FixBadNames, GwSetOwner, WastelandTools | GwAntiCheat, GwAdminBlocks, GwCleanup, GwDecoLimit, GwConcreteConvert |
| **GwCommunity** – players, economy, events | GwTrade, GwConquest, KillFeed, JoinLeaveNotifier, GwRaidTargets, GwRemote | GwStore, GwFactionIcons 1.1, GwLiveMap, GwMusic |
| **GwCombat** – weapons, missiles, infantry | GwWarheads, GwMissileSpeed, InterceptorCoordinator, GwGore, GwCollision, GwInfantry 1.12.0 | GwHacking, GwArmor |
| **GwVehicles** | GwTracks, GwAiWheels, GwMultigridProjector (`!mgp`) | GwInstantProjector (`!print`), GwCrashStop 2.0, GwWheelStow 0.3.2 |
| **GwWorld** | GwSolarNight | GwWater 1.3.1, GwCaves, GwVoxelRefill, GwSpiders (Season 4) |

**Not merged** (third-party, not ours to change, keep them as they are): Concealment, CrunchUtils, Essentials,
EOS Limit Bypass (Keen-Crossplay-Bypass), Performance-Improvements, Profiler, SE-Discord-Bridge, and the GW Multigrid
Projector fork (it ships its own Harmony and stays separate). `GW Cleanup` (empty) and `GwConcreteSwap` (disabled) were
not running, so they stay off.

## Which modules switch on

Each bundle reads `Instance/<Bundle>.json`, a list of its modules set on or off. The package ships these files
already filled in: the 23 plugins the live server ran are **on**, everything else is **off**. Upload them with the
bundles and the bundles do exactly what the server did before, even on a wiped server.

If a bundle starts with no `<Bundle>.json`, it writes one and switches a module on only if the server already ran it
(its old folder is in `Plugins/` or its config file is in `Instance/`).

Change it any time with `!gwadmin on <Module>` / `!gwadmin off <Module>` (same for `!gwcommunity`, `!gwcombat`,
`!gwvehicles`, `!gwworld`), or edit the json, then restart.

Every module uses the same config and state file names as the old plugin, in `Instance/`. If those files are there,
no settings are lost. If they aren't (wiped server), each module makes fresh default files on first start.

## Install (server stopped)

1. Unzip **GW-Plugin-Bundles-1.0.0.zip**. It has `Plugins/` (5 folders: `manifest.xml` + `<Bundle>.dll` each) and
   `Instance/` (the 5 `<Bundle>.json` on/off lists).
2. In the Qonzer File Manager, upload the 5 folders into `Plugins/` and the 5 json files into `Instance/`.
3. **Old settings (optional, recommended after a wipe):** `GW-old-plugin-settings-2026-12-20.zip` (in the project files, not on GitHub, because it holds tokens) has all of these from the 2026-12-20 backup: unzip it and upload its `Instance/` files. To keep the old plugins' settings and saved data (kill stats,
   conquest points, offline-protection state, trade bills, infantry squads...), upload the old config files from the
   backup into `Instance/` too: AltitudeGunLock.cfg, GwAiWheels.xml, GwCollision.xml, GwConquest.xml, GwGore.xml,
   GwInfantry.json, GwInfantryState.json, GwMissileSpeed.xml, GwOfflineProtection.json, GwOfflineProtection.state.json,
   GwRaidTargets.cfg, GwSolarNight.xml, GwTracks.json, GwTracks-tanks.json, GwTrade.json, GwTradePaid.json,
   GwWarheads.xml, InterceptorCoordinator.cfg, KillFeed.cfg, KillFeedStats.xml, WastelandTools.*.txt, StarterCrate.*,
   StarterRover.*, StarterKit.*, Food.claims.txt, and the GwNoSpacePod / GwPerfMonitor folders. Skip any you want reset
   for a new season.
4. If the old plugin folders are still in `Plugins/`, move them out (AltitudeGunLock, Collison update, GregFix, GW Gore,
   GW Interceptor, GW ore, GW Raidtarget, GW Remote, GW Tracks, GW Warheads, GwAiwheels, GWConquest point, GWInfantry,
   GWmissilespeed, GwNoSpacePod, GwOfflineProtection, GwPerfMonitor, GwTrade, HOTFIX, JoinLeaveNotifier, KillFeed,
   Owner, WastelandTools). If one is left, the bundle sees it, leaves that module to the old copy and logs a warning,
   so nothing runs twice.
5. Put back the third-party plugins you still want (they are not in the bundles).
6. Start the server. The Torch log shows `GwAdmin: N of M modules running` for each bundle; then run `!gwadmin status` etc. in game.

**Rollback:** delete the five bundle folders and the five `<Bundle>.json` files, and put the old folders back.

## Where the code comes from

- Plugins with source in this repo were copied from their newest branch (GwInfantry from its 1.11.9 commits, the version on the server).
- The other server plugins (GwCollision, GwGore, GwRaidTargets, GwRemote, GwWarheads, GwSolarNight, GwConquest,
  GwMissileSpeed, GwAiWheels, GwSetOwner, FixBadNames, JoinLeaveNotifier, KillFeed, WastelandTools, GwOfflineProtection 2.0.4)
  have no source in this repo. Their code is kept privately, not on this public repo, and the full bundles are built from
  that private copy. A build of this branch alone leaves those modules out.
- `tools/convert_modules.py` turns a plugin into a module (base class + shared scans). `tools/make_bundles.py` writes the bundle projects.
