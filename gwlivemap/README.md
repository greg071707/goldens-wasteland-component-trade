# Golden's Wasteland live map

Live page: https://greg071707.github.io/goldens-wasteland-hub/map/ (linked from the Season 4 page, Component Trade and Blueprint Optimizer).
It already shows the Season 4 planet in 3D, built from the planet mod's own heightmaps. Players appear once the two steps below are done.

## Step 1: the feed worker (Cloudflare dashboard, about 3 minutes, no server change)

1. Workers & Pages, Create, Start with Hello World. Name it exactly `gw-livemap`, Deploy.
2. Edit code, replace everything with `gw-livemap-worker.js` (worker/gw-livemap.js), Deploy.
3. Settings, Bindings, Add, D1 database: variable name `DB`, database `gw-livemap` (already created, table ready).
4. Settings, Variables and Secrets, Add, type Secret, name `GW_KEY`, value:

    (a long random text; the same text goes in PushKey)

5. Opening https://gw-livemap.brendanyoung717.workers.dev/live should show `{}`.

## Step 2: the GwLiveMap plugin (server change, only when you say go)

1. Download the `GwLiveMap` artifact from the latest green "Build GwLiveMap plugin" run (component-trade repo, branch gwlivemap).
2. qPanel File Manager: make `Plugins/GwLiveMap/`, upload `manifest.xml` and `GwLiveMap.dll`.
3. Restart once. It makes `Instance/GwLiveMap/GwLiveMap.json`. Set:
   - `PushUrl`: `https://gw-livemap.brendanyoung717.workers.dev`
   - `PushKey`: the same key as GW_KEY above
   - `Mode`: `optin` (only players who type !map show), `all`, or `none` (planet only)
   - `DelaySeconds`: 0 for live, e.g. 120 to show positions 2 minutes late
   - `HideStaffLevel`: 4 hides admins, 0 shows everyone who qualifies
4. In game: `!map reload` (admin) picks up the change, `!map status` shows the last send.

## Player commands
- `!map info`: map link and whether you're on it
- `!map show` / `!map hide`: opt in or out (saved across restarts)

## What is public
Only name, faction tag, position, and whether they're in a seat, for players allowed by Mode. The worker throws away any other field. Planet positions and sim speed / online count are public too.
