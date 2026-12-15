# GwInfantry: hired NPC soldiers (Torch plugin)

Players hire Warfare 3 combat NPCs with space credits and command them by chat. Server-side only, so Xbox and PC players use it the same way. Design: `DESIGN.md`. Plugin GUID `b9f43809-fe1d-4bcc-bdc4-f2946240c541`.

## Install
1. Qonzer File Manager: create `Plugins/GwInfantry/`, upload `manifest.xml` and `GwInfantry.dll`.
2. Restart. `Instance/GwInfantry.json` (settings) is created; soldiers are saved in `Instance/GwInfantryState.json`.
3. Soldier records are written when the world saves (autosave, `!save`, `!restart ... save`), so they always match the world after a crash.
4. World setting **Max bots / bot limit** must allow at least `MaxPerServer` extra bots, or hiring will refund and say it couldn't place the soldier.

## Settings (`Instance/GwInfantry.json`, or `!npc admin set`)
| Key | Default | What |
|---|---|---|
| HirePrice | 100000 | SC to hire one |
| UpkeepPerDay | 0 | SC per soldier per day; 0 = off. Unpaid: soldier goes home until `!npc deploy` |
| MaxPerPlayer / MaxPerFaction / MaxPerServer | 2 / 10 / 20 | limits |
| FormationSpacing | 3 | metres between soldiers in a formation |
| HostileRange | 150 | how far hostile-mode soldiers look for enemies |
| RespawnSeconds | 30 | delay before respawn |
| MedRoomRange | 300 | medical room must be this close to the owner |
| RifleMagazines | 30 | magazines taken from cargo |
| CargoRange | 150 | how far from the soldier or you they take rifles, ammo and weld parts from your inventories |
| BackpackFetchRange | 150 | max distance to walk back for their death backpack |
| WeldRange | 20 | weld radius around where you gave the order |
| FoxholeRadius / FoxholeDepth | 1.5 / 2 | hole size (m) |
| FoxholeForeignGridClearance | 30 | no digging this close to someone else's grid |
| NeutralProvokedSeconds | 300 | how long a neutral who shot you stays a target |
| FollowDistance / FollowLeash | 4 / 120 | follow gap; a soldier fighting farther than this from you breaks off |
| RifleItemIds | [] | extra gun item ids, e.g. `"PhysicalGunObject/MyModRifle"` (most mod guns are found automatically) |
| Enabled | true | master switch |

Credits come from the normal in-game balance (the one shown in the terminal/ATM).

## Player commands
`!npc help`, `hire [name]`, `list`, `follow|hold|recall [name]`, `goto <paste GPS> [name]`, `attack [name]` (aim at the target), `board`, `exit`, `weld [name]`, `dig [name]`, `arm [name]`, `respawn [name]`, `deploy [name]`, `rename <old> <new>`, `dismiss <name>`, `hostile|defensive [name]`, `copysuit [name]`, `inv [name]`, `stash [name]`. Leaving out the name orders all your soldiers.

## Admin
`!npc admin list` (also shows any feature switched off after a game update), `admin remove <steamid> <name>`, `admin removeall confirm`, `admin reload`, `admin set <price|upkeep|perplayer|perserver> <n>`.

## How it works (for whoever maintains it)
- Spawned with the public `IMyNPCSpawnerSessionComponent.SpawnBot` (CombatAstronaut, owner's faction tag).
- Each soldier runs **GwInfantryBehavior**: a copy of the game's CombatBehavior built at start-up with the Idle, Patrol and GreetNeutral branches removed, so the game's AI only fights and the plugin moves idle soldiers (`Internals.cs`). All non-mod-API calls are in `Internals.cs` and switch themselves off with a log line if a game update breaks them.
- Plugin tick: once per second. Rules (limits, respawn timing, targets, gear picks, foxhole checks, upkeep) are in `src/Core` with unit tests: `dotnet test gwinfantry/tests/GwInfantry.Tests`.

## Command map (RTS control from the website), new in 1.12.0

Page: https://greg071707.github.io/goldens-wasteland-hub/command/ (hub repo `command/`, uses the live map's planet tiles and three.js).

- Player types `!npc link` in game, gets a 6-letter code (private reply, works once, 10 minutes), types it on the page. The browser keeps a token for 30 days; `!npc unlink` signs every browser out.
- Two views. **Close-up**: metres round the squad, the real ground (sampled from the planet by the plugin), your own and your faction's vehicles and stations drawn as their actual blocks (seats cyan, doors orange, med rooms green, weapons red, windows light blue), plus enemies and grids your soldiers can see (within `CommandSightRange`). **Cut-away** hides blocks above a height so you can look into a base floor by floor; **See through walls** makes blocks glassy. **Planet**: the whole planet with your squad on it; click the ground to move the close-up there.
- Orders: click a soldier (shift for more, shift-drag to box select), then **right-click**: ground or a floor = move there (soldiers stand 1.5 m apart on a grid floor), your vehicle with free seats = board it, an enemy or enemy block = attack. Or the buttons: Move, Attack-move (move + hunt), Board, Get out (dismount round the vehicle), Attack, Hold, Follow me, Recall, Dig in, Weld, Hunt, Defensive. Keys M A B G T H F, Esc, Ctrl+A.
- **Board** (new `Embark` order, also `!npc embark` aiming at a vehicle): soldiers walk to the nearest free seat that no squad mate has claimed and get in within `EmbarkSeatRange` (6 m), or within 25 m after trying for 20 s. Then they ride (normal `Board` state); **Get out** drops them round the vehicle wherever it has driven to.
- Every map order goes through the same checks as chat: your soldiers only (or lent to you), faction needed, friends never attacked, neutrals only if they shot you, enemy grids only. Ground points are snapped to the real terrain. Max distance per order `CommandMaxOrderDistance` (5 km) from each soldier. Soldiers still only act while their owner is in the game and alive.
- Results of each order show in the page's log (bottom right).

How it talks: the plugin POSTs to the `gw-command` Cloudflare worker (`worker/gw-command.js`, D1 `gw-command`, tables in `worker/schema.sql`) every `CommandIdleSeconds` (6 s, tiny) and gets back who has the page open and any new orders; only for players with the page open does it build and send their squad picture, every `CommandPushSeconds` (2 s). Grid shapes (10 bytes a block, gzipped) are sent once and again only when the block count or bounds change, two grids per update. All HTTP is off the game thread; orders are applied on the game thread at the next 1 s tick.

Settings (all new, defaults shown): `CommandUrl` "" and `CommandKey` "" (off until both set; key = the worker's `GW_KEY` secret), `CommandMapUrl`, `CommandPushSeconds` 2, `CommandIdleSeconds` 6, `CommandSightRange` 400, `CommandGridRange` 2500, `CommandMaxGrids` 60, `CommandMaxGridBlocks` 150000, `CommandMaxOrderDistance` 5000, `EmbarkSeatRange` 6, `CommandTerrainSamples` 41, `CommandTerrainStep` 10. Admin: `!npc admin web` shows link status.

## Changes in 1.12.0
- Command map link (above): `!npc link`, `!npc unlink`, `!npc embark`, `!npc admin web`; new order kind `Embark` (stored as 9, appended so old saves load); `Order.Spacing` for tighter spreads inside bases.
- Includes 1.11.9 (bot save guard).

## Changes in 1.11.9

- Fixes players being unable to join for about 90 s after a restart while soldiers were out (Dec 6, 14:49 and 15:17 server time: every world download failed with a NullReferenceException in MyBotMemory.GetObjectBuilder). A soldier loaded from the save names our behavior tree before the plugin installs it, so the game left it with no tree, and the plugin's check (tree name + saved tree memory) was fooled by the saved data.
- `BotSaveGuard`: Torch prefix on MyBotMemory.GetObjectBuilder; a bot with no tree saves an empty memory instead of throwing (world saves and downloads can't fail on it). Logs a warning the first 5 times.
- The tree check now looks at the bot's real tree, and soldiers of offline owners get their tree too (TickActive used to return before it during the offline grace). At most one re-assign per soldier per 10 s.

## Changes in 1.11.8

- No range cut: `RifleEngageRange` is 0 (full gun reach) again; config v8 resets it once. Rifles fire as far as they reach, rockets as far as rockets fly.
- Lead aim (`LeadAim`, on): soldiers fighting a player/NPC aim at the chest, ahead of a moving target by the real flight time of the round in their hands (rockets speed up and can fall in gravity, which the game's own lead ignores, so rockets landed in front of or behind targets). Relative to the soldier's own motion; a target in a vehicle is led by the vehicle's speed at that point.
- Grids: aimed with the block's real velocity (spinning/turning grids too), and fired as soon as the aim is on the block, not only within 1 degree.
- Rockets first: grids within rocket range and players 50 m+ away (game rule) get rockets; beyond rocket range or out of rockets, rifles.

## Changes in 1.11.7

- `!npc dismount [name]`: seated soldiers get out and are put down on the ground round the outside of their vehicle, spread evenly, two a second, then hold there (`!npc follow` to move on). `!npc follow` etc. still get them out of their seats inside the vehicle.
- Rockets use their full range: `LauncherMaxRange` 0 = as far as the rocket flies (its ammo's max trajectory). Launcher sight is raised to that range so they fire at max range. Past it, soldiers use their rifle instead of standing there holding the launcher (and the game's AI can't draw the launcher again until the target is in rocket range).
- Accuracy: shorter bursts (`BurstMs` 250, `BurstPauseMs` 350), and rifles/pistols open fire only within `RifleEngageRange` (500 m); farther out they close in first.
- Soldiers far from every player are left alone: an unplugged bot is only replaced when a player is within `DetachedRepairRange` (250 m). A body the game removes without a death is logged.
- Config v7 updates older files once (LauncherMaxRange 300 -> 0, bursts 400/300 -> 250/350).

## Changes in 1.11.6

- `!npc hostile` reaches 1.2 km: `HostileRange` and `AttackRange` 1200 m (config v6 raises older files once). Hostile soldiers also *see* that far (the game's sight range for them is raised), and the game's AI no longer drops a far target after 2 s out of sight: its hunt radius in the soldiers' behavior tree is raised from 200 m to `HostileRange`. That drop was a big part of the patchy firing. They still only fire inside their gun's range and walk in until they are. In follow mode they stay within `FollowLeash` of you.
- Grid targets out to 1.2 km: only the 3 nearest enemy grids are searched for blocks, to keep the scan cheap.
- `AimToleranceDeg` back up to 2.5 (from 1.5 in 1.11.3): 1.5 held fire too often on moving targets.
- 1.11.5 was never released; its changes are below and are part of this build.

## Changes in 1.11.5

- Spin-up guns (modded miniguns): a gun that fires nothing during a whole burst gets the trigger held instead of burst-fired (logged once per gun). Hand guns of any class now count as guns, not only the vanilla rifle class, so soldiers stop re-drawing them.
- Rockets and shots at grids: aimed every game tick instead of once a second, fired only once the aim has settled (rockets within 1 degree, rifles `AimToleranceDeg`), leading a moving grid by the round's flight time, and for rockets that fall in gravity aimed above the target by the drop. Rockets at players are still aimed by the game's own AI.
- 1.11.4 was never released; its changes are below and are part of this build.

## Changes in 1.11.4

- No default weapon: new soldiers no longer get the vanilla starter rifle (`GiveStarterRifle`, now false; config v5 switches it off once). They arm from your containers right after spawning, or with `!npc arm`. A gun the game puts in a soldier's hands at spawn that isn't in its inventory (the bot's built-in rifle or launcher) is put away.
- `!npc arm` takes an assortment: up to `ArmGuns` (3) different rifles/pistols, modded ones first, each with up to `ArmMagazinesPerGun` (10) magazines, plus a launcher (modded first) and rockets. Guns already carried count and are topped up. The vanilla starter rifle is never taken.
- Gun choice: soldiers use the best gun they carry, one with ammo first, modded before vanilla, the starter rifle last. When it runs dry the next one takes over. When the game's AI picks a rifle, the plugin swaps in that best one.
- No more weapon flicker: the game's AI can't switch a soldier's weapon mid-reload or within `WeaponSwitchCooldownSeconds` (6) of the last switch, and can't take the launcher away while the plugin is firing rockets at a grid. Gun checks compare what is drawn (hand item), so a modded gun that shares the vanilla model no longer looks like "the wrong gun" and gets swapped every tick.

## Changes in 1.11.3

- Accuracy: soldiers fire short bursts (`BurstMs` 400 ms, then a `BurstPauseMs` 300 ms pause, never shorter than the gun's recoil reset) instead of holding the trigger. Holding it let each round's recoil turn the soldier's head up to 10 degrees off target. Works for shots at players and at grids. `BurstMs` 0 = old full auto.
- Soldiers only open fire when their aim is within `AimToleranceDeg` (1.5) of the target. The game's combat AI uses 3 degrees, about 2.6 m off at 50 m. Needs a restart to change.
- Rocket launchers: the plugin treated a launcher as just another "rifle", so it could pick it as the main gun, swap it away again a few seconds after the game drew it, burst-fire it, and `!npc stash` put the rockets away. Now the launcher is a second weapon: the main gun is always a rifle or pistol, the launcher is never swapped away mid-fight, `!npc stash` leaves it and `LauncherRockets` (6) rockets, and `!npc arm` tops rockets up (and takes a launcher from your containers if the soldier has none).
- Rockets at grids: in hostile mode and with `!npc attack`, a soldier carrying a launcher and rockets fires rockets at enemy grids between `LauncherMinRange` (15 m, so its own blast can't hit it) and `LauncherMaxRange` (300 m), and switches back to its rifle when out of rockets or too close. Against players the game's own AI still decides (it draws the launcher for players 50 m or more away, 4 rockets per soldier, one back every 30 s).
- 1.11.2 was never released; its changes are below and are part of this build.

## Changes in 1.11.2

- No friendly fire: soldiers don't damage their own side (owner, faction mates, allied factions, other soldiers of that side, or their grids), and their own side doesn't damage them. Damage with no shooter (falls, collisions) still counts.
- Modded rifles: once a soldier carries a gun other than the free starter rifle, it holsters, hands the starter rifle back and draws the other gun. Hand guns the plugin can't recognise (no magazine in their weapon definition) are logged once; add them to `RifleItemIds`.
- Doors: walking soldiers open your (or your faction's) closed doors within `DoorOpenRange` (2.5 m) and close them again a few seconds after the last soldier is through. Near a door they drop to single file, `DoorSpacing` (3 m) apart, so they don't jam the doorway.

## Changes in 1.11.1

- Soldiers shoot enemy grids. The game's combat AI only shoots characters, so the plugin aims and fires at the block itself: in `!npc hostile` mode (nearest working block of an enemy grid in rifle range, weapons first) and with `!npc attack` aimed at an enemy grid.
- `!npc ffollow`: soldiers standing in formation look the same way you're looking (only with ffollow; `!npc follow` and `!npc fanout` unchanged).
- Soldiers use the best gun they carry: any rifle other than the free starter rifle (e.g. a modded one) comes first, and the starter rifle is handed back once they have a better one. `!npc arm` also swaps the starter rifle for a better gun from your containers.

## Changes in 1.11.0

- `!npc dig`: every soldier digs its own foxhole. A bunched-up squad first walks to spots `FoxholeSpacing` (3.5 m) apart round its middle, and the pits are cut one per second (ten cuts in the same tick left a single hole).
- Soldiers no longer carry a welder or drill except during `!npc weld` / `!npc dig`. The game's combat AI fires whatever is in a soldier's hands, so with a tool in the inventory they kept pulling it out and "welding" enemies, flicking between tool and rifle. Every soldier now spawns with a rifle (`StarterRifle`, default the vanilla Automatic Rifle) and `StarterMagazines` (5) when it doesn't bring its own; the starter rifle isn't dropped in death backpacks.
- `!npc board`: soldiers stay seated when an enemy comes near (the game's combat AI used to stand them up). Only `!npc exit`, another order, a broken or removed seat, or death gets them out.
- `!npc copysuit` now saves your armor skins at that moment: soldiers keep them when you change yours (they used to switch back to whatever you wore every few minutes). `!npc copysuit live` keeps the old follow-me behaviour.
- New `!npc spread [line] [metres] [name]`: soldiers spread out in rings round you (or in a line across where you face, 4 m ahead) `SpreadSpacing` (6 m) apart and hold there. Follow with `!npc dig` to dig in on those spots.

## Changes in 1.10.0

- One-time clean slate: at the first start-up with this version every hired soldier is deleted (bodies, records, orphan soldier bots; no refunds). Config `PurgeAllOnStart` turns itself off afterwards.
- No more cryo pods. `!npc cryo`, `!npc uncryo` and `!uncryo` only explain the change. Soldiers never get pulled out of a cryo pod again: pulling a bot out of a seat and updating it crashed the server (NullReferenceException in MyCharacterWeaponPositionComponent.Update right after `!npc deploy`).
- Soldiers only come out of a medical room: `!npc hire`, `!npc deploy` and `!npc respawn` need your (or your faction's) working medical room within `MedRoomRange` (300 m), one soldier at a time.
- Packing up (owner offline, lost AI, stuck in a pod) removes the body without pulling it out of its seat.

## Changes in 1.9.0

- Nothing spawns by itself when you log in. Soldiers stay packed up, downed or in cryo until you call them with `!npc deploy` (or `!npc respawn` / `!uncryo`). A whole squad spawning in the same moment at login could crash the server.
- Soldiers now spawn one at a time, `SpawnIntervalSeconds` apart (default 3 s), for deploy, medical-room respawn, `!uncryo`, `!npc hire <count>` and bodies that lost their AI.
- Downed soldiers no longer respawn by themselves after 30 s: once the timer is up, type `!npc respawn` near a medical room. Config `AutoRespawn: true` brings back the old behaviour.

## Changes in 1.8.1

- Fixed: in a fight the game's AI sometimes took out the welder or drill and "welded" the enemy. A fighting soldier
  holding a tool now switches to its rifle; with no rifle or no magazines it puts the tool away and tells the owner once.

## Changes in 1.8.0

- Fixed: soldiers sitting in cryo pods came back from a server restart as enemies (the game put the reloaded bots
  back in their definition's faction, and soldiers in pods weren't checked). Every soldier's faction is now checked
  every second, in a pod or not, and each fix is logged.
- Owner offline: soldiers stay on duty where they are for OfflineGraceSeconds (300 = 5 min, for game crashes). If
  the owner is back in time nothing changes; otherwise they pack up (despawn) with all their gear. No more cryo pods
  for this. !npc deploy brings packed-up soldiers back next to the owner, anywhere, weapons and all.
- !npc cryo / !uncryo (manual stowage) still work as before.

## Changes in 1.7.0

- !npc cryo [name|count|all]: soldiers get into free working cryo pods of yours within 300 m (CryoSearchRange) and
  switch off. They stay in, also across your logins and restarts, until !uncryo [name|all] (or !npc uncryo, or
  !npc deploy). Upkeep keeps running while they're stowed.

## Changes in 1.6.0

- Soldiers that lose their AI (the game shows an unplugged icon over them and they stand switched off, seen after
  disconnects) get a fresh body on the spot after 5 s, with their gear and orders.
- Teams: !npc lend <player> <count|name|all> lends soldiers to an online faction mate; they follow and obey that
  player (also while the owner is offline). !npc reclaim [count|name|all] takes them back. The owner keeps paying upkeep.
- !npc fanout: a wide line abreast (FanOutSpacing, 8 m) that follows the owner; while holding, they spread that wide too.
- Rifle range: soldiers fire out to their held rifle's maximum range (its ammo's MaxTrajectory, so modded rifles
  count) and spot targets that far out; hostile mode searches that far and only closes in beyond 80% of it.
  Station NPCs keep the game's 150 m.
- Crouching: soldiers duck under low ceilings, pipes and vehicles, and when they get stuck, and stand up again
  once there's room.

## Changes in 1.5.0

- !npc follow: soldiers follow in single file along the owner's own path (up the same stairs, through the same
  doors). !npc ffollow: two-column formation; a soldier whose slot is inside a wall, over a drop, or on another
  level than the owner, or who gets stuck, falls back to the owner's path until it can rejoin.
- Stuck soldiers (no progress for 4 s) re-plan their path.
- Jetpack only when needed: it's switched off whenever there's gravity and ground under the soldier, unless it is
  stuck and its owner is more than 6 m above or below.
- Foxhole: now a chest-deep pit (FoxholeDepth 1.2 m, FoxholeRadius 1 m; old 2 m / 1.5 m settings are updated) so the
  soldier can shoot over the edge; it holds at the bottom instead of climbing back out. Each dig and each refusal
  is written to the log.
- !npc copysuit also dresses soldiers in the owner's armor skins (Scavenger etc.). The server can't see skins (they
  are Steam items checked by each player's game), so the plugin passes the owner's own signed skin data on for each
  soldier. Skins follow what the owner currently wears; colour stays as copied.

## Changes in 1.4.0

- !npc hire <count> hires several at once (each charged; stops at the first limit and says why).
- !npc fire <name> | <count> | all (also !npc unhire) lets soldiers go, no refund. With a count, downed and stored
  soldiers go first, then the newest hires. !npc dismiss still works.
- Soldiers idle in formation: the formation keeps facing the way the owner last walked instead of swinging round as
  the owner looks about, soldiers stand on their slot facing forward, and they don't shuffle for small offsets.
- Soldiers have 300 health (setting Health; !npc admin set health <n>). Re-applied after every restart.
- Bot limit: the game caps all bots on the server (soldiers, station NPCs, wildlife) at the world's Total bot limit.
  Hiring now says when that limit is the reason, !npc admin list shows world bots used/limit, and
  !npc admin set botlimit <n> raises it (saved as WorldBotLimit and applied at every start-up).

## Changes in 1.3.1

- Soldiers in cryo wake up by themselves when their owner is back online with a living body, and follow.
  !npc deploy still works too.
- Leaving a seat or pod hands the body back to the soldier's bot if the pod lost that link (e.g. after a restart),
  and un-pauses a bot the game paused while it sat. If the game won't let a soldier out of its pod, it gets a fresh
  body next to the pod with its gear. The behavior tree is re-assigned if its memory is missing.
- An active soldier found sitting in a cryo pod is taken out of it.

## Changes in 1.3.0
- **`!npc hostile [name]`**: soldiers hunt enemy players, other players' soldiers, pirates/wildlife and enemy grids (weapons first) within `HostileRange` (150 m), while still obeying follow/hold/goto. `!npc defensive` turns it off. Enemy = hostile to your faction; neutrals and allies are never hunted.
- **Follow while fighting**: followers keep walking with you, aiming at their target, instead of stopping or chasing it off. (The game AI's own chase is removed; the plugin moves soldiers toward targets in hostile mode and on `!npc attack`.)
- **Formations**: following soldiers walk in two columns behind you, `FormationSpacing` (3 m) apart; holding or on a GPS they spread out in a ring around the spot.
- **Rifle out**: armed soldiers carry their rifle in their hands while walking.
- **`!npc copysuit [name]`**: soldiers copy the suit model and colour you're wearing now and keep it (also after respawn) until you run it again. Armour skins are not copied.
- **`!npc inv [name]`** lists what they carry; **`!npc stash [name]`** puts everything except their gun, magazines, welder and drill into your nearest container (else your own inventory). The game doesn't let players open a living character's inventory directly.
- **Faction limit**: `MaxPerFaction` (10) counts all members' soldiers together; `!npc admin set perfaction <n>`.

## Changes in 1.2.1
- **The soldiers' own AI now actually installs.** In 1.0 to 1.2.0 the start-up step that builds it failed on every restart (Torch log: `'install behavior tree' failed`, "Unexpected sub-type ...MemType"), so soldiers ran the game's full station-NPC AI. That is the root cause of the wandering, going back to the med room or cryo pods, and chat lines. The log should now say `behavior tree installed (... removed; kept: ...)`.

## Changes in 1.2.0 (after the first in-game test)
- **Soldiers stop going back to the medical room or cryo pods and ignoring orders.** The game's own NPC AI has an idle mode (sit in a nearby seat, wander around where it spawned), an alert mode (walk off to search after a gunshot) and a cover mode anchored to its spawn point. All three are now removed from the soldiers' AI, which keeps only fighting what it can see. The plugin also checks every second that each soldier is still on this AI and switches it back if the game reset it.
- **They face where they walk** instead of strafing sideways at an old target.
- **No more random chat lines** from soldiers (the game's squad chatter is removed).
- **Arming pulls straight from your inventories:** any container, connector, sorter, cockpit or assembler you or your faction own within 150 m of the soldier or you (`CargoRange`, raised automatically from 50). No walking to a terminal. If they're unarmed they retry every minute and tell you once; `!npc arm` says what it found.
- `!npc admin list` shows which AI each soldier is running (should be `GwInfantryBehavior`).

## Changes in 1.1.0
- **Hiring and respawning never place a soldier inside a wall or rock.** A new hire appears 3 m in front of you, or behind/left/right if you can't see that spot, and the game's free-space check nudges it out of anything solid. If there's no room at all, you get a refund.
- **Dead and dismissed soldiers are taken out of the game's AI.** Before, a soldier's bot stayed behind after death, despawn or dismissal; the game could respawn it on its own as an extra, uncontrolled soldier, and it kept counting toward the world bot limit.
- **Bodies are cleared** 5 minutes after death once the backpack is out (or the body is empty). A body still holding gear with no backpack is left alone.
- **Ore and ingots keep their exact amounts** when a soldier picks up its backpack or is stored offline (before, 12.7 kg became 12).
- **Admin commands are safe from outside the game** (remote console, web panels, other plugins): they always run on the game thread.

## Tested guns
None yet. Add each modded gun here after testing.
