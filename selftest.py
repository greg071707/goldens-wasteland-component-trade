# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Tries cut_pack.py on a small made-up mod.  usage: python selftest.py"""
import json, os, random, re, shutil, subprocess, sys, tempfile, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cut_pack as C

work = tempfile.mkdtemp(prefix="cut-test-")
pack = os.path.join(work, "Pack")
random.seed(7)


def put(rel, data):
    p = os.path.join(pack, *rel.split("/"))
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with open(p, "wb") as f:
        f.write(data if isinstance(data, bytes) else data.encode())


def model(*uses, part=None):
    b = bytearray(random.randbytes(random.randint(300, 3000)))
    for u in uses:
        b += bytes([len(u)]) + u.encode() + b"\0"
    if part:
        b += b"\x04file" + bytes([len(part)]) + part.encode()
    return bytes(b)


def block(name, model_path, icon, extra=""):
    return (f'<Definition xsi:type="MyObjectBuilder_CubeBlockDefinition"><Id><TypeId>CubeBlock</TypeId><SubtypeId>{name}</SubtypeId></Id>'
            f"<DisplayName>{name} &amp; co</DisplayName><Icon>{icon}</Icon><Model>{model_path}</Model>{extra}</Definition>")


def sbc(tag, body):
    return ('<?xml version="1.0"?>\n<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema">'
            f"\n<!-- a remark --><{tag}>{body}</{tag}></Definitions>")


for t in range(6):                                                       # six families that share a texture each
    body = ""
    put(f"Textures/F{t}/skin_cm.dds", random.randbytes(5000))
    for b in range(20):
        n = f"F{t}_B{b}"
        put(f"Models/F{t}/{n}.mwm", model(f"Textures\\F{t}\\skin_cm.dds", "Textures\\Shared\\metal_ng.dds", f"Models\\F{t}\\{n}_LOD1", part=f"{n}_door" if b % 5 == 0 else None))
        put(f"Models/F{t}/{n}_LOD1.mwm", model(f"Textures\\F{t}\\skin_cm.dds"))
        if b % 5 == 0:
            put(f"Models/F{t}/{n}_door.mwm", model(f"Textures\\F{t}\\skin_cm.dds"))
        put(f"Textures/Icons/{n}.dds", random.randbytes(400))
        body += block(n, f"Models\\F{t}\\{n}.mwm", f"Textures\\Icons\\{n}.dds")
    put(f"Data/Blocks{t}.sbc", sbc("CubeBlocks", body))
put("Textures/Shared/metal_ng.dds", random.randbytes(9000))
put("Textures/Old/nobody.dds", random.randbytes(700))
put("Data/Entries.sbc", sbc("BlueprintClassEntries", "".join(f'<Entry Class="Tools" BlueprintSubtypeId="F0_B{i}" />' for i in range(9))))
put("CREDITS.txt", "made by us")
put("modinfo.sbmi", "<x/>")
put("thumbs.db", "x")

results = []


def run(*args, fail=False):
    r = subprocess.run([sys.executable, "-I", os.path.join(HERE, "cut_pack.py"), *args], capture_output=True, text=True)
    if (r.returncode != 0) != fail:
        print(r.stdout, r.stderr)
        sys.exit("selftest: the run ended with " + str(r.returncode))
    return r.stdout


def ok(what, yes):
    results.append(yes)
    print(("ok    " if yes else "WRONG ") + what)


def state(text):
    return {int(m[1]): m[2] for m in re.finditer(r"^ +(\d+) +\d+ +\d+ +[\d.]+ MB   (YES, new|YES, changed|no)", text, re.M)}


def changed(text):
    return [k for k, v in state(text).items() if v != "no"]


first = run(pack, "--parts", "4")
ok("first cut passes its checks and asks for 4 uploads", "ALL CHECKS PASSED" in first and changed(first) == [1, 2, 3, 4])
names = [zipfile.ZipFile(os.path.join(work, "cut", f"GW-Pack-part-{k}.zip")).namelist() for k in range(1, 5)]
ok("the credits are in every part, the old mod number in none", all("CREDITS.txt" in n and not any("sbmi" in x or "thumbs" in x for x in n) for n in names))
ok("the unused file is listed", "nobody.dds" in open(os.path.join(work, "cut", "unused-files.txt")).read())
ok("cutting again asks for all 4 until the upload is confirmed", changed(run(pack)) == [1, 2, 3, 4])
run(pack, "--uploaded")
ok("nothing changed: nothing to upload", changed(run(pack)) == [])

z = os.path.join(work, "Pack.zip")
with zipfile.ZipFile(z, "w", zipfile.ZIP_DEFLATED) as w:
    for d, _, fs in os.walk(pack):
        for f in fs:
            w.write(os.path.join(d, f), "Some Folder/" + os.path.relpath(os.path.join(d, f), pack))
ok("the zip of the pack, with a folder around it, gives the same parts", changed(run(z)) == [])

plan = lambda: json.load(open(os.path.join(work, "parts-plan.json")))["things"]
p = os.path.join(pack, "Data", "Blocks3.sbc")
text = open(p).read()
open(p, "w").write(text.replace("F3_B7 &amp; co", "Better name"))
ok("one block renamed on screen: one upload", changed(run(pack)) == [plan()["CubeBlock/F3_B7"]])
run(pack, "--uploaded")

put("Models/New/tank.mwm", model("Textures\\New\\tank_cm.dds"))
put("Textures/New/tank_cm.dds", random.randbytes(900))
put("Data/New.sbc", sbc("CubeBlocks", block("NewTank", "Models\\New\\tank.mwm", "Textures\\Icons\\F1_B1.dds") + block("NewSkin", "Models\\F2\\F2_B2.mwm", "Textures\\Icons\\F2_B2.dds")))
before = plan()
out = run(pack)
ok("two new blocks: they join the parts that hold their files, nothing else moves",
   plan()["CubeBlock/NewSkin"] == before["CubeBlock/F2_B2"] and plan()["CubeBlock/NewTank"] == before["CubeBlock/F1_B1"]
   and all(plan()[k] == v for k, v in before.items()) and set(changed(out)) == {before["CubeBlock/F2_B2"], before["CubeBlock/F1_B1"]})
run(pack, "--uploaded")

os.remove(os.path.join(pack, "Data", "New.sbc"))
out = run(pack)
ok("blocks taken out again: only their parts change, and part 1, which keeps the files nobody uses",
   "2 gone" in out and set(changed(out)) == {1, before["CubeBlock/F2_B2"], before["CubeBlock/F1_B1"]})
run(pack, "--uploaded")

put("Textures/Shared/metal_ng.dds", random.randbytes(9000))
ok("a picture every part uses: every part has to go up", changed(run(pack)) == [1, 2, 3, 4])
run(pack, "--uploaded")

os.rename(os.path.join(work, "parts-plan.json"), os.path.join(work, "lost.json"))
run(pack)
ok("a lost plan is read back from the zips", plan() == json.load(open(os.path.join(work, "lost.json")))["things"])
run(pack, "--uploaded")
out = run(pack, "--parts", "5")
ok("a fifth part leaves the four alone and waits for new blocks", "part 5 is still empty" in out and changed(out) == [])
put("Models/New/boat.mwm", model("Textures\\New\\boat_cm.dds"))
put("Textures/New/boat_cm.dds", random.randbytes(900))
put("Textures/Icons/boat.dds", random.randbytes(90))
put("Data/New.sbc", sbc("CubeBlocks", block("NewBoat", "Models\\New\\boat.mwm", "Textures\\Icons\\boat.dds")))
out = run(pack)
ok("a block with files of its own fills the empty fifth part", changed(out) == [5] and plan()["CubeBlock/NewBoat"] == 5)

out = run(pack, "--modlist", "11", "22", "33", "44", "55")
ok("the lines for the mod list", out.count("<ModItem ") == 5 and "<PublishedFileId>33</PublishedFileId>" in out and "stop" not in out.lower())
ok("too few numbers are refused", "STOPPED" in run(pack, "--modlist", "11", "22", fail=True))
m = C.Mod(pack)
things = C.read_things(m)
paths = {k: os.path.join(work, "cut", f"GW-Pack-part-{k}.zip") for k in range(1, 6)}
plan_now, unused = plan(), {"textures/old/nobody.dds", "models/new/tank.mwm", "textures/new/tank_cm.dds"}
ok("the check finds nothing wrong with the good zips", C.check(m, things, paths, plan_now, unused, set()) == [])


def spoil(what, change):
    good = paths[2] + ".good"
    shutil.copy(paths[2], good)
    with zipfile.ZipFile(good) as a, zipfile.ZipFile(paths[2], "w") as b:
        for n in a.namelist():
            d = change(n, a.read(n))
            if d is not None:
                b.writestr(n, d)
    wrong = C.check(m, things, paths, plan_now, unused, set())
    os.replace(good, paths[2])
    ok(f"the check notices {what}: {wrong[0] if wrong else 'NOTHING'}", bool(wrong))


one = next(n for n in names[1] if n.endswith(".mwm") and "LOD" in n)
door = next(n for n in names[1] if n.endswith("_door.mwm"))
data = next(n for n in names[1] if n.endswith(".sbc") and "Blocks" in n)
spoil("a far-away model that got lost", lambda n, d: None if n == one else d)
spoil("a moving part that got lost", lambda n, d: None if n == door else d)
spoil("a picture that is not the same", lambda n, d: d + b"x" if n.endswith("metal_ng.dds") else d)
spoil("a definition that got lost", lambda n, d: re.sub(rb"<Definition .*?</Definition>", b"", d, count=1, flags=re.S) if n == data else d)
spoil("a definition that changed", lambda n, d: d.replace(b"<DisplayName>", b"<DisplayName>x", 1) if n == data else d)
shutil.rmtree(work)
print(f"{sum(results)} of {len(results)} checks passed")
sys.exit(0 if all(results) else 1)
