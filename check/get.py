# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Downloads mods from mod.io as they are (zipped). Read only.  usage: get.py <folder> <id> ...
import json, os, subprocess, sys, time, urllib.parse, urllib.request
BASE = os.environ.get("MODIO_API_BASE") or "https://g-264.modapi.io/v1"
def api(path):
    r = urllib.request.Request(BASE + "/games/264" + path + "?" + urllib.parse.urlencode({"api_key": os.environ["MODIO_API_KEY"]}), headers={"Accept": "application/json", "User-Agent": "mod-check"})
    for n in range(4):
        try: return json.load(urllib.request.urlopen(r, timeout=60))
        except Exception:
            if n == 3: raise
            time.sleep(3)
out = sys.argv[1]; os.makedirs(out, exist_ok=True); total = 0
for i in sys.argv[2:]:
    m = api("/mods/" + i); f = m["modfile"]; p = os.path.join(out, i + ".zip")
    subprocess.run(["curl", "-sSfL", "--retry", "3", "-o", p, f["download"]["binary_url"]], check=True)
    if os.path.getsize(p) != f["filesize"]: sys.exit("size differs: " + i)
    total += f["filesize"]; print(i, m["name"], "| version", f.get("version"), "|", f["filesize"], "bytes", flush=True)
print("total", total)
