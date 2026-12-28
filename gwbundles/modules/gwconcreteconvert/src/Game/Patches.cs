// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NLog;
using Sandbox;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.World;
using Torch.Managers.PatchManager;
using VRage.Game;
using VRage.Network;
using VRage.ObjectBuilders;

namespace GwConcreteConvert.Game
{
    // Three places where grids come in:
    //  1. MyCubeGrid.Init: every grid the server creates (paste, spawn, hangar restore, world load).
    //  2. MyProjectorBase.OnNewBlueprintSuccess: a player (Xbox or PC) loads a blueprint into a projector.
    //  3. MyProjectorBase.SetNewBlueprint: every other way a projector gets a blueprint.
    // Each patch is optional: if the game changed and a method is missing, the plugin logs it and keeps the rest.
    [GwBundles.Core.GwPatchShim]
    public static class Patches
    {
        static readonly Logger Log = LogManager.GetLogger("GwConcreteConvert");
        public static readonly List<string> Active = new List<string>();
        public static readonly List<string> Failed = new List<string>();

        static MethodInfo _sendNewBlueprint;
        static FieldInfo _originalGridBuilders;

        public static void Patch(PatchContext ctx)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            Add(ctx, "MyCubeGrid.Init",
                typeof(MyCubeGrid).GetMethods(all).FirstOrDefault(m => m.Name == "Init" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(MyObjectBuilder_EntityBase)),
                "GridInit_");
            Add(ctx, "MyProjectorBase.OnNewBlueprintSuccess",
                typeof(MyProjectorBase).GetMethods(all).FirstOrDefault(m => m.Name == "OnNewBlueprintSuccess" && OneGridList(m)),
                "FromPlayer_");
            Add(ctx, "MyProjectorBase.SetNewBlueprint",
                typeof(MyProjectorBase).GetMethods(all).FirstOrDefault(m => m.Name == "SetNewBlueprint" && OneGridList(m)),
                "SetBlueprint_");

            _sendNewBlueprint = typeof(MyProjectorBase).GetMethods(all).FirstOrDefault(m => m.Name == "SendNewBlueprint" && OneGridList(m));
            _originalGridBuilders = typeof(MyProjectorBase).GetField("m_originalGridBuilders", BindingFlags.Instance | BindingFlags.NonPublic);
            if (_sendNewBlueprint == null || _originalGridBuilders == null)
                Log.Warn("GwConcreteConvert: projector resend not available in this game version; players' own projection may show gaps until they reload it.");
        }

        static bool OneGridList(MethodInfo m)
        {
            var p = m.GetParameters();
            return p.Length == 1 && p[0].ParameterType == typeof(List<MyObjectBuilder_CubeGrid>);
        }

        // Torch matches prefix parameters by name, so pick the prefix whose name ends with the game's parameter name.
        static void Add(PatchContext ctx, string label, MethodInfo target, string prefixStart)
        {
            try
            {
                if (target == null) { Failed.Add(label + " (not found)"); Log.Error("GwConcreteConvert: " + label + " not found in this game version; that path is not converted."); return; }
                var pname = target.GetParameters()[0].Name;
                var prefix = typeof(Patches).GetMethod(prefixStart + pname, BindingFlags.Static | BindingFlags.NonPublic);
                if (prefix == null) { Failed.Add(label + " (parameter '" + pname + "')"); Log.Error("GwConcreteConvert: " + label + " parameter is named '" + pname + "', no matching prefix; that path is not converted."); return; }
                ctx.GetPattern(target).Prefixes.Add(prefix);
                Active.Add(label);
            }
            catch (Exception e) { Failed.Add(label + " (" + e.Message + ")"); Log.Error(e, "GwConcreteConvert: could not patch " + label); }
        }

        static ConvertConfig C { get { var p = ConvertPlugin.Instance; return p == null ? null : p.Config; } }

        // ---- 1. every grid the server creates ----
        static void GridInit_objectBuilder(MyObjectBuilder_EntityBase objectBuilder) { GridInit(objectBuilder); }
        static void GridInit_builder(MyObjectBuilder_EntityBase builder) { GridInit(builder); }
        static void GridInit_ob(MyObjectBuilder_EntityBase ob) { GridInit(ob); }

        static void GridInit(MyObjectBuilder_EntityBase b)
        {
            try
            {
                var c = C;
                if (c == null || !c.Enabled || !c.ConvertNewGrids) return;
                var g = b as MyObjectBuilder_CubeGrid;
                if (g != null) GridConverter.Convert(g, "new grid");
            }
            catch (Exception e) { Log.Error(e, "GwConcreteConvert: grid conversion failed; grid loads unchanged."); }
        }

        // ---- 2. a player loads a blueprint into a projector ----
        static void FromPlayer_projectedGrids(MyProjectorBase __instance, List<MyObjectBuilder_CubeGrid> projectedGrids) { FromPlayer(__instance, projectedGrids); }
        static void FromPlayer_gridBuilders(MyProjectorBase __instance, List<MyObjectBuilder_CubeGrid> gridBuilders) { FromPlayer(__instance, gridBuilders); }
        static void FromPlayer_grids(MyProjectorBase __instance, List<MyObjectBuilder_CubeGrid> grids) { FromPlayer(__instance, grids); }

        static void FromPlayer(MyProjectorBase projector, List<MyObjectBuilder_CubeGrid> grids)
        {
            try
            {
                var c = C;
                if (c == null || !c.Enabled || !c.ConvertProjections || grids == null) return;
                if (MyEventContext.Current.IsLocallyInvoked) return; // the game ignores these itself
                ulong sender = MyEventContext.Current.Sender.Value;
                var r = GridConverter.ConvertAll(grids, "projector '" + (projector == null ? "?" : projector.CustomName.ToString()) + "', player " + sender);
                if (!r.Any) return;

                // The game forwards the player's original (old-ID) copy to everyone else, and the player keeps it
                // too. Once that has gone out, send the converted copy so every screen shows the new blocks.
                MySandboxGame.Static.Invoke(() => AfterConvert(projector, sender, r.Blocks), "GwConcreteConvert");
            }
            catch (Exception e) { Log.Error(e, "GwConcreteConvert: projector conversion failed; blueprint loads unchanged."); }
        }

        static void AfterConvert(MyProjectorBase projector, ulong sender, int blocks)
        {
            var c = C;
            try
            {
                if (c != null && c.ResendProjection && projector != null && !projector.Closed && _sendNewBlueprint != null && _originalGridBuilders != null)
                {
                    var current = _originalGridBuilders.GetValue(projector) as List<MyObjectBuilder_CubeGrid>;
                    if (current != null && current.Count > 0) _sendNewBlueprint.Invoke(projector, new object[] { current });
                }
            }
            catch (Exception e) { Log.Warn(e, "GwConcreteConvert: could not resend the converted projection."); }
            try
            {
                if (c != null && c.TellPlayer && sender != 0 && MySession.Static != null)
                {
                    long identity = MySession.Static.Players.TryGetIdentityId(sender);
                    if (identity != 0)
                        MyVisualScriptLogicProvider.SendChatMessage(string.Format(c.PlayerMessage, blocks), "Server", identity, "Blue");
                }
            }
            catch (Exception e) { Log.Warn(e, "GwConcreteConvert: could not tell the player."); }
        }

        // ---- 3. any other way a projector gets a blueprint (saved projectors, plugins, remap) ----
        static void SetBlueprint_gridBuilders(List<MyObjectBuilder_CubeGrid> gridBuilders) { SetBlueprint(gridBuilders); }
        static void SetBlueprint_projectedGrids(List<MyObjectBuilder_CubeGrid> projectedGrids) { SetBlueprint(projectedGrids); }
        static void SetBlueprint_grids(List<MyObjectBuilder_CubeGrid> grids) { SetBlueprint(grids); }

        static void SetBlueprint(List<MyObjectBuilder_CubeGrid> grids)
        {
            try
            {
                var c = C;
                if (c == null || !c.Enabled || !c.ConvertProjections || grids == null) return;
                GridConverter.ConvertAll(grids, "projector blueprint");
            }
            catch (Exception e) { Log.Error(e, "GwConcreteConvert: projector conversion failed; blueprint loads unchanged."); }
        }
    }
}
