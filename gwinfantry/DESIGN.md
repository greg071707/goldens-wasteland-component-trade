# NPC Infantry (Torch plugin): design

2026-12-04. Golden's Wasteland (Season 3). Working name **GwInfantry**.

## Why
Space Engineers' Warfare 3 update added combat NPCs (CombatAstronaut) with real squad AI: cover, threat awareness, weapon choice, seating. Today players only meet them as enemies. The owner wants players to **hire their own NPC soldiers** to fight beside them. Most players are on Xbox, so everything must work from chat commands with nothing installed on the client.

## What they are
Infantry, not base workers. They fight with the player, follow orders, ride in seats, and do two non-combat jobs: **weld unfinished blocks** and **dig a foxhole when ordered**. They do not mine, drill or grind for any other reason.

## Goals
1. **Hire** with space credits (one-time price, set in config). The owner must be in a faction (a one-person faction is fine); without one, hiring is refused with a message saying so. A new hire arrives with only a welder and a hand drill, like a respawn.
2. **Orders by chat** (`!npc ...`), usable by Xbox and PC players alike. Minimum orders: follow me, hold here, go to a GPS point, attack / engage, get in seats of a grid, get out, weld, dig foxhole, recall (come back to me), list/status.
3. **Seats:** get into free seats (cockpits, passenger seats, turret seats) of a grid the owner names or is looking at/standing on.
4. **Gear from cargo:** NPCs arm themselves from the owner's/faction's cargo containers near them: they take **1 rifle and up to 30 magazines** for it (any hand gun that counts as a rifle, modded included). Welder and drill are standard issue (goal 7), so only weapons come from cargo. Nobody hands gear to an NPC directly; Xbox players just put it in a cargo container. An NPC with no gun says so in chat.
4b. **Welding:** weld the owner's (or the owner's faction's) unfinished/damaged blocks near the NPC, using components from the NPC's own inventory first, then the owner's/faction's cargo in range.
5. **Foxhole:** on order, the NPC plays a drilling action and the plugin cuts a fixed-size hole in voxel terrain at its spot (size in config). Not allowed inside another player's safe zone, near someone else's grid (distance in config), or under any grid.
6. **Modded hand guns:** NPCs use whatever hand guns are in their inventory, including mod guns that are built like vanilla hand guns (rifles/pistols/launchers). Guns from WeaponCore-style mods are not expected to work; list the tested guns in the README.
7. **Death:** free respawn after **30 seconds** at an owner/faction **medical room within 300 m of the owner** (distance in config). If there is none, the NPC waits and the owner is told; it then waits for the owner's respawn command (`!npc respawn`), which works once the owner is within 300 m of one. It respawns with **only a welder and a hand drill** (no gun or ammo); these starting tools are never dropped in its backpack, so dying can't be used to farm tools. The dead NPC drops a **backpack** with its gear, like a player; **anyone can loot it**. After respawning, the NPC goes back for the backpack if it still exists, is within a set distance (config) and no enemy is near; otherwise it re-arms from cargo.
8. **Owner offline:** when the owner logs off, each NPC goes into a free cryo pod on a nearby owner/faction grid if there is one, otherwise it despawns. Its state (name, gear, level of health etc.) is saved either way. NPCs in cryo pods stay in the world as real characters; the server's offline-raid-protection plugin is what protects them, the same as the base. When the owner is back, `!npc deploy` brings them out of cryo, or respawns despawned ones at a medical room within 300 m of the owner (same rule as death). NPCs never act while their owner is offline.
8b. **Who they shoot:** anyone hostile to the owner's faction (players, their NPCs, pirates, encounters, wildlife). **Neutrals only after they shoot the owner**, and then only that attacker (for a time in config). Never the owner, the owner's faction or allies.
9. **Limits start low:** default **2 per player, 20 per server**, both in config, raised later after performance tests.

## Non-goals (v1)
- Base-worker jobs (mining, hauling, grinding, building new blocks).
- Custom NPC models, suits or a hire-terminal block (possible later as a separate data mod).
- Working outside Torch (single-player or non-Torch servers).
- Levels/XP, upkeep fees.

## Anti-goals (fails even if it works)
- Server lag: NPCs must not noticeably drop sim speed at the default caps.
- NPCs griefing: digging, welding or shooting where the owner couldn't legally (other players' grids, safe zones, allies).
- NPCs as an exploit: duplicating gear through death/backpack/respawn, free credits, or immortal guards for offline bases.
- Lost NPCs: a paid NPC vanishing because of a restart, crash or owner disconnect.
- Breaking the game's own NPCs (station crews, encounter squads).

## Constraints
- Torch plugin, same layout and GitHub Actions build as AltitudeGunLock / GwCleanup / GwTrade (repo greg071707/goldens-wasteland-component-trade, own folder and workflow). Plugin is a folder in `Plugins/` (manifest.xml + dll); config in `Instance/`.
- Server-side only. Console players have no mods to install; everything goes through chat.
- Spawning uses the public `IMyNPCSpawnerSessionComponent.SpawnBot` (bot `MyObjectBuilder_HumanoidBot/CombatAstronaut`, owner's faction tag). Movement, seating and combat may call game internals (MyBotNavigation.Goto, MyGridBotPopulator seating, MyCombatAstronautActions) found in the decompiled source (see NPC-AI-SOURCE-MAP.md); internal calls must be wrapped so a game update that changes them disables the feature with a log line instead of crashing the server.
- Credits: the server's existing `!eco` plugin moves credits; NPC purchases must use the same balance players see (vanilla player balance unless the builder finds `!eco` keeps its own).
- Faction rules: NPCs share the owner's faction (goal 8b).
- The server runs an offline-raid-protection plugin; GwInfantry relies on it and does not add its own protection.

## Approaches
- **A. Torch plugin only (picked by owner).** Full access to game internals, best performance (compiled, server-side, reuses the game's AI), nothing for clients. Torch-only.
- **B. Script mod on mod.io.** Portable, but limited to the public mod API: no reliable movement orders, seating or voxel cutting; scripted mods on console are shakier. Rejected.
- **C. Plugin + data mod.** A plus custom NPC types/looks. Deferred; can be added without changing the plugin.

## Calls made by Claude (owner to check)
- (Owner decided) No medical room within 300 m: the NPC waits for `!npc respawn`.
- (Owner decided) Respawn with welder and drill only; guns from backpack or cargo.
- (Claude) The free welder/drill never go into the death backpack, so dying can't copy tools.

## Left to the builder
- Exact command names/aliases beyond the list above, reply wording, help text (follow `SERVER-COMMANDS.md` style).
- Save format for NPC state (JSON in `Instance/`, like the other plugins).
- How "the grid you're looking at" is found for the seat order.
- Welding rate and range; foxhole shape.
- Admin commands: at minimum list all, remove one, remove all, reload config.
