# GwOfflineProtection

Offline raid protection for Golden's Wasteland, with a base rule: **only grids at or near a friendly base are protected.**

## The rule
- When a grid's owners (and, by default, everyone in their faction) have been offline for 10 minutes, the grid becomes invulnerable, **but only if** it is
  - a friendly station itself (a static grid with 50+ blocks owned by the player or their faction), or
  - within **2 km** of such a station.
- Ships, combat grids and debris left anywhere else get **no protection**: they can be shot and ground like normal.
- Unowned debris and NPC grids are never protected.
- A grid that was hit in the last 10 minutes waits until 10 minutes pass with no hits before it gets protection (no logging off mid-fight).
- While protected, weapons, automation (timers, PBs, sensors, AI blocks, custom turret controllers), ship tools and searchlights are switched off and kept off, so an invulnerable base can't shoot. Exactly those blocks come back on when an owner or faction mate logs in. Power, medical, survival kits, doors, connectors, merge blocks, rotors and pistons are never touched.
- At login a player is told which of their grids were outside base range.

## Commands
- `!protection`: any player, lists their grids as SAFE or NOT PROTECTED with the distance to their nearest base.
- `!protection status`: admin, counts.
- `!protection reload`: admin, re-reads `Instance/GwOfflineProtection.json`.
- `!protection restoreall`: admin, switches back on every block this plugin switched off (run before removing the plugin).

## Settings (`Instance/GwOfflineProtection.json`)
`TestMode` (starts **true**: only logs what it would protect), `OfflineMinutes` 10, `BaseRadiusMeters` 2000, `MinStationBlocks` 50, `FactionShares` true, `CombatMinutes` 10, `ScanSeconds` 30, `OffWeapons`/`OffAutomation`/`OffShipTools` true, `OffProduction`/`OffProjectors` false, `ExtraOffTypes` ["Searchlight"], `LoginReport` true.

## Rollout
1. Upload to `Plugins/GwOfflineProtection/` next to the old OfflineProtection (TestMode true, so it changes nothing). Restart.
2. Check `!protection status` and the Torch log ("TEST ... would protect N grids").
3. Remove the old OfflineProtection, set `"TestMode": false`, restart. Blocks the old plugin switched off stay off until something turns them on (owner login won't, since the old plugin is gone): run `!gregfix` or `!blocks on` once after the swap.
