// Downloads one mod.io mod's zip to the path given. Usage: node research/get-mod.mjs <modId> <out.zip>
import fs from "node:fs";
import { modioGameId, modioBase, modioDownloadMod } from "../tools/fetch-blueprint.mjs";
const [id, out] = process.argv.slice(2);
const key = process.env.MODIO_API_KEY;
const gid = await modioGameId("spaceengineers", key);
const r = await fetch(`${modioBase()}/games/${gid}/mods/${id}?api_key=${encodeURIComponent(key)}`);
if (!r.ok) throw new Error("mod.io " + r.status);
const mod = await r.json();
console.log(mod.name, mod.modfile && mod.modfile.version, mod.modfile && mod.modfile.filename, mod.modfile && mod.modfile.filesize);
fs.writeFileSync(out, Buffer.from(await modioDownloadMod(gid, mod, key)));
fs.writeFileSync(out + ".json", JSON.stringify({ name: mod.name, tags: mod.tags, modfile: { version: mod.modfile?.version, filename: mod.modfile?.filename, filesize: mod.modfile?.filesize, date: mod.modfile?.date_added } }, null, 2));
