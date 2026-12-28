// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection;
using NLog;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Torch.Managers.PatchManager;

namespace GwInfantry.Game
{
    /// <summary>
    /// !npc board: the game's combat AI has a "stand up" step in its fight branches, so seated soldiers jumped out as soon
    /// as an enemy came near. This blocks MyCockpit.RemovePilot for soldiers under a board order, unless the plugin itself
    /// gets them out (any other order, !npc exit) or the seat is breaking, closing or the soldier is dead.
    /// </summary>
    public static class SeatLock
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();

        /// <summary>For a seated character: true when it's a soldier that must stay seated (board order).</summary>
        public static Func<MyCharacter, bool> KeepSeated;

        static readonly HashSet<long> s_allowed = new HashSet<long>();
        public static bool Installed { get; private set; }

        public static void Install(PatchManager pm)
        {
            if (pm == null || Installed) return;
            try
            {
                var m = typeof(MyCockpit).GetMethod("RemovePilot", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
                if (m == null) { Log.Warn("GwInfantry: MyCockpit.RemovePilot not found; boarded soldiers may still jump out in a fight."); return; }
                var ctx = pm.AcquireContext();
                ctx.GetPattern(m).Prefixes.Add(typeof(SeatLock).GetMethod(nameof(RemovePilotPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                Installed = true;
                Log.Info("GwInfantry: boarded soldiers stay seated.");
            }
            catch (Exception e) { Log.Error(e, "GwInfantry: couldn't hook seats; boarded soldiers may jump out in a fight."); }
        }

        /// <summary>Runs <paramref name="a"/> with the seat lock lifted for <paramref name="c"/> (the plugin's own exits).</summary>
        public static void Allow(MyCharacter c, Action a)
        {
            if (c == null) { a(); return; }
            s_allowed.Add(c.EntityId);
            try { a(); }
            finally { s_allowed.Remove(c.EntityId); }
        }

        // false = skip RemovePilot (the soldier stays in the seat).
        static bool RemovePilotPrefix(MyCockpit __instance)
        {
            try
            {
                if (__instance == null || KeepSeated == null) return true;
                var pilot = __instance.Pilot;
                if (pilot == null || pilot.IsDead || pilot.Closed || pilot.MarkedForClose) return true;
                if (s_allowed.Contains(pilot.EntityId)) return true;
                if (__instance.Closed || __instance.MarkedForClose || !__instance.IsFunctional) return true;
                var grid = __instance.CubeGrid;
                if (grid == null || grid.Closed || grid.MarkedForClose) return true;
                return !KeepSeated(pilot);
            }
            catch (Exception e) { Log.Warn(e, "GwInfantry: seat lock check failed"); return true; }
        }
    }
}
