using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwCleanup
{
    [Category("debris")]
    public class CleanupCommands : CommandModule
    {
        [Command("status", "Shows the debris cleanup mode and what it is tracking.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var p = CleanupPlugin.Instance;
            var c = p.Config;
            Context.Respond(
                "Debris cleanup: " + (c.TestMode ? "TEST (reports only)" : "LIVE (deletes)") +
                ". Tiny rule " + (c.TinyEnabled ? c.TinyMaxBlocks + " blocks or fewer, " + c.TinyMinutes + " min" : "off") +
                ". Wreck rule " + (c.WreckEnabled ? "on" : "off") +
                ". Large scrap rule " + (c.LargeEnabled ? "on" : "off") +
                ". Tracking " + p.LastTracked + " loose grids; last scan flagged " + p.LastCandidates + ".");
        }

        [Command("scan", "Shows tiny loose grids that a purge would delete right now. Deletes nothing.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Scan()
        {
            Context.Respond(CleanupPlugin.Instance.RunNow(false));
        }

        [Command("purge", "Deletes tiny loose grids now, without waiting. Type !debris purge to preview, then !debris purge confirm.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Purge()
        {
            var arg = (Context.Args.Count > 0 ? Context.Args[0] : "").ToLowerInvariant();
            if (arg != "confirm")
            {
                Context.Respond(CleanupPlugin.Instance.RunNow(false) + "\nTo delete these now, type: !debris purge confirm");
                return;
            }
            Context.Respond(CleanupPlugin.Instance.RunNow(true));
        }

        [Command("mode", "Type: !debris mode test  or  !debris mode live")]
        [Permission(MyPromoteLevel.Admin)]
        public void Mode()
        {
            var p = CleanupPlugin.Instance;
            var arg = (Context.Args.Count > 0 ? Context.Args[0] : "").ToLowerInvariant();
            if (arg == "test") p.Config.TestMode = true;
            else if (arg == "live") p.Config.TestMode = false;
            else { Context.Respond("Type: !debris mode test  or  !debris mode live"); return; }
            p.SaveConfig();
            Context.Respond("Debris cleanup is now " + (p.Config.TestMode ? "TEST (reports only)." : "LIVE (it will delete)."));
        }
    }
}
