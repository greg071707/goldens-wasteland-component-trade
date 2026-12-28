// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;
using GwBundles.Core;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwBundles
{
    // GwWorld: Planet and world: solar night, plus the Season 4 water, caves, ore refill and spiders.
    // One Torch plugin that runs these old plugins as modules sharing one world scan and one tick loop.
    public class GwWorldPlugin : BundleHost
    {
        public static GwWorldPlugin Instance;
        public override string BundleName { get { return "GwWorld"; } }

        public GwWorldPlugin() { Instance = this; }

        protected override IEnumerable<ModuleInfo> DefineModules()
        {
            yield return new ModuleInfo { Name = "GwWater", OldFolder = "GwWater", Marker = "GwWater.json", Namespace = "GwWater", About = "Season 4 ocean and submarines.", Create = () => new global::GwWater.WaterPlugin() };
            yield return new ModuleInfo { Name = "GwCaves", OldFolder = "GwCaves", Marker = "GwCaves.json", Namespace = "GwCaves", About = "Season 4 base-building caves.", Create = () => new global::GwCaves.CavesPlugin() };
            yield return new ModuleInfo { Name = "GwVoxelRefill", OldFolder = "GwVoxelRefill", Marker = "GwVoxelRefill.json", Namespace = "GwVoxelRefill", About = "Season 4 mining-hole refill.", Create = () => new global::GwVoxelRefill.RefillPlugin() };
            yield return new ModuleInfo { Name = "GwSpiders", OldFolder = "GwSpiders", Marker = "GwSpiders.json", Namespace = "GwSpiders", About = "Season 4 spider nests.", Create = () => new global::GwSpiders.Game.SpidersPlugin() };
        }
    }

    [Category("gwworld")]
    public class GwWorldCommands : CommandModule
    {
        [Command("status", "Shows which GwWorld modules run and how much tick time each one uses.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status() { Context.Respond(GwWorldPlugin.Instance.StatusText()); }

        [Command("on", "Switches a module on (after a restart). Example: !gwworld on GwWater")]
        [Permission(MyPromoteLevel.Admin)]
        public void On(string module) { Context.Respond(GwWorldPlugin.Instance.SetModule(module, true)); }

        [Command("off", "Switches a module off (after a restart). Example: !gwworld off GwWater")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off(string module) { Context.Respond(GwWorldPlugin.Instance.SetModule(module, false)); }

        [Command("resetstats", "Clears the timing numbers shown by status.")]
        [Permission(MyPromoteLevel.Admin)]
        public void ResetStats() { GwWorldPlugin.Instance.ResetPeaks(); Context.Respond("Timing numbers cleared."); }
    }
}
