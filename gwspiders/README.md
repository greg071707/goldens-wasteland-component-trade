# GwSpiders (Torch plugin)

Spiders for Golden's Wasteland Season 4, without the "version mismatch" on join, plus spider nests.
Server-side only: Xbox and PC players need no mod.

## The join fix (why spiders broke logins)

When a player joins, the server builds a copy of the world for them. That copy includes the AI "brain" of every
bot on the server. If one bot has lost its behavior tree (it happens to spiders and wolves after restarts, and to any
bot a plugin has touched), writing its brain throws an error, the player gets no world, and the game shows that as
**"version mismatch"**. Every join fails until that bot is gone, and a world save at that moment fails too.

Players never use bot brains (the game ignores them on the client), so GwSpiders:

1. sends joining players a world without bot brains (also a smaller download),
2. lets the server's own saves skip, and log, a bot that can't be written instead of failing the whole save,
3. gives a spider or wolf without a tree its tree back every 30 s, or removes it if that fails.

This works even with spawning switched off, and it also protects GwInfantry soldiers' joins.

## Spiders

**Planet spiders vs the plugin.** The Season 4 planet can spawn spiders by itself (world setting **Enable spiders on**),
so spiders work with no plugin at all. While GwSpiders runs, it refuses the planet's own spider spawns
(`TakeOverVanillaSpiders`, on by default) and spawns its own through the game's NPC spawner instead. The world setting
isn't changed, so taking the plugin out brings the planet's spiders straight back. Spiders already out when the plugin
starts are taken over and despawn by its rules. Wolves aren't touched. `!spiders status` shows how many planet spawns
were refused.

GwSpiders' own spawning:

- **Ambient:** every 90 s, each player on the ground (within 60 m of the surface, not in a safe zone) has a 20% chance
  (35% at night) of 1 to 3 spiders appearing 60 to 120 m away, never within 50 m of a grid.
- **Limits:** 16 spiders on the server; 4 world bot slots are always left free for soldiers and station crews.
  The world's **bot limit** must leave room; at 1000 it does.
- **Despawn:** spiders more than 800 m from every player for a minute, or older than 30 minutes with nobody within
  150 m, are removed. Dead spiders' bodies (with their loot) are removed after 45 s.

## Spider nests

A nest is a pile of three rocks raised out of the planet's own ground (about 8 m across). Because it is ordinary
terrain, it is synced like any terrain edit and needs no mod.

- While a player is within 350 m, a nest spawns 1 or 2 spiders every 40 s, up to 5 alive from that nest.
- Players within 600 m get a **"Spider Nest #n" GPS** and a chat line.
- **Destroy it** by drilling or blowing up the rock: when 35% or less of it is left, it stops spawning, the GPS is
  removed and nearby players are told.
- **Clean-up:** a destroyed nest's leftover rock (and any half-dug ground round it) is put back to the planet's
  original ground once no player or grid is within 30 m, so no lumps are left. Removing a nest by command does the same.
- A new nest appears out in the wild every 45 minutes (up to 6), 700 to 1500 m from a random player on a planet, at
  least 400 m from any grid and 1 km from other nests. Admins can place them by hand.

## Spider raids

A nest that is still alive **24 hours** after it appeared sends a raid, and another every 24 hours while it lives.

- Players within 4 km of the nest are warned in chat 60, 10 and 1 minutes before, with the nest's GPS.
- The raid lasts 8 minutes. Every 8 seconds a wave of 12 spiders comes out of the ground 70 to 160 m round each raided
  player, up to 60 round one player and **150 alive at once** across all raids. Spiders hunt anyone within 200 to 400 m,
  so they come straight at players (and hired soldiers).
- Spawns are spread out (20 a second) and waves pause while sim speed is below 0.7, so a raid can't sink the server.
  Players in safe zones aren't raided.
- If nobody is within 4 km when a raid is due, it waits until someone is.
- Destroying the nest ends its raid at once and stops future ones. When a raid ends, its spiders more than 150 m from
  every player are removed after 3 minutes.
- Raid settings: `RaidsEnabled`, `RaidAfterHours`, `RaidEveryHours`, `RaidTargetRange`, `RaidWarningMinutes`,
  `RaidMinutes`, `RaidWaveSeconds`, `RaidWaveSize`, `RaidMaxAlive`, `RaidMaxAlivePerPlayer`, `RaidMinSimSpeed`.
  The world bot limit (1000) is only a ceiling; `RaidMaxAlive` is what decides how many spiders a raid brings.
  Start at 150, watch sim speed on the first raid, then raise or lower it.

## Factorio-style spiders

**Base noise.** Busy player bases on a planet make noise: each working refinery 4 a minute, drill 3, assembler 2,
reactor 1, gas generator 1, firing thruster 0.5 (`NoisePerMinute`). Noise builds heat in 500 m areas, and heat drains a
quarter an hour when a base goes quiet. When an area reaches 600 heat and a nest is within 3 km, that nest sends an
attack party of 8 or more spiders (more for louder bases, up to 40). They come out of the ground 200 m away on the
nest's side, and players near the base get a warning with the nest's GPS. The next party can come 20 minutes later.
A nest near an area at half that heat also counts down to its raid twice as fast. `!spiders heat` tells a player how
loud their spot is. The scan looks at 25 grids a second, so it stays light.

**Evolution.** One number for the whole server, 0 to 100%, saved with the nests. It climbs slowly with time (about a
third in a month), with total base noise, and with every nest players destroy. As it climbs:
- new kinds join in: green spiders from the start, standard ones at 15%, black at 35%, brown at 60% (`SpiderTiers`),
- spiders get more health (up to 2.5 times),
- waves, attack parties and expansion parties get bigger (up to double),
- raids and expansions come more often (up to twice as often).
`!spiders evolution` shows it. Set it back to 0 for a new season with `!spiders setevolution 0`.

**Expansion.** Every 3 hours (less at high evolution), a party of 4 spiders goes 1 to 3 km out from a nest and starts
building a new nest. Players within 800 m are told, with a GPS. Kill the whole party within 10 minutes and there's no
nest; otherwise a new nest rises there. Nests stay within `MaxNests`.

**Nest loot.** A destroyed nest drops silver, gold and uranium ingots on the spot (`NestLootItems`), and everyone within
300 m gets a 20,000 SC bounty (`NestLootCredits`). Both grow with evolution. Removing a nest by admin command drops
nothing.

## Commands

- `!spiders nests`: closest nest and its GPS (everyone).
- `!spiders heat`, `!spiders evolution` (everyone).
- `!spiders status` (moderator): counts, bot slots, join-fix state.
- Admin: `!spiders nest here` (12 m in front of you), `!spiders nest auto`, `!spiders nest list`,
  `!spiders nest remove <#>`, `!spiders raid start [nest #]` (closest nest if no number), `!spiders raid here`
  (raid round you, no nest needed), `!spiders raid stop` (ends raids, removes raid spiders), `!spiders raid status`,
  `!spiders expand` (send an expansion party now), `!spiders setevolution <0-1>`, `!spiders spawn [n]`, `!spiders clear`, `!spiders fix`, `!spiders on|off`,
  `!spiders here` (your distance from the planet centre), `!spiders reload`.

## Settings

`Instance/GwSpiders.json` is created on first start. Nests are kept in `Instance/GwSpidersNests.json`, written when the
world saves. Useful settings for Season 4:

- `NestMaterial`: the voxel material of the nest rock (empty = the ground's material). Set it to a dark or burnt rock
  material from the Season 4 planet so nests stand out.
- `NoSpawnBelowPlanetRadius`: keeps spiders and nests off the ocean floor. Stand on a beach, type `!spiders here`, and
  put the "ground under you" number (or a little more) here.
- `MaxSpiders`, `ReserveBotSlots`, `AmbientChance`, `AmbientChanceAtNight`, `MaxNests`, `NestAutoMinutes`, `NestRadius`,
  `NestDestroyedAt`.

## Install

1. GitHub > Actions > "Build GwSpiders plugin" > latest run > Artifacts > GwSpiders; unzip.
2. Qonzer File Manager: create `Plugins/GwSpiders/`, upload `manifest.xml` and `GwSpiders.dll`, restart.
3. World settings: Enable spiders can stay **on** (the plugin takes over). Keep the bot limit high (1000 is fine) so raids have room.

The log should show `GwSpiders: join fix on (checkpoint True, bots True, clean-up True).` and `GwSpiders ready`.
