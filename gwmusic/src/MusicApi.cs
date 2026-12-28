// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NLog;
using Sandbox.Definitions;
using Sandbox.Engine.Multiplayer;
using Sandbox.Game;
using VRage.Game;
using VRage.Network;

namespace GwMusic
{
    public class Track
    {
        public int Number;
        public string Cue;   // audio definition subtype, e.g. GWM_Rusted_Dawn
        public string Name;  // "Rusted Dawn"
    }

    // Talks to the game. The songs themselves live in the "GW Music" data mod, because a server can't send sound
    // files to players (Xbox only plays sounds it has downloaded). The plugin picks what each player hears, using the
    // game's own scenario music calls, which work on Xbox without scripts.
    public static class MusicApi
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        public const string Prefix = "GWM_";
        public const string RadioCategory = "GW_Radio";

        private static Action<string, bool> _cue;     // MusicPlayMusicCueSync
        private static Action<bool> _dynamic;         // MusicSetDynamicMusicSync
        public static bool Ready;

        public static void Init()
        {
            try
            {
                const BindingFlags st = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
                var t = typeof(MyVisualScriptLogicProvider);
                var cue = t.GetMethod("MusicPlayMusicCueSync", st);
                var dyn = t.GetMethod("MusicSetDynamicMusicSync", st);
                if (cue == null || dyn == null) { Log.Error("GwMusic: music methods not found (game update?)."); return; }
                _cue = (Action<string, bool>)Delegate.CreateDelegate(typeof(Action<string, bool>), cue);
                _dynamic = (Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>), dyn);
                Ready = true;
            }
            catch (Exception e) { Log.Error(e, "GwMusic: could not hook music."); }
        }

        // Songs found in the loaded GW Music mod, numbered by name.
        public static List<Track> Tracks()
        {
            var list = new List<Track>();
            foreach (var d in MyDefinitionManager.Static.GetAllDefinitions<MyAudioDefinition>())
            {
                if (d == null) continue;
                var sub = d.Id.SubtypeName ?? "";
                if (!sub.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)) continue;
                list.Add(new Track { Cue = sub, Name = sub.Substring(Prefix.Length).Replace('_', ' ') });
            }
            list = list.OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase).ToList();
            for (int i = 0; i < list.Count; i++) list[i].Number = i + 1;
            return list;
        }

        public static Track Find(string what)
        {
            what = (what ?? "").Trim();
            if (what.Length == 0) return null;
            var all = Tracks();
            int n;
            if (int.TryParse(what, out n)) return all.FirstOrDefault(t => t.Number == n);
            return all.FirstOrDefault(t => t.Name.Equals(what, StringComparison.OrdinalIgnoreCase))
                ?? all.FirstOrDefault(t => t.Name.IndexOf(what, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        // steamId 0 = everyone.
        public static void PlayTrack(string cue, ulong steamId)
        {
            if (!Ready) return;
            var a = _cue;
            if (steamId == 0) MyMultiplayer.RaiseStaticEvent<string, bool>(s => a, cue, true);
            else MyMultiplayer.RaiseStaticEvent<string, bool>(s => a, cue, true, new EndpointId(steamId));
        }

        // Shuffles through every GW song. identityId -1 = everyone.
        public static void PlayRadio(long identityId)
        {
            MyVisualScriptLogicProvider.MusicPlayMusicCategory(RadioCategory, true, identityId);
        }

        // Back to the game's normal music.
        public static void Normal(ulong steamId)
        {
            if (!Ready) return;
            var a = _dynamic;
            if (steamId == 0) MyMultiplayer.RaiseStaticEvent<bool>(s => a, true);
            else MyMultiplayer.RaiseStaticEvent<bool>(s => a, true, new EndpointId(steamId));
        }
    }
}
