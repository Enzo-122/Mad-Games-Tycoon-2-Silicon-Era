using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MiyoStockMarket;

namespace Mgt2SiliconEraBalance
{
    public static class PlayerStockSplit
    {
        private static readonly FieldInfo Main = AccessTools.Field(typeof(StockMarketManager), "mS_");
        private static readonly FieldInfo Loading = AccessTools.Field(typeof(StockMarketManager), "loadSessionPending");
        private static readonly MethodInfo ApplyAction = AccessTools.Method(typeof(StockMarketManager), "ApplyCorporateAction",
            new[] { typeof(StockCompany), typeof(float), typeof(CorporateActionType), typeof(int), typeof(int), typeof(List<LimitOrder>) });
        private static readonly MethodInfo ScaleHolders = AccessTools.Method(typeof(StockMarketManager), "ScaleCorporateActionShareholders",
            new[] { typeof(StockCompany), typeof(long), typeof(long), typeof(int) });
        public const int CooldownWeeks = 24;

        public sealed class Quote
        {
            public int Week, Cooldown;
            internal int NativeWeek;
            public long Shares, PlayerShares;
            public float Price, PriceFactor;
            public string Status;
            internal float Ratio;
        }

        private static long SharesFor(long original, double ratio)
        {
            double amount = Math.Round(original * ratio, MidpointRounding.AwayFromZero);
            return amount >= 9223372036854775808d || amount < 0 ? -1 : (long)amount;
        }

        private sealed class OrderUpdate
        {
            internal LimitOrder Order;
            internal long Quantity;
            internal float Limit;
        }

        private static float BoundLimit(double limit, bool buy)
        {
            float nearest = (float)limit;
            if (float.IsInfinity(nearest) || (buy ? (double)nearest <= limit : (double)nearest >= limit))
                return nearest;
            int bits = BitConverter.ToInt32(BitConverter.GetBytes(nearest), 0);
            return BitConverter.ToSingle(BitConverter.GetBytes(buy ? bits - 1 : bits + 1), 0);
        }

        private static string PrepareOrder(LimitOrder order, int factor, out long quantity, out float limit)
        {
            quantity = 0;
            limit = 0;
            if (order.Amount <= 0 || !(order.LimitPrice > 0) || float.IsInfinity(order.LimitPrice))
                return "挂单数量或价格超出安全范围";
            if (factor < 0 && order.Amount % -factor != 0)
                return "挂单股数无法整除，请先撤销相关挂单";
            if (factor > 0 && order.Amount > long.MaxValue / factor)
                return "挂单数量或价格超出安全范围";

            quantity = factor > 0 ? order.Amount * factor : order.Amount / -factor;
            // Preserve the original buy ceiling and sell floor even if native share
            // rounding changes the effective price factor or the quote needs a float.
            limit = BoundLimit(factor > 0 ? (double)order.LimitPrice / factor :
                (double)order.LimitPrice * -factor, order.IsBuy);
            if (limit < .01f || float.IsInfinity(limit)) return "挂单数量或价格超出安全范围";
            return null;
        }

        public static Quote Preview(mainScript main, int factor, int lastWeek)
        {
            var quote = new Quote();
            StockMarketManager manager;
            StockCompany company;
            Inspect(main, factor, lastWeek, quote, out manager, out company);
            return quote;
        }

        private static void Inspect(mainScript main, int factor, int lastWeek, Quote quote,
            out StockMarketManager manager, out StockCompany company)
        {
            manager = StockMarketManager.Instance;
            company = null;
            if (factor != 2 && factor != 3 && factor != 5 && factor != 10 && factor != -2 && factor != -5 && factor != -10)
            { quote.Status = "请选择有效的拆合股比例"; return; }
            if (main == null || !main.officeLoaded || main.mpLobbyOpen || (main.save_ != null && main.save_.loadingSavegame) || manager == null || !manager.IsInitialized ||
                manager.Companies == null || manager.LimitOrders == null || Main == null || Loading == null ||
                ApplyAction == null || !ApplyAction.IsStatic || ApplyAction.ReturnType != typeof(bool) || ScaleHolders == null ||
                !ReferenceEquals(Main.GetValue(manager), main) || (bool)Loading.GetValue(manager))
            { quote.Status = "股市行情尚未就绪"; return; }

            quote.NativeWeek = manager.GetCurrentGameWeek();
            quote.Week = main.year * 48 + (main.month - 1) * 4 + Math.Max(0, Math.Min(3, main.week - 1));
            quote.Cooldown = lastWeek >= 0 && lastWeek <= quote.Week ? Math.Max(0, CooldownWeeks - (quote.Week - lastWeek)) : 0;
            company = manager.Companies.Find(c => c != null && c.IsPlayer && c.ID == main.myID);
            if (company == null || !company.IsListed || company.StockShares <= 0)
            { quote.Status = "公司上市后可管理股本"; return; }
            if (!(company.CurrentPrice > 0) || float.IsInfinity(company.CurrentPrice))
            { quote.Status = "股市行情尚未就绪"; return; }

            quote.Ratio = factor > 0 ? factor : 1f / -factor;
            quote.Shares = SharesFor(company.StockShares, quote.Ratio);
            if (quote.Shares <= 0 || SharesFor(company.PreviousStockShares, (double)quote.Shares / company.StockShares) < 0)
            { quote.Status = factor < 0 ? "合股后须保留至少 100,000 股" : "股本超出安全范围"; return; }
            double ratio = (double)quote.Shares / company.StockShares;
            quote.PriceFactor = (float)(1 / ratio);
            quote.Price = Math.Max(.01f, Math.Max(.01f, company.CurrentPrice) * quote.PriceFactor);
            if (float.IsInfinity(quote.Price))
            { quote.Status = "股本超出安全范围"; return; }

            // Use the same native share allocation rule for fractional lots and residual shares.
            var holdings = new StockCompany(company.ID, company.Name, true);
            if (company.Shareholders != null)
                foreach (var pair in company.Shareholders) holdings.Shareholders.Add(pair.Key, pair.Value);
            ScaleHolders.Invoke(null, new object[] { holdings, company.StockShares, quote.Shares, company.ID });
            holdings.Shareholders.TryGetValue(company.ID, out quote.PlayerShares);

            if (main.multiplayer) quote.Status = "联机模式只读";
            else if (MarketCalendar.IsClosed(main)) quote.Status = "休市中，开市后可执行";
            else if (quote.Cooldown > 0) quote.Status = "拆合股冷却中";
            else if (factor > 0 && quote.Price < 1) quote.Status = "拆股后股价不得低于 $1.00";
            else if (factor < 0 && quote.Shares < 100000) quote.Status = "合股后须保留至少 100,000 股";
            else foreach (var order in manager.LimitOrders)
            {
                if (order == null || order.CompanyId != company.ID) continue;
                long quantity;
                float limit;
                quote.Status = PrepareOrder(order, factor, out quantity, out limit);
                if (quote.Status != null) break;
            }
        }

        public static bool TryApply(mainScript main, int factor, int lastWeek, out Quote quote)
        {
            quote = new Quote();
            StockMarketManager manager;
            StockCompany company;
            Inspect(main, factor, lastWeek, quote, out manager, out company);
            if (quote.Status != null) return false;
            var kind = factor > 0 ? CorporateActionType.Split : CorporateActionType.ReverseSplit;
            var updates = new List<OrderUpdate>();
            foreach (var order in manager.LimitOrders)
            {
                if (order == null || order.CompanyId != company.ID) continue;
                var update = new OrderUpdate { Order = order };
                quote.Status = PrepareOrder(order, factor, out update.Quantity, out update.Limit);
                if (quote.Status != null) return false;
                updates.Add(update);
            }
            if (!(bool)ApplyAction.Invoke(null, new object[] { company, quote.Ratio, kind, quote.NativeWeek, company.ID, manager.LimitOrders }))
            { quote.Status = "交易所未执行股本调整"; return false; }

            // The native action only scales limit prices. Apply the whole-share
            // quantities and the rounded buy ceilings and sell floors.
            foreach (OrderUpdate update in updates)
            {
                update.Order.Amount = update.Quantity;
                update.Order.LimitPrice = update.Limit;
            }
            return true;
        }
    }
}


