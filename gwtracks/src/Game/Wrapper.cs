using System;
using System.Collections.Generic;
using System.Linq;
using GwTracks.Core;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;

namespace GwTracks.Game
{
    /// <summary>
    /// !tracks wrap: places GW Tank Tracks link blocks round the track wheels as unwelded frames (players weld them up,
    /// so they cost the normal components). !tracks unwrap removes link frames that haven't been welded yet.
    /// </summary>
    public static class Wrapper
    {
        public const int MaxLinks = 400;
        const float FrameLevel = 0.0001f;

        public class Result { public int Placed, Occupied, Failed; public string Problem; }

        static Vector3I Dir(TankDir d, Vector3I f, Vector3I u)
        {
            switch (d) { case TankDir.Up: return u; case TankDir.Down: return -u; case TankDir.Forward: return f; default: return -f; }
        }

        public static Result Wrap(IMyShipController seat, MyCubeGrid grid, List<IMyMotorSuspension> trackWheels, long builtBy, bool underneath)
        {
            var res = new Result();
            var F = Base6Directions.GetIntVector(seat.Orientation.Forward);
            var U = Base6Directions.GetIntVector(seat.Orientation.Up);
            Vector3I R; Vector3I.Cross(ref F, ref U, out R);
            string size = grid.GridSizeEnum == MyCubeSize.Large ? "Large" : "Small";

            var straight = new MyDefinitionId(typeof(MyObjectBuilder_CubeBlock), "GWTrackLinkStraight" + size);
            var curve = new MyDefinitionId(typeof(MyObjectBuilder_CubeBlock), "GWTrackLinkCurve" + size);
            MyCubeBlockDefinition d1, d2;
            if (!MyDefinitionManager.Static.TryGetCubeBlockDefinition(straight, out d1) || !MyDefinitionManager.Static.TryGetCubeBlockDefinition(curve, out d2))
            { res.Problem = "The GW Tank Tracks mod isn't loaded on this server, so there are no track link blocks."; return res; }

            var spans = new List<WheelSpan>();
            foreach (var s in trackWheels)
            {
                if (s.CubeGrid != (IMyCubeGrid)grid) continue;
                var top = s.Top;
                if (top == null) continue;
                var local = grid.WorldToGridScaledLocal(top.GetPosition());
                double r = (s.BlockDefinition.SubtypeId.Contains("3x3") ? 1.5 : 0.5) * top.CubeGrid.GridSize / grid.GridSize;
                spans.Add(new WheelSpan(Vector3D.Dot(local, (Vector3D)F), Vector3D.Dot(local, (Vector3D)U), Vector3D.Dot(local, (Vector3D)R), r));
            }
            if (spans.Count == 0) { res.Problem = "No track wheels with a wheel attached were found on the grid you're sitting on."; return res; }

            var plan = WrapPlan.Plan(spans, underneath);
            if (plan.Count > MaxLinks) { res.Problem = "That would be " + plan.Count + " links; the limit is " + MaxLinks + "."; return res; }

            var igrid = (IMyCubeGrid)grid;
            var color = seat.SlimBlock != null ? seat.SlimBlock.ColorMaskHSV : Vector3.Zero;
            foreach (var p in plan)
            {
                var cell = F * p.F + U * p.U + R * p.L;
                if (!igrid.CanAddCube(cell)) { res.Occupied++; continue; }
                TankDir fwd, up;
                WrapPlan.Orientation(p, out fwd, out up);
                try
                {
                    var ob = (MyObjectBuilder_CubeBlock)MyObjectBuilderSerializer.CreateNewObject(p.Curve ? curve : straight);
                    ob.Min = cell;
                    ob.BlockOrientation = new SerializableBlockOrientation(Base6Directions.GetDirection(Dir(fwd, F, U)), Base6Directions.GetDirection(Dir(up, F, U)));
                    ob.ColorMaskHSV = color;
                    ob.Owner = builtBy;
                    ob.BuiltBy = builtBy;
                    ob.ShareMode = MyOwnershipShareModeEnum.Faction;
                    ob.IntegrityPercent = FrameLevel;
                    ob.BuildPercent = FrameLevel;
                    if (igrid.AddBlock(ob, false) != null) res.Placed++; else res.Failed++;
                }
                catch (Exception) { res.Failed++; }
            }
            return res;
        }

        public static int Unwrap(MyCubeGrid grid)
        {
            var igrid = (IMyCubeGrid)grid;
            var blocks = new List<IMySlimBlock>();
            igrid.GetBlocks(blocks, b => b.BlockDefinition.Id.SubtypeName.StartsWith("GWTrackLink", StringComparison.OrdinalIgnoreCase) && b.BuildLevelRatio < 0.05f);
            foreach (var b in blocks) igrid.RazeBlock(b.Min);
            return blocks.Count;
        }
    }
}
