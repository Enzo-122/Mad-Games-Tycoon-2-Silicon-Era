using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Mgt2Industry;

namespace Mgt2HardwareSuite
{
    public static class GpuRestock
    {
        private const long MinimumCashReserve = 50000L;
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        private static readonly MethodInfo SalesProjection = AccessTools.Method(typeof(GpuBusiness), "ProjectedSales",
            new[] { typeof(GpuState), typeof(int), typeof(int), typeof(GpuSynergy) });
        private static readonly FieldInfo IndustryStateField = typeof(IndustryPlugin).GetField("State", Members);
        private static readonly FieldInfo IndustryMainField = typeof(IndustryPlugin).GetField("Main", Members);
        private static readonly PropertyInfo IndustryEnabled = typeof(IndustryPlugin).GetProperty("OperationsEnabled", Members);
        private static readonly FieldInfo IndustrySynergyField = typeof(IndustryPlugin).GetField("GpuBonus", Members);
        private static readonly MethodInfo IndustryReady = typeof(IndustryPlugin).GetMethod("Ready", Members);
        private static bool _warned;

        private static string Key(GpuProduct item)
        {
            return item.design.year + "|" + (int)item.design.market + "|" + item.design.name;
        }

        private static bool CanProduce(GpuProduct item, int year)
        {
            return item != null && item.design != null && !item.discontinued && item.onMarket
                && item.researchWeeksLeft == 0 && item.design.year <= year;
        }

        private static HardwareSuiteState SaveState(mainScript main)
        {
            var suite = HardwareSuitePlugin.Instance;
            return suite != null && suite.IsGameReady && suite.Main == main && !main.multiplayer ? suite.State : null;
        }

        private static GpuState ActiveGpuState(mainScript main)
        {
            var owner = IndustryPlugin.Instance;
            if (!owner || !main || IndustryMainField == null || IndustryEnabled == null || IndustryReady == null
                || !(bool)IndustryEnabled.GetValue(owner, null) || !ReferenceEquals(IndustryMainField.GetValue(owner), main)
                || !(bool)IndustryReady.Invoke(owner, null)) return null;
            var state = IndustryStateField == null ? null : IndustryStateField.GetValue(owner) as IndustryState;
            return state == null ? null : state.gpu;
        }

        public static bool IsEnabled(GpuProduct product)
        {
            var suite = HardwareSuitePlugin.Instance;
            var state = suite == null ? null : SaveState(suite.Main);
            return state != null && product != null && product.design != null && state.gpuAutoRestock.Contains(Key(product));
        }

        public static bool TrySet(GpuProduct product, bool enabled)
        {
            var suite = HardwareSuitePlugin.Instance;
            if (suite == null || !suite.IsGameReady || !CanProduce(product, suite.Main.year)) return false;
            var gpu = ActiveGpuState(suite.Main);
            if (gpu == null || !gpu.products.Contains(product)) return false;
            string key = Key(product);
            if (enabled)
            {
                if (!suite.State.gpuAutoRestock.Contains(key)) suite.State.gpuAutoRestock.Add(key);
            }
            else suite.State.gpuAutoRestock.Remove(key);
            return true;
        }

        public static bool IsLinkedGpuRestocking(string name, int year)
        {
            var suite = HardwareSuitePlugin.Instance;
            var gpu = suite == null ? null : ActiveGpuState(suite.Main);
            if (gpu == null || string.IsNullOrEmpty(name)) return false;
            var item = FindLinkedProduct(gpu, name);
            return CanProduce(item, year) && IsEnabled(item);
        }

        private static GpuProduct FindLinkedProduct(GpuState gpu, string name)
        {
            GpuProduct found = null;
            foreach (var product in gpu.products)
            {
                if (product == null || product.design == null || !string.Equals(product.design.name, name, StringComparison.OrdinalIgnoreCase)) continue;
                if (found != null) return null;
                found = product;
            }
            return found != null && found.design.market == CardMarket.Gaming ? found : null;
        }

        internal static void Apply(Harmony harmony)
        {
            var tick = AccessTools.Method(typeof(GpuBusiness), "Tick", new[]
            {
                typeof(GpuState), typeof(int), typeof(int), typeof(long).MakeByRefType(), typeof(GpuSynergy), typeof(mainScript)
            });
            if (SalesProjection == null || tick == null)
            {
                HardwareSuitePlugin.LogWarn("GPU auto-restock could not bind the weekly GPU sales projection.");
                return;
            }
            harmony.Patch(tick, transpiler: new HarmonyMethod(typeof(GpuRestock), "WrapSalesProjection"));
        }

        private static IEnumerable<CodeInstruction> WrapSalesProjection(IEnumerable<CodeInstruction> instructions)
        {
            var restock = AccessTools.Method(typeof(GpuRestock), "RestockAndProjectSales");
            bool found = false;
            foreach (var instruction in instructions)
            {
                if (!instruction.Calls(SalesProjection))
                {
                    yield return instruction;
                    continue;
                }
                // The GPU tick has reset shared capacity and initialized the accounting week here.
                var loadCash = new CodeInstruction(OpCodes.Ldarg_3);
                loadCash.labels.AddRange(instruction.labels);
                loadCash.blocks.AddRange(instruction.blocks);
                yield return loadCash;
                yield return new CodeInstruction(OpCodes.Ldarg_S, (byte)5);
                yield return new CodeInstruction(OpCodes.Call, restock);
                found = true;
            }
            if (!found) HardwareSuitePlugin.LogWarn("GPU auto-restock hook could not locate the weekly projection call.");
        }

        private static int[] RestockAndProjectSales(GpuState gpu, int year, int week, GpuSynergy synergy, ref long cash, mainScript main)
        {
            var state = SaveState(main);
            if (state == null || state.gpuAutoRestock.Count == 0) return GpuBusiness.ProjectedSales(gpu, year, week, synergy);

            int[] reserved = new int[gpu.products.Count];
            try
            {
                var requests = LaptopRequests(gpu, main);
                // The next assembly runs before the GPU line resets. Allow for weekly
                // changes in demand, assembled laptop inventory and brand reputation.
                var linked = new List<GpuProduct>(requests.Keys);
                foreach (var item in linked)
                    requests[item] = (int)Math.Min(GpuBusiness.MaxStock, (requests[item] * 103L + 99) / 100);
                Refill(gpu, year, week, synergy, requests, true, ref cash);
                for (int i = 0; i < gpu.products.Count; i++)
                {
                    var item = gpu.products[i];
                    int request;
                    if (!requests.TryGetValue(item, out request)) continue;
                    reserved[i] = Math.Min(item.stock, request);
                    item.stock -= reserved[i];
                }
                return GpuBusiness.ProjectedSales(gpu, year, week, synergy);
            }
            finally
            {
                for (int i = 0; i < reserved.Length; i++)
                    if (reserved[i] > 0) gpu.products[i].stock += reserved[i];
            }
        }

        internal static void BeforeLaptopAssembly(mainScript main)
        {
            var state = SaveState(main);
            if (state == null || state.gpuAutoRestock.Count == 0) return;
            try
            {
                var gpu = ActiveGpuState(main);
                if (gpu == null) return;
                var requests = LaptopRequests(gpu, main);
                if (requests.Count == 0) return;
                long before = main.money;
                long cash = before;
                Refill(gpu, main.year, gpu.lastTickWeek, (GpuSynergy)IndustrySynergyField.GetValue(IndustryPlugin.Instance),
                    requests, false, ref cash);
                if (cash < before) main.Pay(before - cash, 0);
            }
            catch (Exception ex)
            {
                Warn(ex);
            }
        }

        private static Dictionary<GpuProduct, int> LaptopRequests(GpuState gpu, mainScript main)
        {
            var requests = new Dictionary<GpuProduct, int>();
            try
            {
                foreach (var request in LaptopBridge.EstimateGpuAssemblyDemand(main))
                {
                    var item = FindLinkedProduct(gpu, request.Key);
                    if (CanProduce(item, main.year) && IsEnabled(item)) requests.Add(item, request.Value);
                }
            }
            catch (Exception ex)
            {
                Warn(ex);
            }
            return requests;
        }

        private static void Refill(GpuState gpu, int year, int week, GpuSynergy synergy,
            Dictionary<GpuProduct, int> requests, bool retail, ref long cash)
        {
            long reserve = Math.Max(MinimumCashReserve, cash / 2);
            try
            {
                // Give assembly first claim on limited manufacturing capacity.
                for (int i = 0; i < gpu.products.Count; i++)
                {
                    int requested;
                    if (requests.TryGetValue(gpu.products[i], out requested))
                        Produce(gpu, i, requested, reserve, synergy, ref cash);
                }
                if (!retail) return;
                for (int i = 0; i < gpu.products.Count; i++)
                {
                    var item = gpu.products[i];
                    if (!CanProduce(item, year) || !IsEnabled(item)) continue;
                    int assembly;
                    requests.TryGetValue(item, out assembly);
                    long retailDemand = GpuBusiness.EstimateProductDemand(item, year, week, synergy);
                    Produce(gpu, i, (int)Math.Min(GpuBusiness.MaxStock, assembly + retailDemand), reserve, synergy, ref cash);
                }
            }
            catch (Exception ex)
            {
                Warn(ex);
            }
        }

        private static void Produce(GpuState gpu, int index, int target, long reserve, GpuSynergy synergy, ref long cash)
        {
            var item = gpu.products[index];
            int quantity = Math.Min(target - item.stock, GpuBusiness.Capacity(gpu) - gpu.producedThisWeek);
            if (quantity <= 0 || cash <= reserve) return;
            long cost = Math.Max(1L, GpuBusiness.ProjectedUnitCost(item.design, synergy));
            quantity = (int)Math.Min(quantity, (cash - reserve) / cost);
            if (quantity <= 0) return;
            string error;
            if (!GpuBusiness.Produce(gpu, index, quantity, ref cash, synergy, out error))
                Warn(new InvalidOperationException(error));
        }

        private static void Warn(Exception ex)
        {
            if (_warned) return;
            _warned = true;
            HardwareSuitePlugin.LogWarn("GPU auto-restock could not complete: " + ex.GetBaseException().Message);
        }
    }
}
