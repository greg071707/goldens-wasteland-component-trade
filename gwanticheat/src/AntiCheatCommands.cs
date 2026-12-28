// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwAntiCheat
{
    // !ac status | reload | on | off      (Moderator and up)
    public class AntiCheatCommands : CommandModule
    {
        [Command("ac", "Anti-cheat: !ac status | reload | on | off")]
        [Permission(MyPromoteLevel.Moderator)]
        public void Ac()
        {
            var p = AntiCheatPlugin.Instance;
            var arg = Context.Args.Count > 0 ? Context.Args[0].ToLowerInvariant() : "status";
            switch (arg)
            {
                case "status": Context.Respond(p.Guard.Status()); break;
                case "reload":
                    string err;
                    Context.Respond(p.TryLoad(out err) ? "Reloaded GwAntiCheat.json. " + p.Guard.Status() : "Could not read GwAntiCheat.json (" + (err ?? "missing") + "). Old settings kept.");
                    break;
                case "on": p.Config.Enabled = true; p.SaveConfig(); Context.Respond("Anti-cheat ON."); break;
                case "off": p.Config.Enabled = false; p.SaveConfig(); Context.Respond("Anti-cheat OFF until !ac on."); break;
                default: Context.Respond("Use !ac status, !ac reload, !ac on or !ac off."); break;
            }
        }
    }
}
