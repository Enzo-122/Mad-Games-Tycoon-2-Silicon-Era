using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mgt2SiliconEraOps
{
    // Mad Games Tycoon 2 - Silicon Era v1.0.3 Executive Operations & Crowdfunding
    // Provided by NexusMods: zjjans | GitHub: Enzo-122, hhx79
    //
    // Features:
    //  1. Active Subsidiary Operations (Ctrl+Shift+S + native button in Subsidiary menus):
    //     - Legacy Game Auto-Patching & Live Support (fixes bugs, ships updates, revives tail hype)
    //     - IP Stewardship & Prestige Cultivation (grows owned IPs and genre fans between sequels)
    //     - Autonomous Project Initiation & Executive Greenlighting
    //  2. Custom Crowdfunding Campaigns & Public Backlash (Ctrl+Shift+C + native button in Marketing menu):
    //     - Player-defined fundraising goal with live Success Probability, Backlash Risk, & Review Bar
    //     - Immediate over-promise scrutiny backlash + post-launch delivery accountability (fan loss & IP damage)
    [BepInPlugin("mgt2.siliconeraops", "MGT2 Silicon Era Subsidiary Ops & Crowdfunding", "1.1.4")]
    public sealed class SiliconEraOpsPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> CfgEnableSubsidiaryOps;
        internal static ConfigEntry<bool> CfgEnableCrowdfunding;

        private Harmony _harmony;
        private static mainScript _cachedMain;
        private static float _nextMainLookup;
        private static MethodInfo _miMarkEscape;
        private static bool _markEscapeResolved;

        private void Awake()
        {
            Log = Logger;
            _harmony = new Harmony("mgt2.siliconeraops");

            CfgEnableSubsidiaryOps = Config.Bind("SubsidiaryOps", "EnableActiveSubsidiaries", true,
                "Enables active subsidiary operations: legacy game auto-patching, IP maintenance, and autonomous project initiation (Ctrl+Shift+S).");
            CfgEnableCrowdfunding = Config.Bind("Crowdfunding", "EnableCustomCrowdfunding", true,
                "Enables custom-goal crowdfunding campaigns with over-promise & post-launch public backlash mechanics (Ctrl+Shift+C).");
        }

        private void Start()
        {
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.NonPublic;
            int patched = 0;

            patched += PatchPost(typeof(mainScript).GetMethod("WochenUpdates", bf), "Postfix_WochenUpdates", sbf);
            patched += PatchPost(typeof(mainScript).GetMethod("InitNewGame", bf), "Postfix_InitNewGame", sbf);
            patched += PatchPost(typeof(gameScript).GetMethod("SetOnMarket", bf), "Postfix_GameSetOnMarket", sbf);
            patched += PatchPost(typeof(savegameScript).GetMethod("Save", bf, null, new[] { typeof(int) }, null), "Postfix_Save", sbf);
            patched += PatchPost(typeof(savegameScript).GetMethod("Load", bf, null, new[] { typeof(int) }, null), "Postfix_Load", sbf);

            // Event-driven native button injection on vanilla Subsidiary & Marketing windows (zero per-frame scans!)
            patched += PatchPost(typeof(Menu_Stats_Tochterfirma_Main).GetMethod("Init", bf), "Postfix_TochterMainInit", sbf);
            patched += PatchPost(typeof(Menu_Statistics_Tochterfirmen).GetMethod("Init", bf), "Postfix_TochterListInit", sbf);
            patched += PatchPost(typeof(Menu_Marketing_Main).GetMethod("Init", bf), "Postfix_MarketingMainInit", sbf);

            SceneManager.sceneLoaded += OnSceneLoaded;

            Log.LogInfo("MGT2 Silicon Era Ops 1.1.4 active (patched " + patched
                + " hooks; Hotkeys: Ctrl+Shift+S = Subsidiary Ops, Ctrl+Shift+C = Crowdfunding; IsolatedOverlayCanvas + SafeAddFans).");
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                _cachedMain = null;
                _nextMainLookup = 0f;
                NativeOpsHubWindow.Close();
            }
            catch { }
        }

        private int PatchPost(MethodBase target, string postfixName, BindingFlags sbf)
        {
            if (target == null) return 0;
            try
            {
                var m = typeof(SiliconEraOpsPlugin).GetMethod(postfixName, sbf);
                if (m == null) return 0;
                _harmony.Patch(target, postfix: new HarmonyMethod(m));
                return 1;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip Ops patch " + target.DeclaringType.Name + "." + target.Name + ": " + ex.Message);
                return 0;
            }
        }

        internal static mainScript GetMainCached()
        {
            if (_cachedMain != null) return _cachedMain;
            if (Time.unscaledTime < _nextMainLookup) return null;
            _nextMainLookup = Time.unscaledTime + 1.0f;
            _cachedMain = UnityEngine.Object.FindObjectOfType<mainScript>();
            return _cachedMain;
        }

        private void Update()
        {
            bool ctrlShift = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                          && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            if (ctrlShift && Input.GetKeyDown(KeyCode.S))
            {
                NativeOpsHubWindow.ToggleTab(0);
            }
            else if (ctrlShift && Input.GetKeyDown(KeyCode.C))
            {
                NativeOpsHubWindow.ToggleTab(1);
            }
            else if (NativeOpsHubWindow.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                NativeOpsHubWindow.Close();
                NotifyEscapeConsumed();
            }

            if (NativeOpsHubWindow.IsOpen)
                NativeOpsHubWindow.TickWhileOpen();
        }

        private static void NotifyEscapeConsumed()
        {
            if (!_markEscapeResolved)
            {
                _markEscapeResolved = true;
                try
                {
                    var asms = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < asms.Length; i++)
                    {
                        var t = asms[i].GetType("Mgt2SiliconEraWorld.EscapeKeyGuard", false);
                        if (t != null)
                        {
                            _miMarkEscape = t.GetMethod("MarkModConsumedEscape", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                            break;
                        }
                    }
                }
                catch { }
            }
            if (_miMarkEscape != null)
            {
                try { _miMarkEscape.Invoke(null, null); } catch { }
            }
        }

        private static void Postfix_WochenUpdates(mainScript __instance)
        {
            _cachedMain = __instance;
            try { SubsidiaryOpsEngine.TickWeekly(__instance); }
            catch (Exception ex) { Log.LogWarning("SubsidiaryOps TickWeekly: " + ex.Message); }
            try { CrowdfundingEngine.TickWeekly(__instance); }
            catch (Exception ex) { Log.LogWarning("Crowdfunding TickWeekly: " + ex.Message); }
        }

        private static void Postfix_InitNewGame(mainScript __instance)
        {
            try
            {
                _cachedMain = __instance;
                OpsState.Reset();
                NativeOpsHubWindow.Close();
            }
            catch (Exception ex) { if (Log != null) Log.LogWarning("Postfix_InitNewGame: " + ex.Message); }
        }

        private static void Postfix_GameSetOnMarket(gameScript __instance)
        {
            try { CrowdfundingEngine.EvaluateOnLaunch(__instance); }
            catch (Exception ex) { Log.LogWarning("Crowdfunding EvaluateOnLaunch: " + ex.Message); }
        }

        private static void Postfix_Save(int i)
        {
            try { OpsState.SaveSlot(i); }
            catch (Exception ex) { if (Log != null) Log.LogWarning("Postfix_Save: " + ex.Message); }
        }

        private static void Postfix_Load(int i)
        {
            try
            {
                OpsState.LoadSlot(i);
                NativeOpsHubWindow.Close();
            }
            catch (Exception ex) { if (Log != null) Log.LogWarning("Postfix_Load: " + ex.Message); }
        }

        private static void Postfix_TochterMainInit(Menu_Stats_Tochterfirma_Main __instance)
        {
            if (__instance != null && CfgEnableSubsidiaryOps.Value)
                NativeOpsHubWindow.InjectEntryButton(__instance.transform, "MGT2_Btn_SubOps_Main", "子公司主动运营", 0, new Vector2(-58f, -8f));
        }

        private static void Postfix_TochterListInit(Menu_Statistics_Tochterfirmen __instance)
        {
            if (__instance != null && CfgEnableSubsidiaryOps.Value)
                NativeOpsHubWindow.InjectEntryButton(__instance.transform, "MGT2_Btn_SubOps_List", "子公司主动运营", 0, new Vector2(-58f, -8f));
        }

        private static void Postfix_MarketingMainInit(Menu_Marketing_Main __instance)
        {
            if (__instance != null && CfgEnableCrowdfunding.Value)
                NativeOpsHubWindow.InjectEntryButton(__instance.transform, "MGT2_Btn_Crowdfund", "自定义众筹", 1, new Vector2(-58f, -8f));
        }
    }
}
