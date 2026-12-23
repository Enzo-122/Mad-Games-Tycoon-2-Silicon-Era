using SiliconEra.UI;
using System;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mgt2HardwareSuite
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("mgt2.industrybusiness", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("mgt2.laptopbiz", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("mgt2.hardware.nativeui", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("mgt2.nativehub", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("mgt2.localization", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class HardwareSuitePlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "mgt2.hardwaresuite";
        public const string PluginName = "MGT2 Hardware Suite";
        public const string PluginVersion = "2.0.3";

        public static HardwareSuitePlugin Instance { get; private set; }
        private static ManualLogSource _log;

        private ConfigEntry<bool> _cfgEnabled;
        private ConfigEntry<KeyCode> _cfgHotkey;
        private ConfigEntry<bool> _cfgShowCornerBtn;

        private Harmony _harmony;
        private HardwareSuiteUI _ui;
        private float _nextFindMain;
        private bool _dynamicPatched;

        public mainScript Main { get; private set; }
        public HardwareSuiteState State { get; private set; }
        public bool WindowOpen { get; set; }
        public string StatusMessage { get; set; }

        public bool ShowCornerButton { get { return _cfgShowCornerBtn != null && _cfgShowCornerBtn.Value; } }
        public string HotkeyLabel { get { return _cfgHotkey != null ? _cfgHotkey.Value.ToString() : "F11"; } }

        public static void TogglePanel()
        {
            if (Instance == null || !Instance.IsGameReady) return;
            if (NativeHardwareSuiteWindow.IsOpen)
            {
                NativeHardwareSuiteWindow.Close();
                return;
            }
            if (Instance.WindowOpen)
            {
                Instance.WindowOpen = false;
                return;
            }
            OpenPanel();
        }

        public static void OpenPanel()
        {
            if (Instance == null || !Instance.IsGameReady) return;
            try
            {
                if (NativeHardwareSuiteWindow.TryOpen())
                {
                    Instance.WindowOpen = false;
                    return;
                }
            }
            catch (Exception ex)
            {
                NativeHardwareSuiteWindow.ResetUi();
                LogWarn("Hardware Suite window could not be opened: " + ex.Message);
            }
            // Fallback to IMGUI only if NativeThemeKit is unavailable
            Instance.WindowOpen = true;
            NativeHardwareInjector.SyncAll();
        }

        public static int CurrentYear
        {
            get
            {
                return (Instance != null && Instance.Main != null && Instance.Main.year >= 1976)
                    ? Instance.Main.year : 1976;
            }
        }

        public bool IsGameReady
        {
            get
            {
                if (_cfgEnabled == null || !_cfgEnabled.Value) return false;
                if (Main == null || Main.multiplayer || Main.guiMain_ == null) return false;
                if (Main.year < 1976 || !Main.officeLoaded) return false;
                return true;
            }
        }

        public static void LogInfo(string msg) { if (_log != null) _log.LogInfo(msg); }
        public static void LogWarn(string msg) { if (_log != null) _log.LogWarning(msg); }

        public static void Notify(string msg)
        {
            if (Instance != null) Instance.StatusMessage = msg;
            LogInfo(msg);
        }

        private void Awake()
        {
            Instance = this;
            _log = Logger;
            State = new HardwareSuiteState();
            State.EnsureInitialized();
            _ui = new HardwareSuiteUI();

            _cfgEnabled = Config.Bind("General", "Enabled", true, HardwareText.Get("启用硬件全家桶研发业务（CPU/内存/硬盘/屏幕/电池）"));
            _cfgHotkey = Config.Bind("General", "ToggleKey", KeyCode.F11, HardwareText.Get("打开/关闭硬件全家桶研发窗口的快捷键（默认 F11，避开二手市场 F10）"));
            _cfgShowCornerBtn = Config.Bind("General", "ShowCornerButton", false, HardwareText.Get("在屏幕右上侧显示旧版悬浮快捷按钮（默认关闭，改用原生菜单入口）"));

            SceneManager.sceneLoaded += OnSceneLoaded;
            _harmony = new Harmony(PluginGuid);
            CoreHooks.Apply(_harmony);
            NativeHardwareInjector.ApplyHooks(_harmony);

            LogInfo(PluginName + " v" + PluginVersion + " initialized.");
        }

        private void Start()
        {
            ApplyDynamicPatchesOnce();
        }

        private void ApplyDynamicPatchesOnce()
        {
            if (_dynamicPatched) return;
            _dynamicPatched = true;
            LaptopBridge.ApplyDynamicHarmonyPatches(_harmony);
            try { GpuRestock.Apply(_harmony); }
            catch (Exception ex) { LogWarn("GPU auto-restock hook could not be installed: " + ex.GetBaseException().Message); }
            NativeUiIntegration.ApplyDynamicHooks(_harmony);
        }

        private void Update()
        {
            if (Main == null && Time.unscaledTime >= _nextFindMain)
            {
                _nextFindMain = Time.unscaledTime + 1.0f;
                var go = GameObject.Find("Main");
                if (go != null)
                {
                    var candidate = go.GetComponent<mainScript>();
                    if (candidate != null && candidate.officeLoaded) Main = candidate;
                }
            }

            if (IsGameReady && Input.GetKeyDown(_cfgHotkey.Value))
            {
                VanillaSkinKit.Click();
                TogglePanel();
            }

            NativeUiIntegration.TickEngineeringEntry();
            if (!IsGameReady)
            {
                WindowOpen = false;
                NativeHardwareSuiteWindow.Close();
                return;
            }
            if (WindowOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                MarkEscape();
                WindowOpen = false;
            }
            NativeHardwareSuiteWindow.Tick();
        }

        private void OnGUI()
        {
            if (!IsGameReady || _ui == null) return;
            if (!WindowOpen && !ShowCornerButton) return;
            if (NativeHardwareSuiteWindow.IsOpen) return;
            _ui.Draw(this);
        }


        internal static Type FindType(string fullName)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName, false);
                if (type != null) return type;
            }
            return null;
        }

        private static MethodInfo _markEscape;

        internal static void MarkEscape()
        {
            if (_markEscape == null)
            {
                var guard = FindType("Mgt2SiliconEraWorld.EscapeKeyGuard");
                if (guard != null)
                    _markEscape = guard.GetMethod("MarkModConsumedEscape", BindingFlags.Public | BindingFlags.Static);
            }
            if (_markEscape != null) _markEscape.Invoke(null, null);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            ClearSession();
            Main = null;
            _nextFindMain = 0f;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            ClearSession();
            if (_harmony != null) _harmony.UnpatchSelf();
            Instance = null;
        }

        private void ClearSession()
        {
            State = new HardwareSuiteState();
            State.EnsureInitialized();
            WindowOpen = false;
            StatusMessage = "";
            _ui = new HardwareSuiteUI();
            NativeHardwareSuiteWindow.ResetUi();
            NativeUiIntegration.ClearDraftLinks();
            NativeUiIntegration.ResetEngineeringEntry();
            NativeHardwareInjector.ClearSession();
        }

        public void ResetState(mainScript main)
        {
            ClearSession();
            Main = main;
            if (IsGameReady) NativeHardwareInjector.ResetCustomSlotsOnNewGame();
        }

        public void OnWeeklyTick(mainScript main)
        {
            Main = main;
            if (!IsGameReady) return;
            try
            {
                HardwareBusiness.TickWeekly(Main, State);
                NativeHardwareInjector.SyncAll();
            }
            catch (Exception ex)
            {
                LogWarn("TickWeekly error: " + ex);
            }
        }

        // Bind the serializer shipped with the game at runtime. The legacy C# 5
        // compiler otherwise unifies its netstandard 2.0 reference with Unity's 2.1 facade.
        private static readonly Type JsonType = Type.GetType("Newtonsoft.Json.JsonConvert, Newtonsoft.Json", true);
        private static readonly MethodInfo SerializeJson = JsonType.GetMethod("SerializeObject", new[] { typeof(object) });
        private static readonly MethodInfo DeserializeJson = JsonType.GetMethod("DeserializeObject", new[] { typeof(string), typeof(Type) });

        private static string SerializeState(HardwareSuiteState state)
        {
            return (string)SerializeJson.Invoke(null, new object[] { state });
        }

        private static HardwareSuiteState DeserializeState(string json)
        {
            return (HardwareSuiteState)DeserializeJson.Invoke(null, new object[] { json, typeof(HardwareSuiteState) });
        }

        private const string StateKey = "SiliconEra.HardwareSuite";

        internal void WriteSave(mainScript main, ES3Writer writer)
        {
            Main = main;
            if (main == null || main.multiplayer || main.mpLobbyOpen || State == null) return;
            string json;
            try { json = SerializeState(State); }
            catch (Exception ex)
            {
                LogWarn("Hardware Suite save data could not be serialized: " + ex.Message);
                return;
            }
            writer.Write<string>(StateKey, json);
        }

        internal static string RecoveryPath(int slot)
        {
            return Path.Combine(Paths.ConfigPath, "HardwareSuite_Saves", "slot_" + slot + ".json");
        }

        internal void SaveRecovery(mainScript main, int slot)
        {
            if (!main || main.multiplayer || main.mpLobbyOpen || slot < 0 || State == null) return;
            try { SiliconEra.UI.AtomicFile.WriteText(RecoveryPath(slot), SerializeState(State)); }
            catch(Exception ex) { LogWarn("Hardware recovery save: " + ex.Message); }
        }

        private static HardwareSuiteState ReadHardware(string json)
        {
            if (string.IsNullOrEmpty(json) || json.IndexOf("\"categories\"", StringComparison.Ordinal) < 0)
                throw new InvalidDataException("Missing hardware categories");
            var state = DeserializeState(json);
            if (state == null || state.categories == null) throw new InvalidDataException("Missing hardware data");
            state.EnsureInitialized();
            return state;
        }

        internal void ReadSave(mainScript main, ES3Reader reader, string path)
        {
            ClearSession();
            Main = main;
            if (!main || main.multiplayer || main.mpLobbyOpen) return;
            HardwareSuiteState embedded = null;
            try
            {
                string json = reader.Read<string>(StateKey, null);
                if (json != null) embedded = ReadHardware(json);
            }
            catch (Exception ex) { LogWarn("Embedded hardware data: " + ex.Message); }
            // The copy in ES3 travels with a shared save. Never replace good embedded data with another generation.
            if (embedded != null) State = embedded;
            try
            {
                int slot;
                string name = Path.GetFileName(path);
                if (string.IsNullOrEmpty(name) || name.Length<=12 || !name.StartsWith("savegame",StringComparison.OrdinalIgnoreCase)
                    || !name.EndsWith(".sav",StringComparison.OrdinalIgnoreCase) || !int.TryParse(name.Substring(8,name.Length-12),out slot)) return;
                HardwareSuiteState fallback = LoadRecovery(slot);
                if (embedded==null && fallback!=null && NativeHardwareInjector.MatchesLegacySave(main,fallback)) State=fallback;
            }
            catch(Exception ex) { LogWarn("Hardware recovery: "+ex.Message); }
        }

        internal static HardwareSuiteState LoadRecovery(int slot)
        {
            HardwareSuiteState candidate=null;
            bool ok=SiliconEra.UI.AtomicFile.TryRead(RecoveryPath(slot),delegate(Stream input) {
                candidate=ReadHardware(SiliconEra.UI.AtomicFile.ReadText(input));
            },delegate(string msg){ LogWarn("Hardware: "+msg); });
            return ok ? candidate : null;
        }

    }

    internal static class CoreHooks
    {
        internal static void Apply(Harmony harmony)
        {
            Patch(harmony, typeof(mainScript), "WochenUpdates");
            Patch(harmony, typeof(mainScript), "InitNewGame");
            var saveMethod = AccessTools.Method(typeof(savegameScript), "Save", new[] { typeof(int) });
            if (saveMethod != null) harmony.Patch(saveMethod, postfix: new HarmonyMethod(typeof(CoreHooks), "Postfix_Save"));
            Patch(harmony, typeof(savegameScript), "SaveHardware");
            Patch(harmony, typeof(savegameScript), "LoadHardware");
        }

        private static void Patch(Harmony harmony, Type type, string name)
        {
            var target = AccessTools.Method(type, name);
            var postfix = AccessTools.Method(typeof(CoreHooks), "Postfix_" + name);
            if (target != null && postfix != null)
                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
            else
                HardwareSuitePlugin.LogWarn("Hardware Suite could not find " + type.Name + "." + name);
        }
        private static void Postfix_WochenUpdates(mainScript __instance)
        {
            if (HardwareSuitePlugin.Instance != null)
                HardwareSuitePlugin.Instance.OnWeeklyTick(__instance);
        }

        private static void Postfix_InitNewGame(mainScript __instance)
        {
            if (HardwareSuitePlugin.Instance != null)
                HardwareSuitePlugin.Instance.ResetState(__instance);
        }

        private static void Postfix_Save(mainScript ___mS_, int __0)
        {
            if (HardwareSuitePlugin.Instance != null) HardwareSuitePlugin.Instance.SaveRecovery(___mS_, __0);
        }

        private static void Postfix_SaveHardware(mainScript ___mS_, ES3Writer __0)
        {
            if (HardwareSuitePlugin.Instance != null)
                HardwareSuitePlugin.Instance.WriteSave(___mS_, __0);
        }

        private static void Postfix_LoadHardware(mainScript ___mS_, ES3Reader __0, string __1)
        {
            if (HardwareSuitePlugin.Instance != null)
                HardwareSuitePlugin.Instance.ReadSave(___mS_, __0, __1);
        }
    }
}
