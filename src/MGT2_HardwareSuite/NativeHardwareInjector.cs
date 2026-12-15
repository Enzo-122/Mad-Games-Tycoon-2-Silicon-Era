using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Mgt2HardwareSuite
{
    public sealed class NativeInjectInfo
    {
        public int HardwareId;
        public int TechLevel;
        public int Performance;
        public int DevCosts;
    }

    /// <summary>
    /// Seamlessly injects player self-developed hardware (CPU / GPU / RAM / Storage / Screen)
    /// into the base game's native `hardware` component arrays so players can pick them
    /// side-by-side with vanilla year-unlocked parts in console & handheld R&D.
    /// - Never blocks or hides vanilla hardware.
    /// - Uses vanilla built-in category icons (hardware_ICONFILE = "", hardware_PIC = null).
    /// - Supports custom names (reflected across all language arrays).
    /// - 100% save-compatible (serialized natively by savegameScript::SaveHardware/LoadHardware).
    /// </summary>
    public static class NativeHardwareInjector
    {
        private const string CustomMarkerEn = "[Custom Hardware]";
        private const string CustomMarkerCh = "【自研配件】";

        private static hardware _catalogOwner;
        private static int _baseVanillaCount = -1;
        private static List<FieldInfo> _parallelArrayFields;
        private static List<FieldInfo> _nameArrayFields;
        private static List<FieldInfo> _descArrayFields;
        private static FieldInfo _fHardwarePic;

        // Reflection cache for MGT2_IndustryBusiness self-developed GPUs
        private static bool _gpuReflectResolved;
        private static FieldInfo _fIndInstance;
        private static FieldInfo _fIndState;
        private static FieldInfo _fIndGpu;
        private static FieldInfo _fGpuProducts;
        private static FieldInfo _fGpuDesign;
        private static FieldInfo _fGpuResWeeks;
        private static FieldInfo _fGpuDiscontinued;
        private static FieldInfo _fGpuSuperRefreshed;
        private static FieldInfo _fGpuDriverOpt;
        private static FieldInfo _fGpuInstalledUnits;
        private static FieldInfo _fGpuDesignName;
        private static FieldInfo _fGpuDesignYear;
        private static FieldInfo _fGpuDesignTier;
        private static FieldInfo _fGpuDesignVramGb;
        private static FieldInfo _fGpuDesignMemoryMb;
        private static FieldInfo _fGpuDesignPower;
        private static FieldInfo _fGpuDesignPerf;

        private static readonly Dictionary<string, NativeInjectInfo> _lastInjectInfo = new Dictionary<string, NativeInjectInfo>();

        public static void ApplyHooks(Harmony harmony)
        {
            if (harmony == null) return;
            const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

            // Capture exact vanilla hardware count right after Hardware.txt loads
            var mLoadHw = typeof(hardware).GetMethod("LoadHardwareKomponenten", bf);
            if (mLoadHw != null)
            {
                harmony.Patch(mLoadHw, null, new HarmonyMethod(typeof(NativeHardwareInjector).GetMethod("Postfix_LoadHardwareKomponenten", bf)));
            }

            // Sync right before vanilla console / handheld / component-picker UIs open
            var mCompInit = typeof(Menu_Dev_KonsoleComponent).GetMethod("Init", bf, null, new[] { typeof(int), typeof(int) }, null);
            if (mCompInit != null)
            {
                harmony.Patch(mCompInit, new HarmonyMethod(typeof(NativeHardwareInjector).GetMethod("Prefix_SyncBeforeConsoleUi", bf)), null);
            }

            var mKonsoleInit = typeof(Menu_Dev_Konsole).GetMethod("Init", bf, null, new[] { typeof(roomScript), typeof(int) }, null);
            if (mKonsoleInit != null)
            {
                harmony.Patch(mKonsoleInit, new HarmonyMethod(typeof(NativeHardwareInjector).GetMethod("Prefix_SyncBeforeConsoleUi", bf)), null);
            }

            var mKonsoleInitPro = typeof(Menu_Dev_Konsole).GetMethod("InitPro", bf, null, new[] { typeof(roomScript), typeof(platformScript) }, null);
            if (mKonsoleInitPro != null)
            {
                harmony.Patch(mKonsoleInitPro, new HarmonyMethod(typeof(NativeHardwareInjector).GetMethod("Prefix_SyncBeforeConsoleUi", bf)), null);
            }

            // Track player console sales to reward ecosystem / installedUnits on used self-developed parts
            var mSellPlayer = typeof(platformScript).GetMethod("SellPlayer", bf);
            if (mSellPlayer != null)
            {
                harmony.Patch(
                    mSellPlayer,
                    new HarmonyMethod(typeof(NativeHardwareInjector).GetMethod("Prefix_PlatformSellPlayer", bf)),
                    new HarmonyMethod(typeof(NativeHardwareInjector).GetMethod("Postfix_PlatformSellPlayer", bf)));
            }
        }

        private static void Postfix_LoadHardwareKomponenten(hardware __instance)
        {
            if (__instance != null && __instance.hardware_TYP != null && __instance.hardware_TYP.Length > 0)
            {
                _catalogOwner = __instance;
                _baseVanillaCount = __instance.hardware_TYP.Length;
                HardwareSuitePlugin.LogInfo("Captured vanilla hardware component count: " + _baseVanillaCount);
            }
        }

        private static void Prefix_SyncBeforeConsoleUi()
        {
            SyncAll();
        }

        private static void Prefix_PlatformSellPlayer(platformScript __instance, out int __state)
        {
            __state = __instance != null ? __instance.units : 0;
        }

        private static void Postfix_PlatformSellPlayer(platformScript __instance, int __state)
        {
            try
            {
                if (__instance == null) return;
                int delta = __instance.units - __state;
                if (delta <= 0) return;

                var plugin = HardwareSuitePlugin.Instance;
                if (plugin == null || !plugin.IsGameReady || plugin.State == null) return;

                CreditConsoleComponentSale(plugin.State, PartCategory.Cpu, __instance.component_cpu, delta);
                CreditConsoleComponentSale(plugin.State, PartCategory.Ram, __instance.component_ram, delta);
                CreditConsoleComponentSale(plugin.State, PartCategory.Storage, __instance.component_hdd, delta);
                CreditConsoleComponentSale(plugin.State, PartCategory.Screen, __instance.component_monitor, delta);
            }
            catch { }
        }

        private static void CreditConsoleComponentSale(HardwareSuiteState state, PartCategory cat, int hwId, int deltaUnits)
        {
            if (hwId < 0 || deltaUnits <= 0) return;
            var st = state.GetCategory(cat);
            for (int i = 0; i < st.products.Count; i++)
            {
                var p = st.products[i];
                if (p != null && p.nativeHardwareId == hwId)
                {
                    p.installedUnits += deltaUnits;
                    st.lifetimeSales += deltaUnits;
                    return;
                }
            }
        }

        public static NativeInjectInfo GetInjectInfo(string prodId)
        {
            if (string.IsNullOrEmpty(prodId)) return null;
            NativeInjectInfo info;
            return _lastInjectInfo.TryGetValue(prodId, out info) ? info : null;
        }

        public static bool CategorySupportsVanillaConsole(PartCategory cat)
        {
            return cat == PartCategory.Cpu
                || cat == PartCategory.Ram
                || cat == PartCategory.Storage
                || cat == PartCategory.Screen;
        }

        public static int MapCategoryToVanillaTyp(PartCategory cat)
        {
            switch (cat)
            {
                case PartCategory.Cpu: return 0;     // CPU
                case PartCategory.Ram: return 2;     // RAM
                case PartCategory.Storage: return 3; // HDD / Storage
                case PartCategory.Screen: return 9;  // Handheld Monitor / Screen
                default: return -1;
            }
        }

        private static hardware FindHardwareScript(mainScript main)
        {
            if (main != null)
            {
                var h = main.GetComponent<hardware>();
                if (h != null) return h;
            }
            var go = GameObject.Find("Main");
            if (go != null)
            {
                var h = go.GetComponent<hardware>();
                if (h != null) return h;
            }
            return UnityEngine.Object.FindObjectOfType<hardware>();
        }

        private static void EnsureHardwareFieldsCached()
        {
            if (_parallelArrayFields != null) return;
            _parallelArrayFields = new List<FieldInfo>();
            _nameArrayFields = new List<FieldInfo>();
            _descArrayFields = new List<FieldInfo>();

            var fields = typeof(hardware).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            for (int i = 0; i < fields.Length; i++)
            {
                var f = fields[i];
                if (!f.FieldType.IsArray) continue;
                if (!f.Name.StartsWith("hardware_", StringComparison.Ordinal)) continue;
                if (string.Equals(f.Name, "hardware_PICTYP", StringComparison.Ordinal)) continue;

                _parallelArrayFields.Add(f);
                if (f.Name == "hardware_PIC")
                    _fHardwarePic = f;
                else if (f.FieldType == typeof(string[]) && f.Name.StartsWith("hardware_NAME_", StringComparison.Ordinal))
                    _nameArrayFields.Add(f);
                else if (f.FieldType == typeof(string[]) && f.Name.StartsWith("hardware_DESC_", StringComparison.Ordinal))
                    _descArrayFields.Add(f);
            }
        }

        private static int GetVanillaCount(hardware hw)
        {
            if (_catalogOwner == hw && _baseVanillaCount > 0)
                return Math.Min(_baseVanillaCount, hw.hardware_TYP.Length);
            if (hw == null || hw.hardware_TYP == null) return 0;

            // Fallback: count entries before our first tagged custom entry
            int len = hw.hardware_TYP.Length;
            int firstCustom = len;
            if (hw.hardware_DESC_EN != null)
            {
                int lim = Math.Min(len, hw.hardware_DESC_EN.Length);
                for (int i = 0; i < lim; i++)
                {
                    string d = hw.hardware_DESC_EN[i];
                    if (!string.IsNullOrEmpty(d) && d.StartsWith(CustomMarkerEn, StringComparison.Ordinal))
                    {
                        firstCustom = i;
                        break;
                    }
                }
            }
            _catalogOwner = hw;
            _baseVanillaCount = firstCustom;
            return _baseVanillaCount;
        }

        private static bool IsSuiteSlot(hardware hw, int id)
        {
            return id >= 0 && hw.hardware_DESC_EN != null && id < hw.hardware_DESC_EN.Length
                && (hw.hardware_DESC_EN[id] ?? "").StartsWith(CustomMarkerEn, StringComparison.Ordinal);
        }

        private static bool IsValidReusableSlot(hardware hw, int id, int expectedTyp, int vanillaCount, string owner, string name)
        {
            if (hw == null || hw.hardware_TYP == null || id < vanillaCount || id >= hw.hardware_TYP.Length
                || hw.hardware_TYP[id] != expectedTyp || !IsSuiteSlot(hw, id)) return false;
            string description = hw.hardware_DESC_EN[id];
            string identity = CustomMarkerEn + "[" + owner + "]";
            if (description.StartsWith(CustomMarkerEn + "[", StringComparison.Ordinal))
                return description.StartsWith(identity, StringComparison.Ordinal);

            if (hw.hardware_NAME_EN == null || id >= hw.hardware_NAME_EN.Length) return false;
            string savedName = hw.hardware_NAME_EN[id];
            return string.Equals(savedName, FormatCustomHardwareName(name), StringComparison.Ordinal)
                || string.Equals(savedName, "★[自研] " + name, StringComparison.Ordinal)
                || string.Equals(savedName, name, StringComparison.Ordinal);
        }

        internal static bool MatchesLegacySave(mainScript main, HardwareSuiteState candidate)
        {
            var hw = FindHardwareScript(main);
            if (hw == null || hw.hardware_TYP == null) return false;
            candidate.EnsureInitialized();
            int vanillaCount = GetVanillaCount(hw);
            int matches = 0;
            foreach (var category in HardwareSuiteState.AllCategories)
            {
                foreach (var product in candidate.GetCategory(category).products)
                {
                    if (product == null || product.design == null || product.nativeHardwareId < 0) continue;
                    if (!IsValidReusableSlot(hw, product.nativeHardwareId, MapCategoryToVanillaTyp(category),
                        vanillaCount, product.id, product.design.name)) return false;
                    matches++;
                }
            }
            foreach (var gpu in candidate.gpuNativeHardwareIds)
            {
                if (!IsValidReusableSlot(hw, gpu.Value, 1, vanillaCount, "GPU:" + gpu.Key, gpu.Key)) return false;
                matches++;
            }
            return matches > 0;
        }

        internal static void ClearSession()
        {
            _lastInjectInfo.Clear();
        }

        private static int AllocateSlot(hardware hw)
        {
            EnsureHardwareFieldsCached();
            int oldLen = hw.hardware_TYP != null ? hw.hardware_TYP.Length : 0;
            int newLen = checked(oldLen + 1);
            var next = new Array[_parallelArrayFields.Count];

            for (int i = 0; i < _parallelArrayFields.Count; i++)
            {
                var f = _parallelArrayFields[i];
                var elemType = f.FieldType.GetElementType();
                if (elemType == null) throw new InvalidOperationException("Unknown hardware element type: " + f.Name);

                var oldArr = f.GetValue(hw) as Array;
                var newArr = Array.CreateInstance(elemType, newLen);
                if (oldArr != null)
                {
                    if (oldArr.Length > oldLen)
                        throw new InvalidOperationException("Hardware array exceeds type catalog: " + f.Name);
                    int copyLen = oldArr.Length;
                    Array.Copy(oldArr, newArr, copyLen);
                }

                // Initialize sensible defaults for the new element
                if (elemType == typeof(string))
                    newArr.SetValue("", oldLen);
                else if (elemType == typeof(int) && (f.Name == "hardware_NEED1" || f.Name == "hardware_NEED2"))
                    newArr.SetValue(-1, oldLen);

                next[i] = newArr;
            }
            for (int i = 0; i < _parallelArrayFields.Count; i++)
                _parallelArrayFields[i].SetValue(hw, next[i]);

            return oldLen;
        }

        private static void WriteLocalizedNamesAndDescs(hardware hw, int id, string displayName, string descCh, string descEn)
        {
            EnsureHardwareFieldsCached();
            for (int i = 0; i < _nameArrayFields.Count; i++)
            {
                var arr = _nameArrayFields[i].GetValue(hw) as string[];
                if (arr != null && id < arr.Length) arr[id] = displayName;
            }
            for (int i = 0; i < _descArrayFields.Count; i++)
            {
                var f = _descArrayFields[i];
                var arr = f.GetValue(hw) as string[];
                if (arr != null && id < arr.Length)
                {
                    bool isCn = f.Name == "hardware_DESC_CH" || f.Name == "hardware_DESC_CT";
                    arr[id] = isCn ? descCh : descEn;
                }
            }
        }

        private struct VanillaBenchmark
        {
            public int MaxTech;
            public int MaxPerf;
            public int RefDevCosts;
        }

        private static VanillaBenchmark GetVanillaEraBenchmark(hardware hw, int typ, int year, int vanillaCount)
        {
            var bm = new VanillaBenchmark { MaxTech = 1, MaxPerf = 12, RefDevCosts = 600000 };
            if (hw == null || hw.hardware_TYP == null) return bm;

            int lim = Math.Min(vanillaCount, hw.hardware_TYP.Length);
            bool found = false;
            for (int i = 0; i < lim; i++)
            {
                if (hw.hardware_TYP[i] != typ) continue;
                // Skip any custom-tagged entry just in case
                if (hw.hardware_DESC_EN != null && i < hw.hardware_DESC_EN.Length)
                {
                    string d = hw.hardware_DESC_EN[i];
                    if (!string.IsNullOrEmpty(d) && d.StartsWith(CustomMarkerEn, StringComparison.Ordinal)) continue;
                }

                int itemYear = (hw.hardware_DATE_YEAR != null && i < hw.hardware_DATE_YEAR.Length) ? hw.hardware_DATE_YEAR[i] : 1976;
                if (itemYear > year) continue;

                int tech = (hw.hardware_TECH != null && i < hw.hardware_TECH.Length) ? Math.Max(1, hw.hardware_TECH[i]) : 1;
                int res = (hw.hardware_RES_POINTS != null && i < hw.hardware_RES_POINTS.Length) ? Math.Max(0, hw.hardware_RES_POINTS[i]) : 0;
                int perf = Mathf.RoundToInt((float)(tech * (res + 500) / 100));
                int dev = (hw.hardware_DEV_COSTS != null && i < hw.hardware_DEV_COSTS.Length) ? Math.Max(100000, hw.hardware_DEV_COSTS[i]) : 600000;

                if (!found || perf > bm.MaxPerf || (perf == bm.MaxPerf && tech > bm.MaxTech))
                {
                    found = true;
                    bm.MaxTech = tech;
                    bm.MaxPerf = Math.Max(6, perf);
                    bm.RefDevCosts = Math.Max(200000, dev);
                }
            }
            return bm;
        }

        private static string FormatCustomHardwareName(string rawName)
        {
            string clean = string.IsNullOrEmpty(rawName) ? "Custom Component" : rawName.Trim();
            if (clean.StartsWith("[自研]", StringComparison.Ordinal) || clean.StartsWith("★", StringComparison.Ordinal))
                return clean;
            return "★ " + clean;
        }

        public static void HideArchivedSlot(int nativeHardwareId)
        {
            try
            {
                if (nativeHardwareId < 0) return;
                var plugin = HardwareSuitePlugin.Instance;
                var hw = FindHardwareScript(plugin != null ? plugin.Main : null);
                if (plugin == null || !plugin.IsGameReady || hw == null || hw.hardware_UNLOCK == null) return;
                int vc = GetVanillaCount(hw);
                if (nativeHardwareId >= vc && nativeHardwareId < hw.hardware_UNLOCK.Length && IsSuiteSlot(hw, nativeHardwareId))
                {
                    hw.hardware_UNLOCK[nativeHardwareId] = false;
                }
            }
            catch { }
        }

        public static void ResetCustomSlotsOnNewGame()
        {
            try
            {
                _lastInjectInfo.Clear();
                var plugin = HardwareSuitePlugin.Instance;
                var hw = FindHardwareScript(plugin != null ? plugin.Main : null);
                if (plugin == null || !plugin.IsGameReady || hw == null || hw.hardware_UNLOCK == null) return;
                int vc = GetVanillaCount(hw);
                for (int i = vc; i < hw.hardware_UNLOCK.Length; i++)
                {
                    if (!IsSuiteSlot(hw, i)) continue;
                    hw.hardware_UNLOCK[i] = false;
                    if (hw.hardware_RES_POINTS_LEFT != null && i < hw.hardware_RES_POINTS_LEFT.Length)
                        hw.hardware_RES_POINTS_LEFT[i] = 99999f;
                }
            }
            catch { }
        }

        public static void SyncAll()
        {
            try
            {
                var plugin = HardwareSuitePlugin.Instance;
                if (plugin == null || !plugin.IsGameReady || plugin.State == null) return;
                var hw = FindHardwareScript(plugin.Main);
                if (hw == null || hw.hardware_TYP == null || hw.hardware_TYP.Length == 0) return;

                EnsureHardwareFieldsCached();
                int vanillaCount = GetVanillaCount(hw);

                _lastInjectInfo.Clear();
                SyncSuiteProducts(plugin.Main, plugin.State, hw, vanillaCount);
                SyncIndustryGpus(plugin.Main, plugin.State, hw, vanillaCount);
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("NativeHardwareInjector.SyncAll error: " + ex.Message);
            }
        }

        private static void SyncSuiteProducts(mainScript main, HardwareSuiteState state, hardware hw, int vanillaCount)
        {
            for (int c = 0; c < HardwareSuiteState.AllCategories.Length; c++)
            {
                var cat = HardwareSuiteState.AllCategories[c];
                int typ = MapCategoryToVanillaTyp(cat);
                if (typ < 0) continue;

                var catSt = state.GetCategory(cat);
                for (int i = 0; i < catSt.products.Count; i++)
                {
                    var p = catSt.products[i];
                    if (p == null || p.design == null) continue;
                    if (p.researchWeeksLeft > 0) continue; // Only completed hardware enters console pool

                    int slot = p.nativeHardwareId;
                    if (!IsValidReusableSlot(hw, slot, typ, vanillaCount, p.id, p.design.name))
                    {
                        slot = AllocateSlot(hw);
                        p.nativeHardwareId = slot;
                    }

                    int refYear = Math.Max(1976, p.design.year);
                    var bm = GetVanillaEraBenchmark(hw, typ, refYear, vanillaCount);
                    float ratio = HardwareBusiness.RelativePerfForLaptop(p, refYear);

                    // Compute TechLevel (1..10): flagship/refreshed parts can surpass contemporary vanilla by +1
                    int targetTech;
                    if (ratio >= 1.12f || (p.design.tier >= 4 && (p.refreshed || p.firmwareOptimized)))
                        targetTech = Mathf.Clamp(bm.MaxTech + 1, 1, 10);
                    else if (ratio >= 0.90f)
                        targetTech = Mathf.Clamp(bm.MaxTech, 1, 10);
                    else
                        targetTech = Mathf.Clamp(Math.Max(1, bm.MaxTech - 1), 1, 10);

                    // Compute target vanilla GetPerformance = RoundToInt(tech * (resPoints + 500) / 100)
                    float clampedRatio = Mathf.Clamp(ratio, 0.78f, 1.38f);
                    float targetPerf = bm.MaxPerf * clampedRatio;
                    if (ratio >= 1.05f && targetPerf <= bm.MaxPerf + 1f)
                        targetPerf = bm.MaxPerf + 2f;

                    int resPoints = Mathf.Clamp(Mathf.RoundToInt(targetPerf * 100f / Math.Max(1, targetTech)) - 500, 100, 6800);
                    int actualPerf = Mathf.RoundToInt((float)(targetTech * (resPoints + 500) / 100));

                    // Vertical integration dev-cost advantage (~55%..68% of vanilla third-party licensing)
                    float tierCostMult = 0.85f + p.design.tier * 0.08f;
                    int devCosts = Math.Max(150000, Mathf.RoundToInt(bm.RefDevCosts * 0.56f * tierCostMult));
                    // Round to clean 10,000s
                    devCosts = Math.Max(100000, (devCosts / 10000) * 10000);

                    WriteHardwareEntry(
                        hw,
                        slot,
                        typ,
                        FormatCustomHardwareName(p.design.name),
                        string.Format("{0} {1} · {2} · {3} · 功耗 {4}W{5}{6}",
                            CustomMarkerCh,
                            HardwareCatalog.CategoryShort(cat),
                            HardwareCatalog.TierName(p.design.tier),
                            HardwareCatalog.ArchName(cat, p.design.archStyle),
                            HardwareBusiness.EffectivePowerWatts(p),
                            p.refreshed ? " · Super改款" : "",
                            p.firmwareOptimized ? " · 固件优化" : ""),
                        string.Format("{0} Self-developed {1} ({2}, {3}W){4}{5}",
                            CustomMarkerEn + "[" + p.id + "]",
                            cat.ToString(),
                            HardwareText.GetEnglish(p.design.specLabel),
                            HardwareBusiness.EffectivePowerWatts(p),
                            p.refreshed ? " [Super]" : "",
                            p.firmwareOptimized ? " [FW+]" : ""),
                        targetTech,
                        resPoints,
                        devCosts,
                        refYear,
                        Math.Max(1, main.month),
                        onlyHandheld: (typ == 9),
                        unlocked: !p.discontinued);

                    _lastInjectInfo[p.id] = new NativeInjectInfo
                    {
                        HardwareId = slot,
                        TechLevel = targetTech,
                        Performance = actualPerf,
                        DevCosts = devCosts
                    };
                }
            }
        }

        private static void EnsureGpuReflection()
        {
            if (_gpuReflectResolved) return;
            _gpuReflectResolved = true;
            try
            {
                const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
                var asms = AppDomain.CurrentDomain.GetAssemblies();
                Type tIndPlugin = null;
                Type tGpuProd = null;
                Type tGpuDesign = null;
                for (int i = 0; i < asms.Length; i++)
                {
                    if (tIndPlugin == null) tIndPlugin = asms[i].GetType("Mgt2Industry.IndustryPlugin");
                    if (tGpuProd == null) tGpuProd = asms[i].GetType("Mgt2Industry.GpuProduct");
                    if (tGpuDesign == null) tGpuDesign = asms[i].GetType("Mgt2Industry.GpuDesign");
                }
                if (tIndPlugin != null)
                {
                    _fIndInstance = tIndPlugin.GetField("Instance", bf);
                    _fIndState = tIndPlugin.GetField("State", bf);
                    if (_fIndState != null)
                    {
                        _fIndGpu = _fIndState.FieldType.GetField("gpu", bf);
                        if (_fIndGpu != null) _fGpuProducts = _fIndGpu.FieldType.GetField("products", bf);
                    }
                }
                if (tGpuProd != null)
                {
                    _fGpuDesign = tGpuProd.GetField("design", bf);
                    _fGpuResWeeks = tGpuProd.GetField("researchWeeksLeft", bf);
                    _fGpuDiscontinued = tGpuProd.GetField("discontinued", bf);
                    _fGpuSuperRefreshed = tGpuProd.GetField("superRefreshed", bf);
                    _fGpuDriverOpt = tGpuProd.GetField("driverOptimized", bf);
                    _fGpuInstalledUnits = tGpuProd.GetField("installedUnits", bf);
                }
                if (tGpuDesign != null)
                {
                    _fGpuDesignName = tGpuDesign.GetField("name", bf);
                    _fGpuDesignYear = tGpuDesign.GetField("year", bf);
                    _fGpuDesignTier = tGpuDesign.GetField("tier", bf);
                    _fGpuDesignVramGb = tGpuDesign.GetField("vramGb", bf);
                    _fGpuDesignMemoryMb = tGpuDesign.GetField("memoryMb", bf);
                    _fGpuDesignPower = tGpuDesign.GetField("powerWatts", bf);
                    _fGpuDesignPerf = tGpuDesign.GetField("performance", bf);
                }
            }
            catch { }
        }

        private static void SyncIndustryGpus(mainScript main, HardwareSuiteState state, hardware hw, int vanillaCount)
        {
            EnsureGpuReflection();
            if (_fIndInstance == null || _fIndState == null || _fIndGpu == null || _fGpuProducts == null) return;
            if (state.gpuNativeHardwareIds == null) state.gpuNativeHardwareIds = new Dictionary<string, int>();

            try
            {
                object plugin = _fIndInstance.GetValue(null);
                if (plugin == null) return;
                object indState = _fIndState.GetValue(plugin);
                if (indState == null) return;
                object gpuState = _fIndGpu.GetValue(indState);
                if (gpuState == null) return;
                var list = _fGpuProducts.GetValue(gpuState) as IList;
                if (list == null) return;

                for (int i = 0; i < list.Count; i++)
                {
                    object gp = list[i];
                    if (gp == null) continue;
                    int resLeft = _fGpuResWeeks != null ? Convert.ToInt32(_fGpuResWeeks.GetValue(gp)) : 1;
                    if (resLeft > 0) continue;

                    object design = _fGpuDesign != null ? _fGpuDesign.GetValue(gp) : null;
                    if (design == null) continue;

                    string gname = _fGpuDesignName != null ? (Convert.ToString(_fGpuDesignName.GetValue(design)) ?? "").Trim() : "";
                    if (string.IsNullOrEmpty(gname)) continue;

                    int year = _fGpuDesignYear != null ? Math.Max(1976, Convert.ToInt32(_fGpuDesignYear.GetValue(design))) : main.year;
                    int tier = _fGpuDesignTier != null ? Convert.ToInt32(_fGpuDesignTier.GetValue(design)) : 2;
                    int memMb = _fGpuDesignMemoryMb != null ? Convert.ToInt32(_fGpuDesignMemoryMb.GetValue(design)) : 0;
                    int vramGb = _fGpuDesignVramGb != null ? Convert.ToInt32(_fGpuDesignVramGb.GetValue(design)) : 0;
                    int watts = _fGpuDesignPower != null ? Convert.ToInt32(_fGpuDesignPower.GetValue(design)) : 35;
                    bool superRef = _fGpuSuperRefreshed != null && Convert.ToBoolean(_fGpuSuperRefreshed.GetValue(gp));
                    bool drvOpt = _fGpuDriverOpt != null && Convert.ToBoolean(_fGpuDriverOpt.GetValue(gp));

                    string gpuKey = year + ":" + tier + ":" + memMb + ":" + watts + ":" + gname;
                    int slot;
                    if (!state.gpuNativeHardwareIds.TryGetValue(gpuKey, out slot)
                        && state.gpuNativeHardwareIds.TryGetValue(gname, out slot))
                    {
                        state.gpuNativeHardwareIds.Remove(gname);
                    }
                    if (!IsValidReusableSlot(hw, slot, 1, vanillaCount, "GPU:" + gpuKey, gname))
                    {
                        slot = AllocateSlot(hw);
                    }
                    state.gpuNativeHardwareIds[gpuKey] = slot;

                    var bm = GetVanillaEraBenchmark(hw, 1, year, vanillaCount);

                    // Compute balanced relative ratio from GPU tier + Super + Driver optimization
                    float ratio = 0.88f + Mathf.Clamp(tier, 0, 5) * 0.085f;
                    if (superRef) ratio *= 1.06f;
                    if (drvOpt) ratio *= 1.04f;
                    ratio = Mathf.Clamp(ratio, 0.82f, 1.38f);

                    int targetTech = (ratio >= 1.12f) ? Mathf.Clamp(bm.MaxTech + 1, 1, 10) : Mathf.Clamp(bm.MaxTech, 1, 10);
                    float targetPerf = bm.MaxPerf * ratio;
                    if (ratio >= 1.05f && targetPerf <= bm.MaxPerf + 1f) targetPerf = bm.MaxPerf + 2f;

                    int resPoints = Mathf.Clamp(Mathf.RoundToInt(targetPerf * 100f / Math.Max(1, targetTech)) - 500, 100, 6800);
                    int devCosts = Math.Max(150000, (Mathf.RoundToInt(bm.RefDevCosts * 0.58f) / 10000) * 10000);

                    string memLabel = vramGb > 0 ? (vramGb + "GB VRAM") : (memMb > 0 ? (memMb + "MB VRAM") : "VRAM");
                    WriteHardwareEntry(
                        hw,
                        slot,
                        1, // GPU
                        FormatCustomHardwareName(gname),
                        string.Format("{0} 自研显卡 · {1} · 功耗 {2}W{3}{4}",
                            CustomMarkerCh, memLabel, watts,
                            superRef ? " · Super改款" : "",
                            drvOpt ? " · 驱动优化" : ""),
                        string.Format("{0} Self-developed GPU ({1}, {2}W){3}{4}",
                            CustomMarkerEn + "[GPU:" + gpuKey + "]", memLabel, watts,
                            superRef ? " [Super]" : "",
                            drvOpt ? " [Drv+]" : ""),
                        targetTech,
                        resPoints,
                        devCosts,
                        year,
                        Math.Max(1, main.month),
                        onlyHandheld: false,
                        unlocked: _fGpuDiscontinued == null || !Convert.ToBoolean(_fGpuDiscontinued.GetValue(gp)));
                }
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("SyncIndustryGpus warning: " + ex.Message);
            }
        }

        private static void WriteHardwareEntry(
            hardware hw,
            int id,
            int typ,
            string displayName,
            string descCh,
            string descEn,
            int techLevel,
            int resPoints,
            int devCosts,
            int year,
            int month,
            bool onlyHandheld,
            bool unlocked)
        {
            if (hw.hardware_TYP != null && id < hw.hardware_TYP.Length) hw.hardware_TYP[id] = typ;
            if (hw.hardware_TECH != null && id < hw.hardware_TECH.Length) hw.hardware_TECH[id] = Mathf.Clamp(techLevel, 1, 10);
            if (hw.hardware_RES_POINTS != null && id < hw.hardware_RES_POINTS.Length) hw.hardware_RES_POINTS[id] = Math.Max(0, resPoints);
            if (hw.hardware_RES_POINTS_LEFT != null && id < hw.hardware_RES_POINTS_LEFT.Length) hw.hardware_RES_POINTS_LEFT[id] = 0f; // Already researched!
            if (hw.hardware_PRICE != null && id < hw.hardware_PRICE.Length) hw.hardware_PRICE[id] = 0; // No re-research fee
            if (hw.hardware_DEV_COSTS != null && id < hw.hardware_DEV_COSTS.Length) hw.hardware_DEV_COSTS[id] = Math.Max(0, devCosts);
            if (hw.hardware_DATE_YEAR != null && id < hw.hardware_DATE_YEAR.Length) hw.hardware_DATE_YEAR[id] = year;
            if (hw.hardware_DATE_MONTH != null && id < hw.hardware_DATE_MONTH.Length) hw.hardware_DATE_MONTH[id] = Mathf.Clamp(month, 1, 12);
            if (hw.hardware_UNLOCK != null && id < hw.hardware_UNLOCK.Length) hw.hardware_UNLOCK[id] = unlocked;
            if (hw.hardware_ONLYSTATIONARY != null && id < hw.hardware_ONLYSTATIONARY.Length) hw.hardware_ONLYSTATIONARY[id] = false;
            if (hw.hardware_ONLYHANDHELD != null && id < hw.hardware_ONLYHANDHELD.Length) hw.hardware_ONLYHANDHELD[id] = onlyHandheld;
            if (hw.hardware_NEED1 != null && id < hw.hardware_NEED1.Length) hw.hardware_NEED1[id] = -1;
            if (hw.hardware_NEED2 != null && id < hw.hardware_NEED2.Length) hw.hardware_NEED2[id] = -1;

            // Use vanilla built-in category icon (hardware::GetTypPic falls back to hardware_PICTYP[typ])
            if (hw.hardware_ICONFILE != null && id < hw.hardware_ICONFILE.Length) hw.hardware_ICONFILE[id] = "";
            if (_fHardwarePic != null)
            {
                var picArr = _fHardwarePic.GetValue(hw) as Sprite[];
                if (picArr != null && id < picArr.Length) picArr[id] = null;
            }

            WriteLocalizedNamesAndDescs(hw, id, displayName, descCh, descEn);
        }
    }
}
