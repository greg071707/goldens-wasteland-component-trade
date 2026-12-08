# GwAntiCheat (Torch plugin)

Catches players who fly, speed or teleport on foot, and anyone using staff tools they shouldn't have.
Built for Golden's Wasteland, where the jetpack is staff-only (mod "Admin Jetpack only").

## What it checks (every 0.5 s, every online player)

| Check | Catches | Default action |
| --- | --- | --- |
| Jetpack | A non-staff player with the jetpack on, or in the Flying state | **Kill**: switches the jetpack off at once, kills if still flying after 3 s |
| Hover | Hanging in the air in gravity, nothing under the feet within 6 m, not falling, for 4 s (fly/noclip hacks that fake walking) | Alert |
| Speed / teleport | Faster than 140 m/s on foot, or a jump of 250 m+ between checks | Alert |
| Staff tools | Creative tools, Invulnerable (god mode), Untargetable, Ignore safe zones, Ignore PCU, Show players | Non-staff: switched off and reported. Staff: logged (audit trail) |
| Rank | Anyone promoted while online; any ranked account not on `KnownStaffSteamIds` | Reported |

Never checked: players at `ExemptRank` (default Moderator) or higher, ids in `ExemptSteamIds`, players in a seat,
and the first 5 s after spawning or leaving a seat.

After `KickAfterStrikes` (3) kills in one session the player is kicked. Nothing is ever banned automatically.

Reports go to the Torch log, to online staff in chat (`[AC] ...`), and to `WebhookUrl` (a Discord webhook) if set.
Each report has the player's name, Steam/Xbox id and a GPS of where it happened.

## Settings (`Instance/GwAntiCheat.json`, made on first start)

Actions are `Alert`, `Stop`, `Kill` or `Kick`. For hover and speed, `Stop` works like `Kill`.
Start with hover and speed on `Alert` for a few days, check the reports for false alarms, then raise them to `Kill`.
Things that can look like hovering: standing on something thin the ray misses, or swimming in a water mod.

`KnownStaffSteamIds`: put every real staff member's id in. Then any other account with a rank gets reported.

## Commands (Moderator and up)

- `!ac status`: settings, strikes and the last reports
- `!ac reload`: re-read the json
- `!ac on` / `!ac off`

## Install

1. GitHub, Actions, "Build GwAntiCheat plugin", newest run, Artifacts, GwAntiCheat. Unzip.
2. Qonzer File Manager: make `Plugins/GwAntiCheat/`, upload `manifest.xml` and `GwAntiCheat.dll`.
3. Restart. The Torch log should show `GwAntiCheat running.`
4. Optional: put a staff-channel webhook in `WebhookUrl`, then `!ac reload`.

Undo: `!ac off`, or delete the folder and restart.
