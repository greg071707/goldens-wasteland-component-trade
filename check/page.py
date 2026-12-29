# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# What the public mod.io page of each of our mods says: owner, tags, platforms, pictures. Read only.
# usage: page.py <id> ...
import json, os, sys, urllib.parse, urllib.request
BASE = os.environ["MODIO_API_BASE"]
def api(path, **q):
    q["api_key"] = os.environ["MODIO_API_KEY"]
    r = urllib.request.Request(BASE + "/games/264" + path + "?" + urllib.parse.urlencode(q), headers={"Accept": "application/json", "User-Agent": "mod-check"})
    return json.load(urllib.request.urlopen(r, timeout=60))
g = api("")
print("GAME", {k: g.get(k) for k in ("submission_option", "dependency_option", "community_options", "maturity_options", "api_access_options", "platforms", "max_file_size", "max_upload_size")})
for t in g.get("tag_options", []): print("GAME TAGS", t.get("name"), t.get("type"), "hidden" if t.get("hidden") else "", "locked" if t.get("locked") else "", t.get("tags"))
for i in sys.argv[1:]:
    m = api("/mods/" + i); f = m.get("modfile") or {}
    print("PAGE", i, m["name"], "| owner", m["submitted_by"]["username"], "| page", m.get("name_id"), "| summary", repr(m.get("summary")), "| tags", [t["name"] for t in m.get("tags", [])],
          "| platforms", [(p.get("platform"), p.get("modfile_live")) for p in m.get("platforms", [])], "| file platforms", [(p.get("platform"), p.get("status")) for p in f.get("platforms", [])],
          "| maturity", m.get("maturity_option"), "| community", m.get("community_options"), "| credit", m.get("credit_options"), "| dependencies", m.get("dependencies"), "| homepage", m.get("homepage_url"),
          "| logo", (m.get("logo") or {}).get("filename"), "| pictures", len(((m.get("media") or {}).get("images")) or []), "| file name", f.get("filename"), "| virus", f.get("virus_status"), f.get("virus_positive"))
