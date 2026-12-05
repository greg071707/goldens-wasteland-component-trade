using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwCleanup
{
    // Top-level commands (no category): !pvp, !pvp status, !pvpoff
    public class PvpCommands : CommandModule
    {
        [Command("pvp", "PvP lockdown ON: switches off welders, drills, refineries, assemblers, projectors, lights and pistons and keeps them off until !pvpoff. !pvp status shows the state.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Pvp()
        {
            var arg = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "";
            var pvp = CleanupPlugin.Instance.Pvp;
            Context.Respond(arg == "status" ? pvp.Status() : pvp.Start());
        }

        [Command("pvpoff", "PvP lockdown OFF: switches back on only the blocks that were on before !pvp.")]
        [Permission(MyPromoteLevel.Admin)]
        public void PvpOff()
        {
            Context.Respond(CleanupPlugin.Instance.Pvp.Stop());
        }
    }
}
