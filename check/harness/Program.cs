// Starts the Space Engineers dedicated server with local mods (no workshop download). CI only.
using System; using System.IO; using System.Reflection; using HarmonyLib;
using Sandbox.Engine.Networking; using VRage.GameServices;
namespace DsHarness {
  public static class Program {
    [STAThread] public static int Main(string[] args) {
      const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
      var h = new Harmony("load.check");
      h.Patch(typeof(MyWorkshop).GetMethod("DownloadWorldModsBlockingInternal", BindingFlags.Public | BindingFlags.Static), prefix: new HarmonyMethod(typeof(Program).GetMethod(nameof(SkipDownload), S)));
      var b = typeof(MyWorkshop).Assembly.GetType("Sandbox.Engine.Multiplayer.MyDedicatedServerBase");
      var set = b == null ? null : AccessTools.PropertySetter(b, "Mods");
      if (set != null) h.Patch(set, prefix: new HarmonyMethod(typeof(Program).GetMethod(nameof(Skip), S)));
      Spawn.Hook(h);
      var main = Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SpaceEngineersDedicated.exe")).EntryPoint;
      object r = main.Invoke(null, main.GetParameters().Length == 0 ? null : new object[] { args });
      return r is int i ? i : 0;
    }
    static bool Skip() { return false; }
    static bool SkipDownload(ref MyWorkshop.ResultData __result) { __result = new MyWorkshop.ResultData(MyGameServiceCallResult.OK, false); return false; }
  }
}
