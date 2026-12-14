# GwConcreteConvert (replaces "gregs tools")

Torch plugin for Golden's Wasteland. It takes over the job the old "gregs tools" concrete pack (mod.io 6572103) was
kept around for: players with old blueprints. Any old AQD concrete block that reaches the server is switched to its
twin in **Golden's Building Blocks Mod (mod.io 6572679)** before the game reads it, so nothing gets dropped.

Works for Xbox and PC players alike. Xbox can't run scripts or edit blueprints, so the server does it for them.

## When it converts
| What the player does | What happens |
| --- | --- |
| Loads an old blueprint into a projector | The server converts it, then sends the converted copy to everyone (the player too), so the projection shows the new blocks and can be welded. The player gets a chat line. |
| Pastes a grid (admins / creative) | Converted as the grid is created. |
| Spawns, restores from hangar/garage, world load | Converted as the grid is created. |

Same rules as the Dec 4 world swap and the optimizer site's "Convert old concrete":
`AQD_BR_` → `GW_BR_`, `AQD_Condensed_` → `GW_CondensedArmor_`, `AQD_LG_` → `GW_LG_`,
`AQD_Comp_Concrete` / `AQD_BP_StoneIngot_To_Concrete` → `GW_Concrete`. Welded-in components of unfinished blocks and
cargo are converted too. An old ID with no twin is left alone and logged once.

## Install (only on Greg's go)
1. Download the **GwConcreteConvert** artifact from the latest green "Build GwConcreteConvert plugin" run.
2. Upload `manifest.xml` + `GwConcreteConvert.dll` to `Plugins/GwConcreteConvert/` (or the zip into `Plugins/`).
3. Restart. The Torch log should say `GwConcreteConvert loaded. Enabled=True. Patched: ...` with three entries.
4. "gregs tools" (6572103) stays off the mod list. Nothing else in the world changes.

## Commands (admin)
- `!concrete status` — counts since start, which hooks are active, any old IDs with no match.
- `!concrete reload` — reload `Instance/GwConcreteConvert.json`.

## Config (`GwConcreteConvert.json`)
`Enabled`, `ConvertProjections`, `ConvertNewGrids`, `ResendProjection`, `TellPlayer`, `PlayerMessage`, `LogEachGrid`.

## Test in game
1. On Xbox, load a blueprint made with the old concrete into a projector.
2. Chat should say the blocks were switched; the projection shows concrete where it used to have gaps.
3. Weld a few with a ship welder and a hand welder, then `!concrete status` as admin.
