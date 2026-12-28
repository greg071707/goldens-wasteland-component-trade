// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection;
using NLog;
using Sandbox.Definitions;
using Sandbox.Game.AI;
using Sandbox.Game.AI.BehaviorTree;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.World;
using VRage.Game;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using Sandbox.Game.Weapons;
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
        // Branches of CombatBehavior that move the bot on their own instead of fighting what it can see. Removed so the
        // plugin's orders are the only thing moving a soldier that isn't shooting:
        //   Idle          sits in a "home seat" (cryo pods, cockpits) and wanders around its spawn point (the med room)
        //   Alerted       after a gunshot or hit, walks off to seek, guard and patrol the spot
        //   TurretThreat  takes cover near its spawn point when a turret is around
        //   GridWatch     stands still watching a hostile ship
        //   GreetNeutral, TargetLostBark  chat lines only
        // Kept: Engage (shoot or chase a target), SeatedTarget, AggroOnSight (hostiles within 120 m).
        //   Chase         runs after a target; the plugin moves soldiers toward targets itself so followers stay with you
        static readonly string[] PrunedBranches = { "Idle", "Patrol", "GreetNeutral", "Alerted", "TargetLostBark", "GridWatch", "TurretThreat", "Chase" };
        // Actions removed wherever they appear: the squad chatter players see in chat.
        static readonly string[] PrunedActions = { "SayChatMessage", "SetChatTag" };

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
                // Our own copy: the game's serializer-based Clone throws on behavior tree parameters
                // ("Unexpected sub-type ...MemType"), which is why 1.0/1.1 never installed this tree.
                s_toleranceChanged = 0;
                var first = CopyControlNodes(src.FirstNode);
                int removed = Prune(first);
                var kept = new List<string>();
                ListBranches(first, kept, 0);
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
                Log.Info("GwInfantry: behavior tree installed (" + removed + " branches/chat actions removed; kept: " + string.Join(", ", kept) + ").");
                if (s_toleranceChanged > 0) Log.Info("GwInfantry: aim tolerance " + AimToleranceDeg + " deg, hunt radius " + HuntRadius + " m (" + s_toleranceChanged + " actions changed).");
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
                var a = child as MyObjectBuilder_BehaviorTreeActionNode;
                if (a != null && Array.IndexOf(PrunedActions, a.ActionName) >= 0) { removed++; continue; }
                removed += Prune(child);
                keep.Add(child);
            }
            if (keep.Count == 0) keep.AddRange(ctl.BTNodes); // never leave an empty sequence/selector
            ctl.BTNodes = keep.ToArray();
            return removed;
        }

        static readonly MethodInfo s_memberwiseClone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// Copies the tree's sequence/selector nodes (the only ones Prune changes, by giving them new child arrays) so the
        /// game's own CombatBehavior definition is never modified. Action and decorator nodes are shared, unchanged.
        /// </summary>
        static MyObjectBuilder_BehaviorTreeNode CopyControlNodes(MyObjectBuilder_BehaviorTreeNode node)
        {
            var act = node as MyObjectBuilder_BehaviorTreeActionNode;
            if (act != null) return WithAimTolerance(act);
            var ctl = node as MyObjectBuilder_BehaviorControlBaseNode;
            if (ctl == null) return node;
            var copy = (MyObjectBuilder_BehaviorControlBaseNode)s_memberwiseClone.Invoke(ctl, null);
            if (ctl.BTNodes != null)
            {
                copy.BTNodes = new MyObjectBuilder_BehaviorTreeNode[ctl.BTNodes.Length];
                for (int i = 0; i < ctl.BTNodes.Length; i++) copy.BTNodes[i] = CopyControlNodes(ctl.BTNodes[i]);
            }
            return copy;
        }

        /// <summary>Aim tolerance (degrees) written into our tree's ShootTarget/HoverAndShootTarget; 0 = keep the game's.</summary>
        public static float AimToleranceDeg;
        static int s_toleranceChanged;

        /// <summary>
        /// Copies a ShootTarget / HoverAndShootTarget node with its first float parameter (aimToleranceDeg) set to
        /// AimToleranceDeg. The game's node and parameter objects are cloned, never changed. Other nodes pass through.
        /// </summary>
        /// <summary>
        /// huntRadius (2nd float of IsTargetSeenRecently) is raised to this: a target that slips out of sight farther
        /// away than it is dropped for good, which dropped far targets picked by hostile mode after 2 s.
        /// </summary>
        public static float HuntRadius;

        static MyObjectBuilder_BehaviorTreeNode WithAimTolerance(MyObjectBuilder_BehaviorTreeActionNode act)
        {
            if (act.Parameters == null) return act;
            if (act.ActionName == "IsTargetSeenRecently" && HuntRadius > 0)
            {
                int n = 0;
                for (int i = 0; i < act.Parameters.Length; i++)
                {
                    var f = act.Parameters[i] as MyObjectBuilder_BehaviorTreeActionNode.FloatType;
                    if (f == null || ++n != 2) continue;
                    if (f.FloatValue >= HuntRadius) return act;
                    var copy = (MyObjectBuilder_BehaviorTreeActionNode)s_memberwiseClone.Invoke(act, null);
                    copy.Parameters = (MyObjectBuilder_BehaviorTreeActionNode.TypeValue[])act.Parameters.Clone();
                    var nf = (MyObjectBuilder_BehaviorTreeActionNode.FloatType)s_memberwiseClone.Invoke(f, null);
                    nf.FloatValue = HuntRadius;
                    copy.Parameters[i] = nf;
                    s_toleranceChanged++;
                    return copy;
                }
                return act;
            }
            if (AimToleranceDeg <= 0) return act;
            if (act.ActionName != "ShootTarget" && act.ActionName != "HoverAndShootTarget") return act;
            for (int i = 0; i < act.Parameters.Length; i++)
            {
                var f = act.Parameters[i] as MyObjectBuilder_BehaviorTreeActionNode.FloatType;
                if (f == null) continue;
                var copy = (MyObjectBuilder_BehaviorTreeActionNode)s_memberwiseClone.Invoke(act, null);
                copy.Parameters = (MyObjectBuilder_BehaviorTreeActionNode.TypeValue[])act.Parameters.Clone();
                var nf = (MyObjectBuilder_BehaviorTreeActionNode.FloatType)s_memberwiseClone.Invoke(f, null);
                nf.FloatValue = Math.Min(f.FloatValue, AimToleranceDeg);
                copy.Parameters[i] = nf;
                s_toleranceChanged++;
                return copy;
            }
            return act;
        }

        /// <summary>Names of the branches two levels down (the combat mode selector's choices), for the start-up log.</summary>
        static void ListBranches(MyObjectBuilder_BehaviorTreeNode node, List<string> names, int depth)
        {
            var ctl = node as MyObjectBuilder_BehaviorControlBaseNode;
            if (ctl == null || ctl.BTNodes == null) return;
            foreach (var child in ctl.BTNodes)
            {
                var c = child as MyObjectBuilder_BehaviorControlBaseNode;
                if (c == null) continue;
                if (depth == 1 && !string.IsNullOrEmpty(c.Name)) names.Add(c.Name);
                else if (depth < 1) ListBranches(child, names, depth + 1);
            }
        }

        public static MyAgentBot GetBot(MyCharacter c)
        {
            return c == null ? null : c.BotLogic as MyAgentBot;
        }

        static readonly HashSet<long> s_assigned = new HashSet<long>();
        static readonly Dictionary<long, DateTime> s_reassigned = new Dictionary<long, DateTime>();

        /// <summary>
        /// Puts the soldier on GwInfantryBehavior. Cheap after the first success; call it every tick, because a freshly
        /// spawned bot may not be registered yet, and a bot loaded from a save names our tree before it exists
        /// (the game then leaves it with no tree, which ChangeBehaviorTree alone would not fix).
        /// </summary>
        public static bool UseInfantryTree(MyCharacter c)
        {
            if (c == null || !TreeInstalled) return false;
            return Guard("assign behavior tree", () =>
            {
                var bot = GetBot(c);
                if (bot == null || bot.BotMemory == null) return false;
                var trees = MyAIComponent.Static.BehaviorTrees;
                // Checked every tick, not just once: the game can put a newly added bot back on its default tree
                // after we switched it, and the soldier then idles, wanders and chats like a station NPC.
                // The name alone is not enough: a soldier that was in cryo (Suspend) still carries our tree's name but has
                // no tree memory, and the game skips it, so it would stand there for good. Re-assign in that case.
                // 1.11.9: a bot loaded from the world save also carries our tree's name and its saved tree memory, but no
                // tree (the game loads it before the plugin installs the tree), so check for the tree itself.
                if (trees.GetBehaviorName(bot) == TreeName && BotSaveGuard.HasTree(bot.BotMemory)) { s_assigned.Add(c.EntityId); return true; }
                // Never more than one re-assign per soldier per 10 s: a check that keeps failing must not wipe its memory every tick.
                DateTime last;
                var now = DateTime.UtcNow;
                if (s_reassigned.TryGetValue(c.EntityId, out last) && (now - last).TotalSeconds < 10) return false;
                bool again = s_assigned.Remove(c.EntityId);
                trees.RemoveBot(bot);
                bot.BotMemory.UnassignCurrentBehaviorTree();
                if (!trees.AssignBotToBehaviorTree(TreeName, bot)) return false;
                s_assigned.Add(c.EntityId);
                s_reassigned[c.EntityId] = now;
                if (again) Log.Info("GwInfantry: " + c.DisplayName + " had been put back on the game's own AI; switched it to " + TreeName + " again.");
                return true;
            }, false);
        }

        /// <summary>The behavior tree a soldier is running, for !npc admin list.</summary>
        public static string TreeOf(MyCharacter c)
        {
            return Guard("read bot tree", () =>
            {
                var bot = GetBot(c);
                return bot == null ? "no bot" : (MyAIComponent.Static.BehaviorTrees.GetBehaviorName(bot) ?? "none");
            }, "?");
        }

        /// <summary>Makes the soldier look where it walks (after a fight it keeps aiming at the last target and strafes).</summary>
        public static void AimWithMovement(MyCharacter c)
        {
            Guard("bot aim with movement", () =>
            {
                var bot = GetBot(c);
                if (bot != null && bot.Navigation != null) bot.Navigation.AimWithMovement();
            });
        }

        public static void Forget(long characterEntityId) { s_assigned.Remove(characterEntityId); s_reassigned.Remove(characterEntityId); }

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

        /// <summary>Points the bot at a block (hostile mode against enemy grids).</summary>
        public static bool SetTargetBlock(MyCharacter c, MySlimBlock block)
        {
            return Guard("set bot block target", () =>
            {
                var bot = GetBot(c);
                if (bot == null || bot.AgentLogic == null || bot.AgentLogic.AiTarget == null || block == null) return false;
                bot.AgentLogic.AiTarget.SetTargetBlock(block);
                return bot.AgentLogic.AiTarget.HasTarget();
            }, false);
        }

        /// <summary>The character the bot is fighting, if its target is a (living) character.</summary>
        public static MyCharacter TargetCharacter(MyCharacter c)
        {
            return Guard("read bot target", () =>
            {
                var bot = GetBot(c);
                if (bot == null || bot.AgentLogic == null || bot.AgentLogic.AiTarget == null || !bot.AgentLogic.AiTarget.HasTarget()) return null;
                var t = bot.AgentLogic.AiTarget.TargetEntity as MyCharacter;
                return t == null || t.IsDead || t.Closed ? null : t;
            }, (MyCharacter)null);
        }

        /// <summary>Velocity of whatever is at <paramref name="pos"/> on <paramref name="e"/> (spinning grids included); zero if unknown.</summary>
        public static Vector3 VelocityAt(MyEntity e, Vector3D pos)
        {
            if (e == null || e.Physics == null) return Vector3.Zero;
            return Guard("read velocity", () => e.Physics.GetVelocityAtPoint(pos), e.Physics.LinearVelocity);
        }

        /// <summary>Where the bot's current target is, if it has one.</summary>
        public static bool TargetPosition(MyCharacter c, out Vector3D pos)
        {
            Vector3D result = Vector3D.Zero;
            bool ok = Guard("read bot target position", () =>
            {
                var bot = GetBot(c);
                if (bot == null || bot.AgentLogic == null || bot.AgentLogic.AiTarget == null || !bot.AgentLogic.AiTarget.HasTarget()) return false;
                result = bot.AgentLogic.AiTarget.GetTargetPosition(c.PositionComp.GetPosition());
                return true;
            }, false);
            pos = result;
            return ok;
        }

        /// <summary>The world's bot limit and how many bots exist now (all kinds). Null when unknown.</summary>
        public static KeyValuePair<int, int>? BotRoom()
        {
            return Guard<KeyValuePair<int, int>?>("read bot limit", () =>
            {
                int limit = MySession.Static.Settings.TotalBotLimit;
                return new KeyValuePair<int, int>(limit, limit - MyAIComponent.Static.GetAvailableUncontrolledBotsCount());
            }, null);
        }

        /// <summary>Changes the world's bot limit (the game keeps it in the world settings, saved with the world).</summary>
        public static bool SetWorldBotLimit(int limit)
        {
            if (limit <= 0) return false;
            return Guard("set world bot limit", () =>
            {
                MySession.Static.Settings.TotalBotLimit = (short)Math.Min(limit, short.MaxValue);
                return true;
            }, false);
        }

        static PropertyInfo s_wantsCrouch;

        /// <summary>Crouches or stands the soldier up (the game only stands it up where there's headroom).</summary>
        public static void SetCrouch(MyCharacter c, bool crouch)
        {
            Guard("bot crouch", () =>
            {
                if (s_wantsCrouch == null) s_wantsCrouch = typeof(MyCharacter).GetProperty("WantsCrouch", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                bool wants = s_wantsCrouch != null ? (bool)s_wantsCrouch.GetValue(c) : c.IsCrouching;
                if (wants != crouch) c.Crouch();
            });
        }

        /// <summary>True when the soldier's body is driven by its bot (directly, or through the seat it sits in).</summary>
        public static bool BodyHasBot(MyCharacter c, MyPlayer.PlayerId? id)
        {
            if (c == null) return false;
            return Guard("check bot body", () =>
            {
                if (!id.HasValue) return false;
                var player = MySession.Static.Players.GetPlayerById(id.Value);
                if (player == null || player.Controller == null) return false;
                var ce = player.Controller.ControlledEntity;
                if (ReferenceEquals(ce, c)) return true;
                return c.Parent != null && ReferenceEquals(ce, c.Parent);
            }, true); // if the check itself breaks, never replace bodies
        }

        /// <summary>Switches the soldier's jetpack off (the bot's pathing likes to fly over obstacles it could walk round).</summary>
        public static void JetpackOff(MyCharacter c)
        {
            Guard("jetpack off", () =>
            {
                var jp = c.JetpackComp;
                if (jp != null && jp.TurnedOn) jp.TurnOnJetpack(false);
            });
        }

        public static bool JetpackOn(MyCharacter c)
        {
            return Guard("read jetpack", () => c.JetpackComp != null && c.JetpackComp.TurnedOn, false);
        }

        /// <summary>Turns a standing soldier to look at a point (used to face the way the formation faces).</summary>
        /// <summary>Pulls the trigger (held until StopShooting). Used for enemy grids, which the game's combat AI won't shoot.</summary>
        public static void StartShooting(MyCharacter c)
        {
            Guard("start shooting", () => { if (!c.IsShooting(MyShootActionEnum.PrimaryAction)) c.BeginShoot(MyShootActionEnum.PrimaryAction); });
        }

        public static void StopShooting(MyCharacter c)
        {
            Guard("stop shooting", () => { if (c.IsShooting(MyShootActionEnum.PrimaryAction)) c.EndShoot(MyShootActionEnum.PrimaryAction); });
        }

        /// <summary>Hand item id of the gun in the soldier's hands (several items, e.g. a mod's and vanilla's, can share one), or null.</summary>
        public static MyDefinitionId? HeldHandId(MyCharacter c)
        {
            if (c == null || c.CurrentWeapon == null) return null;
            var g = c.CurrentWeapon as Sandbox.Game.Weapons.MyAutomaticRifleGun;
            if (g != null) return Guard("read held hand item", () => (MyDefinitionId?)g.DefinitionId, (MyDefinitionId?)null);
            // Other hand-gun classes (some modded guns): go through the physical item.
            var item = HeldItemId(c);
            return item == null ? (MyDefinitionId?)null : Guard("read held hand item", () => (MyDefinitionId?)HandIdOf(item), (MyDefinitionId?)null);
        }

        /// <summary>Hand item id a physical gun item is drawn as.</summary>
        public static MyDefinitionId HandIdOf(string gunItemId)
        {
            var phys = World.DefId(gunItemId);
            var hand = MyDefinitionManager.Static.TryGetHandItemForPhysicalItem(phys);
            return hand != null ? hand.Id : phys;
        }

        /// <summary>True when the soldier has this gun item (or one drawn as the same hand item) out.</summary>
        public static bool IsHolding(MyCharacter c, string gunItemId)
        {
            if (gunItemId == null) return false;
            var h = HeldHandId(c);
            return h.HasValue && Guard("compare held gun", () => h.Value == HandIdOf(gunItemId), false);
        }

        /// <summary>True when the gun in its hands fires missiles.</summary>
        public static bool HoldingLauncher(MyCharacter c)
        {
            var g = c == null ? null : c.CurrentWeapon as Sandbox.Game.Weapons.MyAutomaticRifleGun;
            var ammo = g == null || g.GunBase == null ? null : g.GunBase.CurrentAmmoDefinition;
            return ammo != null && ammo.AmmoType == MyAmmoType.Missile;
        }

        /// <summary>Rounds in the held gun's magazine (0 with nothing in hand).</summary>
        public static int LoadedRounds(MyCharacter c)
        {
            var w = c == null ? null : c.CurrentWeapon;
            return w == null ? 0 : Guard("read magazine", () => w.CurrentMagazineAmmunition, 0);
        }

        /// <summary>True while the held gun reloads.</summary>
        public static bool Reloading(MyCharacter c)
        {
            var w = c == null ? null : c.CurrentWeapon;
            return w != null && Guard("read reloading", () => w.IsReloading, false);
        }

        /// <summary>The physical item id ("PhysicalGunObject/...") of the gun in the soldier's hands, or null.</summary>
        public static string HeldItemId(MyCharacter c)
        {
            return Guard("read held gun", () =>
            {
                var h = c.CurrentWeapon as IMyHandheldGunObject<MyDeviceBase>;
                var def = h != null ? h.PhysicalItemDefinition : null;
                return def == null ? null : World.ItemId(def.Id);
            }, (string)null);
        }

        public static void FaceToward(MyCharacter c, Vector3D point)
        {
            Guard("bot face toward", () =>
            {
                var bot = GetBot(c);
                if (bot != null && bot.Navigation != null) bot.Navigation.AimAt(null, point);
            });
        }

        /// <summary>
        /// Sets the soldier's maximum health. The game resets it to the definition's value on every load, so this is
        /// re-applied each tick (cheap: only acts when it differs). <paramref name="fill"/> also heals to the new max.
        /// </summary>
        public static void SetHealth(MyCharacter c, float max, bool fill)
        {
            if (c == null || max <= 0) return;
            Guard("set soldier health", () =>
            {
                var h = c.StatComp == null ? null : c.StatComp.Health;
                if (h == null) return;
                if (Math.Abs(h.MaxValue - max) > 0.5f)
                {
                    bool wasFull = h.Value >= h.MaxValue - 0.5f;
                    h.SetMaxValue(max);
                    if (wasFull) fill = true;
                }
                if (fill) h.Value = max;
            });
        }

        /// <summary>Keeps the bot's aim on its target (used while it walks to its follow slot in a fight).</summary>
        public static void AimAtTarget(MyCharacter c)
        {
            Guard("bot aim at target", () =>
            {
                var bot = GetBot(c);
                if (bot != null && bot.AgentLogic != null && bot.AgentLogic.AiTarget != null && bot.AgentLogic.AiTarget.HasTarget())
                    bot.AgentLogic.AiTarget.AimAtTarget();
            });
        }

        /// <summary>True when the soldier has a gun (not a welder, grinder or drill) in its hands.</summary>
        /// <summary>True when the soldier holds a welder, grinder or hand drill.</summary>
        public static bool HoldingTool(MyCharacter c)
        {
            var w = c.CurrentWeapon;
            return w is Sandbox.Game.Weapons.MyEngineerToolBase || w is Sandbox.Game.Weapons.MyHandDrill;
        }

        public static bool HoldingGun(MyCharacter c)
        {
            // Any hand gun, also modded classes (miniguns etc.), but not welders/grinders/drills.
            return c.CurrentWeapon is IMyHandheldGunObject<MyDeviceBase> && !HoldingTool(c);
        }

        /// <summary>Angle in degrees between where the soldier's head looks (its shots go that way) and the point.</summary>
        public static double AimErrorDeg(MyCharacter c, Vector3D point)
        {
            return Guard("read aim", () =>
            {
                var head = c.GetHeadMatrix(true);
                var to = point - head.Translation;
                if (to.LengthSquared() < 1e-6) return 0.0;
                to.Normalize();
                return MathHelper.ToDegrees(Math.Acos(MathHelper.Clamp(Vector3D.Dot(head.Forward, to), -1.0, 1.0)));
            }, 180.0);
        }

        /// <summary>
        /// Where to aim a shot at <paramref name="target"/> (moving with <paramref name="targetVel"/>): leads it by the
        /// round's flight time and, for rockets that fall in gravity, aims above it by the drop.
        /// </summary>
        public static Vector3D LeadPoint(MyCharacter c, Vector3D target, Vector3 targetVel)
        {
            return Guard("lead aim", () =>
            {
                var g = c.CurrentWeapon as Sandbox.Game.Weapons.MyAutomaticRifleGun;
                var ammo = g == null || g.GunBase == null ? null : g.GunBase.CurrentAmmoDefinition;
                if (ammo == null) return target;
                var from = c.GetHeadMatrix(true).Translation;
                var rel = targetVel - (c.Physics != null ? c.Physics.LinearVelocity : Vector3.Zero);
                var missile = ammo as MyMissileAmmoDefinition;
                Vector3 gravity = missile != null && missile.MissileGravityEnabled
                    ? Sandbox.Game.GameSystems.MyGravityProviderSystem.CalculateNaturalGravityInPoint(from) : Vector3.Zero;
                var aim = target;
                for (int i = 0; i < 3; i++)
                {
                    double t = FlightTime(ammo, missile, Vector3D.Distance(from, aim));
                    aim = target + (Vector3D)rel * t - (Vector3D)gravity * (0.5 * t * t);
                }
                return aim;
            }, target);
        }

        static double FlightTime(MyAmmoDefinition ammo, MyMissileAmmoDefinition missile, double d)
        {
            double vmax = Math.Max(1.0, ammo.DesiredSpeed);
            if (missile == null || missile.MissileSkipAcceleration || missile.MissileAcceleration <= 0) return d / vmax;
            double v0 = Math.Max(0.0, missile.MissileInitialSpeed), a = missile.MissileAcceleration;
            if (v0 >= vmax) return d / vmax;
            double t1 = (vmax - v0) / a, d1 = v0 * t1 + 0.5 * a * t1 * t1;
            if (d <= d1) return (-v0 + Math.Sqrt(v0 * v0 + 2 * a * d)) / a;
            return t1 + (d - d1) / vmax;
        }

        /// <summary>Takes the given hand gun (physical item id like "PhysicalGunObject/AutomaticRifleItem") into its hands.</summary>
        public static void EquipGun(MyCharacter c, string gunItemId)
        {
            if (IsHolding(c, gunItemId) || Reloading(c)) return; // never cut a reload short
            Guard("equip gun", () => WeaponLock.Allow(() =>
            {
                var phys = World.DefId(gunItemId);
                var hand = MyDefinitionManager.Static.TryGetHandItemForPhysicalItem(phys);
                c.SwitchToWeapon(hand != null ? hand.Id : phys);
            }));
        }

        /// <summary>Gives the soldier a suit model and colour (from !npc copysuit).</summary>
        public static void ApplySuit(MyCharacter c, string model, Vector3 colorHsv)
        {
            Guard("change suit", () => c.ChangeModelAndColor(model, colorHsv));
        }

        public static void Goto(MyCharacter c, Vector3D pos, float radius, MyEntity relativeTo)
        {
            Guard("bot navigation", () =>
            {
                var bot = GetBot(c);
                if (bot != null && bot.Navigation != null) { bot.Navigation.AimWithMovement(); bot.Navigation.Goto(pos, radius, relativeTo); }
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

        /// <summary>Puts a standing soldier at <paramref name="feet"/>, upright, facing <paramref name="facing"/> (flattened).</summary>
        public static void Teleport(MyCharacter c, Vector3D feet, Vector3D up, Vector3D facing)
        {
            Guard("teleport soldier", () =>
            {
                up = Vector3D.Normalize(up);
                var fwd = Vector3D.Reject(facing, up);
                if (fwd.LengthSquared() < 1e-4) fwd = Vector3D.CalculatePerpendicularVector(up);
                fwd.Normalize();
                var m = MatrixD.CreateWorld(feet, fwd, up);
                ((VRage.ModAPI.IMyEntity)c).SetWorldMatrix(m);
                if (c.Physics != null) c.Physics.LinearVelocity = Vector3.Zero;
            });
        }

        public static void Unseat(MyCharacter c)
        {
            Guard("unseat bot", () =>
            {
                var seat = c.Parent as MyCockpit;
                if (seat != null) SeatLock.Allow(c, () => seat.RemovePilot());
            });
        }

        /// <summary>
        /// Gets the soldier out of its seat or cryo pod and hands its body back to its bot. True when it is standing in
        /// the world again. A seated bot controls the seat, not its body; if the seat lost that link (e.g. after a
        /// restart) the game does not give control back, and the bot would stay switched off.
        /// </summary>
        public static bool LeaveSeat(MyCharacter c, MyPlayer.PlayerId? id)
        {
            if (c == null) return false;
            return Guard("leave seat", () =>
            {
                var seat = c.Parent as MyCockpit;
                if (seat != null) SeatLock.Allow(c, () => seat.RemovePilot());
                if (c.Parent != null || !c.InScene) return false;
                if (c.Physics != null && !c.Physics.Enabled) c.Physics.Enabled = true;
                EnsureControl(c, id);
                return true;
            }, false);
        }

        static readonly HashSet<long> s_retook = new HashSet<long>();

        /// <summary>Makes the soldier's bot control its body (not a seat it already left, and not nothing).</summary>
        public static void EnsureControl(MyCharacter c, MyPlayer.PlayerId? id)
        {
            if (c == null || !id.HasValue || c.Parent is MyCockpit) return;
            Guard("give bot its body", () =>
            {
                var player = MySession.Static.Players.GetPlayerById(id.Value);
                if (player == null || player.Controller == null) return;
                var bot = GetBot(c);
                if (bot != null && bot.UpdatesSuspended) bot.UpdatesSuspended = false; // the game can pause bots it finds seated
                if (ReferenceEquals(player.Controller.ControlledEntity, c)) return;
                player.Controller.TakeControl(c);
                if (s_retook.Add(c.EntityId)) Log.Info("GwInfantry: gave " + c.DisplayName + " control of its body again.");
            });
        }
    }
}
