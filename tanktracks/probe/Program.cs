using System;
using System.IO;
using System.Linq;
using System.Reflection;

// Lists game DLL types related to model import/export and Havok shape serialization.
class Program
{
    static void Main(string[] args)
    {
        var dir = args[0];
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            var p = Path.Combine(dir, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(p) ? Assembly.LoadFrom(p) : null;
        };
        foreach (var f in Directory.GetFiles(dir, "*.dll"))
        {
            Assembly a;
            try { a = Assembly.LoadFrom(f); } catch { continue; }
            Type[] types;
            try { types = a.GetTypes(); } catch (ReflectionTypeLoadException ex) { types = ex.Types.Where(t => t != null).ToArray(); }
            foreach (var t in types)
            {
                var n = t.FullName ?? "";
                if (n.Contains("ModelExporter") || n.Contains("ModelImporter") || n.Contains("HkSerializ") || n.Contains("MwmBuilder") || n.EndsWith("MyModelDummy") || n.Contains("HkShapeBuffer") || n.Contains("HkdBreakableShape") && n.Contains("Serial"))
                {
                    Console.WriteLine(Path.GetFileName(f) + " :: " + n);
                    if (n.Contains("Exporter") || n.Contains("HkSerializ"))
                        foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                            Console.WriteLine("    " + m);
                }
            }
        }
        foreach (var f in Directory.GetFiles(dir, "*.dll").Select(Path.GetFileName).Where(x => x.StartsWith("VRage") || x.StartsWith("Havok"))) Console.WriteLine("DLL " + f);
    }
}
