// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NLog;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using VRage.Game.Entity;
using VRage.ModAPI;
using VRage.Voxels;
using VRageMath;

namespace GwVoxelRefill
{
    // Does the voxel work. Everything here runs on the game thread.
    //
    // How it works:
    // - It listens to each planet's "voxels changed" event. Drills, explosions and anything else that
    //   digs mark the 16 m cube (cell) they touched.
    // - Refill (every startup): each marked cell is put back to the planet's original shape. Voxels that
    //   were dug out and were ore in the original planet are filled with plain stone instead, so the hole
    //   is gone but the ore is not back yet.
    // - Ore reset (reset day): every cell dug since the last reset is put back exactly as the planet
    //   generated it, ore included.
    // - Cells close to a grid or a character are skipped and kept for later.
    public class VoxelWorker
    {
        public const int Cell = 16;
        private const int Bits = 21;
        private const long Mask = (1L << Bits) - 1;

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private readonly RefillPlugin _p;
        // voxel map -> how to unhook it
        private readonly Dictionary<MyVoxelBase, Action> _hooks = new Dictionary<MyVoxelBase, Action>();
        private bool _busy;
        private bool[] _isOre;

        public VoxelWorker(RefillPlugin p) { _p = p; }

        // ---------- caves made by GwCaves ----------
        // GwCaves writes Instance/GwCaves.cells.json: the 16 m cells its caves touch, per voxel map.
        // Reverting those cells to the original planet would fill the caves in, so they are never
        // recorded as holes and never refilled or ore-reset.
        private class CaveCellsFile { public Dictionary<string, List<long>> Maps = new Dictionary<string, List<long>>(); }
        private Dictionary<string, HashSet<long>> _caveCells = new Dictionary<string, HashSet<long>>();
        private DateTime _caveFileTime = DateTime.MinValue;
        private DateTime _caveNextCheck = DateTime.MinValue;

        private string CaveFilePath { get { return Path.Combine(_p.StoragePath, "GwCaves.cells.json"); } }

        // Re-reads the cave file when it changed. Cheap: looks at the file time at most every 2 s unless forced.
        public void RefreshCaves(bool force)
        {
            var now = DateTime.UtcNow;
            if (!force && now < _caveNextCheck) return;
            _caveNextCheck = now.AddSeconds(2);
            try
            {
                var path = CaveFilePath;
                if (!File.Exists(path)) { _caveCells.Clear(); _caveFileTime = DateTime.MinValue; return; }
                var t = File.GetLastWriteTimeUtc(path);
                if (t == _caveFileTime) return;
                var f = JsonConvert.DeserializeObject<CaveCellsFile>(File.ReadAllText(path));
                var d = new Dictionary<string, HashSet<long>>();
                if (f != null && f.Maps != null)
                    foreach (var kv in f.Maps) d[kv.Key] = new HashSet<long>(kv.Value ?? new List<long>());
                _caveCells = d;
                _caveFileTime = t;
                Log.Info("GwVoxelRefill: leaving " + d.Values.Sum(x => x.Count) + " cave cell(s) from GwCaves alone.");
            }
            catch (Exception e) { Log.Warn(e, "GwVoxelRefill could not read the GwCaves cave list."); }
        }

        private HashSet<long> CavesFor(MyVoxelBase map)
        {
            HashSet<long> s;
            return _caveCells.TryGetValue(MapId(map), out s) ? s : null;
        }

        // Drops any recorded holes that are inside caves. Returns how many were dropped.
        private int ForgetCaveCells(MyVoxelBase map, MapState state)
        {
            var caves = CavesFor(map);
            if (caves == null || caves.Count == 0) return 0;
            int n = 0;
            foreach (var k in state.Holes.Keys.Where(caves.Contains).ToList()) { state.Holes.Remove(k); n++; }
            n += state.OreCells.RemoveWhere(caves.Contains);
            return n;
        }

        public static long Key(int x, int y, int z)
        {
            return ((long)x & Mask) | (((long)y & Mask) << Bits) | (((long)z & Mask) << (2 * Bits));
        }

        public static Vector3I Unkey(long k)
        {
            return new Vector3I((int)(k & Mask), (int)((k >> Bits) & Mask), (int)((k >> (2 * Bits)) & Mask));
        }

        private static string MapId(MyVoxelBase map)
        {
            return string.IsNullOrEmpty(map.StorageName) ? "entity-" + map.EntityId : map.StorageName;
        }

        private MapState StateFor(MyVoxelBase map)
        {
            var id = MapId(map);
            MapState s;
            if (!_p.Saved.Maps.TryGetValue(id, out s)) { s = new MapState(); _p.Saved.Maps[id] = s; }
            return s;
        }

        // ---------- tracking digs ----------

        public void AttachAll()
        {
            foreach (var map in RefillPlugin.VoxelMaps(_p.Config.IncludeAsteroids)) Attach(map);
            MyEntities.OnEntityAdd -= OnEntityAdd;
            MyEntities.OnEntityAdd += OnEntityAdd;
            Log.Info("GwVoxelRefill watching " + _hooks.Count + " voxel map(s).");
        }

        private void OnEntityAdd(MyEntity e)
        {
            var v = e as MyVoxelBase;
            if (v == null) return;
            if (v is MyPlanet || (_p.Config.IncludeAsteroids && v is MyVoxelMap)) Attach(v);
        }

        private void Attach(MyVoxelBase map)
        {
            var storage = ((IMyVoxelBase)map).Storage;
            if (storage == null || _hooks.ContainsKey(map)) return;
            var state = StateFor(map);
            var id = MapId(map);
            MyVoxelBase.StorageChanged h = (vb, min, max, flags) => OnChanged(id, state, storage, min, max);
            map.RangeChanged += h;
            _hooks[map] = () => map.RangeChanged -= h;
        }

        public void Detach()
        {
            foreach (var kv in _hooks)
            {
                try { kv.Value(); } catch { }
            }
            _hooks.Clear();
            MyEntities.OnEntityAdd -= OnEntityAdd;
        }

        private void OnChanged(string mapId, MapState state, IMyStorage storage, Vector3I min, Vector3I max)
        {
            if (_busy || !_p.Config.Enabled) return;
            try
            {
                RefreshCaves(false);
                HashSet<long> caves;
                _caveCells.TryGetValue(mapId, out caves);
                var a = Vector3I.Max(min, Vector3I.Zero) / Cell;
                var b = Vector3I.Min(max, storage.Size - 1) / Cell;
                var span = (b - a) + 1;
                // A huge change is a whole-map reset or load, not digging. Ignore it.
                if ((long)span.X * span.Y * span.Z > 512) return;
                long now = DateTime.UtcNow.Ticks;
                for (int x = a.X; x <= b.X; x++)
                    for (int y = a.Y; y <= b.Y; y++)
                        for (int z = a.Z; z <= b.Z; z++)
                        {
                            var k = Key(x, y, z);
                            if (caves != null && caves.Contains(k)) continue;
                            state.Holes[k] = now;
                            state.OreCells.Add(k);
                        }
            }
            catch (Exception e) { Log.Warn(e, "GwVoxelRefill could not record a voxel change."); }
        }

        // ---------- shared helpers ----------

        private void BuildOreTable()
        {
            _isOre = new bool[256];
            var notOre = new HashSet<string>(_p.Config.NotOre ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
            foreach (var def in MyDefinitionManager.Static.GetVoxelMaterialDefinitions())
            {
                if (def == null) continue;
                var ore = def.MinedOre ?? "";
                _isOre[def.Index] = ore.Length > 0 && !notOre.Contains(ore);
            }
        }

        private byte FixedFillMaterial()
        {
            var name = _p.Config.FillMaterial;
            if (string.IsNullOrWhiteSpace(name)) return 255;
            try
            {
                var def = MyDefinitionManager.Static.GetVoxelMaterialDefinition(name.Trim());
                if (def != null) return def.Index;
            }
            catch { }
            Log.Warn("GwVoxelRefill: FillMaterial '" + name + "' not found, using the surrounding rock instead.");
            return 255;
        }

        // True when a grid or a character is within KeepAwayMeters of the cell.
        private bool Blocked(MyVoxelBase map, Vector3I cell, List<MyEntity> scratch)
        {
            var lo = map.PositionLeftBottomCorner + new Vector3D(cell * Cell);
            var box = new BoundingBoxD(lo, lo + new Vector3D(Cell));
            box.Inflate(Math.Max(0, _p.Config.KeepAwayMeters));
            scratch.Clear();
            MyGamePruningStructure.GetTopMostEntitiesInBox(ref box, scratch);
            foreach (var e in scratch)
            {
                if (e is MyCharacter) return true;
                var g = e as MyCubeGrid;
                if (g != null && !g.IsPreview) return true;
            }
            return false;
        }

        private static void CellRange(IMyStorage storage, Vector3I cell, out Vector3I min, out Vector3I max)
        {
            min = cell * Cell;
            max = Vector3I.Min(min + (Cell - 1), storage.Size - 1);
        }

        // ---------- the two jobs ----------

        // Fill holes that have been quiet for quietHours. Ore that was dug out comes back as stone.
        public string Refill(double quietHours)
        {
            BuildOreTable();
            byte fixedFill = FixedFillMaterial();
            long cutoff = DateTime.UtcNow.AddHours(-Math.Max(0, quietHours)).Ticks;
            int filled = 0, blocked = 0, waiting = 0, failed = 0;
            var scratch = new List<MyEntity>();
            var current = new MyStorageData(MyStorageDataTypeFlags.ContentAndMaterial);
            var original = new MyStorageData(MyStorageDataTypeFlags.ContentAndMaterial);
            RefreshCaves(true);
            int caveSkipped = 0;

            _busy = true;
            try
            {
                foreach (var map in RefillPlugin.VoxelMaps(_p.Config.IncludeAsteroids).ToList())
                {
                    var storage = ((IMyVoxelBase)map).Storage;
                    if (storage == null) continue;
                    var state = StateFor(map);
                    caveSkipped += ForgetCaveCells(map, state);
                    foreach (var kv in state.Holes.ToList())
                    {
                        if (kv.Value > cutoff) { waiting++; continue; }
                        var cell = Unkey(kv.Key);
                        if (Blocked(map, cell, scratch)) { blocked++; continue; }
                        try
                        {
                            FillCell(storage, cell, current, original, fixedFill);
                            state.Holes.Remove(kv.Key);
                            filled++;
                        }
                        catch (Exception e)
                        {
                            failed++;
                            if (failed <= 3) Log.Warn(e, "GwVoxelRefill could not fill a cell.");
                        }
                    }
                }
            }
            finally { _busy = false; }

            return filled + " area(s) filled, " + blocked + " skipped (grid or player nearby), " +
                   waiting + " still being dug (waiting)" + (caveSkipped > 0 ? ", " + caveSkipped + " inside GwCaves caves left alone" : "") +
                   (failed > 0 ? ", " + failed + " failed" : "") + ".";
        }

        private void FillCell(IMyStorage storage, Vector3I cell, MyStorageData current, MyStorageData original, byte fixedFill)
        {
            Vector3I min, max;
            CellRange(storage, cell, out min, out max);
            var size = max - min + 1;
            current.Resize(size);
            original.Resize(size);

            // 1. What is there now.
            storage.ReadRange(current, MyStorageDataTypeFlags.ContentAndMaterial, 0, min, max);
            // 2. Put the cell back to how the planet generated it, and read that.
            storage.DeleteRange(MyStorageDataTypeFlags.ContentAndMaterial, min, max, false);
            storage.ReadRange(original, MyStorageDataTypeFlags.ContentAndMaterial, 0, min, max);

            // Surrounding rock: the most common non-ore material in the original cell.
            byte fill = fixedFill;
            if (fill == 255)
            {
                var counts = new int[256];
                for (int i = 0; i < original.SizeLinear; i++)
                {
                    if (original.Content(i) == 0) continue;
                    byte m = original.Material(i);
                    if (!_isOre[m]) counts[m]++;
                }
                int best = -1;
                for (int m = 0; m < 255; m++) if (counts[m] > 0 && (best < 0 || counts[m] > counts[best])) best = m;
                fill = best >= 0 ? (byte)best : FallbackStone();
            }

            // 3. Shape = original. Material = what was there for untouched voxels, the original for dug
            //    non-ore voxels, and the fill rock for dug ore voxels (ore waits for reset day).
            bool differs = false;
            for (int i = 0; i < original.SizeLinear; i++)
            {
                byte orig = original.Content(i);
                if (orig == 0) continue;
                bool dug = current.Content(i) + 8 < orig;
                byte origMat = original.Material(i);
                byte mat = !dug ? current.Material(i) : (_isOre[origMat] ? fill : origMat);
                if (mat != origMat) { original.Material(i, mat); differs = true; }
            }

            if (differs)
                storage.WriteRange(original, MyStorageDataTypeFlags.ContentAndMaterial, min, max, true, false);
            else // exactly the original planet: leave it reverted (keeps the save small), just tell physics/render.
                storage.DeleteRange(MyStorageDataTypeFlags.ContentAndMaterial, min, max, true);
        }

        private byte _fallback = 255;
        private byte FallbackStone()
        {
            if (_fallback != 255) return _fallback;
            foreach (var def in MyDefinitionManager.Static.GetVoxelMaterialDefinitions())
            {
                if (def != null && !_isOre[def.Index] && def.Id.SubtypeName.StartsWith("Stone", StringComparison.OrdinalIgnoreCase))
                { _fallback = def.Index; break; }
            }
            if (_fallback == 255) _fallback = 0;
            return _fallback;
        }

        // Put every cell dug since the last reset back exactly as generated, ore included.
        public string OreReset()
        {
            int reset = 0, blocked = 0, failed = 0;
            var scratch = new List<MyEntity>();
            RefreshCaves(true);
            _busy = true;
            try
            {
                foreach (var map in RefillPlugin.VoxelMaps(_p.Config.IncludeAsteroids).ToList())
                {
                    var storage = ((IMyVoxelBase)map).Storage;
                    if (storage == null) continue;
                    var state = StateFor(map);
                    ForgetCaveCells(map, state);
                    foreach (var k in state.OreCells.ToList())
                    {
                        var cell = Unkey(k);
                        if (Blocked(map, cell, scratch)) { blocked++; continue; }
                        try
                        {
                            Vector3I min, max;
                            CellRange(storage, cell, out min, out max);
                            storage.DeleteRange(MyStorageDataTypeFlags.ContentAndMaterial, min, max, true);
                            state.OreCells.Remove(k);
                            state.Holes.Remove(k);
                            reset++;
                        }
                        catch (Exception e)
                        {
                            failed++;
                            if (failed <= 3) Log.Warn(e, "GwVoxelRefill could not reset a cell.");
                        }
                    }
                }
            }
            finally { _busy = false; }
            return reset + " area(s) back to original with ore, " + blocked + " skipped (grid or player nearby)" +
                   (failed > 0 ? ", " + failed + " failed" : "") + ".";
        }

        public void Counts(out int maps, out int holes, out int oreCells)
        {
            maps = _p.Saved.Maps.Count;
            holes = _p.Saved.Maps.Values.Sum(m => m.Holes.Count);
            oreCells = _p.Saved.Maps.Values.Sum(m => m.OreCells.Count);
        }
    }
}
