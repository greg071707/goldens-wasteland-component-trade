// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using NLog;
using Torch.Managers.PatchManager;

namespace GwWater
{
    [PatchShim]
    public static class HazePatch
    {
        public static void Patch(PatchContext ctx)
        {
            try
            {
                if (Haze.Ready)
                {
                    ctx.GetPattern(Haze.Sync).Prefixes.Add(Haze.SyncPrefix);
                    ctx.GetPattern(Haze.Join).Suffixes.Add(Haze.JoinSuffix);
                    Haze.PatchState = "on";
                }
                else Haze.PatchState = "not available: the game's weather works in another way";
            }
            catch (Exception e) { Haze.PatchState = "not available: " + e.Message; }
            LogManager.GetCurrentClassLogger().Info("GwWater: haze under water: " + Haze.PatchState + ".");
        }
    }
}
