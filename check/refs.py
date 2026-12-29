# Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
# Which file of a mod points at which other file of the same mod. Names are lower case with forward slashes.
import posixpath, re, xml.etree.ElementTree as ET
TEXT = (".sbc", ".sbl", ".cs", ".xml", ".resx", ".txt", ".vs", ".sbs")
class Refs:
    def __init__(self, z):
        self.z = z; self.info = {}
        for i in z.infolist():
            if not i.is_dir(): self.info[i.filename.replace("\\", "/").lower()] = i
        self.sbc = [n for n in self.info if n.startswith("data/") and n.endswith(".sbc")]
        self.roots = {n for n in self.info if n.startswith("data/") or "/" not in n}
        self._out = {}
    def resolve(self, s):
        s = s.strip().replace("\\", "/").lower().lstrip("/")
        for c in (s, "audio/" + s, "textures/" + s, "models/" + s):
            if c in self.info: return c
            if c + ".mwm" in self.info: return c + ".mwm"
        return None
    def strings(self, text):
        for s in re.findall(r"[^<>\"|*?\r\n\t]{3,260}", text):
            if "\\" in s or "/" in s or "." in s: yield s
    def out(self, n):
        if n in self._out: return self._out[n]
        got = set()
        if n.endswith(TEXT):
            for s in self.strings(self.z.read(self.info[n]).decode("utf-8", "replace")):
                r = self.resolve(s)
                if r: got.add(r)
        elif n.endswith(".mwm"):
            data = self.z.read(self.info[n])
            for b in re.findall(rb"(?i)(?:textures|models|audio)[\\/][\x20-\x7e]{3,250}", data):
                s = b.decode("latin1").replace("\\", "/").lower()
                m = re.match(r"(.+?\.(?:dds|mwm|hkt|png|tga))", s)
                if m and m.group(1) in self.info: got.add(m.group(1)); continue
                for l in range(len(s), 9, -1):
                    if s[:l] + ".mwm" in self.info: got.add(s[:l] + ".mwm"); break
            # Moving parts (turret barrels, doors, wheels) are named without their folder: "file", then the name.
            for m in re.finditer(rb"\x04file([\x01-\x7f])", data):
                part = data[m.end():m.end() + m.group(1)[0]].decode("latin1").replace("\\", "/").lower()
                f = posixpath.normpath(posixpath.join(posixpath.dirname(n), part)) + ".mwm"
                if f in self.info: got.add(f)
        got.discard(n); self._out[n] = got; return got
    def closure(self, start):
        seen, todo = set(), list(start)
        while todo:
            n = todo.pop()
            for o in self.out(n):
                if o not in seen: seen.add(o); todo.append(o)
        return seen
