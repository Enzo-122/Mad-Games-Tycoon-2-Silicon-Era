using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mgt2Localization
{
    [BepInPlugin("mgt2.localization", "MGT2 Silicon Era Localization", "2.0.0")]
    public sealed class LocalizationPlugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<string> CfgLanguage;
        internal static ConfigEntry<bool> CfgSyncBaseGame;

        private Harmony _harmony;
        private float _nextPoll;

        private void Awake()
        {
            Log = Logger;
            CfgLanguage = Config.Bind("General", "Language", "auto",
                "Mod display language: auto, zh-CN, zh-TW, en, fr, de, ru, es, pt, it, ja, ko");
            CfgSyncBaseGame = Config.Bind("General", "SyncBaseGameLanguage", true,
                "When picking a language in-game, also switch Mad Games Tycoon 2 base game language.");

            LocalizationEngine.Initialize(Info.Location, CfgLanguage.Value, CfgSyncBaseGame.Value);

            _harmony = new Harmony("mgt2.localization");
            LocalizationHooks.Apply(_harmony);

            CfgLanguage.SettingChanged += OnConfigLanguageChanged;
            CfgSyncBaseGame.SettingChanged += OnSyncConfigChanged;
            LocalizationEngine.OnLanguageChanged += NativeLanguageWindow.RefreshContent;
            SceneManager.sceneLoaded += OnSceneLoaded;

            Log.LogInfo("MGT2 Localization 2.0.0 loaded (11 languages ready; Ctrl+Shift+L or Options button to switch).");
        }

        private void OnConfigLanguageChanged(object sender, EventArgs args)
        {
            if (LocalizationEngine.NormalizeCode(CfgLanguage.Value) == LocalizationEngine.ConfiguredLang) return;
            LocalizationEngine.SetLanguage(CfgLanguage.Value, false);
        }

        private void OnSyncConfigChanged(object sender, EventArgs args)
        {
            LocalizationEngine.SyncBaseGameLanguage = CfgSyncBaseGame.Value;
            NativeLanguageWindow.RefreshContent();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _nextPoll = 0f;
            if (mode == LoadSceneMode.Single) NativeLanguageWindow.ResetForScene();
            LocalizationEngine.ResetForScene();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            LocalizationEngine.OnLanguageChanged -= NativeLanguageWindow.RefreshContent;
            if (CfgLanguage != null) CfgLanguage.SettingChanged -= OnConfigLanguageChanged;
            if (CfgSyncBaseGame != null) CfgSyncBaseGame.SettingChanged -= OnSyncConfigChanged;
            if (_harmony != null) _harmony.UnpatchSelf();
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextPoll)
            {
                _nextPoll = Time.unscaledTime + 0.5f;
                LocalizationEngine.PollVanillaLanguage();
            }

            NativeLanguageWindow.Tick();

            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            bool shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (ctrl && shift && Input.GetKeyDown(KeyCode.L))
            {
                NativeLanguageWindow.Toggle();
            }
            else if (NativeLanguageWindow.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                NativeLanguageWindow.MarkEscape();
                NativeLanguageWindow.Close();
            }
        }
    }
}
