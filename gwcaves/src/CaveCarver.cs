// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using VRage.Game.Entity;
using VRage.ModAPI;
using VRage.Voxels;
using VRageMath;

namespace GwCaves
{
    // Ground height and "is a base here" for the planner, from the real planet.
    public class GameSurface : ISurface
    {
        private readonly MyPlanet _planet;
        private readonly Vector3D _centre;
        private readonly List<MyEntity> _scratch = new List<MyEntity>();

        public GameSurface(MyPlanet planet)
        {
            _planet = planet;
            _centre = planet.PositionComp.GetPosition();
        }

        public double SurfaceRadius(V3 dir)
        {
            var p = _centre + new Vector3D(dir.X, dir.Y, dir.Z) * _planet.AverageRadius;
            var s = _planet.GetClosestSurfacePointGlobal(ref p);
            return (s - _centre).Length();
        }

        public bool Occupied(V3 p, double meters)
        {
            var w = _centre + new Vector3D(p.X, p.Y, p.Z);
            var box = new BoundingBoxD(w - new Vector3D(meters), w + new Vector3D(meters));
            _scratch.Clear();
            MyGamePruningStructure.GetTopMostEntitiesInBox(ref box, _scratch);
            foreach (var e in _scratch)
            {
                if (Vector3D.DistanceSquared(e.PositionComp.WorldAABB.Center, w) > meters * meters) continue;
                if (e is MyCharacter) return true;
                var g = e as MyCubeGrid;
                if (g != null && !g.IsPreview) return true;
            }
            return false;
        }
    }

    // Writes the 16 m cells the caves touch, for GwVoxelRefill (same cell keys as its VoxelWorker).
    public static class CaveCells
    {
        public const int Cell = 16;
        private const int Bits = 21;
        private const long Mask = (1L << Bits) - 1;

        public static long Key(int x, int y, int z)
        {
            return ((long)x & Mask) | (((long)y & Mask) << Bits) | (((long)z & Mask) << (2 * Bits));
        }

        public class CellsFile
        {
            public int Version = 1;
            public Dictionary<string, List<long>> Maps = new Dictionary<string, List<long>>();
        }

        public static void Write(string path, CavesState state)
        {
            var file = new CellsFile();
            foreach (var planet in CavesPlugin.Instance.CavePlanets())
            {
                PlanetCaves pc;
                var id = CavesPlugin.MapId(planet);
                if (!state.Planets.TryGetValue(id, out pc)) continue;
                var set = new HashSet<long>();
                var corner = planet.PositionLeftBottomCorner - planet.PositionComp.GetPosition();
                var size = ((IMyVoxelBase)planet).Storage.Size;
                foreach (var prim in pc.Prims)
                {
                    V3 mn, mx; prim.Bounds(out mn, out mx);
                    var a = Vector3I.Max(Vector3I.Zero, ToCell(mn, corner) - 1);
                    var b = Vector3I.Min((size - 1) / Cell, ToCell(mx, corner) + 1);
                    for (int x = a.X; x <= b.X; x++)
                        for (int y = a.Y; y <= b.Y; y++)
                            for (int z = a.Z; z <= b.Z; z++)
                            {
                                var c = new V3(corner.X + (x + 0.5) * Cell, corner.Y + (y + 0.5) * Cell, corner.Z + (z + 0.5) * Cell);
                                // cell half-diagonal ~13.9 m, plus one cell of margin around the cave
                                if (prim.Near(c, 14 + Cell)) set.Add(Key(x, y, z));
                            }
                }
                file.Maps[id] = set.OrderBy(k => k).ToList();
            }
            try
            {
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(file));
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e) { CavesPlugin.Log.Warn(e, "GwCaves could not write " + path); }
        }

        private static Vector3I ToCell(V3 p, Vector3D corner)
        {
            return new Vector3I((int)Math.Floor((p.X - corner.X) / Cell), (int)Math.Floor((p.Y - corner.Y) / Cell), (int)Math.Floor((p.Z - corner.Z) / Cell));
        }
    }

    // Removes rock inside the planned shapes, 32 m block by block, on the game thread.
    public class CaveCarver
    {
        private const int Block = 32;
        private readonly MyPlanet _planet;
        private readonly PlanetCaves _pc;
        private readonly IMyStorage _storage;
        private readonly Vector3D _corner; // voxel (0,0,0) relative to the planet centre

        public CaveCarver(MyPlanet planet, PlanetCaves pc)
        {
            _planet = planet;
            _pc = pc;
            _storage = ((IMyVoxelBase)planet).Storage;
            _corner = planet.PositionLeftBottomCorner - planet.PositionComp.GetPosition();
        }

        private Vector3I ToVoxel(V3 p)
        {
            return new Vector3I((int)Math.Floor(p.X - _corner.X), (int)Math.Floor(p.Y - _corner.Y), (int)Math.Floor(p.Z - _corner.Z));
        }

        // Every 32 m block touched by a shape, in a fixed order, with the shapes that touch it.
        private SortedDictionary<long, List<Prim>> Blocks()
        {
            var blocks = new SortedDictionary<long, List<Prim>>();
            var maxBlock = (_storage.Size - 1) / Block;
            double half = Block * 0.5 * Math.Sqrt(3) + 2;
            foreach (var prim in _pc.Prims)
            {
                V3 mn, mx; prim.Bounds(out mn, out mx);
                var a = Vector3I.Max(Vector3I.Zero, ToVoxel(mn) / Block - 1);
                var b = Vector3I.Min(maxBlock, ToVoxel(mx) / Block + 1);
                for (int x = a.X; x <= b.X; x++)
                    for (int y = a.Y; y <= b.Y; y++)
                        for (int z = a.Z; z <= b.Z; z++)
                        {
                            var c = new V3(_corner.X + (x + 0.5) * Block, _corner.Y + (y + 0.5) * Block, _corner.Z + (z + 0.5) * Block);
                            if (!prim.Near(c, half)) continue;
                            var k = CaveCells.Key(x, y, z);
                            List<Prim> l;
                            if (!blocks.TryGetValue(k, out l)) { l = new List<Prim>(); blocks[k] = l; }
                            l.Add(prim);
                        }
            }
            return blocks;
        }

        public string Carve(DateTime deadlineUtc)
        {
            var sw = Stopwatch.StartNew();
            var blocks = Blocks().ToList();
            _pc.BlocksTotal = blocks.Count;
            var data = new MyStorageData(MyStorageDataTypeFlags.Content);
            int written = 0, i;
            long removed = 0;
            for (i = Math.Max(0, _pc.BlocksDone); i < blocks.Count; i++)
            {
                if (DateTime.UtcNow > deadlineUtc) break;
                long k = blocks[i].Key;
                var bx = new Vector3I((int)(k & ((1L << 21) - 1)), (int)((k >> 21) & ((1L << 21) - 1)), (int)((k >> 42) & ((1L << 21) - 1)));
                var min = bx * Block;
                var max = Vector3I.Min(min + (Block - 1), _storage.Size - 1);
                long n = CarveBlock(data, min, max, blocks[i].Value);
                if (n > 0) { written++; removed += n; }
                _pc.BlocksDone = i + 1;
            }
            if (_pc.BlocksDone >= blocks.Count) { _pc.Done = true; _pc.CarvedUtc = DateTime.UtcNow; }
            return (_pc.Done ? "all caves carved" : "carving paused, continues next restart") + ": block " + _pc.BlocksDone + "/" + blocks.Count +
                   ", " + written + " blocks changed, " + removed + " voxels opened, " + sw.Elapsed.TotalSeconds.ToString("0.0") + " s.";
        }

        private long CarveBlock(MyStorageData data, Vector3I min, Vector3I max, List<Prim> prims)
        {
            var size = max - min + 1;
            data.Resize(size);
            _storage.ReadRange(data, MyStorageDataTypeFlags.Content, 0, min, max);
            long changed = 0;
            var v = new Vector3I();
            for (v.Z = 0; v.Z < size.Z; v.Z++)
                for (v.Y = 0; v.Y < size.Y; v.Y++)
                    for (v.X = 0; v.X < size.X; v.X++)
                    {
                        int idx = data.ComputeLinear(ref v);
                        byte old = data.Content(idx);
                        if (old == 0) continue;
                        var p = new V3(_corner.X + min.X + v.X, _corner.Y + min.Y + v.Y, _corner.Z + min.Z + v.Z);
                        double s = double.MaxValue;
                        for (int j = 0; j < prims.Count && s > -1; j++)
                        {
                            double d = prims[j].Sdf(p);
                            if (d < s) s = d;
                        }
                        if (s >= 1) continue;
                        byte c = s <= -1 ? (byte)0 : (byte)Math.Round((s + 1) * 127.5);
                        if (c < old) { data.Content(idx, c); changed++; }
                    }
            if (changed > 0)
                _storage.WriteRange(data, MyStorageDataTypeFlags.Content, min, max, true, false);
            return changed;
        }

        // How many probe points (spots that must be open air) are solid rock right now.
        public int CountClosedProbes(out int checkedCount)
        {
            checkedCount = 0;
            var data = new MyStorageData(MyStorageDataTypeFlags.Content);
            data.Resize(Vector3I.One);
            int closed = 0;
            var probes = _pc.Prims.Where((p, idx) => p.Kind == 0 || idx % 7 == 0).Take(60);
            foreach (var prim in probes)
            {
                var vx = ToVoxel(prim.Probe());
                if (vx.X < 0 || vx.Y < 0 || vx.Z < 0 || vx.X >= _storage.Size.X || vx.Y >= _storage.Size.Y || vx.Z >= _storage.Size.Z) continue;
                _storage.ReadRange(data, MyStorageDataTypeFlags.Content, 0, vx, vx);
                checkedCount++;
                if (data.Content(0) > 127) closed++;
            }
            return closed;
        }

        // Logs how big the planet's saved voxel data is now (this is what joining players download).
        public void LogStorageSize()
        {
            try
            {
                object st = _storage;
                var m = st.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(x => x.Name == "Save" && x.GetParameters().Length == 1 &&
                                         x.GetParameters()[0].ParameterType == typeof(byte[]).MakeByRefType());
                if (m == null) { CavesPlugin.Log.Info("GwCaves: storage size check not available in this game version."); return; }
                var args = new object[1];
                m.Invoke(st, args);
                var bytes = args[0] as byte[];
                if (bytes != null)
                    CavesPlugin.Log.Info("GwCaves: planet voxel changes are now " + (bytes.Length / 1048576.0).ToString("0.0") +
                                         " MB compressed (players download this when they join).");
            }
            catch (Exception e) { CavesPlugin.Log.Info("GwCaves: could not measure storage size (" + e.Message + ")."); }
        }
    }
}
