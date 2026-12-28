// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;

namespace GwArmor.Core
{
    /// <summary>One block definition, as the game (or a test fixture) describes it.</summary>
    public class BlockInfo
    {
        /// <summary>"CubeBlock/LargeBlockArmorBlock" (type without MyObjectBuilder_, then subtype).</summary>
        public string Id;
        /// <summary>"Large" or "Small".</summary>
        public string Cube;
        public int SizeX, SizeY, SizeZ;
        /// <summary>The game's BlockPairName (may be empty).</summary>
        public string Pair;
        /// <summary>Full build cost: component subtype → count.</summary>
        public Dictionary<string, int> Comps = new Dictionary<string, int>();

        public string Type { get { int i = Id.IndexOf('/'); return i < 0 ? "" : Id.Substring(0, i); } }
        public string Sub { get { int i = Id.IndexOf('/'); return i < 0 ? Id : Id.Substring(i + 1); } }
        public string SizeKey { get { return SizeX + "x" + SizeY + "x" + SizeZ; } }
    }

    /// <summary>The armor families a block can be converted between.</summary>
    public static class Tiers
    {
        public const string Light = "light";
        public const string Heavy = "heavy";
        public const string CondensedHeavy = "condensedheavy";   // Golden's Condensed heavy armor (GW_CondensedArmor_, GW_BR_HeavyArmor_)
        public const string Concrete = "concrete";
        public const string Reinforced = "reinforced";
        public const string CondensedConcrete = "condensedconcrete";

        public static readonly string[] All = { Light, Heavy, CondensedHeavy, Concrete, Reinforced, CondensedConcrete };

        public static string Label(string tier)
        {
            switch (tier)
            {
                case Light: return "Light armor";
                case Heavy: return "Heavy armor";
                case CondensedHeavy: return "Condensed heavy armor";
                case Concrete: return "Concrete";
                case Reinforced: return "Reinforced concrete";
                case CondensedConcrete: return "Condensed reinforced concrete";
                default: return tier;
            }
        }

        /// <summary>Accepts the names above plus a few short forms players are likely to type. Null if unknown.</summary>
        public static string Parse(string text)
        {
            var t = (text ?? "").Trim().ToLowerInvariant().Replace("-", "").Replace("_", "").Replace(" ", "");
            switch (t)
            {
                case "light": case "lightarmor": case "l": return Light;
                case "heavy": case "heavyarmor": case "h": return Heavy;
                case "condensedheavy": case "condensedarmor": case "heavyplus": case "heavy+": case "ch": return CondensedHeavy;
                case "concrete": case "c": return Concrete;
                case "reinforced": case "reinforcedconcrete": case "rc": return Reinforced;
                case "condensedconcrete": case "condensedreinforced": case "condensedreinforcedconcrete": case "condensed": case "crc": return CondensedConcrete;
                default: return null;
            }
        }
    }

    /// <summary>
    /// Works out, for every armor-like block, which family (tier) it belongs to and which "shape" it is,
    /// so a block can be swapped for the same shape in another family. Two blocks only pair up when they
    /// have the same block type, grid size and cell size, so the swap never changes the grid's layout.
    ///
    /// The naming rules match the Blueprint Optimizer site (goldens-blueprint-optimizer, passes/armor.mjs,
    /// concrete.mjs, brass.mjs) so the plugin and the site agree.
    /// </summary>
    public class Catalog
    {
        // vanilla basic shapes that the GW_LG_ concrete blocks copy (large grid only)
        static readonly Dictionary<string, string> ConcreteShapeToLight = new Dictionary<string, string>
        {
            { "Block", "LargeBlockArmorBlock" },
            { "Slope", "LargeBlockArmorSlope" },
            { "Corner", "LargeBlockArmorCorner" },
            { "Corner_Inv", "LargeBlockArmorCornerInv" },
            { "Half_Block", "LargeHalfArmorBlock" },
            { "Half_Block_Slope", "LargeHalfSlopeArmorBlock" },
        };

        // longest prefixes first so "Condensed_ReinforcedConcrete_" wins over shorter ones
        static readonly KeyValuePair<string, string>[] LgPrefixes =
        {
            new KeyValuePair<string, string>("GW_LG_Condensed_ReinforcedConcrete_", Tiers.CondensedConcrete),
            new KeyValuePair<string, string>("GW_LG_ReinforcedConcrete_", Tiers.Reinforced),
            new KeyValuePair<string, string>("GW_LG_Concrete_", Tiers.Concrete),
        };

        static readonly KeyValuePair<string, string>[] BrPrefixes =
        {
            new KeyValuePair<string, string>("GW_BR_HeavyArmor_", Tiers.CondensedHeavy),
            new KeyValuePair<string, string>("GW_BR_Heavy_", Tiers.Heavy),
            new KeyValuePair<string, string>("GW_BR_Light_", Tiers.Light),
            new KeyValuePair<string, string>("GW_BR_Concrete_", Tiers.Concrete),
            new KeyValuePair<string, string>("GW_BR_Reinforced_", Tiers.Reinforced),
            new KeyValuePair<string, string>("GW_BR_Condensed_", Tiers.CondensedConcrete),
        };

        const string CondensedArmorPrefix = "GW_CondensedArmor_";

        readonly Dictionary<string, BlockInfo> m_blocks = new Dictionary<string, BlockInfo>();
        // block id → (tier, shape key)
        readonly Dictionary<string, KeyValuePair<string, string>> m_class = new Dictionary<string, KeyValuePair<string, string>>();
        // shape key + "|" + tier → block id
        readonly Dictionary<string, string> m_byShape = new Dictionary<string, string>();

        /// <summary>Notes about blocks that looked like armor but could not be placed (for the log).</summary>
        public readonly List<string> Warnings = new List<string>();

        public int Count { get { return m_class.Count; } }
        public IEnumerable<string> ArmorIds { get { return m_class.Keys; } }

        public Catalog(IEnumerable<BlockInfo> blocks)
        {
            foreach (var b in blocks)
                if (b != null && !string.IsNullOrEmpty(b.Id) && !m_blocks.ContainsKey(b.Id)) m_blocks[b.Id] = b;

            var lightOfHeavy = VanillaPairs();

            // 1) vanilla light / heavy, keyed by the light block's id
            foreach (var kv in lightOfHeavy)
            {
                Add(kv.Value, Tiers.Light, "V:" + kv.Value);
                Add(kv.Key, Tiers.Heavy, "V:" + kv.Value);
            }

            // 2) Golden's condensed heavy armor: GW_CondensedArmor_<vanilla heavy subtype>
            foreach (var b in m_blocks.Values)
            {
                if (!b.Sub.StartsWith(CondensedArmorPrefix)) continue;
                var heavyId = b.Type + "/" + b.Sub.Substring(CondensedArmorPrefix.Length);
                string light;
                if (lightOfHeavy.TryGetValue(heavyId, out light)) Add(b.Id, Tiers.CondensedHeavy, "V:" + light);
                else Warnings.Add(b.Id + ": no vanilla light/heavy pair for " + heavyId);
            }

            // 3) Golden's basic concrete shapes: GW_LG_<variant>_<shape> copy a vanilla large shape
            foreach (var b in m_blocks.Values)
            {
                foreach (var p in LgPrefixes)
                {
                    if (!b.Sub.StartsWith(p.Key)) continue;
                    string lightSub;
                    if (ConcreteShapeToLight.TryGetValue(b.Sub.Substring(p.Key.Length), out lightSub)) Add(b.Id, p.Value, "V:" + b.Type + "/" + lightSub);
                    else Warnings.Add(b.Id + ": unknown concrete shape");
                    break;
                }
            }

            // 4) BRASS shapes: GW_BR_<family>_<shape>, same shape name across families
            foreach (var b in m_blocks.Values)
            {
                foreach (var p in BrPrefixes)
                {
                    if (!b.Sub.StartsWith(p.Key)) continue;
                    Add(b.Id, p.Value, "BR:" + b.Type + "/" + b.Sub.Substring(p.Key.Length));
                    break;
                }
            }
        }

        void Add(string id, string tier, string shape)
        {
            if (!m_blocks.ContainsKey(id) || m_class.ContainsKey(id)) return;
            var key = shape + "|" + tier;
            string existing;
            if (m_byShape.TryGetValue(key, out existing))
            {
                Warnings.Add(id + ": same shape and family as " + existing + ", ignored");
                return;
            }
            m_class[id] = new KeyValuePair<string, string>(tier, shape);
            m_byShape[key] = id;
        }

        /// <summary>heavy id → light id, found by the game's naming patterns and BlockPairName (as the optimizer site does).</summary>
        Dictionary<string, string> VanillaPairs()
        {
            var lightOfHeavy = new Dictionary<string, string>();
            var heavyOfLight = new Dictionary<string, string>();
            Action<string, string> add = (l, h) =>
            {
                if (l == h || !m_blocks.ContainsKey(l) || !m_blocks.ContainsKey(h)) return;
                if (heavyOfLight.ContainsKey(l) || lightOfHeavy.ContainsKey(h)) return;
                if (!SameFootprint(m_blocks[l], m_blocks[h])) return;
                heavyOfLight[l] = h;
                lightOfHeavy[h] = l;
            };

            var vanilla = m_blocks.Values.Where(b => !b.Sub.StartsWith("GW_")).OrderBy(b => b.Id, StringComparer.Ordinal).ToList();
            foreach (var b in vanilla)
            {
                var sub = b.Sub;
                if (sub.IndexOf("Armor", StringComparison.Ordinal) < 0 || sub.IndexOf("Heavy", StringComparison.Ordinal) >= 0) continue;
                var tries = new[]
                {
                    System.Text.RegularExpressions.Regex.Replace(sub, "^(Large|Small)Block(Armor)", "$1HeavyBlock$2"),
                    System.Text.RegularExpressions.Regex.Replace(sub, "^(Large|Small)(?=\\w*Armor)", "$1Heavy"),
                    System.Text.RegularExpressions.Regex.Replace(sub, "Light(?=$|[A-Z])", "Heavy"),
                };
                foreach (var t in tries)
                {
                    if (t != sub && m_blocks.ContainsKey(b.Type + "/" + t)) { add(b.Id, b.Type + "/" + t); break; }
                }
            }

            // BlockPairName: LightX ↔ HeavyX on the same grid size (word order can differ)
            Func<string, string> words = s =>
            {
                var rest = System.Text.RegularExpressions.Regex.Replace(s, "^(Light|Heavy)", "");
                var parts = System.Text.RegularExpressions.Regex.Split(rest, "(?=[A-Z0-9])").Where(x => x.Length > 0).OrderBy(x => x, StringComparer.Ordinal);
                return string.Join(" ", parts);
            };
            var heavyByPair = new Dictionary<string, string>();
            foreach (var b in vanilla)
                if (!string.IsNullOrEmpty(b.Pair) && b.Pair.StartsWith("Heavy")) heavyByPair[b.Cube + "|" + words(b.Pair)] = b.Id;
            foreach (var b in vanilla)
            {
                if (heavyOfLight.ContainsKey(b.Id) || string.IsNullOrEmpty(b.Pair) || !b.Pair.StartsWith("Light")) continue;
                string h;
                if (heavyByPair.TryGetValue(b.Cube + "|" + words(b.Pair), out h)) add(b.Id, h);
            }
            return lightOfHeavy;
        }

        static bool SameFootprint(BlockInfo a, BlockInfo b)
        {
            return a.Type == b.Type && a.Cube == b.Cube && a.SizeKey == b.SizeKey;
        }

        public BlockInfo Info(string id)
        {
            BlockInfo b;
            return id != null && m_blocks.TryGetValue(id, out b) ? b : null;
        }

        /// <summary>The block's family, or null if it isn't a convertible armor block.</summary>
        public string TierOf(string id)
        {
            KeyValuePair<string, string> c;
            return id != null && m_class.TryGetValue(id, out c) ? c.Key : null;
        }

        /// <summary>The same shape in the target family, or null if that family has no such shape.
        /// Returns the block itself when it is already in that family.</summary>
        public string Target(string id, string tier)
        {
            KeyValuePair<string, string> c;
            if (id == null || !m_class.TryGetValue(id, out c)) return null;
            if (c.Key == tier) return id;
            string to;
            if (!m_byShape.TryGetValue(c.Value + "|" + tier, out to)) return null;
            return SameFootprint(m_blocks[id], m_blocks[to]) ? to : null;
        }
    }
}
