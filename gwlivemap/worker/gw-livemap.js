// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// gw-livemap: tiny relay between the GwLiveMap server plugin and the public live map page.
// POST /push  (Authorization: Bearer <GW_KEY>)  plugin sends the latest snapshot
// GET  /live                                    map page reads it (public, cached 3 s)
// Bindings: D1 database "gw-livemap" as DB, secret GW_KEY.
const CORS = { 'Access-Control-Allow-Origin': '*', 'Access-Control-Allow-Methods': 'GET, OPTIONS', 'Access-Control-Allow-Headers': 'Content-Type' };
const num = (v) => (typeof v === 'number' && isFinite(v) ? Math.round(v * 100) / 100 : 0);
const str = (v, n) => (typeof v === 'string' ? v.slice(0, n) : '');

function same(a, b) {
  if (a.length !== b.length) return false;
  let r = 0; for (let i = 0; i < a.length; i++) r |= a.charCodeAt(i) ^ b.charCodeAt(i);
  return r === 0;
}

// Keep only the fields the map uses, so nothing else the plugin might send ever goes public.
function clean(d) {
  const mode = ['optin', 'all', 'none'].includes(d.mode) ? d.mode : 'optin';
  return {
    t: Date.now(),
    mode,
    delay: Math.max(0, Math.min(3600, num(d.delay))),
    server: { online: Math.max(0, Math.min(1000, num(d.server && d.server.online))), sim: Math.max(0, Math.min(2, num(d.server && d.server.sim))) },
    planets: (Array.isArray(d.planets) ? d.planets : []).slice(0, 20).map((p) => ({
      name: str(p.name, 64), gen: str(p.gen, 64), x: num(p.x), y: num(p.y), z: num(p.z), rMin: num(p.rMin), rMax: num(p.rMax), rAvg: num(p.rAvg),
    })),
    players: mode === 'none' ? [] : (Array.isArray(d.players) ? d.players : []).slice(0, 300).map((p) => ({
      id: str(p.id, 16), name: str(p.name, 40), tag: str(p.tag, 8), x: num(p.x), y: num(p.y), z: num(p.z), ride: !!p.ride,
    })),
  };
}

export default {
  async fetch(req, env, ctx) {
    const url = new URL(req.url);
    if (req.method === 'OPTIONS') return new Response(null, { headers: CORS });

    if (url.pathname === '/push' && req.method === 'POST') {
      const auth = req.headers.get('Authorization') || '';
      if (!env.GW_KEY || !same(auth, 'Bearer ' + env.GW_KEY)) return new Response('no', { status: 401 });
      const text = await req.text();
      if (text.length > 300000) return new Response('too big', { status: 413 });
      let d; try { d = JSON.parse(text); } catch { return new Response('bad json', { status: 400 }); }
      const body = JSON.stringify(clean(d));
      await env.DB.prepare('INSERT OR REPLACE INTO live (id, t, body) VALUES (1, ?, ?)').bind(Date.now(), body).run();
      return new Response('ok');
    }

    if (url.pathname === '/live' && req.method === 'GET') {
      const cache = caches.default, key = new Request(url.origin + '/live');
      let res = await cache.match(key);
      if (!res) {
        const row = await env.DB.prepare('SELECT body FROM live WHERE id = 1').first();
        res = new Response(row ? row.body : '{}', { headers: { 'Content-Type': 'application/json', 'Cache-Control': 'public, max-age=3' } });
        ctx.waitUntil(cache.put(key, res.clone()));
      }
      const out = new Response(res.body, res);
      for (const [k, v] of Object.entries(CORS)) out.headers.set(k, v);
      return out;
    }

    return new Response('Golden\'s Wasteland live map feed', { headers: CORS });
  },
};
