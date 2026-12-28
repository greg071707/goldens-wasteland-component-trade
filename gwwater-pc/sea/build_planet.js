// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// The same job as build_planet.py, for a browser page or node: puts the round sea into the newest planet zip.
// Files that do not change are copied byte for byte in their packed form. Throws when anything is not as expected.
//
//   buildPlanet(zip bytes, {path in the zip: file bytes}, {face: sha256 hex}, new version or nothing)
async function buildPlanet(input, sea, heights, version) {
  const SBC = 'Data/GW_PlanetGeneratorDefinitions.sbc';
  const NEW = ['COPYRIGHT.txt', 'Models/GW/GW_SeaSphere.mwm', 'Textures/GW/Water/GW_Sea_cm.dds', 'Textures/GW/Water/GW_Sea_alphamask.dds'];
  const old = (n) => n === 'Models/GW/GW_SeaFoam.mwm' || n.startsWith('Textures/GW/Water/GW_Sea');
  const HEIGHTS = 'Data/PlanetDataFiles/GWWastelandS4/';
  const hex = async (b) => [...new Uint8Array(await crypto.subtle.digest('SHA-256', b))].map((x) => x.toString(16).padStart(2, '0')).join('');
  const pump = async (b, s) => new Uint8Array(await new Response(new Blob([b]).stream().pipeThrough(s)).arrayBuffer());
  const table = new Uint32Array(256).map((_, n) => { for (let i = 0; i < 8; i++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0; });
  const crc32 = (b) => { let c = 0xffffffff; for (let i = 0; i < b.length; i++) c = table[(c ^ b[i]) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };

  const list = (u) => {
    const v = new DataView(u.buffer, u.byteOffset, u.byteLength);
    let e = u.length - 22;
    while (e >= 0 && v.getUint32(e, true) !== 0x06054b50) e--;
    if (e < 0) throw Error('not a zip');
    let p = v.getUint32(e + 16, true);
    const out = [];
    for (let i = v.getUint16(e + 10, true); i > 0; i--) {
      if (v.getUint32(p, true) !== 0x02014b50) throw Error('damaged file list');
      const nl = v.getUint16(p + 28, true), xl = v.getUint16(p + 30, true), cl = v.getUint16(p + 32, true);
      const at = v.getUint32(p + 42, true), size = v.getUint32(p + 20, true);
      const start = at + 30 + v.getUint16(at + 26, true) + v.getUint16(at + 28, true);
      out.push({ name: new TextDecoder().decode(u.subarray(p + 46, p + 46 + nl)).replace(/\\/g, '/'), method: v.getUint16(p + 10, true),
        time: v.getUint32(p + 12, true), crc: v.getUint32(p + 16, true), full: v.getUint32(p + 24, true), data: u.subarray(start, start + size) });
      p += 46 + nl + xl + cl;
    }
    return out;
  };
  const read = async (f) => {
    if (f.method !== 0 && f.method !== 8) throw Error('unknown packing: ' + f.name);
    const b = f.method ? await pump(f.data, new DecompressionStream('deflate-raw')) : f.data;
    if (b.length !== f.full || crc32(b) !== f.crc) throw Error('damaged: ' + f.name);
    return b;
  };

  const files = list(input).filter((f) => !f.name.endsWith('/'));
  const by = new Map(files.map((f) => [f.name, f]));
  if (by.size !== files.length) throw Error('a file is in the zip twice');
  if (!by.has(SBC)) throw Error('no ' + SBC + ' at the root of this zip');
  if (Object.keys(sea).sort().join() !== [...NEW].sort().join()) throw Error('the sea needs exactly ' + NEW.join(', '));
  if (files.some((f) => /\.(cs|dll)$/i.test(f.name))) throw Error('this is the PC version with scripts');
  for (const face of ['front', 'back', 'left', 'right', 'up', 'down']) {
    if (await hex(await read(by.get(HEIGHTS + face + '.png'))) !== heights[face]) throw Error('the heights of ' + face + ' changed');
  }

  let s = new TextDecoder('utf-8').decode(await read(by.get(SBC)));
  const before = s, crlf = s.includes('\r\n');
  s = s.replace(/\r\n/g, '\n');
  const one = (m) => new RegExp('<CloudLayer>(?:(?!</CloudLayer>)[^])*?' + m + '\\.mwm(?:(?!</CloudLayer>)[^])*?</CloudLayer>', 'g');
  s = s.replace(new RegExp('\\s*' + one('GW_SeaFoam').source, 'g'), '');
  const found = s.match(one('GW_SeaSphere')) || [];
  if (found.length !== 1) throw Error('expected one sea layer, found ' + found.length);
  const t = '\t\t\t';
  const now = ['<CloudLayer>', '\t<Model>Models/GW/GW_SeaSphere.mwm</Model>', '\t<Textures>',
    '\t\t<Texture>Textures/GW/Water/GW_Sea.dds</Texture>', '\t</Textures>', '\t<RelativeAltitude>-1.0</RelativeAltitude>',
    '\t<RotationAxis>', '\t\t<X>0</X>', '\t\t<Y>1</Y>', '\t\t<Z>0</Z>', '\t</RotationAxis>', '\t<AngularVelocity>0</AngularVelocity>',
    '\t<InitialRotation>0</InitialRotation>', '\t<ScalingEnabled>false</ScalingEnabled>',
    '\t<FadeOutRelativeAltitudeStart>0</FadeOutRelativeAltitudeStart>', '\t<FadeOutRelativeAltitudeEnd>0</FadeOutRelativeAltitudeEnd>',
    '\t<Color>', '\t\t<X>1</X>', '\t\t<Y>1</Y>', '\t\t<Z>1</Z>', '\t\t<W>1000000000</W>', '\t</Color>', '</CloudLayer>'].join('\n' + t);
  s = s.split(found[0]).join(now);
  const name = (text, where) => { let n = 0; const r = text.replace(where, (m, a) => { n++; return a + version; }); if (n !== 1) throw Error('the version is named ' + n + ' times'); return r; };
  if (version) s = name(s, /(<DisplayName>GW Wasteland S4 v)[^<]*/g);
  const add = { ...sea, [SBC]: new TextEncoder().encode(crlf ? s.replace(/\n/g, '\r\n') : s) };
  if (version) add['metadata.mod'] = new TextEncoder().encode(name(new TextDecoder('utf-8', { ignoreBOM: true }).decode(await read(by.get('metadata.mod'))), /(<ModVersion>)[^<]*/g));

  const kept = files.filter((f) => !(f.name in add) && !old(f.name));
  for (const f of kept) {
    if (/\.sbc$/i.test(f.name) && /GW_SeaFoam|GW_Sea_|GW_SeaSurface/.test(new TextDecoder().decode(await read(f)))) throw Error(f.name + ' still uses an old sea file');
  }
  const all = kept.map((f) => ({ ...f }));
  const stamp = files.reduce((a, f) => Math.max(a, f.time), 0);
  for (const [name, b] of Object.entries(add)) {
    all.push({ name, method: 8, time: stamp, crc: crc32(b), full: b.length, data: await pump(b, new CompressionStream('deflate-raw')) });
  }
  const parts = [], dir = [];
  let at = 0;
  for (const f of all) {
    const n = new TextEncoder().encode(f.name), flag = f.name.length === n.length ? 0 : 0x800;
    const l = new DataView(new ArrayBuffer(30)), c = new DataView(new ArrayBuffer(46));
    l.setUint32(0, 0x04034b50, true); l.setUint16(4, 20, true); l.setUint16(6, flag, true); l.setUint16(8, f.method, true); l.setUint32(10, f.time, true);
    l.setUint32(14, f.crc, true); l.setUint32(18, f.data.length, true); l.setUint32(22, f.full, true); l.setUint16(26, n.length, true);
    c.setUint32(0, 0x02014b50, true); c.setUint16(4, 20, true); c.setUint16(6, 20, true); c.setUint16(8, flag, true); c.setUint16(10, f.method, true); c.setUint32(12, f.time, true);
    c.setUint32(16, f.crc, true); c.setUint32(20, f.data.length, true); c.setUint32(24, f.full, true); c.setUint16(28, n.length, true); c.setUint32(42, at, true);
    parts.push(new Uint8Array(l.buffer), n, f.data);
    dir.push(new Uint8Array(c.buffer), n);
    at += 30 + n.length + f.data.length;
  }
  const dirSize = dir.reduce((a, b) => a + b.length, 0), end = new DataView(new ArrayBuffer(22));
  end.setUint32(0, 0x06054b50, true); end.setUint16(8, all.length, true); end.setUint16(10, all.length, true); end.setUint32(12, dirSize, true); end.setUint32(16, at, true);
  const out = new Uint8Array(await new Blob([...parts, ...dir, new Uint8Array(end.buffer)]).arrayBuffer());

  // read the result back in full and compare it with the input
  const check = new Map();
  for (const f of list(out)) { await read(f); check.set(f.name, f.crc); }
  if (check.size !== kept.length + Object.keys(add).length || kept.some((f) => check.get(f.name) !== f.crc)) throw Error('files changed that should not');
  return { zip: out, sbcBefore: before, sbcAfter: s, kept: kept.length, added: Object.keys(add).length,
    dropped: files.filter((f) => !check.has(f.name)).map((f) => f.name) };
}
if (typeof module !== 'undefined') module.exports = buildPlanet;
