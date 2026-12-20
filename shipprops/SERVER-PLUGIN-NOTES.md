# GW Ship Propellers: what the server plugin does

The mod is data only and works with **no plugin at all** (personal Xbox and PC worlds): there every propeller is a
plain electric atmospheric thruster that pushes in water or air and never in space. Everything server-side lives in
the **GwWater** plugin (branch `gwwater-sub` = GwWater 1.3; the propeller rule below is the commit on
`gwwater-sub-shipprops`).

## What GwWater does for these blocks

* **Which blocks:** every `IMyThrust` whose subtype starts with `GW_Propeller_` counts as a propeller
  (`WaterEngine.IsPropeller`, constant `PropellerPrefix`), on top of the `PropellerSubtypes` config list. New designs
  and sizes need no config change.
* **Rule:** with `PropellersNeedWater` true (default), a propeller out of water is switched off (`Enabled = false`,
  a normal synced property, so Xbox clients need nothing), and switched back on under water. Under water every other
  thruster is switched off instead (`ThrustersWorkUnderwater` false).
* **Never fights players:** GwWater only switches back on the blocks it switched off itself; a block the player turned
  off stays off. The list is saved (`Instance/GwWater-thrusters.txt`) so a restart keeps it right. `!water off`
  switches everything it stopped back on before the plugin is removed.
* **Pilot note:** a short on-screen message, at most every 20 s, says why propellers or thrusters stopped.
* Block definitions (thrust, power) are never changed at runtime: the numbers are the same with or without the plugin.

## Things to check in game

* GwWater tests "under water" at the block's position. For the big blocks (5x5x5, 7x7x7) that is the box centre, so
  a propeller half out of the water still counts as wet or dry by its centre. Paddle wheels sit half out of the water
  by design: mount them so the box centre is below the surface.
* Planets with no sea: propellers are always "out of water" there, so they stay off on GW servers.
* Space: the game already gives atmospheric-type thrusters zero thrust; nothing extra needed.
