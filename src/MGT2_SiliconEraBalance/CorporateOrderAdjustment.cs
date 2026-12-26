using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using MiyoStockMarket;

namespace Mgt2SiliconEraBalance
{
    internal static class CorporateOrderAdjustment
    {
        private static ConfigEntry<bool> _realStockEnabled;
        private static ConfigEntry<int> _blockSplitsUntil;

        private sealed class OrderState
        {
            internal List<LimitOrder> Orders;
            internal long Shares;
            internal StockCorporateEvent LastAction;
        }

        internal static void Install(Harmony owner)
        {
            var harmony = new Harmony(owner.Id + ".corporateorders");
            try
            {
                var realStock = AccessTools.TypeByName("Mgt2RealStock.RealStockPlugin");
                if (realStock != null)
                {
                    var instance = AccessTools.Field(realStock, "Instance").GetValue(null);
                    if (instance != null)
                    {
                        _realStockEnabled = AccessTools.Field(realStock, "cfgEnabled").GetValue(instance) as ConfigEntry<bool>;
                        _blockSplitsUntil = AccessTools.Field(realStock, "cfgSplitBlockUntil").GetValue(instance) as ConfigEntry<int>;
                    }
                }

                var native = AccessTools.Method(typeof(StockMarketManager), "ApplyCorporateAction", new[] {
                    typeof(StockCompany), typeof(float), typeof(CorporateActionType), typeof(int), typeof(int), typeof(List<LimitOrder>) });
                Patch(harmony, native, "BeforeAction", "AfterAction");
                Patch(harmony, AccessTools.Method(typeof(StockMarketManager), "CompleteLoad"), null, "AfterLoad");
                var snapshots = AccessTools.TypeByName("Mgt2Industry.MarketSnapshots");
                if (snapshots != null)
                    Patch(harmony, AccessTools.Method(snapshots, "ApplyValues"), "BeforeSnapshot", "AfterSnapshot");
            }
            catch (Exception ex)
            {
                harmony.UnpatchSelf();
                SiliconEraBalancePlugin.Log.LogWarning("[StockRepair] Corporate order hooks unavailable: " + ex.Message);
            }
        }

        private static void Patch(Harmony harmony, MethodBase target, string prefix, string postfix)
        {
            if (target == null) throw new MissingMethodException(prefix);
            harmony.Patch(target,
                prefix: prefix == null ? null : new HarmonyMethod(typeof(CorporateOrderAdjustment), prefix) { priority = Priority.First },
                postfix: new HarmonyMethod(typeof(CorporateOrderAdjustment), postfix) { priority = Priority.First });
        }

        private static bool Blocked(int gameWeek)
        {
            if (gameWeek < 0 || _realStockEnabled == null || !_realStockEnabled.Value ||
                _blockSplitsUntil == null || _blockSplitsUntil.Value <= 0) return false;
            int year, month, week;
            MarketCalendar.SplitWeekIndex(gameWeek, out year, out month, out week);
            return year < _blockSplitsUntil.Value;
        }

        private static bool BeforeAction(StockCompany __0, CorporateActionType __2, int __3,
            ref List<LimitOrder> __5, out OrderState __state)
        {
            __state = null;
            // PlayerStockSplit validates exact lots and updates its own orders.
            if (__0 == null || __0.IsPlayer || (__2 != CorporateActionType.Split && __2 != CorporateActionType.ReverseSplit))
                return true;
            if (Blocked(__3)) return false;
            __state = TakeOrders(__0, ref __5);
            return true;
        }

        private static void AfterAction(StockCompany __0, bool __result, OrderState __state)
        {
            if (__result && __state != null)
                ScaleOrders(__state.Orders, __0.ID, __state.Shares, __0.StockShares);
        }

        private static void AfterLoad(StockMarketManager __instance)
        {
            if (__instance.LimitOrders != null)
                __instance.LimitOrders.RemoveAll(order => order != null && order.Amount <= 0);
        }

        private static void BeforeSnapshot(StockCompany __1, ref List<LimitOrder> __2, out OrderState __state)
        {
            __state = __1 == null || __1.IsPlayer ? null : TakeOrders(__1, ref __2);
        }

        private static void AfterSnapshot(StockCompany __1, bool __result, OrderState __state)
        {
            if (!__result || __state == null) return;

            // Replay a continuous sequence when an update includes multiple new actions.
            // Coalescing them into one ratio can resurrect a fractional order canceled by an earlier action.
            var actions = __1.CorporateEvents;
            int first = FirstNewAction(actions, __state.LastAction, __state.Shares, __1.StockShares);
            if (first >= 0)
            {
                for (int i = first; i < actions.Count; i++)
                    ScaleOrders(__state.Orders, __1.ID, actions[i].OldShares, actions[i].NewShares);
            }
            else ScaleOrders(__state.Orders, __1.ID, __state.Shares, __1.StockShares);
        }

        private static OrderState TakeOrders(StockCompany company, ref List<LimitOrder> orders)
        {
            if (orders == null || orders.Count == 0) return null;
            var actions = company.CorporateEvents;
            var state = new OrderState {
                Orders = orders, Shares = company.StockShares,
                LastAction = actions == null || actions.Count == 0 ? null : actions[actions.Count - 1]
            };
            orders = null;
            return state;
        }

        private static int FirstNewAction(List<StockCorporateEvent> actions, StockCorporateEvent previous,
            long oldShares, long newShares)
        {
            if (actions == null || actions.Count == 0 || oldShares <= 0 || newShares <= 0 ||
                (previous == null && oldShares == newShares)) return -1;
            for (int i = actions.Count - 1; i >= 0; i--)
            {
                var action = actions[i];
                if (action == null) break;
                if (previous != null && SameAction(action, previous))
                    return newShares == oldShares ? i + 1 : -1;
                if (action.NewShares != newShares || action.OldShares <= 0) break;
                newShares = action.OldShares;
                if (previous == null && newShares == oldShares) return i;
            }
            return -1;
        }

        private static bool SameAction(StockCorporateEvent action, StockCorporateEvent previous)
        {
            return action.GameWeek == previous.GameWeek && action.Type == previous.Type &&
                action.OldShares == previous.OldShares && action.NewShares == previous.NewShares &&
                action.OldPrice == previous.OldPrice && action.NewPrice == previous.NewPrice;
        }

        private static void ScaleOrders(List<LimitOrder> orders, int companyId, long oldShares, long newShares)
        {
            if (oldShares <= 0 || newShares <= 0 || oldShares == newShares) return;
            double ratio = (double)newShares / oldShares;
            for (int i = orders.Count - 1; i >= 0; i--)
            {
                var order = orders[i];
                if (order == null || order.CompanyId != companyId) continue;
                // Use the same whole-lot rule and size cap as the multiplayer market.
                long amount = (long)Math.Min(1000000000000d, Math.Floor(order.Amount * ratio));
                float price = (float)(order.LimitPrice / ratio);
                if (amount <= 0 || !(price > 0f) || float.IsInfinity(price))
                {
                    orders.RemoveAt(i);
                    continue;
                }
                order.Amount = amount;
                order.LimitPrice = price;
            }
        }
    }
}
