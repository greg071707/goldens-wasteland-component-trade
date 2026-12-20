# GwFactionIcons: paid custom faction icons, checked by staff

Players pay Space Credits to use their own picture as their faction icon. Staff look at every picture before it can appear in game. Works for Xbox players (no scripts; the pictures travel in a normal data mod).

## Why there is a mod as well as a plugin
Faction icons are pictures stored on each player's console/PC. The server only tells players *which* icon a faction uses; each player's game then looks it up in its own copy of the icon list. A plugin can't send a new picture to an Xbox. So approved pictures go into the **GW Faction Icons** data mod (on mod.io, in the server's mod list), and the plugin handles payment, the staff check, and who may use which icon.

Because everyone loads the same mod, every paid icon shows in every player's icon picker. The plugin locks them: if a faction picks an icon that isn't theirs, the server keeps their old icon and tells them why. The "GW" server logo is free for everyone.

## The flow
1. A faction founder/leader types `!icon buy`. The price (default 1,000,000 SC) comes off their balance and they get a code, e.g. `K7Q2`.
2. They post the picture in Discord with the code.
3. Staff look at it:
   - Not OK: `!icon reject K7Q2 <reason>` (refunded by default).
   - OK: `!icon approve K7Q2`, then save the picture as `K7Q2.png` in `gw-faction-icons-mod/icons/` on the `gwfactionicons` branch (GitHub: Add file > Upload files).
4. GitHub builds the mod (Actions > "Build GW Faction Icons mod" > artifact). Upload the zip inside as a new file on the mod.io listing.
5. Restart the server. The plugin finds `K7Q2` in the mod and sets it as that faction's icon, colour white so the picture isn't tinted. The faction is told in chat.

A picture that isn't in the repo never reaches players, so nothing unchecked can show.

## Hands-off updates (1.1)
Set `GitHubToken` in `GwFactionIcons.json` (fine-grained GitHub token, only this repo, Contents read+write), and add the repo secret `MODIO_TOKEN` (mod.io OAuth token, write) and variable `MODIO_ICONS_MOD` (the listing's id or @name). Then staff only type `!icon approve <code> <picture link>` (right-click the picture in Discord > Copy Link). The plugin saves the picture to GitHub, GitHub builds and publishes the new mod version, and the icon goes live after the next restart. Nobody uploads anything.

## Commands
Players (founder/leader for buy, cancel, use):
- `!icon help`, `!icon buy`, `!icon status`, `!icon cancel` (only before approval, refunded), `!icon use` (switch back to your paid icon)

Staff (admin):
- `!icon list` (`list all` for history), `!icon approve <code>`, `!icon reject <code> [reason]`
- `!icon give <tag>`: free order for a faction (events, prizes)
- `!icon revoke <code> [reason]`: take an icon away (then delete its png at the next mod update)
- `!icon move <code> <tag>`: give an order to another faction (faction remade/renamed)
- `!icon refresh`: send all paid icons to everyone again; `!icon check`; `!icon price <SC>`; `!icon reload`

## Config: `Instance/GwFactionIcons.json` (orders in `GwFactionIcons-orders.json`)
- `Price` 1000000, `LeadersOnly` true, `RefundOnReject` true
- `SubmitInstructions`: what the buyer is told after paying (`{code}`, `{discord}`)
- `DiscordLink`, `StaffWebhook` (optional Discord webhook for a staff channel: new orders, approvals, cancels)
- `FreeIcons` ["GW"], `ForceWhiteIconColor` true, `AnnounceLive` true, `ResendOnJoin` true

## Install
1. Download the "GwFactionIcons" artifact from Actions (the zip is the plugin), put it in Torch's `Plugins` folder.
2. Publish the GW Faction Icons mod (first version holds only the GW logo) and add it to the server's mod list.
3. Restart, then `!icon check` should say lock on, setting icons ok, pictures in mod 1.

## Test checklist (first time)
1. `!icon give <your tag>`, `!icon approve <code>`, upload a test png named with the code, publish, restart: icon appears for you and for an Xbox player.
2. A player in another faction picks that icon in the faction screen: they keep their old icon and get the chat message.
3. Rejoin after a restart: the icon still shows (if it's blank, `!icon refresh` and tell Claude).
