// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;
using GwBundles.Core;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwBundles
{
    // GwCommunity: Players, economy and events.
    // One Torch plugin that runs these old plugins as modules sharing one world scan and one tick loop.
    public class GwCommunityPlugin : BundleHost
    {
        public static GwCommunityPlugin Instance;
        public override string BundleName { get { return "GwCommunity"; } }

        public GwCommunityPlugin() { Instance = this; }

        protected override IEnumerable<ModuleInfo> DefineModules()
        {
            yield return new ModuleInfo { Name = "GwTrade", OldFolder = "GwTrade", Marker = "GwTrade.json", Namespace = "GwTrade", About = "Trade bills and payments.", Create = () => new global::GwTrade.GwTradePlugin() };
            yield return new ModuleInfo { Name = "GwStore", OldFolder = "GwStore", Marker = "GwStore.json", Namespace = "GwStore", About = "Admin stores that refill (Season 4).", Create = () => new global::GwStore.GwStorePlugin() };
            yield return new ModuleInfo { Name = "GwFactionIcons", OldFolder = "GwFactionIcons", Marker = "GwFactionIcons.json", Namespace = "GwFactionIcons", About = "Paid custom faction icons (not installed).", Create = () => new global::GwFactionIcons.IconsPlugin() };
            yield return new ModuleInfo { Name = "GwLiveMap", OldFolder = "GwLiveMap", Marker = "GwLiveMap", Namespace = "GwLiveMap", About = "Live map feed (not installed).", Create = () => new global::GwLiveMap.LiveMapPlugin() };
            yield return new ModuleInfo { Name = "GwMusic", OldFolder = "GwMusic", Marker = "GwMusic.json", Namespace = "GwMusic", About = "Who hears which song, with the GW Music mod (not installed).", Create = () => new global::GwMusic.MusicPlugin() };
        }
    }

    [Category("gwcommunity")]
    public class GwCommunityCommands : CommandModule
    {
        [Command("status", "Shows which GwCommunity modules run and how much tick time each one uses.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status() { Context.Respond(GwCommunityPlugin.Instance.StatusText()); }

        [Command("on", "Switches a module on (after a restart). Example: !gwcommunity on GwTrade")]
        [Permission(MyPromoteLevel.Admin)]
        public void On(string module) { Context.Respond(GwCommunityPlugin.Instance.SetModule(module, true)); }

        [Command("off", "Switches a module off (after a restart). Example: !gwcommunity off GwTrade")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off(string module) { Context.Respond(GwCommunityPlugin.Instance.SetModule(module, false)); }

        [Command("resetstats", "Clears the timing numbers shown by status.")]
        [Permission(MyPromoteLevel.Admin)]
        public void ResetStats() { GwCommunityPlugin.Instance.ResetPeaks(); Context.Respond("Timing numbers cleared."); }
    }
}
