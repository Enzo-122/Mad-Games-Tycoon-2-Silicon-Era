using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Mgt2HardwareSuite
{
    public sealed class LaptopSummary
    {
        public object RawLaptop;
        public int LaptopId;
        public string Name;
        public int DesignYear;
        public int[] Parts;
        public bool OnMarket;
        public bool Discontinued;
        public bool DevelopmentPending;
        public float Perf;
        public float PowerDraw;
        public float ThermalLimit;
        public float BatteryHours;
        public int BomCost;
        public int AssemblyCashCost;
        public string LinkedGpuName;
        public long UnitsSold;
        public long LastWeekSales;
    }

    public static class LaptopBridge
    {
        private static bool _resolved;
        private static Type _tLaptopPlugin;
        private static Type _tPlayerLaptop;
        private static Type _tLaptopParts;
        private static Type _tPart;

        private static FieldInfo _fLaptopPluginInstance;
        private static FieldInfo _fLaptopPluginState;
        private static FieldInfo _fLaptopStateProducts;
        private static FieldInfo _fPartsAll;

        private static FieldInfo _fPartCat;
        private static FieldInfo _fPartYear;
        private static FieldInfo _fPartCost;
        private static FieldInfo _fPartPerf;
        private static FieldInfo _fPartPower;

        private static FieldInfo _fLapId;
        private static FieldInfo _fLapName;
        private static FieldInfo _fLapParts;
        private static FieldInfo _fLapDesignWeek;
        private static FieldInfo _fLapOptPerf;
        private static FieldInfo _fLapOptCost;
        private static FieldInfo _fLapOptBatt;
        private static FieldInfo _fLapOnMarket;
        private static FieldInfo _fLapDiscontinued;
        private static FieldInfo _fLapDevPending;
        private static FieldInfo _fLapLinkedGpuName;
        private static FieldInfo _fLapUnitsSold;
        private static FieldInfo _fLapLastWeekSales;

        private static PropertyInfo _pLapPerf;
        private static PropertyInfo _pLapPower;
        private static PropertyInfo _pLapThermalLimit;
        private static PropertyInfo _pLapBattery;
        private static PropertyInfo _pLapBomCost;
        private static PropertyInfo _pLapAssemblyCost;

        // Live preview support: associate a freshly drafted PlayerLaptop object with NativeLaptopWindow's draft links
        private static WeakReference _activeDraftLapRef;
        private static LaptopPartLinks _activeDraftLinks;

        public static void SetActiveDraftLinks(object draftLap, LaptopPartLinks links)
        {
            if (draftLap == null || links == null || !links.AnyLinked())
            {
                _activeDraftLapRef = null;
                _activeDraftLinks = null;
                return;
            }
            _activeDraftLapRef = new WeakReference(draftLap);
            _activeDraftLinks = links;
        }

        public static int GetRealLaptopIdByListIndex(int listIndex)
        {
            EnsureResolved();
            if (listIndex < 0 || _fLaptopPluginInstance == null || _fLaptopPluginState == null || _fLaptopStateProducts == null)
                return -1;
            try
            {
                object plugin = _fLaptopPluginInstance.GetValue(null);
                if (plugin == null) return -1;
                object st = _fLaptopPluginState.GetValue(plugin);
                if (st == null) return -1;
                var list = _fLaptopStateProducts.GetValue(st) as IList;
                if (list == null || listIndex >= list.Count) return -1;
                object lap = list[listIndex];
                if (lap == null) return -1;
                return _fLapId != null ? Convert.ToInt32(_fLapId.GetValue(lap)) : listIndex;
            }
            catch
            {
                return -1;
            }
        }

        public static bool Available
        {
            get
            {
                EnsureResolved();
                return _tPlayerLaptop != null && _tLaptopParts != null;
            }
        }

        private static void EnsureResolved()
        {
            if (_resolved) return;
            _resolved = true;
            try
            {
                var asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < asms.Length; i++)
                {
                    var a = asms[i];
                    if (_tLaptopPlugin == null) _tLaptopPlugin = a.GetType("LaptopBiz.LaptopPlugin");
                    if (_tPlayerLaptop == null) _tPlayerLaptop = a.GetType("LaptopBiz.PlayerLaptop");
                    if (_tLaptopParts == null) _tLaptopParts = a.GetType("LaptopBiz.LaptopParts");
                    if (_tPart == null) _tPart = a.GetType("LaptopBiz.Part");
                }

                const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
                if (_tLaptopPlugin != null)
                {
                    _fLaptopPluginInstance = _tLaptopPlugin.GetField("Instance", bf);
                    _fLaptopPluginState = _tLaptopPlugin.GetField("State", bf);
                    if (_fLaptopPluginState != null)
                    {
                        _fLaptopStateProducts = _fLaptopPluginState.FieldType.GetField("products", bf);
                    }
                }
                if (_tLaptopParts != null)
                {
                    _fPartsAll = _tLaptopParts.GetField("All", bf);
                }
                if (_tPart != null)
                {
                    _fPartCat = _tPart.GetField("Cat", bf);
                    _fPartYear = _tPart.GetField("Year", bf);
                    _fPartCost = _tPart.GetField("Cost", bf);
                    _fPartPerf = _tPart.GetField("Perf", bf);
                    _fPartPower = _tPart.GetField("Power", bf);
                }
                if (_tPlayerLaptop != null)
                {
                    _fLapId = _tPlayerLaptop.GetField("laptopId", bf);
                    _fLapName = _tPlayerLaptop.GetField("name", bf);
                    _fLapParts = _tPlayerLaptop.GetField("parts", bf);
                    _fLapDesignWeek = _tPlayerLaptop.GetField("designWeek", bf);
                    _fLapOptPerf = _tPlayerLaptop.GetField("optPerf", bf);
                    _fLapOptCost = _tPlayerLaptop.GetField("optCost", bf);
                    _fLapOptBatt = _tPlayerLaptop.GetField("optBatt", bf);
                    _fLapOnMarket = _tPlayerLaptop.GetField("onMarket", bf);
                    _fLapDiscontinued = _tPlayerLaptop.GetField("discontinued", bf);
                    _fLapDevPending = _tPlayerLaptop.GetField("developmentPending", bf);
                    _fLapLinkedGpuName = _tPlayerLaptop.GetField("linkedGpuName", bf);
                    _fLapUnitsSold = _tPlayerLaptop.GetField("unitsSold", bf);
                    _fLapLastWeekSales = _tPlayerLaptop.GetField("lastWeekSales", bf);

                    _pLapPerf = _tPlayerLaptop.GetProperty("Perf", bf);
                    _pLapPower = _tPlayerLaptop.GetProperty("PowerDraw", bf);
                    _pLapThermalLimit = _tPlayerLaptop.GetProperty("ThermalLimit", bf);
                    _pLapBattery = _tPlayerLaptop.GetProperty("BatteryHours", bf);
                    _pLapBomCost = _tPlayerLaptop.GetProperty("BomCost", bf);
                    _pLapAssemblyCost = _tPlayerLaptop.GetProperty("AssemblyCashCost", bf);
                }
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("LaptopBridge resolve error: " + ex.Message);
            }
        }

        public static void ApplyDynamicHarmonyPatches(Harmony harmony)
        {
            EnsureResolved();
            if (harmony == null) return;

            const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            // 1. Hook PlayerLaptop properties for deep CPU/RAM/Storage/Screen/Battery linking
            if (_tPlayerLaptop != null)
            {
                PatchPostfix(harmony, _tPlayerLaptop.GetMethod("get_Perf", bf), typeof(LaptopBridge), "Postfix_LapPerf");
                PatchPostfix(harmony, _tPlayerLaptop.GetMethod("get_PowerDraw", bf), typeof(LaptopBridge), "Postfix_LapPowerDraw");
                PatchPostfix(harmony, _tPlayerLaptop.GetMethod("get_BatteryHours", bf), typeof(LaptopBridge), "Postfix_LapBatteryHours");
                PatchPostfix(harmony, _tPlayerLaptop.GetMethod("get_AssemblyCashCost", bf), typeof(LaptopBridge), "Postfix_LapAssemblyCashCost");
            }

            // 2. Hook LaptopPlugin::Tick to consume linked hardware stock on laptop production/sales
            if (_tLaptopPlugin != null)
            {
                var mTick = _tLaptopPlugin.GetMethod("Tick", bf);
                if (mTick != null)
                {
                    var pre = typeof(LaptopBridge).GetMethod("Prefix_LaptopTick", bf);
                    var post = typeof(LaptopBridge).GetMethod("Postfix_LaptopTick", bf);
                    harmony.Patch(mTick, new HarmonyMethod(pre), new HarmonyMethod(post));
                }
            }

            // 3. Hook Mgt2Industry.HardwareDepartment::IsReserved & GpuGameEcosystem::DemandBonus
            try
            {
                var asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < asms.Length; i++)
                {
                    var a = asms[i];
                    var tHd = a.GetType("Mgt2Industry.HardwareDepartment");
                    if (tHd != null)
                    {
                        var mRes = tHd.GetMethod("IsReserved", bf, null, new[] { typeof(mainScript), typeof(int) }, null);
                        PatchPostfix(harmony, mRes, typeof(LaptopBridge), "Postfix_HardwareDeptIsReserved");
                    }
                    var tEco = a.GetType("Mgt2Industry.GpuGameEcosystem");
                    if (tEco != null)
                    {
                        var mBonus = tEco.GetMethod("DemandBonus", bf, null, new[] { typeof(gameScript) }, null);
                        PatchPostfix(harmony, mBonus, typeof(LaptopBridge), "Postfix_GpuEcosystemBonus");
                    }
                }
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("IndustryBusiness hook warning: " + ex.Message);
            }
        }

        private static void PatchPostfix(Harmony harmony, MethodInfo target, Type patchType, string methodName)
        {
            if (target == null) return;
            var m = patchType.GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (m != null) harmony.Patch(target, null, new HarmonyMethod(m));
        }

        private static object GetPartObject(int index)
        {
            if (_fPartsAll == null || index < 0) return null;
            var arr = _fPartsAll.GetValue(null) as Array;
            if (arr == null || index >= arr.Length) return null;
            return arr.GetValue(index);
        }

        private static float GetBestEraLaptopPartPerf(int catIndex, int year)
        {
            if (_fPartsAll == null || _fPartCat == null || _fPartYear == null || _fPartPerf == null) return 10f;
            var arr = _fPartsAll.GetValue(null) as Array;
            if (arr == null) return 10f;
            float best = 1f;
            for (int i = 0; i < arr.Length; i++)
            {
                object pt = arr.GetValue(i);
                if (pt == null) continue;
                int c = Convert.ToInt32(_fPartCat.GetValue(pt));
                if (c != catIndex) continue;
                int y = Convert.ToInt32(_fPartYear.GetValue(pt));
                if (y <= year)
                {
                    float pf = Convert.ToSingle(_fPartPerf.GetValue(pt));
                    if (pf > best) best = pf;
                }
            }
            return best;
        }

        private static int GetLaptopDesignYear(object lap)
        {
            if (lap == null || _fLapDesignWeek == null) return HardwareSuitePlugin.CurrentYear;
            int dw = Convert.ToInt32(_fLapDesignWeek.GetValue(lap));
            if (dw <= 0) return HardwareSuitePlugin.CurrentYear;
            return Mathf.Clamp(1976 + dw / 48, 1976, 2050);
        }

        private static LaptopPartLinks GetLinksForRawLaptop(object lap)
        {
            if (lap == null || HardwareSuitePlugin.Instance == null || !HardwareSuitePlugin.Instance.IsGameReady) return null;
            if (_activeDraftLapRef != null && _activeDraftLinks != null && _activeDraftLinks.AnyLinked())
            {
                object target = _activeDraftLapRef.Target;
                if (target != null && ReferenceEquals(lap, target))
                    return _activeDraftLinks;
            }
            var inst = HardwareSuitePlugin.Instance;
            if (inst == null || inst.State == null || _fLapId == null) return null;
            int id = Convert.ToInt32(_fLapId.GetValue(lap));
            var lk = inst.State.GetLaptopLinks(id, false);
            return (lk != null && lk.AnyLinked()) ? lk : null;
        }

        public static List<LaptopSummary> GetPlayerLaptops()
        {
            var result = new List<LaptopSummary>();
            EnsureResolved();
            if (_fLaptopPluginInstance == null || _fLaptopPluginState == null || _fLaptopStateProducts == null)
                return result;

            try
            {
                object plugin = _fLaptopPluginInstance.GetValue(null);
                if (plugin == null) return result;
                object st = _fLaptopPluginState.GetValue(plugin);
                if (st == null) return result;
                var list = _fLaptopStateProducts.GetValue(st) as IList;
                if (list == null) return result;

                for (int i = 0; i < list.Count; i++)
                {
                    object lap = list[i];
                    if (lap == null) continue;
                    var sum = new LaptopSummary
                    {
                        RawLaptop = lap,
                        LaptopId = _fLapId != null ? Convert.ToInt32(_fLapId.GetValue(lap)) : i,
                        Name = _fLapName != null ? Convert.ToString(_fLapName.GetValue(lap)) : (HardwareText.Get("笔记本 #") + i),
                        DesignYear = GetLaptopDesignYear(lap),
                        Parts = _fLapParts != null ? (_fLapParts.GetValue(lap) as int[]) : null,
                        OnMarket = _fLapOnMarket != null && Convert.ToBoolean(_fLapOnMarket.GetValue(lap)),
                        Discontinued = _fLapDiscontinued != null && Convert.ToBoolean(_fLapDiscontinued.GetValue(lap)),
                        DevelopmentPending = _fLapDevPending != null && Convert.ToBoolean(_fLapDevPending.GetValue(lap)),
                        Perf = _pLapPerf != null ? Convert.ToSingle(_pLapPerf.GetValue(lap, null)) : 0f,
                        PowerDraw = _pLapPower != null ? Convert.ToSingle(_pLapPower.GetValue(lap, null)) : 0f,
                        ThermalLimit = _pLapThermalLimit != null ? Convert.ToSingle(_pLapThermalLimit.GetValue(lap, null)) : 35f,
                        BatteryHours = _pLapBattery != null ? Convert.ToSingle(_pLapBattery.GetValue(lap, null)) : 0f,
                        BomCost = _pLapBomCost != null ? Convert.ToInt32(_pLapBomCost.GetValue(lap, null)) : 0,
                        AssemblyCashCost = _pLapAssemblyCost != null ? Convert.ToInt32(_pLapAssemblyCost.GetValue(lap, null)) : 0,
                        LinkedGpuName = _fLapLinkedGpuName != null ? (Convert.ToString(_fLapLinkedGpuName.GetValue(lap)) ?? "") : "",
                        UnitsSold = _fLapUnitsSold != null ? Convert.ToInt64(_fLapUnitsSold.GetValue(lap)) : 0L,
                        LastWeekSales = _fLapLastWeekSales != null ? Convert.ToInt64(_fLapLastWeekSales.GetValue(lap)) : 0L
                    };
                    result.Add(sum);
                }
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("GetPlayerLaptops error: " + ex.Message);
            }
            return result;
        }

        private const BindingFlags LaptopMembers = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
        private static readonly Type LaptopSimType = HardwareSuitePlugin.FindType("LaptopBiz.LaptopSim");
        private static readonly Type LaptopHardwareType = HardwareSuitePlugin.FindType("LaptopBiz.HardwareBridge");
        private static readonly MethodInfo CalculateCapacity = LaptopMethod(LaptopSimType, "CapacityForYear");
        private static readonly MethodInfo CalculateQuota = LaptopMethod(LaptopSimType, "AssemblyQuota");
        private static readonly MethodInfo FindObsoletePart = LaptopMethod(LaptopSimType, "ObsoletePart");
        private static readonly MethodInfo CalculateValue = LaptopMethod(LaptopSimType, "Value");
        private static readonly MethodInfo CalculateSales = LaptopMethod(LaptopSimType, "ExpectedSales");
        private static readonly MethodInfo CompanyDemand = LaptopMethod(LaptopHardwareType, "CompanyDemandScale");
        private static readonly MethodInfo DemandMultiplier = LaptopMethod(LaptopHardwareType, "DemandMultiplier");

        private static MethodInfo LaptopMethod(Type type, string name)
        {
            return type == null ? null : type.GetMethod(name, LaptopMembers);
        }

        internal static Dictionary<string, int> EstimateGpuAssemblyDemand(mainScript main)
        {
            var requests = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            EnsureResolved();
            if (_fLaptopPluginInstance == null || _fLaptopPluginState == null || _fLaptopStateProducts == null
                || CalculateCapacity == null || CalculateQuota == null || FindObsoletePart == null
                || CalculateValue == null || CalculateSales == null || CompanyDemand == null || DemandMultiplier == null)
                return requests;
            var owner = _fLaptopPluginInstance.GetValue(null);
            if (owner == null) return requests;
            var state = _fLaptopPluginState.GetValue(owner);
            if (state == null) return requests;
            var products = _fLaptopStateProducts.GetValue(state) as IList;
            if (products == null || products.Count == 0) return requests;

            int year = main.year;
            int week = (int)LaptopMethod(_tLaptopPlugin, "AbsWeek").Invoke(null, new object[] { main });
            float competitor = (float)LaptopMethod(_tLaptopPlugin, "CompetitorValue").Invoke(owner, new object[] { week });
            float scale = (float)CompanyDemand.Invoke(null, new object[] { main });
            int level = (int)state.GetType().GetField("capacityLevel", LaptopMembers).GetValue(state);
            float reputation = (float)state.GetType().GetField("brandReputation", LaptopMembers).GetValue(state);
            int capacity = (int)CalculateCapacity.Invoke(null, new object[] { level, year });
            var stock = _tPlayerLaptop.GetField("stock", LaptopMembers);
            var cancelled = _tPlayerLaptop.GetField("developmentCancelled", LaptopMembers);
            var clearance = _tPlayerLaptop.GetField("clearanceMode", LaptopMembers);
            var restock = new int[products.Count];
            long total = 0;
            for (int i = 0; i < products.Count; i++)
            {
                var item = products[i];
                if (item == null || (bool)_fLapDiscontinued.GetValue(item) || (bool)_fLapDevPending.GetValue(item)
                    || (bool)cancelled.GetValue(item) || (bool)clearance.GetValue(item)) continue;
                if (FindObsoletePart.Invoke(null, new object[] { item, year }) != null) continue;
                long target = Math.Min(capacity, 120);
                if ((bool)_fLapOnMarket.GetValue(item))
                {
                    float value = (float)CalculateValue.Invoke(null, new object[] { item, year });
                    long demand = (long)CalculateSales.Invoke(null, new object[] { item, year, value, competitor, capacity, reputation, scale });
                    demand = Math.Max(0L, (long)(demand * (double)(float)DemandMultiplier.Invoke(null, new object[] { i })));
                    target = demand + demand / 20;
                }
                restock[i] = (int)Math.Min(capacity, Math.Max(0L, target - (int)stock.GetValue(item)));
                total += restock[i];
            }
            int remaining = capacity;
            for (int i = 0; i < products.Count && remaining > 0 && total > 0; i++)
            {
                if (restock[i] <= 0) continue;
                int quota = (int)CalculateQuota.Invoke(null, new object[] { remaining, restock[i], total });
                remaining -= quota;
                total -= restock[i];
                string name = _fLapLinkedGpuName.GetValue(products[i]) as string;
                if (quota <= 0 || string.IsNullOrEmpty(name)) continue;
                int prior;
                requests.TryGetValue(name, out prior);
                requests[name] = prior + quota;
            }
            return requests;
        }

        public static int GetLastGpuShortage(int listIndex)
        {
            EnsureResolved();
            if (_fLaptopPluginInstance == null || _fLaptopPluginState == null || _fLaptopStateProducts == null) return 0;
            var owner = _fLaptopPluginInstance.GetValue(null);
            var state = owner == null ? null : _fLaptopPluginState.GetValue(owner);
            var products = state == null ? null : _fLaptopStateProducts.GetValue(state) as IList;
            if (products == null || listIndex < 0 || listIndex >= products.Count || products[listIndex] == null) return 0;
            var field = _tPlayerLaptop.GetField("lastWeekGpuShortage", LaptopMembers);
            return field == null ? 0 : (int)field.GetValue(products[listIndex]);
        }

        // ==================== HARMONY PATCHES ====================

        private static void Postfix_LapPerf(object __instance, ref float __result)
        {
            try
            {
                var lk = GetLinksForRawLaptop(__instance);
                if (lk == null || _fLapParts == null) return;
                var parts = _fLapParts.GetValue(__instance) as int[];
                if (parts == null || parts.Length < 7) return;

                float optPerf = _fLapOptPerf != null ? Convert.ToSingle(_fLapOptPerf.GetValue(__instance)) : 1f;
                int year = GetLaptopDesignYear(__instance);
                var state = HardwareSuitePlugin.Instance.State;

                float delta = 0f;
                delta += LinkedPerfDelta(state, lk, PartCategory.Cpu, parts[0], year, 0.35f);
                delta += LinkedPerfDelta(state, lk, PartCategory.Ram, parts[2], year, 0.15f);
                delta += LinkedPerfDelta(state, lk, PartCategory.Storage, parts[3], year, 0.10f);
                delta += LinkedPerfDelta(state, lk, PartCategory.Screen, parts[4], year, 0.15f);

                __result = Mathf.Max(1f, __result + delta * optPerf);
            }
            catch { }
        }

        private static float LinkedPerfDelta(HardwareSuiteState state, LaptopPartLinks lk, PartCategory cat, int origPartIdx, int year, float weight)
        {
            string prodId = lk.Get(cat);
            if (string.IsNullOrEmpty(prodId)) return 0f;
            var prod = state.FindProduct(cat, prodId);
            if (prod == null || prod.researchWeeksLeft > 0) return 0f;

            object origPt = GetPartObject(origPartIdx);
            if (origPt == null || _fPartPerf == null) return 0f;
            float origPerf = Convert.ToSingle(_fPartPerf.GetValue(origPt));
            float eraBest = GetBestEraLaptopPartPerf((int)cat, year);
            float linkedPerf = Mathf.Clamp(eraBest * HardwareBusiness.RelativePerfForLaptop(prod, year), 1f, 165f);
            return (linkedPerf - origPerf) * weight;
        }

        private static void Postfix_LapPowerDraw(object __instance, ref float __result)
        {
            try
            {
                var lk = GetLinksForRawLaptop(__instance);
                if (lk == null || _fLapParts == null) return;
                var parts = _fLapParts.GetValue(__instance) as int[];
                if (parts == null || parts.Length < 7) return;
                var state = HardwareSuitePlugin.Instance.State;

                float delta = 0f;
                delta += LinkedPowerDelta(state, lk, PartCategory.Cpu, parts[0]);
                delta += LinkedPowerDelta(state, lk, PartCategory.Ram, parts[2]);
                delta += LinkedPowerDelta(state, lk, PartCategory.Screen, parts[4]);

                __result = Mathf.Max(1f, __result + delta);
            }
            catch { }
        }

        private static float LinkedPowerDelta(HardwareSuiteState state, LaptopPartLinks lk, PartCategory cat, int origPartIdx)
        {
            string prodId = lk.Get(cat);
            if (string.IsNullOrEmpty(prodId)) return 0f;
            var prod = state.FindProduct(cat, prodId);
            if (prod == null || prod.researchWeeksLeft > 0) return 0f;

            object origPt = GetPartObject(origPartIdx);
            if (origPt == null || _fPartPower == null) return 0f;
            float origPow = Convert.ToSingle(_fPartPower.GetValue(origPt));
            float linkedPow = HardwareBusiness.EffectivePowerWatts(prod);
            return linkedPow - origPow;
        }

        private static void Postfix_LapBatteryHours(object __instance, ref float __result)
        {
            try
            {
                var lk = GetLinksForRawLaptop(__instance);
                if (lk == null || _fLapParts == null) return;
                string batId = lk.Get(PartCategory.Battery);
                if (string.IsNullOrEmpty(batId)) return;

                var state = HardwareSuitePlugin.Instance.State;
                var prod = state.FindProduct(PartCategory.Battery, batId);
                if (prod == null || prod.researchWeeksLeft > 0) return;

                int year = GetLaptopDesignYear(__instance);
                float eraBest = Mathf.Max(10f, GetBestEraLaptopPartPerf(5, year));
                float linkedBatPerf = Mathf.Clamp(eraBest * HardwareBusiness.RelativePerfForLaptop(prod, year), 8f, 165f);

                float powerDraw = _pLapPower != null ? Convert.ToSingle(_pLapPower.GetValue(__instance, null)) : 25f;
                float optBatt = _fLapOptBatt != null ? Convert.ToSingle(_fLapOptBatt.GetValue(__instance)) : 1f;
                float hrs = (1f + linkedBatPerf * 0.21f) * (45f / (45f + powerDraw * 0.9f)) * optBatt;
                __result = Mathf.Clamp(hrs, 0.2f, 36f);
            }
            catch { }
        }

        private static void Postfix_LapAssemblyCashCost(object __instance, ref int __result)
        {
            __result = Math.Max(1, __result);
            try
            {
                var lk = GetLinksForRawLaptop(__instance);
                if (lk == null || _fLapParts == null) return;
                var parts = _fLapParts.GetValue(__instance) as int[];
                if (parts == null || parts.Length < 7) return;
                float optCost = _fLapOptCost != null ? Convert.ToSingle(_fLapOptCost.GetValue(__instance)) : 1f;
                var state = HardwareSuitePlugin.Instance.State;

                int saved = 0;
                for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
                {
                    var cat = HardwareSuiteState.AllCategories[i];
                    string pid = lk.Get(cat);
                    if (string.IsNullOrEmpty(pid)) continue;
                    var prod = state.FindProduct(cat, pid);
                    if (prod == null || prod.researchWeeksLeft > 0) continue;

                    object origPt = GetPartObject(parts[(int)cat]);
                    if (origPt == null || _fPartCost == null) continue;
                    int origCost = Convert.ToInt32(_fPartCost.GetValue(origPt));
                    saved += Mathf.RoundToInt(origCost * optCost);
                }

                __result = Math.Max(1, __result - saved);
            }
            catch { }
        }

        // Track laptop unitsSold before/after LaptopPlugin::Tick so we consume linked parts stock accurately
        private static void Prefix_LaptopTick(out Dictionary<int, long> __state)
        {
            __state = null;
            var plugin = HardwareSuitePlugin.Instance;
            if (plugin == null || !plugin.IsGameReady) return;
            GpuRestock.BeforeLaptopAssembly(plugin.Main);
            if (plugin.State.laptopLinks.Count == 0) return;
            __state = new Dictionary<int, long>();
            try
            {
                var laps = GetPlayerLaptops();
                for (int i = 0; i < laps.Count; i++)
                {
                    __state[laps[i].LaptopId] = laps[i].UnitsSold;
                }
            }
            catch { }
        }

        private static void Postfix_LaptopTick(Dictionary<int, long> __state)
        {
            try
            {
                var inst = HardwareSuitePlugin.Instance;
                if (inst == null || !inst.IsGameReady || inst.State == null || __state == null) return;

                var laps = GetPlayerLaptops();
                for (int i = 0; i < laps.Count; i++)
                {
                    var lap = laps[i];
                    long prevSold;
                    if (!__state.TryGetValue(lap.LaptopId, out prevSold)) continue;
                    int deltaSold = (int)Math.Min(int.MaxValue, Math.Max(0L, lap.UnitsSold - prevSold));
                    if (deltaSold <= 0) continue;

                    var lk = inst.State.GetLaptopLinks(lap.LaptopId, false);
                    if (lk == null || !lk.AnyLinked() || lap.Parts == null || lap.Parts.Length < 7) continue;

                    float optCost = _fLapOptCost != null ? Convert.ToSingle(_fLapOptCost.GetValue(lap.RawLaptop)) : 1f;

                    for (int c = 0; c < HardwareSuiteState.AllCategories.Length; c++)
                    {
                        var cat = HardwareSuiteState.AllCategories[c];
                        string pid = lk.Get(cat);
                        if (string.IsNullOrEmpty(pid)) continue;
                        var prod = inst.State.FindProduct(cat, pid);
                        if (prod == null || prod.researchWeeksLeft > 0) continue;

                        int consumed = Math.Min(prod.stock, deltaSold);
                        if (consumed > 0)
                        {
                            prod.stock -= consumed;
                            prod.installedUnits += consumed;
                            inst.State.GetCategory(cat).lifetimeSales += consumed;
                        }
                        int shortfall = deltaSold - consumed;
                        if (shortfall > 0)
                        {
                            // Pay external BOM cost for any shortfall units so production stays smooth & fair
                            object origPt = GetPartObject(lap.Parts[(int)cat]);
                            if (origPt != null && _fPartCost != null)
                            {
                                int origCost = Mathf.RoundToInt(Convert.ToInt32(_fPartCost.GetValue(origPt)) * optCost);
                                long extraPay = (long)shortfall * Math.Max(1, origCost);
                                inst.Main.Pay(extraPay, 11);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("Postfix_LaptopTick error: " + ex.Message);
            }
        }

        private static void Postfix_HardwareDeptIsReserved(int __1, ref bool __result)
        {
            if (__result) return;
            var inst = HardwareSuitePlugin.Instance;
            if (inst != null && inst.IsGameReady && inst.State != null && HardwareBusiness.IsRoomUsedBySuite(inst.State, __1))
            {
                __result = true;
            }
        }

        private static void Postfix_GpuEcosystemBonus(gameScript __0, ref float __result)
        {
            try
            {
                var inst = HardwareSuitePlugin.Instance;
                if (inst == null || !inst.IsGameReady || inst.State == null || __0 == null) return;
                if (__0.gamePlatformScript == null) return;

                long pcUsers = 0, totalUsers = 0;
                for (int i = 0; i < __0.gamePlatformScript.Length; i++)
                {
                    var pf = __0.gamePlatformScript[i];
                    if (pf == null || !pf.isUnlocked) continue;
                    int u = Math.Max(0, pf.GetAktiveNutzer());
                    totalUsers += u;
                    if (pf.typ == 0) pcUsers += u; // typ 0 = PC / Laptop
                }
                if (totalUsers <= 0 || pcUsers <= 0) return;

                float suiteBonus = HardwareBusiness.TotalPcGameEcosystemBonus(inst.State);
                __result += suiteBonus * ((float)pcUsers / (float)totalUsers);
            }
            catch { }
        }
    }
}
