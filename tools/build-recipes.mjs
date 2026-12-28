// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// Builds recipes.json: exact block recipes from the game's vanilla files (optional) and every mod in
// server/Sandbox_config.sbc. mod.io mods download through the mod.io API (MODIO_API_KEY).
// Mods higher in the server's mod list win, like in-game.
import { createRequire } from "node:module";
import fs from "node:fs";
import path from "node:path";
import { spawnSync } from "node:child_process";
import { DOMParser } from "@xmldom/xmldom";
import JSZip from "jszip";
import { modioGameId, modioBase, modioDownloadMod } from "./fetch-blueprint.mjs";
const require = createRequire(import.meta.url);
const GWP = require("../pricing.js");

const ROOT = path.resolve(path.dirname(new URL(import.meta.url).pathname), "..");
const worldPath = path.join(ROOT, process.env.WORLD_CONFIG || "server/Sandbox_config.sbc");
const target = { recipes: {}, names: {}, compNames: {} };

function sbcFilesIn(dir) {
  const out = [], stack = [dir];
  while (stack.length) {
    const d = stack.pop();
    for (const e of fs.readdirSync(d, { withFileTypes: true })) {
      const p = path.join(d, e.name);
      if (e.isDirectory()) stack.push(p); else if (/\.sbc$/i.test(e.name)) out.push(p);
    }
  }
  return out.sort();
}
async function readZip(buf, label) {
  const zip = await JSZip.loadAsync(buf);
  let n = 0;
  for (const f of Object.values(zip.files))
    if (!f.dir && /\.sbc$/i.test(f.name)) n += GWP.readDefs(await f.async("string"), DOMParser, label, target);
  return n;
}

async function main() {
  const world = GWP.readWorldConfig(fs.readFileSync(worldPath, "utf8"), DOMParser);
  if (!world) throw new Error(`Couldn't read ${worldPath}`);
  console.log(`World: ${world.session} — ${world.mods.length} mods, assembler efficiency ${world.asmEff}`);

  // 1) vanilla (lowest priority)
  let vanilla = 0;
  const vdir = process.env.VANILLA_DIR;
  if (vdir && fs.existsSync(vdir)) {
    for (const f of sbcFilesIn(vdir)) vanilla += GWP.readDefs(fs.readFileSync(f, "utf8"), DOMParser, "", target);
    console.log(`Vanilla: ${vanilla} recipes from ${vdir}`);
  } else console.log("Vanilla: skipped (no VANILLA_DIR). The built-in recipe table covers vanilla blocks.");

  // 2) mods, bottom of the list first so the top of the list overrides
  const key = process.env.MODIO_API_KEY;
  let gid = null;
  const mods = [];
  for (const m of [...world.mods].reverse()) {
    const rec = { id: m.id, name: m.name, service: m.service, count: 0 };
    try {
      if (/mod\.io/i.test(m.service)) {
        if (!key) throw new Error("no MODIO_API_KEY");
        gid = gid || (await modioGameId(process.env.MODIO_GAME || "spaceengineers", key));
        const r = await fetch(`${modioBase()}/games/${gid}/mods/${m.id}?api_key=${encodeURIComponent(key)}`);
        if (!r.ok) throw new Error(`mod.io ${r.status}`);
        rec.count = await readZip(await modioDownloadMod(gid, await r.json(), key), m.name);
      } else if (process.env.STEAMCMD && process.env.STEAM_USERNAME) {
        const dir = fs.mkdtempSync(path.join(process.env.RUNNER_TEMP || "/tmp", "mod-"));
        spawnSync(process.env.STEAMCMD, ["+force_install_dir", dir, "+login", process.env.STEAM_USERNAME, "+workshop_download_item", "244850", m.id, "+quit"], { encoding: "utf8", timeout: 600000 });
        const itemDir = path.join(dir, "steamapps", "workshop", "content", "244850", m.id);
        if (!fs.existsSync(itemDir)) throw new Error("SteamCMD download failed");
        for (const f of fs.readdirSync(itemDir)) if (/\.(sbm|zip)$/i.test(f)) rec.count += await readZip(fs.readFileSync(path.join(itemDir, f)), m.name);
        for (const f of sbcFilesIn(itemDir)) rec.count += GWP.readDefs(fs.readFileSync(f, "utf8"), DOMParser, m.name, target);
      } else throw new Error("Steam mod, but no Steam login set up");
      console.log(`  ✓ ${m.name} (${m.id}): ${rec.count} block recipes`);
    } catch (e) {
      rec.error = e.message;
      console.log(`  ✗ ${m.name} (${m.id}): ${e.message}`);
    }
    mods.unshift(rec);
  }

  const outFile = path.join(ROOT, "recipes.json");
  fs.writeFileSync(outFile, JSON.stringify({ generated: new Date().toISOString(), session: world.session, vanilla, mods, ...target }));
  console.log(`Wrote ${Object.keys(target.recipes).length} recipes to recipes.json`);

  // keep config.json's assembler efficiency in step with the server
  const cfgPath = path.join(ROOT, "config.json");
  if (world.asmEff && fs.existsSync(cfgPath)) {
    const c = JSON.parse(fs.readFileSync(cfgPath, "utf8"));
    if (c.asmEff !== world.asmEff) { c.asmEff = world.asmEff; fs.writeFileSync(cfgPath, JSON.stringify(c, null, 2) + "\n"); }
  }
}
main().catch((e) => { console.error(e); process.exit(1); });
