# Pack cutter

Cuts one big Space Engineers mod into several smaller mods that each work on their own. The blocks keep their names, so worlds and blueprints keep working.

Why: the game reads the whole file list of a mod's zip again for every file it looks for. One mod with 7,000 files took 7 minutes to load on a test server, the same content in 8 mods took about 1 minute.

You need Python 3.8 or newer from https://www.python.org/downloads/ and nothing else.

## Use it on Windows

1. Drag the pack (its folder or its .zip) onto `Cut the pack.bat`.
2. Wait for `ALL CHECKS PASSED`. The zips are in the folder `cut` next to the pack.
3. Upload the parts that say `YES` to mod.io.
4. Drag the pack onto `The parts are uploaded.bat`, so the next cut knows what players have.

Keep the file `parts-plan.json` that appears next to the pack. It keeps every block in the same part next time, so changing one block means one small upload.

## Use it from a command line

```
python cut_pack.py "D:\Mods\GW Pack"
python cut_pack.py "D:\Mods\GW Pack" --uploaded
python cut_pack.py "D:\Mods\GW Pack" --modlist 1111111 2222222 3333333 4444444 5555555 6666666 7777777 8888888
```

`python cut_pack.py --help` lists every option. `python selftest.py` tries the tool on a small made-up mod.

## What it does

* It puts every definition (block, gun, ammo, recipe) in one part, together with every file it uses: models, far-away models, moving parts, pictures, sounds.
* A file that many things share is copied into each part that needs it.
* It opens the finished zips again and compares them with the pack: nothing missing, nothing changed, nothing twice.
* It leaves out `modinfo.sbmi`, because that file holds the number of the old mod page.

Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
