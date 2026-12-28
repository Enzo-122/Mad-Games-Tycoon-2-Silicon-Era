using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Mgt2SiliconEraBalance
{
    // Mad Games Tycoon 2 - Silicon Era v2.0.2 Gameplay, Hardware & Valuation Rebalance
    // Provided by NexusMods: zjjans | GitHub: Enzo-122, hhx79
    //
    // 1. Console & Handheld Release Fix (Defense-in-Depth):
    //    - Enforces [ONLY_STATIONARY] on TYP 5 (Cooling) & TYP 7 (Controllers) and [ONLY_HANDHELD] on TYP 9 (Monitors)
    //      at runtime even for older Hardware.txt / existing saves.
    //    - Bounds-safe Menu_KonsolenReview.GetGesamtbewertung prevents IndexOutOfRangeException (-1 component slots),
    //      eliminating the forced double-release & 0-score bug, and normalizes per-slot outdated penalties for the
    //      expanded 387-part hardware catalog.
    // 2. Realistic Tech Giant & Publisher Valuations:
    //    - Aligns publisherScript.GetFirmenwert() and HistoricalMarketPlugin.AcquisitionPrice() with live historical
    //      Stock Market Caps (e.g., 2020 Microsoft ~$1.2T, Apple ~$1.29T, Google/Amazon ~$920B, Nvidia ~$144B,
    //      Sony ~$83B, Nintendo ~$48B, EA ~$31B, Capcom ~$2.97B) instead of vanilla's $1.35B/$450M/$30M caps.
    //    - Smoothly caps monthly subsidiary upkeep (GetVerwaltungskosten) so mega-acquisitions remain playable.
    // 3. Meaningful AI, GPU & Studio Management Impact:
    //    - Scales AI Dev Assist (Core, Art/Audio, QA, Localization) dynamically with trained AI model tier + owned
    //      compute farm (+28%..+78% dev/polish/QA speed), plus real quality & bug-reduction benefits and AI-assisted
    //      console/handheld R&D speed (+18%..+50%).
    //    - Upgrades GPU Ecosystem PC game sales demand boost (up to +35%..+40% instead of tiny +5% cap), adds
    //      in-house GPU driver quality bonus (+3%..+8% graphics/tech), and studio hardware/AI hype synergy (+10%..+25%).
    [BepInPlugin("mgt2.siliconerabalance", "MGT2 Silicon Era Gameplay & Valuation Balance", "2.3.2")]
    public sealed partial class SiliconEraBalancePlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        private Harmony _harmony;

        // Config entries (all user-tunable in BepInEx/config/mgt2.siliconerabalance.cfg)
        private static ConfigEntry<bool> CfgEnableLaptopCooling;
        private static ConfigEntry<bool> CfgEnableLaptopTechCalibration;
        private static ConfigEntry<bool> CfgEnablePlayerOnlyReviewLock;
        private static ConfigEntry<bool> CfgEnableConsoleFix;
        private static ConfigEntry<bool> CfgEnableRealisticValuations;
        private static ConfigEntry<float> CfgValuationScale;
        private static ConfigEntry<bool> CfgEnableAiManagementBoost;
        private static ConfigEntry<bool> CfgEnableGpuEcosystemBoost;
        private static ConfigEntry<bool> CfgAutoStandardCurrencyForNonChinese;

        // Cached reflection: Menu_KonsolenReview private fields
        private static FieldInfo _fiRevPs;
        private static FieldInfo _fiRevHw;
        private static FieldInfo _fiRevHf;
        private static FieldInfo _fiRevPlat;
        private static FieldInfo _fiRevMs;

        // Cached reflection: MGT2_HistoricalMarket
        private static Type _tHistPlugin;
        private static MethodInfo _miHistFind;
        private static MethodInfo _miHistBaseline;

        // Cached reflection: MGT2_IndustryBusiness (AI + GPU)
        private static Type _tIndPlugin;
        private static FieldInfo _fiIndInstance;
        private static FieldInfo _fiIndState;
        private static FieldInfo _fiStateAi;
        private static FieldInfo _fiStateGpu;
        private static FieldInfo _fiAiModels;
        private static FieldInfo _fiAiOwnedCompute;
        private static FieldInfo _fiAiAssistCore;
        private static FieldInfo _fiAiAssistArt;
        private static FieldInfo _fiAiAssistQa;
        private static FieldInfo _fiAiModelTier;
        private static FieldInfo _fiAiModelWeeksLeft;
        private static FieldInfo _fiAiModelRetired;
        private static FieldInfo _fiGpuProducts;
        private static FieldInfo _fiGpuBrandRep;
        private static FieldInfo _fiGpuProdOnMarket;
        private static FieldInfo _fiGpuProdDiscontinued;
        private static FieldInfo _fiGpuProdDriverOpt;
        private static MethodInfo _miGpuGamingInstalled;

        // Weekly market-cap cache (O(1) lookup, zero per-frame allocations)
        private static int _cachedMarketStamp = -1;
        private static readonly Dictionary<int, long> _marketCapById = new Dictionary<int, long>(1024);

        // 1-second cached AI & GPU capability snapshot (zero per-frame reflection overhead)
        private static float _nextEcoRefresh = -1f;
        private static int _aiMaxTier;
        private static float _aiOwnedCompute;
        private static bool _aiCoreOn;
        private static bool _aiArtOn;
        private static bool _aiQaOn;
        private static float _aiPower;       // 0.0 .. 1.5
        private static long _gpuInstalled;
        private static float _gpuBrandRep;
        private static int _gpuDriverOptCount;
        private static bool _gpuActiveOnMarket;

        private void Awake()
        {
            Log = Logger;
            _harmony = new Harmony("mgt2.siliconerabalance");

            CfgEnableLaptopCooling = Config.Bind("Laptops", "EnableImprovedCooling", true,
                "Use the expanded thermal limit for self-developed laptops. Restart the game after changing.");
            CfgEnableLaptopTechCalibration = Config.Bind("Laptops", "EnablePlatformTechCalibration", true,
                "Calibrate self-developed laptop platform tech against hardware performance and design year. Restart the game after changing.");
            CfgEnablePlayerOnlyReviewLock = Config.Bind("Reviews", "EnablePlayerOnlyReviewLock", true,
                "Apply the Extras and MiyoMods review locks only to games developed by the player. Restart the game after changing.");
            CfgEnableConsoleFix = Config.Bind("ConsoleFix", "EnableConsoleReviewFix", true,
                "Fixes console/handheld forced re-release & 0-score bug (bounds-safe review scoring + component exclusivity enforcement).");
            CfgEnableRealisticValuations = Config.Bind("Valuations", "EnableRealisticValuations", true,
                "Syncs company market value and acquisition pricing with historical/live Stock Market Caps (e.g. 2020 Microsoft ~$1.2T, Capcom ~$2.97B).");
            CfgValuationScale = Config.Bind("Valuations", "ValuationMultiplier", 1.0f,
                new ConfigDescription("Multiplier applied to historical/stock company valuations (0.25 to 2.0; 1.0 = real historical market cap).", new AcceptableValueRange<float>(0.25f, 2.0f)));
            CfgEnableAiManagementBoost = Config.Bind("Management", "EnableAiManagementBoost", true,
                "Strengthens AI Dev Assist (dev speed, quality, bug reduction, QA, localization, and hardware R&D) scaling with your trained AI model tier and owned compute.");
            CfgEnableGpuEcosystemBoost = Config.Bind("Management", "EnableGpuEcosystemBoost", true,
                "Strengthens GPU ecosystem PC game sales demand (up to +40%), in-house GPU driver quality bonus, and studio hardware/AI hype synergy.");
            CfgAutoStandardCurrencyForNonChinese = Config.Bind("Display", "AutoStandardCurrencyForNonChinese", true,
                "Automatically ensures 4-digit Chinese currency grouping (100,0000) from MGT2.plugin.modification is disabled when playing in non-Chinese languages, restoring standard 3-digit (1,000,000) formatting.");
            SidecarRecoveryGuard.Bind(Config);
            SlotWriteGuard.Install(_harmony);
            BindIpValuation();
            if (FindType("Mgt2Industry.GpuBusiness") != null) ComputeGpuMarketRebalance.Bind(Config);
        }

        private void Update()
        {
            SidecarRecoveryGuard.ShowPendingNews();
        }

        private void Start()
        {
            CacheVanillaReflection();
            CacheModReflection();
            InstallSessionGuards();
            try { SidecarRecoveryGuard.Install(_harmony); }
            catch (Exception ex) { Log.LogWarning("Could not install sidecar recovery: " + ex); }

            if (CfgAutoStandardCurrencyForNonChinese.Value)
                EnsureStandardCurrencyIfNonChinese();

            int patched = 0;
            patched += PatchIpValuation();
            patched += InstallDevelopmentSmoothing();
            if (FindType("Mgt2Industry.GpuBusiness") != null) patched += ComputeGpuMarketRebalance.Install(_harmony);
            if (CfgEnableConsoleFix.Value)
                patched += PatchConsoleSafety();
            if (CfgEnableRealisticValuations.Value)
                patched += PatchValuations();
            if (CfgEnableAiManagementBoost.Value || CfgEnableGpuEcosystemBoost.Value)
                patched += PatchManagementSystems();

            patched += LaptopAndReviewFixes.Install(_harmony, CfgEnableLaptopCooling.Value,
                CfgEnableLaptopTechCalibration.Value, CfgEnablePlayerOnlyReviewLock.Value);
            try
            {
                if (FindType("MiyoStockMarket.StockMarketManager") != null)
                    StockRepair.Install(_harmony);
            }
            catch (Exception ex)
            {
                Log.LogWarning("Could not install StockRepair: " + ex);
            }

            Log.LogInfo("MGT2 Silicon Era Balance 2.3.2 active (applied " + patched + " patches: ConsoleFix="
                + CfgEnableConsoleFix.Value + ", RealisticValuations=" + CfgEnableRealisticValuations.Value
                + ", AiBoost=" + CfgEnableAiManagementBoost.Value + ", GpuEcosystem=" + CfgEnableGpuEcosystemBoost.Value
                + ", LaptopCooling=" + CfgEnableLaptopCooling.Value + ", LaptopTech=" + CfgEnableLaptopTechCalibration.Value
                + ", PlayerOnlyReviewLock=" + CfgEnablePlayerOnlyReviewLock.Value + ").");
        }

        private static void EnsureStandardCurrencyIfNonChinese()
        {
            try
            {
                string activeLang = null;
                var tLoc = FindType("Mgt2Localization.LocalizationEngine");
                if (tLoc != null)
                {
                    const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                    var pLang = tLoc.GetProperty("ActiveLang", sbf);
                    var fLang = tLoc.GetField("ActiveLang", sbf);
                    if (pLang != null) activeLang = pLang.GetValue(null, null) as string;
                    else if (fLang != null) activeLang = fLang.GetValue(null) as string;
                }
                if (string.Equals(activeLang, "zh-CN", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(activeLang, "zh-TW", StringComparison.OrdinalIgnoreCase))
                    return;

                var tMod1 = FindType("MGT2_plugin_modification.Mod1");
                var tModFunc = FindType("MGT2_plugin_modification.ModFunction");
                if (tMod1 == null || tModFunc == null) return;
                const BindingFlags bf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                var fDict = tMod1.GetField("optimizeConfigBool", bf);
                var fKey = tModFunc.GetField("F9", bf);
                if (fDict == null || fKey == null) return;
                var dict = fDict.GetValue(null) as Dictionary<string, ConfigEntry<bool>>;
                var key = fKey.GetValue(null) as string;
                if (dict != null && !string.IsNullOrEmpty(key) && dict.ContainsKey(key) && dict[key] != null && dict[key].Value)
                {
                    dict[key].Value = false;
                    Log.LogInfo("Disabled 4-digit Chinese currency grouping for non-Chinese language (" + (activeLang ?? "default") + ").");
                }
            }
            catch { }
        }

        internal static Type FindType(string fullName)
        {
            var asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length; i++)
            {
                var t = asms[i].GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        private static void CacheVanillaReflection()
        {
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var tRev = typeof(Menu_KonsolenReview);
            _fiRevPs = tRev.GetField("pS_", bf);
            _fiRevHw = tRev.GetField("hardware_", bf);
            _fiRevHf = tRev.GetField("hardwareFeatures_", bf);
            _fiRevPlat = tRev.GetField("platforms_", bf);
            _fiRevMs = tRev.GetField("mS_", bf);
        }

        private static void CacheModReflection()
        {
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            _tHistPlugin = FindType("Mgt2HistoricalMarket.HistoricalMarketPlugin");
            if (_tHistPlugin != null)
            {
                _miHistFind = _tHistPlugin.GetMethod("Find", sbf);
                _miHistBaseline = _tHistPlugin.GetMethod("BaselineValue", sbf);
            }

            _tIndPlugin = FindType("Mgt2Industry.IndustryPlugin");
            if (_tIndPlugin != null)
            {
                _fiIndInstance = _tIndPlugin.GetField("Instance", sbf);
                _fiIndState = _tIndPlugin.GetField("State", bf);
            }
            var tState = FindType("Mgt2Industry.IndustryState");
            if (tState != null)
            {
                _fiStateAi = tState.GetField("ai", bf);
                _fiStateGpu = tState.GetField("gpu", bf);
            }
            var tAiState = FindType("Mgt2Industry.AiState");
            if (tAiState != null)
            {
                _fiAiModels = tAiState.GetField("models", bf);
                _fiAiOwnedCompute = tAiState.GetField("ownedCompute", bf);
                _fiAiAssistCore = tAiState.GetField("assistCoreDev", bf);
                _fiAiAssistArt = tAiState.GetField("assistArtAudio", bf);
                _fiAiAssistQa = tAiState.GetField("assistQa", bf);
            }
            var tAiModel = FindType("Mgt2Industry.AiModel");
            if (tAiModel != null)
            {
                _fiAiModelTier = tAiModel.GetField("sizeTier", bf);
                _fiAiModelWeeksLeft = tAiModel.GetField("researchWeeksLeft", bf);
                _fiAiModelRetired = tAiModel.GetField("retired", bf);
            }
            var tGpuState = FindType("Mgt2Industry.GpuState");
            if (tGpuState != null)
            {
                _fiGpuProducts = tGpuState.GetField("products", bf);
                _fiGpuBrandRep = tGpuState.GetField("brandReputation", bf);
            }
            var tGpuProd = FindType("Mgt2Industry.GpuProduct");
            if (tGpuProd != null)
            {
                _fiGpuProdOnMarket = tGpuProd.GetField("onMarket", bf);
                _fiGpuProdDiscontinued = tGpuProd.GetField("discontinued", bf);
                _fiGpuProdDriverOpt = tGpuProd.GetField("driverOptimized", bf);
            }
            var tGpuBiz = FindType("Mgt2Industry.GpuBusiness");
            if (tGpuBiz != null)
            {
                _miGpuGamingInstalled = tGpuBiz.GetMethod("GamingInstalledUnits", sbf);
            }
        }

        private bool PatchMethod(MethodBase target, string prefixName, string postfixName, HarmonyMethod transpiler = null)
        {
            if (target == null) return false;
            try
            {
                const BindingFlags sbf = BindingFlags.Static | BindingFlags.NonPublic;
                HarmonyMethod pre = string.IsNullOrEmpty(prefixName) ? null : new HarmonyMethod(typeof(SiliconEraBalancePlugin).GetMethod(prefixName, sbf));
                HarmonyMethod post = string.IsNullOrEmpty(postfixName) ? null : new HarmonyMethod(typeof(SiliconEraBalancePlugin).GetMethod(postfixName, sbf));
                _harmony.Patch(target, prefix: pre, postfix: post, transpiler: transpiler);
                return true;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip patch " + target.DeclaringType.Name + "." + target.Name + ": " + ex.Message);
                return false;
            }
        }

        // =====================================================================
        // MODULE 1: CONSOLE & HANDHELD RELEASE SAFETY + EXPANDED CATALOG SCORING
        // =====================================================================
        private int PatchConsoleSafety()
        {
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            int count = 0;

            var mLoadHw = typeof(hardware).GetMethod("LoadHardwareKomponenten", bf);
            if (PatchMethod(mLoadHw, null, "Postfix_LoadHardwareKomponenten")) count++;

            var mGetReview = typeof(Menu_KonsolenReview).GetMethod("GetGesamtbewertung", bf);
            if (PatchMethod(mGetReview, "Prefix_GetGesamtbewertung", null)) count++;

            // Also fix any already-loaded hardware component instance immediately
            var hw = UnityEngine.Object.FindObjectOfType<hardware>();
            if (hw != null) EnforceHardwareExclusivity(hw);

            return count;
        }

        private static void Postfix_LoadHardwareKomponenten(hardware __instance)
        {
            if (__instance != null) EnforceHardwareExclusivity(__instance);
        }

        private static void EnforceHardwareExclusivity(hardware hw)
        {
            if (hw == null || hw.hardware_TYP == null || hw.hardware_ONLYSTATIONARY == null || hw.hardware_ONLYHANDHELD == null)
                return;
            int n = Math.Min(hw.hardware_TYP.Length, Math.Min(hw.hardware_ONLYSTATIONARY.Length, hw.hardware_ONLYHANDHELD.Length));
            for (int i = 0; i < n; i++)
            {
                int typ = hw.hardware_TYP[i];
                // Cooling (TYP 5) and Controllers (TYP 7) are stationary-console-only slots
                if ((typ == 5 || typ == 7) && !hw.hardware_ONLYHANDHELD[i])
                    hw.hardware_ONLYSTATIONARY[i] = true;
                // Built-in Monitors (TYP 9) are handheld-only slots
                else if (typ == 9 && !hw.hardware_ONLYSTATIONARY[i])
                    hw.hardware_ONLYHANDHELD[i] = true;
            }
        }

        private static int GetSlotResPoints(int[] resPoints, int compIdx)
        {
            if (resPoints == null || compIdx < 0 || compIdx >= resPoints.Length)
                return -1;
            return resPoints[compIdx];
        }

        // Exact vanilla formula, completely bounds-checked + normalized per-slot penalty for 387-part Silicon Era catalog
        private static bool Prefix_GetGesamtbewertung(Menu_KonsolenReview __instance, ref float __result)
        {
            try
            {
                if (__instance == null || _fiRevPs == null || _fiRevHw == null || _fiRevHf == null || _fiRevPlat == null || _fiRevMs == null)
                    return true;

                var pS = _fiRevPs.GetValue(__instance) as platformScript;
                var hw = _fiRevHw.GetValue(__instance) as hardware;
                var hf = _fiRevHf.GetValue(__instance) as hardwareFeatures;
                var plats = _fiRevPlat.GetValue(__instance) as platforms;
                var mS = _fiRevMs.GetValue(__instance) as mainScript;
                if (pS == null || hw == null || hf == null || mS == null)
                    return true;

                EnforceHardwareExclusivity(hw);

                float techDiff = pS.GetTechDifference();
                float score = techDiff >= 0f ? (9f + techDiff) : (9f - Mathf.Abs(techDiff) * 2f);

                // Count unlocked parts outranking the chosen component per slot, capped per slot
                // so having 387 historical parts (3x vanilla) doesn't crush good consoles to 0.
                int[] compIds = new int[]
                {
                    pS.component_cpu,
                    pS.component_gfx,
                    pS.component_ram,
                    pS.component_hdd,
                    pS.component_sfx,
                    pS.component_cooling,
                    pS.component_disc,
                    pS.component_controller,
                    pS.component_case,
                    pS.component_monitor
                };
                int[] betterCount = new int[10];
                int[] unlockedInSlot = new int[10];

                bool isStationary = (pS.typ == 1);
                var unlockArr = hw.hardware_UNLOCK;
                var typArr = hw.hardware_TYP;
                var resArr = hw.hardware_RES_POINTS;
                var onlyHh = hw.hardware_ONLYHANDHELD;
                var onlySt = hw.hardware_ONLYSTATIONARY;

                if (unlockArr != null && typArr != null && resArr != null)
                {
                    int len = Math.Min(unlockArr.Length, Math.Min(typArr.Length, resArr.Length));
                    for (int i = 0; i < len; i++)
                    {
                        if (!unlockArr[i]) continue;
                        int slot = typArr[i];
                        if (slot < 0 || slot >= 10) continue;

                        if (isStationary)
                        {
                            if (onlyHh != null && i < onlyHh.Length && onlyHh[i]) continue;
                            if (slot == 9) continue; // stationary consoles never have built-in monitors
                        }
                        else
                        {
                            if (onlySt != null && i < onlySt.Length && onlySt[i]) continue;
                            if (slot == 5 || slot == 7) continue; // handhelds never have cooling/controller slots
                        }

                        int chosenRes = GetSlotResPoints(resArr, compIds[slot]);
                        if (chosenRes < 0) continue; // slot unused / out of bounds: never throw!

                        unlockedInSlot[slot]++;
                        if (resArr[i] > chosenRes)
                            betterCount[slot]++;
                    }

                    // Normalize penalty per slot: vanilla had ~6-8 unlocked parts per slot late-game,
                    // whereas Silicon Era has 20-70+. Cap each slot's penalty at 0.55f (proportional to rank).
                    for (int s = 0; s < 10; s++)
                    {
                        if (betterCount[s] <= 0) continue;
                        float rawPenalty = betterCount[s] * 0.1f;
                        if (unlockedInSlot[s] > 8)
                        {
                            float ratio = (float)betterCount[s] / (float)unlockedInSlot[s];
                            float scaled = ratio * 0.60f;
                            score -= Mathf.Min(rawPenalty, scaled);
                        }
                        else
                        {
                            score -= Mathf.Min(rawPenalty, 0.60f);
                        }
                    }
                }

                // Hardware features check (fully bounds-checked)
                if (pS.hwFeatures != null && hf.hardFeat_UNLOCK != null && hf.hardFeat_QUALITY != null)
                {
                    int fLen = Math.Min(pS.hwFeatures.Length, Math.Min(hf.hardFeat_UNLOCK.Length, hf.hardFeat_QUALITY.Length));
                    for (int i = 1; i < fLen; i++)
                    {
                        if (!hf.hardFeat_UNLOCK[i]) continue;
                        if (isStationary)
                        {
                            if (hf.hardFeat_ONLYHANDHELD != null && i < hf.hardFeat_ONLYHANDHELD.Length && hf.hardFeat_ONLYHANDHELD[i])
                                continue;
                        }
                        else
                        {
                            if (hf.hardFeat_ONLYSTATIONARY != null && i < hf.hardFeat_ONLYSTATIONARY.Length && hf.hardFeat_ONLYSTATIONARY[i])
                                continue;
                        }
                        if (!pS.hwFeatures[i])
                            score -= hf.hardFeat_QUALITY[i] * 0.1f;
                    }
                }

                if (isStationary)
                {
                    switch (pS.anzController)
                    {
                        case 1: score -= 0.6f; break;
                        case 2: score -= 0.4f; break;
                        case 3: score -= 0.2f; break;
                    }
                }

                if (pS.gameID == -1)
                    score -= 0.1f;

                if (!pS.internet && hf.hardFeat_UNLOCK != null && hf.hardFeat_UNLOCK.Length > 0 && hf.hardFeat_UNLOCK[0]
                    && plats != null && plats.ExistInternetReadyConsole())
                {
                    score -= 2f;
                }

                switch (mS.difficulty)
                {
                    case 0: score += 1.5f; break;
                    case 1: score += 1.0f; break;
                    case 2: score += 0.7f; break;
                    case 3: score += 0.4f; break;
                    case 4: score += 0.2f; break;
                }

                if (float.IsNaN(score) || float.IsInfinity(score)) score = 5.0f;
                if (score > 10f) score = 10f;
                if (score < 0.5f) score = 0.5f;

                __result = score;
                return false;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Prefix_GetGesamtbewertung fallback: " + ex.Message);
                return true;
            }
        }

        // =====================================================================
        // MODULE 2: REALISTIC TECH GIANT & PUBLISHER VALUATIONS
        // Note: Never patch Int64-returning instance methods directly on 32-bit Mono
        // (avoids MonoMod ThiscallStructRetPtr bug). Instead patch GetFirmenwertString
        // (string), HistoricalMarketPlugin.AcquisitionPrice (static Int64), and
        // transpile void callers (Buy/Sell/Sort). Vanilla GetVerwaltungskosten
        // naturally stays on sane vanilla upkeep!
        // =====================================================================
        private static MethodInfo _miOrigGetFirmenwert;
        private static MethodInfo _miEffectiveFirmenwert;
        private static MethodInfo _miCachedVanillaFirmenwert;

        private int PatchValuations()
        {
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            int count = 0;

            _miOrigGetFirmenwert = typeof(publisherScript).GetMethod("GetFirmenwert", bf);
            _miEffectiveFirmenwert = typeof(SiliconEraBalancePlugin).GetMethod("GetEffectiveFirmenwert", sbf);
            _miCachedVanillaFirmenwert = typeof(SiliconEraBalancePlugin).GetMethod("GetVanillaFirmenwert", sbf);

            // Keep their original base formatting and historical floors; the postfixes apply Balance.
            var cached = new HarmonyMethod(typeof(SiliconEraBalancePlugin), "Transpiler_ReplaceVanillaFirmenwert");
            var mGetFwStr = typeof(publisherScript).GetMethod("GetFirmenwertString", bf);
            if (PatchMethod(mGetFwStr, null, "Postfix_PublisherGetFirmenwertString", cached)) count++;

            if (_tHistPlugin != null)
            {
                var mAcqPrice = _tHistPlugin.GetMethod("AcquisitionPrice", sbf);
                if (PatchMethod(mAcqPrice, null, "Postfix_HistoricalAcquisitionPrice", cached)) count++;
            }

            // 3. Transpile void Buy/Sell/Sort methods to use GetEffectiveFirmenwert(publisherScript)
            var transpiler = new HarmonyMethod(typeof(SiliconEraBalancePlugin).GetMethod("Transpiler_ReplaceGetFirmenwert", sbf));
            Type[] sortAndTradeTypes = new Type[]
            {
                typeof(Menu_W_FirmaKaufen),
                typeof(Menu_W_FirmaVerkaufen),
                typeof(Menu_Statistics_Publisher),
                typeof(Menu_Statistics_Developer),
                typeof(Menu_Statistics_Tochterfirmen),
                typeof(Menu_Stats_TochterfirmaOwnPublisher)
            };
            string[] methodNames = new string[] { "BUTTON_Yes", "DROPDOWN_Sort" };
            for (int ti = 0; ti < sortAndTradeTypes.Length; ti++)
            {
                for (int mi = 0; mi < methodNames.Length; mi++)
                {
                    var m = sortAndTradeTypes[ti].GetMethod(methodNames[mi], bf);
                    if (m == null) continue;
                    try
                    {
                        _harmony.Patch(m, transpiler: transpiler);
                        count++;
                    }
                    catch (Exception ex)
                    {
                        Log.LogWarning("Skip transpiler " + sortAndTradeTypes[ti].Name + "." + methodNames[mi] + ": " + ex.Message);
                    }
                }
            }

            return count;
        }

        public static long GetEffectiveFirmenwert(publisherScript pub)
        {
            if (pub == null) return 0L;
            long vanilla = GetVanillaFirmenwert(pub);
            long realistic = GetRealisticMarketValue(pub);
            return realistic > vanilla ? realistic : vanilla;
        }

        private static IEnumerable<CodeInstruction> Transpiler_ReplaceGetFirmenwert(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceCompanyValueCall(instructions, _miEffectiveFirmenwert);
        }

        private static IEnumerable<CodeInstruction> Transpiler_ReplaceVanillaFirmenwert(IEnumerable<CodeInstruction> instructions)
        {
            return ReplaceCompanyValueCall(instructions, _miCachedVanillaFirmenwert);
        }

        private static IEnumerable<CodeInstruction> ReplaceCompanyValueCall(
            IEnumerable<CodeInstruction> instructions, MethodInfo replacement)
        {
            foreach (var ins in instructions)
            {
                if ((ins.opcode == OpCodes.Callvirt || ins.opcode == OpCodes.Call) &&
                    _miOrigGetFirmenwert != null && replacement != null &&
                    object.Equals(ins.operand, _miOrigGetFirmenwert))
                {
                    ins.opcode = OpCodes.Call;
                    ins.operand = replacement;
                    yield return ins;
                }
                else
                {
                    yield return ins;
                }
            }
        }

        private static void RefreshMarketCapCacheIfNeeded(mainScript mS)
        {
            if (mS == null) return;
            var manager = MiyoStockMarket.StockMarketManager.Instance;
            if (!ReferenceEquals(_marketOwner, mS) || !ReferenceEquals(_marketSource, manager))
            {
                InvalidateQuotes();
                _marketOwner = mS;
                _marketSource = manager;
            }
            if (manager==null || !manager.IsInitialized || manager.Companies == null || manager.Companies.Count == 0 ||
                !ReferenceEquals(_stockOwner.GetValue(manager), mS))
            {
                InvalidateQuotes();
                return;
            }
            int stamp = mS.year * 10000 + mS.month * 100 + mS.week;
            if (stamp == _cachedMarketStamp && manager.Companies.Count == _marketCount) return;
            _marketCapById.Clear();
            foreach (var company in manager.Companies)
            {
                if (company == null || company.IsPlayer || company.StockShares <= 0 ||
                    !(company.CurrentPrice > 0) || float.IsInfinity(company.CurrentPrice)) continue;
                long cap = company.MarketCap;
                if (cap > 0) _marketCapById[company.ID] = cap;
            }
            _marketCount = manager.Companies.Count;
            _cachedMarketStamp = stamp;
        }

        private static bool _loggedMarketErr;

        private static long GetRealisticMarketValue(publisherScript pub)
        {
            if (pub == null || pub.isPlayer) return 0L;
            var mS = pub.mS_;
            if (mS == null || pub.myID == mS.myID) return 0L;

            try
            {
                RefreshMarketCapCacheIfNeeded(mS);

                long cap = 0L;
                if (_marketCapById.TryGetValue(pub.myID, out cap) && cap > 0L)
                {
                    float scale = CfgValuationScale != null ? CfgValuationScale.Value : 1.0f;
                    return (long)Math.Round(cap * (double)scale);
                }

                // Fallback for private/unlisted companies with historical baseline records
                if (_miHistFind != null && _miHistBaseline != null)
                {
                    object profile = _miHistFind.Invoke(null, new object[] { mS, pub.myID });
                    if (profile != null)
                    {
                        int ym = mS.year * 100 + mS.month;
                        long baseVal = (long)_miHistBaseline.Invoke(null, new object[] { profile, ym, true, true, true, true, true });
                        if (baseVal > 0L)
                        {
                            float scale = CfgValuationScale != null ? CfgValuationScale.Value : 1.0f;
                            return (long)Math.Round(baseVal * (double)scale);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_loggedMarketErr && Log != null)
                {
                    _loggedMarketErr = true;
                    Log.LogWarning("GetRealisticMarketValue error: " + ex);
                }
            }

            return 0L;
        }

        private static void Postfix_PublisherGetFirmenwertString(publisherScript __instance, ref string __result)
        {
            if (__instance == null || __instance.isPlayer || __instance.mS_ == null) return;
            long val = GetEffectiveFirmenwert(__instance);
            if (val > 0L)
                __result = __instance.mS_.GetMoney(val, true);
        }

        private static void Postfix_HistoricalAcquisitionPrice(publisherScript publisher, ref long __result)
        {
            if (publisher == null || publisher.isPlayer) return;
            long val = GetEffectiveFirmenwert(publisher);
            if (val > __result)
                __result = val;
        }

        // =====================================================================
        // MODULE 3: MEANINGFUL AI, GPU & STUDIO MANAGEMENT SYSTEMS
        // =====================================================================
        private int PatchManagementSystems()
        {
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            int count = 0;

            if (CfgEnableAiManagementBoost.Value)
            {
                var tAiAssist = FindType("Mgt2Industry.AiDevAssist");
                if (tAiAssist != null)
                {
                    if (PatchMethod(tAiAssist.GetMethod("CoreStep", sbf), null, "Postfix_AiCoreStep")) count++;
                    if (PatchMethod(tAiAssist.GetMethod("ArtStep", sbf), null, "Postfix_AiArtOrAudioStep")) count++;
                    if (PatchMethod(tAiAssist.GetMethod("AudioStep", sbf), null, "Postfix_AiArtOrAudioStep")) count++;
                }

                var mBugWork = typeof(taskBugfixing).GetMethod("Work", bf, null, new[] { typeof(float) }, null);
                if (PatchMethod(mBugWork, "Prefix_TaskBugfixingWork", null)) count++;

                var mUpdWork = typeof(taskUpdate).GetMethod("Work", bf, null, new[] { typeof(float) }, null);
                if (PatchMethod(mUpdWork, "Prefix_TaskUpdateWork", null)) count++;

                // AI-assisted console & handheld prototyping speed
                var mKonsoleWork = typeof(taskKonsole).GetMethod("Work", bf, null, new[] { typeof(float) }, null);
                if (PatchMethod(mKonsoleWork, "Prefix_TaskKonsoleWork", null)) count++;
            }

            if (CfgEnableGpuEcosystemBoost.Value)
            {
                var tGpuEco = FindType("Mgt2Industry.GpuGameEcosystem");
                if (tGpuEco != null)
                {
                    if (PatchMethod(tGpuEco.GetMethod("PotentialBoost", sbf), null, "Postfix_GpuPotentialBoost")) count++;
                }
            }

            // Combined AI + GPU quality, bug-reduction & hype synergies on player games
            var mCalcReview = typeof(gameScript).GetMethod("CalcReview", bf);
            if (PatchMethod(mCalcReview, "Prefix_GameCalcReview", null)) count++;

            var mAddHype = typeof(gameScript).GetMethod("AddHype", bf);
            if (PatchMethod(mAddHype, "Prefix_GameAddHype", null)) count++;

            return count;
        }

        private static void RefreshEcosystemSnapshot()
        {
            float now = Time.unscaledTime;
            if (now < _nextEcoRefresh) return;
            _nextEcoRefresh = now + 1.0f;

            _aiMaxTier = 0;
            _aiOwnedCompute = 0f;
            _aiCoreOn = false;
            _aiArtOn = false;
            _aiQaOn = false;
            _aiPower = 0f;
            _gpuInstalled = 0L;
            _gpuBrandRep = 0f;
            _gpuDriverOptCount = 0;
            _gpuActiveOnMarket = false;

            if (_fiIndInstance == null || _fiIndState == null) return;
            object plugin = _fiIndInstance.GetValue(null);
            if (plugin == null) return;
            object state = _fiIndState.GetValue(plugin);
            if (state == null) return;

            // Read AI state
            if (_fiStateAi != null)
            {
                object ai = _fiStateAi.GetValue(state);
                if (ai != null)
                {
                    if (_fiAiOwnedCompute != null) _aiOwnedCompute = (float)_fiAiOwnedCompute.GetValue(ai);
                    if (_fiAiAssistCore != null) _aiCoreOn = (bool)_fiAiAssistCore.GetValue(ai);
                    if (_fiAiAssistArt != null) _aiArtOn = (bool)_fiAiAssistArt.GetValue(ai);
                    if (_fiAiAssistQa != null) _aiQaOn = (bool)_fiAiAssistQa.GetValue(ai);

                    var models = _fiAiModels != null ? _fiAiModels.GetValue(ai) as IList : null;
                    if (models != null)
                    {
                        for (int i = 0; i < models.Count; i++)
                        {
                            object m = models[i];
                            if (m == null) continue;
                            bool retired = _fiAiModelRetired != null && (bool)_fiAiModelRetired.GetValue(m);
                            int weeksLeft = _fiAiModelWeeksLeft != null ? (int)_fiAiModelWeeksLeft.GetValue(m) : 0;
                            if (retired || weeksLeft > 0) continue;
                            int tier = _fiAiModelTier != null ? (int)_fiAiModelTier.GetValue(m) : 1;
                            if (tier > _aiMaxTier) _aiMaxTier = tier;
                        }
                    }

                    if (_aiMaxTier > 0)
                    {
                        // Tier 1..5 -> 0.25 .. 1.25 + compute bonus up to 0.30
                        float tierPower = 0.05f + Mathf.Clamp(_aiMaxTier, 1, 5) * 0.24f;
                        float compPower = Mathf.Clamp(_aiOwnedCompute / 200f, 0f, 0.30f);
                        _aiPower = tierPower + compPower; // 0.29 .. 1.55
                    }
                }
            }

            // Read GPU state
            if (_fiStateGpu != null)
            {
                object gpu = _fiStateGpu.GetValue(state);
                if (gpu != null)
                {
                    if (_fiGpuBrandRep != null) _gpuBrandRep = (float)_fiGpuBrandRep.GetValue(gpu);
                    if (_miGpuGamingInstalled != null)
                    {
                        try { _gpuInstalled = (long)_miGpuGamingInstalled.Invoke(null, new object[] { gpu }); }
                        catch { }
                    }
                    var prods = _fiGpuProducts != null ? _fiGpuProducts.GetValue(gpu) as IList : null;
                    if (prods != null)
                    {
                        for (int i = 0; i < prods.Count; i++)
                        {
                            object p = prods[i];
                            if (p == null) continue;
                            bool onMkt = _fiGpuProdOnMarket != null && (bool)_fiGpuProdOnMarket.GetValue(p);
                            bool disc = _fiGpuProdDiscontinued != null && (bool)_fiGpuProdDiscontinued.GetValue(p);
                            if (onMkt && !disc)
                            {
                                _gpuActiveOnMarket = true;
                                if (_fiGpuProdDriverOpt != null && (bool)_fiGpuProdDriverOpt.GetValue(p))
                                    _gpuDriverOptCount++;
                            }
                        }
                    }
                }
            }
        }

        // AI Core Dev Speed: replaces flat 1.12x with 1.28x .. 1.75x scaling with AI Tier + Compute
        private static void Postfix_AiCoreStep(ref float __result)
        {
            if (__result <= 1.001f) return;
            RefreshEcosystemSnapshot();
            float mult = 1.28f + Mathf.Clamp(_aiPower, 0f, 1.55f) * 0.30f; // 1.28x -> 1.745x
            if (mult > __result) __result = mult;
        }

        // AI Art/Audio Polish Speed: replaces flat 1.10x with 1.25x .. 1.65x
        private static void Postfix_AiArtOrAudioStep(ref float __result)
        {
            if (__result <= 1.001f) return;
            RefreshEcosystemSnapshot();
            float mult = 1.25f + Mathf.Clamp(_aiPower, 0f, 1.55f) * 0.26f; // 1.25x -> 1.653x
            if (mult > __result) __result = mult;
        }

        // AI Automated QA Bugfixing Speed: stacks cleanly on top of 1.08x to reach 1.30x .. 1.78x
        private static void Prefix_TaskBugfixingWork(taskBugfixing __instance, ref float f)
        {
            if (f <= 0f || !__instance) return;
            var game = __instance.gS_;
            if (!game || !game.mS_ || game.developerID != game.mS_.myID) return;
            RefreshEcosystemSnapshot();
            if (!_aiQaOn || _aiMaxTier <= 0) return;
            float targetMult = 1.30f + Mathf.Clamp(_aiPower, 0f, 1.55f) * 0.31f; // 1.30x .. 1.78x
            f *= (targetMult / 1.08f);
        }

        // AI Localization/Update Speed: stacks cleanly to reach 1.35x .. 1.80x
        private static void Prefix_TaskUpdateWork(taskUpdate __instance, ref float f)
        {
            if (f <= 0f || __instance == null || __instance.gS_ == null) return;
            RefreshEcosystemSnapshot();
            if (!_aiArtOn || _aiMaxTier <= 0) return;
            if (__instance.gS_.mS_ == null || __instance.gS_.developerID != __instance.gS_.mS_.myID) return;
            float extra = 1.22f + Mathf.Clamp(_aiPower, 0f, 1.55f) * 0.26f;
            f *= extra;
        }

        // AI-Assisted Hardware/Console R&D Speed (+18% .. +50% when owning trained AI models & compute)
        private static void Prefix_TaskKonsoleWork(ref float f)
        {
            if (f <= 0f) return;
            RefreshEcosystemSnapshot();
            if (_aiMaxTier <= 0) return;
            float mult = 1.15f + Mathf.Clamp(_aiPower, 0f, 1.55f) * 0.22f; // 1.21x .. 1.49x
            f *= mult;
        }

        // GPU Ecosystem PC Game Sales Demand Boost: upgrades tiny +5% cap to meaningful +8% .. +40%
        private static void Postfix_GpuPotentialBoost(object __0, ref float __result)
        {
            if (__0 == null) return;
            long units = 0L;
            if (_miGpuGamingInstalled != null)
            {
                try { units = (long)_miGpuGamingInstalled.Invoke(null, new object[] { __0 }); }
                catch { }
            }
            if (units <= 0L) return;

            // Smooth diminishing-returns curve:
            // 250k GPUs -> +8%, 1M -> +17%, 3M -> +27%, 8M -> +34%, 15M+ -> +36%
            double u = (double)units;
            double curve = 0.36 * (1.0 - Math.Exp(-u / 2200000.0));
            // Up to +4% bonus for GPU brand reputation & active driver optimization
            RefreshEcosystemSnapshot();
            double repBonus = Mathf.Clamp(_gpuBrandRep / 100f, 0f, 1f) * 0.025 + (_gpuDriverOptCount > 0 ? 0.015 : 0.0);
            float total = (float)Math.Min(0.40, curve + repBonus);
            if (total > __result)
                __result = total;
        }

        // AI + GPU Management Quality & Bug-Prevention Bonus applied right before game review calculation
        private static readonly HashSet<int> _qualityBoostApplied = new HashSet<int>();

        private static void Prefix_GameCalcReview(gameScript __instance, bool entwicklungsbericht)
        {
            if (entwicklungsbericht || __instance == null || __instance.mS_ == null) return;
            if (__instance.developerID != __instance.mS_.myID || __instance.typ_contractGame) return;
            if (_qualityBoostApplied.Contains(__instance.myID)) return;

            RefreshEcosystemSnapshot();

            bool hasAi = CfgEnableAiManagementBoost.Value && _aiMaxTier > 0;
            bool hasGpu = CfgEnableGpuEcosystemBoost.Value && (_gpuActiveOnMarket || _gpuInstalled >= 100000L);
            if (!hasAi && !hasGpu) return;

            _qualityBoostApplied.Add(__instance.myID);

            // 1. AI Core Dev: +4%..+12% Gameplay & Tech, and -25%..-55% bugs
            if (hasAi && _aiCoreOn)
            {
                float qBoost = 1.04f + Mathf.Clamp(_aiPower, 0f, 1.55f) * 0.052f; // 1.055x .. 1.12x
                __instance.points_gameplay *= qBoost;
                __instance.points_technik *= qBoost;

                float bugKeep = Mathf.Clamp(0.75f - _aiPower * 0.20f, 0.45f, 0.75f);
                __instance.points_bugs *= bugKeep;
                __instance.points_bugsInvis *= bugKeep;
            }

            // 2. AI Art & Audio: +4%..+12% Graphics & Sound
            if (hasAi && _aiArtOn)
            {
                float aBoost = 1.04f + Mathf.Clamp(_aiPower, 0f, 1.55f) * 0.052f;
                __instance.points_grafik *= aBoost;
                __instance.points_sound *= aBoost;
            }

            // 3. In-House GPU Driver Optimization Bonus for PC-targeted games: +3%..+8% Graphics & Tech
            if (hasGpu && IsPcTargeted(__instance))
            {
                float gpuEdge = 1.03f + (_gpuDriverOptCount > 0 ? 0.03f : 0f) + Mathf.Clamp((float)(_gpuInstalled / 5000000.0) * 0.02f, 0f, 0.02f);
                __instance.points_grafik *= gpuEdge;
                __instance.points_technik *= gpuEdge;
            }
        }

        private static bool IsPcTargeted(gameScript g)
        {
            if (g == null || g.gamePlatformScript == null) return false;
            for (int i = 0; i < g.gamePlatformScript.Length; i++)
            {
                var p = g.gamePlatformScript[i];
                if (p != null && p.typ == 0) return true; // typ 0 = PC
            }
            return false;
        }

        // Ecosystem Hype Synergy: owning an active GPU line or AI models boosts your studio's game hype (+10%..+25%)
        private static void Prefix_GameAddHype(gameScript __instance, ref float f)
        {
            if (f <= 0f || __instance == null || __instance.mS_ == null) return;
            if (__instance.developerID != __instance.mS_.myID) return;

            RefreshEcosystemSnapshot();
            float bonus = 0f;
            if (CfgEnableAiManagementBoost.Value && _aiMaxTier > 0)
                bonus += 0.06f + Mathf.Clamp(_aiPower, 0f, 1.55f) * 0.06f; // +7% .. +15%
            if (CfgEnableGpuEcosystemBoost.Value && (_gpuActiveOnMarket || _gpuInstalled >= 100000L))
                bonus += 0.05f + Mathf.Clamp((float)(_gpuInstalled / 4000000.0) * 0.05f, 0f, 0.05f); // +5% .. +10%

            if (bonus > 0f)
                f *= (1f + Mathf.Min(0.25f, bonus));
        }
    }
}
