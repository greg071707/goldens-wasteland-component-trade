// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BulletXNA.BulletCollision;
using BulletXNA.LinearMath;
using VRageMath;
using VRageMath.PackedVector;
using VRageRender.Import;

namespace OilModelMaker
{
    // GW Oil Industry model writer.
    // Usage: OilModelMaker <DedicatedServer64 dir> <vanilla Content dir> <models-src dir (*.gwm)> <output Models dir> <probe out dir>
    // Geometry is designed in Python (oilmod/models-src/design.py) and written as simple text files (*.gwm):
    //   SOURCE <vanilla model path relative to Content, or ->   dummies (conveyor ports, flame points, upgrade ports) copied from it
    //   M <material>    following triangles use this material (any material found in the vanilla models)
    //   V x y z nx ny nz u v
    //   T a b c         (0-based vertex indices)
    // This program only packs them into .mwm with the game's own exporter, and dumps vanilla dummies/materials (probe).
    static class Program
    {
        static string Dll, Content, Src, Out, ProbeDir;
        static Dictionary<string, object> Template;
        static Dictionary<string, MyMeshPartInfo> Materials = new Dictionary<string, MyMeshPartInfo>(StringComparer.OrdinalIgnoreCase);
        static int Failures;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static int Main(string[] args)
        {
            Dll = args[0]; Content = args[1]; Src = args[2]; Out = args[3]; ProbeDir = args[4];
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                var p = Path.Combine(Dll, new AssemblyName(e.Name).Name + ".dll");
                return File.Exists(p) ? Assembly.LoadFrom(p) : null;
            };
            Directory.CreateDirectory(Out); Directory.CreateDirectory(ProbeDir);
            try { Run(); }
            catch (Exception e) { Console.WriteLine("FATAL " + e); return 2; }
            return Failures == 0 ? 0 : 1;
        }

        static Dictionary<string, object> Load(string rel)
        {
            var imp = new MyModelImporter();
            imp.ImportData(Path.Combine(Content, rel.TrimStart('\\', '/').Replace('\\', Path.DirectorySeparatorChar)), null);
            return new Dictionary<string, object>(imp.GetTagData());
        }

        static string F(float f) { return f.ToString("0.#####", Inv); }

        static string Describe(object o)
        {
            if (o == null) return "null";
            var sb = new StringBuilder();
            foreach (var fi in o.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                var v = fi.GetValue(o);
                if (v is IDictionary) { sb.Append(fi.Name + "={"); foreach (DictionaryEntry de in (IDictionary)v) sb.Append(de.Key + ":" + de.Value + ";"); sb.Append("} "); }
                else sb.Append(fi.Name + "=" + v + " ");
            }
            foreach (var pi in o.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (pi.GetIndexParameters().Length > 0) continue;
                object v; try { v = pi.GetValue(o); } catch { continue; }
                if (v is IDictionary) { sb.Append(pi.Name + "={"); foreach (DictionaryEntry de in (IDictionary)v) sb.Append(de.Key + ":" + de.Value + ";"); sb.Append("} "); }
                else sb.Append(pi.Name + "=" + v + " ");
            }
            return sb.ToString();
        }

        static void Run()
        {
            Template = Load(@"Models\Cubes\small\Wheel1x1.mwm");

            // ---- materials from every base-game cube model (large and small), so designs can use any of them
            var matUse = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            var matDesc = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in Directory.GetFiles(Path.Combine(Content, "Models", "Cubes"), "*.mwm", SearchOption.AllDirectories))
            {
                var fn = Path.GetFileName(f);
                if (fn.Contains("_LOD") || fn.Contains("Construction")) continue;
                try
                {
                    var imp = new MyModelImporter();
                    imp.ImportData(f, null);
                    var t = imp.GetTagData();
                    if (!t.ContainsKey(MyImporterConstants.TAG_MESH_PARTS)) continue;
                    foreach (var p in (List<MyMeshPartInfo>)t[MyImporterConstants.TAG_MESH_PARTS])
                    {
                        if (p.m_MaterialDesc == null) continue;
                        var n = p.m_MaterialDesc.MaterialName;
                        if (!Materials.ContainsKey(n)) { Materials[n] = p; matDesc[n] = Describe(p.m_MaterialDesc) + " technique=" + p.Technique; matUse[n] = new List<string>(); }
                        if (matUse[n].Count < 6) matUse[n].Add(fn);
                    }
                }
                catch { }
            }
            using (var w = new StreamWriter(Path.Combine(ProbeDir, "materials.txt")))
                foreach (var n in Materials.Keys.OrderBy(x => x))
                    w.WriteLine(n + "\n    used in: " + string.Join(", ", matUse[n]) + "\n    " + matDesc[n]);
            Console.WriteLine("Materials found: " + Materials.Count);

            // ---- dummies of the vanilla models we take ports/flame points from
            var wanted = File.ReadAllLines(Path.Combine(Src, "probe-models.txt")).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#"));
            using (var w = new StreamWriter(Path.Combine(ProbeDir, "dummies.txt")))
                foreach (var rel in wanted)
                {
                    try
                    {
                        var t = Load(rel);
                        var bb = (BoundingBox)t[MyImporterConstants.TAG_BOUNDING_BOX];
                        w.WriteLine("MODEL " + rel + " bbox " + F(bb.Min.X) + " " + F(bb.Min.Y) + " " + F(bb.Min.Z) + " " + F(bb.Max.X) + " " + F(bb.Max.Y) + " " + F(bb.Max.Z));
                        if (t.ContainsKey(MyImporterConstants.TAG_DUMMIES))
                            foreach (var kv in (Dictionary<string, MyModelDummy>)t[MyImporterConstants.TAG_DUMMIES])
                            {
                                var m = kv.Value.Matrix;
                                w.WriteLine("  DUMMY " + kv.Key + " M " + string.Join(" ", new[] { m.M11, m.M12, m.M13, m.M21, m.M22, m.M23, m.M31, m.M32, m.M33, m.M41, m.M42, m.M43 }.Select(F)) +
                                    (kv.Value.CustomData != null && kv.Value.CustomData.Count > 0 ? " DATA " + string.Join(";", kv.Value.CustomData.Select(c => c.Key + "=" + c.Value)) : ""));
                            }
                        if (t.ContainsKey(MyImporterConstants.TAG_LODS) && t[MyImporterConstants.TAG_LODS] is MyLODDescriptor[])
                            foreach (var lod in (MyLODDescriptor[])t[MyImporterConstants.TAG_LODS])
                                w.WriteLine("  LOD " + Describe(lod));
                        if (t.ContainsKey(MyImporterConstants.TAG_MESH_PARTS))
                            w.WriteLine("  MATERIALS " + string.Join(", ", ((List<MyMeshPartInfo>)t[MyImporterConstants.TAG_MESH_PARTS]).Where(p => p.m_MaterialDesc != null).Select(p => p.m_MaterialDesc.MaterialName)));
                    }
                    catch (Exception e) { w.WriteLine("MODEL " + rel + " FAILED " + e.Message); }
                }

            // ---- full meshes of a few vanilla models (reference shapes, e.g. what a conveyor port looks like)
            var meshList = Path.Combine(Src, "probe-meshes.txt");
            if (File.Exists(meshList))
            {
                var md = Path.Combine(ProbeDir, "meshes"); Directory.CreateDirectory(md);
                foreach (var rel in File.ReadAllLines(meshList).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith("#")))
                {
                    try
                    {
                        var t = Load(rel);
                        if (!t.ContainsKey(MyImporterConstants.TAG_VERTICES) && t.ContainsKey(MyImporterConstants.TAG_GEOMETRY_DATA_ASSET))
                            t = Load((string)t[MyImporterConstants.TAG_GEOMETRY_DATA_ASSET] + ".mwm");
                        var v = (HalfVector4[])t[MyImporterConstants.TAG_VERTICES];
                        var nr = (Byte4[])t[MyImporterConstants.TAG_NORMALS];
                        var uv = t.ContainsKey(MyImporterConstants.TAG_TEXCOORDS0) ? (HalfVector2[])t[MyImporterConstants.TAG_TEXCOORDS0] : new HalfVector2[0];
                        var sb = new StringBuilder("SOURCE -\n");
                        var vi = 0;
                        foreach (var part in (List<MyMeshPartInfo>)t[MyImporterConstants.TAG_MESH_PARTS])
                        {
                            sb.Append("M " + (part.m_MaterialDesc != null ? part.m_MaterialDesc.MaterialName : "?") + "\n");
                            var ix = part.m_indices;
                            for (int i = 0; i + 2 < ix.Count; i += 3)
                            {
                                for (int k = 0; k < 3; k++)
                                {
                                    int j = ix[i + k];
                                    var pp = Pack.Unpack(v[j]); var nn = Pack.UnpackNormal(nr[j]);
                                    var tt = j < uv.Length ? uv[j].ToVector2() : Vector2.Zero;
                                    sb.Append("V " + F(pp.X) + " " + F(pp.Y) + " " + F(pp.Z) + " " + F(nn.X) + " " + F(nn.Y) + " " + F(nn.Z) + " " + F(tt.X) + " " + F(tt.Y) + "\n");
                                }
                                sb.Append("T " + vi + " " + (vi + 1) + " " + (vi + 2) + "\n"); vi += 3;
                            }
                        }
                        File.WriteAllText(Path.Combine(md, rel.Replace('\\', '_').Replace('/', '_').Replace(".mwm", ".gwm")), sb.ToString());
                        Console.WriteLine("mesh dump " + rel + " " + vi / 3 + " tris");
                    }
                    catch (Exception e)
                    {
                        Console.WriteLine("mesh dump FAILED " + rel + ": " + e.Message);
                        try { var t2 = Load(rel); Console.WriteLine("  geometry asset: " + t2[MyImporterConstants.TAG_GEOMETRY_DATA_ASSET]);
                              foreach (var a in typeof(MyModelImporter).Assembly.GetTypes().Where(x => x.Name.IndexOf("Geometry", StringComparison.OrdinalIgnoreCase) >= 0 || x.Name.IndexOf("MeshData", StringComparison.OrdinalIgnoreCase) >= 0)) Console.WriteLine("  type " + a.FullName + " : " + string.Join(",", a.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name))); Console.WriteLine("  tags: " + string.Join(", ", t2.Select(kv => kv.Key + "=" + (kv.Value == null ? "null" : kv.Value.GetType().Name + (kv.Value is Array ? "[" + ((Array)kv.Value).Length + "]" : ""))))); } catch { }
                    }
                }
            }

            // ---- our models
            var dummyCache = new Dictionary<string, Dictionary<string, MyModelDummy>>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in Directory.GetFiles(Src, "*.gwm").OrderBy(x => x))
            {
                var name = Path.GetFileNameWithoutExtension(f);
                try
                {
                    string source;
                    var extra = new Dictionary<string, Matrix>();
                    var mesh = Read(f, out source, extra);
                    Dictionary<string, MyModelDummy> d = null;
                    if (source != "-")
                    {
                        if (!dummyCache.TryGetValue(source, out d))
                        {
                            var t = Load(source);
                            d = new Dictionary<string, MyModelDummy>();
                            // only ports, terminals, flame points and damage spots; never vanilla subparts (pistons, propellers)
                            if (t.ContainsKey(MyImporterConstants.TAG_DUMMIES))
                                foreach (var kv in (Dictionary<string, MyModelDummy>)t[MyImporterConstants.TAG_DUMMIES])
                                    if (kv.Key.StartsWith("detector_", StringComparison.OrdinalIgnoreCase) || kv.Key.StartsWith("thruster_flame", StringComparison.OrdinalIgnoreCase) || kv.Key.StartsWith("Damage", StringComparison.OrdinalIgnoreCase)
                                        || kv.Key == "astronaut" || kv.Key == "TopLadder" || kv.Key.StartsWith("pole_", StringComparison.Ordinal))   // ladder climb points
                                        d[kv.Key] = kv.Value;
                            dummyCache[source] = d;
                        }
                    }
                    if (NoSrcPorts && d != null)
                        d = d.Where(kv => !kv.Key.StartsWith("detector_conveyor", StringComparison.OrdinalIgnoreCase)).ToDictionary(kv => kv.Key, kv => kv.Value);
                    if (extra.Count > 0)
                    {
                        d = d == null ? new Dictionary<string, MyModelDummy>() : new Dictionary<string, MyModelDummy>(d);
                        foreach (var kv in extra) d[kv.Key] = NewDummy(kv.Key, kv.Value);
                    }
                    foreach (var m in mesh.Parts.Keys)
                        if (!Materials.ContainsKey(m)) throw new Exception("unknown material " + m);
                    Write(name, mesh, d);
                }
                catch (Exception e) { Failures++; Console.WriteLine("FAILED " + name + ": " + e.Message); }
            }
        }

        static MyModelDummy template;
        static bool NoSrcPorts;
        static readonly Dictionary<string, Dictionary<string, object>> ExtraData = new Dictionary<string, Dictionary<string, object>>();

        // A new dummy = a copy of a real vanilla port dummy (so every field the exporter writes is filled), with our matrix.
        static MyModelDummy NewDummy(string name, Matrix m)
        {
            if (template == null)
            {
                var t = Load(@"Models\Cubes\large\HydrogenTank.mwm");
                foreach (var kv in (Dictionary<string, MyModelDummy>)t[MyImporterConstants.TAG_DUMMIES])
                    if (kv.Key.StartsWith("detector_conveyor", StringComparison.OrdinalIgnoreCase)) { template = kv.Value; break; }
            }
            var clone = (MyModelDummy)typeof(object).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(template, null);
            Dictionary<string, object> cd;
            if (ExtraData.TryGetValue(name, out cd))
            {
                var d = new Dictionary<string, object>(); foreach (var kv in cd) d[kv.Key] = kv.Value;
                clone.CustomData = d;
            }
            else
            {
                var d = new Dictionary<string, object>(); if (template.CustomData != null) foreach (var kv in template.CustomData) d[kv.Key] = kv.Value;
                clone.CustomData = d;
            }
            foreach (var fi in typeof(MyModelDummy).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (fi.FieldType == typeof(Matrix)) fi.SetValue(clone, m);
                else if (fi.FieldType == typeof(string) && fi.Name.IndexOf("Name", StringComparison.OrdinalIgnoreCase) >= 0) fi.SetValue(clone, name);
            }
            return clone;
        }

        static Mesh Read(string path, out string source, Dictionary<string, Matrix> extra)
        {
            var mesh = new Mesh();
            ExtraData.Clear();
            NoSrcPorts = false;
            source = "-";
            List<int> part = null;
            foreach (var raw in File.ReadLines(path))
            {
                var l = raw.Trim();
                if (l.Length == 0) continue;
                var p = l.Split(' ');
                switch (p[0])
                {
                    case "SOURCE": source = l.Substring(7).Trim(); break;
                    case "NOSRCPORTS": NoSrcPorts = true; break;
                    case "LOD": mesh.Lods.Add(new KeyValuePair<float, string>(float.Parse(p[1], Inv), p[2])); break;   // make_lods.py: distance, model name
                    case "DUMMY":
                        {
                            var v = p.Skip(2).Take(12).Select(x => float.Parse(x, Inv)).ToArray();
                            extra[p[1]] = new Matrix(v[0], v[1], v[2], 0, v[3], v[4], v[5], 0, v[6], v[7], v[8], 0, v[9], v[10], v[11], 1);
                            var cd = new Dictionary<string, object>();
                            foreach (var kvp in p.Skip(14)) { var e = kvp.IndexOf('='); if (e > 0) cd[kvp.Substring(0, e)] = kvp.Substring(e + 1); }
                            if (cd.Count > 0) ExtraData[p[1]] = cd;
                        }
                        break;
                    case "M":
                        if (!mesh.Parts.TryGetValue(p[1], out part)) { part = new List<int>(); mesh.Parts[p[1]] = part; }
                        break;
                    case "V":
                        mesh.Pos.Add(new Vector3(float.Parse(p[1], Inv), float.Parse(p[2], Inv), float.Parse(p[3], Inv)));
                        mesh.Nrm.Add(new Vector3(float.Parse(p[4], Inv), float.Parse(p[5], Inv), float.Parse(p[6], Inv)));
                        mesh.Uv.Add(new Vector2(float.Parse(p[7], Inv), float.Parse(p[8], Inv)));
                        break;
                    case "T":
                        part.Add(int.Parse(p[1])); part.Add(int.Parse(p[2])); part.Add(int.Parse(p[3]));
                        break;
                }
            }
            return mesh;
        }

        static void Write(string name, Mesh mesh, Dictionary<string, MyModelDummy> dummies)
        {
            var path = Path.Combine(Out, name + ".mwm");
            try
            {
                var tags = new Dictionary<string, object>(Template);
                foreach (var k in new[] { MyImporterConstants.TAG_GEOMETRY_DATA_ASSET, MyImporterConstants.TAG_FBXHASHSTRING, MyImporterConstants.TAG_HKTHASHSTRING, MyImporterConstants.TAG_XMLHASHSTRING })
                    tags.Remove(k);

                int n = mesh.Pos.Count;
                var verts = new HalfVector4[n]; var nrm = new Byte4[n]; var uv = new HalfVector2[n]; var tan = new Byte4[n]; var bin = new Byte4[n];
                for (int i = 0; i < n; i++)
                {
                    var p = mesh.Pos[i]; var nn = mesh.Nrm[i];
                    verts[i] = Pack.Position(p);
                    nrm[i] = Pack.Normal(nn);
                    uv[i] = new HalfVector2(mesh.Uv[i].X, mesh.Uv[i].Y);
                    var t = Pack.TangentFor(nn);
                    tan[i] = Pack.TangentSign(new Vector4(t, 1));
                    bin[i] = Pack.Normal(Vector3.Normalize(Vector3.Cross(nn, t)));
                }
                tags[MyImporterConstants.TAG_VERTICES] = verts;
                tags[MyImporterConstants.TAG_NORMALS] = nrm;
                tags[MyImporterConstants.TAG_TEXCOORDS0] = uv;
                tags[MyImporterConstants.TAG_TANGENTS] = tan;
                tags[MyImporterConstants.TAG_BINORMALS] = bin;
                tags[MyImporterConstants.TAG_TEXCOORDS1] = new HalfVector2[0];
                tags[MyImporterConstants.TAG_BLENDINDICES] = new Vector4I[0];
                tags[MyImporterConstants.TAG_BLENDWEIGHTS] = new Vector4[0];
                tags[MyImporterConstants.TAG_BONES] = new MyModelBone[0];
                tags[MyImporterConstants.TAG_BONE_MAPPING] = new Vector3I[0];
                tags[MyImporterConstants.TAG_LODS] = Lods(mesh);
                tags[MyImporterConstants.TAG_MESH_SECTIONS] = new List<MyMeshSectionInfo>();

                var parts = new List<MyMeshPartInfo>();
                foreach (var kv in mesh.Parts)
                {
                    var t = Materials[kv.Key];
                    parts.Add(new MyMeshPartInfo { m_MaterialHash = t.m_MaterialHash, m_MaterialDesc = t.m_MaterialDesc, Technique = t.Technique, m_indices = kv.Value.ToList() });
                }
                tags[MyImporterConstants.TAG_MESH_PARTS] = parts;

                var box = mesh.Bounds();
                tags[MyImporterConstants.TAG_BOUNDING_BOX] = box;
                tags[MyImporterConstants.TAG_BOUNDING_SPHERE] = BoundingSphere.CreateFromBoundingBox(box);
                tags[MyImporterConstants.TAG_MODEL_INFO] = new MyModelInfo(mesh.TriangleCount, n, box.Size);
                tags[MyImporterConstants.TAG_MODEL_BVH] = Bvh(mesh);

                tags[MyImporterConstants.TAG_HAVOK_COLLISION_GEOMETRY] = new byte[0];
                tags[MyImporterConstants.TAG_DUMMIES] = dummies ?? new Dictionary<string, MyModelDummy>();

                Exception first = null;
                foreach (var flag in new[] { ExportFlag, !ExportFlag })
                {
                    try { Export(path, tags, flag); Check(path, mesh); ExportFlag = flag; first = null; break; }
                    catch (Exception e) { if (first == null) first = e; Console.WriteLine("  export flag " + flag + ": " + e.Message); }
                }
                if (first != null) throw first;
            }
            catch (Exception e)
            {
                Failures++;
                Console.WriteLine("FAILED " + name + ": " + e);
            }
        }

        // Distance detail levels: the game loads "Models\<name>" from the folder that holds this model's Models folder
        // (same form as the base game's own LOD paths, which the probe prints to dummies.txt as "LOD ...").
        static MyLODDescriptor[] Lods(Mesh mesh)
        {
            var list = new List<MyLODDescriptor>();
            foreach (var kv in mesh.Lods)
            {
                if (!File.Exists(Path.Combine(Src, kv.Value + ".gwm"))) throw new Exception("LOD model missing: " + kv.Value);
                var d = new MyLODDescriptor();
                d.Distance = kv.Key;
                d.Model = @"Models\" + kv.Value;
                list.Add(d);
            }
            return list.ToArray();
        }

        static bool ExportShown;
        static bool ExportFlag = true;
        static void Export(string path, Dictionary<string, object> tags, bool flag)
        {
            var m = typeof(MyModelExporter).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance)
                .First(x => x.Name == "ExportModelData");
            var ps = m.GetParameters();
            if (!ExportShown) { ExportShown = true; Console.WriteLine("Exporter: " + m + " params " + string.Join(",", ps.Select(x => x.Name))); }
            var argv = new object[ps.Length];
            argv[0] = path; argv[1] = tags;
            for (int i = 2; i < ps.Length; i++) argv[i] = ps[i].ParameterType == typeof(bool) ? (object)flag : (ps[i].HasDefaultValue ? ps[i].DefaultValue : null);
            object target = m.IsStatic ? null : new MyModelExporter();
            m.Invoke(target, argv);
        }

        /// <summary>Read the file back with the game's importer and check it matches what we built.</summary>
        static void Check(string path, Mesh mesh)
        {
            var back = new MyModelImporter();
            back.ImportData(path, null);
            var t = back.GetTagData();
            if (!t.ContainsKey(MyImporterConstants.TAG_VERTICES))
                throw new Exception("no Vertices on read-back; tags: " + string.Join(", ", t.Keys) + "; file " + new FileInfo(path).Length + " B");
            var v = (HalfVector4[])t[MyImporterConstants.TAG_VERTICES];
            var parts = (List<MyMeshPartInfo>)t[MyImporterConstants.TAG_MESH_PARTS];
            var bvh = t.ContainsKey(MyImporterConstants.TAG_MODEL_BVH) ? t[MyImporterConstants.TAG_MODEL_BVH] : null;
            var hk = (byte[])t[MyImporterConstants.TAG_HAVOK_COLLISION_GEOMETRY];
            float err = 0;
            for (int i = 0; i < v.Length; i += Math.Max(1, v.Length / 50)) err = Math.Max(err, (Pack.Unpack(v[i]) - mesh.Pos[i]).Length());
            var bb = (BoundingBox)t[MyImporterConstants.TAG_BOUNDING_BOX];
            if (v.Length != mesh.Pos.Count || err > 0.01f || bvh == null) throw new Exception("read-back mismatch: verts " + v.Length + "/" + mesh.Pos.Count + " err " + err + " bvh " + (bvh != null));
            var lods = t.ContainsKey(MyImporterConstants.TAG_LODS) ? t[MyImporterConstants.TAG_LODS] as MyLODDescriptor[] : null;
            if (mesh.Lods.Count > 0 && (lods == null || lods.Length != mesh.Lods.Count)) throw new Exception("LODs lost on read-back");
            Console.WriteLine(string.Format("OK {0,-34} {1,6} verts {2,6} tris {3} parts  havok {4,6} B  size {5}  {6} KB{7}",
                Path.GetFileNameWithoutExtension(path), v.Length, mesh.TriangleCount, parts.Count, hk.Length, bb.Size, new FileInfo(path).Length / 1024,
                lods == null || lods.Length == 0 ? "" : "  LODs " + string.Join(", ", lods.Select(x => x.Model + " @" + x.Distance + "m"))));
        }

        // ---------------------------------------------------------------- BVH for ray casts (placement, welding, shooting)

        class TriManager : IPrimitiveManagerBase
        {
            readonly List<Vector3[]> m_tris = new List<Vector3[]>();
            public TriManager(Mesh m)
            {
                foreach (var l in m.Parts.Values)
                    for (int i = 0; i + 2 < l.Count; i += 3) m_tris.Add(new[] { m.Pos[l[i]], m.Pos[l[i + 1]], m.Pos[l[i + 2]] });
            }
            static IndexedVector3 I(Vector3 v) { return new IndexedVector3(v.X, v.Y, v.Z); }
            public void Cleanup() { }
            public bool IsTrimesh() { return true; }
            public int GetPrimitiveCount() { return m_tris.Count; }
            public void GetPrimitiveBox(int i, out AABB box)
            {
                var t = m_tris[i];
                var mn = Vector3.Min(t[0], Vector3.Min(t[1], t[2])); var mx = Vector3.Max(t[0], Vector3.Max(t[1], t[2]));
                box = new AABB(I(mn), I(mx));
            }
            public void GetPrimitiveTriangle(int i, PrimitiveTriangle tri)
            {
                var t = m_tris[i];
                tri.m_vertices[0] = I(t[0]); tri.m_vertices[1] = I(t[1]); tri.m_vertices[2] = I(t[2]);
            }
        }

        static GImpactQuantizedBvh Bvh(Mesh mesh)
        {
            var b = new GImpactQuantizedBvh(new TriManager(mesh));
            b.BuildSet();
            return b;
        }
    }

    /// <summary>Vertex packing, same maths as the game's VF_Packer / PositionPacker.</summary>
    static class Pack
    {
        public static HalfVector4 Position(Vector3 p)
        {
            float max = Math.Max(Math.Abs(p.X), Math.Max(Math.Abs(p.Y), Math.Abs(p.Z)));
            float mul = Math.Min((float)Math.Floor(max), 2048f);
            float inv;
            if (mul > 0) inv = 1f / mul; else mul = inv = 1f;
            return new HalfVector4(inv * p.X, inv * p.Y, inv * p.Z, mul);
        }

        public static Vector3 Unpack(HalfVector4 h) { var v = h.ToVector4(); return v.W * new Vector3(v.X, v.Y, v.Z); }

        public static Vector3 UnpackNormal(Byte4 b)
        {
            uint v = b.PackedValue;
            float x = (v & 0x7fff) / 32767f * 2f - 1f, y = ((v >> 16) & 0x7fff) / 32767f * 2f - 1f;
            float z = (float)Math.Sqrt(Math.Max(0, 1 - x * x - y * y));
            return new Vector3(x, y, (v & 0x8000) != 0 ? z : -z);
        }

        public static Byte4 Normal(Vector3 n)
        {
            float x = 0.5f * (n.X + 1f), y = 0.5f * (n.Y + 1f);
            uint sx = (ushort)(x * 32767), sy = (ushort)(y * 32767);
            sx |= (ushort)((n.Z > 0 ? 1 : 0) << 15);
            var b = new Byte4(); b.PackedValue = sx | sy << 16; return b;
        }

        public static Byte4 TangentSign(Vector4 t)
        {
            float x = 0.5f * (t.X + 1f), y = 0.5f * (t.Y + 1f);
            uint sx = (ushort)(x * 32767), sy = (ushort)(y * 32767);
            sx |= (ushort)((t.Z > 0 ? 1 : 0) << 15);
            sy |= (ushort)((t.W > 0 ? 1 : 0) << 15);
            var b = new Byte4(); b.PackedValue = sx | sy << 16; return b;
        }

        /// <summary>The U direction of the planar texture mapping used in Mesh, made perpendicular to the normal.</summary>
        public static Vector3 TangentFor(Vector3 n)
        {
            var a = Vector3.Abs(n);
            Vector3 u = a.X >= a.Y && a.X >= a.Z ? Vector3.Forward * -1 : a.Y >= a.X && a.Y >= a.Z ? Vector3.Right : Vector3.Right;
            var t = u - n * Vector3.Dot(u, n);
            if (t.LengthSquared() < 1e-6f) t = Vector3.CalculatePerpendicularVector(n);
            return Vector3.Normalize(t);
        }
    }
}
