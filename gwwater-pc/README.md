# GW Wasteland S4 planet, PC version with working water (GwWater 1.3 mod script)

New in 1.3 (same rules as the GwWater 1.3 plugin; add the GW Ballast Tank mod 1.1 to the world for the tanks and
propellers): only Ballast Tanks make ships float (1x1x1 and a 3x3x3 tank that lifts 64 times as much; a hull
without tanks sinks, `/water set HullBuoyancy 2` brings back "everything floats"), normal thrusters stop under
water, electric propellers are the only thrusters that work under water, and waves calm bobbing and rocking at the
waterline (`SurfaceDamping`).

`mod/Data/Scripts/GwWater/` is a mod script that does what the GwWater Torch plugin does: things float on the
planet's sea, water drag slows them down, Ballast Tanks make submarines, and the mines, chasm, dug tunnels and
closed hulls are dry. It is added to the planet mod to make a PC-only mod.io listing (Xbox can't run mod
scripts, so the Xbox listing stays data-only and the Golden's Wasteland server uses the plugin instead).

- `WaterEngine.cs`, `WaterSettings.cs`, `SeaSurface.cs`: the water itself. The GwWater plugin compiles these same
  files (see `gwwater/GwWater.csproj`), so the plugin and the script behave the same.
- `WaterSession.cs`: the mod-script host: settings in world storage (`GwWater.xml`), chat commands
  (`/water`, `/water here`, `/water sub`, `/water hud on|off`; admins `/water on|off|reload|sealevel|set|dryzones|dryhere|dryremove`),
  client/server messages. Clients only work out their own piloted grid and character (prediction); the server
  is in charge.
- No double lift: the plugin sends a message every second while it runs; the script then stands by and uses the
  plugin's settings. When the plugin stops, the script takes over again within 3 seconds.

Build the PC upload with `make_pc_release.py` (in the project's `season4/gwwater-pc/` folder):
`python -I make_pc_release.py <xbox planet zip> mod/Data/Scripts/GwWater <out zip> <version>`.

## CI test

- `planetdata/` holds the Data and Models (no textures) of the newest planet with its sea and its haze (2.0), for the test.
- `test/GwWaterSelfTest.cs` is CI-only (never shipped). On a real dedicated server it spawns the planet, then
  (1) with a stand-in for the plugin running checks that the script stands by and that rafts, submarines, an
  underwater base and a raft in the open-pit mine behave, and (2) with the stand-in off checks the same with the
  script in charge, plus the ballast numbers for a heavy hull, and (3) the same again with lag protection forced
  on (grids updated every 4th tick). 1.3 adds the 3x3x3 tanks (large and small grid, spawned alone), hulls
  without tanks sinking, thrusters switched off under water and back on above it, and a battery-powered propeller
  driving a submarine under water. It also checks that bad settings are made safe and logs a gravity calibration.
- `ci/harness/`: the dedicated server launcher (Harmony patches so it loads local mods) and `CiHost.cs`, the
  plugin stand-in that runs `gwwater/src/ServerWater.cs` with the shared engine.
- `ci/ScriptCheck.csproj`: compiles the scripts and the test with C# 6 against the game's DLLs.
- Workflow: `.github/workflows/test-gwwater-sub.yml`; results go to branch `gwwater-sub-ci-out`.
