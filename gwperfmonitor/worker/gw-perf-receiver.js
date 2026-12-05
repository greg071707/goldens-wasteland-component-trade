// Cloudflare Worker "gw-perf-receiver": stores GwPerfMonitor rows in the private D1 database "gw-perf".
// Only accepts POSTs that carry the right key. Nothing can be read back through this Worker.
//
// Setup (Cloudflare dashboard → Workers & Pages → Create → Hello World → Edit code → paste this → Deploy):
//   Settings → Bindings → Add → D1 database: variable name DB, database gw-perf
//   Settings → Variables and Secrets → Add secret: GW_KEY = a long random text (same text as PushKey in GwPerfMonitor.json)
// Then put the Worker's URL in PushUrl in Instance/GwPerfMonitor/GwPerfMonitor.json and restart.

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
};
