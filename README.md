# Golden's Wasteland: Component Trade Depot + Price Bot

A phone-friendly website for component trading, plus a GitHub price bot. The bot downloads a blueprint from its **mod.io** link (Steam Workshop is an optional fallback), prices it, and replies on GitHub and in Discord. Nobody needs to open the game to get a price.

```
Player pastes mod.io link ──► GitHub issue form ──► Price bot (GitHub Actions)
                                                   │  downloads blueprint from mod.io
                                                   │  prices it with pricing.js (same math as the site)
                                                   ├─► replies on the issue
                                                   ├─► posts the bill to Discord (webhook)
                                                   └─► saves quotes/<n>.json → "Check price" on the website
```

## What's in here

| Path | What it is |
|---|---|
| `index.html`, `pricing.js` | The website. `pricing.js` is the pricing engine, shared with the bot. |
| `config.json` | Prices and rules: multiplier, fee, spawn distance, banned blocks… Edit this to change them for everyone. |
| `recipes.json` | Block recipes from your mods. Built automatically, don't edit by hand. |
| `server/Sandbox_config.sbc` | Your world config. The bot reads the mod list from it. Replace it when you change mods. |
| `tools/` | Bot scripts (Node 20). |
| `relay/worker.js` | Optional Cloudflare Worker so players can request prices without a GitHub account. |
| `.github/workflows/price.yml` | The price bot. |
| `.github/workflows/recipes.yml` | Rebuilds `recipes.json` from your mods (on push, weekly, or by hand). |
| `.github/ISSUE_TEMPLATE/price-request.yml` | The "Price my blueprint" form players fill in. |

## Setup (about 15 minutes, all doable in a browser)

1. **Make the repo.** Create a new **public** repository on GitHub (public = free Actions minutes and free Pages hosting). Upload every file in this folder, including the `.github` folder.
2. **Turn on the website.** Repo → Settings → Pages → *Deploy from a branch* → `main` / `(root)`. Your site will be at `https://<your-name>.github.io/<repo>/`.
3. **Point the site at the bot.** In `config.json`, set `"githubRepo": "<your-name>/<repo>"`. That switches on the **Send to the price bot** button and the **Check price** box on the Request tab.
4. **mod.io key (required).** On mod.io: your account → *API Access* → create a read-only API key. Copy the key **and** the API path shown on that page (looks like `https://u-12345.modapi.io/v1`).
   Repo → Settings → Secrets and variables → Actions:
   - Secret `MODIO_API_KEY` = the key
   - Variable `MODIO_API_BASE` = the API path
5. **Discord (recommended).** In Discord: your trade channel → Edit Channel → Integrations → Webhooks → New Webhook → Copy URL. Add it as the secret `DISCORD_WEBHOOK_URL`. If #component-trade is a **forum** channel, also add the variable `DISCORD_FORUM` = `true` so each price gets its own thread.
6. **Load your mods' recipes.** Actions tab → *Update mod recipes* → *Run workflow*. It downloads every mod in `server/Sandbox_config.sbc` from mod.io, plus the game's exact vanilla recipes, and commits `recipes.json`. It re-runs every Monday and whenever you upload a new `Sandbox_config.sbc`.

That's it. Open a test issue with the "Price my blueprint" form to check it.

## No-GitHub-account requests (Cloudflare relay, recommended)

With this, players tap **Get my price** on the website and never touch GitHub. A tiny free Cloudflare Worker (`relay/worker.js`) holds the GitHub key and starts the bot. Only works on the GitHub Pages site.

1. **GitHub key:** GitHub → Settings → Developer settings → Fine-grained tokens → Generate. Repository access: *only this repo*. Permissions: **Actions: Read and write** (nothing else). Copy it.
2. **Worker:** make a free account at cloudflare.com → Workers & Pages → Create → *Hello World* worker → Edit code → paste all of `relay/worker.js` → Deploy.
3. **Worker settings** (Settings → Variables and Secrets):
   - `GITHUB_TOKEN` (secret): the key from step 1
   - `GITHUB_REPO`: `yourname/reponame`
   - `ALLOWED_ORIGIN`: `https://yourname.github.io` (your Pages address, no path)
   - `SERVER_PASSWORD` (secret, optional): a word you pin in Discord so only your players can use it
   - `LIMIT_PER_HOUR` (optional): default 5 requests per player per hour
4. **Website:** in `config.json` set `"relayUrl"` to the worker's address (like `https://gw-price.yourname.workers.dev`), and `"relayNeedsPass": true` if you set a password.

Players then get a request number right away, and the price shows up on the page (and in Discord) a few minutes later. Every price, including failures, is saved as `quotes/<number>.json`.

## Using it

- **Players (phone), with the relay:** website → *Request* → fill in the form with a mod.io link → **Get my price**. No accounts.
- **Players (phone), without the relay:** website → *Request* → **Send to the price bot**. This opens the GitHub form pre-filled and needs a free GitHub account. The bill shows up on the issue, in Discord, and under **Check price** on the site.
- **Players without GitHub:** use *Build my request* and post it in Discord as before. You price it with the step below.
- **You, from your phone:** Actions → *Price bot* → *Run workflow* → paste the link (plus faction/player if you like). The bill goes to Discord and the run summary.
- **Before spawning:** the bot's reply has a request code. Paste it into the site's *Admin desk* for the checklist and spawn-distance check. The projector stays the final word.

## Optional: Steam Workshop fallback

mod.io works without this. Steam only lets accounts that **own Space Engineers** download its Workshop items, so the Steam fallback needs a logged-in SteamCMD:

1. On your PC, install SteamCMD and run `steamcmd +login <username>` once, entering your password and Steam Guard code.
2. Base64 the file `config/config.vdf` from the SteamCMD folder (PowerShell: `[Convert]::ToBase64String([IO.File]::ReadAllBytes("config\config.vdf"))`).
3. Add secrets `STEAM_USERNAME` and `STEAM_CONFIG_VDF` (the base64 text).

Use an alt account that owns the game if you can. The saved login can expire after a while; if the bot says "Steam login has expired", repeat these steps. Without these secrets, Steam links fall back to the admin pricing by hand.

## Discord command list (automatic)

`.github/workflows/discord-commands.yml` keeps a list of every in-game chat command, from every plugin on every branch, in one Discord channel. It reads the `[Command]` attributes in each plugin's code, groups them by plugin and splits player commands from admin ones. It edits the same messages each time instead of posting new ones (their ids are kept on the `discord-commands-state` branch).

Setup: in Discord, your commands channel → Edit Channel → Integrations → Webhooks → New Webhook → Copy Webhook URL. Add it as the repo secret `DISCORD_COMMANDS_WEBHOOK`, then Actions → *Post server commands to Discord* → *Run workflow*.

It runs again after any plugin build, on pushes to `main`, and once an hour as a safety net (that hourly run only touches Discord when a command changed). When you add a plugin with a new build workflow, add the workflow's name to the `workflow_run` list for instant updates.

## Good to know

- **Blueprints must be public** on mod.io. Private, hidden or not-yet-approved ones look like they don't exist to the bot; it replies telling the player to set it to Public. Uploads that only contain `bp.sbcB5` (the game's binary cache) can't be read. The bot says so and flags the admin.
- **Unknown blocks** (a mod not in your world config) are left out of the price and flagged `needs-admin`. Add the mod to `Sandbox_config.sbc`, or add a line to `customText` in `config.json`:
  `CubeBlock/SomeModBlock = SteelPlate:40 MetalGrid:10`
- **Changing prices:** edit `config.json` (multiplier, fee, `compMult` for per-component multipliers, `banned` block IDs). The site and the bot both read it.
- **Other servers:** fork the repo, swap in your own `Sandbox_config.sbc` and `config.json`, and add your own secrets.
- **Privacy:** Discord posts, GitHub replies and saved quotes never include the blueprint's mod.io/Workshop link or uploader. The picture is copied and uploaded as a file, so it doesn't point back to mod.io either. Links typed into the GitHub issue form are public on the issue itself; the website relay keeps them out of view (they're also masked in the run logs).
- **Issues are public.** Anyone can see requests and prices. That fits the "screenshot + GPS gets posted" rule, but don't put anything private in notes.

## Ownership

Property of Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. No copying, re-uploading, changing for release or selling without written permission. See [LICENSE.txt](LICENSE.txt), which also lists the parts made by other people.
