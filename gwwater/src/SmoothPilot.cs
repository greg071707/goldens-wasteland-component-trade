// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Reflection;
using Sandbox.Game.Replication.StateGroups;
using VRage.Library.Collections;
using VRage.Network;

namespace GwWater
{
    // 1.4: smooth piloting in the water.
    //
    // A pilot's own game normally predicts his ship: it moves it at once and lets the server correct it. It knows
    // nothing about the water, so in the sea its ship keeps falling and the server keeps lifting it back, many
    // times a second. With every ship position the server also says whether the pilot's game may predict. For a ship
    // that is being steered in the water this answers "no", so the pilot sees the server's motion like everybody else.
    //
    // Only that ship, only for its pilot, only while it is in the water. The server puts the normal answer back by
    // itself (it works it out again several times a second), so nothing has to be undone.
    // No Torch types here: the plugin patches with Torch, the CI test server with Harmony.
    public static class SmoothPilot
    {
        // Grids steered in the water now, or null when switched off. Replaced as a whole, never changed in place:
        // the server sends positions from several threads.
        public static volatile HashSet<long> Grids;

        // "ready", or why it does nothing.
        public static string State = "not started";

        private static FieldInfo _client;       // MyClientInfo -> the server's record of that player
        private static FieldInfo _flagField;    // that record's "may predict" answer (a field or a property)
        private static MethodInfo _flagSetter;

        // Finds the game's parts. Returns the method to patch, or null when this game version is different.
        public static MethodInfo Find()
        {
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const string flag = "PlayerControllableUsesPredictedPhysics";
            _client = null; _flagField = null; _flagSetter = null;
            foreach (var f in typeof(MyClientInfo).GetFields(any))
            {
                var field = f.FieldType.GetField(flag, any);
                var prop = f.FieldType.GetProperty(flag, any);
                var setter = prop == null ? null : prop.GetSetMethod(true);
                if ((field == null || field.FieldType != typeof(bool)) && setter == null) continue;
                _client = f; _flagField = field; _flagSetter = setter;
                break;
            }
            var target = typeof(MyEntityPhysicsStateGroup).GetMethod("Serialize", any | BindingFlags.DeclaredOnly);
            if (_client == null) { State = "not available (player record not found)"; return null; }
            if (target == null) { State = "not available (Serialize not found)"; return null; }
            State = "ready";
            return target;
        }

        public static MethodInfo PrefixMethod
        {
            get { return typeof(SmoothPilot).GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public); }
        }

        // Runs before the server writes a ship's position for one player.
        public static void Prefix(MyEntityPhysicsStateGroup __instance, BitStream stream, MyClientInfo forClient)
        {
            var grids = Grids;
            if (grids == null || grids.Count == 0 || stream == null || !stream.Writing) return;
            try
            {
                if (__instance.Entity == null || !grids.Contains(__instance.Entity.EntityId)) return;
                StopPredicting(forClient);
            }
            catch (Exception e)
            {
                Grids = null;
                State = "stopped after an error: " + e.Message;
            }
        }

        // Public for the CI test.
        public static bool StopPredicting(MyClientInfo info)
        {
            if (_client == null) return false;
            object client = _client.GetValue(info);
            if (client == null) return false;
            if (_flagField != null) _flagField.SetValue(client, false);
            else _flagSetter.Invoke(client, new object[] { false });
            return true;
        }
    }
}
