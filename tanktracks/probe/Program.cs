// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

// Probe 2: dump members of the model import/export types, and the tags of a few vanilla models.
class Program
{
    static string Dir;
    static void Main(string[] args)
    {
        Dir = args[0];
        var models = args[1];
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            var p = Path.Combine(Dir, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(p) ? Assembly.LoadFrom(p) : null;
        };
        var render = Assembly.LoadFrom(Path.Combine(Dir, "VRage.Render.dll"));
        var math = Assembly.LoadFrom(Path.Combine(Dir, "VRage.Math.dll"));
        foreach (var name in new[] { "VRageRender.Import.MyModelImporter", "VRageRender.Import.MyMeshPartInfo", "VRageRender.Import.MyMaterialDescriptor",
                                     "VRageRender.Import.MyModelInfo", "VRageRender.Import.MyMeshSectionInfo", "VRageRender.Import.MyImporterConstants",
                                     "VRageRender.Import.MyModelExporter", "VRageRender.Import.MyModelDummy" })
            Dump(render.GetType(name));
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies().ToList())
        {
            Type[] ts; try { ts = a.GetTypes(); } catch (ReflectionTypeLoadException ex) { ts = ex.Types.Where(t => t != null).ToArray(); } catch { continue; }
            foreach (var t in ts.Where(t => t.FullName != null && (t.FullName.EndsWith(".IPrimitiveManagerBase") || t.FullName.EndsWith(".PrimitiveTriangle") || t.FullName.EndsWith("BulletCollision.AABB") || t.FullName.EndsWith(".VF_Packer") || t.FullName.EndsWith(".IndexedVector3") && t.FullName.StartsWith("BulletXNA") || t.FullName.EndsWith("Import.MyModelBone") || t.FullName.EndsWith("Import.MyLODDescriptor") || t.FullName.EndsWith("TriangleShapeEx"))))
                Dump(t);
        }
        // load the importer and dump tags of some vanilla models
        var imp = render.GetType("VRageRender.Import.MyModelImporter");
        return;
        var all = Directory.GetFiles(models, "*.mwm", SearchOption.AllDirectories).OrderBy(x => x).ToList();
        Console.WriteLine("MODEL FILES: " + all.Count);
        foreach (var f in all) { var fn = Path.GetFileName(f).ToLowerInvariant(); if (fn.Contains("wheel") || fn.Contains("suspension") || fn.Contains("armor") && fn.Length < 24) Console.WriteLine("  file " + f.Substring(models.Length)); }
        foreach (var f in all)
        {
            var fn = Path.GetFileName(f).ToLowerInvariant();
            if (!(fn == "wheelsuspension1x1.mwm" || fn == "wheelsuspension3x3.mwm" || fn == "motorsuspension1x1.mwm" || fn == "armorcube.mwm" || fn == "armorslope.mwm" || fn == "wheel1x1.mwm")) continue;
            Console.WriteLine("=== " + f.Substring(models.Length));
            try
            {
                var o = Activator.CreateInstance(imp);
                var m = imp.GetMethods().First(x => x.Name == "ImportData" && x.GetParameters().Length >= 1);
                var ps = m.GetParameters();
                var argv = new object[ps.Length];
                argv[0] = f;
                for (int i = 1; i < ps.Length; i++) argv[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : null;
                m.Invoke(o, argv);
                var tags = (IDictionary)imp.GetMethod("GetTagData").Invoke(o, null);
                foreach (DictionaryEntry kv in tags)
                {
                    var v = kv.Value;
                    string d = v == null ? "null" : v.GetType().Name;
                    if (v is Array) d += "[" + ((Array)v).Length + "]";
                    if (v is ICollection && !(v is Array)) d += " count " + ((ICollection)v).Count;
                    if (v is string || v is float || v is bool || v is int) d += " = " + v;
                    Console.WriteLine("  " + kv.Key + " : " + d);
                    if (kv.Key.ToString() == "MeshParts")
                        foreach (var part in (IEnumerable)v) DumpObj(part, "    ");
                    if (kv.Key.ToString() == "Dummies")
                        foreach (DictionaryEntry dm in (IDictionary)v) Console.WriteLine("    dummy " + dm.Key);
                    if (kv.Key.ToString() == "ModelInfo" || kv.Key.ToString() == "BoundingBox" || kv.Key.ToString() == "BoundingSphere") DumpObj(v, "    ");
                }
            }
            catch (Exception e) { Console.WriteLine("  FAILED " + e); }
        }
    }

    static void DumpObj(object o, string ind)
    {
        if (o == null) return;
        foreach (var f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            var v = f.GetValue(o);
            string s = v == null ? "null" : v is Array ? v.GetType().Name + "[" + ((Array)v).Length + "]" : v.ToString();
            Console.WriteLine(ind + f.Name + " = " + s);
            if (v != null && v.GetType().Name == "MyMaterialDescriptor") DumpObj(v, ind + "  ");
            if (v is IDictionary) foreach (DictionaryEntry kv in (IDictionary)v) Console.WriteLine(ind + "  " + kv.Key + " => " + kv.Value);
        }
    }

    static void Dump(Type t)
    {
        if (t == null) { Console.WriteLine("(type missing)"); return; }
        Console.WriteLine("### " + t.Assembly.GetName().Name + " :: " + t.FullName);
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        foreach (var c in t.GetConstructors(all)) Console.WriteLine("  ctor " + c);
        foreach (var f in t.GetFields(all)) Console.WriteLine("  field " + f.FieldType.Name + " " + f.Name + (f.IsLiteral ? " = " + f.GetRawConstantValue() : ""));
        foreach (var p in t.GetProperties(all)) Console.WriteLine("  prop " + p.PropertyType.Name + " " + p.Name);
        foreach (var m in t.GetMethods(all)) if (!m.IsSpecialName) Console.WriteLine("  method " + m);
    }
}
