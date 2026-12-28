// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// Cloudflare Worker: lets the website start the GitHub price bot without players needing a GitHub account.
// The GitHub key lives here as a secret, never in the website.
//
// Settings (Worker → Settings → Variables and Secrets):
//   GITHUB_TOKEN    (secret)  fine-grained token: this repo only, permission "Actions: Read and write"
//   GITHUB_REPO     (text)    yourname/goldens-trade
//   ALLOWED_ORIGIN  (text)    https://yourname.github.io   (your GitHub Pages site, no trailing slash)
//   SERVER_PASSWORD (secret)  optional: players must type this (pin it in Discord)
//   GITHUB_BRANCH   (text)    optional, default "main"
//   LIMIT_PER_HOUR  (text)    optional, default 5 requests per player per hour
// Optional KV binding RATE makes the rate limit survive restarts (works without it).

const memHits = new Map();

export default {
  async fetch(request, env) {
    const origin = request.headers.get("Origin") || "";
    // One address, or several separated by commas (so an old and a new address can both work).
    const origins = (env.ALLOWED_ORIGIN || "").split(",").map((s) => s.trim().replace(/\/+$/, "")).filter(Boolean);
    const allowed = origins.includes(origin) ? origin : origins[0];
    const cors = {
      "Access-Control-Allow-Origin": allowed || "*",
      "Access-Control-Allow-Methods": "POST, OPTIONS",
      "Access-Control-Allow-Headers": "Content-Type",
      "Vary": "Origin",
    };
    const reply = (status, obj) => new Response(JSON.stringify(obj), { status, headers: { ...cors, "Content-Type": "application/json" } });

    if (request.method === "OPTIONS") return new Response(null, { status: 204, headers: cors });
    if (request.method === "GET") return reply(200, { ok: true, service: "Golden's Wasteland price relay" });
    if (request.method !== "POST") return reply(405, { error: "POST only" });
    if (allowed && origin !== allowed) return reply(403, { error: "Requests have to come from the trade website." });

    let b;
    try { b = await request.json(); } catch { return reply(400, { error: "Bad request." }); }
    const str = (v, n) => String(v ?? "").replace(/[\u0000-\u001f]/g, " ").trim().slice(0, n);
    const link = str(b.link, 300);
    const isModio = /^https:\/\/(www\.)?mod\.io\/g\/[\w-]+\/m\/[\w-]+/i.test(link);
    const isSteam = /^https:\/\/steamcommunity\.com\/(sharedfiles|workshop)\/filedetails\/?\?(.*&)?id=\d+/i.test(link);
    if (!isModio && !isSteam) return reply(400, { error: "That needs to be a mod.io or Steam Workshop link." });
    const faction = str(b.faction, 60), player = str(b.player, 60);
    if (!faction || !player) return reply(400, { error: "Add your faction and in-game name." });

    if (env.SERVER_PASSWORD && str(b.password, 100) !== env.SERVER_PASSWORD)
      return reply(403, { error: "Wrong server password. It's pinned in the Discord." });

    // rate limit per player name + IP
    const limit = Number(env.LIMIT_PER_HOUR || 5);
    const ip = request.headers.get("CF-Connecting-IP") || "?";
    const keys = [`ip:${ip}`, `p:${player.toLowerCase()}`];
    const hour = Math.floor(Date.now() / 3600000);
    for (const k of keys) {
      const n = await getHits(env, k, hour);
      if (n >= limit) return reply(429, { error: `Slow down: max ${limit} price requests per hour. Try again later.` });
    }

    const id = (Date.now().toString(36).slice(-6) + Math.random().toString(36).slice(2, 4)).toUpperCase();
    const gh = await fetch(`https://api.github.com/repos/${env.GITHUB_REPO}/actions/workflows/price.yml/dispatches`, {
      method: "POST",
      headers: {
        Authorization: `Bearer ${env.GITHUB_TOKEN}`,
        Accept: "application/vnd.github+json",
        "X-GitHub-Api-Version": "2022-11-28",
        "User-Agent": "goldens-wasteland-price-relay",
        "Content-Type": "application/json",
      },
      body: JSON.stringify({
        ref: env.GITHUB_BRANCH || "main",
        inputs: {
          link, faction, player, request_id: id,
          platform: str(b.platform, 20), spawn: str(b.spawn, 30), notes: str(b.notes, 300),
        },
      }),
    });
    if (gh.status !== 204) {
      console.log("GitHub said", gh.status, await gh.text());
      return reply(502, { error: "The price bot couldn't be started right now. Use Build my request and post it in Discord instead." });
    }
    for (const k of keys) await addHit(env, k, hour);
    return reply(200, { ok: true, id });
  },
};

async function getHits(env, key, hour) {
  if (env.RATE) return Number((await env.RATE.get(`${key}:${hour}`)) || 0);
  const e = memHits.get(key);
  return e && e.hour === hour ? e.n : 0;
}
async function addHit(env, key, hour) {
  const n = (await getHits(env, key, hour)) + 1;
  if (env.RATE) await env.RATE.put(`${key}:${hour}`, String(n), { expirationTtl: 7200 });
  else memHits.set(key, { hour, n });
}
