// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection;
using NLog;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Weapons;
using Torch.Managers.PatchManager;
using VRage.Game;

namespace GwInfantry.Game
{
    /// <summary>
    /// The game's combat AI fires a rifle only inside one fixed distance from the bot definition (150 m) and only looks
    /// for targets inside another (200 m). Soldiers instead use the range of the rifle they hold (its ammo's maximum
    /// trajectory), so modded long-range rifles are used at their full reach. Station NPCs are left as they are.
    /// </summary>
    public static class Combat
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();
        static readonly HashSet<long> s_soldiers = new HashSet<long>();
        static FieldInfo s_targetDistSq;
        static readonly Dictionary<Type, PropertyInfo> s_botProp = new Dictionary<Type, PropertyInfo>();
        public static bool Installed { get; private set; }
        /// <summary>Upper bound on the range used, whatever a modded rifle claims.</summary>
        public static float MaxRange = 2000;
        static readonly HashSet<long> s_hostile = new HashSet<long>();
        /// <summary>Called every tick for each active soldier: hostile-mode soldiers see as far as HostileSight.</summary>
        public static void MarkHostile(long characterEntityId, bool hostile)
        {
            if (hostile) s_hostile.Add(characterEntityId); else s_hostile.Remove(characterEntityId);
        }
        /// <summary>Sight range of hostile-mode soldiers (HostileRange), so targets picked far away aren't dropped as "unseen".</summary>
        public static float HostileSight = 0;
        /// <summary>Rifles/pistols open fire only inside this (RifleEngageRange); 0 = the gun's full reach.</summary>
        public static float RifleEngageRange = 0;
        /// <summary>Launcher item id -> rocket range (0 for other items).</summary>
        public static Func<string, double> RocketRange;

        public static void MarkSoldier(long characterEntityId, bool isSoldier)
        {
            if (isSoldier) s_soldiers.Add(characterEntityId); else s_soldiers.Remove(characterEntityId);
        }

        public static void Install(PatchManager pm)
        {
            if (pm == null || Installed) return;
            try
            {
                var t = Type.GetType("SpaceEngineers.Game.AI.MyCombatAstronautActions, SpaceEngineers.Game");
                if (t == null) { Log.Warn("GwInfantry: combat AI class not found; soldiers use the game's fixed rifle range."); return; }
                const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                var fire = t.GetMethod("IsTargetInFireRange", any, null, Type.EmptyTypes, null);
                var sight = t.GetMethod("GetSightRange", any, null, new[] { typeof(MyCharacter), typeof(bool) }, null);
                s_targetDistSq = t.GetField("m_targetDistanceSq", any);
                if (fire == null || sight == null || s_targetDistSq == null) { Log.Warn("GwInfantry: combat AI range methods not found; soldiers use the game's fixed rifle range."); return; }
                var ctx = pm.AcquireContext();
                ctx.GetPattern(fire).Prefixes.Add(typeof(Combat).GetMethod(nameof(FirePrefix), BindingFlags.NonPublic | BindingFlags.Static));
                ctx.GetPattern(fire).Suffixes.Add(typeof(Combat).GetMethod(nameof(FireSuffix), BindingFlags.NonPublic | BindingFlags.Static));
                ctx.GetPattern(sight).Prefixes.Add(typeof(Combat).GetMethod(nameof(SightPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                Installed = true;
                Log.Info("GwInfantry: soldiers use their rifle's full range.");
            }
            catch (Exception e) { Log.Error(e, "GwInfantry: couldn't hook combat range; soldiers use the game's fixed rifle range."); }
        }

        /// <summary>The held rifle's reach in metres, or null when not holding a rifle (pistols count; launchers don't).</summary>
        public static float? HeldRifleRange(MyCharacter c)
        {
            try
            {
                var gun = c == null ? null : c.CurrentWeapon as MyAutomaticRifleGun;
                var ammo = gun == null || gun.GunBase == null ? null : gun.GunBase.CurrentAmmoDefinition;
                if (ammo == null || ammo.MaxTrajectory <= 0 || ammo.AmmoType == MyAmmoType.Missile) return null;
                float r = Math.Min(ammo.MaxTrajectory, MaxRange);
                return RifleEngageRange > 0 ? Math.Min(r, RifleEngageRange) : r;
            }
            catch { return null; }
        }

        static MyCharacter BodyOf(object actions)
        {
            if (actions == null) return null;
            var type = actions.GetType();
            PropertyInfo p;
            if (!s_botProp.TryGetValue(type, out p))
            {
                for (var t = type; t != null && p == null; t = t.BaseType)
                    p = t.GetProperty("Bot", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                s_botProp[type] = p;
            }
            var bot = p == null ? null : p.GetValue(actions) as Sandbox.Game.AI.MyAgentBot;
            return bot == null ? null : bot.AgentEntity;
        }

        // Fire gate. The game checks "target distance <= definition fire range"; for a soldier the distance is scaled by
        // (fire range / rifle range) just for that check, so the test becomes "distance <= rifle range". Restored after.
        static object s_scaledFor;
        static double s_savedDist;
        static readonly Dictionary<Type, PropertyInfo> s_defProp = new Dictionary<Type, PropertyInfo>();

        static void FirePrefix(object __instance)
        {
            try
            {
                s_scaledFor = null;
                if (s_soldiers.Count == 0) return;
                var c = BodyOf(__instance);
                if (c == null || !s_soldiers.Contains(c.EntityId)) return;
                var range = HeldRifleRange(c);
                if (!range.HasValue) return; // launcher or nothing in hand: the game decides
                float fire = DefinitionFireRange(__instance);
                if (fire <= 0) return;
                double d2 = (double)s_targetDistSq.GetValue(__instance);
                s_savedDist = d2;
                s_scaledFor = __instance;
                s_targetDistSq.SetValue(__instance, d2 * ((double)fire * fire) / ((double)range.Value * range.Value));
            }
            catch { s_scaledFor = null; }
        }

        static void FireSuffix(object __instance)
        {
            try
            {
                if (s_scaledFor != null && ReferenceEquals(s_scaledFor, __instance)) s_targetDistSq.SetValue(__instance, s_savedDist);
            }
            catch { }
            s_scaledFor = null;
        }

        static float DefinitionFireRange(object actions)
        {
            var type = actions.GetType();
            PropertyInfo bp;
            s_botProp.TryGetValue(type, out bp);
            var bot = bp == null ? null : bp.GetValue(actions);
            if (bot == null) return 0;
            PropertyInfo dp;
            if (!s_defProp.TryGetValue(bot.GetType(), out dp))
            {
                dp = bot.GetType().GetProperty("HumanoidDefinition", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                s_defProp[bot.GetType()] = dp;
            }
            var def = dp == null ? null : dp.GetValue(bot) as Sandbox.Definitions.MyHumanoidBotDefinition;
            return def == null ? 0 : def.SmallArmsFireRange;
        }

        // Sight: at least as far as the rifle reaches, so targets are picked up at that distance.
        static bool SightPrefix(MyCharacter humanoid, bool againstFauna, ref float __result)
        {
            try
            {
                if (humanoid == null || !s_soldiers.Contains(humanoid.EntityId)) return true;
                var range = HeldRifleRange(humanoid);
                float want = range.HasValue ? range.Value : 0;
                // A launcher sees (and so fires) as far as its rockets fly, not just the game's 400 m launcher sight.
                if (!range.HasValue && RocketRange != null)
                {
                    var held = Internals.HeldItemId(humanoid);
                    double rr = held != null ? RocketRange(held) : 0;
                    if (rr > want) want = (float)Math.Min(rr, MaxRange);
                }
                if (HostileSight > want && s_hostile.Contains(humanoid.EntityId)) want = HostileSight;
                if (want <= 200 || want <= __result) return true;
                __result = want;
                return false;
            }
            catch { return true; }
        }
    }
}
