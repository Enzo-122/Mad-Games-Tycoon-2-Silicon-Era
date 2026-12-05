using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Mgt2PerfFix
{
    // Eliminates severe per-frame FindObjectOfType<T>() full-scene scans (~26 ms/frame in large saves)
    // in MiyoStockMarket.PlayerFinancialUI.Update and MGT2ChartEnhance.ChartPlugin.Update without
    // modifying those DLLs on disk (preserving all MGT2_StockSyncFix hash checks).
    [BepInPlugin("mgt2.perffix", "MGT2 Silicon Era Performance Fix", "1.0.0")]
    public sealed class PerfFixPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        private Harmony _harmony;

        private static mainScript _cachedMain;
        private static GUI_Main _cachedGuiMain;
        private static Menu_Bank _cachedMenuBank;
        private static float _nextMainScan;
        private static float _nextBankScan;

        // Cached reflection for MiyoStockMarket.PlayerFinancialUI
        private static FieldInfo _fiPfMs;
        private static FieldInfo _fiPfGui;
        private static FieldInfo _fiPfBank;
        private static FieldInfo _fiPfLegalRep;
        private static Type _tStockMgr;
        private static FieldInfo _fiStockInst;
        private static FieldInfo _fiStockInit;
        private static MethodInfo _miStockInit;

        // Cached reflection for MGT2ChartEnhance.ChartPlugin
        private static FieldInfo _fiChartEnabled;
        private static FieldInfo _fiChartKey;
        private static FieldInfo _fiChartOpen;
        private static FieldInfo _fiChartLastStamp;
        private static MethodInfo _miChartSample;

        private void Awake()
        {
            Log = Logger;
            _harmony = new Harmony("mgt2.perffix");
        }

        private void Start()
        {
            // Patch in Start() after all plugins are loaded
            int patched = 0;
            if (PatchPlayerFinancialUi()) patched++;
            if (PatchChartPlugin()) patched++;
            Log.LogInfo("MGT2 Performance Fix 1.0.0 active (patched " + patched + " hot Update loops; zero per-frame FindObjectOfType scans).");
        }

        private static Type FindType(string fullName)
        {
            var asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length; i++)
            {
                var t = asms[i].GetType(fullName, false);
                if (t != null) return t;
            }
            return null;
        }

        private static mainScript GetMainCached()
        {
            if (_cachedMain != null) return _cachedMain;
            float now = Time.unscaledTime;
            if (now < _nextMainScan) return null;
            _nextMainScan = now + 0.5f;
            _cachedMain = UnityEngine.Object.FindObjectOfType<mainScript>();
            return _cachedMain;
        }

        private bool PatchPlayerFinancialUi()
        {
            try
            {
                var tUi = FindType("MiyoStockMarket.PlayerFinancialUI");
                _tStockMgr = FindType("MiyoStockMarket.StockMarketManager");
                if (tUi == null) return false;

                var mUpdate = tUi.GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (mUpdate == null) return false;

                const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                _fiPfMs = tUi.GetField("mS", bf);
                _fiPfGui = tUi.GetField("guiMain", bf);
                _fiPfBank = tUi.GetField("menuBank", bf);
                _fiPfLegalRep = tUi.GetField("legalRepInput", bf);

                if (_tStockMgr != null)
                {
                    _fiStockInst = _tStockMgr.GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    _fiStockInit = _tStockMgr.GetField("IsInitialized", bf);
                    _miStockInit = _tStockMgr.GetMethod("Init", bf, null, new[] { typeof(mainScript) }, null);
                }

                var pre = typeof(PerfFixPlugin).GetMethod("Prefix_PlayerFinancialUI_Update", BindingFlags.Static | BindingFlags.NonPublic);
                _harmony.Patch(mUpdate, prefix: new HarmonyMethod(pre));
                return true;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip PlayerFinancialUI patch: " + ex.Message);
                return false;
            }
        }

        private bool PatchChartPlugin()
        {
            try
            {
                var tChart = FindType("MGT2ChartEnhance.ChartPlugin");
                if (tChart == null) return false;

                var mUpdate = tChart.GetMethod("Update", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (mUpdate == null) return false;

                const BindingFlags bf = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                _fiChartEnabled = tChart.GetField("CfgEnabled", bf);
                _fiChartKey = tChart.GetField("CfgPanelKey", bf);
                _fiChartOpen = tChart.GetField("_open", bf);
                _fiChartLastStamp = tChart.GetField("_lastStamp", bf);
                _miChartSample = tChart.GetMethod("Sample", bf, null, new[] { typeof(mainScript) }, null);

                if (_fiChartEnabled == null || _fiChartKey == null || _fiChartOpen == null || _fiChartLastStamp == null || _miChartSample == null)
                {
                    Log.LogWarning("ChartPlugin fields missing: en=" + (_fiChartEnabled != null)
                        + " key=" + (_fiChartKey != null) + " open=" + (_fiChartOpen != null)
                        + " stamp=" + (_fiChartLastStamp != null) + " sample=" + (_miChartSample != null));
                    return false;
                }

                var pre = typeof(PerfFixPlugin).GetMethod("Prefix_ChartPlugin_Update", BindingFlags.Static | BindingFlags.NonPublic);
                _harmony.Patch(mUpdate, prefix: new HarmonyMethod(pre));
                return true;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip ChartPlugin patch: " + ex.Message);
                return false;
            }
        }

        private static bool Prefix_PlayerFinancialUI_Update(object __instance)
        {
            if (__instance == null || _fiPfMs == null || _fiPfGui == null || _fiPfBank == null)
                return true;

            mainScript ms = (mainScript)_fiPfMs.GetValue(__instance);
            if (ms == null)
            {
                ms = GetMainCached();
                if (ms != null) _fiPfMs.SetValue(__instance, ms);
            }

            GUI_Main gm = (GUI_Main)_fiPfGui.GetValue(__instance);
            if (gm == null)
            {
                if (_cachedGuiMain == null && Time.unscaledTime >= _nextBankScan)
                {
                    _cachedGuiMain = UnityEngine.Object.FindObjectOfType<GUI_Main>();
                }
                gm = _cachedGuiMain;
                if (gm != null) _fiPfGui.SetValue(__instance, gm);
            }

            // Key fix: Menu_Bank is inactive until the Bank UI is opened, so FindObjectOfType<Menu_Bank>()
            // previously scanned all 300,000+ Unity objects on EVERY frame!
            // Instead, grab it once via GetComponentInChildren(true) or only scan when a menu is open (throttled).
            Menu_Bank mb = (Menu_Bank)_fiPfBank.GetValue(__instance);
            if (mb == null)
            {
                if (_cachedMenuBank != null)
                {
                    mb = _cachedMenuBank;
                    _fiPfBank.SetValue(__instance, mb);
                }
                else if (Time.unscaledTime >= _nextBankScan)
                {
                    _nextBankScan = Time.unscaledTime + 1.0f;
                    if (gm != null)
                        mb = gm.GetComponentInChildren<Menu_Bank>(true);
                    if (mb == null && gm != null && gm.menuOpen)
                        mb = UnityEngine.Object.FindObjectOfType<Menu_Bank>();
                    if (mb != null)
                    {
                        _cachedMenuBank = mb;
                        _fiPfBank.SetValue(__instance, mb);
                    }
                }
            }

            if (ms != null && _fiStockInst != null && _fiStockInit != null && _miStockInit != null)
            {
                var mgr = _fiStockInst.GetValue(null) as UnityEngine.Object;
                if (mgr != null && !(bool)_fiStockInit.GetValue(mgr))
                {
                    _miStockInit.Invoke(mgr, new object[] { ms });
                }
            }

            if (_fiPfLegalRep != null && ms != null)
            {
                string rep = (string)_fiPfLegalRep.GetValue(__instance);
                if (string.IsNullOrEmpty(rep) && !string.IsNullOrEmpty(ms.playerName))
                    _fiPfLegalRep.SetValue(__instance, ms.playerName);
            }

            return false;
        }

        private static bool Prefix_ChartPlugin_Update(object __instance)
        {
            if (__instance == null) return true;

            var cfgEnabled = _fiChartEnabled.GetValue(__instance) as ConfigEntry<bool>;
            if (cfgEnabled == null || !cfgEnabled.Value) return false;

            var cfgKey = _fiChartKey.GetValue(__instance) as ConfigEntry<KeyCode>;
            if (cfgKey != null && Input.GetKeyDown(cfgKey.Value))
            {
                bool open = (bool)_fiChartOpen.GetValue(__instance);
                _fiChartOpen.SetValue(__instance, !open);
            }

            // Key fix: use cached mainScript instead of FindObjectOfType<mainScript>() every single frame!
            mainScript ms = GetMainCached();
            if (ms == null) return false;

            int stamp = ms.year * 10000 + ms.month * 100 + ms.week;
            int lastStamp = (int)_fiChartLastStamp.GetValue(__instance);
            if (stamp == lastStamp) return false;

            if (lastStamp >= 0)
                _miChartSample.Invoke(_miChartSample.IsStatic ? null : __instance, new object[] { ms });

            _fiChartLastStamp.SetValue(__instance, stamp);
            return false;
        }
    }
}
