using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwCleanup
{
    [Category("pvp")]
    public class PvpCommands : CommandModule
    {
        [Command("start", "PvP starts: switches cosmetic blocks (lights, sound, LCD panels) off once. Type !pvp start to preview, !pvp start confirm to do it.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Start() { Run(false); }

        [Command("end", "PvP is over: switches assemblers and refineries back on once. Type !pvp end to preview, !pvp end confirm to do it.")]
        [Permission(MyPromoteLevel.Admin)]
        public void End() { Run(true); }

        private void Run(bool ending)
        {
            var name = ending ? "end" : "start";
            var group = ending ? "production" : "cosmetic";
            var confirm = Context.Args.Count > 0 && Context.Args[0].ToLowerInvariant() == "confirm";
            var text = CleanupPlugin.Instance.SwitchBlocks(group, ending, confirm);
            Context.Respond(confirm ? text : text + " To do it, type: !pvp " + name + " confirm");
        }
    }
}
