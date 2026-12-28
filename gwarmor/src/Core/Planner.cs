// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace GwArmor.Core
{
    /// <summary>A block on the grid as the planner sees it.</summary>
    public struct GridBlock
    {
        public string Id;
        /// <summary>False for damaged or unfinished blocks: they are skipped (weld them first).</summary>
        public bool FullyBuilt;

        public GridBlock(string id, bool fullyBuilt) { Id = id; FullyBuilt = fullyBuilt; }
    }

    public class Plan
    {
        public string Tier;
        /// <summary>from id → (to id, count)</summary>
        public readonly Dictionary<string, KeyValuePair<string, int>> Swaps = new Dictionary<string, KeyValuePair<string, int>>();
        public int Converted;
        public int AlreadyThere;     // already in the target family
        public int NoShape;          // armor, but the target family has no block of that shape/size
        public int NotFullyBuilt;    // damaged or unfinished armor that would otherwise convert
        public readonly Dictionary<string, int> NoShapeById = new Dictionary<string, int>();
        /// <summary>Components the new blocks cost in full.</summary>
        public readonly Dictionary<string, long> NewCost = new Dictionary<string, long>();
        /// <summary>Components the old blocks are worth (before the refund percentage).</summary>
        public readonly Dictionary<string, long> OldValue = new Dictionary<string, long>();
        /// <summary>Positive = the base pays this many; negative = the base gets this many back.</summary>
        public readonly Dictionary<string, long> Net = new Dictionary<string, long>();

        public IEnumerable<KeyValuePair<string, long>> ToPay { get { return Net.Where(kv => kv.Value > 0).OrderBy(kv => kv.Key, StringComparer.Ordinal); } }
        public IEnumerable<KeyValuePair<string, long>> ToRefund { get { return Net.Where(kv => kv.Value < 0).Select(kv => new KeyValuePair<string, long>(kv.Key, -kv.Value)).OrderBy(kv => kv.Key, StringComparer.Ordinal); } }
    }

    public static class Planner
    {
        /// <param name="refundPercent">0–100: share of the old blocks' components given back (grinding gives 100).</param>
        public static Plan Build(Catalog catalog, IEnumerable<GridBlock> blocks, string tier, int refundPercent)
        {
            var plan = new Plan { Tier = tier };
            refundPercent = Math.Max(0, Math.Min(100, refundPercent));
            foreach (var b in blocks)
            {
                if (catalog.TierOf(b.Id) == null) continue;
                var to = catalog.Target(b.Id, tier);
                if (to == null)
                {
                    plan.NoShape++;
                    int n;
                    plan.NoShapeById.TryGetValue(b.Id, out n);
                    plan.NoShapeById[b.Id] = n + 1;
                    continue;
                }
                if (to == b.Id) { plan.AlreadyThere++; continue; }
                if (!b.FullyBuilt) { plan.NotFullyBuilt++; continue; }

                KeyValuePair<string, int> cur;
                plan.Swaps[b.Id] = plan.Swaps.TryGetValue(b.Id, out cur) ? new KeyValuePair<string, int>(to, cur.Value + 1) : new KeyValuePair<string, int>(to, 1);
                plan.Converted++;
            }

            foreach (var s in plan.Swaps)
            {
                AddAll(plan.NewCost, catalog.Info(s.Value.Key).Comps, s.Value.Value);
                AddAll(plan.OldValue, catalog.Info(s.Key).Comps, s.Value.Value);
            }
            foreach (var kv in plan.NewCost) plan.Net[kv.Key] = kv.Value;
            foreach (var kv in plan.OldValue)
            {
                long refund = kv.Value * refundPercent / 100; // rounds down, like grinding a partly built block
                long cur;
                plan.Net.TryGetValue(kv.Key, out cur);
                plan.Net[kv.Key] = cur - refund;
            }
            foreach (var k in plan.Net.Where(kv => kv.Value == 0).Select(kv => kv.Key).ToList()) plan.Net.Remove(k);
            return plan;
        }

        static void AddAll(Dictionary<string, long> into, Dictionary<string, int> comps, int times)
        {
            foreach (var c in comps)
            {
                long cur;
                into.TryGetValue(c.Key, out cur);
                into[c.Key] = cur + (long)c.Value * times;
            }
        }

        /// <summary>What's missing from the base for this plan (component → how many more are needed).</summary>
        public static Dictionary<string, long> Missing(Plan plan, IDictionary<string, long> available)
        {
            var missing = new Dictionary<string, long>();
            foreach (var kv in plan.ToPay)
            {
                long have;
                available.TryGetValue(kv.Key, out have);
                if (have < kv.Value) missing[kv.Key] = kv.Value - have;
            }
            return missing;
        }

        /// <summary>"1,234 Steel Plate, 40 Metal Grid" with friendly names where the caller has them.</summary>
        public static string List(IEnumerable<KeyValuePair<string, long>> items, Func<string, string> name = null)
        {
            var parts = items.Select(kv => kv.Value.ToString("N0") + " " + (name != null ? name(kv.Key) : Pretty(kv.Key))).ToList();
            return parts.Count == 0 ? "nothing" : string.Join(", ", parts);
        }

        /// <summary>SteelPlate → Steel Plate, GW_Concrete → Concrete.</summary>
        public static string Pretty(string subtype)
        {
            var s = subtype ?? "";
            if (s.StartsWith("GW_")) s = s.Substring(3);
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '_') { sb.Append(' '); continue; }
                if (i > 0 && char.IsUpper(c) && s[i - 1] != '_' && !char.IsUpper(s[i - 1])) sb.Append(' ');
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>The chat reply for a quote. Pure text so it can be tested.</summary>
        public static string Describe(Plan plan, string gridName, Dictionary<string, long> missing, Func<string, string> name = null)
        {
            var sb = new StringBuilder();
            var label = Tiers.Label(plan.Tier);
            if (plan.Converted == 0)
            {
                sb.Append("Nothing on '" + gridName + "' can change to " + label + ".");
                if (plan.AlreadyThere > 0) sb.Append(" " + plan.AlreadyThere.ToString("N0") + " blocks are already " + label + ".");
                if (plan.NotFullyBuilt > 0) sb.Append(" " + plan.NotFullyBuilt.ToString("N0") + " damaged or unfinished blocks need welding first.");
                if (plan.NoShape > 0) sb.Append(" " + plan.NoShape.ToString("N0") + " armor blocks have no " + label + " version.");
                return sb.ToString();
            }
            sb.Append("'" + gridName + "': " + plan.Converted.ToString("N0") + " blocks → " + label + ".");
            sb.Append("\nCost (taken from the base's cargo): " + List(plan.ToPay, name) + ".");
            var back = plan.ToRefund.ToList();
            if (back.Count > 0) sb.Append("\nGiven back into the base's cargo: " + List(back, name) + ".");
            if (plan.NotFullyBuilt > 0) sb.Append("\nSkipped " + plan.NotFullyBuilt.ToString("N0") + " damaged or unfinished blocks (weld them first).");
            if (plan.NoShape > 0) sb.Append("\nLeft as they are: " + plan.NoShape.ToString("N0") + " armor blocks with no " + label + " version.");
            if (plan.AlreadyThere > 0) sb.Append("\nAlready " + label + ": " + plan.AlreadyThere.ToString("N0") + ".");
            if (missing != null && missing.Count > 0)
                sb.Append("\nNOT ENOUGH in the base. Still needed: " + List(missing.OrderBy(kv => kv.Key, StringComparer.Ordinal), name) + ".");
            return sb.ToString();
        }
    }
}
