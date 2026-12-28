// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// gw-command: relay between the GwInfantry plugin and the RTS command map page.
//
// Plugin (Authorization: Bearer <GW_KEY>):
//   POST /push   {links, revoke, players:[{steam,state}], grids:[{id,key,size,body}]}
//                -> {watch:[steam], orders:[{id,steam,kind,ids,x,y,z,grid,target}]}
// Page (Authorization: Bearer <player token>, got from a !npc link code):
//   POST /link   {code}            -> {token, name}
//   GET  /state                    -> that player's squad picture
//   GET  /grid?id=<grid>&key=<k>   -> block shape of a grid in that player's picture
//   POST /order  {kind, ids, ...}  -> queued for the plugin (picked up within a few seconds)
//   POST /logout
// Bindings: D1 database "gw-command" as DB (tables in schema.sql), secret GW_KEY (same as CommandKey in GwInfantry.json).

const CORS = {
  'Access-Control-Allow-Origin': '*',
  'Access-Control-Allow-Methods': 'GET, POST, OPTIONS',
  'Access-Control-Allow-Headers': 'Content-Type, Authorization',
  'Access-Control-Max-Age': '86400',
};
const KINDS = ['move', 'attackmove', 'hold', 'follow', 'recall', 'embark', 'disembark', 'dig', 'weld', 'hostile', 'defensive', 'attack', 'focus'];
const WATCH_MS = 20000;     // a page that asked for its state this recently counts as watching
const SEEN_WRITE_MS = 8000; // write "still watching" at most this often per player
const TOKEN_DAYS = 30;

const json = (obj, status = 200, extra = {}) =>
  new Response(JSON.stringify(obj), { status, headers: { 'Content-Type': 'application/json', 'Cache-Control': 'no-store', ...CORS, ...extra } });
const err = (msg, status) => json({ error: msg }, status);

function same(a, b) {
  if (a.length !== b.length) return false;
  let r = 0; for (let i = 0; i < a.length; i++) r |= a.charCodeAt(i) ^ b.charCodeAt(i);
  return r === 0;
}
async function sha256(text) {
  const d = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(text));
  return [...new Uint8Array(d)].map((b) => b.toString(16).padStart(2, '0')).join('');
}
function newToken() {
  const b = new Uint8Array(32); crypto.getRandomValues(b);
  return [...b].map((x) => x.toString(16).padStart(2, '0')).join('');
}
const isSteam = (s) => typeof s === 'string' && /^\d{1,20}$/.test(s);
const isId = (s) => typeof s === 'string' && /^-?\d{1,20}$/.test(s);
const num = (v) => (typeof v === 'number' && isFinite(v) && Math.abs(v) < 1e9 ? v : undefined);

async function readJson(req, max) {
  const text = await req.text();
  if (text.length > max) throw Object.assign(new Error('too big'), { status: 413 });
  try { return JSON.parse(text); } catch { throw Object.assign(new Error('bad json'), { status: 400 }); }
}

async function player(req, env) {
  const auth = req.headers.get('Authorization') || '';
  const m = /^Bearer ([0-9a-f]{64})$/.exec(auth);
  if (!m) return null;
  const row = await env.DB.prepare('SELECT steam, name, created FROM tokens WHERE hash = ?').bind(await sha256(m[1])).first();
  if (!row || Date.now() - row.created > TOKEN_DAYS * 86400000) return null;
  return row;
}

async function push(req, env, ctx) {
  const auth = req.headers.get('Authorization') || '';
  if (!env.GW_KEY || !same(auth, 'Bearer ' + env.GW_KEY)) return err('no', 401);
  const d = await readJson(req, 25_000_000);
  const now = Date.now();
  const stmts = [];
  for (const l of (Array.isArray(d.links) ? d.links : []).slice(0, 50)) {
    if (!l || typeof l.code !== 'string' || !/^[A-Z2-9]{6}$/.test(l.code) || !isSteam(l.steam)) continue;
    stmts.push(env.DB.prepare('INSERT OR REPLACE INTO links (code, steam, name, exp) VALUES (?, ?, ?, ?)')
      .bind(l.code, l.steam, String(l.name || '').slice(0, 64), Math.min(Number(l.exp) || now + 600000, now + 900000)));
  }
  for (const s of (Array.isArray(d.revoke) ? d.revoke : []).slice(0, 50)) {
    if (isSteam(s)) stmts.push(env.DB.prepare('DELETE FROM tokens WHERE steam = ?').bind(s));
  }
  for (const p of (Array.isArray(d.players) ? d.players : []).slice(0, 200)) {
    if (!p || !isSteam(p.steam) || !p.state) continue;
    stmts.push(env.DB.prepare('INSERT OR REPLACE INTO states (steam, t, body) VALUES (?, ?, ?)').bind(p.steam, now, JSON.stringify(p.state)));
  }
  for (const g of (Array.isArray(d.grids) ? d.grids : []).slice(0, 10)) {
    if (!g || !isId(g.id) || typeof g.body !== 'string' || g.body.length > 1_900_000) continue;
    stmts.push(env.DB.prepare('INSERT OR REPLACE INTO grids (id, key, size, t, body) VALUES (?, ?, ?, ?, ?)')
      .bind(g.id, String(g.key || '').slice(0, 80), Number(g.size) || 2.5, now, g.body));
  }
  const watchQ = env.DB.prepare('SELECT steam FROM viewers WHERE seen > ?').bind(now - WATCH_MS);
  const ordersQ = env.DB.prepare('SELECT id, steam, body FROM orders ORDER BY id LIMIT 200');
  const res = await env.DB.batch([...stmts, watchQ, ordersQ]);
  const watch = res[res.length - 2].results.map((r) => r.steam);
  const rows = res[res.length - 1].results;
  if (rows.length) await env.DB.prepare('DELETE FROM orders WHERE id <= ?').bind(rows[rows.length - 1].id).run();
  const orders = [];
  for (const r of rows) { try { orders.push({ id: r.id, steam: r.steam, ...JSON.parse(r.body) }); } catch {} }
  if (Math.random() < 0.01) ctx.waitUntil(tidy(env, now));
  return json({ watch, orders });
}

async function tidy(env, now) {
  await env.DB.batch([
    env.DB.prepare('DELETE FROM links WHERE exp < ?').bind(now),
    env.DB.prepare('DELETE FROM tokens WHERE created < ?').bind(now - TOKEN_DAYS * 86400000),
    env.DB.prepare('DELETE FROM states WHERE t < ?').bind(now - 86400000),
    env.DB.prepare('DELETE FROM grids WHERE t < ?').bind(now - 7 * 86400000),
    env.DB.prepare('DELETE FROM viewers WHERE seen < ?').bind(now - 86400000),
    env.DB.prepare('DELETE FROM orders WHERE t < ?').bind(now - 600000),
  ]);
}

function cleanOrder(o) {
  if (!o || !KINDS.includes(o.kind)) return null;
  const ids = Array.isArray(o.ids) ? o.ids.filter((s) => typeof s === 'string' && /^[0-9a-f]{32}$/.test(s)).slice(0, 100) : [];
  const out = { kind: o.kind, ids };
  for (const k of ['x', 'y', 'z']) { const v = num(o[k]); if (v !== undefined) out[k] = v; }
  if (isId(o.grid)) out.grid = o.grid;
  if (isId(o.target)) out.target = o.target;
  return out;
}

export default {
  async fetch(req, env, ctx) {
    const url = new URL(req.url);
    if (req.method === 'OPTIONS') return new Response(null, { headers: CORS });
    try {
      if (url.pathname === '/push' && req.method === 'POST') return await push(req, env, ctx);

      if (url.pathname === '/link' && req.method === 'POST') {
        const d = await readJson(req, 1000);
        const code = String(d.code || '').toUpperCase().replace(/[^A-Z0-9]/g, '');
        if (!/^[A-Z2-9]{6}$/.test(code)) return err('That code should be 6 letters and numbers.', 400);
        const row = await env.DB.prepare('SELECT steam, name, exp FROM links WHERE code = ?').bind(code).first();
        if (!row || row.exp < Date.now()) return err('Code not found or too old. Type !npc link in game for a new one (it can take a few seconds to arrive).', 404);
        const token = newToken();
        await env.DB.batch([
          env.DB.prepare('DELETE FROM links WHERE code = ?').bind(code),
          env.DB.prepare('INSERT INTO tokens (hash, steam, name, created) VALUES (?, ?, ?, ?)').bind(await sha256(token), row.steam, row.name, Date.now()),
        ]);
        return json({ token, name: row.name });
      }

      if (url.pathname === '/') return new Response("Golden's Wasteland command map relay", { headers: CORS });

      const me = await player(req, env);
      if (!me) return err('Not linked. Type !npc link in game and enter the code.', 401);

      if (url.pathname === '/state' && req.method === 'GET') {
        const now = Date.now();
        const [, row] = await env.DB.batch([
          env.DB.prepare('INSERT INTO viewers (steam, seen) VALUES (?, ?) ON CONFLICT(steam) DO UPDATE SET seen = excluded.seen WHERE viewers.seen < ?')
            .bind(me.steam, now, now - SEEN_WRITE_MS),
          env.DB.prepare('SELECT t, body FROM states WHERE steam = ?').bind(me.steam),
        ]);
        const st = row.results[0];
        const body = st ? `{"t":${st.t},"name":${JSON.stringify(me.name)},"state":${st.body}}` : JSON.stringify({ t: 0, name: me.name, state: null });
        return new Response(body, { headers: { 'Content-Type': 'application/json', 'Cache-Control': 'no-store', ...CORS } });
      }

      if (url.pathname === '/grid' && req.method === 'GET') {
        const id = url.searchParams.get('id');
        if (!isId(id)) return err('bad id', 400);
        // Only grids in this player's own current picture (their side's, or seen by their soldiers).
        const st = await env.DB.prepare('SELECT body FROM states WHERE steam = ?').bind(me.steam).first();
        let ok = false;
        try { ok = !!st && (JSON.parse(st.body).grids || []).some((g) => g.id === id); } catch {}
        if (!ok) return err('not in view', 403);
        const g = await env.DB.prepare('SELECT key, size, body FROM grids WHERE id = ?').bind(id).first();
        if (!g) return err('not sent yet', 404);
        return json({ id, key: g.key, size: g.size, body: g.body });
      }

      if (url.pathname === '/order' && req.method === 'POST') {
        const o = cleanOrder(await readJson(req, 8000));
        if (!o) return err('unknown order', 400);
        const pending = await env.DB.prepare('SELECT COUNT(*) AS n FROM orders WHERE steam = ?').bind(me.steam).first();
        if (pending && pending.n >= 30) return err('Too many orders waiting. Is the server up?', 429);
        await env.DB.prepare('INSERT INTO orders (steam, t, body) VALUES (?, ?, ?)').bind(me.steam, Date.now(), JSON.stringify(o)).run();
        return json({ ok: true });
      }

      if (url.pathname === '/logout' && req.method === 'POST') {
        const m = /^Bearer ([0-9a-f]{64})$/.exec(req.headers.get('Authorization') || '');
        await env.DB.prepare('DELETE FROM tokens WHERE hash = ?').bind(await sha256(m[1])).run();
        return json({ ok: true });
      }

      return err('not found', 404);
    } catch (e) {
      return err(e.status ? e.message : 'server error', e.status || 500);
    }
  },
};
