using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // v1.1.2 Fix: Resolves the ESC key hijack in MenuPresentation.dll!
    // Root cause: MenuPresentation.ShortcutDown(KeyCode.Escape) unconditionally set
    //   MenuPresentation.modOwnsEscape = true even when ZERO mod windows were open,
    //   causing MenuPresentation.NativeKeyUp(KeyCode.Escape) (transpiled into GUI_Main.Update)
    //   to swallow ESC and prevent players from opening the vanilla Pause / Main Menu!
    //
    // Fix:
    //  1. Postfix on MenuPresentation.ShortcutDown(KeyCode): if key == Escape and NO mod window
    //     is actually open (and none just closed on this frame), immediately clear modOwnsEscape = false
    //     so vanilla GUI_Main.Update receives ESC normally and opens the Pause / Main Menu!
    //  2. Expose MarkModConsumedEscape() so when ANY of our native UGUI windows closes on ESC,
    //     that single ESC release is consumed cleanly without simultaneously popping the Pause Menu.
    internal static class EscapeKeyGuard
    {
        private static FieldInfo _fiModOwnsEscape;
        private static FieldInfo _fiBlockedFrame;
        private static MethodInfo _miEditingText;
        private static int _modClosedEscapeFrame = -1;
        private static int _lastUguiOpenFrame = -1;
        private static bool _installed;

        private sealed class ModWindowProbe
        {
            public Type Type;
            public PropertyInfo StaticBoolProp;
            public FieldInfo[] InstanceBoolFields;
            public PropertyInfo InstanceBoolProp;
            public FieldInfo InstanceGoField;
            public FieldInfo StaticFloatTimerField;
            public UnityEngine.Object CachedInstance;
        }

        private static readonly List<ModWindowProbe> _probes = new List<ModWindowProbe>();
        private static bool _probesBuilt;

        internal static bool IsInstalled { get { return _installed; } }

        internal static void Install(Harmony harmony)
        {
            if (_installed || harmony == null) return;
            try
            {
                Type mpType = FindType("MenuPresentation");
                if (mpType == null) return;

                const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                _fiModOwnsEscape = mpType.GetField("modOwnsEscape", sbf);
                _fiBlockedFrame = mpType.GetField("blockedNativeEscapeFrame", sbf);
                _miEditingText = mpType.GetMethod("EditingText", sbf);

                MethodInfo shortcutDown = mpType.GetMethod("ShortcutDown", sbf, null, new[] { typeof(KeyCode) }, null);
                if (shortcutDown != null && _fiModOwnsEscape != null)
                {
                    MethodInfo post = typeof(EscapeKeyGuard).GetMethod("Postfix_ShortcutDown", sbf);
                    harmony.Patch(shortcutDown, postfix: new HarmonyMethod(post));
                    _installed = true;
                    if (SiliconEraWorldPlugin.Log != null)
                        SiliconEraWorldPlugin.Log.LogInfo("EscapeKeyGuard v1.1.2 active: fixed MenuPresentation ESC hijack so vanilla Pause/Main Menu always works when no mod window is open.");
                }
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("EscapeKeyGuard install skipped: " + ex.Message);
            }
        }

        // Public so sibling plugins (MGT2_SiliconEraOps, MGT2_Localization, etc.) can invoke via reflection
        public static void MarkModConsumedEscape()
        {
            _modClosedEscapeFrame = Time.frameCount;
            if (_fiModOwnsEscape != null)
            {
                try { _fiModOwnsEscape.SetValue(null, true); } catch { }
            }
        }

        internal static void OnSceneLoaded()
        {
            _modClosedEscapeFrame = -1;
            _lastUguiOpenFrame = -1;
            for (int i = 0; i < _probes.Count; i++)
                _probes[i].CachedInstance = null;
        }

        // Lightweight O(1) per-frame tracker (reads only static bool properties, ZERO FindObjectOfType):
        // ensures if NativeLanguageWindow or HardwareNativeUI closes on ESC earlier in the same frame
        // before MenuPresentation.ShortcutDown(Escape) runs, vanilla Pause Menu won't pop up simultaneously!
        internal static void TrackUguiState()
        {
            if (CopycatUi.IsOpen || ForbesRankingWindow.IsOpen || FinancialDeskWindow.IsOpen || NextGenResearchWindow.IsOpen || NativeWorldHubWindow.IsOpen || NativeOptimizationWindow.IsOpen || SiliconEraDockAndHubBridge.IsQuickMenuOpen)
            {
                _lastUguiOpenFrame = Time.frameCount;
                return;
            }
            if (!_probesBuilt) BuildProbes();
            for (int i = 0; i < _probes.Count; i++)
            {
                var p = _probes[i];
                if (p.StaticBoolProp == null) continue;
                try
                {
                    if ((bool)p.StaticBoolProp.GetValue(null, null))
                    {
                        _lastUguiOpenFrame = Time.frameCount;
                        return;
                    }
                }
                catch { }
            }
        }
        internal static bool GetModOwnsEscapeFlag()
        {
            if (_fiModOwnsEscape == null) return false;
            try { return (bool)_fiModOwnsEscape.GetValue(null); } catch { return false; }
        }

        private static void Postfix_ShortcutDown(KeyCode key)
        {
            if (key != KeyCode.Escape || _fiModOwnsEscape == null) return;
            try
            {
                bool owns = (bool)_fiModOwnsEscape.GetValue(null);
                if (!owns) return;

                // Keep modOwnsEscape = true ONLY if a mod window just closed on this exact frame (or was open
                // at the end of the previous frame and just closed on ESC), OR an IMGUI text box is focused,
                // OR any mod window is currently open!
                if (_modClosedEscapeFrame == Time.frameCount) return;
                if (_lastUguiOpenFrame >= Time.frameCount - 1) return;
                if (IsEditingTextSafe()) return;
                if (IsAnyModWindowOpen()) return;

                // No mod window is open -> release ESC back to vanilla GUI_Main so Pause / Main Menu opens!
                _fiModOwnsEscape.SetValue(null, false);
                if (_fiBlockedFrame != null)
                    _fiBlockedFrame.SetValue(null, -1);
            }
            catch { }
        }

        private static bool IsEditingTextSafe()
        {
            if (_miEditingText == null) return false;
            try { return (bool)_miEditingText.Invoke(null, null); } catch { return false; }
        }

        internal static bool IsAnyModWindowOpen()
        {
            if (CopycatUi.IsOpen || ForbesRankingWindow.IsOpen || FinancialDeskWindow.IsOpen || NextGenResearchWindow.IsOpen || NativeWorldHubWindow.IsOpen) return true;
            if (NativeOptimizationWindow.IsOpen) return true;
            if (SiliconEraDockAndHubBridge.IsQuickMenuOpen) return true;

            if (!_probesBuilt) BuildProbes();

            for (int i = 0; i < _probes.Count; i++)
            {
                var p = _probes[i];
                try
                {
                    if (p.StaticBoolProp != null && (bool)p.StaticBoolProp.GetValue(null, null))
                        return true;
                    if (p.StaticFloatTimerField != null)
                    {
                        float until = (float)p.StaticFloatTimerField.GetValue(null);
                        if (until > Time.realtimeSinceStartup) return true;
                    }

                    if (p.InstanceBoolProp != null || p.InstanceBoolFields != null || p.InstanceGoField != null)
                    {
                        if (p.CachedInstance == null)
                            p.CachedInstance = UnityEngine.Object.FindObjectOfType(p.Type);
                        if (p.CachedInstance == null) continue;

                        if (p.InstanceBoolProp != null && (bool)p.InstanceBoolProp.GetValue(p.CachedInstance, null))
                            return true;
                        if (p.InstanceBoolFields != null)
                        {
                            for (int f = 0; f < p.InstanceBoolFields.Length; f++)
                            {
                                if ((bool)p.InstanceBoolFields[f].GetValue(p.CachedInstance))
                                    return true;
                            }
                        }
                        if (p.InstanceGoField != null)
                        {
                            var go = p.InstanceGoField.GetValue(p.CachedInstance) as GameObject;
                            if (go != null && go.activeSelf) return true;
                        }
                    }
                }
                catch { }
            }
            return false;
        }

        private static void BuildProbes()
        {
            _probesBuilt = true;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags ibf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            // Our native UGUI windows
            AddStaticPropProbe("Mgt2HardwareSuite.NativeHardwareSuiteWindow", "IsOpen", sbf);
            AddInstancePropProbe("Mgt2HardwareSuite.HardwareSuitePlugin", "WindowOpen", ibf);
            AddStaticPropProbe("Mgt2SiliconEraOps.NativePlatformAndStreamWindow", "IsOpen", sbf);
            AddStaticPropProbe("Mgt2SiliconEraOps.NativeOpsHubWindow", "IsOpen", sbf);
            AddStaticPropProbe("Mgt2Localization.NativeLanguageWindow", "IsOpen", sbf);
            AddStaticPropProbe("Mgt2HardwareNativeUI.HardwareNativeUiPlugin", "AnyModalOpen", sbf);
            AddStaticPropProbe("MGT2NativeHub.HubPanel", "IsOpen", sbf);

            // Legacy IMGUI & UGUI mod windows
            AddInstancePropProbe("ConfigurationManager.ConfigurationManager", "DisplayingWindow", ibf);
            AddInstanceFieldsProbe("MiyoStockMarket.StockMarketUI", new[] { "IsVisible", "showTradingWindow", "showEquityWindow", "showEventWindow", "showTradeConfirm" }, ibf);
            AddInstanceFieldsProbe("MiyoStockMarket.PlayerFinancialUI", new[] { "showBankWindow", "showIPOWindow" }, ibf);
            AddInstanceFieldsProbe("Mgt2Industry.IndustryPlugin", new[] { "Open" }, ibf);
            AddInstanceFieldsProbe("LaptopBiz.LaptopPlugin", new[] { "UiOpen" }, ibf);
            AddInstanceFieldsProbe("MGT2ChartEnhance.ChartPlugin", new[] { "_open" }, ibf);
            AddInstanceFieldsProbe("MGT2ModManager.ModManagerPlugin", new[] { "_open" }, ibf);
            AddInstanceFieldsProbe("MGT2SaveBrowser.SaveBrowserPlugin", new[] { "_open" }, ibf);
            AddInstanceFieldsProbe("MGT2Subscription.SubscriptionPlugin", new[] { "_open", "_dayOnePanel" }, ibf);
            AddInstanceGoProbe("MiyoMods.MiyoMenu", "_menuCanvasObj", ibf);

            // ToolkitPlugin timed popup
            Type tk = FindType("Mgt2Toolkit.ToolkitPlugin");
            if (tk != null)
            {
                var fi = tk.GetField("_hideAt", sbf);
                if (fi != null) _probes.Add(new ModWindowProbe { Type = tk, StaticFloatTimerField = fi });
            }
        }

        private static void AddStaticPropProbe(string typeName, string propName, BindingFlags bf)
        {
            Type t = FindType(typeName);
            if (t == null) return;
            var p = t.GetProperty(propName, bf);
            if (p != null) _probes.Add(new ModWindowProbe { Type = t, StaticBoolProp = p });
        }

        private static void AddInstancePropProbe(string typeName, string propName, BindingFlags bf)
        {
            Type t = FindType(typeName);
            if (t == null) return;
            var p = t.GetProperty(propName, bf);
            if (p != null) _probes.Add(new ModWindowProbe { Type = t, InstanceBoolProp = p });
        }

        private static void AddInstanceFieldsProbe(string typeName, string[] fieldNames, BindingFlags bf)
        {
            Type t = FindType(typeName);
            if (t == null) return;
            var found = new List<FieldInfo>();
            for (int i = 0; i < fieldNames.Length; i++)
            {
                var fi = t.GetField(fieldNames[i], bf);
                if (fi != null && fi.FieldType == typeof(bool)) found.Add(fi);
            }
            if (found.Count > 0) _probes.Add(new ModWindowProbe { Type = t, InstanceBoolFields = found.ToArray() });
        }

        private static void AddInstanceGoProbe(string typeName, string fieldName, BindingFlags bf)
        {
            Type t = FindType(typeName);
            if (t == null) return;
            var fi = t.GetField(fieldName, bf);
            if (fi != null && fi.FieldType == typeof(GameObject))
                _probes.Add(new ModWindowProbe { Type = t, InstanceGoField = fi });
        }

        internal static Type FindType(string fullName)
        {
            var asms = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < asms.Length; i++)
            {
                try
                {
                    var t = asms[i].GetType(fullName, false);
                    if (t != null) return t;
                }
                catch { }
            }
            return null;
        }
    }
}
