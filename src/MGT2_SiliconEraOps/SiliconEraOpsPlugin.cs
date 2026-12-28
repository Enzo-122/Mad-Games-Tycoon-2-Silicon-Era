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
    // Mad Games Tycoon 2 - Silicon Era Executive Operations, Crowdfunding & Strategic Equity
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
    [BepInPlugin("mgt2.siliconeraops", "MGT2 Silicon Era Executive Operations", "2.3.2")]
    public sealed class SiliconEraOpsPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> CfgEnableSubsidiaryOps;
        internal static ConfigEntry<bool> CfgEnableBleedingEdgeTechDrag;
        internal static ConfigEntry<bool> CfgEnableCrowdfunding;

        private Harmony _harmony;
        private static mainScript _cachedMain;
        private static float _nextMainLookup;
        private static MethodInfo _miMarkEscape;
        private static bool _markEscapeResolved;

        private struct ReviewPoints
        {
            internal bool Active;
            internal float Gameplay, Graphics, Sound, Technology;
        }

        private void Awake()
        {
            Log = Logger;
            _harmony = new Harmony("mgt2.siliconeraops");

            CfgEnableSubsidiaryOps = Config.Bind("SubsidiaryOps", "EnableActiveSubsidiaries", true,
                "Enables active subsidiary operations: legacy game auto-patching, IP maintenance, and autonomous project initiation (Ctrl+Shift+S).");
            CfgEnableBleedingEdgeTechDrag = Config.Bind("SubsidiaryOps", "EnableBleedingEdgeTechDrag", true,
                "Apply integration delays and extra development bugs when your games use features ahead of their original year. Supporting subsidiaries reduce the extra bugs. Switch off to disable both penalties without disabling co-development.");
            CfgEnableCrowdfunding = Config.Bind("Crowdfunding", "EnableCustomCrowdfunding", true,
                "Enables custom-goal crowdfunding campaigns with over-promise & post-launch public backlash mechanics (Ctrl+Shift+C).");
        }

        private void Start()
        {
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.NonPublic;
            int patched = 0;
            patched += ParentAcquisitionGuard.Install(_harmony);
            LaunchCalendar.Install(_harmony);
            patched += LicensedIp.Install(_harmony);

            patched += PatchPost(typeof(mainScript).GetMethod("WochenUpdates", bf), "Postfix_WochenUpdates", sbf);
            patched += PatchHooks(typeof(mainScript).GetMethod("UpdateBankWarning", bf), "Prefix_UpdateBankWarning", null, null, sbf);
            patched += PatchPost(typeof(mainScript).GetMethod("MonatlicheUpdates", bf), "Postfix_MonatlicheUpdates", sbf);
            patched += PatchPost(typeof(mainScript).GetMethod("InitNewGame", bf), "Postfix_InitNewGame", sbf);
            patched += PatchHooks(typeof(gameScript).GetMethod("SetOnMarket", bf),
                "Prefix_GameSetOnMarket", "Postfix_GameSetOnMarket", null, sbf);
            patched += PatchHooks(typeof(gameScript).GetMethod("CalcReview", bf, null, new[] { typeof(bool) }, null),
                "Prefix_GameCalcReview", null, "Finalizer_GameCalcReview", sbf);
            patched += PatchHooks(typeof(taskGame).GetMethod("Work", bf, null, new[] { typeof(float), typeof(int) }, null),
                "Prefix_TaskGameWork", null, null, sbf);
            patched += PatchHooks(typeof(publisherScript).GetMethod("CreateNewGame2", bf, null, new[] { typeof(bool), typeof(bool) }, null),
                "Prefix_CreateNewGame2", null, null, sbf);
            patched += PatchPost(typeof(savegameScript).GetMethod("Save", bf, null, new[] { typeof(int) }, null), "Postfix_Save", sbf);
            patched += PatchPost(typeof(savegameScript).GetMethod("Load", bf, null, new[] { typeof(int) }, null), "Postfix_Load", sbf);

            // Event-driven native button injection on vanilla Subsidiary & Marketing windows (zero per-frame scans!)
            patched += PatchPost(typeof(Menu_Stats_Tochterfirma_Main).GetMethod("Init", bf), "Postfix_TochterMainInit", sbf);
            patched += PatchPost(typeof(Menu_Statistics_Tochterfirmen).GetMethod("Init", bf), "Postfix_TochterListInit", sbf);
            patched += PatchPost(typeof(Menu_Marketing_Main).GetMethod("Init", bf), "Postfix_MarketingMainInit", sbf);

            patched += PatchHooks(typeof(gameScript).GetMethod("SellGame", bf, null, Type.EmptyTypes, null),
                "Prefix_StoreSales", "Postfix_StoreSales", null, sbf);
            SceneManager.sceneLoaded += OnSceneLoaded;

            Log.LogInfo("MGT2 Silicon Era Ops " + Info.Metadata.Version + " active (patched " + patched
                + " hooks; Hotkeys: Ctrl+Shift+S = Subsidiary Ops, Ctrl+Shift+C = Crowdfunding; IsolatedOverlayCanvas + SafeAddFans).");
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            CrowdfundingEngine.ResetGameIndex();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                _cachedMain = null;
                _nextMainLookup = 0f;
                if (mode == LoadSceneMode.Single) OpsState.Reset();
                NativePlatformAndStreamWindow.Cleanup();
                NativeOpsHubWindow.ResetSceneUi();
            }
            catch { }
        }

        private int PatchPost(MethodBase target, string postfixName, BindingFlags sbf)
        {
            return PatchHooks(target, null, postfixName, null, sbf);
        }

        private int PatchHooks(MethodBase target, string prefixName, string postfixName, string finalizerName, BindingFlags sbf)
        {
            if (target == null) return 0;
            try
            {
                _harmony.Patch(target, prefix: GetHook(prefixName, sbf), postfix: GetHook(postfixName, sbf),
                    finalizer: GetHook(finalizerName, sbf));
                return 1;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip Ops patch " + target.DeclaringType.Name + "." + target.Name + ": " + ex.Message);
                return 0;
            }
        }

        private static HarmonyMethod GetHook(string name, BindingFlags flags)
        {
            return name == null ? null : new HarmonyMethod(typeof(SiliconEraOpsPlugin).GetMethod(name, flags));
        }

        internal static bool CanMutate(mainScript main)
        {
            return main != null && !main.multiplayer && !main.mpLobbyOpen &&
                (main.save_ == null || !main.save_.loadingSavegame);
        }

        internal static int WeekIndex(mainScript main)
        {
            return main.year * 48 + (main.month - 1) * 4 + Mathf.Clamp(main.week - 1, 0, 3);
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
            OpsMenuOverlay.Tick();
            bool ctrlShift = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                          && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            if (ctrlShift && Input.GetKeyDown(KeyCode.D))
            {
                if (NativePlatformAndStreamWindow.IsOpen) PlatformBridge.Close();
                else PlatformBridge.Open(0);
            }
            else if (NativePlatformAndStreamWindow.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                PlatformBridge.Close();
                NotifyEscapeConsumed();
            }
            else if (ctrlShift && Input.GetKeyDown(KeyCode.S))
            {
                NativeOpsHubWindow.ToggleTab(0);
            }
            else if (ctrlShift && Input.GetKeyDown(KeyCode.C))
            {
                NativeOpsHubWindow.ToggleTab(1);
            }
            else if (NativeOpsHubWindow.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                NativeOpsHubWindow.HandleEscape();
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
            try { PlatformBridge.Tick(__instance); }
            catch (Exception ex) { Log.LogWarning("Store & creators: " + ex.Message); }
            try { LicensedIp.TickWeekly(__instance); }
            catch (Exception ex) { Log.LogWarning("Licensed IP weekly update: " + ex.Message); }
            try { SubsidiaryOpsEngine.TickWeekly(__instance); }
            catch (Exception ex) { Log.LogWarning("SubsidiaryOps TickWeekly: " + ex.Message); }
            try { CrowdfundingEngine.TickWeekly(__instance); }
            catch (Exception ex) { Log.LogWarning("Crowdfunding TickWeekly: " + ex.Message); }
            try { ParentAffiliationEngine.TickWeekly(__instance); }
            catch (Exception ex) { Log.LogWarning("Parent affiliation weekly settlement: " + ex.Message); }
        }

        private static void Prefix_UpdateBankWarning(mainScript __instance)
        {
            try { ParentAffiliationEngine.DrawCredit(__instance); }
            catch (Exception ex) { Log.LogWarning("Parent emergency credit: " + ex.Message); }
        }

        private static void Postfix_MonatlicheUpdates(mainScript __instance)
        {
            try { StrategicEquityEngine.TickQuarterly(__instance); }
            catch (Exception ex) { Log.LogWarning("Strategic equity settlement: " + ex.Message); }
        }

        private static bool Prefix_CreateNewGame2(publisherScript __instance, bool forceContractGame, bool newTryForTochterfirma,
            ref gameScript __result)
        {
            if (LicensedIp.HandleStudioSchedule(__instance, forceContractGame, newTryForTochterfirma))
            {
                __result = null;
                return false;
            }
            if (__instance == null || !CoDevSupportEngine.Enabled(__instance.mS_) ||
                !CoDevSupportEngine.IsAssigned(__instance) || !__instance.IsMyTochterfirma())
                return true;
            try { CoDevSupportEngine.HoldIndependentProjects(__instance, forceContractGame, newTryForTochterfirma); }
            catch (Exception ex) { Log.LogWarning("Co-development subsidiary schedule: " + ex.Message); }
            __result = null;
            return false;
        }

        private static void Prefix_TaskGameWork(taskGame __instance, ref float f, int what)
        {
            try { CoDevSupportEngine.ApplyWork(__instance, ref f, what); }
            catch (Exception ex) { Log.LogWarning("Co-development work: " + ex.Message); }
        }

        [HarmonyAfter("mgt2.siliconerabalance")]
        [HarmonyBefore("mgt2.siliconeraworld")]
        private static void Prefix_GameCalcReview(gameScript __instance, out ReviewPoints __state)
        {
            __state = default(ReviewPoints);
            try
            {
                if (__instance == null || __instance.reviewTotal > 0) return;
                float bonus = StrategicEquityEngine.GetQualityBonus(__instance);
                if (bonus <= 0f) return;
                __state.Gameplay = __instance.points_gameplay;
                __state.Graphics = __instance.points_grafik;
                __state.Sound = __instance.points_sound;
                __state.Technology = __instance.points_technik;
                __state.Active = true;
                __instance.points_gameplay *= 1f + bonus;
                __instance.points_grafik *= 1f + bonus;
                __instance.points_sound *= 1f + bonus;
                __instance.points_technik *= 1f + bonus;
            }
            catch (Exception ex) { Log.LogWarning("Strategic equity review: " + ex.Message); }
        }

        [HarmonyAfter("mgt2.siliconeraworld")]
        private static Exception Finalizer_GameCalcReview(gameScript __instance, ReviewPoints __state, Exception __exception)
        {
            if (__instance != null && __state.Active)
            {
                __instance.points_gameplay = __state.Gameplay;
                __instance.points_grafik = __state.Graphics;
                __instance.points_sound = __state.Sound;
                __instance.points_technik = __state.Technology;
            }
            return __exception;
        }

        private static void Postfix_InitNewGame(mainScript __instance)
        {
            try
            {
                _cachedMain = __instance;
                OpsState.Reset();
                NativePlatformAndStreamWindow.Cleanup();
                NativeOpsHubWindow.ResetSceneUi();
            }
            catch (Exception ex) { if (Log != null) Log.LogWarning("Postfix_InitNewGame: " + ex.Message); }
        }

        private static void Prefix_GameSetOnMarket(gameScript __instance, out bool __state)
        {
            __state = __instance != null && !__instance.isOnMarket;
        }

        private static void Postfix_GameSetOnMarket(gameScript __instance, bool __state)
        {
            if (LaunchCalendar.Waiting(__instance))
            {
                if (__state && __instance.isOnMarket) LaunchCalendar.Remember(__instance);
                return;
            }
            DispatchRelease(__instance, __state, false);
        }

        internal static void DispatchRelease(gameScript __instance, bool __state, bool firstSellingWeek)
        {
            try { CrowdfundingEngine.EvaluateOnLaunch(__instance); }
            catch (Exception ex) { Log.LogWarning("Crowdfunding EvaluateOnLaunch: " + ex.Message); }
            if (!__state) return;
            if (__instance != null && __instance.isOnMarket && CanMutate(__instance.mS_))
            {
                DigitalStorefront.OnLaunch(__instance, firstSellingWeek);
                CreatorEcosystem.OnRelease(__instance);
            }
            try { StrategicEquityEngine.ApplyLaunch(__instance); }
            catch (Exception ex) { Log.LogWarning("Strategic equity launch: " + ex.Message); }
            LicensedIp.OnRelease(__instance);
            try { ParentAffiliationEngine.OnRelease(__instance); }
            catch (Exception ex) { Log.LogWarning("Parent affiliation launch: " + ex.Message); }
        }

        private struct SaleRecord
        {
            internal long Sold;
            internal float Hype;
            internal bool Own;
        }
        private static void Prefix_StoreSales(gameScript __instance, out SaleRecord __state)
        {
            __state = default(SaleRecord);
            if (__instance == null || !__instance.isOnMarket || __instance.inDevelopment ||
                !CanMutate(__instance.mS_) || __instance.developerID != __instance.mS_.myID) return;
            // Covers saves where another mod advanced the countdown to zero between sales.
            if (__instance.releaseDate <= 0) LaunchCalendar.FirstSale(__instance);
            __state.Own = true;
            __state.Sold = __instance.sellsTotalOnline;
            __state.Hype = __instance.hype;
        }
        private static void Postfix_StoreSales(gameScript __instance, SaleRecord __state)
        {
            if (!__state.Own || __instance == null) return;
            DigitalStorefront.RecordSales(__instance, __state.Sold);
            CreatorEcosystem.RetainHype(__instance, __state.Hype);
        }

        private static void Postfix_Save(int i, mainScript ___mS_)
        {
            try { if (CanMutate(___mS_)) OpsState.SaveSlot(i); }
            catch (Exception ex) { if (Log != null) Log.LogWarning("Postfix_Save: " + ex.Message); }
        }

        private static void Postfix_Load(int i, mainScript ___mS_)
        {
            try
            {
                if (CanMutate(___mS_))
                {
                    OpsState.LoadSlot(i);
                    LicensedIp.ReconcileLoad(___mS_);
                }
                else OpsState.Reset();
                NativePlatformAndStreamWindow.Cleanup();
                NativeOpsHubWindow.ResetSceneUi();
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
