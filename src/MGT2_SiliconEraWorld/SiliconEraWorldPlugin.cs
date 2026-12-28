using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mgt2SiliconEraWorld
{
    // Mad Games Tycoon 2 - Silicon Era v1.1.1 Living World & Interconnected Systems Expansion
    // Provided by NexusMods: zjjans | GitHub: Enzo-122, hhx79
    //
    // Features (Ctrl + Shift + W):
    //  1. Game Patent Office & IP Licensing / Cross-Studio Crossovers
    //  2. Choice-Driven Dynamic Industry Events + Floating Screen-Level HUD Alert Banner & Pending Pill (v1.1.1)
    //  3. Living Rival Studios + Real 8-Week Rival Sales Blitzes & Quality Counter-Crush + News Broadcasts (v1.1.1)
    //  4. In-House Proprietary Engine Onboarding Curve vs. Mastery Tradeoffs (v1.1.1)
    //  5. Annual Mad Games Awards Lobbying & Bribery Scandal Backlash (v1.1.1)
    //  6. Live Player Community & Press Reviews (+ optional async OpenAI/Ollama BYOK LLM)
    [BepInPlugin("mgt2.siliconeraworld", "MGT2 Silicon Era Living World & Patents", "2.3.2")]
    public sealed class SiliconEraWorldPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> CfgEnableCommercialSnipe, CfgEnableCopycat, CfgEnableEarlyAccess, CfgEnableStudioReputation;
        internal static ConfigEntry<int> CfgEarlyAccessStartYear;
        internal static ConfigEntry<bool> CfgEnablePatentsAndIp;
        internal static ConfigEntry<bool> CfgEnableRandomEvents;
        internal static ConfigEntry<bool> CfgEnableLivingWorld;
        internal static ConfigEntry<bool> CfgEnableHudAlerts;
        internal static ConfigEntry<bool> CfgEnableEngineTradeoffs;
        internal static ConfigEntry<int> CfgStudioDifficulty;
        internal static ConfigEntry<bool> CfgEnableAwardLobbying;
        internal static ConfigEntry<bool> CfgEnableGameStory;
        internal static ConfigEntry<bool> CfgShowExactStoryNumbers;
        internal const int DefaultReviewTokens = 2000;
        internal static ConfigEntry<bool> CfgShowFloatingDockPill;
        internal static ConfigEntry<float> CfgUiScale;

        // Optional BYOK OpenAI-compatible / DeepSeek / Local Ollama LLM settings (OFF by default -> zero latency world-aware offline engine)
        internal static ConfigEntry<bool> CfgLlmEnabled;
        internal static ConfigEntry<bool> CfgLlmDynamicOpinion;
        internal static ConfigEntry<string> CfgLlmEndpoint;
        internal static ConfigEntry<string> CfgLlmModel;
        internal static ConfigEntry<string> CfgLlmApiKey;
        internal static ConfigEntry<float> CfgLlmTemperature;
        internal static ConfigEntry<int> CfgLlmMaxTokens;
        internal static ConfigEntry<int> CfgLlmTimeoutSec;
        internal static ConfigEntry<int> CfgLlmOpinionCooldownWeeks;
        internal static ConfigEntry<int> CfgLlmMaxConcurrentRequests;
        internal static ConfigEntry<bool> CfgEnablePromptFileHotReload;
        internal static ConfigEntry<bool> CfgEnableExternalAiGameDescBridge;

        private Harmony _harmony;
        private static mainScript _cachedMain;
        private static float _nextMainLookup;

        private struct ReviewPoints
        {
            public bool Active;
            public bool CopycatReview;
            public float Gameplay;
            public float Graphics;
            public float Technology;
        }

        private struct SellBlitzState
        {
            public bool Active;
            public float OrigBonusAddons;
        }

        private void Awake()
        {
            Log = Logger;
            _harmony = new Harmony("mgt2.siliconeraworld");

            CfgEnableCommercialSnipe = Config.Bind("Commerce", "EnableCommercialSnipe", true,
                "Allow new campaigns from the World Hub. Existing bookings still settle. Single player with limited funds.");
            CfgEnableCopycat = Config.Bind("Commerce", "EnableCopycat", true,
                "Allow new reverse-engineering projects. Existing liabilities and contracts remain in force.");
            CfgEnableStudioReputation = Config.Bind("Community", "EnableStudioReputation", true,
                "Remember studio decisions, publish reputation threads and apply bounded trust effects.");
            CfgEnableEarlyAccess = Config.Bind("Commerce", "EnableEarlyAccess", true,
                "Allow new Early Access campaigns. Existing campaigns still settle.");
            CfgEarlyAccessStartYear = Config.Bind("Commerce", "EarlyAccessStartYear", 2005,
                new ConfigDescription("Earliest year for new Early Access releases.", new AcceptableValueRange<int>(1976, 2200)));
            CfgEnablePatentsAndIp = Config.Bind("Gameplay", "EnablePatentsAndIpCrossovers", true,
                "Enables the Game Patent Office (licensing royalties / exclusive moats / disputes) and IP Licensing & Cross-Studio Crossovers (Ctrl+Shift+W).");
            CfgEnableRandomEvents = Config.Bind("Gameplay", "EnableDynamicIndustryEvents", true,
                "Enables choice-driven industry random events every 9-15 weeks.");
            CfgEnableLivingWorld = Config.Bind("LivingWorld", "EnableRivalAgendasAndCommunity", true,
                "Enables living rival studio personalities, agendas, real 8-week rival sales blitzes & quality counter-crushes, and live player community threads.");
            CfgEnableHudAlerts = Config.Bind("LivingWorld", "EnableFloatingHudAlerts", true,
                "v1.1.1: Displays non-intrusive floating screen-level HUD alert banners and a persistent pending-event pill so you never miss Dynamic Events or Rival Blitzes.");
            CfgEnableEngineTradeoffs = Config.Bind("Gameplay", "EnableProprietaryEngineTradeoffs", true,
                "v1.1.1: Private in-house engines start with an onboarding curve (slower dev + more bugs on Games 0-1) and unlock exclusive Mastery bonuses on Games 3+. Sold/3rd-party engines are neutral.");
            CfgStudioDifficulty = Config.Bind("Gameplay", "StudioDifficulty", 0,
                new ConfigDescription("Silicon Era economy for older saves without a saved preset: 0 Standard, 1 Hardcore, 2 Tycoon. For new games choose Hardcore in the native menu; Tycoon may be the default for original difficulty choices.",
                    new AcceptableValueRange<int>(0, 2)));
            CfgEnableAwardLobbying = Config.Bind("Gameplay", "EnableAwardLobbyingAndBacklash", true,
                "v1.1.1: Enables annual Mad Games Awards lobbying/bribery with real scandal backlash when lobbying low-scoring games.");
            CfgShowExactStoryNumbers = Config.Bind("Gameplay", "ShowExactStoryNumbers", false,
                "Show precise story modifiers in the Story Workshop instead of the creative director's notes. This does not change the simulation.");
            CfgEnableGameStory = Config.Bind("Gameplay", "EnableGameStoryWorkshop", true,
                "v1.3.0: Enables the 100-tag Custom Game Story Workshop (Ctrl+Shift+G) with real EngineFeatures tech-ahead unlocks, quality/hype/controversy tradeoffs, and AI press review integration.");
            CfgShowFloatingDockPill = Config.Bind("UI", "ShowFloatingDockPill", true,
                "Show the optional Silicon Era floating quick-launch pill during gameplay.");
            CfgUiScale = Config.Bind("UI", "UiScale", 1.10f,
                "Global Silicon Era UI scale (0.90 to 1.40). Also available in the quick menu.");
            CfgUiScale.Value = Mathf.Clamp(CfgUiScale.Value, 0.90f, 1.40f);

            CfgLlmEnabled = Config.Bind("OptionalLLM", "EnableLiveLlmReviews", false,
                "v1.2.0 Optional: Enable live era-locked, Living-World-aware 3-outlet press & 5-player reviews via DeepSeek / OpenAI / local Ollama (async ThreadPool, zero FPS impact).");
            CfgLlmDynamicOpinion = Config.Bind("OptionalLLM", "EnableLlmDynamicOpinion", true,
                "Generate dynamic community and investor discussions using the configured LLM when live reviews are enabled.");
            CfgLlmEndpoint = Config.Bind("OptionalLLM", "ApiEndpoint", "https://api.deepseek.com/v1/chat/completions",
                "OpenAI-compatible chat completions URL (e.g. https://api.deepseek.com/v1/chat/completions, https://api.openai.com/v1/chat/completions, or local Ollama http://localhost:11434/v1/chat/completions).");
            CfgLlmModel = Config.Bind("OptionalLLM", "ModelName", "deepseek-chat",
                "Model identifier for your LLM endpoint (e.g. deepseek-chat, gpt-4o-mini, qwen2.5, llama3.2).");
            CfgLlmApiKey = Config.Bind("OptionalLLM", "ApiKey", "",
                "Bearer API key (leave empty for local Ollama).");
            CfgLlmTemperature = Config.Bind("OptionalLLM", "Temperature", 1.0f,
                "Sampling temperature for AI reviews (0.2 - 1.5; default 1.0 gives vivid press & player voices).");
            CfgLlmMaxTokens = Config.Bind("OptionalLLM", "MaxTokens", DefaultReviewTokens,
                new ConfigDescription("Maximum response tokens per AI review. Higher limits can increase provider charges.",
                    new AcceptableValueRange<int>(64, 4096)));
            CfgLlmTimeoutSec = Config.Bind("OptionalLLM", "TimeoutSeconds", 60,
                "HTTP request timeout in seconds for async LLM reviews.");
            CfgLlmOpinionCooldownWeeks = Config.Bind("OptionalLLM", "OpinionCooldownWeeks", 0,
                new ConfigDescription("Minimum in-game weeks between automatic LLM community/investor thread updates (0 = every event uses live LLM; raise to 2-4 to conserve API tokens).",
                    new AcceptableValueRange<int>(0, 12)));
            CfgLlmMaxConcurrentRequests = Config.Bind("OptionalLLM", "MaxConcurrentLlmRequests", 3,
                new ConfigDescription("Maximum concurrent background LLM HTTP requests (additional opinion events queue safely instead of being dropped).",
                    new AcceptableValueRange<int>(1, 6)));
            CfgEnablePromptFileHotReload = Config.Bind("OptionalLLM", "EnablePromptFileHotReload", true,
                "Hot-read customizable prompt directives from BepInEx/config/SiliconEra_LLM_Opinion_Prompt.txt and SiliconEra_LLM_Review_Prompt.txt before each LLM request.");
            CfgEnableExternalAiGameDescBridge = Config.Bind("OptionalLLM", "EnableExternalAiGameDescBridge", true,
                "v1.2.0: If external mod mods/AI_GameDesc exists, safely exports world_context.txt and syncs 【行业世界状态】 into ai_config.json with strict JSON validation & backup.");
            CommunityPromptStore.Initialize();
        }

        private void Start()
        {
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.NonPublic;
            int patched = 0;

            patched += PatchPost(typeof(mainScript).GetMethod("WochenUpdates", bf), "Postfix_WochenUpdates", sbf);
            patched += PatchPost(typeof(mainScript).GetMethod("InitNewGame", bf), "Postfix_InitNewGame", sbf);
            patched += PatchPreAndPost(typeof(gameScript).GetMethod("SetOnMarket", bf), "Prefix_GameSetOnMarket", "Postfix_GameSetOnMarket", sbf);
            patched += PatchPost(typeof(Menu_Dev_AddonSelectGame).GetMethod("CheckGameData", bf), "Postfix_ExpansionHost", sbf);
            patched += PatchPost(typeof(Menu_Dev_AddonMMOSelectGame).GetMethod("CheckGameData", bf), "Postfix_MmoHost", sbf);
            patched += PatchPost(typeof(Menu_Marketing_Main).GetMethod("Start", bf), "Postfix_MarketingStart", sbf);
            SalesLink.Install(_harmony);
            CopycatEngine.Install(_harmony);
            EarlyAccessEngine.Install(_harmony);
            DeepEvents.Install();
            AiEcosystemEngine.Install(_harmony);
            StudioDifficulty.Install(_harmony);
            PortMenuIntegration.Install(_harmony);
            patched += PatchPreAndFinalizer(typeof(gameScript).GetMethod("CalcReview", bf),
                "Prefix_GameCalcReview", "Finalizer_GameCalcReview", sbf);
            patched += PatchPost(typeof(games).GetMethod("SetPortFlags", bf, null, new[] { typeof(gameScript) }, null),
                "Postfix_SetPortFlags", sbf);
            patched += PatchPost(typeof(Menu_DevGame_Complete).GetMethod("Init", bf, null, new[] { typeof(gameScript), typeof(taskGame) }, null),
                "Postfix_DevGameCompleteInit", sbf);
            patched += PatchPost(typeof(Menu_Forschung).GetMethod("Init", bf, null, new[] { typeof(int), typeof(int) }, null), "Postfix_ResearchInit", sbf);
            patched += PatchPost(typeof(Menu_DevGame).GetMethod("Init", bf, null, new[] { typeof(roomScript) }, null), "Postfix_DevGameInit", sbf);
            patched += PatchPost(typeof(Menu_Review).GetMethod("Init", bf, null, new[] { typeof(gameScript) }, null), "Postfix_ReviewInit", sbf);
            patched += PatchPost(typeof(Menu_Stats_MyGames_Main).GetMethod("Start", bf), "Postfix_MyGamesStart", sbf);
            patched += PatchPost(typeof(savegameScript).GetMethod("Save", bf, null, new[] { typeof(int) }, null), "Postfix_Save", sbf);
            patched += PatchPost(typeof(savegameScript).GetMethod("Load", bf, null, new[] { typeof(int) }, null), "Postfix_Load", sbf);

            // v1.1.1: Real Rival Sales Blitz multiplier on gameScript.SellGame() (Prefix + Finalizer guarantees restore!)
            patched += PatchPreAndFinalizer(typeof(gameScript).GetMethod("SellGame", bf), "Prefix_GameSellGame", "Finalizer_GameSellGame", sbf);

            // v1.1.1: In-House Proprietary Engine Onboarding vs. Mastery on taskGame.Work(float, int)
            patched += PatchPreAndPost(typeof(taskGame).GetMethod("Work", bf, null, new[] { typeof(float), typeof(int) }, null),
                "Prefix_TaskGameWork", "Postfix_TaskGameWork", sbf);

            // v1.1.1: Annual Mad Games Awards Lobbying & Bribery Backlash on Menu_Awards.Init()
            patched += PatchPreAndPost(typeof(Menu_Awards).GetMethod("Init", bf, null, Type.EmptyTypes, null),
                "Prefix_MenuAwardsInit", "Postfix_MenuAwardsInit", sbf);

            // Event-driven native button injection into vanilla Publisher & IP menus (zero per-frame scans!)
            patched += PatchPost(typeof(Menu_Statistics_Publisher).GetMethod("Init", bf), "Postfix_PublisherListInit", sbf);
            patched += PatchPost(typeof(Menu_Stats_ShowMyIPs).GetMethod("Init", bf), "Postfix_ShowIpInit", sbf);
            patched += PatchPost(typeof(Menu_IpHandelMain).GetMethod("Start", bf), "Postfix_IpHandelInit", sbf);

            // v1.1.2: Fix MenuPresentation ESC hijack + always-accessible Top-Bar & NativeHub buttons
            EscapeKeyGuard.Install(_harmony);
            FinancialResearchDesk.Install(_harmony);
            OpinionEngine.Install(_harmony);
            SiliconEraDockAndHubBridge.Configure(Config);
            SiliconEraDockAndHubBridge.Install(_harmony);

            SceneManager.sceneLoaded += OnSceneLoaded;
            CommunityPromptStore.DetectLegacyPatch();
            NpcOnlineLiveOps.Install();
            LicensedReleaseBridge.Install(_harmony);

            Log.LogInfo("MGT2 Silicon Era Living World 2.3.2 active (patched " + patched
                + " hooks; Hotkeys: Ctrl+Shift+W = Living World Hub, Ctrl+Shift+G = Story Workshop, Ctrl+Shift+O = Production Workbench; HUDAlerts="
                + CfgEnableHudAlerts.Value + "; EscGuard=" + EscapeKeyGuard.IsInstalled
                + "; AiBridge=True; StoryWorkshop=" + CfgEnableGameStory.Value + "; LiveLLM=" + CfgLlmEnabled.Value + ").");
        }

        private void OnDestroy()
        {
            LicensedReleaseBridge.Disconnect();
            OptimizationEngine.ResetGameIndex();
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                _cachedMain = null;
                _nextMainLookup = 0f;
                if (mode == LoadSceneMode.Single)
                {
                    WorldState.Reset();
                    WorldState.CurrentSlot = -1;
                }
                else
                    WorldState.BumpSession();
                WorldAlertHud.HideAll();
                SiliconEraDockAndHubBridge.OnSceneLoaded();
                NativeWorldHubWindow.ResetUiState();
                NativeOptimizationWindow.ResetUiState();
                NextGenResearchWindow.ResetUiState();
                FinancialDeskWindow.ResetUiState();
                ForbesRankingWindow.ResetUiState();
                WorkbenchIntegration.HideWarning();
                TechDragReadout.Reset();
                PlatformEntries.Reset();
                IpMenuEntries.Reset();
                EscapeKeyGuard.OnSceneLoaded();
            }
            catch { }
        }

        private int PatchPre(MethodBase target, string prefixName, BindingFlags sbf)
        {
            if (target == null) return 0;
            try
            {
                var m = typeof(SiliconEraWorldPlugin).GetMethod(prefixName, sbf);
                if (m == null) return 0;
                _harmony.Patch(target, prefix: new HarmonyMethod(m));
                return 1;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip World prefix " + target.DeclaringType.Name + "." + target.Name + ": " + ex.Message);
                return 0;
            }
        }

        private int PatchPost(MethodBase target, string postfixName, BindingFlags sbf)
        {
            if (target == null) return 0;
            try
            {
                var m = typeof(SiliconEraWorldPlugin).GetMethod(postfixName, sbf);
                if (m == null) return 0;
                _harmony.Patch(target, postfix: new HarmonyMethod(m));
                return 1;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip World postfix " + target.DeclaringType.Name + "." + target.Name + ": " + ex.Message);
                return 0;
            }
        }

        private int PatchPreAndPost(MethodBase target, string preName, string postName, BindingFlags sbf)
        {
            if (target == null) return 0;
            try
            {
                var pre = typeof(SiliconEraWorldPlugin).GetMethod(preName, sbf);
                var post = typeof(SiliconEraWorldPlugin).GetMethod(postName, sbf);
                if (pre == null || post == null) return 0;
                _harmony.Patch(target, prefix: new HarmonyMethod(pre), postfix: new HarmonyMethod(post));
                return 1;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip World pre/post " + target.DeclaringType.Name + "." + target.Name + ": " + ex.Message);
                return 0;
            }
        }

        private int PatchPreAndFinalizer(MethodBase target, string preName, string finName, BindingFlags sbf)
        {
            if (target == null) return 0;
            try
            {
                var pre = typeof(SiliconEraWorldPlugin).GetMethod(preName, sbf);
                var fin = typeof(SiliconEraWorldPlugin).GetMethod(finName, sbf);
                if (pre == null || fin == null) return 0;
                _harmony.Patch(target, prefix: new HarmonyMethod(pre), finalizer: new HarmonyMethod(fin));
                return 1;
            }
            catch (Exception ex)
            {
                Log.LogWarning("Skip World pre/fin " + target.DeclaringType.Name + "." + target.Name + ": " + ex.Message);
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
            LivingWorldAndAiEngine.DrainLlmQueue();
            WorkbenchIntegration.TickWarning();
            TechDragReadout.Tick();
            CopycatUi.Tick();
            WorldMenuOverlay.Tick();
            PlatformEntries.Tick();
            IpMenuEntries.Tick();
            WorldAlertHud.Tick();
            SiliconEraDockAndHubBridge.TickDock();
            FinancialDeskWindow.Tick();
            ForbesRankingWindow.Tick();

            bool ctrlShift = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                          && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            if (ctrlShift && Input.GetKeyDown(KeyCode.F) && !WorkbenchIntegration.IsEditingText())
            {
                if (FinancialDeskWindow.IsOpen) FinancialDeskWindow.Close();
                else FinancialDeskWindow.Open();
            }
            else if (ctrlShift && Input.GetKeyDown(KeyCode.W))
            {
                NativeWorldHubWindow.ToggleTab(0);
            }
            else if (ctrlShift && Input.GetKeyDown(KeyCode.G))
            {
                NativeWorldHubWindow.ToggleTab(4);
            }
            else if (ctrlShift && Input.GetKeyDown(KeyCode.O) && !WorkbenchIntegration.IsEditingText())
            {
                NativeOptimizationWindow.Toggle();
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (CopycatUi.IsOpen)
                {
                    CopycatUi.Close();
                    EscapeKeyGuard.MarkModConsumedEscape();
                }
                else if (SiliconEraDockAndHubBridge.IsQuickMenuOpen)
                {
                    SiliconEraDockAndHubBridge.CloseQuickMenu();
                    EscapeKeyGuard.MarkModConsumedEscape();
                }
                else if (ForbesRankingWindow.IsOpen)
                {
                    ForbesRankingWindow.Close();
                    EscapeKeyGuard.MarkModConsumedEscape();
                }
                else if (FinancialDeskWindow.IsOpen)
                {
                    FinancialDeskWindow.Close();
                    EscapeKeyGuard.MarkModConsumedEscape();
                }
                else if (NativeOptimizationWindow.IsOpen)
                {
                    CloseWorkbenchForEscape();
                }
                else if (NextGenResearchWindow.IsOpen)
                {
                    NextGenResearchWindow.Close();
                    EscapeKeyGuard.MarkModConsumedEscape();
                }
                else if (NativeWorldHubWindow.IsOpen)
                {
                    NativeWorldHubWindow.Close();
                    EscapeKeyGuard.MarkModConsumedEscape();
                }
            }

            if (NativeWorldHubWindow.IsOpen)
                NativeWorldHubWindow.TickWhileOpen();

            if (NativeOptimizationWindow.IsOpen)
                NativeOptimizationWindow.TickWhileOpen();

            EscapeKeyGuard.TrackUguiState();
        }

        internal static bool CloseWorkbenchForEscape()
        {
            if (!NativeOptimizationWindow.IsOpen) return false;
            NativeOptimizationWindow.Close();
            EscapeKeyGuard.MarkModConsumedEscape();
            return true;
        }

        private static void Postfix_WochenUpdates(mainScript __instance)
        {
            _cachedMain = __instance;
            UpdateOnlineWeek(__instance);
            if (Commerce.CanAct(__instance))
            {
                try { CommercialSnipe.Tick(__instance); }
                catch (Exception ex) { Log.LogWarning("Campaign week: " + ex.Message); }
                try { CopycatEngine.TickWeekly(__instance); }
                catch (Exception ex) { Log.LogWarning("Design claims: " + ex.Message); }
                try { EarlyAccessEngine.Tick(__instance); }
                catch (Exception ex) { Log.LogWarning("Early Access week: " + ex.Message); }
            }
            try { StudioReputationEngine.Tick(__instance); }
            catch (Exception ex) { Log.LogWarning("Studio reputation: " + ex.Message); }
            try { CrossoverEngine.Tick(__instance); }
            catch (Exception ex) { Log.LogWarning("Crossover weekly: " + ex.Message); }
            try { WorkbenchIntegration.TickResearch(__instance); }
            catch (Exception ex) { Log.LogWarning("Workbench weekly update: " + ex.Message); }

            if (CfgEnablePatentsAndIp.Value)
            {
                try { PatentAndIpEngine.TickWeekly(__instance); }
                catch (Exception ex) { Log.LogWarning("PatentAndIp TickWeekly: " + ex.Message); }
            }
            if (OpinionEngine.CanWrite(__instance))
            {
                try { BusinessAutoPilot.Tick(__instance); }
                catch (Exception ex) { Log.LogWarning("Business automation: " + ex.Message); }
                try { IndustryEventsEngine.TickWeekly(__instance); }
                catch (Exception ex) { Log.LogWarning("IndustryEvents TickWeekly: " + ex.Message); }
            }
            if (CfgEnableLivingWorld.Value)
            {
                try { LivingWorldAndAiEngine.TickWeekly(__instance); }
                catch (Exception ex) { Log.LogWarning("LivingWorld TickWeekly: " + ex.Message); }
            }
            if (CfgEnableGameStory.Value)
            {
                try { GameStoryEngine.TickWeekly(__instance); }
                catch (Exception ex) { Log.LogWarning("GameStory TickWeekly: " + ex.Message); }
            }
            if (OpinionEngine.CanWrite(__instance))
            {
                CommunityLifecycle.TickWeekly(__instance);
                ForbesRankingEngine.TickWeekly(__instance);
            }
            try { OpinionEngine.TickWeekly(__instance); }
            catch (Exception ex) { Log.LogWarning("Opinion weekly update: " + ex.Message); }
            try { NextGenResearch.TickWeekly(__instance); }
            catch (Exception ex) { Log.LogWarning("NextGenResearch TickWeekly: " + ex.Message); }
        }

        private static void UpdateOnlineWeek(mainScript main)
        {
            try { NpcOnlineMarket.Refresh(main); }
            catch (Exception ex) { Log.LogWarning("Online activity: " + ex.Message); }
        }

        private static void Postfix_InitNewGame(mainScript __instance)
        {
            try
            {
                _cachedMain = __instance;
                WorldState.Reset();
                UpdateOnlineWeek(__instance);
                WorldState.CurrentSlot = -1;
                WorldAlertHud.HideAll();
                SiliconEraDockAndHubBridge.HideAll();
                NativeWorldHubWindow.ResetUiState();
                NativeOptimizationWindow.ResetUiState();
                NextGenResearchWindow.ResetUiState();
                FinancialDeskWindow.ResetUiState();
                ForbesRankingWindow.ResetUiState();
                WorkbenchIntegration.HideWarning();
                TechDragReadout.Reset();
                PlatformEntries.Reset();
                IpMenuEntries.Reset();
            }
            catch (Exception ex)
            {
                if (Log != null) Log.LogWarning("Postfix_InitNewGame: " + ex.Message);
            }
        }

        private static void Prefix_GameCalcReview(gameScript __instance, bool entwicklungsbericht, out ReviewPoints __state)
        {
            __state = default(ReviewPoints);
            __state.CopycatReview = !entwicklungsbericht && __instance && __instance.reviewTotal <= 0;
            try
            {
                if (__instance == null || __instance.mS_ == null || __instance.reviewTotal > 0) return;
                if (__instance.developerID != __instance.mS_.myID || __instance.typ_contractGame) return;

                float legacyBonus = 0f;
                if (!entwicklungsbericht)
                {
                    if (CfgEnablePatentsAndIp.Value)
                        legacyBonus += PatentAndIpEngine.GetExclusiveQualityBonus(__instance.mS_.year);
                    if (CfgEnableEngineTradeoffs.Value)
                        legacyBonus += EngineAndAwardEngine.GetProprietaryQualityBonus(__instance);
                    if (CfgEnableGameStory.Value)
                        legacyBonus += GameStoryEngine.GetStoryQualityBonus(__instance);
                    legacyBonus = Mathf.Clamp(legacyBonus, -0.04f, 0.28f);
                }
                float delta = WorkbenchIntegration.ReviewAdjustment(__instance);
                float combined = Mathf.Clamp(legacyBonus + delta, -0.09f, 0.30f);
                if (Math.Abs(combined) <= 0.001f) return;

                // Preview and release use the same optimization calculation. Apply a single
                // scoped multiplier and restore development points even if review throws.
                __state.Gameplay = __instance.points_gameplay;
                __state.Graphics = __instance.points_grafik;
                __state.Technology = __instance.points_technik;
                __state.Active = true;
                float multiplier = 1f + combined;
                __instance.points_gameplay *= multiplier;
                __instance.points_grafik *= multiplier;
                __instance.points_technik *= multiplier;
            }
            catch (Exception ex) { Log.LogWarning("Workbench review: " + ex.Message); }
        }

        private static Exception Finalizer_GameCalcReview(gameScript __instance, ReviewPoints __state, Exception __exception)
        {
            if (__state.Active && __instance != null)
            {
                __instance.points_gameplay = __state.Gameplay;
                __instance.points_grafik = __state.Graphics;
                __instance.points_technik = __state.Technology;
            }
            if (__exception == null && __state.CopycatReview)
                CopycatEngine.OnReview(__instance, false);
            return __exception;
        }

        private static void Postfix_SetPortFlags(gameScript scriptPort_)
        {
            try
            {
                if (scriptPort_ != null && scriptPort_.mS_ != null)
                    OptimizationEngine.RecordPort(scriptPort_.mS_, scriptPort_);
            }
            catch (Exception ex) { Log.LogWarning("Workbench port registration: " + ex.Message); }
        }

        private static void Postfix_DevGameCompleteInit(Menu_DevGame_Complete __instance, gameScript s1_)
        {
            try { WorkbenchIntegration.ShowWarning(__instance, s1_); }
            catch (Exception ex) { Log.LogWarning("Workbench release preview: " + ex.Message); }
            try { SiliconEraDockAndHubBridge.InjectNativeEntry(__instance.transform, "SE_PlatformOptimization", "平台优化", delegate { NativeOptimizationWindow.OpenTab(1); }, new Vector2(-168f, -34f)); }
            catch { }
        }

        private static void Postfix_ResearchInit(Menu_Forschung __instance)
        {
            if (__instance == null) return;
            Transform frame = NativeWorldHubWindow.FindPopupWindowFrame(__instance.transform);
            if (frame == null) return;
            SiliconEraDockAndHubBridge.InjectNativeEntry(__instance.transform, "SE_Patents", "专利局", delegate { NativeWorldHubWindow.OpenFocused(1); }, new Vector2(-218f, -34f));
            SiliconEraDockAndHubBridge.InjectNativeEntry(__instance.transform, "SE_Optimization", "优化工艺", delegate { NativeOptimizationWindow.OpenTab(0); }, new Vector2(-126f, -34f));
            SiliconEraDockAndHubBridge.InjectNativeEntry(__instance.transform, "SE_NextGenResearch", "次世代研发", delegate { NextGenResearchWindow.Open(); }, new Vector2(-34f, -34f));
        }

        private static void Postfix_DevGameInit(Menu_DevGame __instance)
        {
            if (__instance == null) return;
            CopycatUi.Inject(__instance);
            SiliconEraDockAndHubBridge.InjectNativeEntry(__instance.transform, "SE_StoryWorkshop", "剧情工坊", delegate { NativeWorldHubWindow.OpenFocused(4); }, new Vector2(-168f, -34f));
            SiliconEraDockAndHubBridge.InjectNativeEntry(__instance.transform, "SE_DevOptimization", "平台优化", delegate { NativeOptimizationWindow.OpenTab(1); }, new Vector2(-338f, -34f));
        }

        private static void Postfix_ReviewInit(Menu_Review __instance, gameScript __0)
        {
            if (__instance == null) return;
            gameScript reviewGame = __0;
            SiliconEraDockAndHubBridge.InjectNativeEntry(__instance.transform, "SE_AiPress", "AI 深度评测", delegate { NativeWorldHubWindow.OpenReviewForGame(reviewGame); }, new Vector2(-168f, -34f));
        }

        private static void Postfix_MyGamesStart(Menu_Stats_MyGames_Main __instance)
        {
            if (__instance == null) return;
            TechDragReadout.Bind(__instance);
            PlatformEntries.Bind(__instance, 0);
            SiliconEraDockAndHubBridge.InjectNativeEntry(__instance.transform, "SE_StoryChronicle", "剧情编年史", delegate { NativeWorldHubWindow.OpenStoryChronicle(); }, new Vector2(-168f, -34f));
        }

        private static void Postfix_MarketingStart(Menu_Marketing_Main __instance) { PlatformEntries.Bind(__instance, 1); }
        private static void Postfix_ExpansionHost(gameScript __0, ref bool __result)
        {
            if (!__result) __result = CrossoverEngine.NativeCandidate(__0, false);
        }
        private static void Postfix_MmoHost(gameScript __0, ref bool __result)
        {
            if (!__result) __result = CrossoverEngine.NativeCandidate(__0, true);
        }
        private static void Prefix_GameSetOnMarket(gameScript __instance, out bool __state)
        {
            __state = __instance != null && !__instance.isOnMarket && !__instance.auftragsspiel;
        }
        private static Func<gameScript, bool> _scheduledRelease = null;

        private static void Postfix_GameSetOnMarket(gameScript __instance, bool __state)
        {
            if (_scheduledRelease != null && _scheduledRelease(__instance)) return;
            if (!__instance || !__instance.isOnMarket) return;
            PublishRelease(__instance, __state);
        }

        private static void PublishRelease(gameScript __instance, bool __state)
        {
            if (__state && __instance && Commerce.CanAct(__instance.mS_))
            {
                try { CopycatEngine.OnRelease(__instance); }
                catch (Exception ex) { Log.LogWarning("Design release: " + ex.Message); }
                try { EarlyAccessEngine.OnReleased(__instance); }
                catch (Exception ex) { Log.LogWarning("Early Access release: " + ex.Message); }
                try { CommercialSnipe.OnRelease(__instance); }
                catch (Exception ex) { Log.LogWarning("Campaign release: " + ex.Message); }
            }
            try { if (__state) CrossoverEngine.OnRelease(__instance); }
            catch (Exception ex) { Log.LogWarning("Crossover release: " + ex.Message); }
            try { WorkbenchIntegration.OnReleased(__instance); }
            catch (Exception ex) { Log.LogWarning("Workbench release: " + ex.Message); }
            if (__instance != null && __instance.mS_ != null)
            {
                try { GameStoryEngine.OnGameReleased(__instance.mS_, __instance); }
                catch (Exception ex) { Log.LogWarning("GameStory OnGameReleased: " + ex.Message); }
            }

            if (__state && __instance && OpinionEngine.CanWrite(__instance.mS_)) CommunityLifecycle.OnReleased(__instance);
            try { OpinionEngine.OnReleased(__instance); }
            catch (Exception ex) { Log.LogWarning("Opinion launch: " + ex.Message); }
            try { LivingWorldAndAiEngine.OnGameReleased(__instance); }
            catch (Exception ex) { Log.LogWarning("LivingWorld OnGameReleased: " + ex.Message); }

            if (__instance != null && __instance.mS_ != null)
            {
                try { EngineAndAwardEngine.OnPlayerGameReleased(__instance.mS_, __instance); }
                catch (Exception ex) { Log.LogWarning("EngineFamiliarity OnPlayerGameReleased: " + ex.Message); }
            }
        }

        private static void Prefix_GameSellGame(gameScript __instance, out SellBlitzState __state)
        {
            __state = default(SellBlitzState);
            if (__instance == null) return;
            if (!__instance.isOnMarket || __instance.inDevelopment) return;

            float combinedMult = SalesLink.Installed ? 1f : SalesLink.Scale(1f, __instance);
            if (CfgEnableLivingWorld.Value)
            {
                var blitz = WorldState.GetActiveBlitzForGame(__instance.myID);
                if (blitz != null) combinedMult *= blitz.SalesMultiplier;
            }
            if (CfgEnableGameStory.Value)
            {
                float storyMult = GameStoryEngine.GetActiveStorySalesMultiplier(__instance.myID);
                if (Math.Abs(storyMult - 1f) > 0.001f) combinedMult *= storyMult;
            }
            if (Math.Abs(combinedMult - 1f) <= 0.001f) return;

            __state.Active = true;
            __state.OrigBonusAddons = __instance.bonusSellsAddons;

            // Vanilla SellGame computes: loc.2 = bonusSellsUpdates + bonusSellsAddons + addonQuality (clamped >= -0.5),
            // then multiplies weekly units by (1 + loc.2). Offsetting bonusSellsAddons by (mult - 1) * baseFactor
            // cleanly scales BOTH physical & digital units, revenue, stock & charts with zero double-accounting!
            float baseFactor = 1f + Mathf.Max(0f, __instance.bonusSellsUpdates + __instance.bonusSellsAddons + __instance.addonQuality);
            float delta = (combinedMult - 1f) * baseFactor;
            __instance.bonusSellsAddons = __state.OrigBonusAddons + delta;
        }

        private static Exception Finalizer_GameSellGame(gameScript __instance, SellBlitzState __state, Exception __exception)
        {
            if (__state.Active && __instance != null)
                __instance.bonusSellsAddons = __state.OrigBonusAddons;
            return __exception;
        }

        private static void Prefix_TaskGameWork(taskGame __instance, ref float f, int what)
        {
            try
            {
                EngineAndAwardEngine.OnTaskGameWorkPrefix(__instance, ref f, what);
                CopycatEngine.OnTaskWork(__instance, ref f, what);
            }
            catch (Exception ex) { Log.LogWarning("EngineWork Prefix: " + ex.Message); }
        }

        private static void Postfix_TaskGameWork(taskGame __instance, int what)
        {
            try { EngineAndAwardEngine.OnTaskGameWorkPostfix(__instance, what); }
            catch (Exception ex) { Log.LogWarning("EngineWork Postfix: " + ex.Message); }
        }

        private static void Prefix_MenuAwardsInit(out List<EngineAndAwardEngine.AwardBoostSnapshot> __state)
        {
            try { __state = EngineAndAwardEngine.OnMenuAwardsInitPrefix(); }
            catch (Exception ex)
            {
                Log.LogWarning("AwardLobby Prefix: " + ex.Message);
                __state = null;
            }
        }

        private static void Postfix_MenuAwardsInit(Menu_Awards __instance, List<EngineAndAwardEngine.AwardBoostSnapshot> __state)
        {
            try { EngineAndAwardEngine.OnMenuAwardsInitPostfix(__instance, __state); }
            catch (Exception ex) { Log.LogWarning("AwardLobby Postfix: " + ex.Message); }
        }

        private static void Postfix_Save(int i, mainScript ___mS_)
        {
            // The vanilla multiplayer and single-player files have different names.
            // Our legacy sidecar is keyed by slot, so a network save must not touch it.
            if (OpinionEngine.CanWrite(___mS_)) WorldState.SaveSlot(i);
        }

        private static void Postfix_Load(int i, mainScript ___mS_)
        {
            try
            {
                bool single = OpinionEngine.CanWrite(___mS_);
                if (single) WorldState.LoadSlot(i);
                else
                {
                    WorldState.Reset();
                    WorldState.CurrentSlot = -1;
                }
                mainScript loadedMain;
                NativeWorldHubWindow.ResetUiState();
                NativeOptimizationWindow.ResetUiState();
                NextGenResearchWindow.ResetUiState();
                FinancialDeskWindow.ResetUiState();
                ForbesRankingWindow.ResetUiState();
                loadedMain = UnityEngine.Object.FindObjectOfType<mainScript>();
                if (loadedMain != null)
                {
                    _cachedMain = loadedMain;
                    UpdateOnlineWeek(loadedMain);
                    if (single) { StudioDifficulty.Restore(loadedMain); NextGenResearch.Restore(loadedMain); }
                }
                if (single) GameStoryEngine.TryImportLegacyGameLoreJsonIfPresent(Paths.GameRootPath);
                WorldAlertHud.HideAll();
                SiliconEraDockAndHubBridge.HideAll();
                WorkbenchIntegration.HideWarning();
                TechDragReadout.Reset();
                PlatformEntries.Reset();
                IpMenuEntries.Reset();
            }
            catch (Exception ex)
            {
                if (Log != null) Log.LogWarning("Postfix_Load: " + ex.Message);
            }
        }

        private static void Postfix_PublisherListInit(Menu_Statistics_Publisher __instance)
        {
            if (__instance != null)
                WorldMenuOverlay.Bind(__instance.transform,"SE_Forbes","福布斯财富榜",ForbesRankingWindow.Open);
            if (__instance != null && CfgEnableLivingWorld.Value)
                NativeWorldHubWindow.InjectEntryButton(__instance.transform, "MGT2_Btn_WorldRivals", "行业生态与宿敌", 2, new Vector2(-58f, -8f));
        }

        private static void Postfix_ShowIpInit(Menu_Stats_ShowMyIPs __instance)
        {
            if (__instance != null && CfgEnablePatentsAndIp.Value)
                IpMenuEntries.Bind(__instance, 0);
        }

        private static void Postfix_IpHandelInit(Menu_IpHandelMain __instance)
        {
            if (__instance != null && CfgEnablePatentsAndIp.Value)
                IpMenuEntries.Bind(__instance, 1);
        }
    }
}
