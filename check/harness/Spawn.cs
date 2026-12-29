// CI only: SPAWN_PLANET=<planet type> places that planet in the running world and saves it.
using System; using HarmonyLib; using Sandbox.Game.World; using Sandbox.ModAPI; using VRage.Library.Utils; using VRage.Utils; using VRageMath;
namespace DsHarness {
  public static class Spawn {
    static int _t; static readonly string Name = Environment.GetEnvironmentVariable("SPAWN_PLANET");
    public static void Hook(Harmony h) {
      if (string.IsNullOrEmpty(Name)) return;
      h.Patch(AccessTools.Method(typeof(MySession), "Update", new[] { typeof(MyTimeSpan) }), postfix: new HarmonyMethod(typeof(Spawn).GetMethod(nameof(Tick))));
    }
    public static void Tick() {
      if (MySession.Static == null || !MySession.Static.Ready) return;
      _t++;
      try {
        if (_t == 60) { var p = MyAPIGateway.Session.VoxelMaps.SpawnPlanet(Name, 20000f, 1, new Vector3D(500000, 0, 0)); Log("SPAWN " + Name + " " + (p != null)); }
        if (_t == 300) Log("SAVED " + MySession.Static.Save());
      } catch (Exception e) { Log("SPAWN FAILED " + e); _t = 100000; }
    }
    static void Log(string s) { MyLog.Default.WriteLineAndConsole("HARNESS " + s); }
  }
}
