# GwStore: admin store with preset trades (Season 4)

Torch plugin. A vanilla Store block that an admin links to a preset becomes a server store that any player can buy from and sell to:
- **Offers (store sells):** the items are created for the buyer. Nothing needs to be stored in the block or on the grid.
- **Orders (store buys):** the items the player sells are deleted.
- **Money:** what players pay disappears, and what players are paid comes from nowhere. The owner and the owner's faction never gain or lose credits.
- **Refill:** every 60 minutes (changeable) each linked store goes back to its preset: full amounts, preset prices, anything else removed.
- **Copies:** the link is saved in the block's Custom Data (a line `gwstore:<preset>`), so copying, pasting or blueprinting a linked store keeps it linked. A newly pasted copy is filled within a minute.

Admins only set the prices. Works for Xbox players because it runs on the server only.

## Set up a store in game
1. Build or paste a Store block. The owner must be an **admin's character (or an NPC)** and must be **in a faction**. That's how the game handles server-side store items; the faction's balance is never touched.
2. Set up the trades with the normal store screen, the way you want them every time.
3. Stand within 15 m and type `!gwstore capture main` (any preset name).
4. Type `!gwstore link main`. The plugin switches on "anyone can use" and fills the store right away.

More stores with the same trades: copy/paste the linked store, or build one and type `!gwstore link main` next to it. A store built by a player from a blueprint is owned by that player, so it is never active.

## Commands (all admin only)
- `!gwstore help`
- `!gwstore capture <preset>`: save the nearby store's current trades as a preset (replaces one with that name)
- `!gwstore link <preset>` / `!gwstore unlink` (unlink also clears the store's listings)
- `!gwstore refill`: refill all linked stores now
- `!gwstore list`, `!gwstore presets`, `!gwstore show <preset>`
- `!gwstore add <preset> offer|order <Type/Subtype> <amount> <price>`, e.g. `!gwstore add main offer Ingot/Uranium 500 2000` (offer = the store sells, order = the store buys)
- `!gwstore remove <preset> <line>` (line numbers from `show`)
- `!gwstore every <minutes>`, `!gwstore status`, `!gwstore reload`

## Config: `Instance/GwStore.json`
- `RefillMinutes` 60, `NewStoreCheckSeconds` 60
- `RemoveOtherListings` true: the store shows only the preset
- `Announce` false: say "Admin stores restocked." in chat after each automatic refill
- `Profiles`: the presets. Written by the commands; can be edited by hand, then `!gwstore reload`.

## Safety
- A store only acts as an admin store while it has the `gwstore:` line, its owner is an admin or NPC, and the preset exists. If a player grinds, hacks or takes over the block it stops.
- Normal (non-preset) trades on a linked store are blocked, so the owner's own money or cargo is never used.
- `!gwstore status` warns if the money rules failed to load after a game update.

## Things to check on the first test
1. Buy from an offer with nothing stored anywhere: the items arrive and the owner's faction balance doesn't change.
2. Sell to an order: the items vanish, the player is paid, the faction balance doesn't change.
3. Copy/paste the store: within a minute the copy shows the same trades.
4. `!gwstore refill` puts amounts back (close and reopen the store screen).
