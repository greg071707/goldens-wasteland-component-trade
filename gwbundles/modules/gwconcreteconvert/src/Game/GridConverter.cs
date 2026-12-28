// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using GwConcreteConvert.Core;
using NLog;
using Sandbox.Definitions;
using VRage.Game;
using VRage.Game.ObjectBuilders.ComponentSystem;
using VRage.ObjectBuilders;

namespace GwConcreteConvert.Game
{
    // Rewrites old AQD concrete IDs to Golden's Building Blocks IDs inside grid object builders, before the game
    // reads them. A block whose definition is missing is thrown away by the game, so this has to happen first.
    public static class GridConverter
    {
        static readonly Logger Log = LogManager.GetLogger("GwConcreteConvert");

        public static long TotalBlocks, TotalComponents, TotalGrids;
        static readonly ConcurrentDictionary<string, int> Unknown = new ConcurrentDictionary<string, int>();

        public class Result
        {
            public int Blocks, Components;
            public bool Any { get { return Blocks + Components > 0; } }
        }

        public static Result ConvertAll(IEnumerable<MyObjectBuilder_CubeGrid> grids, string why)
        {
            var r = new Result();
            if (grids == null) return r;
            foreach (var g in grids) Convert(g, r, why);
            return r;
        }

        public static Result Convert(MyObjectBuilder_CubeGrid grid, string why)
        {
            var r = new Result();
            Convert(grid, r, why);
            return r;
        }

        static void Convert(MyObjectBuilder_CubeGrid grid, Result total, string why)
        {
            if (grid == null || grid.CubeBlocks == null) return;
            var r = new Result();
            Walk(grid, r, 0);
            if (!r.Any) return;
            total.Blocks += r.Blocks; total.Components += r.Components;
            Interlocked.Add(ref TotalBlocks, r.Blocks);
            Interlocked.Add(ref TotalComponents, r.Components);
            Interlocked.Increment(ref TotalGrids);
            if (ConvertPlugin.Instance == null || ConvertPlugin.Instance.Config.LogEachGrid)
                Log.Info("Converted old concrete (" + why + "): grid '" + (grid.DisplayName ?? "?") + "' " + r.Blocks + " blocks, " + r.Components + " components.");
        }

        static void Walk(MyObjectBuilder_CubeGrid grid, Result r, int depth)
        {
            if (grid == null || grid.CubeBlocks == null || depth > 3) return;
            foreach (var b in grid.CubeBlocks)
            {
                if (b == null) continue;
                var to = MapBlock(b);
                if (to != null) { b.SubtypeName = to; r.Blocks++; }

                // Unfinished blocks keep their welded-in components here.
                var sp = b.ConstructionStockpile;
                if (sp != null && sp.Items != null)
                    foreach (var it in sp.Items)
                        if (it != null && Fix(it.PhysicalContent)) r.Components++;

                // Cargo, if the grid was pasted with its inventory.
                var cc = b.ComponentContainer;
                if (cc != null && cc.Components != null)
                    foreach (var c in cc.Components)
                    {
                        var inv = c == null ? null : c.Component as MyObjectBuilder_Inventory;
                        if (inv == null || inv.Items == null) continue;
                        foreach (var it in inv.Items)
                            if (it != null && Fix(it.PhysicalContent)) r.Components++;
                    }

                // A projector inside the grid carries its own blueprint.
                var pr = b as MyObjectBuilder_ProjectorBase;
                if (pr != null)
                {
                    if (pr.ProjectedGrid != null) Walk(pr.ProjectedGrid, r, depth + 1);
                    if (pr.ProjectedGrids != null) foreach (var pg in pr.ProjectedGrids) Walk(pg, r, depth + 1);
                }
            }
        }

        // New subtype for an old block, or null. Only maps to a block the server actually has.
        static string MapBlock(MyObjectBuilder_CubeBlock b)
        {
            var old = b.SubtypeName;
            if (!OldConcrete.IsOld(old)) return null;
            var to = OldConcrete.Map(old);
            if (to != null)
            {
                MyCubeBlockDefinition def;
                var id = new MyDefinitionId(b.TypeId, to);
                if (MyDefinitionManager.Static == null || MyDefinitionManager.Static.TryGetCubeBlockDefinition(id, out def)) return to;
            }
            NoteUnknown(b.TypeId + "/" + old);
            return null;
        }

        static bool Fix(MyObjectBuilder_PhysicalObject item)
        {
            if (item == null || !OldConcrete.IsOld(item.SubtypeName)) return false;
            var to = OldConcrete.Map(item.SubtypeName);
            if (to == null) { NoteUnknown(item.TypeId + "/" + item.SubtypeName); return false; }
            item.SubtypeName = to;
            return true;
        }

        static void NoteUnknown(string id)
        {
            if (Unknown.TryAdd(id, 1))
                Log.Warn("Old ID with no match in Golden's Building Blocks, left as it is (the game will drop it): " + id);
            else Unknown.AddOrUpdate(id, 1, (k, v) => v + 1);
        }

        public static string UnknownSummary()
        {
            if (Unknown.IsEmpty) return "none";
            var parts = new List<string>();
            foreach (var kv in Unknown) parts.Add(kv.Key + " x" + kv.Value);
            return string.Join(", ", parts);
        }
    }
}
