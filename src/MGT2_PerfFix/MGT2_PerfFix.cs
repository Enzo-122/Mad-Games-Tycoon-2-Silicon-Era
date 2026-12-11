using System;
using System.Reflection;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mgt2PerfFix
{
    // Reduces recurring scene scans and routine weekly log traffic through runtime patches.
    [BepInPlugin("mgt2.perffix", "MGT2 Silicon Era Performance Fix", "1.1.0")]
    public sealed class PerfFixPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        private Harmony _harmony;
        private int _patchedDebugOverloads;
        private static ConfigEntry<bool> _suppressVerboseModDebugLogs;
        private static long _suppressedDebugLogCount;
        private static readonly string[] VerboseDebugLogPrefixes = {
            "[StockAI]", "[MiyoStockMarket] Updating Weekly Stocks",
            "P_PC:", "P_CONSOLE:", "P_HANDHELD:", "P_PHONE:", "P_ARCADE:"
        };

        // Cumulative for this process. QA can take the difference across one weekly update.
        public static long SuppressedDebugLogCount
        {
            get { return Interlocked.Read(ref _suppressedDebugLogCount); }
        }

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
            _suppressVerboseModDebugLogs = Config.Bind("Logging", "SuppressVerboseModDebugLogs", true,
                "Suppress recurring stock AI trade and platform share messages sent to Unity Debug.Log. Warnings, errors and startup messages remain enabled.");
            _patchedDebugOverloads = PatchDebugLog(new[] { typeof(object) });
            _patchedDebugOverloads += PatchDebugLog(new[] { typeof(object), typeof(UnityEngine.Object) });
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Start()
        {
            // Patch mod updates after all plugins have loaded.
            int patched = 0;
            if (PatchPlayerFinancialUi()) patched++;
            if (PatchChartPlugin()) patched++;
            Log.LogInfo("MGT2 Performance Fix 1.1.0 active (patched " + patched + " hot Update loops and "
                + _patchedDebugOverloads + " Debug.Log overloads; verbose log suppression "
                + (_suppressVerboseModDebugLogs.Value ? "enabled" : "disabled") + ").");
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            ResetSceneCaches();
            _suppressVerboseModDebugLogs = null;
            if (_harmony != null) _harmony.UnpatchSelf();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ResetSceneCaches();
        }

        private static void ResetSceneCaches()
        {
            _cachedMain = null;
            _cachedGuiMain = null;
            _cachedMenuBank = null;
            _nextMainScan = 0f;
            _nextBankScan = 0f;
        }

        private int PatchDebugLog(Type[] parameters)
        {
            try
            {
                var original = typeof(Debug).GetMethod("Log", BindingFlags.Public | BindingFlags.Static,
                    null, parameters, null);
                if (original == null)
                {
                    Log.LogWarning("Unity Debug.Log overload with " + parameters.Length + " argument(s) was not found.");
                    return 0;
                }
                var prefix = typeof(PerfFixPlugin).GetMethod("Prefix_DebugLog", BindingFlags.Static | BindingFlags.NonPublic);
                _harmony.Patch(original, prefix: new HarmonyMethod(prefix));
                return 1;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip Unity Debug.Log patch with " + parameters.Length + " argument(s): " + ex.Message);
                return 0;
            }
        }

        private static bool Prefix_DebugLog(object __0)
        {
            ConfigEntry<bool> setting = _suppressVerboseModDebugLogs;
            if (setting == null || !setting.Value) return true;

            // Inspect only string payloads so custom objects keep their original logger behavior.
            string message = __0 as string;
            if (string.IsNullOrEmpty(message) || (message[0] != '[' && message[0] != 'P')) return true;
            for (int i = 0; i < VerboseDebugLogPrefixes.Length; i++)
            {
                if (!message.StartsWith(VerboseDebugLogPrefixes[i], StringComparison.Ordinal)) continue;
                Interlocked.Increment(ref _suppressedDebugLogCount);
                return false;
            }
            return true;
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
