// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection;
using NLog;
using Sandbox;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Weapons;
using Torch.Managers.PatchManager;
using VRage.Game;
using VRage.Game.ModAPI;

namespace GwInfantry.Game
{
    /// <summary>
    /// Recoil control. The game's combat AI holds the trigger until the magazine's burst limit, and every round's
    /// recoil turns the soldier's head (up to 10 degrees sideways) until it stops firing for the gun's recoil reset
    /// time. So soldiers fire short bursts: after BurstMs the trigger is released, and a prefix on
    /// MyCharacter.BeginShoot keeps it released for the pause, while the recoil resets and the aim settles back on
    /// target. Applies to the game AI's shots at players and to the plugin's own shots at grids.
    /// </summary>
    public static class BurstFire
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();

        /// <summary>True for a character that is an active hired soldier.</summary>
        public static Func<MyCharacter, bool> IsSoldier;
        public static int BurstMs = 400;
        public static int PauseMs = 300;
        public static bool Installed { get; private set; }

        class Shooter
        {
            public MyCharacter Ch;
            public int StartedMs = -1;
            public int StartRounds;
            public int PauseUntilMs;
        }

        static readonly Dictionary<long, Shooter> s_shooters = new Dictionary<long, Shooter>();
        static readonly List<long> s_drop = new List<long>();
        // Guns that fired nothing in a whole burst (spin-up guns such as miniguns): they get the trigger held, no bursts.
        static readonly HashSet<string> s_holdTrigger = new HashSet<string>();

        static string GunKey(MyCharacter ch)
        {
            var h = Internals.HeldHandId(ch);
            return h.HasValue ? h.Value.ToString() : null;
        }

        public static void Install(PatchManager pm)
        {
            if (pm == null || Installed) return;
            try
            {
                var m = typeof(MyCharacter).GetMethod("BeginShoot", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(MyShootActionEnum) }, null);
                if (m == null) { Log.Warn("GwInfantry: MyCharacter.BeginShoot not found; soldiers will fire full auto."); return; }
                var ctx = pm.AcquireContext();
                ctx.GetPattern(m).Prefixes.Add(typeof(BurstFire).GetMethod(nameof(BeginShootPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                Installed = true;
                Log.Info("GwInfantry: soldiers fire in bursts (" + BurstMs + " ms, pause " + PauseMs + " ms).");
            }
            catch (Exception e) { Log.Error(e, "GwInfantry: couldn't hook shooting; soldiers will fire full auto."); }
        }

        static int Now { get { return MySandboxGame.TotalGamePlayTimeInMilliseconds; } }

        // false = the trigger stays released (pause between bursts).
        static bool BeginShootPrefix(MyCharacter __instance, MyShootActionEnum action)
        {
            try
            {
                if (BurstMs <= 0 || action != MyShootActionEnum.PrimaryAction || __instance == null || IsSoldier == null) return true;
                if (IsLauncher(__instance)) return true; // one rocket per pull; no bursts
                var key = GunKey(__instance);
                if (key != null && s_holdTrigger.Contains(key)) return true;
                Shooter s;
                if (!s_shooters.TryGetValue(__instance.EntityId, out s))
                {
                    if (!(__instance.CurrentWeapon is MyAutomaticRifleGun) || !IsSoldier(__instance)) return true;
                    s = new Shooter { Ch = __instance };
                    s_shooters[__instance.EntityId] = s;
                }
                int now = Now;
                if (now < s.PauseUntilMs) return false;
                s.StartedMs = now;
                s.StartRounds = Internals.LoadedRounds(__instance);
                return true;
            }
            catch (Exception e) { Log.Warn(e, "GwInfantry: burst check failed"); return true; }
        }

        /// <summary>Every game tick: ends bursts that ran BurstMs. Only soldiers that fired a rifle are tracked.</summary>
        public static void Update()
        {
            if (!Installed || s_shooters.Count == 0) return;
            int now = Now;
            s_drop.Clear();
            foreach (var kv in s_shooters)
            {
                var s = kv.Value;
                var ch = s.Ch;
                if (ch == null || ch.Closed || ch.MarkedForClose || ch.IsDead) { s_drop.Add(kv.Key); continue; }
                if (s.StartedMs < 0) continue;
                if (!ch.IsShooting(MyShootActionEnum.PrimaryAction) || IsLauncher(ch)) { s.StartedMs = -1; continue; }
                if (now - s.StartedMs < BurstMs) continue;
                if (Internals.LoadedRounds(ch) == s.StartRounds && !Internals.Reloading(ch))
                {
                    // Not one round left the gun in a whole burst: it needs the trigger held (spin-up). Stop bursting it.
                    var key = GunKey(ch);
                    if (key != null && s_holdTrigger.Add(key)) Log.Info("GwInfantry: " + key + " fired nothing in a " + BurstMs + " ms burst (spin-up gun?); soldiers hold the trigger with it.");
                    s.StartedMs = -1;
                    continue;
                }
                try
                {
                    ch.EndShootSync(MyShootActionEnum.PrimaryAction);
                    s.PauseUntilMs = now + Math.Max(PauseMs, RecoilResetMs(ch) + 50);
                }
                catch (Exception e) { Log.Warn(e, "GwInfantry: couldn't end a burst"); }
                s.StartedMs = -1;
            }
            foreach (var id in s_drop) s_shooters.Remove(id);
        }

        static bool IsLauncher(MyCharacter ch)
        {
            var gun = ch.CurrentWeapon as MyAutomaticRifleGun;
            var ammo = gun == null || gun.GunBase == null ? null : gun.GunBase.CurrentAmmoDefinition;
            return ammo != null && ammo.AmmoType == MyAmmoType.Missile;
        }

        static int RecoilResetMs(MyCharacter ch)
        {
            var gun = ch.CurrentWeapon as MyAutomaticRifleGun;
            var def = gun != null && gun.GunBase != null && gun.GunBase.WeaponProperties != null ? gun.GunBase.WeaponProperties.WeaponDefinition : null;
            if (def == null) return 0;
            return (int)Math.Min(1000f, Math.Max(0f, def.RecoilResetTimeMilliseconds));
        }

        public static void Forget(long characterId) { s_shooters.Remove(characterId); }
    }
}
