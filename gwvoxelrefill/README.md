# GwVoxelRefill (Season 4)

Torch plugin. Fills in mining holes on the planet, and gives ore back only once a week (Sunday).

## What it does
- Watches the planet. Every 16 m cube that gets dug (drills, explosions) is remembered in `Instance/GwVoxelRefillState.json`.
- **Every server start:** holes nobody has dug in for 2 hours are filled back to the planet's original shape.
  Where ore was dug out, the hole is filled with the plain rock around it, so the ore is NOT back yet.
- **Sunday:** the first restart on Sunday puts every area dug since last Sunday back exactly as the planet was generated, ore included.
- Never touches ground within 15 m of a grid or a character (offline players too). A base built down in a hole stays as it is; that area is tried again next time.
- Works at startup on purpose: Space Engineers does not send changed ground to players who are already connected, so doing it before anyone joins avoids invisible walls and holes. Players get the fresh ground when they join.

## Caves (GwCaves)
From v1.1.0 it reads `Instance/GwCaves.cells.json`, written by the GwCaves plugin, and never records, refills or
ore-resets anything inside those caves. Without GwCaves installed nothing changes.

## Commands (admin)
- `!refill status`: holes waiting, areas with ore pending, last and next ore reset.
- `!refill now confirm`: fill holes immediately while running (players nearby must rejoin to see it).
- `!refill orereset confirm`: give all ore back immediately (same rejoin note).
- `!refill on` / `!refill off`.

## Settings (`Instance/GwVoxelRefill.json`, created on first start)
- `QuietHours` (2): wait this long after the last dig before filling a hole.
- `OreResetDay` (Sunday), `OreResetHour` (0, server clock).
- `OreResetOnlyOnResetDay` (true): ore only comes back at a restart ON Sunday. Set false to let a Monday restart catch up a missed Sunday.
- `KeepAwayMeters` (15).
- `NotOre` (["Stone", "Organic"]): mined-ore names that count as plain ground.
- `FillMaterial` (""): voxel material name to fill dug ore with; empty = the most common rock around it.

## Needs
- A Sunday restart (Essentials auto-restart or the host's scheduler) for the weekly ore reset, plus regular restarts for hole filling (daily is ideal).
- A fresh world is best: it only knows about digging done while it is installed.
