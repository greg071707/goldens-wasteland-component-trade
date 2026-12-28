// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;

namespace GwBundles.Core
{
    // Replaces Torch's [PatchShim] inside bundles. Torch applies every [PatchShim] class in a plugin DLL,
    // which would patch the game even for modules that are switched off. The bundle applies these
    // only for modules that are on, just before the module starts.
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class GwPatchShimAttribute : Attribute { }
}

namespace GwBundles.Core
{
    // For a command class that must not be auto-registered by Torch (it is internal, so Torch skips it):
    // the bundle registers it itself on the first tick after the world loaded, when Torch's own registration is done.
    // Used where a command shares its name with a category (KillFeed's !kills next to !kills help/top/...):
    // Torch refuses the command if the category got there first, so the bundle puts it onto that node.
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class GwLateCommandsAttribute : Attribute { }
}
