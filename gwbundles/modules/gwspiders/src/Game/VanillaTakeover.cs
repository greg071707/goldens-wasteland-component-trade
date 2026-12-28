// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Reflection;
using NLog;
using Sandbox.Definitions;
using Sandbox.Game.AI;
using Torch.Managers.PatchManager;
using VRage.Game;
using VRageMath;

namespace GwSpiders.Game
{
    /// <summary>
    /// Lets the planet mod spawn spiders on its own (its AnimalSpawnInfo plus the world's Enable spiders setting), and
    /// switches that off while GwSpiders runs, so the plugin's spawns, nests and raids are the only spiders.
    ///
    /// The world setting is left alone on purpose: take the plugin out and the planet's own spiders come back with no
    /// change to the world. Instead, every game path that spawns a spider through MyAIComponent.SpawnNewBot (the planet
    /// fauna spawner, planet environment bot spawners, scripted spawns) is refused for spider definitions.
    /// GwSpiders spawns through the NPC spawner (SpawnNewBotSync), which this doesn't touch. Wolves are left alone.
    /// </summary>
    public static class VanillaTakeover
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public static bool Installed { get; private set; }
        /// <summary>Read on every call, so !spiders reload and the config switch take effect without a restart.</summary>
        public static Func<bool> Active = () => true;
        public static int Blocked;

        public static void Install(PatchManager pm)
        {
            if (pm == null || Installed) return;
            var m = typeof(MyAIComponent).GetMethod("SpawnNewBot", BindingFlags.Public | BindingFlags.Instance, null,
                new[] { typeof(MyAgentDefinition), typeof(Vector3D), typeof(bool), typeof(bool), typeof(Vector3?), typeof(Vector3?), typeof(string) }, null);
            if (m == null || m.ReturnType != typeof(int))
            {
                Log.Warn("GwSpiders: MyAIComponent.SpawnNewBot not found (game update?); the planet's own spiders can't be switched off. Turn Enable spiders off in the world settings instead.");
                return;
            }
            PatchContext ctx = null;
            try
            {
                ctx = pm.AcquireContext();
                ctx.GetPattern(m).Prefixes.Add(typeof(VanillaTakeover).GetMethod(nameof(SpawnNewBotPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                Installed = true;
                Log.Info("GwSpiders: the planet's own spider spawns are off while GwSpiders runs (world setting unchanged).");
            }
            catch (Exception e)
            {
                Log.Error(e, "GwSpiders: couldn't hook the game's spider spawns; turn Enable spiders off in the world settings instead.");
                if (ctx != null) try { pm.FreeContext(ctx); pm.Commit(); } catch (Exception e2) { Log.Error(e2, "GwSpiders: couldn't take the failed hook back out"); }
            }
        }

        // false = the game's SpawnNewBot is skipped and returns 0 (no bot).
        static bool SpawnNewBotPrefix(MyAgentDefinition agentDefinition, ref int __result)
        {
            try
            {
                if (agentDefinition == null || agentDefinition.WildlifeCategory != MyWildlifeCategory.Spider || !Active()) return true;
                Blocked++;
                __result = 0;
                return false;
            }
            catch (Exception) { return true; }
        }
    }
}
