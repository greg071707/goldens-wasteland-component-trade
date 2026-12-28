// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;
using GwBundles.Core;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwBundles
{
    // GwVehicles: Tracks, AI wheels, multigrid projector and vehicle helpers.
    // One Torch plugin that runs these old plugins as modules sharing one world scan and one tick loop.
    public class GwVehiclesPlugin : BundleHost
    {
        public static GwVehiclesPlugin Instance;
        public override string BundleName { get { return "GwVehicles"; } }

        public GwVehiclesPlugin() { Instance = this; }

        protected override IEnumerable<ModuleInfo> DefineModules()
        {
            yield return new ModuleInfo { Name = "GwTracks", OldFolder = "GW Tracks", Marker = "GwTracks.json", Namespace = "GwTracks", About = "Tank tracks.", Create = () => new global::GwTracks.Game.TracksPlugin() };
            yield return new ModuleInfo { Name = "GwMultigridProjector", OldFolder = "MultigridProjectorTorch", Marker = "MultigridProjector.cfg", Namespace = "MultigridProjectorServer", About = "Projectors build subgrids; !mgp copy/load.", Create = () => new global::MultigridProjectorServer.MultigridProjectorPlugin() };
            yield return new ModuleInfo { Name = "GwInstantProjector", OldFolder = "GW Instant Projector", Marker = "GwInstantProjector.cfg", Namespace = "GwInstantProjector", About = "Button panel Weld or !print builds a projection from cargo (not installed).", Create = () => new global::GwInstantProjector.PrinterPlugin() };
            yield return new ModuleInfo { Name = "GwCrashStop", OldFolder = "GwCrashStop", Marker = "GwCrashStop.json", Namespace = "GwCrashStop", About = "Stops your grid on a crash (not installed).", Create = () => new global::GwCrashStop.CrashStopPlugin() };
            yield return new ModuleInfo { Name = "GwWheelStow", OldFolder = "GwWheelStow", Marker = "GwWheelStow", Namespace = "GwWheelStow", About = "Stows parked vehicles (not installed).", Create = () => new global::GwWheelStow.WheelStowPlugin() };
        }
    }

    [Category("gwvehicles")]
    public class GwVehiclesCommands : CommandModule
    {
        [Command("status", "Shows which GwVehicles modules run and how much tick time each one uses.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status() { Context.Respond(GwVehiclesPlugin.Instance.StatusText()); }

        [Command("on", "Switches a module on (after a restart). Example: !gwvehicles on GwTracks")]
        [Permission(MyPromoteLevel.Admin)]
        public void On(string module) { Context.Respond(GwVehiclesPlugin.Instance.SetModule(module, true)); }

        [Command("off", "Switches a module off (after a restart). Example: !gwvehicles off GwTracks")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off(string module) { Context.Respond(GwVehiclesPlugin.Instance.SetModule(module, false)); }

        [Command("resetstats", "Clears the timing numbers shown by status.")]
        [Permission(MyPromoteLevel.Admin)]
        public void ResetStats() { GwVehiclesPlugin.Instance.ResetPeaks(); Context.Respond("Timing numbers cleared."); }
    }
}
