// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using NLog;
using Torch.Managers.PatchManager;

namespace GwWater
{
    [PatchShim]
    public static class OxygenPatch
    {
        public static void Patch(PatchContext ctx)
        {
            try
            {
                var target = DeepSea.FindOxygen();
                if (target != null) { ctx.GetPattern(target).Suffixes.Add(DeepSea.OxygenSuffix); DeepSea.OxygenState = "on"; }
                else DeepSea.OxygenState = "not available: the game's oxygen method was not found";
            }
            catch (Exception e) { DeepSea.OxygenState = "not available: " + e.Message; }
            LogManager.GetCurrentClassLogger().Info("GwWater: no air under water: " + DeepSea.OxygenState + ".");
        }
    }
}
