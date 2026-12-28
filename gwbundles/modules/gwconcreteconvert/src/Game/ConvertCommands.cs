// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwConcreteConvert.Game
{
    [Category("concrete")]
    [GwBundles.Core.GwLateCommands]
    internal class ConvertCommands : CommandModule
    {
        [Command("status", "Old concrete converter: what it converted since the server started.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status()
        {
            var p = ConvertPlugin.Instance;
            Context.Respond("Old concrete converter " + (p != null && p.Config.Enabled ? "ON" : "OFF") +
                            ". Since start: " + GridConverter.TotalGrids + " grids, " + GridConverter.TotalBlocks + " blocks, " +
                            GridConverter.TotalComponents + " components converted.\n" +
                            "Watching: " + (Patches.Active.Count == 0 ? "nothing" : string.Join(", ", Patches.Active)) +
                            (Patches.Failed.Count == 0 ? "" : "\nNOT watching: " + string.Join(", ", Patches.Failed)) +
                            "\nOld IDs with no match: " + GridConverter.UnknownSummary());
        }

        [Command("reload", "Reload GwConcreteConvert.json.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Reload()
        {
            string err;
            var ok = ConvertPlugin.Instance.Reload(out err);
            Context.Respond(ok ? "Config reloaded. Enabled=" + ConvertPlugin.Instance.Config.Enabled : "Reload failed: " + (err ?? "no config file"));
        }
    }
}
