using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NLog;
using Sandbox.Game.World;
using Torch.Managers.PatchManager;

namespace GwHacking
{
    // Stops the server from loading the Hacking Computer mod's own script, so the mod's hacking and this
    // plugin's hacking never both run. The mod's blocks and models still load. PC players' copies of the
    // script still run on their own PCs, only for the block lights and info text, and this plugin feeds them.
    [GwBundles.Core.GwPatchShim]
    public static class SkipModScriptPatch
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static bool Patched;
        public static int Skipped;

        public static void Patch(PatchContext ctx)
        {
            var m = typeof(MyScriptManager).GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .FirstOrDefault(x => x.Name == "LoadScripts" && x.GetParameters().Any(q => q.ParameterType.Name == "MyModContext"));
            if (m == null) { Log.Error("GwHacking: MyScriptManager.LoadScripts(…, MyModContext) not found. Hacking stays OFF so the mod and the plugin never both run."); return; }
            var p = m.GetParameters().First(x => x.ParameterType.Name == "MyModContext");
            var prefix = typeof(SkipModScriptPatch).GetMethod("Prefix_" + p.Name, BindingFlags.Static | BindingFlags.NonPublic);
            if (prefix == null) { Log.Error("GwHacking: LoadScripts parameter is called '" + p.Name + "', no matching prefix. Hacking stays OFF."); return; }
            ctx.GetPattern(m).Prefixes.Add(prefix);
            Patched = true;
        }

        private static bool Prefix_mod(object mod) { return Allow(mod); }
        private static bool Prefix_modContext(object modContext) { return Allow(modContext); }
        private static bool Prefix_context(object context) { return Allow(context); }

        private static bool Allow(object mod)
        {
            try
            {
                var plugin = HackingPlugin.Instance;
                if (mod == null || plugin == null || !plugin.Config.Enabled) return true;
                var id = plugin.Config.HackingModId;
                if (string.IsNullOrEmpty(id)) return true;
                if (!Mentions(mod, id)) return true;
                Skipped++;
                Log.Info("GwHacking: not loading the Hacking Computer mod's script (mod " + id + ") on the server. GwHacking does the hacking.");
                return false;
            }
            catch (Exception e) { Log.Warn(e, "GwHacking: mod check failed, loading the script as normal."); return true; }
        }

        // True if the mod context's id, path or mod item names the given mod id.
        private static bool Mentions(object mod, string id)
        {
            foreach (var name in new[] { "ModId", "ModPath", "ModName", "ModScriptPath" })
            {
                var v = Get(mod, name) as string;
                if (v != null && (v == id || v.Contains(id))) return true;
            }
            var item = Get(mod, "ModItem");
            if (item != null)
            {
                var pid = Get(item, "PublishedFileId");
                if (pid != null && pid.ToString() == id) return true;
            }
            return false;
        }

        private static object Get(object o, string name)
        {
            var t = o.GetType();
            var pr = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (pr != null && pr.GetIndexParameters().Length == 0) return pr.GetValue(o);
            var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return f != null ? f.GetValue(o) : null;
        }

        // After the world loaded: is the mod's HackingBlock script loaded anyway?
        public static bool ModScriptLoaded()
        {
            try
            {
                var sm = MyScriptManager.Static;
                if (sm == null) return false;
                var f = typeof(MyScriptManager).GetField("Scripts", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                var dict = f != null ? f.GetValue(sm) as IDictionary : null;
                if (dict == null) return false;
                foreach (var a in dict.Values)
                {
                    var asm = a as Assembly;
                    if (asm != null && asm.GetType("Kage.HackingComputer.HackingBlock", false) != null) return true;
                }
            }
            catch (Exception e) { Log.Warn(e, "GwHacking: could not check loaded mod scripts."); }
            return false;
        }
    }
}
