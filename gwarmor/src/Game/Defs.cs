// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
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

        /// <summary>Subtypes of every loaded skin (asset modifier definitions), vanilla and modded.</summary>
        public static List<string> SkinNames()
        {
            var names = new List<string>();
            foreach (var d in MyDefinitionManager.Static.GetAllDefinitions())
                if (d != null && d.Id.TypeId.ToString() == "MyObjectBuilder_AssetModifierDefinition") names.Add(d.Id.SubtypeName);
            if (names.Count == 0)
            {
                // some game versions keep skins out of GetAllDefinitions; ask the dedicated list by name
                try
                {
                    var m = MyDefinitionManager.Static.GetType().GetMethod("GetAssetModifierDefinitions", System.Type.EmptyTypes);
                    var list = m != null ? m.Invoke(MyDefinitionManager.Static, null) as System.Collections.IEnumerable : null;
                    if (list != null)
                        foreach (var o in list)
                        {
                            var d = o as MyDefinitionBase;
                            if (d != null) names.Add(d.Id.SubtypeName);
                        }
                }
                catch (System.Exception) { }
            }
            names.Sort(System.StringComparer.OrdinalIgnoreCase);
            return names.Distinct().ToList();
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
