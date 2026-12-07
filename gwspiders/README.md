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

Leave the world's own **Enable spiders** setting **off**. GwSpiders spawns spiders itself through the game's NPC spawner:

- **Ambient:** every 90 s, each player on the ground (within 60 m of the surface, not in a safe zone) has a 20% chance
  (35% at night) of 1 to 3 spiders appearing 60 to 120 m away, never within 50 m of a grid.
- **Limits:** 16 spiders on the server; 4 world bot slots are always left free for soldiers and station crews.
  The world's **bot limit** (Season 3 had 8) must be high enough: 32 is a good start.
- **Despawn:** spiders more than 800 m from every player for a minute, or older than 30 minutes with nobody within
  150 m, are removed. Dead spiders' bodies (with their loot) are removed after 45 s.

## Spider nests

A nest is a pile of three rocks raised out of the planet's own ground (about 8 m across). Because it is ordinary
terrain, it is synced like any terrain edit and needs no mod.

- While a player is within 350 m, a nest spawns 1 or 2 spiders every 40 s, up to 5 alive from that nest.
- Players within 600 m get a **"Spider Nest #n" GPS** and a chat line.
- **Destroy it** by drilling or blowing up the rock: when 35% or less of it is left, it stops spawning, the GPS is
  removed and nearby players are told.
- A new nest appears out in the wild every 45 minutes (up to 6), 700 to 1500 m from a random player on a planet, at
  least 400 m from any grid and 1 km from other nests. Admins can place them by hand.

## Commands

- `!spiders nests`: closest nest and its GPS (everyone).
- `!spiders status` (moderator): counts, bot slots, join-fix state.
- Admin: `!spiders nest here` (12 m in front of you), `!spiders nest auto`, `!spiders nest list`,
  `!spiders nest remove <#>`, `!spiders spawn [n]`, `!spiders clear`, `!spiders fix`, `!spiders on|off`,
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
3. In the world settings: Enable spiders **off**, bot limit about 32.

The log should show `GwSpiders: join fix on (checkpoint True, bots True, clean-up True).` and `GwSpiders ready`.
