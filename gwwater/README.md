# GwWater 1.7 (Torch plugin)

**New in 1.4: calmer water and propellers that push** (needs GW Ballast Tank mod 1.2 for the new propeller force):

- **The water leaves standing and hovering players alone** (`CalmPlayers`). It only pushes a player who is falling,
  jumping or drifting without a jetpack. Before, a hovering player's own game and the server kept correcting each other.
- **Smooth piloting in the water** (`SmoothPilotInWater`). The pilot's game normally guesses the ship's movement ahead,
  but it knows nothing about the water. While a piloted ship is in the sea the server's movement is used instead, so
  the ship reacts a touch later but doesn't jump back. Plugin only; the log says if a game update breaks it.
- **One push per ship per tick** instead of up to nine plus one per tank. The result is the same to the last digit.
- **Stronger propellers**: 1,200 kN large and 180 kN small (were 486 and 72), same power, and the water drags less along
  the way they push (`ForwardDrag`).
- **Heavy ships glide** (`HeavyShipGlide`): above 100 t the drag per tonne shrinks with the ship's weight, so a 6,000 t
  ship reaches 30 m/s with 10 large propellers (24 MW), or about 20 when fully under water. Small boats feel the old drag,
  and above 45 m/s the water holds every propeller ship back (`PropellerTopSpeed`), however many propellers it has.
  The Submarine panel shows the top speed to expect, or says to add propellers.
- **Propellers no longer flicker at the waterline**: they start when the blades touch the water and stop only when the
  whole block is out of it.

| 1.4 setting | Default | Meaning |
|---|---|---|
| `ForwardDrag` | 0.25 | Share of the water drag that is left along the way the propellers push (1 = the 1.3 drag) |
| `HeavyShipGlide` | 0.5 | How much heavy ships glide: drag x (`GlideFromTonnes` / weight) ^ this. 0 = off |
| `GlideFromTonnes` | 100 | Ships up to this weight get the full drag |
| `PropellerTopSpeed` | 45 | m/s where the water starts to hold propeller ships back. 0 = no limit |
| `CalmPlayers` | true | Leave players alone who stand or use a jetpack |
| `SmoothPilotInWater` | true | The pilot's game follows the server while the ship is in the sea |

**1.3.1 (after the first live test):** a tank that won't come up is almost always set to dive. The slider is the
vanilla "Virtual Mass" one, so more mass means more water in the tank: **200 = full dive (no lift), 100 = normal
boat, 0 = blow the tanks (rise fast).** A newly built tank starts at 100 (checked in the CI test). `!water sub`
now also works when you stand next to a lone tank (no cockpit needed, within 50 m), tells you how to float when
the slider is in the dive or hold range, and says when a tank is not fully welded (no lift until it is). Every
`GW_Propeller_*` block (GW Ship Propellers mod) counts as a propeller.

**New in 1.3: real submarine building rules** (needs GW Ballast Tank mod 1.1):

- **Only Ballast Tanks make a ship float.** A hull, rover or wreck without working tanks sinks (`HullBuoyancy` 0;
  set it to 2 for the old "everything floats"). Each tank lifts a fixed weight when it is under water:
  1x1x1 large 40 t, **3x3x3 large 2,560 t (64x)**, 1x1x1 small 1 t, 3x3x3 small 64 t. A 3x3x3 tank takes 27 times
  the space but lifts 64 times as much, so condensed builds win. The slider still means the same (0 blow,
  100 normal, 140-160 hold depth, 200 dive), but never gives more than the tanks hold: a ship heavier than its
  tanks sinks. A wrecked tank floods (shoot a sub's tanks to sink it); a switched-off tank keeps its air.
- **Thrusters stop under water.** Hydrogen, ion and atmospheric thrusters below the surface are switched off by
  the water and switched back on when they come out (only the ones the water switched off; the list is saved
  in `Instance/GwWater-thrusters.txt` so a restart keeps it right). The pilot gets a short on-screen note.
- **Electric propellers** (GW Ballast Tank mod 1.1) are the only thrusters that work under water. Near the sea
  they only work in water (switched off above it). They are copies of the small atmospheric thruster (a fan, runs
  on power) with 1.85 times its force and the vanilla atmosphere curve, so far from the sea they are an ordinary
  atmospheric thruster and in space they do nothing (never a free electric space thruster).
- The Submarine panel shows tank lift vs ship weight ("TOO HEAVY, add tanks") and propellers/thrusters.
- **Waves calm boats down.** Bobbing and rocking at the waterline now die out in 2-3 seconds instead of 10-20
  (`SurfaceDamping`). It only works at the surface: dive and climb speeds under water and turning are unchanged.
  Small light grids (a lone small-grid tank, a bit of debris) no longer rock forever, which also saves network
  traffic.

**Before you install 1.3 on the live server:** every ship sitting in the sea without Ballast Tanks will sink to
the sea floor. Tell players first, or start with `!water set HullBuoyancy 2` and turn it to 0 later. Before
removing the plugin for good, type `!water off` once so it switches every thruster it stopped back on.

| 1.3 setting | Default | Meaning |
|---|---|---|
| `HullBuoyancy` | 0 | Lift of grids without working tanks (x weight). 0 = they sink |
| `BallastLift` | `GW_BallastTankLarge=40, GW_BallastTank3x3Large=2560, GW_BallastTankSmall=1, GW_BallastTank3x3Small=64` | Tonnes each tank lifts |
| `DefaultBallastLiftTonnes` | 40 | For tank subtypes not in the list |
| `ThrustersWorkUnderwater` | false | true = thrusters keep working under water |
| `PropellersNeedWater` | true | Propellers only work in water |
| `PropellerSubtypes` | `GW_PropellerLarge, GW_PropellerSmall` | Blocks that count as propellers. Every `GW_Propeller_*` block (GW Ship Propellers mod) always counts too |
| `SurfaceDamping` | 3 | How fast bobbing and rocking at the waterline die out (per second, 0 = off) |


**New in 1.2: safeguards for a busy Xbox server** (same water feel, same submarine numbers as 1.1):

- **Bad settings can't break the server.** Every setting is pulled into a safe range when it is loaded or
  changed (typos, NaN, Infinity or huge numbers in `GwWater.json` or `!water set` used to be able to throw ships
  into space or crash physics). Extra dry areas are capped at 64.
- **Lag protection.** When the server's sim speed stays under 0.6, when more than 120 grids sit near the sea, or
  when the water costs more than 1.5 ms per tick, grids are updated in turns (every 2nd to 4th tick, with a
  bigger push each time, so boats behave the same). It goes back to normal by itself. `!water status` shows it.
- **Debris is cheap.** Loose wreckage (3 blocks or fewer, no cockpit or seat) is updated every 4th tick.
- **Item cap.** At most 300 dropped items float at once; the rest sink like vanilla (no ore-pile lag at sea).
- **Crash recovery.** One broken grid is skipped instead of stopping the water for everyone. If the whole update
  fails, the water pauses 10 s and retries; after 5 failures it stays off until `!water on`, but it is never
  switched off in `GwWater.json`, so a restart always brings the water back (1.1 saved it as off and left every
  sub sinking after a restart).
- **Grids already broken by the game's physics** (NaN speed) are left alone instead of being pushed further.
- **Chat spam guard.** `!water hud on|off` (which writes the settings file) works once every 3 s per player.


The ocean for Golden's Wasteland Season 4 ("GW Wasteland S4" planet, subtype `GWWastelandS4`).

- Players and dropped items that go below sea level float back up. Ships float only with Ballast Tanks (1.3).
- Under water ships move with propellers (1.3); above the water their normal thrusters work.
- Water drag slows everything down, so a boat comes to a stop when the thrusters stop, and boats right themselves.
- **Submarines (new in 1.1):** with the **GW Ballast Tank** block mod, a tank's slider makes a ship float, hold
  depth or dive (see below).
- **Dry places (new in 1.1):** the two open-pit mines and the frozen-falls chasm (below sea level but not joined
  to the ocean), anything below the original ground (dug tunnels, shafts and caves) and the inside of closed
  hulls and underwater bases are dry: nothing floats there.
- Runs only on the server. Xbox and PC players need nothing extra (the server is in charge of ship and player
  physics in multiplayer). The Ballast Tank is a data-only block mod, so console players can build it.

Sea level is the planet's coastline: 0 m on the GW Wasteland S4 height maps (the planet's base radius). The
ocean floor is about 900 to 1,000 m below it.

## New in 1.7: haze under water

- **The deeper, the closer and darker.** Under water everything fades out with distance, and the light goes with depth: red
  first, then green, until it is almost black below 200 m. From a few metres down the sea floor is out of sight.
- **Xbox and PC players see it, and nobody installs anything.** It is the game's own weather fog. The planet mod (2.0) holds
  the haze for 78 depths, and the plugin tells every player near the sea which one belongs to his camera. It needs that
  planet; with an older one the plugin says so and the water stays as it was.
- **It starts right at the surface**, with the waves on too. The air above stays clear.
- **Whoever steers a ship sees further** (about 3 times as far as a swimmer with a ship of 80 m), so that the ship stays in
  view from behind.
- **Rooms with air stay clear**, also cockpits and decks below the waterline, the three dry areas and mines under dry land.
  Through a window the water still has its haze.
- **Real weather is left alone.** Storms look as before above the sea and reach everybody. The haze is only in what the
  players get, never in the server's own list of weathers.
- An admin who changes the weather while he is at sea changes the real weather, as always.

| Command (admin) | What it does |
|---|---|
| `!water haze` | How it is set and how many players see it |
| `!water haze on` / `off` | Haze or clear water. Everybody at sea sees the change within a second |
| `!water haze light` / `normal` / `thick` | A swimmer near the surface sees about 75, 50 or 33 m |

| 1.7 setting | Default | Meaning |
|---|---|---|
| `Haze` | true | Haze under water |
| `HazeLook` | normal | `light`, `normal` or `thick` |
| `HazeDarkMeters` | 200 | How deep it is almost black by day (30 to 2000) |

Limits, from the game: in the outer part of a storm the haze is thinner for the pilot of a boat who turns the camera under
water, and holes dug deeper than 50 m into the sea floor have none.

## New in 1.6: waves

- **Real moving waves** (`!water waves on|off|calm|normal|storm`, off by default). Xbox and PC players see them: they are
  hidden blocks of the GW Ballast Tank mod (1.3) that the plugin moves around the players, so nobody installs anything.
  They need the round sea of the planet mod (1.9); without it the plugin says so and leaves them off.
- **Boats rock.** A ship rides on the shape of the very model that is shown. A small boat follows every wave, a long ship lies
  on several at once and hardly moves, a boat docked to a base stays still, and a submarine deep down feels nothing.
- **Fast boats skip from crest to crest.** From 3 m/s up, and fully from 8 m/s, a ship takes the lowest way over the waves
  that it could really fly: it never drops faster than 6 m/s² nor climbs harder than 8 m/s². So a boat at full speed neither
  ploughs through the waves nor shakes its crew.
- Near land the waves are always the calm ones (`WaveShoreDepth`), and over the dry pits there are none.
- The pieces of the sea have no body: nothing can hit them, they belong to nobody and are never saved in the world.
- When the waves are switched on, the sea around the players rises by about 3 m once, over 12 seconds.

| 1.6 setting | Default | Meaning |
|---|---|---|
| `Waves` | false | Moving waves on or off (`!water waves`) |
| `WaveSize` | normal | `calm`, `normal` or `storm` |
| `WaveSpeed` | 6 | How fast they run, m/s |
| `WaveRocking` | 1 | How much ships follow them: 0 = not at all, 1 = as they look, up to 2 |
| `WaveShoreDepth` | 10 | Where the sea is less deep than this, only the calm waves are used |
| `WavePatches` | 4 | Places with real waves at the same time; far apart players beyond that see the painted ones |

## New in 1.6: ships float level

- **The water sees the hull, not the box around everything.** It works with a box that weighs and turns like the ship's own
  blocks. For a plain hull nothing changes. A mast, a crane arm or a big propeller behind the ship no longer counts like
  hull: a mast used to push the deck under water or tip the boat over, and a big propeller pulled the bow down.
- **Ships float level however their cargo lies**, stay upright when they are high and narrow, and turn level under water too.
- **Small-grid boats sit higher** (`MinGridHeight` 0.6 instead of 2.5), with their deck above the water.
- **The open decks of a ship with air vents have air.** The game gives everybody inside such a ship's outline the air of
  its corner, which is under water, so people on deck lost health.

## New in 1.6: the crush zone follows the sea floor

- **Crush depth** (`CrushDepth`, off by default: `!water set CrushDepth true`). Everything in the last `CrushZoneMeters` (50)
  above the sea floor breaks, wherever the sea is deeper than `CrushMinDepthMeters` (40). Submarines can dive as deep as they
  like as long as they stay above that; wrecks and other litter that sink to the bottom are cleaned up.
- **60 second warning** (`CrushGraceSeconds`). Everyone aboard or within 40 m sees a red countdown with the metres to go up,
  and hears a beep every 15 s and in the last 10 s. The owner gets a chat message. From `CrushWarnMeters` (30) above the
  zone, pilots are told that it is near.
- **Then it goes fast** (`CrushMinutes`, 2). The first blocks break at once, the last ones after two minutes. A ship that
  comes up in time keeps what is left.
- `CrushWhere` picks where the zone is: `floor` (default, as above), `depth` (everything deeper than `CrushBelowMeters`, 100)
  or `deepest` (1.5's way: only the lowest `CrushZoneMeters` of the whole sea, from `DeepestSeaFloorMeters`).
- A `GwWater.json` of 1.5 gets the new numbers once, where it still had the old defaults.
- Not crushed: grids that other plugins or safe zones protect from damage, blocks dug into the rock, and the dry areas.
- The work is spread out: at most `CrushBlocksPerTick` (12) blocks and `CrushBreaksPerTick` (2) breaks a tick, and no new
  block is started after 1 ms.
- Run `!water deep` before switching it on in a world that already has builds: what breaks is gone for good.

## New in 1.5: no air under water

- **No air under water** (`NoOxygenUnderwater`). An open helmet under water uses up health; a closed helmet with oxygen is
  fine. Sealed rooms with air, dry areas, tunnels under dry land and the open lower decks of a floating ship keep their air.

## Install / upgrade

1. Take `GwWater-1.7.0-plugin.zip` (manifest.xml + GwWater.dll). Upload it, as it is, to the Torch server's
   `Plugins` folder and delete the old GwWater zip. Same plugin GUID, so Torch replaces 1.0-1.3.
2. Add the **GW Ballast Tank** mod (1.3, before the plugin) to the server's mod list. It has the tanks, the propellers and
   the waves. The waves also need planet 1.9 or newer, the one with the round sea, and the haze needs planet 2.0.
3. Restart. `Instance/GwWater.json` keeps your 1.0 settings; the new settings are added with their defaults.
4. Optional: the planet 1.5.1 update cuts holes in the visible sea over the two mines and the chasm, so they no
   longer look flooded (the physics treats them as dry either way).

5. Try the waves with `!water waves on`. They stay off until an admin does that.

Never run the 1.0 plugin together with the PC water planet's script: both would lift (double lift). 1.1/1.2 and
the PC script (1.1/1.2) find each other: while this plugin runs, the script stands by.

## Commands

| Command | Who | What |
|---|---|---|
| `!water help` | everyone | Lists the commands |
| `!water here` | everyone | How high above (or deep under) sea level you are, and whether the spot is dry |
| `!water sub` | everyone | The ballast tanks of the grid you sit in (or of the nearest grid with tanks within 50 m): slider, lift, control |
| `!water hud on` / `off` | everyone | Shows or hides your Submarine panel |
| `!water status` | admin | On/off, what is floating, cost per tick, whether the PC script is in the world |
| `!water deep` | admin | Crush zone status and the grids that are in it now |
| `!water waves on\|off\|calm\|normal\|storm` | admin | Moving waves (1.6). Alone it says what is on |
| `!water sealevel <m>` | admin | Moves sea level (0 = coastline) |
| `!water set <name> <value>` | admin | Changes a setting live, e.g. `!water set Buoyancy 2.5`. `!water set` alone lists them |
| `!water on` / `!water off` | admin | Switches the water on or off |
| `!water reload` | admin | Re-reads `GwWater.json` after editing it |
| `!water dryzones` | admin | Lists the dry areas (built-in and extra) and whether each is on |
| `!water dryhere <radius m> [name]` | admin | Adds a dry area centred where you stand (e.g. a new pit dug below sea level) |
| `!water dryremove <n>` | admin | Removes extra dry area number n |

## Submarines (GW Ballast Tank)

| Slider | Meaning | Lift (x weight) |
|---|---|---|
| 0 | BLOW TANKS | 3.0 |
| 100 (default) | NORMAL boat | 2.0 |
| 140 to 160 | HOLD DEPTH, the tanks trim themselves (up to 15% of the weight) | 1.0 |
| 200 | DIVE (full) | 0 |
| tank off/damaged | floats on its hull | 2.0 |

In between, the lift changes linearly (100 to 140: 2.0 down to 1.0; 160 to 200: 1.0 down to 0). The lift moves
toward the new value at 0.5 x weight per second. All tanks of a ship (including grids joined by rotors, pistons
or connectors) count together, weighted by size. One large tank controls 1,000 t, one small tank 50 t; a
heavier ship only gets that share of the effect. The game pulls a working Space Ball down with its virtual mass;
in water GwWater cancels that pull at each tank.

Seated pilots see a "Submarine" panel (top right) with depth, sea floor below, slider meaning, lift, rising or
sinking, and tanks/% control. It updates once a second without sound.

## Settings (`GwWater.json`)

| Setting | Default | Meaning |
|---|---|---|
| `Enabled` | true | Water on/off |
| `Planets` | `["GWWastelandS4"]` | Planets that have the ocean. Empty or `*` = every planet |
| `SeaLevelMeters` | 0 | Sea level above the planet's base radius |
| `MatchVisibleSurface` | true | Float on the triangles of the visible sea (see below) instead of a perfect sphere |
| `SurfaceModel` | `Models/Environment/Sky/CloudSphere.mwm` | Model the visible sea is made of (read from the game's Content folder) |
| `Buoyancy` | 2.0 | Lift at full depth, times the weight. 2 = floats half under water |
| `SelfRighting` | 0.5 | Share of the lift spread over the grid's corners, which keeps boats upright |
| `LinearDrag` | 0.6 | Share of speed lost per second at full depth |
| `QuadraticDrag` | 0.02 | Extra drag per m/s. Ordinary boats top out around 15 to 20 m/s |
| `VerticalDrag` | 0.8 | Extra damping on bobbing up and down |
| `AngularDrag` | 1.5 | Share of spin lost per second |
| `SurfaceDamping` | 3 | 1.3: extra damping of bobbing and rocking at the waterline (waves); none deep under water |
| `MinGridHeight` | 0.6 | Smallest height used for flat rafts, so they don't bounce |
| `MaxFloatingMassKg` | 0 | Grids heavier than this sink. 0 = everything floats |
| `FloatPlayers` | true | Players float up and feel water drag |
| `PlayerBuoyancy` | 1.3 | Player lift, times their weight |
| `PlayerDrag` | 1.5 | Water drag on players |
| `TopUpHydrogenInWater` | false | Keep jetpack hydrogen full while in water |
| `FloatItems` | true | Dropped items and ore float |
| `ScanIntervalTicks` | 60 | Regular look for things near the sea (new grids are also picked up within 5 ticks) |
| `DryUnderground` | true | Below the original ground (dug tunnels, shafts, caves) is dry |
| `DryInsideGrids` | true | Inside a closed hull or base (blocks above and below along "up") is dry |
| `UseBuiltInDryZones` | true | The two open-pit mines and the frozen-falls chasm are dry |
| `ExtraDryZones` | [] | More dry areas (`!water dryhere` adds them) |
| `Ballast` | true | Ballast Tanks work |
| `BallastSubtypes` | `GW_BallastTankLarge`, `GW_BallastTankSmall` | Space Ball subtypes that count as ballast tanks |
| `BallastChangePerSecond` | 0.5 | How fast the lift follows the slider (x weight per second) |
| `BallastTonnesPerLargeTank` | 1000 | Ship mass one large tank controls (0 = unlimited) |
| `BallastTonnesPerSmallTank` | 50 | Same for a small tank |
| `BallastExtraLift` | 1.0 | Extra lift at slider 0 (on top of `Buoyancy`) |
| `SubmarineHud` | true | Show the Submarine panel to seated pilots |
| `HudOff` | [] | Players who turned the panel off (`!water hud off`) |
| `MaxGridsEveryTick` | 120 | Above this many grids near the sea they are updated in turns (0 = never) |
| `DebrisMaxBlocks` | 3 | Grids this small with no cockpit/seat count as debris, updated every 4th tick (0 = off) |
| `LowSimSpeed` | 0.6 | Below this sim speed (smoothed) the water updates half as often (0 = never) |
| `CostBudgetMs` | 1.5 | Above this cost per tick the water updates less often (0 = never) |
| `MaxFloatingItems` | 300 | Most dropped items that float at once |

Safe ranges (anything outside is pulled back in): Buoyancy 0-10, SelfRighting 0-1, LinearDrag/VerticalDrag/
AngularDrag 0-10, SurfaceDamping 0-20, QuadraticDrag 0-1, MinGridHeight 0.2-100, PlayerBuoyancy 0-5, PlayerDrag 0-20, SeaLevelMeters
-5000 to 5000, ScanIntervalTicks 1-600, BallastExtraLift 0-5, ballast tonnes 0-1,000,000.

The built-in dry areas check themselves when a world loads: each is only switched on if the ground in the
middle of it really is far below sea level (the log says which are on), so they do nothing on other planets
or if the planet changes.

## How it works (cost)

Once a second (and whenever a grid appears) the plugin lists moving grids and items within 150 m of the sea.
Each tick it works out how deep each grid sits from the 8 corners of its hull (1.6: the box that weighs and turns like
its blocks), pushes it up (spread over the corners, so a tilted boat rights itself), and applies drag. Characters are handled every other tick. This
costs a fraction of a millisecond even with many boats; `!water status` shows the real cost.

Static grids (stations) are never moved.

The water engine (`WaterEngine.cs`, `WaterSettings.cs`, `SeaSurface.cs`) is shared word for word with the PC
water planet's mod script (`gwwater-pc/mod/Data/Scripts/GwWater/`), so both behave the same.

## Tested on a real dedicated server

`.github/workflows/test-gwwater-sub.yml` builds this plugin, then starts a real Space Engineers dedicated server
with the planet, the PC script, the Ballast Tank mod and a stand-in for this plugin (`gwwater-pc/ci/harness`)
that runs the same engine code. The test (`gwwater-pc/test/GwWaterSelfTest.cs`) checks, with the plugin running
and then with only the PC script:

- a raft settles at the waterline (no double lift while both are present),
- submarines with one tank hold depth (slider 150), dive (180, 200), surface (100, tank off) and ride high (0),
- a 1,335 t heavy-armour hull with one tank gets only 75% control,
- a loose block inside a closed underwater base and a raft in the open-pit mine do not float up,
- the three built-in dry areas switch on, ground 60 m under the sea floor is dry, open water is wet,
- (1.2) with lag protection forced on (every 4th tick, `MaxGridsEveryTick` 1) the raft still sits at the
  waterline and the submarines still hold depth, dive, surface and ride high,
- (1.2) NaN, Infinity, huge or negative settings and path tricks in `SurfaceModel` are pulled into the safe range,
  and `set` refuses NaN/Infinity.

- (1.4) four ships run flat out: about 100 t and 500 t with one large propeller, 6,000 t with ten, and a tiny boat
  with three. Each must reach its speed, stay upright and keep its propellers running; the game's prediction is really
  off for a piloted ship.
- (1.6) thirteen kinds of ship (with a mast, a crane, a carrier's island, a propeller as big as the boat, cargo on one
  side, two hulls, a submarine) float level in calm water and stay upright in normal and storm waves, and two boats
  run flat out through them; the waves that move them are measured against the triangles that are drawn,
- (1.6) all 170 ship propellers load, push the right way and move the ship they are made for,
- (1.6) the crush zone takes a sunken wreck, warns a ship and leaves everything above it alone.

Each part of the test runs on a server of its own; `[only float props]` in a commit message runs just those.

Results are pushed to the `<branch>-ci-out-<part>` branches (`summary.txt`, full server log, the built plugin zip).

## Known limits

- Console and PC pilots: in the sea the server moves the ship, so steering answers as late as the connection is slow.
  1.4's smoother piloting has not yet been tried by a person on the live server.
- The visible sea is one sphere at 0 m. In a shaft or tunnel dug below sea level on land, the water surface
  still shows across the shaft at 0 m (the physics treats it as dry, so nothing floats there).
- With planet 1.9 the sea is a smooth ball at 0 m, the sea level the map was drawn for. On older planets it is made of
  about 4,000 flat triangles that sit up to ~150 m below that; GwWater floats things on exactly those triangles.
- The waves have not been tried on an Xbox yet. They are a picture without a body, so water shows inside a hull below the
  waterline, and there is no spray and no wake. Parked boats rock while a player is near; ships far from everybody lie flat.
- `SeaLevelMeters` must match the sea layer's `RelativeAltitude` in the planet mod. Leave both at their
  defaults unless you change them together.
