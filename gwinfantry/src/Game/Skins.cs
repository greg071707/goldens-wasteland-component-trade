// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection;
using NLog;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game.Entities.Character;
using Torch.Managers.PatchManager;

namespace GwInfantry.Game
{
    /// <summary>
    /// Armor skins (Scavenger and the like) are Steam inventory items. The server never knows which ones a player wears:
    /// the player's game sends a signed proof of its items, the server passes it on, and every other player's game
    /// checks it with Steam and draws the skins. To dress soldiers like their owner, this watches those proofs as they
    /// pass through, saves the owner's proof at !npc copysuit time and keeps handing that on for each soldier, so the
    /// soldiers keep those skins when the owner changes theirs (!npc copysuit live: they follow the owner instead).
    /// </summary>
    public static class Skins
    {
        static readonly Logger Log = LogManager.GetCurrentClassLogger();

        /// <summary>Called with a player's character and its fresh skin proof.</summary>
        public static Action<MyCharacter, byte[]> OwnerSkinSeen;
        /// <summary>For a soldier's character: its owner's character, if the soldier copies the owner's skins.</summary>
        public static Func<MyCharacter, MyCharacter> OwnerToCopy;
        /// <summary>For a soldier's character: the skin proof saved by !npc copysuit, if any.</summary>
        public static Func<MyCharacter, byte[]> SavedProof;

        static bool s_forwarding;
        static readonly Dictionary<long, DateTime> s_lastAsk = new Dictionary<long, DateTime>();
        public static bool Installed { get; private set; }

        public static void Install(PatchManager pm)
        {
            if (pm == null || Installed) return;
            try
            {
                var t = typeof(MyCharacter);
                var send = t.GetMethod("SendSkinData", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(byte[]) }, null);
                var refresh = t.GetMethod("RefreshAssetModifiers", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
                if (send == null || refresh == null) { Log.Warn("GwInfantry: skin methods not found; soldiers can't copy armor skins."); return; }
                var ctx = pm.AcquireContext();
                ctx.GetPattern(send).Prefixes.Add(typeof(Skins).GetMethod(nameof(SendPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                ctx.GetPattern(refresh).Prefixes.Add(typeof(Skins).GetMethod(nameof(RefreshPrefix), BindingFlags.NonPublic | BindingFlags.Static));
                pm.Commit();
                Installed = true;
                Log.Info("GwInfantry: armor skin copying ready.");
            }
            catch (Exception e) { Log.Error(e, "GwInfantry: couldn't hook armor skins; soldiers will only copy suit colour."); }
        }

        // A player's game sent its skin proof (runs on the server as the message passes through).
        static void SendPrefix(MyCharacter __instance, byte[] checkDataResult)
        {
            try
            {
                if (s_forwarding || __instance == null || __instance.IsBot || checkDataResult == null || checkDataResult.Length < 2) return;
                OwnerSkinSeen?.Invoke(__instance, checkDataResult);
            }
            catch (Exception e) { Log.Warn(e, "GwInfantry: skin forward failed"); }
        }

        // Someone's game wants a character's skins (it just came into view). For a soldier, ask its owner's game for a
        // fresh proof; it arrives through SendPrefix and is handed on to the soldiers.
        static void RefreshPrefix(MyCharacter __instance)
        {
            try
            {
                if (__instance == null) return;
                var saved = SavedProof == null ? null : SavedProof(__instance);
                if (saved != null) { Dress(__instance, saved); return; }
                var owner = OwnerToCopy == null ? null : OwnerToCopy(__instance);
                if (owner != null) AskOwner(owner, 10);
            }
            catch (Exception e) { Log.Warn(e, "GwInfantry: skin refresh failed"); }
        }

        /// <summary>Asks the owner's game for its current skin proof (at most once per <paramref name="minSeconds"/>).</summary>
        public static void AskOwner(MyCharacter owner, double minSeconds)
        {
            if (!Installed || owner == null || owner.IsDead) return;
            DateTime last;
            var now = DateTime.UtcNow;
            if (s_lastAsk.TryGetValue(owner.EntityId, out last) && (now - last).TotalSeconds < minSeconds) return;
            s_lastAsk[owner.EntityId] = now;
            MyMultiplayer.RaiseEvent(owner, (MyCharacter x) => x.RefreshAssetModifiers);
        }

        /// <summary>Sends the owner's skin proof to every player's game as the soldier's own.</summary>
        public static void Dress(MyCharacter soldier, byte[] proof)
        {
            if (soldier == null || soldier.Closed || proof == null) return;
            s_forwarding = true;
            try { MyMultiplayer.RaiseEvent(soldier, (MyCharacter x) => x.SendSkinData, proof); }
            finally { s_forwarding = false; }
        }
    }
}
