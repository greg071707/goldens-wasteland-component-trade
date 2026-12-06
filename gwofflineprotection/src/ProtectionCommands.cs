using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwOfflineProtection
{
    // !protection                 any player: which of your grids are protected when you're offline
    // !protection status          admin: counts
    // !protection reload          admin: re-read GwOfflineProtection.json and check again now
    // !protection restoreall      admin: switch back on every block this plugin switched off (before removing it)
    public class ProtectionCommands : CommandModule
    {
        [Command("protection", "Shows which of your grids get offline protection (only grids near a friendly base do). Admins: !protection status | reload | restoreall")]
        [Permission(MyPromoteLevel.None)]
        public void Protection()
        {
            var p = OfflineProtectionPlugin.Instance;
            var arg = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "";
            bool admin = Context.Player == null || Context.Player.PromoteLevel >= MyPromoteLevel.Admin;

            if (arg == "")
            {
                if (Context.Player == null) { Context.Respond(p.Protector.AdminStatus()); return; }
                Context.Respond(p.Protector.PlayerReport(Context.Player.IdentityId));
                return;
            }
            if (!admin) { Context.Respond("Only admins can use !protection " + arg + ". Type !protection to check your own grids."); return; }

            if (arg == "status") Context.Respond(p.Protector.AdminStatus());
            else if (arg == "reload")
            {
                string err;
                if (p.TryLoad(out err)) { p.Protector.RequestScan(); Context.Respond("Reloaded. TestMode=" + p.Config.TestMode + ", base radius " + Protector.Km(p.Config.BaseRadiusMeters) + ". Checking now."); }
                else Context.Respond("Could not read GwOfflineProtection.json (" + (err ?? "missing") + "). Old settings kept.");
            }
            else if (arg == "restoreall") Context.Respond("Switched back on " + p.Protector.RestoreAll() + " blocks and forgot every record.");
            else Context.Respond("Unknown option '" + arg + "'. Use !protection, !protection status, !protection reload or !protection restoreall.");
        }
    }
}
