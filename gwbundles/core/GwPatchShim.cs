using System;

namespace GwBundles.Core
{
    // Replaces Torch's [PatchShim] inside bundles. Torch applies every [PatchShim] class in a plugin DLL,
    // which would patch the game even for modules that are switched off. The bundle applies these
    // only for modules that are on, just before the module starts.
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class GwPatchShimAttribute : Attribute { }
}
