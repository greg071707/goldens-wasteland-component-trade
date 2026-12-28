// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection;
using NLog;
using Sandbox.Game.AI;
using Sandbox.Game.AI.BehaviorTree;
using Torch.Managers.PatchManager;
using VRage.Game;

namespace GwInfantry.Game
{
    /// <summary>
    /// A soldier loaded from the world save names our behavior tree before the plugin has installed it, and the game
    /// then leaves that bot with no tree. MyBotMemory.GetObjectBuilder throws on a bot with no tree, and it runs for every
    /// bot on every world save and every player's world download. On Dec 6 that stopped every join for about 90 s after
    /// each restart with soldiers out (14:49 and 15:17 server time), and a world save in that window would have failed too.
    /// This prefix writes an empty bot memory for such a bot instead of throwing. The plugin puts the soldier back on its
    /// tree on the next tick; a bot saved this way just starts with fresh memory.
    /// </summary>
    public static class BotSaveGuard
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        static FieldInfo s_treeField;
        static int s_warned;
        public static bool Installed { get; private set; }

        public static void Install(PatchManager pm)
        {
            if (s_treeField == null) s_treeField = TreeField();
            if (pm == null || Installed) return;
            PatchContext ctx = null;
            try
            {
                var m = typeof(MyBotMemory).GetMethod("GetObjectBuilder", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
                if (m == null || m.ReturnType != typeof(MyObjectBuilder_BotMemory)) { Log.Warn("GwInfantry: MyBotMemory.GetObjectBuilder not found; a soldier without a behavior tree may still break world downloads."); return; }
                ctx = pm.AcquireContext();
                ctx.GetPattern(m).Prefixes.Add(typeof(BotSaveGuard).GetMethod(nameof(GetObjectBuilderPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                Installed = true;
                Log.Info("GwInfantry: bots without a behavior tree can't break world saves or downloads" + (s_treeField == null ? " (tree field not found: checking tree memory only)." : "."));
            }
            catch (Exception e)
            {
                Log.Error(e, "GwInfantry: couldn't hook bot saving; a soldier without a behavior tree may still break world downloads.");
                // Take the failed patch back out, so later commits (ours and other plugins') don't trip over it.
                if (ctx != null) try { pm.FreeContext(ctx); pm.Commit(); } catch (Exception e2) { Log.Error(e2, "GwInfantry: couldn't remove the failed bot-saving patch"); }
            }
        }

        /// <summary>MyBotMemory's private field holding the bot's behavior tree (null while the bot has none).</summary>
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
            catch (Exception e) { Log.Warn(e, "GwInfantry: couldn't look up the bot memory's tree field"); }
            return null;
        }

        /// <summary>
        /// True when the bot really runs a behavior tree: it has tree memory and the tree itself (what GetObjectBuilder needs).
        /// The tree's name alone is not enough: a bot loaded from a save still reports the tree name it was saved with.
        /// </summary>
        public static bool HasTree(MyBotMemory mem)
        {
            if (mem == null || mem.CurrentTreeBotMemory == null) return false;
            if (s_treeField == null) s_treeField = TreeField();
            if (s_treeField == null) return true; // can't tell; trust the tree memory
            try { return s_treeField.GetValue(mem) != null; }
            catch { return true; }
        }

        // false = skip the game's GetObjectBuilder (it would throw) and save an empty memory instead.
        static bool GetObjectBuilderPrefix(MyBotMemory __instance, ref MyObjectBuilder_BotMemory __result)
        {
            try
            {
                if (__instance == null || HasTree(__instance)) return true;
                __result = new MyObjectBuilder_BotMemory { LastRunningNodeIndex = -1, NewPath = new List<int>(), OldPath = new List<int>() };
                if (s_warned < 5)
                {
                    s_warned++;
                    Log.Warn("GwInfantry: saved an empty memory for a bot with no behavior tree (the game would have thrown here and failed a world save or a player's world download).");
                }
                return false;
            }
            catch (Exception e) { Log.Warn(e, "GwInfantry: bot save guard failed"); return true; }
        }
    }
}
