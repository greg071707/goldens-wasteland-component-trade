# GwStore: admin store that refills its preset trades (Season 4)

Torch plugin. An admin links a vanilla Store block to a named preset (a list of offers and orders). Every 60 minutes (changeable) the plugin puts the store back to exactly that preset: full amounts, preset prices, anything else removed. Works for Xbox players because it runs on the server only (no scripts, no client mod).

**Status (2026-12-07): written, not compiled or tested.** This session could not reach GitHub or download the build tools, so nothing has been built yet.

## Install the source (one time)
Upload these to the repo `greg071707/goldens-wasteland-component-trade`, keeping the folders:
- `gwstore/GwStore.csproj`, `gwstore/manifest.xml`, `gwstore/src/GwStorePlugin.cs`, `gwstore/src/StoreCommands.cs`
- `.github/workflows/build-gwstore.yml`

The push starts the "Build GwStore plugin" action (same setup as GwTrade). Its artifact "GwStore" holds `manifest.xml` + `GwStore.dll`; put both in `Plugins/GwStore/` on the Season 4 server and restart. If the build fails, paste the red error lines into the project thread.

## Set up a store in game
1. Build a Store block. It must be owned by an admin's character or by an NPC faction; player-owned stores are refused (otherwise a player could get free refills).
2. On the same grid, build a cargo container and put `[STOCK]` in its name. Player-owned stores sell from cargo, so the plugin fills this box with what the offers need. (An NPC-owned store may not need it.)
3. Set up the trades with the normal store screen, the way you want them every time.
4. Stand within 15 m and type `!gwstore capture main` (any preset name). That saves the trades.
5. Type `!gwstore link main`. The store refills right away and then on the timer.

More stores with the same trades: build them, stand next to each, `!gwstore link main`.

## Commands (all admin only)
- `!gwstore help`
- `!gwstore capture <preset>`: save the nearby store's current trades as a preset (replaces one with that name)
- `!gwstore link <preset>` / `!gwstore unlink [number]`
- `!gwstore refill`: refill all linked stores now
- `!gwstore list`, `!gwstore presets`, `!gwstore show <preset>`
- `!gwstore add <preset> offer|order <Type/Subtype> <amount> <price>`, e.g. `!gwstore add main offer Ingot/Uranium 500 2000` (offer = the store sells, order = the store buys)
- `!gwstore remove <preset> <line>` (line numbers from `show`)
- `!gwstore every <minutes>`, `!gwstore status`, `!gwstore reload`

## Config: `Instance/GwStore.json`
- `RefillMinutes` 60
- `RemoveOtherListings` true: the store shows only the preset
- `StockOffers` true, `StockTag` "[STOCK]": tops up the [STOCK] cargo for offers
- `ClearOrderItems` true: items players sell to the store's orders are deleted from [STOCK] cargo at each refill, so it never fills up (kept if the same item is also an offer)
- `TopUpOwnerCredits` true, `CreditBuffer` 0: the owner's balance is topped up so the store can always pay for every order in full
- `Announce` false: say "Admin stores restocked." in chat after each automatic refill
- `Profiles` (presets) and `Stores` (linked stores) are written by the commands; they can also be edited by hand, then `!gwstore reload`

## Safety
- Only stores an admin linked are touched, and only while still owned by the same admin or NPC identity as when linked. If ownership changes (ground, hacked, transferred) refills stop and `!gwstore status` says why.
- Gas and grid listings are not copied by `capture`.

## Things to check on the first test
1. The store screen shows the new amounts after `!gwstore refill` (close and reopen the screen).
2. Buying an offer works with the [STOCK] box filled, and the box is topped up again at the next refill.
3. Selling to an order pays the player, and `!gwstore status` shows no "couldn't top up owner credits" note. (Credits use the game's banking system by reflection; if it fails it says so and the rest still works.)
