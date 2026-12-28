// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;
using GwBundles.Core;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwBundles
{
    // GwAdmin: Staff tools, security and server health.
    // One Torch plugin that runs these old plugins as modules sharing one world scan and one tick loop.
    public class GwAdminPlugin : BundleHost
    {
        public static GwAdminPlugin Instance;
        public override string BundleName { get { return "GwAdmin"; } }

        public GwAdminPlugin() { Instance = this; }

        protected override IEnumerable<ModuleInfo> DefineModules()
        {
            yield return new ModuleInfo { Name = "AltitudeGunLock", OldFolder = "AltitudeGunLock", Marker = "AltitudeGunLock.cfg", Namespace = "AltitudeGunLock", About = "Guns switch off above the altitude limit.", Create = () => new global::AltitudeGunLock.AltitudeGunLockPlugin() };
            yield return new ModuleInfo { Name = "GregsFixButton", OldFolder = "GregFix", Marker = null, Namespace = "GregsFixButton", About = "Players fix their stuck grids.", Create = () => new global::GregsFixButton.FixPlugin() };
            yield return new ModuleInfo { Name = "GwPerfMonitor", OldFolder = "GwPerfMonitor", Marker = "GwPerfMonitor", Namespace = "GwPerfMonitor", About = "Logs server performance and freezes.", Create = () => new global::GwPerfMonitor.PerfPlugin() };
            yield return new ModuleInfo { Name = "GwNoSpacePod", OldFolder = "GwNoSpacePod", Marker = "GwNoSpacePod", Namespace = "GwNoSpacePod", About = "Blocks space pod respawns.", Create = () => new global::GwNoSpacePod.NoSpacePodPlugin() };
            yield return new ModuleInfo { Name = "GwAntiCheat", OldFolder = "GwAntiCheat", Marker = "GwAntiCheat.json", Namespace = "GwAntiCheat", About = "Catches flying/speed cheats (not installed yet).", Create = () => new global::GwAntiCheat.AntiCheatPlugin() };
            yield return new ModuleInfo { Name = "GwAdminBlocks", OldFolder = "GwAdminBlocks", Marker = "GwAdminBlocks", Namespace = "GwAdminBlocks", About = "Only staff can build admin-only blocks (Season 4).", Create = () => new global::GwAdminBlocks.AdminBlocksPlugin() };
            yield return new ModuleInfo { Name = "GwCleanup", OldFolder = "GW Cleanup", Marker = null, Namespace = "GwCleanup", About = "Debris cleanup and PvP lockdown (removed from server).", Create = () => new global::GwCleanup.CleanupPlugin() };
            yield return new ModuleInfo { Name = "GwDecoLimit", OldFolder = "GwDecoLimit", Marker = "GwDecoLimit", Namespace = "GwDecoLimit", About = "Limits decorative blocks per grid (not installed).", Create = () => new global::GwDecoLimit.DecoLimitPlugin() };
            yield return new ModuleInfo { Name = "GwConcreteConvert", OldFolder = "GwConcreteConvert", Marker = "GwConcreteConvert.json", Namespace = "GwConcreteConvert", About = "Swaps old concrete blocks (not installed).", Create = () => new global::GwConcreteConvert.Game.ConvertPlugin() };
        }
    }

    [Category("gwadmin")]
    public class GwAdminCommands : CommandModule
    {
        [Command("status", "Shows which GwAdmin modules run and how much tick time each one uses.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status() { Context.Respond(GwAdminPlugin.Instance.StatusText()); }

        [Command("on", "Switches a module on (after a restart). Example: !gwadmin on AltitudeGunLock")]
        [Permission(MyPromoteLevel.Admin)]
        public void On(string module) { Context.Respond(GwAdminPlugin.Instance.SetModule(module, true)); }

        [Command("off", "Switches a module off (after a restart). Example: !gwadmin off AltitudeGunLock")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off(string module) { Context.Respond(GwAdminPlugin.Instance.SetModule(module, false)); }

        [Command("resetstats", "Clears the timing numbers shown by status.")]
        [Permission(MyPromoteLevel.Admin)]
        public void ResetStats() { GwAdminPlugin.Instance.ResetPeaks(); Context.Respond("Timing numbers cleared."); }
    }
}
