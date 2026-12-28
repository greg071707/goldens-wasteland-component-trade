// Copyright (c) 2026 Golden's Wasteland (Greg, Napoleon and Golden/Agginreggin). All rights reserved. See LICENSE.txt.
using System;
using System.Reflection;
using NLog;
using Sandbox.Game.GameSystems.BankingAndCurrency;
using Sandbox.Game.World;
using Torch.API;
using Torch.API.Managers;
using Torch.Managers.PatchManager;
using VRage.Game.ModAPI;

namespace GwStore
{
    // Keeps credits out of the owner's hands on linked stores.
    //
    // For "custom" store items the game (MyStoreBlock):
    // - sells an offer by creating the items for the buyer, taking the price from the buyer and paying it to
    //   the store owner's faction (BuyPhysicalItemInternal);
    // - buys for an order by removing the items from the seller and paying the seller out of the owner's
    //   faction account, refusing if that account is short (SellToStation with ignoreStation = true).
    //
    // On linked stores we undo the faction side of both, so the money players pay disappears and the money
    // players are paid comes from nowhere. The owner's faction balance never changes.
    public static class StorePatches
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        // Game thread only, so plain statics are fine.
        private static IMyStoreItem _buyItem;
        private static int _buyBefore;

        private static IMyStoreItem _sellItem;
        private static int _sellBefore;
        private static long _sellFaction;
        private static long _sellCredit;

        public static bool Applied;

        public static void Apply(ITorchBase torch)
        {
            try
            {
                var storeType = typeof(MySession).Assembly.GetType("Sandbox.Game.Entities.Blocks.MyStoreBlock");
                const BindingFlags inst = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                var buy = storeType == null ? null : storeType.GetMethod("BuyPhysicalItemInternal", inst);
                var sell = storeType == null ? null : storeType.GetMethod("SellToStation", inst);
                if (buy == null || sell == null)
                {
                    Log.Error("GwStore: store methods not found (game update?). Linked stores would pay owners, so trading rules are NOT applied.");
                    return;
                }

                var pm = torch.Managers.GetManager<PatchManager>();
                var ctx = pm.AcquireContext();
                const BindingFlags st = BindingFlags.Static | BindingFlags.Public;
                ctx.GetPattern(buy).Prefixes.Add(typeof(StorePatches).GetMethod(nameof(BuyPrefix), st));
                ctx.GetPattern(buy).Suffixes.Add(typeof(StorePatches).GetMethod(nameof(BuySuffix), st));
                ctx.GetPattern(sell).Prefixes.Add(typeof(StorePatches).GetMethod(nameof(SellPrefix), st));
                ctx.GetPattern(sell).Suffixes.Add(typeof(StorePatches).GetMethod(nameof(SellSuffix), st));
                // Ordinary (non-custom) trades on a linked store would use the owner's own money and cargo.
                // That can only happen for a moment after a store is pasted, before GwStore refills it; block them.
                foreach (var name in new[] { "SellToPlayer", "BuyPhysicalItemFromPlayer" })
                {
                    var m = storeType.GetMethod(name, inst);
                    if (m != null) ctx.GetPattern(m).Prefixes.Add(typeof(StorePatches).GetMethod(nameof(BlockOnLinked), st));
                }
                pm.Commit();
                Applied = true;
                Log.Info("GwStore: store patches applied.");
            }
            catch (Exception e)
            {
                Log.Error(e, "GwStore: could not patch the store block.");
            }
        }

        private static bool Linked(Sandbox.ModAPI.IMyStoreBlock store)
        {
            var p = GwStorePlugin.Instance;
            return p != null && store != null && p.IsActive(store);
        }

        public static bool BlockOnLinked(Sandbox.ModAPI.IMyStoreBlock __instance)
        {
            try { return !Linked(__instance); }
            catch { return true; }
        }

        // ---- a player buys an offer ----

        public static void BuyPrefix(Sandbox.ModAPI.IMyStoreBlock __instance, IMyStoreItem storeItem)
        {
            _buyItem = null;
            try
            {
                if (storeItem == null || !Linked(__instance)) return;
                _buyItem = storeItem;
                _buyBefore = storeItem.Amount;
            }
            catch (Exception e) { Log.Error(e, "GwStore buy prefix"); }
        }

        public static void BuySuffix(IMyStoreItem storeItem, IMyFaction faction, long totalPrice)
        {
            try
            {
                if (_buyItem == null || !ReferenceEquals(_buyItem, storeItem)) return;
                // Amount only drops when the sale went through.
                if (faction != null && totalPrice > 0 && storeItem.Amount < _buyBefore)
                    MyBankingSystem.ChangeBalance(faction.FactionId, -totalPrice);
            }
            catch (Exception e) { Log.Error(e, "GwStore buy suffix"); }
            finally { _buyItem = null; }
        }

        // ---- a player sells to an order ----

        public static void SellPrefix(Sandbox.ModAPI.IMyStoreBlock __instance, long id, int amount, bool ignoreStation)
        {
            _sellItem = null;
            try
            {
                if (!ignoreStation || amount <= 0 || !Linked(__instance)) return;
                var item = __instance.GetStoreItemById(id);
                if (item == null || !item.IsCustomStoreItem || amount > item.Amount) return;
                var faction = MySession.Static.Factions.TryGetPlayerFaction(__instance.OwnerId);
                if (faction == null) return;

                // Same sum the game works out (with the friendly bonus at 1, as it is for these stores).
                float bonus = 1f;
                long credit = (long)((float)((long)item.PricePerUnit * (long)amount) * bonus);
                if (credit <= 0) return;

                // Lend the faction the payout; the suffix takes it back if nothing was sold.
                MyBankingSystem.ChangeBalance(faction.FactionId, credit);
                _sellItem = item;
                _sellBefore = item.Amount;
                _sellFaction = faction.FactionId;
                _sellCredit = credit;
            }
            catch (Exception e) { Log.Error(e, "GwStore sell prefix"); }
        }

        public static void SellSuffix()
        {
            try
            {
                if (_sellItem == null) return;
                // Sold: the game already paid the seller out of the loan, so the faction is back where it was.
                // Not sold: take the loan back.
                if (_sellItem.Amount >= _sellBefore)
                    MyBankingSystem.ChangeBalance(_sellFaction, -_sellCredit);
            }
            catch (Exception e) { Log.Error(e, "GwStore sell suffix"); }
            finally { _sellItem = null; }
        }
    }
}
