using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MultigridProjector.Extensions;
using MultigridProjector.Logic;
using MultigridProjector.Utilities;
using Sandbox;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Engine.Physics;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders.Private;
using VRageMath;

namespace MultigridProjectorServer
{
    // Golden's Wasteland addition.
    //
    // The game client keeps only the largest grid when a player picks a blueprint in a projector
    // (MyProjectorBase.InitFromObjectBuilder runs on the client) and sends only that grid to the
    // server. So without the PC client plugin the server never sees the subgrids. These commands
    // let the server load the full multigrid blueprint into a projector itself, then send it to
    // every client the same way the game does. Ship welders can then build every subgrid,
    // also for Xbox players.
    [Category("mgp")]
    [GwBundles.Core.GwLateCommands]
    internal class GwLoadCommands : CommandModule
    {
        private const double NearbyProjectorRange = 15.0;
        private const double NamedProjectorRange = 100.0;

        public static string BlueprintFolder =>
            Path.Combine(MultigridProjectorPlugin.Instance.StoragePath, "MultigridBlueprints");

        [Command("help", "How to project a full multigrid blueprint")]
        [Permission(MyPromoteLevel.None)]
        public void Help()
        {
            Context.Respond(
                "Multigrid projector commands (stand near your projector, its blueprint cleared):\n" +
                "!mgp copy \"ship name\" [\"projector name\"] - copy a ship you own, with all its subgrids, into the projector\n" +
                "!mgp list - blueprints on the server\n" +
                "!mgp load \"blueprint\" [\"projector name\"] - load a server blueprint into the projector\n" +
                "Weld subgrids with ship welders. Hand welding of subgrids needs the PC client plugin.");
        }

        [Command("list", "Lists the multigrid blueprints stored on the server")]
        [Permission(MyPromoteLevel.None)]
        public void ListBlueprints()
        {
            var names = ListBlueprintNames();
            Context.Respond(names.Count == 0
                ? "No blueprints on the server yet."
                : "Server blueprints: " + string.Join(", ", names));
        }

        [Command("copy", "Copies a ship you own, with all its subgrids, into a nearby projector")]
        [Permission(MyPromoteLevel.None)]
        public void Copy(string shipName, string projectorName = null)
        {
            var player = Context.Player;
            if (player == null)
            {
                Context.Respond("Use this in game.");
                return;
            }

            RunOnGameThread(() =>
            {
                if (!TryFindProjector(player, projectorName, out var projector, out var error))
                {
                    Context.Respond(error);
                    return;
                }

                if (!TryFindShip(player, shipName, out var grids, out error))
                {
                    Context.Respond(error);
                    return;
                }

                if (grids.Contains(projector.CubeGrid))
                {
                    Context.Respond("The projector can't be on the ship you copy.");
                    return;
                }

                var gridBuilders = grids
                    .Select(g => (MyObjectBuilder_CubeGrid)g.GetObjectBuilder(true))
                    .ToList();

                Load(player, projector, gridBuilders, $"ship \"{grids[0].DisplayName}\"");
            });
        }

        [Command("load", "Loads a server blueprint into a nearby projector")]
        [Permission(MyPromoteLevel.None)]
        public void LoadFile(string blueprintName, string projectorName = null)
        {
            var player = Context.Player;
            if (player == null)
            {
                Context.Respond("Use this in game.");
                return;
            }

            if (!TryReadBlueprint(blueprintName, out var gridBuilders, out var error))
            {
                Context.Respond(error);
                return;
            }

            RunOnGameThread(() =>
            {
                if (!TryFindProjector(player, projectorName, out var projector, out error))
                {
                    Context.Respond(error);
                    return;
                }

                Load(player, projector, gridBuilders, $"blueprint \"{blueprintName}\"");
            });
        }

        private void Load(IMyPlayer player, MyProjectorBase projector, List<MyObjectBuilder_CubeGrid> gridBuilders, string what)
        {
            if (gridBuilders.Count == 0)
            {
                Context.Respond("That has no grids.");
                return;
            }

            if (gridBuilders[0].GridSizeEnum != projector.CubeGrid.GridSizeEnum)
            {
                Context.Respond($"The main grid of the {what} is {Size(gridBuilders[0].GridSizeEnum)} grid, the projector is on a {Size(projector.CubeGrid.GridSizeEnum)} grid.");
                return;
            }

            if (projector.IsProjecting() || MultigridProjection.TryFindProjectionByProjector(projector, out _))
            {
                Context.Respond($"\"{projector.CustomName}\" is already projecting. Remove its blueprint in the terminal first, then run this again.");
                return;
            }

            if (!projector.Enabled || !projector.IsWorking)
            {
                Context.Respond($"\"{projector.CustomName}\" is off or not powered.");
                return;
            }

            // Same steps as the game client and the MGP client plugin do before sending a blueprint
            gridBuilders = gridBuilders.Clone();
            var clipboard = projector.GetClipboard();
            foreach (var gridBuilder in gridBuilders)
                clipboard.ProcessCubeGrid(gridBuilder);
            MyEntities.RemapObjectBuilderCollection(gridBuilders);
            gridBuilders.NormalizeBlueprintPositionAndOrientation();
            gridBuilders.PrepareForProjection();

            // The game removes scripts from projections sent by players who may not use scripts
            if (!MySession.Static.IsUserScripter(player.SteamUserId))
            {
                foreach (var pb in gridBuilders.SelectMany(g => g.CubeBlocks).OfType<MyObjectBuilder_MyProgrammableBlock>())
                    pb.Program = null;
            }

            projector.SetOriginalGridBuilders(gridBuilders);
            projector.SendNewBlueprint(gridBuilders);

            var blocks = gridBuilders.Sum(g => g.CubeBlocks.Count);
            PluginLog.Info($"{player.DisplayName} loaded {what} into \"{projector.CustomName}\" [{projector.EntityId}]: {gridBuilders.Count} grids, {blocks} blocks");
            Context.Respond($"Projecting {what} on \"{projector.CustomName}\": {gridBuilders.Count} grids, {blocks} blocks. Weld subgrids with ship welders.");
        }

        private static string Size(MyCubeSize size) => size == MyCubeSize.Large ? "a large" : "a small";

        private static bool TryFindProjector(IMyPlayer player, string projectorName, out MyProjectorBase projector, out string error)
        {
            projector = null;
            error = null;

            var center = player.GetPosition();
            var range = string.IsNullOrWhiteSpace(projectorName) ? NearbyProjectorRange : NamedProjectorRange;
            var sphere = new BoundingSphereD(center, range);
            var entities = new List<MyEntity>();
            MyGamePruningStructure.GetAllTopMostEntitiesInSphere(ref sphere, entities);

            var candidates = entities
                .OfType<MyCubeGrid>()
                .Where(g => !g.IsPreview && g.Physics != null)
                .SelectMany(g => g.GetFatBlocks<MyProjectorBase>())
                .Where(p => p.AllowWelding && !p.AllowScaling && p.IsFunctional)
                .Where(p => p.HasPlayerAccess(player.IdentityId))
                .Where(p => string.IsNullOrWhiteSpace(projectorName) ||
                            string.Equals(p.CustomName?.ToString(), projectorName, StringComparison.OrdinalIgnoreCase))
                .OrderBy(p => Vector3D.DistanceSquared(p.PositionComp.GetPosition(), center))
                .ToList();

            if (candidates.Count == 0)
            {
                error = string.IsNullOrWhiteSpace(projectorName)
                    ? $"No projector of yours within {NearbyProjectorRange:0} m. Stand next to it, or add its name."
                    : $"No projector of yours named \"{projectorName}\" within {NamedProjectorRange:0} m.";
                return false;
            }

            projector = candidates[0];
            return true;
        }

        private static bool TryFindShip(IMyPlayer player, string shipName, out List<MyCubeGrid> grids, out string error)
        {
            grids = null;
            error = null;

            var identityId = player.IdentityId;
            var isAdmin = player.PromoteLevel >= MyPromoteLevel.Admin;
            var center = player.GetPosition();

            var match = GwBundles.Core.GwShared.Entities
                .OfType<MyCubeGrid>()
                .Where(g => !g.IsPreview && g.Physics != null && !g.MarkedForClose)
                .Where(g => string.Equals(g.DisplayName, shipName, StringComparison.OrdinalIgnoreCase))
                .Where(g => isAdmin || g.BigOwners.Contains(identityId))
                .OrderBy(g => Vector3D.DistanceSquared(g.PositionComp.GetPosition(), center))
                .FirstOrDefault();

            if (match == null)
            {
                error = $"No ship named \"{shipName}\" that you own. Use the name shown in the terminal's Info tab.";
                return false;
            }

            var group = MyCubeGridGroups.Static.Mechanical.GetGroup(match);
            var members = group?.Nodes.Select(n => n.NodeData).ToList() ?? new List<MyCubeGrid> { match };

            // Every subgrid must be the player's or have no owner (rotor heads, wheels and the like)
            if (!isAdmin)
            {
                var foreign = members.FirstOrDefault(g => g.BigOwners.Count > 0 && !g.BigOwners.Contains(identityId));
                if (foreign != null)
                {
                    error = $"Subgrid \"{foreign.DisplayName}\" of that ship isn't yours.";
                    return false;
                }
            }

            // The root of the mechanical hierarchy is the grid built on the projector, it goes first
            var root = MyGridPhysicalHierarchy.Static.GetRoot(match) ?? match;
            if (!members.Contains(root))
                root = match;

            grids = new List<MyCubeGrid> { root };
            grids.AddRange(members.Where(g => g != root));
            return true;
        }

        private static List<string> ListBlueprintNames()
        {
            var folder = BlueprintFolder;
            if (!Directory.Exists(folder))
                return new List<string>();

            var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var dir in Directory.GetDirectories(folder))
            {
                if (File.Exists(Path.Combine(dir, "bp.sbc")))
                    names.Add(Path.GetFileName(dir));
            }

            foreach (var file in Directory.GetFiles(folder, "*.sbc"))
                names.Add(Path.GetFileNameWithoutExtension(file));

            return names.ToList();
        }

        private static bool TryReadBlueprint(string name, out List<MyObjectBuilder_CubeGrid> gridBuilders, out string error)
        {
            gridBuilders = null;
            error = null;

            if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name.Contains(".."))
            {
                error = "Use a name from !mgp list.";
                return false;
            }

            var folder = BlueprintFolder;
            var path = Path.Combine(folder, name, "bp.sbc");
            if (!File.Exists(path))
                path = Path.Combine(folder, name + ".sbc");
            if (!File.Exists(path))
            {
                error = $"No server blueprint named \"{name}\". See !mgp list.";
                return false;
            }

            try
            {
                if (!MyObjectBuilderSerializerKeen.DeserializeXML(path, out MyObjectBuilder_Definitions definitions) ||
                    definitions?.ShipBlueprints == null || definitions.ShipBlueprints.Length == 0)
                {
                    error = $"Blueprint \"{name}\" could not be read.";
                    return false;
                }

                gridBuilders = definitions.ShipBlueprints
                    .Where(b => b.CubeGrids != null)
                    .SelectMany(b => b.CubeGrids)
                    .ToList();
                return true;
            }
            catch (Exception e)
            {
                PluginLog.Error(e, $"Failed to read blueprint {path}");
                error = $"Blueprint \"{name}\" could not be read.";
                return false;
            }
        }

        private static void RunOnGameThread(Action action)
        {
            MySandboxGame.Static.Invoke(() =>
            {
                try
                {
                    action();
                }
                catch (Exception e)
                {
                    PluginLog.Error(e, "mgp command failed");
                }
            }, "GwMultigridProjector");
        }
    }
}
