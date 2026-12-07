# GwPerfMonitor (read-only server performance logger)

GwPerfMonitor records how the server is doing so lag can be traced to real causes. It only reads the world. It never switches, changes or deletes blocks or grids.

## What it records

All files go to `Instance/GwPerfMonitor/data/` and are kept 14 days (`KeepDays`).

- `perf-YYYY-MM-DD.csv`, one row a minute: average and lowest sim speed, server CPU load, game tick time (average, worst, ticks over 50 ms), players online, grids, active (not concealed) grids, floating objects, characters, RAM.
- `grids-YYYY-MM-DD.csv`, every 60 minutes: one row per grid with owner, faction, blocks, PCU, subgrids, counts of lag-relevant blocks (programmable blocks, timers, sensors, event controllers, projectors, welders, grinders, drills, production, turrets, rotors/pistons/hinges, thrusters, sorters, wheels, lights, LCDs, gyros), speed, distance to the nearest player and a rough load score. Grids are read 20 per tick, so the check doesn't cause a hitch.

- `complaints-YYYY-MM-DD.csv` (0.2.0): every public chat line that sounds like a complaint (lag, rubber-banding, stuck, crash, disconnect...) with sim speed that minute and the lowest in the last 5 minutes, real players online, seconds since the last freeze, the player's position and the 5 biggest grids within 300 m of them. Private messages are never read; faction chat only if `ReadFactionChat` is true. Commands (lines starting with `!`) are skipped. Kept for good.
- `freezes-YYYY-MM-DD.csv` (0.2.0): every game tick over 1 second, with whether a full garbage collection ran in that tick, the memory change, entities added/removed that minute, grid and floating-object counts, and public chat from the minute before.

Active grids (0.2.0) are grids within 3,000 m of a real player, the distance Concealment uses. Player counts leave hired NPC soldiers out.

## Changes

- 0.2.1 (2026-12-07): the once-a-minute sample no longer reads RAM with `Process.GetCurrentProcess()` on the game thread. On 2026-12-06 between 23:01 and 01:46 UTC the server froze 44 times for 1 to 9 seconds, and every freeze started within a second of that sample. RAM is now read on a background thread (`Environment.WorkingSet`, this process only), and if the sample ever takes over 100 ms the log says which step was slow (`GwPerfMonitor: the minute sample itself took ...`).

## Commands

- `!perf now` (moderator): sim speed for the last minute, 10 minutes and hour.
- `!perf grids` (moderator): the 10 busiest active grids from the last check.
- `!perf complaints` (moderator): the last 10 chat complaints with sim speed at the time.
- `!perf freezes` (moderator): the last 10 freezes since the restart.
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
| ReadChat / ReadFactionChat | true / false | Read public chat for complaints; faction chat too if true |
| ComplaintWords | lag, rubberband, stuck, crash... | Comma-separated words that mark a complaint |
| ComplaintRadiusM | 300 | Radius for "grids near the player" |
| FreezeMs | 1000 | Ticks longer than this go to freezes-*.csv |
| ConcealDistanceM | 3000 | Grids farther than this from every player count as concealed |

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

### Downtime alert (same Worker)

Once rows arrive every minute, the Worker can tell a staff channel when they stop (server down, crashed or stuck restarting) and when they come back.

5. Worker Settings, Triggers, Cron Triggers: add `* * * * *` (every minute).
6. Worker Settings, Variables and Secrets: add secret `ALERT_WEBHOOK` = a Discord webhook URL for a staff channel.
7. Optional: plain variable `DOWN_MINUTES` (default 8, longer than a normal 4-hour restart).

It posts once when no data has come in for `DOWN_MINUTES`, then once more when data is back, with how long the gap was (times in US Central). Nothing is posted until the plugin has sent its first row.
