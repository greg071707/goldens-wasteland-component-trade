#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Downloads the songs listed in songs-online.txt into songs/ and writes CREDITS.txt. Skips (and reports) bad links."""
import os, sys, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
ok, credits = 0, []
for line in open(os.path.join(HERE, "songs-online.txt"), encoding="utf-8"):
    line = line.strip()
    if not line or line.startswith("#"):
        continue
    title, url, credit = [p.strip() for p in line.split("|", 2)]
    ext = os.path.splitext(url.split("?")[0])[1] or ".mp3"
    dest = os.path.join(HERE, "songs", title + ext.lower())
    try:
        req = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0 (GW Music mod builder)"})
        data = urllib.request.urlopen(req, timeout=60).read()
        if len(data) < 50000:
            raise ValueError("file too small (%d bytes)" % len(data))
        open(dest, "wb").write(data)
        credits.append(credit)
        ok += 1
        print("got", title, len(data) // 1024, "KB")
    except Exception as e:
        print("SKIPPED", title, "-", e)
with open(os.path.join(HERE, "CREDITS.txt"), "w", encoding="utf-8") as f:
    f.write("Music in GW Music:\n" + "\n".join(credits) + "\nLicensed under Creative Commons: By Attribution 4.0 License, http://creativecommons.org/licenses/by/4.0/ (where stated)\n")
print(ok, "song(s) downloaded")
