#!/usr/bin/env python3
# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
"""Builds the "GW Music" data mod (no scripts, Xbox safe) from the files in songs/.

Drop songs in songs/ (mp3, ogg, m4a, flac, wav). The file name becomes the song name in game, e.g.
"Rusted Dawn.mp3" -> "Rusted Dawn". Only add music you are allowed to share (royalty-free, CC, or your own):
the mod is public on mod.io.

    python3 build_music_mod.py <version> <out_dir> [--ffmpeg PATH]

Writes <out_dir>/GW-Music-<version>-modio-upload.zip (Data/, Audio/, metadata.mod, thumb.jpg at the top).
"""
import os, re, shutil, subprocess, sys, tempfile, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
SONGS = os.path.join(HERE, "songs")
EXTS = (".mp3", ".ogg", ".m4a", ".flac", ".wav", ".aac", ".opus")
RATE = "32000"          # Hz; keeps downloads small for Xbox, still sounds fine for game music
PREFIX = "GWM_"
BLOCK_PREFIX = "GWS_"      # sound block copy of each song (heard around the block)
BLOCK_RANGE = 300         # metres
CATEGORY = "GW_Radio"


def esc(t):
    return t.replace('&', '&amp;').replace('"', '&quot;').replace('<', '&lt;').replace('>', '&gt;')


def cue_name(title):
    return PREFIX + re.sub(r"[^A-Za-z0-9]+", "_", title).strip("_")


def main():
    args = sys.argv[1:]
    ff = "ffmpeg"
    if "--ffmpeg" in args:
        i = args.index("--ffmpeg"); ff = args[i + 1]; del args[i:i + 2]
    if len(args) != 2:
        sys.exit(__doc__)
    version, out = args[0], os.path.abspath(args[1])
    os.makedirs(out, exist_ok=True)
    songs = sorted(f for f in os.listdir(SONGS) if f.lower().endswith(EXTS))
    if not songs:
        sys.exit("No songs in songs/.")
    work = tempfile.mkdtemp()
    try:
        audio = os.path.join(work, "Audio", "GW")
        os.makedirs(audio)
        os.makedirs(os.path.join(work, "Data"))
        entries, seen, titles = [], set(), []
        for fn in songs:
            title = os.path.splitext(fn)[0].strip()
            cue = cue_name(title)
            if cue in seen:
                sys.exit("Two songs end up with the same name: " + title)
            seen.add(cue)
            wav = cue[len(PREFIX):] + ".wav"
            subprocess.run([ff, "-hide_banner", "-loglevel", "error", "-y", "-i", os.path.join(SONGS, fn), "-vn",
                            "-af", "loudnorm=I=-16:TP=-1.5:LRA=11", "-ac", "2", "-ar", RATE, "-c:a", "pcm_s16le",
                            os.path.join(audio, wav)], check=True)
            entries.append((cue, wav))
            titles.append(title)
            print("ok", title, "->", cue)
        sounds = "\n".join(f"""    <Sound>
      <Id><TypeId>MyObjectBuilder_AudioDefinition</TypeId><SubtypeId>{cue}</SubtypeId></Id>
      <Category>Music</Category>
      <MusicCategory>{CATEGORY}</MusicCategory>
      <Volume>0.8</Volume>
      <StreamSound>true</StreamSound>
      <Waves><Wave Type="D2"><Start>Audio\\GW\\{wav}</Start></Wave></Waves>
    </Sound>""" for cue, wav in entries)
        # Same file again as a sound block sound: every song shows in every Sound Block's list, no commands needed.
        # Type D2 + category Sb like the game's own sound block sounds: D3 waves must be mono, stereo ones are refused.
        block_sounds = "\n".join(f"""    <Sound>
      <Id><TypeId>MyObjectBuilder_AudioDefinition</TypeId><SubtypeId>{BLOCK_PREFIX + cue[len(PREFIX):]}</SubtypeId></Id>
      <Category>Sb</Category>
      <MaxDistance>{BLOCK_RANGE}</MaxDistance>
      <Volume>1</Volume>
      <StreamSound>true</StreamSound>
      <Waves><Wave Type="D2"><Start>Audio\\GW\\{wav}</Start></Wave></Waves>
    </Sound>""" for cue, wav in entries)
        listing = "\n".join(f'        <SoundDesc Id="{BLOCK_PREFIX + cue[len(PREFIX):]}" SoundName="GW: {esc(title)}" />' for (cue, wav), title in zip(entries, titles))
        with open(os.path.join(work, "Data", "GW_Music.sbc"), "w", encoding="utf-8") as f:
            f.write('<?xml version="1.0" encoding="utf-8"?>\n<Definitions xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
                    'xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <Sounds>\n' + sounds + '\n' + block_sounds + '\n  </Sounds>\n'
                    '  <SoundCategories>\n    <SoundCategory>\n'
                    '      <Id><TypeId>SoundCategoryDefinition</TypeId><SubtypeId>GW_Music</SubtypeId></Id>\n'
                    '      <Sounds>\n' + listing + '\n      </Sounds>\n    </SoundCategory>\n  </SoundCategories>\n</Definitions>\n')
        with open(os.path.join(work, "metadata.mod"), "w", encoding="utf-8") as f:
            f.write('<?xml version="1.0" encoding="utf-8"?>\n<ModMetadata xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" '
                    'xmlns:xsd="http://www.w3.org/2001/XMLSchema">\n  <ModVersion>%s</ModVersion>\n</ModMetadata>\n' % version)
        credits = os.path.join(HERE, "CREDITS.txt")
        if os.path.exists(credits):
            shutil.copy(credits, os.path.join(work, "CREDITS.txt"))
        thumb = os.path.join(HERE, "thumb.jpg")
        if os.path.exists(thumb):
            shutil.copy(thumb, os.path.join(work, "thumb.jpg"))
        z = os.path.join(out, f"GW-Music-{version}-modio-upload.zip")
        with zipfile.ZipFile(z, "w", zipfile.ZIP_DEFLATED) as zf:
            for root, _, files in os.walk(work):
                for fn in sorted(files):
                    full = os.path.join(root, fn)
                    zf.write(full, os.path.relpath(full, work).replace(os.sep, "/"))
        print(f"{len(entries)} song(s). Wrote {z} ({os.path.getsize(z) // 1024} KB)")
    finally:
        shutil.rmtree(work, ignore_errors=True)


if __name__ == "__main__":
    main()
