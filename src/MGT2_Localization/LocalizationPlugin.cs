using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace Mgt2Localization
{
    [BepInPlugin("mgt2.localization", "MGT2 Silicon Era Localization", "1.0.0")]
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

            CfgLanguage.SettingChanged += delegate
            {
                LocalizationEngine.SetLanguage(CfgLanguage.Value, false);
                NativeLanguageWindow.RefreshContent();
            };

            Log.LogInfo("MGT2 Localization 1.0.0 loaded (11 languages ready; Ctrl+Shift+L or Options button to switch).");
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
                NativeLanguageWindow.Close();
            }
        }
    }
}
