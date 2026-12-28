// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BulletXNA.BulletCollision;
using BulletXNA.LinearMath;
using VRageMath;
using VRageMath.PackedVector;
using VRageRender.Import;

namespace ModelMaker
{
    // Builds the GW Tank Tracks block models (.mwm) with the game's own model writer.
    // Usage: ModelMaker <DedicatedServer64 dir> <vanilla Models dir> <output dir>
    // Wheels copy their physics shape (Havok collision) from the vanilla wheel of the same size, so they roll exactly like
    // vanilla wheels; only the look is new. Track links have no Havok shape: the game uses the block's box.
    static class Program
    {
        const string Paint = "PaintedMetal_Colorable";   // takes the player's paint colour
        const string Dark = "PaintedMetal_VeryDark";     // dark steel / rubber look

        static string Dll, Models, Out;
        static Dictionary<string, object> Template;
        static Dictionary<string, MyMeshPartInfo> Materials = new Dictionary<string, MyMeshPartInfo>();
        static int Failures;

        static int Main(string[] args)
        {
            Dll = args[0]; Models = args[1]; Out = args[2];
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
            {
                var p = Path.Combine(Dll, new AssemblyName(e.Name).Name + ".dll");
                return File.Exists(p) ? Assembly.LoadFrom(p) : null;
            };
            Directory.CreateDirectory(Out);
            try { Run(); }
            catch (Exception e) { Console.WriteLine("FATAL " + e); return 2; }
            return Failures == 0 ? 0 : 1;
        }

        static Dictionary<string, object> Load(string rel)
        {
            var imp = new MyModelImporter();
            imp.ImportData(Path.Combine(Models, rel), null);
            return new Dictionary<string, object>(imp.GetTagData());
        }

        static void Run()
        {
            // Inline-geometry vanilla model as the layout template (materials, tag set).
            Template = Load(@"Cubes\small\Wheel1x1.mwm");
            foreach (var p in (List<MyMeshPartInfo>)Template[MyImporterConstants.TAG_MESH_PARTS])
                if (p.m_MaterialDesc != null && !Materials.ContainsKey(p.m_MaterialDesc.MaterialName)) Materials[p.m_MaterialDesc.MaterialName] = p;
            Console.WriteLine("Template materials: " + string.Join(", ", Materials.Keys));
            foreach (var rel in new[] { @"Cubes\small\MotorSuspension.mwm", @"Cubes\large\MotorSuspension.mwm", @"Cubes\large\MotorSuspension1x1.mwm",
                                        @"Cubes\small\WheelSuspension1x1.mwm", @"Cubes\small\WheelSuspension3x3.mwm", @"Cubes\large\WheelSuspension1x1.mwm", @"Cubes\large\WheelSuspension3x3.mwm" })
            {
                try
                {
                    var t = Load(rel);
                    var bb = (BoundingBox)t[MyImporterConstants.TAG_BOUNDING_BOX];
                    int nv = t.ContainsKey(MyImporterConstants.TAG_VERTICES) ? ((Array)t[MyImporterConstants.TAG_VERTICES]).Length : -1;
                    int hk = t.ContainsKey(MyImporterConstants.TAG_HAVOK_COLLISION_GEOMETRY) && t[MyImporterConstants.TAG_HAVOK_COLLISION_GEOMETRY] != null ? ((byte[])t[MyImporterConstants.TAG_HAVOK_COLLISION_GEOMETRY]).Length : -1;
                    Console.WriteLine("DUMP " + rel + " bbox " + bb.Min + " .. " + bb.Max + " verts " + nv + " havok " + hk + " geoAsset " + t.ContainsKey(MyImporterConstants.TAG_GEOMETRY_DATA_ASSET));
                    if (t.ContainsKey(MyImporterConstants.TAG_DUMMIES))
                        foreach (var kv in (Dictionary<string, MyModelDummy>)t[MyImporterConstants.TAG_DUMMIES])
                            Console.WriteLine("  dummy " + kv.Key + " at " + kv.Value.Matrix.Translation + " fwd " + kv.Value.Matrix.Forward + " up " + kv.Value.Matrix.Up + " scale " + kv.Value.Matrix.Scale);
                }
                catch (Exception e) { Console.WriteLine("DUMP " + rel + " failed: " + e.Message); }
            }

            foreach (var grid in new[] { "large", "small" })
            {
                float cell = grid == "large" ? 2.5f : 0.5f;
                float zc = grid == "large" ? 1.5f : 0.32f;      // wheel rest position = -MinHeight of the vanilla suspension (height is locked there)
                foreach (var size in new[] { "1x1", "3x3" })
                {
                    var src = Load(@"Cubes\" + grid + @"\WheelSuspension" + size + ".mwm");
                    var bb = (BoundingBox)src[MyImporterConstants.TAG_BOUNDING_BOX];
                    float r = new[] { bb.Max.X, -bb.Min.X, bb.Max.Z, -bb.Min.Z }.Max() * 0.98f;
                    float hw = bb.Max.Y * 0.9f;
                    float stub = bb.Min.Y * 0.95f;
                    string tag = (grid == "large" ? "Large" : "Small") + size;
                    Write("GWTrackRoadwheel_" + tag, Designs.RoadWheel(r, hw, stub), src);
                    Write("GWTrackSprocket_" + tag, Designs.Sprocket(r, hw, stub), src);
                    Write("GWTrackIdler_" + tag, Designs.Idler(r, hw, stub), src);

                    // the belt lives on the suspension block, round where the game puts the wheel
                    var susp = Load(@"Cubes\" + grid + @"\" + (grid == "large" && size == "1x1" ? "MotorSuspension1x1.mwm" : "MotorSuspension.mwm"));
                    var sd = (Dictionary<string, MyModelDummy>)susp[MyImporterConstants.TAG_DUMMIES];
                    var wd = (Dictionary<string, MyModelDummy>)src[MyImporterConstants.TAG_DUMMIES];
                    float motorY = sd.First(kv => kv.Key.StartsWith("electric_motor")).Value.Matrix.Translation.Y;
                    float wheelY = wd.First(kv => kv.Key.StartsWith("wheel")).Value.Matrix.Translation.Y;
                    var sbb = (BoundingBox)susp[MyImporterConstants.TAG_BOUNDING_BOX];
                    var fit = new Belts.Fit
                    {
                        R = r, Wy = motorY - wheelY, Zc = zc, HalfW = hw * 1.15f, Len = cell * (size == "3x3" ? 3 : 1),
                        MountMin = new Vector3(sbb.Min.X * 0.8f, -cell, sbb.Min.Z * 0.8f), MountMax = new Vector3(sbb.Max.X * 0.8f, cell * 0.9f, sbb.Max.Z * 0.8f),
                    };
                    Console.WriteLine(string.Format("FIT {0}: r {1:0.###} wheelY {2:0.###} zc {3} halfW {4:0.###} len {5}", tag, r, fit.Wy, zc, fit.HalfW, fit.Len));
                    Write("GWTrackBeltMid_" + tag, Belts.Middle(fit), susp);
                    Write("GWTrackBeltEndA_" + tag, Belts.End(fit, 1), susp);
                    if (tag == "Small3x3")
                    {
                        Obj("preview-mid", Belts.Middle(fit), Designs.RoadWheel(r, hw, stub), new Vector3(0, fit.Wy, zc));
                        Obj("preview-endA", Belts.End(fit, 1), Designs.Sprocket(r, hw, stub), new Vector3(0, fit.Wy, zc));
                    }
                    Write("GWTrackBeltEndB_" + tag, Belts.End(fit, -1), susp);
                }
            }
        }

        /// <summary>Plain OBJ of a belt piece plus its wheel where the game will put it, for checking the fit.</summary>
        static void Obj(string name, Mesh belt, Mesh wheel, Vector3 wheelAt)
        {
            var dir = Path.Combine(Out, "..", "preview");
            Directory.CreateDirectory(dir);
            using (var w = new StreamWriter(Path.Combine(dir, name + ".obj")))
            {
                int baseIdx = 1;
                foreach (var pair in new[] { Tuple.Create(belt, Vector3.Zero, "belt"), Tuple.Create(wheel, wheelAt, "wheel") })
                {
                    w.WriteLine("o " + pair.Item3);
                    foreach (var p in pair.Item1.Pos) w.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "v {0} {1} {2}", p.X + pair.Item2.X, p.Y + pair.Item2.Y, p.Z + pair.Item2.Z));
                    foreach (var part in pair.Item1.Parts)
                        for (int i = 0; i < part.Value.Count; i += 3)
                            w.WriteLine("f " + (part.Value[i] + baseIdx) + " " + (part.Value[i + 1] + baseIdx) + " " + (part.Value[i + 2] + baseIdx));
                    baseIdx += pair.Item1.Pos.Count;
                }
            }
        }

        static void Write(string name, Mesh mesh, Dictionary<string, object> physicsFrom)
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
                tags[MyImporterConstants.TAG_LODS] = new MyLODDescriptor[0];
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

                if (physicsFrom != null)
                {
                    tags[MyImporterConstants.TAG_HAVOK_COLLISION_GEOMETRY] = physicsFrom[MyImporterConstants.TAG_HAVOK_COLLISION_GEOMETRY];
                    tags[MyImporterConstants.TAG_DUMMIES] = physicsFrom[MyImporterConstants.TAG_DUMMIES];
                }
                else
                {
                    tags[MyImporterConstants.TAG_HAVOK_COLLISION_GEOMETRY] = new byte[0];
                    tags[MyImporterConstants.TAG_DUMMIES] = new Dictionary<string, MyModelDummy>();
                }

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
            Console.WriteLine(string.Format("OK {0,-34} {1,6} verts {2,6} tris {3} parts  havok {4,6} B  size {5}  {6} KB",
                Path.GetFileNameWithoutExtension(path), v.Length, mesh.TriangleCount, parts.Count, hk.Length, bb.Size, new FileInfo(path).Length / 1024));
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
