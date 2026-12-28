// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System.Collections.Generic;
using GwBundles.Core;
using Torch.Commands;
using Torch.Commands.Permissions;
using VRage.Game.ModAPI;

namespace GwBundles
{
    // GwCombat: Weapons, missiles, NPC infantry and damage.
    // One Torch plugin that runs these old plugins as modules sharing one world scan and one tick loop.
    public class GwCombatPlugin : BundleHost
    {
        public static GwCombatPlugin Instance;
        public override string BundleName { get { return "GwCombat"; } }

        public GwCombatPlugin() { Instance = this; }

        protected override IEnumerable<ModuleInfo> DefineModules()
        {
            yield return new ModuleInfo { Name = "GwInfantry", OldFolder = "GWInfantry", Marker = "GwInfantry.json", Namespace = "GwInfantry", About = "NPC infantry (1.11.9).", Create = () => new global::GwInfantry.Game.InfantryPlugin() };
            yield return new ModuleInfo { Name = "GwHacking", OldFolder = "GwHacking", Marker = "GwHacking.json", Namespace = "GwHacking", About = "Hacking computer (not installed).", Create = () => new global::GwHacking.HackingPlugin() };
            yield return new ModuleInfo { Name = "GwArmor", OldFolder = "GwArmor", Marker = "GwArmor.json", Namespace = "GwArmor", About = "Armor conversion (not installed).", Create = () => new global::GwArmor.Game.ArmorPlugin() };
        }
    }

    [Category("gwcombat")]
    public class GwCombatCommands : CommandModule
    {
        [Command("status", "Shows which GwCombat modules run and how much tick time each one uses.")]
        [Permission(MyPromoteLevel.Admin)]
        public void Status() { Context.Respond(GwCombatPlugin.Instance.StatusText()); }

        [Command("on", "Switches a module on (after a restart). Example: !gwcombat on GwInfantry")]
        [Permission(MyPromoteLevel.Admin)]
        public void On(string module) { Context.Respond(GwCombatPlugin.Instance.SetModule(module, true)); }

        [Command("off", "Switches a module off (after a restart). Example: !gwcombat off GwInfantry")]
        [Permission(MyPromoteLevel.Admin)]
        public void Off(string module) { Context.Respond(GwCombatPlugin.Instance.SetModule(module, false)); }

        [Command("resetstats", "Clears the timing numbers shown by status.")]
        [Permission(MyPromoteLevel.Admin)]
        public void ResetStats() { GwCombatPlugin.Instance.ResetPeaks(); Context.Respond("Timing numbers cleared."); }
    }
}
