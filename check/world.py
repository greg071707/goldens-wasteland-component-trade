# Downloads a world from mod.io, unpacks it and says which mods, planets and kinds of objects it holds. Read only.
# usage: world.py <name_id> <dir> <mods.json>
import collections, gzip, json, os, re, subprocess, sys, urllib.parse, urllib.request, zipfile
B = os.environ["MODIO_API_BASE"]; K = os.environ["MODIO_API_KEY"]; name, out, mj = sys.argv[1:]
if not os.path.exists("world.zip"):
    u = B + "/games/264/mods?" + urllib.parse.urlencode({"api_key": K, "name_id": name})
    d = json.load(urllib.request.urlopen(urllib.request.Request(u, headers={"User-Agent": "mod-check", "Accept": "application/json"})))["data"]
    if not d: sys.exit("world not found on mod.io")
    m = d[0]; f = m["modfile"]
    print("world", m["id"], [t["name"] for t in m["tags"]], f["filename"], f["filesize"], "scan", f["virus_status"], f["virus_positive"])
    subprocess.run(["curl", "-sSfL", "--retry", "3", "-o", "world.zip", f["download"]["binary_url"]], check=True)
with zipfile.ZipFile("world.zip") as z:
    print([(i.filename, i.date_time) for i in z.infolist() if "SANDBOX" in i.filename.upper()]); z.extractall(out)
for r, _, fs in os.walk(out):
    for x in fs:
        if not x.startswith("Boulder"): print("  file", x, os.path.getsize(os.path.join(r, x)))
def text(p):
    b = open(p, "rb").read()
    return (gzip.decompress(b) if b[:2] == b"\x1f\x8b" else b).decode("utf-8", "replace")
for r, _, fs in os.walk(out):
    if "Sandbox.sbc" in fs: root = r; break
else: sys.exit("no Sandbox.sbc in the world")
res = {}
for n in ("Sandbox.sbc", "Sandbox_config.sbc"):
    p = os.path.join(root, n)
    if not os.path.exists(p): continue
    t = text(p); mods = re.findall(r'<ModItem(?: FriendlyName="([^"]*)")?[^>]*>(.*?)</ModItem>', t, re.S)
    res[n] = [[a, re.search(r"<PublishedFileId>(\d+)", b).group(1), (re.search(r"<PublishedServiceName>([^<]*)", b) or [0, "?"])[1]] for a, b in mods]
    print(n, len(res[n]), "mods"); 
    print("   ", re.findall(r"<(?:AppVersion|ExperimentalMode|BlockLimitsEnabled|TotalPCU|MaxPlanets|OnlineMode)>[^<]*", t))
for n in os.listdir(root):
    if not re.match(r"SANDBOX_.*\.sbs$", n): continue
    t = text(os.path.join(root, n))
    b5 = os.path.join(root, n + "B5")
    if os.path.exists(b5):
        raw = open(b5, "rb").read(); raw = gzip.decompress(raw) if raw[:2] == b"\x1f\x8b" else raw
        print("   B5", len(raw), {k: raw.count(k) for k in (b"Pertam", b"Planet-26", b"GWWastelandS4", b"Boulder-")})
    print(n, len(t), collections.Counter(re.findall(r'<MyObjectBuilder_EntityBase xsi:type="([^"]+)"', t)))
    print("   planets", re.findall(r"<PlanetGenerator>([^<]*)", t), "storages", re.findall(r"<StorageName>([^<]*)", t)[:40])
json.dump({"root": os.path.abspath(root), "mods": res}, open(mj, "w"))
