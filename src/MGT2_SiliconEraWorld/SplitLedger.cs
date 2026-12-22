using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using MiyoStockMarket;

namespace Mgt2SiliconEraWorld
{
    internal static class SplitLedger
    {
        private static readonly Type Bridge = AccessTools.TypeByName("Mgt2SiliconEraBalance.PlayerStockSplit");
        private static readonly MethodInfo PreviewMethod = Bridge == null ? null : AccessTools.Method(Bridge, "Preview");
        private static readonly MethodInfo ApplyMethod = Bridge == null ? null : AccessTools.Method(Bridge, "TryApply");
        internal static int LastWeek = -1;

        internal sealed class Quote
        {
            internal string Status;
            internal float Price, PriceFactor;
            internal long Shares, PlayerShares;
            internal int Week, Cooldown;
        }

        internal static string T(string value) { return NativeOptimizationWindow.TranslateForBridge(value); }
        internal static string F(string format, params object[] args) { return string.Format(CultureInfo.CurrentCulture, T(format), args); }

        internal static Quote Preview(mainScript main, int factor)
        {
            return PreviewMethod == null
                ? new Quote { Status = "股市行情尚未就绪" }
                : Parse(PreviewMethod.Invoke(null, new object[] { main, factor, LastWeek }));
        }

        internal static string Execute(mainScript main, int factor)
        {
            if (!OpinionEngine.CanWrite(main)) return "联机模式只读";
            if (ApplyMethod == null) return "股市行情尚未就绪";
            var args = new object[] { main, factor, LastWeek, null };
            if (!(bool)ApplyMethod.Invoke(null, args)) return Parse(args[3]).Status;
            var result = Parse(args[3]);
            LastWeek = result.Week;
            ForbesRankingEngine.Invalidate();
            OpinionEngine.RebasePlayerQuote(result.PriceFactor);
            string action = factor > 0 ? "stock.split" : "stock.reversesplit";
            string ratio = factor > 0 ? "1:" + factor : (-factor) + ":1";
            OpinionEngine.Pulse(main, action, main.GetCompanyName(), ratio, 0, factor > 0 ? 5 : -3);
            PatentAndIpEngine.PostLeftNews(main, F("{0} 完成 {1} 股本调整", main.GetCompanyName(), ratio), 34);
            return "股本调整已完成";
        }

        private static Quote Parse(object result)
        {
            var t = result.GetType();
            return new Quote {
                Status = (string)t.GetField("Status").GetValue(result),
                Price = (float)t.GetField("Price").GetValue(result),
                PriceFactor = (float)t.GetField("PriceFactor").GetValue(result),
                Shares = (long)t.GetField("Shares").GetValue(result),
                PlayerShares = (long)t.GetField("PlayerShares").GetValue(result),
                Week = (int)t.GetField("Week").GetValue(result),
                Cooldown = (int)t.GetField("Cooldown").GetValue(result)
            };
        }

        internal static void Reset() { LastWeek = -1; }

        internal static void Write(List<string> lines)
        {
            if (LastWeek >= 0) lines.Add("V2SPLIT\t" + LastWeek.ToString(CultureInfo.InvariantCulture));
        }

        internal static bool Read(string[] p)
        {
            int value;
            if (p.Length > 1 && int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                LastWeek = Math.Max(-1, value);
            return true;
        }
    }

    internal static partial class OpinionEngine
    {
        internal static void RebasePlayerQuote(float factor)
        {
            if (!(factor > 0) || float.IsInfinity(factor)) return;
            _stockPrice *= factor;
            for (int i = 0; i < ForumQuotes.Count; i++) ForumQuotes[i] *= factor;
            Touch();
        }
    }
}


