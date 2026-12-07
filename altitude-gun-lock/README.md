# Altitude Gun Lock (Torch plugin)

Server rule for Golden's Wasteland: **guns are for ground vehicles only.** When a grid is more than **800 m above the ground**, the plugin switches its guns off. When it drops back below the limit, the guns come back on.

Aircraft fight with custom missiles. Those depend on AI blocks, so **AI blocks and control blocks are never touched at any height.** That covers AI Offensive, AI Defensive, AI Flight, AI Basic Task, AI Recorder, Event Controller, Custom Turret Controller, cockpits, remote controls, programmable blocks, timers, sensors, warheads, merge blocks, connectors, thrusters, gyros and searchlights.

## What counts as a gun

- Every block the game treats as a gun: fixed guns, rocket launchers, artillery, railguns and all turrets, vanilla and modded. Most weapon mods, Golden's Cannons and AWP included, use these block types.
- Anything else you add under `ExtraWeapons`. WeaponCore weapons are conveyor sorters, so the plugin can't spot them alone. If a modded weapon still fires in the air, add it there.

## How it behaves

- Height is measured from the grid's center to the ground straight below it, like the cockpit's "surface" altitude.
- Grids are checked every second. If a player turns a locked gun back on, it's switched off again straight away.
- **Guns come back below 775 m**, not 800. The 25 m buffer stops guns flickering at the limit (`UnlockBufferMeters`).
- **Only guns the plugin turned off come back on.** If a gun was already off before the climb, it stays off.
- The plugin remembers which guns it turned off, so a restart mid-flight doesn't leave them off for good.
- Pilots and owners get a red chat message when their guns lock or unlock.
- Defaults you may want to change:
  - **Space** (no planet gravity) counts as flying, so guns there lock. Change with `LockInSpace` or `!gunlock space off`.
  - **Stations** (static grids) are never touched. Change with `!gunlock stations on`.
  - **NPC grids** (pirates, drones) are never touched. Change with `!gunlock npc on`.

## Commands

Anyone:

| Command | What it does |
|---|---|
| `!gunlock help` | List of commands |
| `!gunlock check` | Your altitude, and whether your grid's guns are locked |

Admins:

| Command | What it does |
|---|---|
| `!gunlock status` | Show all settings |
| `!gunlock height 800` | Set the altitude limit (meters) |
| `!gunlock buffer 25` | How far below the limit guns unlock |
| `!gunlock on` / `!gunlock off` | Turn the plugin on or off. Off turns every gun the plugin locked back on. |
| `!gunlock space on\|off` | Lock guns in space |
| `!gunlock stations on\|off` | Also check stations |
| `!gunlock npc on\|off` | Also check NPC grids |
| `!gunlock notify on\|off` | Chat messages to pilots |
| `!gunlock reenable on\|off` | Turn guns back on when below |
| `!gunlock interval 1` | Seconds between checks (0.25–60) |
| `!gunlock addweapon <block>` / `removeweapon <block>` | Modded weapons to also lock |
| `!gunlock allow <block>` / `disallow <block>` | Guns that are never locked |
| `!gunlock locked` | Grids whose guns are locked right now |
| `!gunlock reload` | Reload the config file after editing it |

Every command saves to the config file straight away. They also work from the Torch console, without the `!`.

`<block>` can be a block TypeId (`ConveyorSorter`), a SubtypeId (`LargeRailgun`) or both (`ConveyorSorter/MyCannon`).

## Config file

The settings live in `Instance/AltitudeGunLock.cfg` on the server. Every setting is explained inside it. Edit it, save it, then type `!gunlock reload` in game.

`AltitudeGunLock.state.txt` in the same folder is the plugin's list of the guns it turned off. Don't edit it.

## Building and installing

1. The **Build Altitude Gun Lock plugin** workflow (Actions tab) builds the plugin whenever these files change. The first run takes about 15–25 minutes because it downloads the dedicated server for its DLLs. Later runs reuse a cache.
2. Open the finished run and download the **AltitudeGunLock** artifact. Unzip it: you get `manifest.xml` and `AltitudeGunLock.dll`.
3. In the Qonzer File Manager, open `Plugins`, make a folder named `AltitudeGunLock`, and upload both files into it. That's the same layout as the other plugins (for example `Plugins/WastelandTools`).
4. Restart the server. Check the Torch log for `Altitude Gun Lock loaded`, then type `!gunlock status` in game.

If the Torch download step fails, copy `Torch.dll`, `Torch.API.dll` and `NLog.dll` from the server's Torch folder into `altitude-gun-lock/deps-torch/` and push again.

**Before removing the plugin,** run `!gunlock off` once while the server is up. That turns any guns it locked back on.

## Changes in 1.0.1 (overnight review, Dec 7)

- Same rules, less work on the game thread. The check runs every second over every moving-capable grid (about 1,100 on the server, most of them parked vehicles and their wheels). It now reuses a grid's altitude until the grid has moved 1 m (or after 30 checks), instead of working out the planet surface under every grid every second.
- A grid above the limit with no guns is only searched for guns again when its block count changes (or after 30 checks), instead of every second.
