// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// Price bot: reads a request (GitHub issue form or manual run), downloads the blueprint,
// prices it with the same engine as the website, then writes quotes/<id>.json,
// a comment for the issue, and (optionally) posts the bill to Discord.
import { createRequire } from "node:module";
import fs from "node:fs";
import path from "node:path";
import { DOMParser } from "@xmldom/xmldom";
import { fetchBlueprint, BotError } from "./fetch-blueprint.mjs";
const require = createRequire(import.meta.url);
const GWP = require("../pricing.js");

const ROOT = path.resolve(path.dirname(new URL(import.meta.url).pathname), "..");
const readJSON = (f, d) => { try { return JSON.parse(fs.readFileSync(path.join(ROOT, f), "utf8")); } catch { return d; } };
const env = (k) => (process.env[k] || "").trim();
const out = (k, v) => { if (process.env.GITHUB_OUTPUT) fs.appendFileSync(process.env.GITHUB_OUTPUT, `${k}=${v}\n`); };
const tmp = process.env.RUNNER_TEMP || "/tmp";

const CFG_DEFAULTS = { serverName: "Golden's Wasteland", channel: "#component-trade", multiplier: 120, feeItem: "Uranium Ingot", feeAmount: 100, roundUp: true, minBlocks: 0, banned: [], compMult: {}, asmEff: 6, customText: "", spawnMin: 10, spawnMax: 20 };
const cfg = { ...CFG_DEFAULTS, ...readJSON("config.json", {}) };
const pack = readJSON("recipes.json", { recipes: {}, names: {}, compNames: {} });

// "### Label\n\nvalue" sections from a GitHub issue form
function parseIssueForm(body) {
  const o = {};
  for (const part of String(body || "").split(/^###\s+/m).slice(1)) {
    const nl = part.indexOf("\n");
    const label = part.slice(0, nl).trim().toLowerCase();
    let val = part.slice(nl + 1).trim();
    if (val === "_No response_") val = "";
    o[label] = val;
  }
  const get = (re) => { const k = Object.keys(o).find((x) => re.test(x)); return k ? o[k] : ""; };
  return {
    link: get(/link/), faction: get(/faction/), player: get(/in-game name|player/),
    platform: get(/play on|platform/), spawn: get(/spawn/), notes: get(/notes/),
    agreed: (get(/rules/).match(/- \[x\]/gi) || []).length,
  };
}

const fmt = (n) => Number(n).toLocaleString("en-US");
const clip = (s, n) => (s.length > n ? s.slice(0, n - 1) + "…" : s);

async function main() {
  const issue = env("ISSUE_NUMBER");
  const form = issue ? parseIssueForm(process.env.ISSUE_BODY) : {
    link: env("LINK"), faction: env("FACTION"), player: env("PLAYER"), platform: env("PLATFORM"), spawn: env("SPAWN"), notes: env("NOTES"), agreed: 3,
  };
  // ids end up in file names: digits (issues) or A-Z0-9 (website relay) only
  const rid = env("REQUEST_ID").toUpperCase();
  const id = issue && /^\d+$/.test(issue) ? issue : /^[A-Z0-9]{4,20}$/.test(rid) ? rid : Date.now().toString(36).toUpperCase();
  const player = form.player || env("ISSUE_AUTHOR") || "unknown";
  const comment = (s) => fs.writeFileSync(path.join(tmp, "comment.md"), s);

  try {
    if (issue && form.agreed < 3) throw new BotError("Tick all three rule boxes in the request, then edit the issue to re-run the bot.");
    const bp = await fetchBlueprint(form.link);
    const parsed = GWP.parseBlueprint(bp.xml, DOMParser);
    if (parsed.error) throw new BotError(parsed.error);
    if (!parsed.name || parsed.name === "Blueprint") parsed.name = bp.title;
    const q = GWP.quote(parsed, cfg, [pack]);
    // copy the picture so posts never point back at mod.io / Steam
    const pic = await downloadPicture(bp.image);
    const picName = pic ? `${id}.${pic.ext}` : "";
    const srcs = [pack];

    // request code the website's Admin desk understands
    const req = {
      v: 1, id: String(id), t: Date.now(), bp: q.name, f: form.faction, p: player, w: "", pl: form.platform,
      sp: form.spawn || "No preference", n: form.notes, b: q.total, g: q.grids, u: q.unk, m: cfg.multiplier,
      fee: [cfg.feeItem, cfg.feeAmount], c: Object.fromEntries(q.rows.map((r) => [r.id, r.need])), reply: 1, bot: 1,
    };
    const code = `GWCT:${GWP.encCode(req)}`;
    const bill = GWP.billText(q, req, srcs);
    const flags = [];
    if (q.banned.length) flags.push(`⛔ Contains banned blocks: ${[...new Set(q.banned)].join(", ")}. Can't be traded as-is.`);
    if (q.tooSmall) flags.push(`⚠️ Only ${fmt(q.total)} blocks. Trades are for builds of at least ${fmt(cfg.minBlocks)} blocks.`);
    if (q.unk) flags.push(`⚠️ ${fmt(q.unk)} block(s) have no recipe yet (modded?). The admin adds those from the projector.`);
    if (q.est) flags.push(`ℹ️ ${fmt(q.est)} block(s) use estimated recipes. The projector count is final.`);

    const post =
`**Price for ${player}'s request: ${q.name}**  (#${id})
Faction: ${form.faction || "–"} | Player: ${player}${form.platform ? ` | ${form.platform}` : ""}
Blocks: ${fmt(q.total)} across ${q.grids} grid(s) | Spawn: ${req.sp}
${flags.length ? flags.join("\n") + "\n" : ""}
**Payment (${cfg.multiplier}% + fee)**
${bill}

Bring all of this and ping the admin when you're ready.`;

    fs.mkdirSync(path.join(ROOT, "quotes"), { recursive: true });
    if (pic) fs.writeFileSync(path.join(ROOT, "quotes", picName), pic.buf);
    fs.writeFileSync(path.join(ROOT, "quotes", `${id}.json`), JSON.stringify({
      meta: { id: String(id), t: req.t, player, faction: form.faction, image: pic ? `quotes/${picName}` : "" },
      quote: { name: q.name, total: q.total, grids: q.grids, unk: q.unk, est: q.est, rows: q.rows, fee: q.fee, parts: q.parts, banned: q.banned },
      compNames: pack.compNames || {}, post: post + "\n`" + code + "`",
    }, null, 1));

    comment(`${post}

<details><summary>Admin request code</summary>

Paste this into the Admin desk on the website:

\`\`\`
${code}
\`\`\`
</details>

_Priced automatically. The admin still checks it in a projector before spawning._`);

    // picture only: no link back to the mod.io / Workshop page
    await discord(`${post}${q.unk ? "" : "\n`" + code + "`"}`, `Price: ${clip(q.name, 60)} (${clip(player, 30)})`, pic, form.faction);
    out("status", "priced"); out("label", q.unk || q.banned.length ? "needs-admin" : "priced");
    console.log(`Priced ${q.name}: ${fmt(q.parts)} components, ${q.unk} unknown`);
  } catch (e) {
    const shown = e instanceof BotError ? e.message : "Something went wrong downloading or reading the blueprint. The admin will price this one by hand.";
    console.error(e);
    fs.mkdirSync(path.join(ROOT, "quotes"), { recursive: true });
    fs.writeFileSync(path.join(ROOT, "quotes", `${id}.json`), JSON.stringify({ meta: { id: String(id), t: Date.now(), player }, failed: shown }));
    comment(`**The price bot couldn't price this one.**\n\n${shown}\n\n_The admin has been flagged._`);
    await discord(`⚠️ Price bot couldn't price request #${id} from ${player}: ${shown}`, `Needs admin: #${id}`, null, form.faction);
    out("status", "failed"); out("label", "needs-admin");
  }
}

// Posts to a Discord webhook. Set DISCORD_FORUM=true if the webhook points at a forum channel (creates a thread).
// only real https image links from mod.io / Steam CDNs
function safeImg(u) {
  return /^https:\/\/([\w-]+\.)*(modcdn\.io|mod\.io|steamuserimages-a\.akamaihd\.net|steamusercontent\.com|steamstatic\.com)\/[^\s)"'<>]+$/i.test(u || "") ? u : "";
}
async function downloadPicture(url) {
  if (!safeImg(url)) return null;
  try {
    const r = await fetch(url, { redirect: "follow" });
    const type = r.headers.get("content-type") || "";
    if (!r.ok || !/^image\/(png|jpe?g|webp|gif)/.test(type)) return null;
    const buf = Buffer.from(await r.arrayBuffer());
    if (buf.length > 7_500_000) return null; // stay under Discord's upload limit
    return { buf, type, ext: type.split("/")[1].replace("jpeg", "jpg") };
  } catch { return null; }
}
// Forum channels: one post (thread) per faction. quotes/threads.json remembers each faction's thread;
// a request with no faction gets its own thread.
const THREADS = "quotes/threads.json";
const factionKey = (f) => String(f || "").toLowerCase().replace(/[^a-z0-9]+/g, "");
async function discord(content, threadName, pic, faction) {
  const url = env("DISCORD_WEBHOOK_URL");
  if (!url) return;
  const forum = /^true$/i.test(env("DISCORD_FORUM"));
  const key = forum ? factionKey(faction) : "";
  const threads = key ? readJSON(THREADS, {}) : {};
  const name = key ? clip(`${String(faction).trim()} · trade requests`, 95) : clip(threadName, 95);
  const send = async (threadId) => {
    const body = { content: clip(content, 1990), allowed_mentions: { parse: [] }, username: "Price Bot" };
    if (forum && !threadId) body.thread_name = name;
    const u = new URL(url);
    u.searchParams.set("wait", "true");
    if (threadId) u.searchParams.set("thread_id", threadId);
    let init;
    if (pic) {
      // upload the picture as a file and show it in an embed (no outside link)
      const fname = `blueprint.${pic.ext}`;
      body.embeds = [{ color: 0xc42a1f, image: { url: `attachment://${fname}` } }];
      body.attachments = [{ id: 0, filename: fname }];
      const form = new FormData();
      form.append("payload_json", JSON.stringify(body));
      form.append("files[0]", new Blob([pic.buf], { type: pic.type }), fname);
      init = { method: "POST", body: form };
    } else init = { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body) };
    return fetch(u, init);
  };
  try {
    let r;
    const known = key && threads[key] && /^\d+$/.test(threads[key].id) ? threads[key].id : "";
    if (known) {
      // Discord unarchives the thread by itself; a deleted or locked one fails, so start a new one
      r = await send(known);
      if (!r.ok) { console.error("Discord faction thread:", r.status, await r.text(), "- starting a new thread"); r = null; }
    }
    if (!r) {
      r = await send("");
      if (r.ok && key) {
        const msg = await r.json().catch(() => ({}));
        if (/^\d+$/.test(msg.channel_id || "")) {
          threads[key] = { id: msg.channel_id, name: String(faction).trim() };
          fs.mkdirSync(path.join(ROOT, "quotes"), { recursive: true });
          fs.writeFileSync(path.join(ROOT, THREADS), JSON.stringify(threads, null, 1));
        }
        return;
      }
    }
    if (!r.ok) console.error("Discord webhook:", r.status, await r.text());
  } catch (e) { console.error("Discord webhook failed:", e.message); }
}

main();
