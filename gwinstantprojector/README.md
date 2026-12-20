# GW Instant Projector (Torch plugin) v0.1.3

Press a **Weld** button and the projector builds its blueprint block by block, taking the components out of
the grid's own cargo. No welders needed. Server-side only, so it works for PC and Xbox players with no client mod.
Idea from the Iron Expanse Instant Projector mod (buttons, size-based timers, components from storage); this is
our own code.

## For players

1. Load a blueprint in a projector as usual and line it up.
2. Put the components in any cargo container, connector or other inventory on the same grid
   (rotor/piston/hinge subgrids and ships docked by connector count too).
3. Add a **button panel** to the grid. Name a button **Weld** (terminal: select the button, *Button name*),
   and drag *anything* into that button's toolbar slot, for example the projector's *On* action.
   The game ignores buttons with an empty slot.
4. Press it. The projector places and welds one block at a time, closest to the projector first.

| Button name | What it does |
|---|---|
| `Weld` or `Print` | Start printing every projector on this grid that has a blueprint |
| `Weld Big Ship` | Start only projectors whose name contains "Big Ship" |
| `Stop weld` / `Stop print` | Stop |
| `Weld status` / `Print status` | Show progress and what is missing |

If a button has no custom name, the button panel's own name is used (so a panel named `Weld` works too).
Names like "Welders" are ignored, so existing welder buttons don't start prints.

Chat works too: `!weld` (nearest projector you can use within 50 m), `!weld <projector name>`,
`!weld stop`, `!weld status`, `!weld help`.

What it does and doesn't do:
- A block is placed only when **all** its components are in storage, so it never leaves half-built frames.
  While something is missing it tells you exactly what, once a minute, and keeps going when you add it.
- It also finishes unfinished blocks and repairs damaged blocks that are part of the blueprint.
- It stops when the blueprint is done, when the projector is turned off or loses power, when the projection is
  removed, on Stop, or after 10 minutes with nothing to build.
- Normal rules still apply: block and PCU limits (full PCU of each block), safe zones (no building or welding
  where a safe zone forbids it), DLC blocks, ownership. Blocks belong to the projector's owner.
- Who can start a print: the projector's owner, or a member of the owner's faction. "Share with all" is not enough.
  Components only come from cargo that both the owner and the player who pressed Weld could open.
- It never prints onto a grid that offline protection or the PvP lockdown has locked, or onto a grid owned by
  someone outside your faction. A print stops if the projector changes owner (hacked) or you lose access.
- Speed: 0.5 s per large-grid block, 0.2 s per small-grid block, more for blocks that fill several cubes
  (up to 8x). All configurable.

## Multigrid blueprints

With our **GW Multigrid Projector** (v1.7.0-gw3) installed, prints build every subgrid: rotors, pistons
and hinges get their heads (Multigrid Projector places them) and the printer welds them and carries on with
the subgrid. Without Multigrid Projector only the main grid is built (the game's normal projector only keeps
the largest grid).

How it hooks in: for multigrid projections the printer calls the projector's normal `Build` method, which our
MGP build routes to the right subgrid, then welds the new block from storage. MGP's API (found by reflection,
GW or upstream GUID) tells it which blocks are buildable and when each subgrid is complete.

Reminder from the MGP notes: a player loading a multigrid blueprint through the normal projector screen still only
sends the largest grid (vanilla client). Use `!mgp copy` / `!mgp load` from our MGP build to get all grids into
the projector, then press Weld.

## Install (only on Greg's go)

1. Download the `GwInstantProjector` artifact from the latest green run of the
   *Build GwInstantProjector plugin* workflow (branch `gwinstantprojector`).
2. Stop the server. Make a folder `Plugins/GwInstantProjector/` and put `manifest.xml` and
   `GwInstantProjector.dll` in it.
3. Start the server. The Torch log should say `GW Instant Projector loaded` and, after the world loads,
   `Using Multigrid Projector API ...` (or `Multigrid Projector not installed`).
4. Test on a small blueprint first: button named Weld, a few steel plates short, check the "waiting for" message,
   add them, check it finishes. Then a rotor blueprint loaded with `!mgp load`.
5. Rollback: delete the `Plugins/GwInstantProjector/` folder and restart. Nothing is stored in the world.

## Config: `Instance/GwInstantProjector.cfg`

Created on first start. `!weld reload` (admin) reloads it.

| Setting | Default | Meaning |
|---|---|---|
| Enabled | true | Master switch |
| AllowButtons / AllowChatCommand | true / true | Which ways players can start prints |
| CommandRangeMeters | 50 | `!weld` search range |
| SecondsPerBlockLarge / Small | 0.5 / 0.2 | Print timer per block |
| ScaleBySize / MaxSizeScale | true / 8 | Bigger blocks take longer |
| WaitForAllComponents | true | Only place a block when all its components are there |
| UseDockedGridStorage | true | Also take from ships docked by connector |
| FinishAndRepairBlocks | true | Weld up unfinished/damaged blueprint blocks |
| IdleStopSeconds | 600 | Stop after this long with nothing built |
| WaitingMessageSeconds | 60 | How often to repeat the "missing" message |
| MaxJobs / MaxJobsPerPlayer | 10 / 2 | Concurrent prints |
| MaxBlockActionsPerTick / ChecksPerTickPerJob | 6 / 60 | Server load limits |
| CheckFullPcu | true | Check the block's full PCU against the owner's limit before placing |
| UseMultigridProjector | true | Use MGP for multigrid blueprints when installed |

Admin chat: `!weld list`, `!weld stopall`, `!weld reload`.

## How it builds (for maintainers)

- Single grid (no MGP): same steps as the game's `MyProjectorBase.BuildInternal` (SE 1.211, decompiled in CI on
  branch `instant-projector-research`), but with the projector as the builder entity because the game only
  accepts a character or ship welder there. The block is placed as an empty frame with
  `MyCubeGrid.BuildBlockRequestInternal(..., isProjection: true)` (does the game's placement, safe zone, DLC and
  research checks).
- Then `MySlimBlock.MoveItemsToConstructionStockpile` from each storage inventory and
  `IncreaseMountLevelToDesiredRatio(1)`. Whatever the frame already counts as installed is removed from storage too,
  so the cost is exactly the block's component list.
- Button presses come from `MyVisualScriptLogicProvider.ButtonPressedTerminalName`, which the game raises on the
  server with the presser's identity.

## Review history

- 0.1.0 (Dec 13): first build.
- 0.1.1 to 0.1.3 (Dec 20): three rounds of the Claude Code review agent (high effort). Fixed: a print that waited for
  components never resumed; multigrid prints could charge twice for one block; strangers could start prints on
  "share with all" projectors and spend private cargo; limits skipped when CheckFullPcu was off; "done" too early
  or too late around unfinished frames; safe-zone welding rule; MGP not scanned yet; projector hacked mid-print.
  Also Dec 14 (another thread): no printing onto protected/locked grids or someone else's grid.
