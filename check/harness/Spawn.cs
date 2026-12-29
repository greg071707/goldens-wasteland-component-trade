// CI only: SPAWN_PLANET=<planet type> places that planet in the running world and saves it.
using System; using HarmonyLib; using Sandbox.Game.World; using Sandbox.ModAPI; using VRage.Library.Utils; using VRage.Utils; using VRageMath;
namespace DsHarness {
  public static class Spawn {
    static int _t; static readonly string Name = Environment.GetEnvironmentVariable("SPAWN_PLANET");
    public static void Hook(Harmony h) {
      h.Patch(AccessTools.Method(typeof(MySession), "Update", new[] { typeof(MyTimeSpan) }), postfix: new HarmonyMethod(typeof(Spawn).GetMethod(nameof(Tick))));
    }
    public static void Tick() {
      if (MySession.Static == null || !MySession.Static.Ready) return;
      _t++;
      try {
        if (_t == 30) { int g = 0, n = 0; var kinds = new System.Collections.Generic.Dictionary<string, int>();
          foreach (var e in Sandbox.Game.Entities.MyEntities.GetEntities()) { var q = e as Sandbox.Game.Entities.MyCubeGrid; if (q == null) continue; g++; n += q.BlocksCount;
            foreach (var b in q.GetBlocks()) { var k = b.BlockDefinition.Id.ToString().Replace("MyObjectBuilder_", ""); int o; kinds.TryGetValue(k, out o); kinds[k] = o + 1; } }
          Log("KINDS " + string.Join(";", System.Linq.Enumerable.Select(System.Linq.Enumerable.OrderBy(kinds, x => x.Key), x => x.Key + "=" + x.Value)));
          Log("COUNT grids " + g + " blocks " + n); }
        if (string.IsNullOrEmpty(Name)) return;
        if (_t == 60) { var p = MyAPIGateway.Session.VoxelMaps.SpawnPlanet(Name, 20000f, 1, new Vector3D(500000, 0, 0)); Log("SPAWN " + Name + " " + (p != null)); }
        if (_t == 300) Log("SAVED " + MySession.Static.Save());
      } catch (Exception e) { Log("SPAWN FAILED " + e); _t = 100000; }
    }
    static void Log(string s) { MyLog.Default.WriteLineAndConsole("HARNESS " + s); }
  }
}
