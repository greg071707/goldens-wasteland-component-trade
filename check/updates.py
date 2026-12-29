# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# How often each of our mods got a new file on mod.io. Every new file is a full download for every player.
# usage: updates.py <id> ...
import collections, datetime, json, os, sys, urllib.parse, urllib.request
BASE = os.environ["MODIO_API_BASE"]
def api(path, **q):
    q["api_key"] = os.environ["MODIO_API_KEY"]
    r = urllib.request.Request(BASE + "/games/264" + path + "?" + urllib.parse.urlencode(q), headers={"Accept": "application/json", "User-Agent": "mod-check"})
    return json.load(urllib.request.urlopen(r, timeout=60))
for i in sys.argv[1:]:
    m = api("/mods/" + i); files = []; off = 0
    while True:
        d = api("/mods/" + i + "/files", _limit=100, _offset=off, _sort="date_added"); files += d["data"]; off += 100
        if off >= d["result_total"]: break
    day = collections.OrderedDict()
    for f in files: k = datetime.datetime.utcfromtimestamp(f["date_added"] - 6 * 3600).strftime("%b %d"); day.setdefault(k, []).append(f["filesize"])
    s = m.get("stats", {})
    print(f"{i} {m['name']}: {len(files)} files, {sum(f['filesize'] for f in files) / 1e9:.2f} GB in all, downloads {s.get('downloads_total')} (today {s.get('downloads_today')}), added {datetime.datetime.utcfromtimestamp(m['date_added'] - 6 * 3600):%b %d}")
    print("   ", "; ".join(f"{k}: {len(v)} x, last {v[-1] / 1e6:.0f} MB" for k, v in day.items()))
