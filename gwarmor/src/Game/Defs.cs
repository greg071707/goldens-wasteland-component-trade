using System.Collections.Generic;
using System.Linq;
using GwArmor.Core;
using Sandbox.Definitions;
using VRage.Game;

namespace GwArmor.Game
{
    /// <summary>Turns the game's loaded block definitions (vanilla + mods + overrides) into the game-free catalog.</summary>
    public static class Defs
    {
        public static string Id(MyDefinitionId id)
        {
            var t = id.TypeId.ToString();
            if (t.StartsWith("MyObjectBuilder_")) t = t.Substring("MyObjectBuilder_".Length);
            return t + "/" + id.SubtypeName;
        }

        public static Catalog BuildCatalog()
        {
            var list = new List<BlockInfo>();
            foreach (var d in MyDefinitionManager.Static.GetAllDefinitions().OfType<MyCubeBlockDefinition>())
            {
                if (d == null || !d.Enabled) continue;
                var info = new BlockInfo
                {
                    Id = Id(d.Id),
                    Cube = d.CubeSize == MyCubeSize.Large ? "Large" : "Small",
                    SizeX = d.Size.X,
                    SizeY = d.Size.Y,
                    SizeZ = d.Size.Z,
                    Pair = d.BlockPairName ?? "",
                };
                if (d.Components != null)
                    foreach (var c in d.Components)
                    {
                        if (c == null || c.Definition == null) continue;
                        var sub = c.Definition.Id.SubtypeName;
                        int n;
                        info.Comps.TryGetValue(sub, out n);
                        info.Comps[sub] = n + c.Count;
                    }
                list.Add(info);
            }
            return new Catalog(list);
        }

        /// <summary>Friendly component name from its definition ("Steel Plate"), else a tidied subtype.</summary>
        public static string ComponentName(string subtype)
        {
            MyComponentDefinition def;
            var id = new MyDefinitionId(typeof(MyObjectBuilder_Component), subtype);
            if (MyDefinitionManager.Static.TryGetDefinition(id, out def) && def != null && !string.IsNullOrEmpty(def.DisplayNameText))
                return def.DisplayNameText;
            return Planner.Pretty(subtype);
        }
    }
}
