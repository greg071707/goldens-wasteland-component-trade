#!/usr/bin/env node
// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// Builds the list of every in-game chat command from all Torch plugins in this
// repo (on every branch) and keeps it up to date in one Discord channel.
//
// How it picks the code: every top-level folder that has a manifest.xml and
// [Command(...)] attributes is a plugin. When a plugin exists on several
// branches, the branch with the newest commit touching that folder wins.
//
// Env:
//   DISCORD_COMMANDS_WEBHOOK  webhook URL (secret). Without it: dry run, the
//                             list only goes to the job summary / stdout.
//   STATE_FILE                JSON file holding the Discord message ids
//                             (default: .discord-commands-state.json)
//   REMOTE                    git remote to read branches from (default origin)

import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { readFileSync, writeFileSync, existsSync, appendFileSync } from 'node:fs';

const REMOTE = process.env.REMOTE || 'origin';
const WEBHOOK = (process.env.DISCORD_COMMANDS_WEBHOOK || '').trim();
const STATE_FILE = process.env.STATE_FILE || '.discord-commands-state.json';
const PREFIX = '!';

const git = (...args) =>
  execFileSync('git', args, { encoding: 'utf8', maxBuffer: 64 * 1024 * 1024 }).trim();

// ---------- 1. find plugins on every branch ----------

function branches() {
  return git('for-each-ref', '--format=%(refname:short)', `refs/remotes/${REMOTE}`)
    .split('\n')
    .filter((b) => b && b !== REMOTE && !b.endsWith('/HEAD'));
}

function pluginsOnBranch(ref) {
  let hits = '';
  try {
    hits = git('grep', '-l', '-F', '[Command(', ref, '--', '*.cs');
  } catch {
    return {}; // git grep exits 1 when nothing matches
  }
  const files = git('ls-tree', '-r', '--name-only', ref).split('\n');
  const out = {};
  for (const line of hits.split('\n')) {
    const path = line.slice(ref.length + 1);
    const top = path.split('/')[0];
    if (!path.includes('/')) continue;
    const manifest = files.find((f) => f.startsWith(top + '/') && /(^|\/)manifest\.xml$/i.test(f));
    if (!manifest) continue;
    (out[top] ||= { manifest, files: [] }).files.push(path);
  }
  return out;
}

function lastTouch(ref, dir) {
  const t = git('log', '-1', '--format=%ct', ref, '--', dir);
  return t ? Number(t) : 0;
}

function collectPlugins() {
  const best = {};
  for (const ref of branches()) {
    for (const [dir, info] of Object.entries(pluginsOnBranch(ref))) {
      const when = lastTouch(ref, dir);
      const branch = ref.slice(REMOTE.length + 1);
      const cur = best[dir];
      // Newest wins; on a tie prefer main.
      if (!cur || when > cur.when || (when === cur.when && branch === 'main')) {
        best[dir] = { dir, ref, branch, when, ...info };
      }
    }
  }
  return Object.values(best).map((p) => {
    const xml = git('show', `${p.ref}:${p.manifest}`);
    const name = (xml.match(/<Name>\s*([^<]+?)\s*<\/Name>/) || [])[1] || p.dir;
    const version = ((xml.match(/<Version>\s*([^<]+?)\s*<\/Version>/) || [])[1] || '').replace(/^v/i, '');
    const commands = [];
    for (const f of p.files) commands.push(...parseCommands(git('show', `${p.ref}:${f}`)));
    return { ...p, name, version, commands: dedupe(commands) };
  });
}

// ---------- 2. parse Torch command attributes ----------

const STR = String.raw`"((?:[^"\\]|\\.)*)"`;
const unescape = (s) => s.replace(/\\(.)/g, '$1');
const LEVELS = { None: 0, Moderator: 1, SpaceMaster: 2, Admin: 3, Owner: 4 };

function parseCommands(src) {
  // Strip comments so commented-out commands don't show up.
  src = src.replace(/\/\*[\s\S]*?\*\//g, '').replace(/(^|[^:"])\/\/.*$/gm, '$1');
  const out = [];
  const classRe = /((?:\s*\[[^\]]*\]\s*)*)\s*(?:public\s+|internal\s+|sealed\s+|partial\s+)*class\s+\w+[^{]*\{/g;
  const classes = [];
  let m;
  while ((m = classRe.exec(src))) classes.push({ at: m.index, end: classRe.lastIndex, attrs: m[1] || '' });
  for (let i = 0; i < classes.length; i++) {
    const c = classes[i];
    const body = src.slice(c.end, i + 1 < classes.length ? classes[i + 1].at : src.length);
    const category = (c.attrs.match(new RegExp(String.raw`\[\s*Category\s*\(\s*${STR}`)) || [])[1];
    const classPerm = (c.attrs.match(/Permission\s*\(\s*MyPromoteLevel\.(\w+)/) || [])[1];
    const cmdRe = new RegExp(
      String.raw`\[\s*Command\s*\(\s*${STR}(?:\s*,\s*${STR})?(?:\s*,\s*${STR})?[^\]]*\]([\s\S]*?)\b(?:public|private|internal|protected)\s+[\w<>\[\]]+\s+\w+\s*\(([^)]*)\)`,
      'g'
    );
    let k;
    while ((k = cmdRe.exec(body))) {
      const [, name, desc = '', help = '', between, params] = k;
      const perm = (between.match(/Permission\s*\(\s*MyPromoteLevel\.(\w+)/) || [])[1] || classPerm || 'Admin';
      const full = [category, unescape(name)].filter(Boolean).join(' ');
      out.push({
        command: PREFIX + full,
        description: unescape(desc || help).trim(),
        level: perm,
        player: (LEVELS[perm] ?? 3) === 0,
        args: describeParams(params),
      });
    }
  }
  return out;
}

function describeParams(params) {
  return params
    .split(',')
    .map((p) => p.trim())
    .filter(Boolean)
    .map((p) => {
      const [decl, def] = p.split('=');
      const name = decl.trim().split(/\s+/).pop();
      return def !== undefined ? `[${name}]` : `<${name}>`;
    })
    .join(' ');
}

function dedupe(cmds) {
  const seen = new Map();
  for (const c of cmds) if (!seen.has(c.command)) seen.set(c.command, c);
  return [...seen.values()].sort((a, b) => a.command.localeCompare(b.command));
}

// ---------- 3. render ----------

function cmdLine(c) {
  // Show method args only when the description doesn't already show usage.
  const args = c.args && !c.description.includes(PREFIX) ? ' ' + c.args : '';
  const lvl = c.player || c.level === 'Admin' ? '' : ` _(${c.level})_`;
  return `\`${c.command}${args}\`${lvl}${c.description ? ' ' + c.description : ''}`;
}

const EMBED_MAX = 4000; // Discord limit 4096
const MSG_EMBED_TOTAL = 5800; // Discord limit 6000 per message
const COLORS = { player: 0x2ecc71, admin: 0xe67e22, header: 0xf1c40f };

function embedsFor(title, lines, color) {
  const embeds = [];
  let buf = [];
  let len = 0;
  for (const l of lines) {
    if (len + l.length + 1 > EMBED_MAX && buf.length) {
      embeds.push({ title: embeds.length ? `${title} (cont.)` : title, description: buf.join('\n'), color });
      buf = [];
      len = 0;
    }
    buf.push(l.slice(0, EMBED_MAX));
    len += l.length + 1;
  }
  if (buf.length) embeds.push({ title: embeds.length ? `${title} (cont.)` : title, description: buf.join('\n'), color });
  return embeds;
}

function buildMessages(plugins) {
  plugins.sort((a, b) => a.name.localeCompare(b.name));
  const total = plugins.reduce((n, p) => n + p.commands.length, 0);
  const stamp = Math.floor(Date.now() / 1000);
  const messages = [
    {
      key: 'header',
      embeds: [
        {
          title: "Golden's Wasteland server commands",
          description:
            `Type these in game chat. **${total}** commands from **${plugins.length}** plugins.\n` +
            `Green = anyone can use it. Orange = admins only.\n` +
            `\`<thing>\` = you must type it, \`[thing]\` = optional.\n` +
            `Updated automatically <t:${stamp}:R>.`,
          color: COLORS.header,
        },
      ],
    },
  ];
  for (const p of plugins) {
    const player = p.commands.filter((c) => c.player).map(cmdLine);
    const admin = p.commands.filter((c) => !c.player).map(cmdLine);
    const head = `${p.name}${p.version ? ' v' + p.version : ''}`;
    const embeds = [
      ...(player.length ? embedsFor(`${head}: player commands`, player, COLORS.player) : []),
      ...(admin.length ? embedsFor(`${head}: admin commands`, admin, COLORS.admin) : []),
    ];
    if (embeds.length) embeds[embeds.length - 1].footer = { text: `source: ${p.branch} branch, ${p.dir}/` };
    // Split one plugin over several messages if it's huge.
    let chunk = [];
    let size = 0;
    let part = 0;
    const flush = () => {
      if (!chunk.length) return;
      messages.push({ key: `${p.dir}#${part++}`, embeds: chunk });
      chunk = [];
      size = 0;
    };
    for (const e of embeds) {
      const s = (e.title?.length || 0) + e.description.length + (e.footer?.text.length || 0);
      if (chunk.length && (size + s > MSG_EMBED_TOTAL || chunk.length === 10)) flush();
      chunk.push(e);
      size += s;
    }
    flush();
  }
  return messages;
}

function toMarkdown(plugins) {
  let md = `## Server commands (${plugins.length} plugins)\n\n`;
  for (const p of plugins) {
    md += `### ${p.name}${p.version ? ' v' + p.version : ''}  \n_source: ${p.branch} / ${p.dir}_\n\n`;
    for (const c of p.commands) md += `- ${c.player ? 'player' : c.level.toLowerCase()}: ${cmdLine(c)}\n`;
    md += '\n';
  }
  return md;
}

// ---------- 4. Discord ----------

async function discord(method, path, body) {
  const url = new URL(WEBHOOK);
  url.pathname = url.pathname.replace(/\/$/, '') + path;
  if (method === 'POST') url.searchParams.set('wait', 'true');
  for (let attempt = 0; attempt < 5; attempt++) {
    const res = await fetch(url, {
      method,
      headers: { 'Content-Type': 'application/json' },
      body: body ? JSON.stringify(body) : undefined,
    });
    if (res.status === 429) {
      const j = await res.json().catch(() => ({}));
      await new Promise((r) => setTimeout(r, Math.ceil((j.retry_after || 1) * 1000) + 250));
      continue;
    }
    if (method === 'DELETE' && res.status === 404) return null;
    if (!res.ok) {
      const err = new Error(`Discord ${method} ${path || '/'} -> ${res.status}: ${(await res.text()).slice(0, 300)}`);
      err.status = res.status;
      throw err;
    }
    return res.status === 204 ? null : res.json();
  }
  throw new Error('Discord kept rate limiting');
}

const payload = (m) => ({ content: '', embeds: m.embeds, allowed_mentions: { parse: [] } });

async function sync(messages, hash) {
  const state = existsSync(STATE_FILE) ? JSON.parse(readFileSync(STATE_FILE, 'utf8')) : { messages: [] };
  if (state.hash === hash && state.messages.length && !process.env.FORCE) {
    console.log('Command list unchanged since the last post: nothing to do.');
    return null;
  }
  const sameLayout =
    state.messages.length === messages.length && state.messages.every((s, i) => s.key === messages[i].key);

  if (sameLayout) {
    try {
      for (let i = 0; i < messages.length; i++) {
        await discord('PATCH', `/messages/${state.messages[i].id}`, payload(messages[i]));
      }
      console.log(`Edited ${messages.length} Discord messages in place.`);
      return { ...state, hash };
    } catch (e) {
      if (e.status !== 404) throw e;
      console.log('A message was deleted in Discord; reposting the whole list.');
    }
  } else if (state.messages.length) {
    console.log('Plugin list changed; reposting so the list stays in order.');
  }

  for (const s of state.messages) await discord('DELETE', `/messages/${s.id}`);
  const fresh = { hash, messages: [] };
  for (const m of messages) {
    const res = await discord('POST', '', payload(m));
    fresh.messages.push({ key: m.key, id: res.id });
  }
  console.log(`Posted ${messages.length} Discord messages.`);
  return fresh;
}

// ---------- which plugins are on the server ----------

// tools/discord-commands-installed.txt (in the checked-out branch, i.e. main) lists the plugins that are on the game
// server: one plugin folder or plugin name per line, # for comments. When it lists any, only those are posted, so
// players never see commands of a plugin that isn't installed. Without it, every plugin in the repo is posted.
const INSTALLED_FILE = process.env.INSTALLED_FILE || 'tools/discord-commands-installed.txt';

function installedOnly(all) {
  if (!existsSync(INSTALLED_FILE)) return { list: all, skipped: [] };
  const names = new Set(
    readFileSync(INSTALLED_FILE, 'utf8')
      .split('\n')
      .map((l) => l.replace(/#.*/, '').trim().toLowerCase())
      .filter(Boolean)
  );
  if (names.size === 0) return { list: all, skipped: [] };
  const on = (p) => names.has(p.dir.toLowerCase()) || names.has(p.name.toLowerCase());
  return { list: all.filter(on), skipped: all.filter((p) => !on(p)) };
}

// ---------- main ----------

const { list: plugins, skipped } = installedOnly(collectPlugins());
if (skipped.length) {
  const note = `Not on the server (not posted): ${skipped.map((p) => p.name).sort().join(', ')}\n\n`;
  console.log(note);
  if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, note);
}
// Hash only the content (not the "updated" timestamp) so unchanged lists aren't re-sent.
const hash = createHash('sha256')
  .update(JSON.stringify(plugins.map((p) => [p.name, p.version, p.branch, p.commands])))
  .digest('hex');
const messages = buildMessages(plugins);
const md = toMarkdown(plugins);
console.log(md);
if (process.env.GITHUB_STEP_SUMMARY) appendFileSync(process.env.GITHUB_STEP_SUMMARY, md);

if (!WEBHOOK) {
  console.log('DISCORD_COMMANDS_WEBHOOK is not set: dry run, nothing sent to Discord.');
} else {
  const state = await sync(messages, hash);
  if (state) writeFileSync(STATE_FILE, JSON.stringify(state, null, 2) + '\n');
}
