// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using NLog;
using Torch.Managers.PatchManager;

namespace GwWater
{
    [PatchShim]
    public static class SmoothPilotPatch
    {
        public static void Patch(PatchContext ctx)
        {
            try
            {
                var target = SmoothPilot.Find();
                if (target != null) ctx.GetPattern(target).Prefixes.Add(SmoothPilot.PrefixMethod);
            }
            catch (Exception e) { SmoothPilot.State = "not available: " + e.Message; }
            LogManager.GetCurrentClassLogger().Info("GwWater: smooth piloting in the water: " + SmoothPilot.State + ".");
        }
    }
}
