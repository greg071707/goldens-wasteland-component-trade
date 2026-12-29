# Downloads mods from mod.io and reports what is in them. Read only.
# usage: mods.py <outdir for unpacked mods> <report.json> name|id ...
import json, os, re, sys, urllib.request, urllib.parse, zipfile, subprocess, hashlib, time
import xml.etree.ElementTree as ET
B = os.environ.get("MODIO_API_BASE") or "https://g-264.modapi.io/v1"; K = os.environ["MODIO_API_KEY"]
def api(p, **q):
    q["api_key"] = K
    r = urllib.request.Request(B + "/games/264" + p + "?" + urllib.parse.urlencode(q), headers={"Accept": "application/json", "User-Agent": "mod-check"})
    for n in range(4):
        try: return json.load(urllib.request.urlopen(r, timeout=60))
        except Exception as e:
            if n == 3 or getattr(e, "code", 0) == 404: raise
            time.sleep(3)
out, rep = sys.argv[1], {}
for want in sys.argv[3:]:
    try:
        m = api("/mods/" + want) if want.isdigit() else (api("/mods", name_id=want)["data"] or [None])[0]
        if not m: rep[want] = {"error": "not found"}; continue
        f = m["modfile"]; zp = os.path.join(out, str(m["id"]) + ".zip"); os.makedirs(out, exist_ok=True)
        r = {"id": m["id"], "name": m["name"], "by": m["submitted_by"]["username"], "visible": m["visible"], "status": m["status"], "tags": [t["name"] for t in m["tags"]],
             "file": f.get("filename"), "version": f.get("version"), "added": time.strftime("%Y-%m-%d %H:%M", time.gmtime(f["date_added"])), "zip": f["filesize"], "scan": [f.get("virus_status"), f.get("virus_positive")], "platforms": f.get("platforms")}
        r["needs"] = [[d["mod_id"], d["name"], d.get("visible"), d.get("status")] for d in api(f"/mods/{m['id']}/dependencies")["data"]]
        subprocess.run(["curl", "-sSfL", "--retry", "3", "-o", zp, f["download"]["binary_url"]], check=True)
        z = zipfile.ZipFile(zp); names = [i for i in z.infolist() if not i.is_dir()]
        r["unpacked"] = sum(i.file_size for i in names); r["files"] = len(names); r["top"] = sorted({i.filename.replace("\\", "/").split("/")[0] for i in names})[:15]
        r["scripts"] = [i.filename for i in names if re.search(r"\.(cs|dll)$", i.filename, re.I)][:20]
        r["dds"] = sum(i.file_size for i in names if i.filename.lower().endswith(".dds")); r["mwm"] = sum(i.file_size for i in names if i.filename.lower().endswith(".mwm"))
        bad, defs = [], {}
        for i in names:
            if not re.search(r"(^|/)data/.*\.sbc$", i.filename.replace("\\", "/"), re.I): continue
            try: root = ET.fromstring(z.read(i))
            except Exception as e: bad.append([i.filename, str(e)]); continue
            for kind in root:
                for d in (kind if len(kind) and kind.find("Id") is None else [kind]):
                    n = d.find("Id")
                    if n is None: continue
                    t = (n.findtext("TypeId") or n.get("Type") or "").replace("MyObjectBuilder_", ""); s = n.findtext("SubtypeId") or n.get("Subtype") or ""
                    defs.setdefault(kind.tag + "|" + t + "/" + s, []).append(hashlib.md5(ET.tostring(d)).hexdigest()[:6])
        r["planets"] = [k.split("/", 1)[1] for k in defs if "PlanetGeneratorDefinition/" in k]
        r["badsbc"] = bad; r["defs"] = defs
        dest = os.path.join(out, "m" + str(m["id"])); z.extractall(dest)
        z.close()
        # a zip with one folder around everything
        r["wrapped"] = not any(re.match(r"(?i)data[/\\]", i.filename) for i in names)
        os.remove(zp); rep[want] = r
    except Exception as e: rep[want] = {"error": repr(e)}
    print(want, json.dumps({k: v for k, v in rep[want].items() if k != "defs"}), "defs", len(rep[want].get("defs", {})), flush=True)
json.dump(rep, open(sys.argv[2], "w"))
if any("error" in r for r in rep.values()): sys.exit("a mod did not download")
