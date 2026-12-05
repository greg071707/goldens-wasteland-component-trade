using System;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MultigridProjector.Utilities;

// Usage: GwMgpVerify <pluginDir> <seBinDir> <torchDir> [--patch]
// Exit 0 = the plugin's safety check passes against these game DLLs.
internal static class Program
{
    private sealed class ConsoleLogger : IPluginLogger
    {
        public void Info(string msg) => Console.WriteLine("INFO  " + msg);
        public void Debug(string msg) => Console.WriteLine("DEBUG " + msg);
        public void Warn(string msg) => Console.WriteLine("WARN  " + msg);
        public void Error(string msg) => Console.WriteLine("ERROR " + msg);
    }

    private static string[] searchDirs;

    private static int Main(string[] args)
    {
        if (args.Length < 3)
        {
            Console.WriteLine("Usage: GwMgpVerify <pluginDir> <seBinDir> <torchDir> [--patch]");
            return 2;
        }

        searchDirs = args.Take(3).Select(Path.GetFullPath).ToArray();
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        return Run(args);
    }

    // Separate method so the plugin assembly is only needed after the resolver is registered.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static int Run(string[] args)
    {
        PluginLog.Logger = new ConsoleLogger();
        PluginLog.Prefix = "";

        var plugin = Assembly.LoadFrom(Path.Combine(searchDirs[0], "GwMultigridProjector.dll"));
        Console.WriteLine("Plugin: " + plugin.FullName);
        var game = Assembly.LoadFrom(Path.Combine(searchDirs[1], "Sandbox.Game.dll"));
        Console.WriteLine("Game:   " + game.FullName + " " + FileVersion(Path.Combine(searchDirs[1], "Sandbox.Game.dll")));

        var failed = false;
        failed |= !RunCheck(plugin, "MultigridProjector.Utilities.EnsureOriginal");
        failed |= !RunCheck(plugin, "MultigridProjectorServer.EnsureOriginalTorch");

        if (args.Contains("--patch"))
        {
            try
            {
                var harmony = new Harmony("gw.ci.multigridprojector.dryrun");
                harmony.PatchAll(plugin);
                var patched = harmony.GetPatchedMethods().ToList();
                Console.WriteLine($"Harmony dry run: {patched.Count} game methods patched without error");
                foreach (var m in patched.OrderBy(m => m.DeclaringType?.FullName + "." + m.Name))
                    Console.WriteLine("  " + m.DeclaringType?.FullName + "." + m.Name);
                harmony.UnpatchAll("gw.ci.multigridprojector.dryrun");
            }
            catch (Exception e)
            {
                Console.WriteLine("Harmony dry run FAILED: " + e);
                failed = true;
            }
        }

        Console.WriteLine(failed ? "RESULT: FAIL" : "RESULT: OK");
        return failed ? 1 : 0;
    }

    private static bool RunCheck(Assembly plugin, string typeName)
    {
        var type = plugin.GetType(typeName, true);
        var verify = type.GetMethod("VerifyAssembly", BindingFlags.NonPublic | BindingFlags.Static);
        if (verify == null)
        {
            Console.WriteLine($"{typeName}: VerifyAssembly not found");
            return false;
        }

        try
        {
            verify.Invoke(null, new object[] { plugin });
            Console.WriteLine($"{typeName}: all patched game methods match");
            return true;
        }
        catch (TargetInvocationException e)
        {
            Console.WriteLine($"{typeName}: {e.InnerException?.Message ?? e.Message}");
            return false;
        }
    }

    private static string FileVersion(string path)
    {
        try { return System.Diagnostics.FileVersionInfo.GetVersionInfo(path).FileVersion; }
        catch { return "?"; }
    }

    private static Assembly Resolve(object sender, ResolveEventArgs e)
    {
        var name = new AssemblyName(e.Name).Name;
        foreach (var dir in searchDirs)
        {
            foreach (var ext in new[] { ".dll", ".exe" })
            {
                var path = Path.Combine(dir, name + ext);
                if (File.Exists(path))
                    return Assembly.LoadFrom(path);
            }
        }
        return null;
    }
}
