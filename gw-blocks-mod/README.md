# Golden's Building Blocks Mod: old concrete IDs (v5)

Adds to mod.io 6572679 so old blueprints with the "gregs tools" / AQD concrete keep every block:
- `Data/CubeBlocks/GW_OldConcreteIDs.sbc` (made by `make_aliases.py`): every block again under its old `AQD_` ID,
  hidden from the G menu, same model, stats and components (GW_Concrete). Name shows "(old)".
- `Data/ResearchBlocks_OldConcreteIDs.sbc`: unlocks the old IDs with the same research as the new blocks.
- `Data/Scripts/GoldensOldConcrete/OldConcreteSwitcher.cs`: server only. When a projector shows a blueprint with old
  blocks, it reloads the projection with the new GW_ blocks and tells the owner in chat. Blueprints with
  rotors/pistons/hinges (possible subgrids) are left on the old IDs, which work the same.

Rebuild: unzip the current mod, `python3 make_aliases.py <mod folder>`, copy the script, zip, upload to mod.io.
