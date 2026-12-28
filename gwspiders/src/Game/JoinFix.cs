// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.AI;
using Sandbox.Game.AI.BehaviorTree;
using Sandbox.Game.World;
using Torch.Managers.PatchManager;
using VRage.Game;

namespace GwSpiders.Game
{
    /// <summary>
    /// Why players get "version mismatch" when joining a server with spiders:
    ///
    /// When a player joins, the server builds a copy of the world for them (MySession.GetCheckpoint with
    /// isClientRequest). The AI session component is not marked server-only, so that copy includes the "brain" of every
    /// bot on the server (MyBotCollection.GetBotsData -> MyAgentBot.GetObjectBuilder -> MyBotMemory.GetObjectBuilder).
    /// A bot left without a behavior tree (a spider or wolf whose tree didn't attach after a restart, or any bot a
    /// plugin touched) throws a NullReferenceException there, and that player gets no world. The game client shows a
    /// world it couldn't get or read as "version mismatch" (MyJoinGameHelper.WorldReceived(null)). Every join fails
    /// the same way until that bot is gone, and a world save at that moment fails too.
    ///
    /// Clients never use bot brains: MyAIComponent.BeforeStart returns at once on a client. So:
    ///  1. A player's copy of the world gets no bot brains at all (also less to send on every join).
    ///  2. The server's own saves write every bot that can be written and skip (and log) one that throws, instead of
    ///     failing the whole save.
    ///  3. Wildlife left without a tree is repaired or removed (SpiderManager.RepairWildlife).
    /// Every hook is optional: if a game update moves a method, that hook logs and stays off; the server keeps running.
    /// </summary>
    public static class JoinFix
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();

        // Set by GetCheckpoint for the checkpoint being built right now (the AI component is only saved from there).
        [ThreadStatic] static bool t_clientCopy;

        public static bool CheckpointHooked { get; private set; }
        public static bool BotsHooked { get; private set; }
        public static bool CleanUpHooked { get; private set; }
        public static int ClientCopies;
        public static int SkippedBots;
        static int s_warned;
        static FieldInfo s_treeField;

        public static void Install(PatchManager pm)
        {
            if (pm == null) { Log.Warn("GwSpiders: no patch manager; join fix is off."); return; }
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            s_treeField = TreeField();

            CheckpointHooked = Hook(pm, "world copy for joining players",
                typeof(MySession).GetMethod("GetCheckpoint", any, null, new[] { typeof(string), typeof(bool) }, null),
                nameof(GetCheckpointPrefix), nameof(GetCheckpointSuffix));

            var getBots = typeof(MyBotCollection).GetMethod("GetBotsData", any);
            BotsHooked = Hook(pm, "bot brains in world saves", getBots, nameof(GetBotsDataPrefix), null);

            CleanUpHooked = Hook(pm, "strip bot brains from joining players' world",
                typeof(MyMultiplayerServerBase).GetMethod("CleanUpData", any),
                nameof(CleanUpDataPrefix), null);

            Log.Info("GwSpiders: join fix " + (BotsHooked && (CheckpointHooked || CleanUpHooked) ? "on" : "PARTLY OFF (see warnings above)") +
                     " (checkpoint " + CheckpointHooked + ", bots " + BotsHooked + ", clean-up " + CleanUpHooked + ")" +
                     (s_treeField == null ? "; tree field not found, trusting tree memory." : "."));
        }

        static bool Hook(PatchManager pm, string what, MethodInfo target, string prefix, string suffix)
        {
            if (target == null) { Log.Warn("GwSpiders: game method for '" + what + "' not found (game update?); that part of the join fix is off."); return false; }
            PatchContext ctx = null;
            try
            {
                ctx = pm.AcquireContext();
                var p = ctx.GetPattern(target);
                if (prefix != null) p.Prefixes.Add(typeof(JoinFix).GetMethod(prefix, BindingFlags.NonPublic | BindingFlags.Static));
                if (suffix != null) p.Suffixes.Add(typeof(JoinFix).GetMethod(suffix, BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                return true;
            }
            catch (Exception e)
            {
                Log.Error(e, "GwSpiders: couldn't hook '" + what + "'; that part of the join fix is off.");
                if (ctx != null) try { pm.FreeContext(ctx); pm.Commit(); } catch (Exception e2) { Log.Error(e2, "GwSpiders: couldn't take the failed hook back out"); }
                return false;
            }
        }

        // ------------------------------------------------------------------ hooks

        // Every checkpoint sets the flag fresh, so a copy that failed half-way can't leave it on for a real save.
        static void GetCheckpointPrefix(bool isClientRequest) { t_clientCopy = isClientRequest; }
        static void GetCheckpointSuffix() { t_clientCopy = false; }

        // false = the game's own GetBotsData is skipped.
        static bool GetBotsDataPrefix(MyBotCollection __instance, List<MyObjectBuilder_AIComponent.BotData> botDataList, MyObjectBuilder_AIComponent ob)
        {
            try
            {
                if (ob.BotBrains == null) ob.BotBrains = new List<MyObjectBuilder_AIComponent.BotData>();
                if (t_clientCopy)
                {
                    ClientCopies++;
                    return false; // a joining player's copy: no bot brains (clients ignore them)
                }
                foreach (var kv in __instance.BotsDictionary)
                {
                    MyObjectBuilder_Bot brain;
                    try { brain = kv.Value.GetObjectBuilder(); }
                    catch (Exception e)
                    {
                        SkippedBots++;
                        if (s_warned++ < 10)
                            Log.Warn("GwSpiders: bot " + kv.Key + " (" + Describe(kv.Value) + ") couldn't be written to the save and was left out: " + e.GetType().Name + ". The game would have failed the whole save here.");
                        continue;
                    }
                    if (brain == null) continue;
                    var data = new MyObjectBuilder_AIComponent.BotData { BotBrain = brain, PlayerHandle = kv.Key };
                    if (botDataList != null && !ReferenceEquals(botDataList, ob.BotBrains)) botDataList.Add(data);
                    ob.BotBrains.Add(data);
                }
                return false;
            }
            catch (Exception e)
            {
                Log.Warn(e, "GwSpiders: bot save hook failed; using the game's own code for this save.");
                return true;
            }
        }

        static void CleanUpDataPrefix(MyObjectBuilder_World worldData)
        {
            try
            {
                var comps = worldData?.Checkpoint?.SessionComponents;
                if (comps == null) return;
                foreach (var c in comps)
                {
                    var ai = c as MyObjectBuilder_AIComponent;
                    if (ai != null && ai.BotBrains != null && ai.BotBrains.Count > 0) ai.BotBrains = new List<MyObjectBuilder_AIComponent.BotData>();
                }
            }
            catch (Exception) { /* never break a join */ }
        }

        // ------------------------------------------------------------------ helpers

        public static string Describe(IMyBot bot)
        {
            try { return bot?.BotDefinition?.Id.SubtypeName ?? "unknown"; } catch { return "unknown"; }
        }

        static FieldInfo TreeField()
        {
            try
            {
                const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                var named = typeof(MyBotMemory).GetField("m_behaviorTree", all);
                if (named != null && typeof(MyBehaviorTree).IsAssignableFrom(named.FieldType)) return named;
                foreach (var f in typeof(MyBotMemory).GetFields(all))
                    if (typeof(MyBehaviorTree).IsAssignableFrom(f.FieldType)) return f;
            }
            catch (Exception e) { Log.Warn(e, "GwSpiders: couldn't look up the bot memory's tree field"); }
            return null;
        }

        /// <summary>True when the bot really runs a behavior tree (what MyBotMemory.GetObjectBuilder needs).</summary>
        public static bool HasTree(IMyBot bot)
        {
            var mem = bot?.BotMemory;
            if (mem == null || mem.CurrentTreeBotMemory == null) return false;
            if (s_treeField == null) s_treeField = TreeField();
            if (s_treeField == null) return true;
            try { return s_treeField.GetValue(mem) != null; }
            catch { return true; }
        }
    }
}
