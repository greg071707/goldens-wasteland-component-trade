using System;
using System.Linq;
using GwTracks.Core;
using Sandbox.Game.Entities;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwTracks.Game
{
    // All player commands are used while sitting in the tank's seat, so they work the same on Xbox (chat) and PC.
    // !tracks                    help
    // !tracks setup [mode]       make this vehicle a tank
    // !tracks <mode>             heavy / fast / climb (or whatever the server config lists)
    // !tracks turn <1-10>        how sharp it turns
    // !tracks on | off           track drive on or off
    // !tracks info               what this tank is set to
    // !tracks remove             back to a normal wheeled vehicle
    // !tracks admin ...          reload | list | flip | swap
    public class TracksCommands : CommandModule
    {
        TracksPlugin P { get { return TracksPlugin.Instance; } }
        TracksConfig C { get { return P.Config; } }

        string Arg(int i) { return Context.Args.Count > i ? Context.Args[i] : null; }

        bool IsAdmin { get { return Context.Player == null || Context.Player.PromoteLevel >= MyPromoteLevel.Admin; } }

        string Modes { get { return string.Join(", ", C.Presets.Select(p => p.Name)); } }

        string Help()
        {
            return "Tank tracks. Sit in your tank's seat, then:\n" +
                   "!tracks setup - make it a tank (" + (C.Default != null ? C.Default.Name : "") + " mode)\n" +
                   "!tracks <mode> - modes: " + Modes + "\n" +
                   "!tracks turn <1-10> - how sharp it turns\n" +
                   "!tracks on / off - track drive on or off\n" +
                   "!tracks info - see its settings\n" +
                   "!tracks remove - back to normal wheels\n" +
                   "Controller: name any block '" + C.SwitchTag + "' and put its On/Off on your toolbar to switch tracks on and off. " +
                   "Name another block '" + C.ModeTag + "' and put its On/Off on the toolbar to change mode.";
        }

        [Command("tracks", "Tank tracks: turn like a real tank, pick a mode. Sit in the tank and type !tracks for help.")]
        [Permission(MyPromoteLevel.None)]
        public void Tracks()
        {
            var first = (Arg(0) ?? "").ToLowerInvariant();
            if (first == "" || first == "help") { Context.Respond(Help()); return; }
            if (first == "admin") { Admin(); return; }

            var player = Context.Player;
            if (player == null) { Context.Respond("Use this in game."); return; }
            if (!C.Enabled) { Context.Respond("Tank tracks are switched off on this server right now."); return; }

            var seat = Driver.Seat(player);
            var grid = seat != null ? seat.CubeGrid as MyCubeGrid : null;
            if (grid == null) { Context.Respond("Sit in your tank's cockpit or seat first, then try again."); return; }
            if (grid.IsStatic) { Context.Respond("That's a station. Tracks only work on vehicles."); return; }

            var problem = P.Driver.MayUse(player, grid);
            if (problem != null) { Context.Respond(problem); return; }

            var entry = P.Book.Get(grid.EntityId);
            int wheels = Driver.Wheels(grid).Count;

            if (first == "setup" || C.Find(first) != null)
            {
                var preset = first == "setup" ? (C.Find(Arg(1)) ?? (entry != null ? C.Find(entry.Mode) : null) ?? C.Default) : C.Find(first);
                if (preset == null) { Context.Respond("No modes are set up on this server. Ask an admin."); return; }
                if (wheels == 0) { Context.Respond("'" + grid.DisplayName + "' has no wheels. Build wheel suspensions along both sides first."); return; }
                if (wheels > C.MaxWheels) { Context.Respond("'" + grid.DisplayName + "' has " + wheels + " wheels; the limit is " + C.MaxWheels + "."); return; }
                if (entry == null) { entry = new TankEntry(); P.Book.Tanks[grid.EntityId] = entry; }
                entry.Mode = preset.Name;
                entry.Drive = true;
                entry.Name = grid.DisplayName;
                P.MarkDirty();
                int n = P.Driver.ApplyPreset(grid, preset);
                Context.Respond("'" + grid.DisplayName + "' is a tank: " + preset.Label + ", " + n + " wheels set. Steer with A/D or the left stick; " +
                                "standing still it turns on the spot.");
                return;
            }

            if (entry == null) { Context.Respond("This vehicle isn't a tank yet. Type !tracks setup first."); return; }

            switch (first)
            {
                case "turn":
                {
                    int lvl;
                    if (!int.TryParse(Arg(1), out lvl) || lvl < 1 || lvl > 10) { Context.Respond("Usage: !tracks turn <1-10>  (1 = gentle, 10 = sharpest)"); return; }
                    entry.TurnLevel = lvl;
                    P.MarkDirty();
                    Context.Respond("Turn sharpness set to " + lvl + ".");
                    return;
                }
                case "on":
                    entry.Drive = true; P.MarkDirty();
                    P.Driver.ApplyPreset(grid, C.Find(entry.Mode) ?? C.Default);
                    Context.Respond("Track drive on.");
                    return;
                case "off":
                    entry.Drive = false; P.MarkDirty();
                    P.Driver.Restore(grid);
                    Context.Respond("Track drive off: the wheels steer like normal wheels again. !tracks on to switch back.");
                    return;
                case "info":
                {
                    var p = C.Find(entry.Mode) ?? C.Default;
                    Context.Respond("'" + grid.DisplayName + "': " + (entry.Drive ? "tracks on" : "tracks off") + ", mode " + (p != null ? p.Label : entry.Mode) +
                                    ", turn " + (entry.TurnLevel > 0 ? entry.TurnLevel.ToString() : "mode default") + ", " + wheels + " wheels." +
                                    (p != null ? "\nGrip " + p.Friction + "%, power " + p.Power + "%, stiffness " + p.Strength + "%, speed limit " + p.SpeedLimit + " km/h." : ""));
                    return;
                }
                case "remove":
                    P.Book.Tanks.Remove(grid.EntityId); P.MarkDirty();
                    P.Driver.Restore(grid);
                    Context.Respond("'" + grid.DisplayName + "' is a normal vehicle again. (Rename any '" + C.SwitchTag + "' block too, or it will set itself up again.)");
                    return;
            }
            Context.Respond("Unknown option '" + first + "'.\n" + Help());
        }

        /// <summary>Chat commands already run on the game thread; the remote console may not, and wheels must only be touched there.</summary>
        void OnGame(Action a)
        {
            var game = Sandbox.MySandboxGame.Static;
            if (game == null || game.UpdateThread == null || System.Threading.Thread.CurrentThread.ManagedThreadId == game.UpdateThread.ManagedThreadId) { a(); return; }
            Context.Torch.InvokeBlocking(a);
        }

        void Admin()
        {
            if (!IsAdmin) { Context.Respond("Admins only."); return; }
            OnGame(AdminOnGame);
        }

        void AdminOnGame()
        {
            var sub = (Arg(1) ?? "").ToLowerInvariant();
            if (sub == "reload")
            {
                P.Driver.ReleaseAll();
                P.ReloadConfig();
                Context.Respond("GwTracks settings reloaded. Modes: " + Modes + ". Override mode " + C.OverrideMode + ", swap turn " + C.SwapTurn + ".");
                return;
            }
            if (sub == "list")
            {
                var lines = P.Book.Tanks.Take(25).Select(kv => kv.Key + "  " + (kv.Value.Name ?? "?") + "  " + kv.Value.Mode + (kv.Value.Drive ? "" : " (off)"));
                Context.Respond(P.Book.Tanks.Count + " tanks, " + P.Driver.ActiveCount + " turning right now.\n" + string.Join("\n", lines));
                return;
            }
            if (sub == "flip")
            {
                // For the first in-game test: cycles the fix-up if tanks turn wrong. Saved to GwTracks.json on next reload only if edited there.
                var order = new[] { OverrideModes.Relative, OverrideModes.InvertRight, OverrideModes.InvertLeft };
                int i = Array.IndexOf(order, C.OverrideMode);
                C.OverrideMode = order[(i + 1) % order.Length];
                P.Driver.ReleaseAll();
                Context.Respond("Override mode now '" + C.OverrideMode + "' (until restart; put it in GwTracks.json to keep it).");
                return;
            }
            if (sub == "swap")
            {
                C.SwapTurn = !C.SwapTurn;
                P.Driver.ReleaseAll();
                Context.Respond("Swap turn now " + C.SwapTurn + " (until restart; put it in GwTracks.json to keep it).");
                return;
            }
            Context.Respond("!tracks admin reload | list | flip | swap");
        }
    }
}
