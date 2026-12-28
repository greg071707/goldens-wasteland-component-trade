// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;

namespace GwConcreteConvert.Core
{
    // The old AQD concrete IDs ("gregs tools", 6572103, and the earlier 6560171 / 6572049 uploads) and their
    // twins in Golden's Building Blocks Mod (mod.io 6572679). Same rules as the Dec 4 world swap (GwConcreteSwap)
    // and the optimizer site's "Convert old concrete" mode, so every tool turns an old ID into the same new one.
    //
    //   AQD_BR_...                     -> GW_BR_...               (ramps, extenders, panels)
    //   AQD_Condensed_...              -> GW_CondensedArmor_...   (condensed heavy armor)
    //   AQD_LG_...                     -> GW_LG_...               (basic concrete shapes)
    //   AQD_Comp_Concrete              -> GW_Concrete             (concrete component)
    //   AQD_BP_StoneIngot_To_Concrete  -> GW_Concrete             (assembler blueprint)
    public static class OldConcrete
    {
        public const string Prefix = "AQD_";

        public static bool IsOld(string subtype)
        {
            return subtype != null && subtype.StartsWith(Prefix, StringComparison.Ordinal);
        }

        /// New subtype for an old one, or null when it is not an old ID this plugin knows.
        public static string Map(string old)
        {
            if (!IsOld(old)) return null;
            if (old == "AQD_Comp_Concrete" || old == "AQD_BP_StoneIngot_To_Concrete") return "GW_Concrete";
            if (old.Length > 7 && old.StartsWith("AQD_BR_", StringComparison.Ordinal)) return "GW_BR_" + old.Substring(7);
            if (old.Length > 14 && old.StartsWith("AQD_Condensed_", StringComparison.Ordinal)) return "GW_CondensedArmor_" + old.Substring(14);
            if (old.Length > 7 && old.StartsWith("AQD_LG_", StringComparison.Ordinal)) return "GW_LG_" + old.Substring(7);
            return null;
        }
    }
}
