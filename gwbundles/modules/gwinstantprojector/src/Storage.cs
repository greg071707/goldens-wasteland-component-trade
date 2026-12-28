// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using Sandbox.Definitions;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using VRage;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.Groups;

namespace GwInstantProjector
{
    // The inventories a print may take components from: every block with an inventory on the projector's
    // construct that the projector's owner may use (own blocks, faction-shared blocks, unowned blocks).
    public class Storage
    {
        public readonly List<MyInventory> Inventories = new List<MyInventory>();

        public static Storage Collect(MyCubeGrid grid, long owner, long startedBy, bool includeDocked)
        {
            var s = new Storage();
            var grids = new List<MyCubeGrid>();
            var type = includeDocked ? GridLinkTypeEnum.Logical : GridLinkTypeEnum.Mechanical;
            var group = MyCubeGridGroups.Static.GetGroups(type).GetGroupNodes(grid);
            if (group != null) grids.AddRange(group); else grids.Add(grid);

            foreach (var g in grids)
            {
                if (g == null || g.Closed || g.MarkedForClose || g.IsPreview) continue;
                foreach (var fat in g.GetFatBlocks())
                {
                    if (fat == null || fat.Closed || !fat.HasInventory) continue;
                    // Both the projector owner and the player who started the print must be allowed to use it,
                    // so nobody can spend cargo they could not open themselves.
                    if (!MayUse(fat, owner) || (startedBy != 0 && startedBy != owner && !MayUse(fat, startedBy))) continue;
                    for (int i = 0; i < fat.InventoryCount; i++)
                    {
                        var inv = MyEntityExtensions.GetInventory(fat, i);
                        if (inv != null) s.Inventories.Add(inv);
                    }
                }
            }
            return s;
        }

        private static bool MayUse(MyCubeBlock block, long user)
        {
            if (block.IDModule == null || block.OwnerId == 0) return true;
            var rel = block.GetUserRelationToOwner(user);
            if (rel == MyRelationsBetweenPlayerAndBlock.Owner || rel == MyRelationsBetweenPlayerAndBlock.NoOwnership) return true;
            // FactionShare is also what "share with all" blocks report, so require a real shared faction.
            return rel == MyRelationsBetweenPlayerAndBlock.FactionShare && PrinterPlugin.SameFaction(block.OwnerId, user);
        }

        public int Count(MyDefinitionId id)
        {
            double total = 0;
            foreach (var inv in Inventories)
            {
                if (inv.Entity == null || ((MyEntity)inv.Entity).Closed) continue;
                total += (double)inv.GetItemAmount(id);
            }
            return (int)Math.Floor(total + 0.0001);
        }

        // Removes up to n items, returns how many were removed.
        public int Remove(MyDefinitionId id, int n)
        {
            int left = n;
            foreach (var inv in Inventories)
            {
                if (left <= 0) break;
                if (inv.Entity == null || ((MyEntity)inv.Entity).Closed) continue;
                var have = (int)Math.Floor((double)inv.GetItemAmount(id) + 0.0001);
                if (have <= 0) continue;
                var take = Math.Min(have, left);
                inv.RemoveItemsOfType((MyFixedPoint)take, id);
                left -= take;
            }
            return n - left;
        }

        // Full component list of a block definition.
        public static Dictionary<MyDefinitionId, int> Needs(MyCubeBlockDefinition def)
        {
            var d = new Dictionary<MyDefinitionId, int>();
            if (def?.Components == null) return d;
            foreach (var c in def.Components)
            {
                int n;
                d.TryGetValue(c.Definition.Id, out n);
                d[c.Definition.Id] = n + c.Count;
            }
            return d;
        }

        // Adds what is not in storage to 'missing'. Returns true if everything is there.
        public bool Has(Dictionary<MyDefinitionId, int> needs, Dictionary<MyDefinitionId, int> missing)
        {
            bool ok = true;
            foreach (var kv in needs)
            {
                if (kv.Value <= 0) continue;
                var have = Count(kv.Key);
                if (have >= kv.Value) continue;
                ok = false;
                if (missing != null)
                {
                    int m;
                    missing.TryGetValue(kv.Key, out m);
                    missing[kv.Key] = m + (kv.Value - have);
                }
            }
            return ok;
        }
    }
}
