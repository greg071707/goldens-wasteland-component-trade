// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Linq;
using System.Text;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwMusic
{
    [Category("music")]
    [GwBundles.Core.GwLateCommands]
    internal class MusicCommands : CommandModule
    {
        private MusicPlugin P { get { return MusicPlugin.Instance; } }
        private string Arg(int i) { return Context.Args.Count > i ? Context.Args[i].Trim() : ""; }
        private string Rest(int from) { return string.Join(" ", Context.Args.Skip(from)).Trim(); }

        private bool Self()
        {
            if (Context.Player == null) { Context.Respond("Use this in game."); return false; }
            if (!P.Config.PlayersMayChoose && Context.Player.PromoteLevel < MyPromoteLevel.Admin) { Context.Respond("Music choice is off on this server."); return false; }
            return true;
        }

        [Command("help", "Server music commands.")]
        [Permission(MyPromoteLevel.None)]
        public void Help()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Golden's Wasteland music (needs the GW Music mod, which the server loads for you):");
            sb.AppendLine("!music list: all songs");
            sb.AppendLine("!music play <number or name>: play a song for you");
            sb.AppendLine("!music radio: shuffle all GW songs for you");
            sb.AppendLine("!music normal: back to the normal game music after this song");
            if (Context.Player == null || Context.Player.PromoteLevel >= MyPromoteLevel.Admin)
                sb.AppendLine("Staff: !music all <song|radio|normal>, !music join <song|radio|off>, !music zone add <name> <radius m> <song|radio>, !music zone remove <name>, !music zones, !music reload");
            Context.Respond(sb.ToString());
        }

        [Command("list", "Lists the songs.")]
        [Permission(MyPromoteLevel.None)]
        public void List()
        {
            var all = MusicApi.Tracks();
            if (all.Count == 0) { Context.Respond("No songs found. Is the GW Music mod in the server's mod list?"); return; }
            Context.Respond(string.Join("\n", all.Select(t => t.Number + ". " + t.Name)));
        }

        [Command("play", "Plays a song for you. !music play <number or name>")]
        [Permission(MyPromoteLevel.None)]
        public void Play()
        {
            if (!Self()) return;
            var r = P.Play(Rest(0), Context.Player.SteamUserId, Context.Player.IdentityId);
            Context.Respond(r == null ? "No song '" + Rest(0) + "'. Type !music list." : "Playing " + r + ".");
        }

        [Command("radio", "Shuffles all GW songs for you.")]
        [Permission(MyPromoteLevel.None)]
        public void Radio()
        {
            if (!Self()) return;
            P.Play("radio", Context.Player.SteamUserId, Context.Player.IdentityId);
            Context.Respond("GW radio on. !music normal to go back.");
        }

        [Command("normal", "Back to the normal game music.")]
        [Permission(MyPromoteLevel.None)]
        public void Normal()
        {
            if (Context.Player == null) return;
            P.Play("normal", Context.Player.SteamUserId, Context.Player.IdentityId);
            Context.Respond("Normal music comes back after the current song.");
        }

        [Command("all", "Staff: play for everyone. !music all <song|radio|normal>")]
        [Permission(MyPromoteLevel.Admin)]
        public void All()
        {
            var r = P.Play(Rest(0), 0, -1);
            Context.Respond(r == null ? "No song '" + Rest(0) + "'." : "Everyone now hears " + r + ".");
        }

        [Command("join", "Staff: song played to players when they join. !music join <song|radio|off>")]
        [Permission(MyPromoteLevel.Admin)]
        public void Join()
        {
            var w = Rest(0);
            if (w.Equals("off", StringComparison.OrdinalIgnoreCase)) w = "";
            else if (!w.Equals("radio", StringComparison.OrdinalIgnoreCase) && MusicApi.Find(w) == null) { Context.Respond("No song '" + w + "'."); return; }
            P.Config.JoinTrack = w;
            P.Save();
            Context.Respond(w.Length == 0 ? "Join music off." : "Players hear " + w + " when they join.");
        }

        [Command("zone add", "Staff: music area around you. !music zone add <name> <radius m> <song|radio>")]
        [Permission(MyPromoteLevel.Admin)]
        public void ZoneAdd()
        {
            double radius;
            var ch = Context.Player == null ? null : Context.Player.Character;
            if (ch == null || Arg(0).Length == 0 || !double.TryParse(Arg(1), out radius) || Rest(2).Length == 0)
            { Context.Respond("Stand in the middle and type: !music zone add <name> <radius m> <song|radio>"); return; }
            var track = Rest(2);
            if (!track.Equals("radio", StringComparison.OrdinalIgnoreCase) && MusicApi.Find(track) == null) { Context.Respond("No song '" + track + "'."); return; }
            var pos = ch.GetPosition();
            P.Config.Zones.RemoveAll(z => z.Name.Equals(Arg(0), StringComparison.OrdinalIgnoreCase));
            P.Config.Zones.Add(new MusicZone { Name = Arg(0), X = pos.X, Y = pos.Y, Z = pos.Z, Radius = radius, Track = track });
            P.Save();
            Context.Respond("Zone " + Arg(0) + ": " + radius + " m around you plays " + track + ".");
        }

        [Command("zone remove", "Staff: remove a music area. !music zone remove <name>")]
        [Permission(MyPromoteLevel.Admin)]
        public void ZoneRemove()
        {
            int n = P.Config.Zones.RemoveAll(z => z.Name.Equals(Arg(0), StringComparison.OrdinalIgnoreCase));
            P.Save();
            Context.Respond(n > 0 ? "Removed." : "No zone '" + Arg(0) + "'.");
        }

        [Command("zones", "Staff: list music areas.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Zones()
        {
            Context.Respond(P.Config.Zones.Count == 0 ? "No music zones." :
                string.Join("\n", P.Config.Zones.Select(z => z.Name + ": " + z.Radius + " m, " + z.Track)));
        }

        [Command("reload", "Staff: reload GwMusic.json.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reload()
        {
            P.Load();
            Context.Respond("Reloaded. " + MusicApi.Tracks().Count + " song(s), " + P.Config.Zones.Count + " zone(s). Music hooks: " + (MusicApi.Ready ? "ok" : "BROKEN, see Torch log"));
        }
    }
}
