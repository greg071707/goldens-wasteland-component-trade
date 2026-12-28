// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection;
using NLog;
using Sandbox;
using Sandbox.Game.Entities.Character;
using Torch.Managers.PatchManager;
using VRage.Game;
using VRageMath;

namespace GwInfantry.Game
{
    /// <summary>
    /// Stops soldiers flicking between weapons. The game's combat AI re-picks a weapon every think (launcher for a far
    /// player, rifle when close or out of rocket budget) and the plugin picks too (rockets at grids, best gun when idle),
    /// so a soldier could swap guns mid-reload and never get a shot off. A prefix on MyCharacter.SwitchToWeapon, for
    /// soldiers only and only for the game's own switches:
    /// - no switch while the held gun reloads;
    /// - no switch within WeaponSwitchCooldownSeconds of the last one;
    /// - while the plugin is shooting a grid with a chosen gun, the game can't swap it away;
    /// - a rifle or pistol the game picks is replaced by the soldier's best one (modded first, see GearService.HeldRifle).
    /// The plugin's own switches (Allow / its tick) always go through.
    /// </summary>
    public static class WeaponLock
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();

        public static Func<MyCharacter, bool> IsSoldier;
        /// <summary>The soldier's best rifle/pistol item id, or null.</summary>
        public static Func<MyCharacter, string> BestRifle;
        /// <summary>True for a gun item id that is a rifle or pistol (not a launcher, not a tool).</summary>
        public static Func<string, bool> IsRifleItem;
        /// <summary>For a launcher item id: how far its rockets reach (0 = not a launcher).</summary>
        public static Func<string, double> RocketRange;
        public static int CooldownMs = 6000;
        public static bool Installed { get; private set; }

        static int s_pluginDepth;
        static readonly Dictionary<long, int> s_lastSwitch = new Dictionary<long, int>();
        static readonly Dictionary<long, string> s_forced = new Dictionary<long, string>();

        public static void Install(PatchManager pm)
        {
            if (pm == null || Installed) return;
            try
            {
                var m = typeof(MyCharacter).GetMethod("SwitchToWeapon", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(MyDefinitionId?), typeof(bool) }, null);
                if (m == null) { Log.Warn("GwInfantry: MyCharacter.SwitchToWeapon not found; soldiers may flick between weapons."); return; }
                var ctx = pm.AcquireContext();
                ctx.GetPattern(m).Prefixes.Add(typeof(WeaponLock).GetMethod(nameof(SwitchPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                Installed = true;
                Log.Info("GwInfantry: weapon switch lock on (" + CooldownMs / 1000.0 + " s, never mid-reload).");
            }
            catch (Exception e) { Log.Error(e, "GwInfantry: couldn't hook weapon switching; soldiers may flick between weapons."); }
        }

        /// <summary>Runs plugin code whose weapon switches must go through.</summary>
        public static void Allow(Action a)
        {
            s_pluginDepth++;
            try { a(); }
            finally { s_pluginDepth--; }
        }

        /// <summary>While set, the game can't take this gun out of the soldier's hands (plugin shooting a grid). Null clears.</summary>
        public static void Force(MyCharacter c, string gunItemId)
        {
            if (c == null) return;
            if (gunItemId == null) s_forced.Remove(c.EntityId);
            else s_forced[c.EntityId] = gunItemId;
        }

        public static void Forget(long characterId) { s_lastSwitch.Remove(characterId); s_forced.Remove(characterId); }

        static int Now { get { return MySandboxGame.TotalGamePlayTimeInMilliseconds; } }

        // false = the switch is skipped. May rewrite the requested weapon.
        static bool SwitchPrefix(MyCharacter __instance, ref MyDefinitionId? weaponDefinition)
        {
            try
            {
                var c = __instance;
                if (c == null) return true;
                if (s_pluginDepth > 0) { s_lastSwitch[c.EntityId] = Now; return true; }
                if (IsSoldier == null || !IsSoldier(c)) return true;
                if (weaponDefinition.HasValue && Internals.HeldHandId(c) == weaponDefinition) return true; // no change
                if (c.CurrentWeapon != null && Internals.Reloading(c)) return false;
                string forced;
                if (s_forced.TryGetValue(c.EntityId, out forced) && Internals.IsHolding(c, forced)) return false;
                int now = Now, last;
                if (c.CurrentWeapon != null && s_lastSwitch.TryGetValue(c.EntityId, out last) && now - last < CooldownMs) return false;

                // The game picked the launcher for a target beyond rocket range: keep (or take) the rifle instead.
                if (weaponDefinition.HasValue && RocketRange != null)
                {
                    var req = World.ItemIdOfAny(weaponDefinition.Value);
                    double rr = req != null ? RocketRange(req) : 0;
                    Vector3D tp;
                    if (rr > 0 && Internals.TargetPosition(c, out tp) && Vector3D.Distance(c.PositionComp.GetPosition(), tp) > rr)
                    {
                        var rifle = BestRifle != null ? BestRifle(c) : null;
                        if (rifle == null || Internals.IsHolding(c, rifle)) return false;
                        weaponDefinition = Internals.HandIdOf(rifle);
                    }
                }
                // The game picked a rifle or pistol: make it the soldier's best one.
                if (weaponDefinition.HasValue && BestRifle != null && IsRifleItem != null)
                {
                    var req = World.ItemIdOfAny(weaponDefinition.Value);
                    if (req != null && IsRifleItem(req))
                    {
                        var best = BestRifle(c);
                        if (best != null && best != req)
                        {
                            if (Internals.IsHolding(c, best)) return false;
                            weaponDefinition = Internals.HandIdOf(best);
                        }
                    }
                }
                s_lastSwitch[c.EntityId] = now;
                return true;
            }
            catch (Exception e) { Log.Warn(e, "GwInfantry: weapon lock check failed"); return true; }
        }
    }
}
