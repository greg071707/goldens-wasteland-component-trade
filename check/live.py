# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Which file of each of our mods players get right now: version, size and the day it was added.
# usage: live.py <id> ...
import datetime, json, os, sys, urllib.parse, urllib.request
BASE = os.environ["MODIO_API_BASE"]
def api(path, **q):
    q["api_key"] = os.environ["MODIO_API_KEY"]
    r = urllib.request.Request(BASE + "/games/264" + path + "?" + urllib.parse.urlencode(q), headers={"Accept": "application/json", "User-Agent": "mod-check"})
    return json.load(urllib.request.urlopen(r, timeout=60))
total = 0
for i in sys.argv[1:]:
    m = api("/mods/" + i); f = m.get("modfile") or {}
    total += f.get("filesize", 0)
    n = api("/mods/" + i + "/files", _limit=1)["result_total"]
    when = datetime.datetime.fromtimestamp(f.get("date_added", 0) - 6 * 3600, datetime.timezone.utc)
    print(f"LIVE {i} {m['name']} | page {m.get('name_id')} | visible {m.get('visible')} status {m.get('status')} | file {f.get('id')} version {f.get('version')} | {f.get('filesize', 0):,} bytes zipped, {f.get('filesize_uncompressed', 0):,} unpacked | added {when:%b %d %H:%M} CT | files so far {n} | subscribers {m.get('stats', {}).get('subscribers_total')} downloads {m.get('stats', {}).get('downloads_total')}")
print(f"LIVE total {total:,} bytes")
