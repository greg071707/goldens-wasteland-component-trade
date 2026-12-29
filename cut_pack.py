# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Cuts one big Space Engineers mod into several smaller mods that each work on their own.

  python cut_pack.py PACK                 cut PACK (the mod's folder, or its .zip) into 8 zips, check them,
                                          and say which ones have to be uploaded
  python cut_pack.py PACK --uploaded      run this after the upload, so the next cut knows what players have
  python cut_pack.py PACK --modlist 11 22 33 ...     prints the lines for the server's mod list
                                          (give the mod.io number of part 1, then part 2, and so on)

Options:
  --parts 8          how many mods to make (only counts for the first cut, later cuts keep the number)
  --name GW-Pack     how the zips are called: GW-Pack-part-1.zip, GW-Pack-part-2.zip, ...
  --out FOLDER       where the zips go (default: a folder "cut" next to PACK)
  --plan FILE        the file that remembers which thing is in which part (default: "parts-plan.json" next to PACK)
  --drop-unused      leave out the files that nothing in the pack uses (they are listed in unused-files.txt)

Nothing in PACK is changed. Keep parts-plan.json with the pack: it keeps every block in the same part next time,
so a change to one block means one small upload instead of eight.
"""
import argparse, collections, hashlib, json, os, posixpath, re, sys, time, xml.etree.ElementTree as ET, zipfile

ET.register_namespace("xsi", "http://www.w3.org/2001/XMLSchema-instance")
ET.register_namespace("xsd", "http://www.w3.org/2001/XMLSchema")
TEXT = (".sbc", ".sbl", ".cs", ".xml", ".resx", ".txt", ".vs", ".sbs")
STORED = (".xwm", ".png", ".jpg")                                   # already small, zipping again only costs time
JUNK = ("thumbs.db", "desktop.ini", ".ds_store")
MB = 1048576


def stop(text):
    print("\nSTOPPED: " + text)
    sys.exit(1)


class Mod:
    """A mod, from a folder or a .zip. Names are lower case with forward slashes, the real name is kept in .real."""

    def __init__(self, path):
        self.zip = None if os.path.isdir(path) else zipfile.ZipFile(path)
        self.path, self.real, self.size, self.skipped = path, {}, {}, []
        if self.zip:
            found = [(i.filename.replace("\\", "/"), i, i.compress_size) for i in self.zip.infolist() if not i.is_dir()]
        else:
            found = []
            for folder, dirs, files in os.walk(path):
                dirs[:] = [d for d in dirs if d.lower() not in (".git", "__macosx")]
                for f in files:
                    p = os.path.join(folder, f)
                    found.append((os.path.relpath(p, path).replace("\\", "/"), p, os.path.getsize(p)))
        if not any(n.lower().startswith("data/") for n, _, _ in found):
            top = {n.split("/")[0] for n, _, _ in found if "/" in n}
            if len(top) == 1 and any(n.lower().startswith(next(iter(top)).lower() + "/data/") for n, _, _ in found):
                cut = len(next(iter(top))) + 1
                found = [(n[cut:], w, s) for n, w, s in found if "/" in n]
            else:
                stop(f"{path} has no Data folder, so it does not look like a mod.")
        self.where = {}
        for n, w, s in found:
            low = n.lower()
            if low == "modinfo.sbmi" or posixpath.basename(low) in JUNK or low.startswith("__macosx/"):
                self.skipped.append(n)
                continue
            self.real[low], self.where[low], self.size[low] = n, w, s
        self.defs = sorted(n for n in self.real if n.startswith("data/") and n.endswith(".sbc"))
        self._out = {}

    def read(self, n):
        if self.zip:
            return self.zip.read(self.where[n])
        with open(self.where[n], "rb") as f:
            return f.read()

    def find(self, s):
        """The file of this mod that a text in a definition or a model means, or None."""
        s = s.strip().replace("\\", "/").lower().lstrip("/")
        for c in (s, "audio/" + s, "textures/" + s, "models/" + s):
            if c in self.real:
                return c
            if c + ".mwm" in self.real:
                return c + ".mwm"
        return None

    def points_at(self, n):
        """Every other file of this mod that file n uses."""
        if n in self._out:
            return self._out[n]
        got = set()
        if n.endswith(TEXT):
            for s in re.findall(r"[^<>\"|*?\r\n\t]{3,260}", self.read(n).decode("utf-8", "replace").replace("&amp;", "&")):
                r = self.find(s) if any(c in s for c in "\\/.") else None
                if r:
                    got.add(r)
        elif n.endswith(".mwm"):
            data = self.read(n)
            for b in re.findall(rb"(?i)(?:textures|models|audio)[\\/][\x20-\x7e]{3,250}", data):
                s = b.decode("latin1").replace("\\", "/").lower()
                m = re.match(r"(.+?\.(?:dds|mwm|hkt|png|tga))", s)
                if m and m.group(1) in self.real:
                    got.add(m.group(1))
                    continue
                for l in range(len(s), 9, -1):
                    if s[:l] + ".mwm" in self.real:
                        got.add(s[:l] + ".mwm")
                        break
            # Moving parts (turret barrels, doors, wheels) are named without their folder: "file", then the name.
            for m in re.finditer(rb"\x04file([\x01-\x7f])", data):
                part = data[m.end():m.end() + m.group(1)[0]].decode("latin1").replace("\\", "/").lower()
                f = posixpath.normpath(posixpath.join(posixpath.dirname(n), part)) + ".mwm"
                if f in self.real:
                    got.add(f)
        got.discard(n)
        self._out[n] = got
        return got

    def all_behind(self, start):
        seen, todo = set(), list(start)
        while todo:
            for o in self.points_at(todo.pop()):
                if o not in seen:
                    seen.add(o)
                    todo.append(o)
        return seen


def name_of(e):
    """TypeId/SubtypeId of a definition, the name that saved worlds and blueprints use."""
    i = e.find("Id")
    if i is None:
        return None
    t = i.get("Type") or i.findtext("TypeId") or ""
    s = i.get("Subtype") or i.findtext("SubtypeId") or ""
    return t.strip().replace("MyObjectBuilder_", "") + "/" + s.strip()


def paths_in(e):
    """Every text in a definition that can be a file: it has a dot or a slash in it."""
    for k in e.iter():
        for s in [k.text or "", *k.attrib.values()]:
            if any(c in s for c in "\\/."):
                yield s


def read_things(mod):
    """Every definition of the mod with all the files it needs. A box without names in it is kept as one thing."""
    things = []
    for n in mod.defs:
        try:
            root = ET.fromstring(mod.read(n))
        except ET.ParseError as e:
            stop(f"{mod.real[n]} is not readable XML ({e}). Repair that file first, the game can't read it either.")
        count = collections.Counter()
        for number, box in enumerate(root):
            alone = box.find("Id") is not None or not len(box)
            for e in [box] if alone else list(box):
                first = {r for r in (mod.find(s) for s in paths_in(e)) if r}
                name = name_of(e)
                if name is None:
                    count[box.tag] += 1
                    key = f"{n}|{box.tag}" + ("" if not alone else f"|{count[box.tag]}")
                else:
                    key = name
                things.append({"file": n, "box": number, "tag": box.tag, "inside": not alone, "xml": e, "name": name,
                               "key": key, "need": first | mod.all_behind(first)})
    return things


def groups_of(things, limit):
    """Things that share files belong together, unless more than `limit` things share the file: then it is copied."""
    users = collections.Counter(f for t in things for f in t["need"])
    shared = {f for f, c in users.items() if c > limit}
    up, seen = list(range(len(things))), {}

    def top(a):
        while up[a] != a:
            up[a] = up[up[a]]
            a = up[a]
        return a

    for i, t in enumerate(things):
        for k in [("file", f) for f in sorted(t["need"]) if f not in shared] + [("key", t["key"])]:
            if k in seen:
                up[top(i)] = top(seen[k])
            else:
                seen[k] = i
    g = collections.defaultdict(list)
    for i in range(len(things)):
        g[top(i)].append(i)
    return [g[k] for k in sorted(g)], shared


def first_plan(mod, things, parts):
    used = set().union(*(t["need"] for t in things))
    share = max(1, len(used) / parts)
    files = lambda g: set().union(*(things[i]["need"] for i in g))
    for limit in (200, 100, 60, 40, 24, 16, 12, 8, 6, 4, 3, 2):
        groups, shared = groups_of(things, limit)
        if max(len(files(g)) for g in groups) <= share * 0.9:
            break
    bins = [{"files": set(), "things": 0} for _ in range(parts)]
    plan = {}
    for g in sorted(groups, key=lambda g: (-len(files(g)), things[g[0]]["key"])):
        need = files(g)
        room = [b for b in bins if len(b["files"] | need) <= share * 1.12] or [min(bins, key=lambda b: len(b["files"] | need))]
        more = lambda b: sum(mod.size[f] for f in need - b["files"]) * (1 if b["files"] else 0.999)
        b = min(room, key=lambda b: (round(more(b) / MB, 1), len(b["files"]) + b["things"] / 4))
        b["files"] |= need
        b["things"] += len(g)
        for i in g:
            plan[things[i]["key"]] = bins.index(b) + 1
    return plan


def plan_from_zips(out, name):
    """If the plan file got lost: read from the last zips which thing was in which part."""
    plan, k = {}, 1
    while os.path.exists(os.path.join(out, f"{name}-part-{k}.zip")):
        part = Mod(os.path.join(out, f"{name}-part-{k}.zip"))
        for t in read_things(part):
            plan.setdefault(t["key"], k)
        part.zip.close()
        k += 1
    return plan, k - 1


def grow_plan(mod, things, plan, parts):
    """New things go where most of their files already are. If none of their files is anywhere yet: the smallest part."""
    have = {k: set() for k in range(1, parts + 1)}
    for t in things:
        if t["key"] in plan:
            have[plan[t["key"]]] |= t["need"]
    new = [t for t in things if t["key"] not in plan]
    groups, _ = groups_of(new, 24) if new else ([], None)
    added = []
    for g in groups:
        need = set().union(*(new[i]["need"] for i in g))
        users = collections.Counter(f for k in have for f in have[k])
        own = lambda k: sum(mod.size[f] / users[f] for f in need & have[k])
        best = max(have, key=lambda k: (round(own(k)), -len(have[k])))
        if not round(own(best)):
            best = min(have, key=lambda k: len(have[k]))
        have[best] |= need
        for i in g:
            if new[i]["key"] not in plan:
                plan[new[i]["key"]] = best
                added.append((new[i]["key"], best))
    return added


def write_part(mod, path, things, files):
    """Same content gives the same zip every time: sorted names, fixed dates."""
    boxes = collections.defaultdict(lambda: collections.defaultdict(list))
    for t in things:
        boxes[t["file"]][(t["box"], t["tag"], t["inside"])].append(t["xml"])
    data = {}
    for f, bx in boxes.items():
        root = ET.Element("Definitions")
        for (_, tag, inside), els in sorted(bx.items(), key=lambda x: x[0][0]):
            if inside:
                ET.SubElement(root, tag).extend(els)
            else:
                root.extend(els)
        data[f] = b'<?xml version="1.0" encoding="utf-8"?>\n' + ET.tostring(root, encoding="utf-8")
    total = hashlib.sha256()
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED, compresslevel=6) as w:
        for n in sorted(set(files) | set(data)):
            body = data[n] if n in data else mod.read(n)
            total.update(n.encode() + b"\0" + hashlib.sha256(body).digest())
            i = zipfile.ZipInfo(mod.real[n], (2026, 1, 1, 0, 0, 0))
            i.create_system, i.external_attr = 0, 0
            i.compress_type = zipfile.ZIP_STORED if n.endswith(STORED) else zipfile.ZIP_DEFLATED
            w.writestr(i, body)
    return total.hexdigest()


def check(mod, things, paths, plan, unused, dropped):
    """Opens the finished zips again and compares them with the pack."""
    wrong, seen, held = [], collections.Counter(), set()
    plain = lambda e: ET.canonicalize(ET.tostring(e, encoding="unicode"), strip_text=True)
    want = collections.Counter((t["key"], hashlib.sha256(plain(t["xml"]).encode()).hexdigest()) for t in things)
    for k, p in paths.items():
        part = Mod(p)
        if part.zip.testzip():
            wrong.append(f"part {k}: the zip is damaged")
        for t in read_things(part):
            seen[(t["key"], hashlib.sha256(plain(t["xml"]).encode()).hexdigest())] += 1
            if plan.get(t["key"]) != k:
                wrong.append(f"part {k}: {t['key']} belongs to part {plan.get(t['key'])}")
        for n in part.real:
            if n in part.defs:
                gone = {s for s in set(paths_in(ET.fromstring(part.read(n)))) if mod.find(s) and not part.find(s)}
                wrong += [f"part {k}: {n} asks for {s}, which is not in this part" for s in sorted(gone)]
                continue
            held.add(n)
            if part.read(n) != mod.read(n):
                wrong.append(f"part {k}: {n} is not the same file as in the pack")
            if n not in unused:
                wrong += [f"part {k}: {n} uses {g}, which is not in this part" for g in sorted(mod.points_at(n) - part.points_at(n))]
        part.zip.close()
    for (key, _), c in (want - seen).items():
        wrong.append(f"{key} is missing or changed ({c}x)")
    for (key, _), c in (seen - want).items():
        wrong.append(f"{key} is in the parts more often than in the pack ({c}x)")
    for n in sorted(set(mod.real) - set(mod.defs) - held - dropped):
        wrong.append(f"{n} is in no part")
    return wrong


def main():
    sys.stdout.reconfigure(errors="replace")
    a = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    a.add_argument("pack")
    a.add_argument("--parts", type=int)
    a.add_argument("--name")
    a.add_argument("--out")
    a.add_argument("--plan")
    a.add_argument("--uploaded", action="store_true")
    a.add_argument("--drop-unused", action="store_true")
    a.add_argument("--modlist", nargs="+", metavar="ID")
    a = a.parse_args()
    pack = os.path.abspath(a.pack)
    if not os.path.exists(pack):
        stop(f"There is no file or folder {pack}")
    plan_file = a.plan or os.path.join(os.path.dirname(pack), "parts-plan.json")
    old = {}
    if os.path.exists(plan_file):
        with open(plan_file, encoding="utf-8") as f:
            old = json.load(f)
    if a.modlist:
        want = len(old.get("last_cut", {})) or len(a.modlist)
        if len(a.modlist) != want or len(set(a.modlist)) != want or not all(i.isdigit() for i in a.modlist):
            stop(f"The last cut has {want} parts, so give {want} different mod.io numbers, part 1 first.")
        for k, i in enumerate(a.modlist, 1):
            print(f"""    <ModItem FriendlyName="{(a.name or old.get('name') or 'GW-Pack')} part {k}">
      <Name>{i}.sbm</Name>
      <PublishedFileId>{i}</PublishedFileId>
      <PublishedServiceName>mod.io</PublishedServiceName>
    </ModItem>""")
        return
    if a.uploaded:
        if not old.get("last_cut"):
            stop("There is no cut to confirm yet. Cut the pack first.")
        old["players_have"] = old["last_cut"]
        with open(plan_file, "w", encoding="utf-8") as f:
            json.dump(old, f, indent=1, sort_keys=True)
        print("Noted: players now have the parts of the last cut. The next cut compares with these.")
        return
    start = time.time()
    name = a.name or old.get("name") or "GW-Pack"
    out = a.out or os.path.join(os.path.dirname(pack), "cut")
    os.makedirs(out, exist_ok=True)
    if not old:
        things, parts = plan_from_zips(out, name)
        if parts:
            old = {"things": things, "parts": parts}
            print(f"There is no {os.path.basename(plan_file)}, so the plan is read from the {parts} zips in {out}")
    parts = a.parts or old.get("parts") or 8
    if old and parts < old["parts"]:
        stop(f"The plan has {old['parts']} parts. Fewer would mean moving blocks between mods. For a whole new cut, move {plan_file} and the old zips away first.")
    mod = Mod(pack)
    print(f"Reading {pack}: {len(mod.real)} files", flush=True)
    if mod.skipped:
        print("Left out on purpose:", ", ".join(sorted(mod.skipped)))
    things = read_things(mod)
    used = set().union(*(t["need"] for t in things)) if things else set()
    common = {n for n in mod.real if n not in mod.defs and (n.startswith("data/") or "/" not in n)}
    credit = {n for n in common if "/" not in n and n.endswith((".txt", ".md"))}
    for n in common - credit:
        used |= mod.points_at(n)
    unused = set(mod.real) - set(mod.defs) - used - common
    dropped = unused if a.drop_unused else set()
    print(f"{len(things)} definitions in {len(mod.defs)} .sbc files use {len(used)} files. Nothing uses {len(unused)} files ({sum(mod.size[n] for n in unused) / MB:.1f} MB).")
    with open(os.path.join(out, "unused-files.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(f"{mod.real[n]}\t{mod.size[n]} bytes" for n in sorted(unused)) + "\n")
    plan = {k: v for k, v in old.get("things", {}).items()}
    if plan:
        gone = sorted(set(plan) - {t["key"] for t in things})
        for k in gone:
            del plan[k]
        added = grow_plan(mod, things, plan, parts)
        print(f"Using the plan {plan_file}: {len(added)} new, {len(gone)} gone, the rest stays in its part.")
        for k, p in added[:40]:
            print(f"  new in part {p}: {k}")
        for k in gone[:40]:
            print(f"  gone: {k}")
    else:
        plan = first_plan(mod, things, parts)
        print(f"First cut: a new plan with {parts} parts.")
    paths, hashes, rows = {}, {}, []
    for k in range(1, parts + 1):
        mine = [t for t in things if plan[t["key"]] == k]
        if not mine:
            print(f"  part {k} is still empty, so there is no zip for it")
            continue
        files = set().union(*(t["need"] for t in mine)) | credit
        if k == 1:
            files |= common | (unused - dropped)
            for n in common - credit:
                files |= {n} | mod.all_behind({n})
        files -= set(mod.defs)
        paths[k] = os.path.join(out, f"{name}-part-{k}.zip")
        hashes[str(k)] = write_part(mod, paths[k], mine, files)
        with zipfile.ZipFile(paths[k]) as z:
            count = len(z.namelist())
        rows.append((k, len(mine), count, os.path.getsize(paths[k])))
        with open(os.path.join(out, f"{name}-part-{k}-contents.txt"), "w", encoding="utf-8") as f:
            f.write("\n".join(sorted({t["key"] for t in mine})) + "\n")
        print(f"  part {k} written", flush=True)
    print("Checking the finished zips against the pack ...", flush=True)
    wrong = check(mod, things, paths, plan, unused, dropped)
    have = old.get("players_have", {})
    print(f"\n{'part':>4} {'definitions':>12} {'files':>6} {'size':>9}   upload?")
    for k, d, c, s in rows:
        state = "YES, new" if str(k) not in have else ("no, the same as last time" if have[str(k)] == hashes[str(k)] else "YES, changed")
        print(f"{k:>4} {d:>12} {c:>6} {s / MB:>6.1f} MB   {state}{'   (over 1,200 files: time for one more part, see --parts)' if c > 1200 else ''}")
    print(f"all together {sum(r[3] for r in rows) / MB:.1f} MB, the pack itself {sum(mod.size.values()) / MB:.1f} MB")
    if wrong:
        print(f"\nCHECK FAILED, {len(wrong)} problems. Do not upload these zips.")
        for w in wrong[:40]:
            print("  " + w)
        sys.exit(1)
    with open(plan_file, "w", encoding="utf-8") as f:
        json.dump({"about": "Which definition is in which part. Keep this file with the pack.", "name": name, "parts": parts,
                   "last_cut": hashes, "players_have": have, "things": plan}, f, indent=1, sort_keys=True)
    print(f"\nALL CHECKS PASSED in {time.time() - start:.0f} seconds. Every definition is in exactly one part, every file it uses is with it,")
    print(f"and every file is the same as in the pack. The zips are in {out}")


if __name__ == "__main__":
    main()
