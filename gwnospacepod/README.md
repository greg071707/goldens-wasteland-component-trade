# GwNoSpacePod (Torch plugin)

Removes the space pod respawn option on Golden's Wasteland. Planet drop pods and medical rooms stay.

## What it does
1. **Respawn screen (PC and Xbox, no client mod):** when a player's respawn screen asks the server for its list,
   the plugin sends the normal list plus one invisible "planet" that covers all of space. The player's game then
   lists no space pods. The invisible planet is never shown.
2. **Server check:** if a space pod request still arrives (old screen, fixed-position ship), the player is sent down
   in a planet drop pod instead and told why in chat. If that planet's pod is on cooldown, the request is refused
   and the player stays on the respawn screen.

Ships with planet types (like the Vanguard pods for Planet 26) are never touched.

## Install
Copy `manifest.xml` and `GwNoSpacePod.dll` into `Plugins/GwNoSpacePod/` and restart.
The Torch log then lists every respawn ship as `Respawn ship: ...` and which ones count as space pods.

## Config (`Instance/GwNoSpacePod/config.json`)
- `Enabled` (true): master switch.
- `HideFromRespawnScreen` (true): take space pods off the respawn screen.
- `RedirectToPlanetPod` (true): space pod request -> planet drop pod. false = refuse.
- `RedirectPlanetName` (""): planet for redirects (name contains). Empty = random planet with drop pods.
- `AllowedShips` ([]): respawn ship subtype ids still allowed in space.
- `RedirectMessage`, `RefusedMessage`: chat lines.

## Admin commands
`!spacepod status`, `!spacepod list`, `!spacepod on`, `!spacepod off`.

## Not tested in game yet
Built against the game's own respawn code (game build from the workflow cache). If the game changes the respawn
screen code, the plugin logs a warning and only the server check stays active.
