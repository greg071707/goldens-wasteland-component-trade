# GwHacking (Torch plugin)

Server-side replacement for the **script** of the mod "Hacking Computer v3" (mod.io 2955368).
The mod stays in the world for its blocks and models. On the server the plugin stops the mod's
own script from loading and does the hacking itself, with Golden's Wasteland rules.

## How hacking works
- A hacking computer (LargeHackingBlock / SmallHackingBlock) takes enemy blocks it can reach one at a time:
  its own grid, plus grids joined by rotors, pistons, connectors or locked landing gear.
- One attempt every 2 s. Chance = 1 in (Computer components in the block), never better than 1 in 2.
  Subgrid blocks are twice as hard. After 10 failures it moves to another block.
- A working firewall (LargeFirewallBlock / SmallFirewallBlock) in reach is always hacked first.
- Blocks must be working (on and built). Blocks with no Computer components can't be hacked (same as the mod).
- The hacking computer needs power, must be on, must be owned by a player, and can't work inside a safe zone.

## Balance and exploit fixes
- **Offline protection:** grids that offline protection has made invulnerable (old plugin or GwOfflineProtection)
  can't be hacked. Also asks GwOfflineProtection.IsGridProtected (and that plugin hands back any block taken from a protected grid).
- **No log-off escape:** each hack counts as a hit on the target grid (once a minute, 0.001 damage), so the
  defender can't log off mid-hack to get offline protection.
- **No AFK hacking:** the hacking computer's owner must be online.
- **No stacking:** only 1 hacking computer works at a time on one connected group of grids.
- Never hacks: store blocks, contract blocks, vending machines, safe zone blocks, blocks in safe zones,
  unowned blocks, friendly/faction blocks.
- Fixed mod bugs: divide-by-zero on blocks with no computers, chance doubling every check, threading races.
- Defenders who are online get a chat warning (every 2 min per grid). The hacker gets a chat line per block taken.
  Xbox players see these in chat. PC players also get the mod's lights and terminal text.

## Commands
- `!hack` any player: what your hacking computers are doing
- `!hack status` admin: every hacking computer
- `!hack reload` admin: re-read Instance/GwHacking.json

## Safety
If the server can't be stopped from loading the mod's script, or the script is loaded anyway, GwHacking stays
OFF and logs an error, so the two never both run. The mod then works exactly as before.

## Install (only on Greg's go)
1. Upload the build (manifest.xml + GwHacking.dll) to `Plugins/GwHacking/`.
2. Restart. Torch log should show `GwHacking running. Mod script skipped 1 time(s).`
3. Undo: rename `Plugins/GwHacking/manifest.xml` to `manifest-disabled` and restart.

## Changes in 0.1.1 (overnight review, Dec 7)

- Hacking computers are found when they are placed, or when their grid appears (pasted, spawned, split off), through game events. The full scan of every block on the server now runs every `FullScanSeconds` (300) as a safety net instead of every 15 s, which saves game-thread time on a world with 1,400 grids.

## Changes in 0.1.2 (review fixes)
- Only true enemies can be hacked: never faction mates (even unshared blocks) or factions at peace.
- Switched-off or unpowered blocks can be hacked too (powering down no longer makes a grid immune). Firewalls still need power to count.
- The combat tag only applies while an owner of the target (or a faction mate) is online, so an attacker can't keep an offline base from getting offline protection.
- If the GwOfflineProtection check errors, the grid is treated as protected.
- The 1-computer-per-group limit now covers every grid linked by any chain of rotors, pistons, connectors or landing gear.
- The mod script is skipped only for an exact match of mod 2955368 (no other mod can be caught by mistake).
- `!hack` reports read a copy of the list, safe from the Torch console.
- Second review: enemies are decided by player and faction, not the block's share setting ("share with all" no longer protects).
- Targets are only grids directly linked to the hacking computer's grid (no reaching through a third party's hub).
- The 1-computer limit is per attacking faction (or player) per linked cluster, so a defender's own computer can't block the attacker.
- Combat tag only counts online enemy owners (an attacker who owns blocks on the target can't keep it unprotected).
- If GwOfflineProtection is installed but can't be asked, nothing can be hacked (fail closed), with a warning at most once a minute.
