# GwPerfMonitor (read-only server performance logger)

GwPerfMonitor records how the server is doing so lag can be traced to real causes. It only reads the world. It never switches, changes or deletes blocks or grids.

## What it records

All files go to `Instance/GwPerfMonitor/data/` and are kept 14 days (`KeepDays`).

- `perf-YYYY-MM-DD.csv`, one row a minute: average and lowest sim speed, server CPU load, game tick time (average, worst, ticks over 50 ms), players online, grids, active (not concealed) grids, floating objects, characters, RAM.
- `grids-YYYY-MM-DD.csv`, every 60 minutes: one row per grid with owner, faction, blocks, PCU, subgrids, counts of lag-relevant blocks (programmable blocks, timers, sensors, event controllers, projectors, welders, grinders, drills, production, turrets, rotors/pistons/hinges, thrusters, sorters, wheels, lights, LCDs, gyros), speed, distance to the nearest player and a rough load score. Grids are read 20 per tick, so the check doesn't cause a hitch.

## Commands

- `!perf now` (moderator): sim speed for the last minute, 10 minutes and hour.
- `!perf grids` (moderator): the 10 busiest active grids from the last check.
- `!perf check` (admin): run a grid check now.

## Config (`Instance/GwPerfMonitor/GwPerfMonitor.json`, made on first start)

| Key | Default | Meaning |
| --- | --- | --- |
| SampleSeconds | 60 | Seconds per perf row |
| CensusMinutes | 60 | Minutes between grid lists (0 = off) |
| CensusGridsPerTick | 20 | Grids read per tick during a grid list |
| KeepDays | 14 | Days of CSV files kept |
| WebhookUrl | empty | Discord webhook for lag alerts (empty = none) |
| AlertSimSpeed / AlertMinutes / AlertCooldownMinutes | 0.7 / 3 / 30 | Alert when sim speed averages under 0.7 for 3 minutes, at most every 30 minutes |
| PushUrl / PushKey | empty | Optional: also send rows to the private `gw-perf-receiver` Worker |

## Install

1. Download the `GwPerfMonitor` artifact from the latest green "Build GwPerfMonitor plugin" run.
2. In qPanel File Manager make `Plugins/GwPerfMonitor/` and upload `manifest.xml` and `GwPerfMonitor.dll`.
3. Restart. The log should show `GwPerfMonitor loaded (read-only)`, and about 5 minutes later `GwPerfMonitor: listed N grids`.

## Optional: private Cloudflare copy

The D1 database `gw-perf` (tables `perf` and `grids`) already exists in the Cloudflare account. To fill it:

1. Cloudflare dashboard, Workers & Pages, Create, Hello World. Name it `gw-perf-receiver`, Edit code, paste `worker/gw-perf-receiver.js`, Deploy.
2. Worker Settings, Bindings, Add, D1 database: variable `DB`, database `gw-perf`.
3. Worker Settings, Variables and Secrets, add secret `GW_KEY` with a long random text.
4. In `GwPerfMonitor.json` set `PushUrl` to the Worker URL and `PushKey` to the same text, then restart.
