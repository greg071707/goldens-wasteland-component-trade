// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// Cloudflare Worker "gw-perf-receiver": stores GwPerfMonitor rows in the private D1 database "gw-perf".
// Only accepts POSTs that carry the right key. Nothing can be read back through this Worker.
//
// Setup (Cloudflare dashboard → Workers & Pages → Create → Hello World → Edit code → paste this → Deploy):
//   Settings → Bindings → Add → D1 database: variable name DB, database gw-perf
//   Settings → Variables and Secrets → Add secret: GW_KEY = a long random text (same text as PushKey in GwPerfMonitor.json)
// Then put the Worker's URL in PushUrl in Instance/GwPerfMonitor/GwPerfMonitor.json and restart.
//
// Downtime alert (optional): Settings → Triggers → Cron Triggers → add "* * * * *" (every minute), and add the secret
// ALERT_WEBHOOK = a Discord webhook URL for a staff channel. When no minute sample has arrived for DOWN_MINUTES
// (default 8, longer than a normal 4-hour restart) it posts once; when samples come back it posts how long the gap was.
// Optional plain variable DOWN_MINUTES to change the wait (3 or more).

export default {
  async fetch(request, env) {
    if (request.method !== "POST") return new Response("GwPerfMonitor receiver", { status: 200 });
    if (!env.GW_KEY || request.headers.get("X-GW-Key") !== env.GW_KEY) return new Response("no", { status: 403 });

    let body;
    try { body = await request.json(); } catch { return new Response("bad json", { status: 400 }); }
    const rows = Array.isArray(body.rows) ? body.rows.slice(0, 500) : [];
    if (rows.length === 0) return new Response("empty", { status: 400 });

    const iso = (v) => { const d = new Date(v); return isNaN(d) ? null : d.toISOString().replace(/\.\d+Z$/, "Z"); };
    let stmts = [];
    if (body.kind === "perf") {
      const q = env.DB.prepare("INSERT OR REPLACE INTO perf VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)");
      stmts = rows.map((r) => q.bind(iso(r.Utc), r.SimAvg, r.SimMin, r.CpuLoad, r.TickMsAvg, r.TickMsMax, r.Hitches,
        r.Players, r.Grids, r.ActiveGrids, r.Floating, r.Characters, r.MemMb));
    } else if (body.kind === "grids") {
      const q = env.DB.prepare("INSERT OR REPLACE INTO grids VALUES (" + Array(34).fill("?").join(",") + ")");
      stmts = rows.map((r) => q.bind(iso(r.Utc), String(r.IdText), r.Name, r.Owner, r.Faction, r.Size, r.Static ? 1 : 0, r.Active ? 1 : 0,
        r.Blocks, r.Pcu, r.Subgrids, r.Pb, r.Timers, r.Sensors, r.Events, r.Projectors, r.Welders, r.Grinders, r.Drills,
        r.Production, r.Turrets, r.Mech, r.Thrusters, r.Sorters, r.Wheels, r.Lights, r.Lcds, r.Gyros, r.Speed,
        r.NearestPlayerKm, r.X, r.Y, r.Z, r.Score));
    } else return new Response("unknown kind", { status: 400 });

    await env.DB.batch(stmts);
    // Keep 30 days.
    await env.DB.prepare("DELETE FROM grids WHERE utc < strftime('%Y-%m-%dT%H:%M:%SZ','now','-30 days')").run();
    await env.DB.prepare("DELETE FROM perf WHERE utc < strftime('%Y-%m-%dT%H:%M:%SZ','now','-30 days')").run();
    return new Response("ok");
  },

  async scheduled(event, env, ctx) {
    if (!env.ALERT_WEBHOOK || !env.DB) return;
    const downAfter = Math.max(3, Number(env.DOWN_MINUTES) || 8);
    await env.DB.prepare("CREATE TABLE IF NOT EXISTS alert_state (k TEXT PRIMARY KEY, v TEXT)").run();
    const row = await env.DB.prepare("SELECT max(utc) AS last FROM perf").first();
    if (!row || !row.last) return; // nothing pushed yet: the plugin isn't sending, so stay quiet
    const last = new Date(row.last);
    const gapMin = (Date.now() - last.getTime()) / 60000;
    const down = await env.DB.prepare("SELECT v FROM alert_state WHERE k = 'down_since'").first();
    if (gapMin >= downAfter && !down) {
      await env.DB.prepare("INSERT OR REPLACE INTO alert_state VALUES ('down_since', ?)").bind(row.last).run();
      await post(env.ALERT_WEBHOOK, `**Server alert:** Golden's Wasteland has sent no data since ${ct(last)} (${Math.round(gapMin)} min ago). It may be down or stuck restarting.`);
    } else if (gapMin < downAfter && down) {
      await env.DB.prepare("DELETE FROM alert_state WHERE k = 'down_since'").run();
      const since = new Date(down.v);
      const mins = Math.max(1, Math.round((last.getTime() - since.getTime()) / 60000));
      await post(env.ALERT_WEBHOOK, `**Server back:** data is coming in again. The gap was about ${mins} min, starting ${ct(since)}.`);
    }
  },
};

// A time as Greg reads it (US Central).
function ct(d) {
  try {
    return d.toLocaleString("en-US", { timeZone: "America/Chicago", month: "short", day: "numeric", hour: "numeric", minute: "2-digit" }) + " CT";
  } catch {
    return d.toISOString().slice(0, 16).replace("T", " ") + " UTC";
  }
}

async function post(url, content) {
  try {
    await fetch(url, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ content, allowed_mentions: { parse: [] } }) });
  } catch { /* Discord down: try again next time the state changes */ }
}
