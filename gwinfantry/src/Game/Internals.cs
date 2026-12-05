using System;
using System.Collections.Generic;
using System.Reflection;
using NLog;
using Sandbox.Definitions;
using Sandbox.Game.AI;
using Sandbox.Game.AI.BehaviorTree;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.World;
using VRage.Game;
using VRage.Game.Entity;
using VRage.ObjectBuilders;
using VRage.ObjectBuilders.Private;
using VRageMath;

namespace GwInfantry.Game
{
    /// <summary>
    /// Every call into game internals (anything that is not the public mod API) lives here, each guarded.
    /// When a game update breaks one, that one feature stops with a log line; the server keeps running.
    /// </summary>
    public static class Internals
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        static readonly HashSet<string> s_failed = new HashSet<string>();

        public const string TreeName = "GwInfantryBehavior";
        const string SourceTree = "CombatBehavior";
        // Branches of CombatBehavior that move the bot on their own when it has nothing to fight;
        // removed so the plugin's orders are the only thing moving an idle soldier.
        static readonly string[] PrunedBranches = { "Idle", "Patrol", "GreetNeutral" };

        public static bool TreeInstalled { get; private set; }

        static bool Guard(string what, Action a)
        {
            if (s_failed.Contains(what)) return false;
            try { a(); return true; }
            catch (Exception e)
            {
                s_failed.Add(what);
                Log.Error(e, "GwInfantry: '" + what + "' failed and is now switched off until restart (game update?).");
                return false;
            }
        }

        static T Guard<T>(string what, Func<T> f, T fallback)
        {
            if (s_failed.Contains(what)) return fallback;
            try { return f(); }
            catch (Exception e)
            {
                s_failed.Add(what);
                Log.Error(e, "GwInfantry: '" + what + "' failed and is now switched off until restart (game update?).");
                return fallback;
            }
        }

        public static string FailedList() { return s_failed.Count == 0 ? "none" : string.Join(", ", s_failed); }

        /// <summary>Builds GwInfantryBehavior: a copy of the game's CombatBehavior without its idle wandering.</summary>
        public static void InstallTree()
        {
            if (TreeInstalled) return;
            Guard("install behavior tree", () =>
            {
                var trees = MyAIComponent.Static.BehaviorTrees;
                MyBehaviorTree existing;
                if (trees.TryGetBehaviorTreeByName(TreeName, out existing)) { TreeInstalled = true; return; }
                var typeId = new MyObjectBuilderType(typeof(MyObjectBuilder_BehaviorTreeDefinition));
                var src = MyDefinitionManager.Static.GetBehaviorDefinition(new MyDefinitionId(typeId, SourceTree));
                if (src == null) throw new InvalidOperationException("CombatBehavior definition not found");
                var first = (MyObjectBuilder_BehaviorTreeNode)MyObjectBuilderSerializer.Clone(src.FirstNode);
                int removed = Prune(first);
                var def = new MyBehaviorDefinition
                {
                    Id = new MyDefinitionId(typeId, TreeName),
                    FirstNode = first,
                    Behavior = src.Behavior,
                    ResetMemoryOnNodeExit = src.ResetMemoryOnNodeExit,
                    PreemptOnTakeover = src.PreemptOnTakeover,
                };
                var build = typeof(MyBehaviorTreeCollection).GetMethod("BuildBehaviorTree", BindingFlags.Instance | BindingFlags.NonPublic);
                build.Invoke(trees, new object[] { def });
                if (!trees.TryGetBehaviorTreeByName(TreeName, out existing)) throw new InvalidOperationException("tree not registered");
                TreeInstalled = true;
                Log.Info("GwInfantry: behavior tree installed (" + removed + " idle branches removed).");
            });
        }

        static int Prune(MyObjectBuilder_BehaviorTreeNode node)
        {
            var ctl = node as MyObjectBuilder_BehaviorControlBaseNode;
            if (ctl == null || ctl.BTNodes == null) return 0;
            int removed = 0;
            var keep = new List<MyObjectBuilder_BehaviorTreeNode>();
            foreach (var child in ctl.BTNodes)
            {
                var c = child as MyObjectBuilder_BehaviorControlBaseNode;
                if (c != null && Array.IndexOf(PrunedBranches, c.Name) >= 0) { removed++; continue; }
                removed += Prune(child);
                keep.Add(child);
            }
            ctl.BTNodes = keep.ToArray();
            return removed;
        }

        public static MyAgentBot GetBot(MyCharacter c)
        {
            return c == null ? null : c.BotLogic as MyAgentBot;
        }

        static readonly HashSet<long> s_assigned = new HashSet<long>();

        /// <summary>
        /// Puts the soldier on GwInfantryBehavior. Cheap after the first success; call it every tick, because a freshly
        /// spawned bot may not be registered yet, and a bot loaded from a save names our tree before it exists
        /// (the game then leaves it with no tree, which ChangeBehaviorTree alone would not fix).
        /// </summary>
        public static bool UseInfantryTree(MyCharacter c)
        {
            if (c == null || !TreeInstalled) return false;
            if (s_assigned.Contains(c.EntityId)) return true;
            return Guard("assign behavior tree", () =>
            {
                var bot = GetBot(c);
                if (bot == null || bot.BotMemory == null) return false;
                var trees = MyAIComponent.Static.BehaviorTrees;
                trees.RemoveBot(bot);
                bot.BotMemory.UnassignCurrentBehaviorTree();
                if (!trees.AssignBotToBehaviorTree(TreeName, bot)) return false;
                s_assigned.Add(c.EntityId);
                return true;
            }, false);
        }

        public static void Forget(long characterEntityId) { s_assigned.Remove(characterEntityId); }

        /// <summary>The bot's player id (used to remove it from the game's AI), or null when it can't be read.</summary>
        public static MyPlayer.PlayerId? BotId(MyCharacter c)
        {
            if (c == null) return null;
            return Guard<MyPlayer.PlayerId?>("read bot id", () =>
            {
                var bot = GetBot(c);
                if (bot == null || bot.Player == null) return null;
                return bot.Player.Id;
            }, null);
        }

        /// <summary>
        /// Takes a bot out of the game's AI. Without this, a soldier whose body is closed or killed stays a bot with no
        /// body, which the game may respawn on its own (a free, uncontrolled soldier) and which keeps counting toward the
        /// world's bot limit. With <paramref name="removeCharacter"/> the game also closes the body (not while it sits in
        /// a cryo pod). The removal runs at the end of the current game frame.
        /// </summary>
        public static bool RemoveBot(MyPlayer.PlayerId? id, bool removeCharacter)
        {
            if (!id.HasValue || id.Value.SerialId == 0) return false; // serial 0 is a real player, never a bot
            return Guard("remove bot", () =>
            {
                MyAIComponent.Static.RemoveBot(id.Value, removeCharacter);
                return true;
            }, false);
        }

        /// <summary>Takes the soldier's AI away (used in cryo) so it can't wake up and guard an offline base.</summary>
        public static void Suspend(MyCharacter c)
        {
            if (c == null) return;
            s_assigned.Remove(c.EntityId);
            Guard("suspend bot AI", () =>
            {
                var bot = GetBot(c);
                if (bot == null || bot.BotMemory == null) return;
                MyAIComponent.Static.BehaviorTrees.RemoveBot(bot);
                bot.BotMemory.UnassignCurrentBehaviorTree();
            });
        }

        /// <summary>Characters of bots saved with our tree name whose entity id is not in <paramref name="known"/> (left over after a crash rollback).</summary>
        public static List<MyCharacter> OrphanSoldiers(HashSet<long> known)
        {
            return Guard("find orphan soldiers", () =>
            {
                var list = new List<MyCharacter>();
                var trees = MyAIComponent.Static.BehaviorTrees;
                foreach (var b in MyAIComponent.Static.Bots.BotsDictionary.Values)
                {
                    var ab = b as MyAgentBot;
                    if (ab == null || ab.AgentEntity == null) continue;
                    if (trees.GetBehaviorName(ab) != TreeName) continue;
                    if (!known.Contains(ab.AgentEntity.EntityId)) list.Add(ab.AgentEntity);
                }
                return list;
            }, new List<MyCharacter>());
        }

        public static bool HasTarget(MyCharacter c)
        {
            return Guard("read bot target", () =>
            {
                var bot = GetBot(c);
                return bot != null && bot.AgentLogic != null && bot.AgentLogic.AiTarget != null && bot.AgentLogic.AiTarget.HasTarget();
            }, false);
        }

        public static void ClearTarget(MyCharacter c)
        {
            Guard("clear bot target", () =>
            {
                var bot = GetBot(c);
                if (bot != null && bot.AgentLogic != null && bot.AgentLogic.AiTarget != null) bot.AgentLogic.AiTarget.UnsetTarget();
            });
        }

        /// <summary>Points the bot at a character to fight (used for attack orders and provoked neutrals).</summary>
        public static bool SetTarget(MyCharacter c, MyCharacter target)
        {
            return Guard("set bot target", () =>
            {
                var bot = GetBot(c);
                if (bot == null || bot.AgentLogic == null || bot.AgentLogic.AiTarget == null || target == null) return false;
                var mem = new MyBBMemoryTarget();
                MyBBMemoryTarget.SetTargetEntity(ref mem, MyAiTargetEnum.CHARACTER, target.EntityId);
                return bot.AgentLogic.AiTarget.SetTargetFromMemory(mem);
            }, false);
        }

        public static void Goto(MyCharacter c, Vector3D pos, float radius, MyEntity relativeTo)
        {
            Guard("bot navigation", () =>
            {
                var bot = GetBot(c);
                if (bot != null && bot.Navigation != null) bot.Navigation.Goto(pos, radius, relativeTo);
            });
        }

        public static void Stop(MyCharacter c)
        {
            Guard("bot navigation stop", () =>
            {
                var bot = GetBot(c);
                if (bot != null && bot.Navigation != null && bot.Navigation.Navigating) bot.Navigation.Stop();
            });
        }

        public static bool IsNavigating(MyCharacter c)
        {
            return Guard("bot navigation state", () =>
            {
                var bot = GetBot(c);
                return bot != null && bot.Navigation != null && bot.Navigation.Navigating;
            }, false);
        }

        /// <summary>
        /// A spot near <paramref name="probe"/> where a sphere of <paramref name="radius"/> touches no grid, character or
        /// rock; null when there is none within a few metres. If the check itself breaks, returns the probe unchanged.
        /// </summary>
        public static Vector3D? FreeSpot(Vector3D probe, float radius)
        {
            if (s_failed.Contains("find free spot")) return probe;
            Vector3D? result = probe;
            Guard("find free spot", () => { result = MyEntities.FindFreePlace(probe, radius, 20, 5, 0.5f); });
            return result;
        }

        public static bool Seat(MyCockpit seat, MyCharacter c)
        {
            return Guard("seat bot", () =>
            {
                if (seat.Pilot != null) return false;
                seat.AttachPilot(c, 0, storeOriginalPilotWorld: false);
                return c.Parent == seat;
            }, false);
        }

        public static void Unseat(MyCharacter c)
        {
            Guard("unseat bot", () =>
            {
                var seat = c.Parent as MyCockpit;
                if (seat != null) seat.RemovePilot();
            });
        }
    }
}
