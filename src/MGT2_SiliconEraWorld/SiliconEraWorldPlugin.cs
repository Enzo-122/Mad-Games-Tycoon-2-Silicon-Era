using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // Mad Games Tycoon 2 - Silicon Era v1.1.0 Living World & Strategic Empire Expansion
    // Provided by NexusMods: zjjans | GitHub: Enzo-122, hhx79
    //
    // Features (Ctrl + Shift + W):
    //  1. Game Patent Office (Open Licensing royalties vs Exclusive Quality Moats & Patent Enforcement)
    //  2. IP Licensing & Cross-Studio Crossovers (Relationship-gated rival crossovers, Anime/Film, Hardware Co-Brand)
    //  3. Choice-Driven Dynamic Industry Random Events (8 executive dilemma archetypes, 3 choices each)
    //  4. Living Rival Studios (5 distinct archetypes, agendas, relations & autonomous reactions)
    //  5. Live Player Community & Press Reviews (rich offline engine + optional async OpenAI/Ollama BYOK LLM!)
    [BepInPlugin("mgt2.siliconeraworld", "MGT2 Silicon Era Living World & Patents", "1.1.0")]
    public sealed class SiliconEraWorldPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> CfgEnablePatentsAndIp;
        internal static ConfigEntry<bool> CfgEnableRandomEvents;
        internal static ConfigEntry<bool> CfgEnableLivingWorld;

        // Optional BYOK OpenAI-compatible / Local Ollama LLM settings (OFF by default -> zero latency offline engine)
        internal static ConfigEntry<bool> CfgLlmEnabled;
        internal static ConfigEntry<string> CfgLlmEndpoint;
        internal static ConfigEntry<string> CfgLlmModel;
        internal static ConfigEntry<string> CfgLlmApiKey;

        private Harmony _harmony;
        private static mainScript _cachedMain;
        private static float _nextMainLookup;
        private static readonly HashSet<int> _patentBoostApplied = new HashSet<int>();

        private void Awake()
        {
            Log = Logger;
            _harmony = new Harmony("mgt2.siliconeraworld");

            CfgEnablePatentsAndIp = Config.Bind("Gameplay", "EnablePatentsAndIpCrossovers", true,
                "Enables the Game Patent Office (licensing royalties / exclusive moats / disputes) and IP Licensing & Cross-Studio Crossovers (Ctrl+Shift+W).");
            CfgEnableRandomEvents = Config.Bind("Gameplay", "EnableDynamicIndustryEvents", true,
                "Enables choice-driven industry random events every 9-15 weeks.");
            CfgEnableLivingWorld = Config.Bind("LivingWorld", "EnableRivalAgendasAndCommunity", true,
                "Enables living rival studio personalities, agendas, launch reactions, rival headlines, and live player community threads.");

            CfgLlmEnabled = Config.Bind("OptionalLLM", "EnableLiveLlmReviews", false,
                "Optional: Enable live AI-generated press & community reactions via an OpenAI-compatible or local Ollama endpoint (runs asynchronously, never blocks FPS).");
            CfgLlmEndpoint = Config.Bind("OptionalLLM", "ApiEndpoint", "http://localhost:11434/v1/chat/completions",
                "OpenAI-compatible chat completions URL (e.g. local Ollama http://localhost:11434/v1/chat/completions or https://api.openai.com/v1/chat/completions).");
            CfgLlmModel = Config.Bind("OptionalLLM", "ModelName", "llama3.2",
                "Model identifier for your LLM endpoint (e.g. llama3.2, qwen2.5, gpt-4o-mini).");
            CfgLlmApiKey = Config.Bind("OptionalLLM", "ApiKey", "",
                "Optional Bearer API key (leave empty for local Ollama).");
        }

        private void Start()
        {
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.NonPublic;
            int patched = 0;

            patched += PatchPost(typeof(mainScript).GetMethod("WochenUpdates", bf), "Postfix_WochenUpdates", sbf);
            patched += PatchPost(typeof(mainScript).GetMethod("InitNewGame", bf), "Postfix_InitNewGame", sbf);
            patched += PatchPost(typeof(gameScript).GetMethod("SetOnMarket", bf), "Postfix_GameSetOnMarket", sbf);
            patched += PatchPre(typeof(gameScript).GetMethod("CalcReview", bf), "Prefix_GameCalcReview", sbf);
            patched += PatchPost(typeof(savegameScript).GetMethod("Save", bf, null, new[] { typeof(int) }, null), "Postfix_Save", sbf);
            patched += PatchPost(typeof(savegameScript).GetMethod("Load", bf, null, new[] { typeof(int) }, null), "Postfix_Load", sbf);

            // Event-driven native button injection into vanilla Publisher & IP menus (zero per-frame scans!)
            patched += PatchPost(typeof(Menu_Statistics_Publisher).GetMethod("Init", bf), "Postfix_PublisherListInit", sbf);
            patched += PatchPost(typeof(Menu_Stats_ShowMyIPs).GetMethod("Init", bf), "Postfix_ShowIpInit", sbf);
            patched += PatchPost(typeof(Menu_IpHandelMain).GetMethod("Init", bf), "Postfix_IpHandelInit", sbf);

            Log.LogInfo("MGT2 Silicon Era Living World 1.1.0 active (patched " + patched
                + " hooks; Hotkey: Ctrl+Shift+W = Living World / Patents / IP Crossovers / Events; Optional LLM=" + CfgLlmEnabled.Value + ").");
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

            bool ctrlShift = (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                          && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            if (ctrlShift && Input.GetKeyDown(KeyCode.W))
            {
                NativeWorldHubWindow.ToggleTab(0);
            }
            else if (NativeWorldHubWindow.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                NativeWorldHubWindow.Close();
            }

            if (NativeWorldHubWindow.IsOpen)
                NativeWorldHubWindow.TickWhileOpen();
        }

        private static void Postfix_WochenUpdates(mainScript __instance)
        {
            _cachedMain = __instance;
            if (CfgEnablePatentsAndIp.Value)
            {
                try { PatentAndIpEngine.TickWeekly(__instance); }
                catch (Exception ex) { Log.LogWarning("PatentAndIp TickWeekly: " + ex.Message); }
            }
            if (CfgEnableRandomEvents.Value)
            {
                try { IndustryEventsEngine.TickWeekly(__instance); }
                catch (Exception ex) { Log.LogWarning("IndustryEvents TickWeekly: " + ex.Message); }
            }
            if (CfgEnableLivingWorld.Value)
            {
                try { LivingWorldAndAiEngine.TickWeekly(__instance); }
                catch (Exception ex) { Log.LogWarning("LivingWorld TickWeekly: " + ex.Message); }
            }
        }

        private static void Postfix_InitNewGame(mainScript __instance)
        {
            _cachedMain = __instance;
            _patentBoostApplied.Clear();
            WorldState.Reset();
            NativeWorldHubWindow.Close();
        }

        private static void Prefix_GameCalcReview(gameScript __instance, bool entwicklungsbericht)
        {
            if (entwicklungsbericht || __instance == null || __instance.mS_ == null) return;
            if (!CfgEnablePatentsAndIp.Value) return;
            if (__instance.developerID != __instance.mS_.myID || __instance.typ_contractGame) return;
            if (_patentBoostApplied.Contains(__instance.myID)) return;

            float bonus = PatentAndIpEngine.GetExclusiveQualityBonus(__instance.mS_.year);
            if (bonus <= 0.001f) return;

            _patentBoostApplied.Add(__instance.myID);
            float mult = 1f + bonus;
            __instance.points_gameplay *= mult;
            __instance.points_grafik *= mult;
            __instance.points_technik *= mult;
        }

        private static void Postfix_GameSetOnMarket(gameScript __instance)
        {
            try { LivingWorldAndAiEngine.OnGameReleased(__instance); }
            catch (Exception ex) { Log.LogWarning("LivingWorld OnGameReleased: " + ex.Message); }
        }

        private static void Postfix_Save(int i)
        {
            WorldState.SaveSlot(i);
        }

        private static void Postfix_Load(int i)
        {
            _patentBoostApplied.Clear();
            WorldState.LoadSlot(i);
            NativeWorldHubWindow.Close();
        }

        private static void Postfix_PublisherListInit(Menu_Statistics_Publisher __instance)
        {
            if (__instance != null && CfgEnableLivingWorld.Value)
                NativeWorldHubWindow.InjectEntryButton(__instance.transform, "MGT2_Btn_WorldRivals", "行业生态与宿敌", 2, new Vector2(-180f, -14f));
        }

        private static void Postfix_ShowIpInit(Menu_Stats_ShowMyIPs __instance)
        {
            if (__instance != null && CfgEnablePatentsAndIp.Value)
                NativeWorldHubWindow.InjectEntryButton(__instance.transform, "MGT2_Btn_WorldPatents", "专利与 IP 联动", 1, new Vector2(-180f, -14f));
        }

        private static void Postfix_IpHandelInit(Menu_IpHandelMain __instance)
        {
            if (__instance != null && CfgEnablePatentsAndIp.Value)
                NativeWorldHubWindow.InjectEntryButton(__instance.transform, "MGT2_Btn_WorldPatentsTrade", "专利与 IP 联动", 1, new Vector2(-180f, -14f));
        }
    }
}
