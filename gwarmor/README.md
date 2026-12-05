# GwArmor: change a base's or vehicle's armor (Torch plugin)

Players look at their base or vehicle and type one command to turn its armor into another family, shape for shape:
light armor, heavy armor, Golden's condensed heavy armor, or one of the three Golden's concrete types
(Golden's Building Blocks Mod, mod.io 6572679). The components come out of the grid's own cargo, and the old
armor's components go back in (like grinding it).

**Status: v0.2.0, install-ready, not installed, not tested in game.**

## Commands

| Command | Who | What |
|---|---|---|
| `!armor` | everyone | help |
| `!armor heavy` | owner / faction | shows the cost for the grid you look at, and what's missing |
| `!armor heavy confirm` | owner / faction | does it (needs the quote above for the same grid in the last 2 minutes) |
| `!armor admin reload` | admin | reload `Instance/GwArmor.json` |
| `!armor admin skins` | admin | list the loaded skins and show which one concrete blocks get |
| `!armor admin backups` | admin | list the 15 newest backups |
| `!armor admin restore <n>` | admin | put a grid back exactly as it was before a conversion |

Types: `light`, `heavy`, `condensedheavy`, `concrete`, `reinforced`, `condensedconcrete`
(short forms: `h`, `heavy+`, `c`, `rc`, `condensed`…).

## How it works

1. **Which blocks.** Every block is matched to the same shape in the target family, from the loaded definitions
   (vanilla + mods + the server's overrides). The naming rules are the ones the Blueprint Optimizer site uses:
   vanilla light ↔ heavy pairs, `GW_CondensedArmor_<vanilla heavy>`, the 6 basic `GW_LG_` concrete shapes, and the
   84 BRASS shapes per family (`GW_BR_Light_/Heavy_/HeavyArmor_/Concrete_/Reinforced_/Condensed_`). Two blocks only
   match when they have the same type, grid size and cell size, so the layout never changes.
   Shapes the target family doesn't have are left alone (e.g. concrete has no round armor, and no small grid).
2. **Cost.** Full cost of the new blocks, minus the old blocks' components × `RefundPercent` (default 100).
   Positive amounts are taken from the grid group's inventories the player can access (cargo containers first);
   negative amounts are put back. Damaged or unfinished blocks are skipped (so it can't be used as a free repair).
3. **Swap.** The game can't change a block's type in place, and removing armor block by block can split a grid.
   So the whole mechanical group (rotors, pistons, hinges) is saved to a backup file, edited, closed, and spawned
   back from the edited copy with the same entity ids, positions, colors, skins, owners, cargo and settings.
   If the new copy fails to spawn, the original copy is spawned instead (payment included).

## Safety checks (all must pass)

- Player owns the grid or is in the owner's faction (`FactionMayConvert`).
- Nothing docked or locked to it (connectors, landing gears) – undock first.
- Nobody in a seat or cryo pod, nobody controlling a block on it (turrets, remote control).
- Ships standing still (`MaxSpeed`, 0.5 m/s). Stations always pass.
- At most `MaxBlocksInGroup` blocks (40,000) and one conversion per player per `CooldownSeconds` (300).
- Paused while GwCleanup's `!pvp` lockdown is on (`BlockDuringPvpLockdown`).
- One conversion on the server at a time.

## Settings: `Instance/GwArmor.json`

Created on first start. Edit, then `!armor admin reload`. The two you're most likely to change:

| Setting | Default | Meaning |
|---|---|---|
| `RefundPercent` | `100` | share of the old armor's components put back in the cargo (100 = same as grinding, 0 = nothing back) |
| `CooldownSeconds` | `300` | wait between two conversions by the same player |

All settings: `Enabled`, `RefundPercent`, `AllowedTiers`, `LookRange`, `MaxBlocksInGroup`,
`CooldownSeconds`, `QuoteSeconds`, `MaxSpeed`, `FactionMayConvert`, `BlockDuringPvpLockdown`,
`ConcreteSkin` (default `auto`: blocks that become one of the 6 basic `GW_LG_` concrete shapes get the loaded skin
whose name contains "Concrete", Golden's own first; or name a skin; `""`/`none` = keep their skin; BRASS concrete shapes
always keep their skin),
`BackupFolder` (`Instance/GwArmorBackups`), `KeepBackups` (100).

## Build and test

- Game-free rules: `dotnet test gwarmor/tests/GwArmor.Tests` (fixture `blocks.json` = armor blocks from the optimizer
  site's `blockdata.json`).
- Plugin: GitHub Actions "Build GwArmor plugin" compiles against the current Dedicated Server + Torch and uploads the
  artifact **GwArmor** (`manifest.xml` + `GwArmor.dll`).
## Install (only when the owner says go)

1. Open the latest green run of "Build GwArmor plugin" (Actions tab, branch `gwarmor`) and download the artifact
   **GwArmor** (a zip holding `manifest.xml` + `GwArmor.dll`).
2. Stop the server. In the file manager create `Plugins/GwArmor/` and upload both files into it (not the zip).
3. Start the server. The log should show `GwArmor loaded. Refund 100%, cooldown 300 s, ...`; after the first `!armor`
   command it also shows `GwArmor: N convertible armor blocks found` (expect about 1,000) and the concrete skin it picked.
4. `!armor admin skins` in game: check the chosen skin is the concrete one. If not, set `ConcreteSkin` in
   `Instance/GwArmor.json` to the right name and `!armor admin reload`.
5. Do the first in-game test below on a throwaway station before telling players.
6. To remove: delete `Plugins/GwArmor/` and restart. Nothing else in the world depends on it.

## First in-game test

1. Build a small light-armor test station with a cargo container holding steel plates and metal grids. Add a rotor
   with a head and a few armor blocks on it.
2. `!armor heavy` while looking at it: check the cost (light cube 20 plate → heavy cube 115 plate + 40 grid on this
   server, so 95 plate + 40 grid per cube).
3. `!armor heavy confirm`: it blinks out and back. Check colors, skins, the rotor head, the cargo amounts, and that
   terminal settings and names are unchanged.
4. `!armor light confirm` after a fresh quote: plates and grids come back.
5. `!armor concrete`, confirm: check slopes and corners face the right way (the concrete shapes' orientation vs vanilla
   has not been checked in game yet), and that the basic shapes have the concrete skin.
6. Damage one block and check it is skipped. Sit in a seat and check it refuses. Dock a ship and check it refuses.
7. `!armor admin backups`, `!armor admin restore 1`: the station goes back to how it was before step 5.
8. Try it on a small rover (heavy) while it is parked.
