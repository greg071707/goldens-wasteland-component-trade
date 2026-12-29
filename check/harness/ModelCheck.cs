// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved.
// CI only. Reads every model of a mod and of its slimmed copy with the game's own model reader and compares them:
// same parts, same materials, and for every corner of every triangle the same place, direction and picture position.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using VRageRender.Import;

namespace DsHarness
{
    public static class ModelCheck
    {
        private static readonly string[] Corners = { "Vertices", "Normals", "TexCoords0", "Binormals", "Tangents", "TexCoords1", "BlendIndices", "BlendWeights" };

        public static int Run(string folderA, string folderB)
        {
            int badAll = 0;
            foreach (var b in Directory.GetFiles(folderB, "*.zip"))
            {
                var a = Path.Combine(folderA, Path.GetFileName(b));
                int models = 0, bad = 0; long corners = 0, before = 0, after = 0; var watch = System.Diagnostics.Stopwatch.StartNew(); double msA = 0, msB = 0;
                List<string> names;
                using (var z = ZipFile.OpenRead(a)) names = z.Entries.Select(e => e.FullName).Where(n => n.EndsWith(".mwm", StringComparison.OrdinalIgnoreCase)).ToList();
                foreach (var n in names)
                {
                    models++;
                    try
                    {
                        double t0 = watch.Elapsed.TotalMilliseconds; var x = Read(Path.Combine(a, n.Replace('/', '\\')));
                        double t1 = watch.Elapsed.TotalMilliseconds; var y = Read(Path.Combine(b, n.Replace('/', '\\')));
                        msA += t1 - t0; msB += watch.Elapsed.TotalMilliseconds - t1;
                        var why = Compare(x, y, ref corners, ref before, ref after);
                        if (why != null && ++bad <= 10) Console.WriteLine("  DIFFERS " + n + ": " + why);
                    }
                    catch (Exception e) { if (++bad <= 10) Console.WriteLine("  FAILED " + n + ": " + e.Message); }
                }
                Console.WriteLine("MODELCHECK " + Path.GetFileName(b) + ": " + models + " models read by the game's own reader, " + bad + " differ | " + corners.ToString("N0") + " triangle corners compared | corners stored " + before.ToString("N0") + " to " + after.ToString("N0") + " | reading them all " + (msA / 1000).ToString("0.0") + " s to " + (msB / 1000).ToString("0.0") + " s");
                badAll += bad;
            }
            return badAll == 0 ? 0 : 1;
        }

        private static Dictionary<string, object> Read(string path)
        {
            var i = new MyModelImporter(); i.ImportData(path);
            var d = new Dictionary<string, object>(i.GetTagData());
            if (d.Count == 0) throw new Exception("nothing read");
            return d;
        }

        private static string Compare(Dictionary<string, object> x, Dictionary<string, object> y, ref long corners, ref long before, ref long after)
        {
            if (!x.Keys.OrderBy(k => k).SequenceEqual(y.Keys.OrderBy(k => k))) return "other sections";
            object px, py; var pa = x.TryGetValue("MeshParts", out px) ? px as List<MyMeshPartInfo> : null; var pb = y.TryGetValue("MeshParts", out py) ? py as List<MyMeshPartInfo> : null;
            if ((pa == null) != (pb == null)) return "parts missing";
            foreach (var k in x.Keys)
            {
                var la = x[k] as Array; var lb = y[k] as Array;
                if (la == null || lb == null || Corners.Contains(k)) continue;
                if (la.Length != lb.Length) return k + " has another length";
                for (int i = 0; i < la.Length; i++) if (la.GetValue(i).GetType().IsValueType && !la.GetValue(i).Equals(lb.GetValue(i))) return k + " differs";
            }
            foreach (var k in new[] { "BoundingBox", "BoundingSphere", "Dummies", "LODs", "Bones" })
            {
                object a, b; if (!x.TryGetValue(k, out a) || !y.TryGetValue(k, out b)) continue;
                var ca = a as ICollection; var cb = b as ICollection;
                if (ca != null ? ca.Count != cb.Count : !a.Equals(b)) return k + " differs";
            }
            if (pa == null) return null;
            if (pa.Count != pb.Count) return "another number of parts";
            var arraysA = Corners.Where(k => x.ContainsKey(k)).Select(k => (Array)x[k]).ToArray(); var arraysB = Corners.Where(k => y.ContainsKey(k)).Select(k => (Array)y[k]).ToArray();
            before += arraysA.Length > 0 ? arraysA[0].Length : 0; after += arraysB.Length > 0 ? arraysB[0].Length : 0;
            for (int p = 0; p < pa.Count; p++)
            {
                var ia = pa[p].m_indices; var ib = pb[p].m_indices;
                if (ia.Count != ib.Count || pa[p].Technique != pb[p].Technique || pa[p].m_MaterialDesc?.MaterialName != pb[p].m_MaterialDesc?.MaterialName) return "part " + p + " differs";
                for (int s = 0; s < arraysA.Length; s++)
                {
                    if (arraysA[s].Length == 0 && arraysB[s].Length == 0) continue;
                    var ha = arraysA[s] as IList; var hb = arraysB[s] as IList;
                    for (int i = 0; i < ia.Count; i++) if (!ha[ia[i]].Equals(hb[ib[i]])) return "part " + p + ": a corner differs in " + Corners[s];
                }
                corners += ia.Count;
            }
            return null;
        }
    }
}
