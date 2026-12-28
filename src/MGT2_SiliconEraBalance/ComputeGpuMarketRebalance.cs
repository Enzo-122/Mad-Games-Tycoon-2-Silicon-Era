using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using Mgt2Industry;

namespace Mgt2SiliconEraBalance
{
    internal static class ComputeGpuMarketRebalance
    {
        // Multipliers in tenths. Interpolating with integers keeps the sales curve deterministic.
        private static readonly int[] AnchorYears = { 2012, 2013, 2015, 2016, 2019, 2020, 2022, 2023, 2025, 2026, 2030 };
        private static readonly int[] AnchorTenths = { 10, 16, 35, 55, 140, 220, 400, 520, 700, 850, 1350 };
        private static ConfigEntry<bool> _enabled;
        // Bind code once. The delegate never holds a game, a policy snapshot or an owner object.
        private static Func<float> _readDemand;
        private static bool _triedBridge;
        private static float Policy()
        {
            if (!_triedBridge)
            {
                _triedBridge = true;
                Type api = Type.GetType("Mgt2SiliconEraWorld.StudioEconomy, MGT2_SiliconEraWorld", false);
                MethodInfo method = api == null ? null : api.GetMethod("ComputeDemandFactor", BindingFlags.Public | BindingFlags.Static);
                if (method != null) _readDemand = Delegate.CreateDelegate(typeof(Func<float>), method, false) as Func<float>;
            }
            if (_readDemand == null) return 1f;
            float value = _readDemand();
            return value >= .40f && value <= 1.33f ? value : 1f;
        }

        internal static void Bind(ConfigFile config)
        {
            _enabled = config.Bind("Management", "EnableComputeGpuEraScaling", true,
                "Scale compute card demand and segment capacity for the current year.");
        }

        internal static int Install(Harmony harmony)
        {
            var arguments = new[] { typeof(GpuDesign), typeof(int) };
            var target = AccessTools.Method(typeof(GpuBusiness), "TargetSales", arguments);
            var capacity = AccessTools.Method(typeof(GpuBusiness), "SegmentCapacity", arguments);
            if (!IsSupported(target) || !IsSupported(capacity))
            {
                SiliconEraBalancePlugin.Log.LogWarning("Could not bind the compute GPU market curve.");
                return 0;
            }

            var postfix = new HarmonyMethod(typeof(ComputeGpuMarketRebalance), "ScaleComputeMarket");
            harmony.Patch(target, postfix: postfix);
            harmony.Patch(capacity, postfix: postfix);
            return 2;
        }

        private static bool IsSupported(MethodInfo method)
        {
            return method != null && method.IsStatic && method.ReturnType == typeof(int);
        }

        internal static int Scale(int units, int year)
        {
            if (year <= 2012) return units;

            int numerator = 1600;
            int denominator = 10;
            if (year <= 2030)
            {
                int right = 1;
                while (year > AnchorYears[right]) right++;
                int span = AnchorYears[right] - AnchorYears[right - 1];
                int elapsed = year - AnchorYears[right - 1];
                numerator = AnchorTenths[right - 1] * (span - elapsed) + AnchorTenths[right] * elapsed;
                denominator = span * 10;
            }
            else if (year < 2040)
            {
                // Over the final ten years, taper the annual increment to zero at the cap.
                int yearsToCap = 2040 - year;
                numerator = 160000 - 250 * yearsToCap * yearsToCap;
                denominator = 1000;
            }

            long scaled = ((long)units * numerator + denominator / 2) / denominator;
            return (int)Math.Min(int.MaxValue, Math.Max(0L, scaled));
        }

        private static void ScaleComputeMarket(GpuDesign __0, int __1, ref int __result)
        {
            // Original segment capacities exceed the sales targets for every compute tier.
            // Applying the same monotonic, saturating transform preserves that ordering.
            if (_enabled != null && _enabled.Value && __0 != null && __0.market == CardMarket.Compute)
            {
                int units = Scale(__result, __1);
                double scaled = Math.Round((double)units * Policy(), MidpointRounding.AwayFromZero);
                __result = (int)Math.Min((double)int.MaxValue, scaled);
            }
        }
    }
}
