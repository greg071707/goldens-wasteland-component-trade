// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.GameSystems;
using Sandbox.ModAPI;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace GwWheelStow
{
    // Physics and geometry checks used before a wheel comes off and before a vehicle is let go again.
    public static class Geometry
    {
        private static PropertyInfo _wheelSystemProp, _handBrakeProp;
        private static bool _handBrakeLogged;

        // If the grid's parking brake is on, switches it off and on again in the same tick so the game's wheel
        // system brakes every wheel attached since (the vehicle never rolls in between: nothing simulates).
        public static void ReapplyHandbrake(MyCubeGrid g)
        {
            if (g == null || g.Closed || g.GridSystems == null) return;
            try
            {
                if (_wheelSystemProp == null) _wheelSystemProp = g.GridSystems.GetType().GetProperty("WheelSystem", BindingFlags.Public | BindingFlags.Instance);
                var ws = _wheelSystemProp?.GetValue(g.GridSystems);
                if (ws == null) return;
                if (_handBrakeProp == null) _handBrakeProp = ws.GetType().GetProperty("HandBrake", BindingFlags.Public | BindingFlags.Instance);
                if (_handBrakeProp == null || !_handBrakeProp.CanWrite) return;
                if (!(bool)_handBrakeProp.GetValue(ws)) return;
                _handBrakeProp.SetValue(ws, false);
                _handBrakeProp.SetValue(ws, true);
            }
            catch (Exception e)
            {
                if (!_handBrakeLogged) { _handBrakeLogged = true; NLog.LogManager.GetLogger("GwWheelStow").Warn(e, "GwWheelStow: could not re-apply a parking brake."); }
            }
        }

        public const int GroundNone = 0, GroundVoxel = 1, GroundStation = 2, GroundMoving = -1;

        // A one-block grid holding only a wheel.
        public static bool IsWheelGrid(MyCubeGrid g)
        {
            if (g == null || g.BlocksCount != 1) return false;
            foreach (var b in g.GetFatBlocks()) return b is IMyWheel;
            return false;
        }

        // The wheel this plugin may take off a suspension: attached, on its own one-block grid.
        public static MyCubeGrid StowableWheelGrid(IMyMotorSuspension s)
        {
            if (s == null || s.Closed || !s.IsAttached) return null;
            var top = s.Top;
            if (top == null || top.Closed || !(top is IMyWheel)) return null;
            var wg = top.CubeGrid as MyCubeGrid;
            if (wg == null || wg.Closed || wg.MarkedForClose || wg == s.CubeGrid) return null;
            if (wg.BlocksCount != 1) return null;
            return wg;
        }

        public static MatrixD FromArray(double[] a)
        {
            return new MatrixD(a[0], a[1], a[2], a[3], a[4], a[5], a[6], a[7], a[8], a[9], a[10], a[11], a[12], a[13], a[14], a[15]);
        }

        public static double[] ToArray(MatrixD m)
        {
            return new[] { m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44 };
        }

        public static BoundingBoxD WorldBox(double[] localBox, MatrixD world)
        {
            var local = new BoundingBoxD(new Vector3D(localBox[0], localBox[1], localBox[2]), new Vector3D(localBox[3], localBox[4], localBox[5]));
            return local.TransformFast(world);
        }

        public static double DistanceTo(BoundingBoxD box, Vector3D p)
        {
            return Vector3D.Distance(Vector3D.Clamp(p, box.Min, box.Max), p);
        }

        // What is under a wheel: a downward ray (along gravity) from its centre, a little longer than its radius.
        // Grids of the vehicle itself are ignored. GroundMoving means it rests on another grid that can move.
        public static int Probe(MyCubeGrid wheel, HashSet<long> vehicle, out long gridId)
        {
            gridId = 0;
            var center = wheel.PositionComp.WorldAABB.Center;
            var gravity = MyGravityProviderSystem.CalculateNaturalGravityInPoint(center);
            if (gravity.LengthSquared() < 0.01f) return GroundNone;
            var to = center + Vector3D.Normalize(gravity) * (wheel.PositionComp.LocalVolume.Radius + 1.5);
            PrefetchPlanet(center, to);
            var hits = new List<IHitInfo>();
            MyAPIGateway.Physics.CastRay(center, to, hits);
            foreach (var h in hits.OrderBy(x => x.Fraction))
            {
                var e = h.HitEntity;
                if (e == null) continue;
                if (e is MyVoxelBase) return GroundVoxel;
                var top = e.GetTopMostParent();
                var hg = (top as MyCubeGrid) ?? (e as MyCubeGrid);
                if (hg == null) continue;                       // a character, a floating object...
                if (vehicle.Contains(hg.EntityId)) continue;     // the vehicle itself
                if (hg.IsStatic) { gridId = hg.EntityId; return GroundStation; }
                gridId = hg.EntityId;
                return GroundMoving;
            }
            return GroundNone;
        }

        // Asks the planet (if any) to build its collision along this ray now. Planets only keep collision
        // around moving things, so a vehicle that was held as a station for a while may have none under it.
        public static void PrefetchPlanet(Vector3D from, Vector3D to)
        {
            try
            {
                var planet = MyGamePruningStructure.GetClosestPlanet(from);
                if (planet == null || planet.PositionComp.WorldAABB.Contains(from) != ContainmentType.Contains) return;
                var ray = new LineD(from, to);
                planet.PrefetchShapeOnRay(ref ray);
            }
            catch (Exception) { }
        }

        // Blocks of every grid inside a wheel's space (its own box, slightly shrunk, turned the way the wheel is
        // turned, so a wheel on a slope is not checked over a bigger area), per grid. Projections and the
        // vehicle's own wheels (own) do not count; any other vehicle's wheel does. -1 means the space was too
        // big to check on that grid. Grids hidden by Concealment are not in the game's search tree, so the
        // caller passes those in (extra).
        public static Dictionary<long, int> Footprint(double[] localBox, MatrixD world, ICollection<long> own, IEnumerable<MyCubeGrid> extra = null)
        {
            var result = new Dictionary<long, int>();
            var lmin = new Vector3D(localBox[0], localBox[1], localBox[2]);
            var lmax = new Vector3D(localBox[3], localBox[4], localBox[5]);
            var lc = (lmin + lmax) / 2;
            var lh = (lmax - lmin) / 2 * 0.85;
            var corners = new Vector3D[8];
            for (int i = 0; i < 8; i++)
                corners[i] = Vector3D.Transform(lc + new Vector3D((i & 1) == 0 ? -lh.X : lh.X, (i & 2) == 0 ? -lh.Y : lh.Y, (i & 4) == 0 ? -lh.Z : lh.Z), world);
            var b = BoundingBoxD.CreateFromPoints(corners);
            var ents = new List<MyEntity>();
            MyGamePruningStructure.GetTopMostEntitiesInBox(ref b, ents);
            if (extra != null)
                foreach (var x in extra)
                    if (x != null && !ents.Contains(x) && x.PositionComp.WorldAABB.Intersects(b)) ents.Add(x);
            foreach (var e in ents)
            {
                var g = e as MyCubeGrid;
                if (g == null || g.Closed || g.MarkedForClose || g.IsPreview || g.Physics == null) continue;
                if (IsWheelGrid(g) && own != null && own.Contains(g.EntityId)) continue;
                var min = new Vector3I(int.MaxValue);
                var max = new Vector3I(int.MinValue);
                foreach (var p in corners)
                {
                    var q = g.WorldToGridInteger(p);
                    min = Vector3I.Min(min, q);
                    max = Vector3I.Max(max, q);
                }
                min = Vector3I.Max(min, g.Min);
                max = Vector3I.Min(max, g.Max);
                if (max.X < min.X || max.Y < min.Y || max.Z < min.Z) continue;
                long volume = (long)(max.X - min.X + 1) * (max.Y - min.Y + 1) * (max.Z - min.Z + 1);
                if (volume > 20000) { result[g.EntityId] = -1; continue; }
                var seen = new HashSet<MySlimBlock>();
                for (int x = min.X; x <= max.X; x++)
                    for (int y = min.Y; y <= max.Y; y++)
                        for (int z = min.Z; z <= max.Z; z++)
                        {
                            var blk = g.GetCubeBlock(new Vector3I(x, y, z));
                            if (blk != null) seen.Add(blk);
                        }
                if (seen.Count > 0) result[g.EntityId] = seen.Count;
            }
            return result;
        }

        // The game keeps the physical link of a suspension in a protected property. IsAttached alone can be
        // true without it (the game ignores a failed link), so a wheel only counts as on when the link exists.
        private static readonly PropertyInfo ConstraintProp =
            typeof(MyMechanicalConnectionBlockBase).GetProperty("Constraint", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public static bool HasPhysicalLink(IMyMotorSuspension s, out bool couldCheck)
        {
            couldCheck = false;
            var mb = s as MyMechanicalConnectionBlockBase;
            if (mb == null || ConstraintProp == null) return s.IsAttached;
            try
            {
                var c = ConstraintProp.GetValue(mb);
                couldCheck = true;
                if (c == null) return false;
                var inWorld = c.GetType().GetProperty("InWorld")?.GetValue(c);
                return !(inWorld is bool) || (bool)inWorld;
            }
            catch (Exception)
            {
                couldCheck = false;
                return s.IsAttached;
            }
        }

        // How far a wheel sits from where it was, split into along the suspension's travel and sideways.
        public static void Offset(IMyMotorSuspension s, IMyCubeBlock wheelBlock, double[] relCenter, out double along, out double sideways)
        {
            var expected = Vector3D.Transform(new Vector3D(relCenter[0], relCenter[1], relCenter[2]), s.WorldMatrix);
            var d = wheelBlock.GetPosition() - expected;
            var axis = s.WorldMatrix.Forward;
            along = Vector3D.Dot(d, axis);
            sideways = (d - axis * along).Length();
        }
    }
}
