// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
// CI ONLY. Never shipped. Spawns the GW planet and a few test boats on a dedicated server and checks
// that they float on the visible sea. Results go to the game log as lines starting with "GWTEST".
using System;
using System.Collections.Generic;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRage.Utils;
using VRageMath;

namespace GoldensWasteland.Water
{
    [MySessionComponentDescriptor(MyUpdateOrder.AfterSimulation)]
    public class GwWaterSelfTest : MySessionComponentBase
    {
        private int _t;
        private MyPlanet _planet;
        private Vector3D _dir, _c;
        private int _spawnTick = -1;
        private readonly List<Boat> _boats = new List<Boat>();
        private bool _done;

        private class Boat
        {
            public string Name; public IMyCubeGrid Grid; public double StartHeight;
            public double MinH = double.MaxValue, MaxH = double.MinValue;
            public double LastH; public double LastV;
        }

        private static void Log(string s) { MyLog.Default.WriteLineAndConsole("GWTEST " + s); }

        public override void UpdateAfterSimulation()
        {
            if (_done || MyAPIGateway.Multiplayer == null || !MyAPIGateway.Multiplayer.IsServer) return;
            _t++;
            try { Step(); }
            catch (Exception e) { Log("RESULT FAIL exception " + e); Log("DONE"); _done = true; }
        }

        private void Step()
        {
            var w = WaterSession.Instance;
            if (_t == 60)
            {
                Log("water session " + (w == null ? "MISSING" : "present") + ", surface " + (w == null ? "-" : w.SurfaceInfo));
                var p = MyAPIGateway.Session.VoxelMaps.SpawnPlanet("GWWastelandS4", 120000f, 4242, Vector3D.Zero);
                _planet = p as MyPlanet;
                Log("spawned planet: " + (_planet == null ? "NULL" : _planet.Generator.Id.SubtypeName + " avg radius " + _planet.AverageRadius));
                if (_planet == null || w == null) { Log("RESULT FAIL setup"); Log("DONE"); _done = true; }
                return;
            }
            if (_t == 240)
            {
                // a spot well out at sea: sea floor at least 300 m below the water
                _c = _planet.PositionComp.GetPosition(); // planet centre (SpawnPlanet's position is its corner)
                Log("planet centre " + _c);
                var rnd = new Random(7);
                double bestDepth = 0;
                for (int i = 0; i < 400; i++)
                {
                    var d = Vector3D.Normalize(new Vector3D(rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1, rnd.NextDouble() * 2 - 1));
                    var ground = _planet.GetClosestSurfacePointGlobal(_c + d * _planet.AverageRadius);
                    double depth = _planet.AverageRadius - (ground - _c).Length();
                    if (depth > bestDepth) { bestDepth = depth; _dir = d; }
                    if (depth > 500) break;
                }
                Log(string.Format("test spot dir {0} sea floor {1:0} m below 0 m", _dir, bestDepth));
                if (bestDepth < 100) { Log("RESULT FAIL no ocean found"); Log("DONE"); _done = true; return; }

                // where the visible water is right there
                string name;
                double h0 = w.HeightAboveSea(_c + _dir * _planet.AverageRadius, out name);
                double seaR = _planet.AverageRadius - h0; // water radius along _dir (approx, h is along the plane normal)
                Log(string.Format("visible water at r={0:0.0} ({1:0.0} m below the 0 m sphere)", seaR, _planet.AverageRadius - seaR));

                var fwd = Vector3D.Normalize(Vector3D.Cross(_dir, Math.Abs(_dir.X) < 0.9 ? Vector3D.Right : Vector3D.Up));
                var side = Vector3D.Cross(fwd, _dir);
                Spawn("sunk8m", _c + _dir * (seaR - 8), fwd, _dir);
                Spawn("drop40m", _c + _dir * (seaR + 40) + side * 60, fwd, _dir);
                Spawn("tilted", _c + _dir * (seaR - 2) - side * 60, Vector3D.Normalize(fwd + _dir * 0.6), Vector3D.Normalize(_dir - fwd * 0.6));
                _spawnTick = _t;
                return;
            }
            if (_spawnTick < 0) return;
            int since = _t - _spawnTick;
            if (since % 60 == 0)
            {
                foreach (var b in _boats)
                {
                    if (b.Grid == null || b.Grid.Physics == null) { Log(b.Name + " has no physics"); continue; }
                    string n;
                    var com = b.Grid.Physics.CenterOfMassWorld;
                    double h = w.HeightAboveSea(com, out n);
                    var up = Vector3D.Normalize(com - _planet.PositionComp.GetPosition());
                    double v = Vector3D.Dot(b.Grid.Physics.LinearVelocity, up);
                    double tilt = MathHelper.ToDegrees(Math.Acos(MathHelper.Clamp(Vector3D.Dot(b.Grid.WorldMatrix.Up, up), -1, 1)));
                    if (since >= 1200) { b.MinH = Math.Min(b.MinH, h); b.MaxH = Math.Max(b.MaxH, h); }
                    b.LastH = h; b.LastV = v;
                    Log(string.Format("t={0}s {1}: height {2:0.00} m, vertical speed {3:0.00} m/s, tilt {4:0} deg, speed {5:0.00}", since / 60, b.Name, h, v, tilt, b.Grid.Physics.LinearVelocity.Length()));
                }
                Log(string.Format("status: grids in water {0}, candidates {1}", w.GridsInWater, w.Candidates));
            }
            if (since >= 2400)
            {
                bool ok = true;
                foreach (var b in _boats)
                {
                    // floating = centre of mass within a few metres of the visible water and not moving up/down
                    bool pass = b.Grid != null && b.MinH > -6 && b.MaxH < 6 && Math.Abs(b.LastV) < 1.0;
                    Log(string.Format("{0}: {1} (height {2:0.00}..{3:0.00} m over the last 20 s, vertical speed {4:0.00})", b.Name, pass ? "PASS" : "FAIL", b.MinH, b.MaxH, b.LastV));
                    ok &= pass;
                }
                Log("RESULT " + (ok ? "PASS" : "FAIL"));
                Log("DONE");
                _done = true;
            }
        }

        // A 5 x 1 x 7 raft of large light armour blocks.
        private void Spawn(string name, Vector3D pos, Vector3D forward, Vector3D up)
        {
            var ob = new MyObjectBuilder_CubeGrid
            {
                GridSizeEnum = MyCubeSize.Large,
                IsStatic = false,
                PersistentFlags = MyPersistentEntityFlags2.InScene | MyPersistentEntityFlags2.Enabled,
                PositionAndOrientation = new MyPositionAndOrientation(pos, forward, up),
                DisplayName = "GWTEST " + name,
            };
            for (int x = -2; x <= 2; x++)
                for (int z = -3; z <= 3; z++)
                    ob.CubeBlocks.Add(new MyObjectBuilder_CubeBlock
                    {
                        SubtypeName = "LargeBlockArmorBlock",
                        Min = new SerializableVector3I(x, 0, z),
                        BlockOrientation = new SerializableBlockOrientation(Base6Directions.Direction.Forward, Base6Directions.Direction.Up),
                    });
            MyAPIGateway.Entities.RemapObjectBuilder(ob);
            var grid = MyAPIGateway.Entities.CreateFromObjectBuilderAndAdd(ob) as IMyCubeGrid;
            Log("spawned " + name + ": " + (grid == null ? "FAILED" : "ok, mass " + (grid.Physics == null ? 0 : grid.Physics.Mass) + " kg"));
            _boats.Add(new Boat { Name = name, Grid = grid });
        }
    }
}
