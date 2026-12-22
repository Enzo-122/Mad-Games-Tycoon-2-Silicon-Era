using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2Localization
{
    internal static class LocalizationHooks
    {
        internal static void Apply(Harmony harmony)
        {
            // Hook native UGUI and TMP setters, and also refresh scene labels when
            // a serialized or pooled component is enabled.
            PatchSafe(harmony, typeof(Text).GetProperty("text").GetSetMethod(), "Prefix_UiTextSet");
            PatchSafe(harmony, typeof(TMP_Text).GetProperty("text").GetSetMethod(), "Prefix_TmpTextSet");
            PatchSafe(harmony, typeof(TMP_Text).GetMethod("SetText", new[] { typeof(string), typeof(bool) }), "Prefix_TmpSetText");
            PatchSafe(harmony, typeof(TMP_Text).GetMethod("SetText", new[]
            {
                typeof(string), typeof(float), typeof(float), typeof(float), typeof(float),
                typeof(float), typeof(float), typeof(float), typeof(float)
            }), "Postfix_TmpFormattedText", true);
            PatchSafe(harmony, typeof(TMP_Text).GetMethod("SetText", new[]
            {
                typeof(StringBuilder), typeof(int), typeof(int)
            }), "Postfix_TmpBuilderText", true);
            PatchSafe(harmony, typeof(TMP_Text).GetMethod("SetCharArray", new[]
            {
                typeof(char[]), typeof(int), typeof(int)
            }), "Postfix_TmpCharArray", true);
            PatchSafe(harmony, typeof(Text).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic),
                "Postfix_TextEnabled", true);
            PatchSafe(harmony, typeof(TextMeshProUGUI).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic),
                "Postfix_TextEnabled", true);
            PatchSafe(harmony, typeof(TextMeshPro).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic),
                "Postfix_TextEnabled", true);

            // Keep GUIContent sources untouched. Cached labels are translated at draw
            // time so the same GUIContent can follow later language changes.
            // Direct string & GUIContent overloads of GUI & GUILayout
            PatchSafe(harmony, typeof(GUI).GetMethod("Label", new[] { typeof(Rect), typeof(string) }), "Prefix_StrArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Label", new[] { typeof(Rect), typeof(string), typeof(GUIStyle) }), "Prefix_StrArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Label", new[] { typeof(Rect), typeof(GUIContent) }), "Prefix_ContentArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Label", new[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) }), "Prefix_ContentArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Button", new[] { typeof(Rect), typeof(string) }), "Prefix_StrArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Button", new[] { typeof(Rect), typeof(string), typeof(GUIStyle) }), "Prefix_StrArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Button", new[] { typeof(Rect), typeof(GUIContent) }), "Prefix_ContentArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Button", new[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) }), "Prefix_ContentArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Box", new[] { typeof(Rect), typeof(string) }), "Prefix_StrArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Box", new[] { typeof(Rect), typeof(string), typeof(GUIStyle) }), "Prefix_StrArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Box", new[] { typeof(Rect), typeof(GUIContent) }), "Prefix_ContentArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Box", new[] { typeof(Rect), typeof(GUIContent), typeof(GUIStyle) }), "Prefix_ContentArg1");
            PatchSafe(harmony, typeof(GUI).GetMethod("Toggle", new[] { typeof(Rect), typeof(bool), typeof(string) }), "Prefix_StrArg2");
            PatchSafe(harmony, typeof(GUI).GetMethod("Toggle", new[] { typeof(Rect), typeof(bool), typeof(string), typeof(GUIStyle) }), "Prefix_StrArg2");
            PatchSafe(harmony, typeof(GUI).GetMethod("Window", new[] { typeof(int), typeof(Rect), typeof(GUI.WindowFunction), typeof(string) }), "Prefix_StrArg3");
            PatchSafe(harmony, typeof(GUI).GetMethod("Window", new[] { typeof(int), typeof(Rect), typeof(GUI.WindowFunction), typeof(string), typeof(GUIStyle) }), "Prefix_StrArg3");
            PatchSafe(harmony, typeof(GUI).GetMethod("Window", new[] { typeof(int), typeof(Rect), typeof(GUI.WindowFunction), typeof(GUIContent) }), "Prefix_ContentArg3");
            PatchSafe(harmony, typeof(GUI).GetMethod("Window", new[] { typeof(int), typeof(Rect), typeof(GUI.WindowFunction), typeof(GUIContent), typeof(GUIStyle) }), "Prefix_ContentArg3");

            PatchSafe(harmony, typeof(GUILayout).GetMethod("Label", new[] { typeof(string), typeof(GUILayoutOption[]) }), "Prefix_StrArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Label", new[] { typeof(string), typeof(GUIStyle), typeof(GUILayoutOption[]) }), "Prefix_StrArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Label", new[] { typeof(GUIContent), typeof(GUILayoutOption[]) }), "Prefix_ContentArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Label", new[] { typeof(GUIContent), typeof(GUIStyle), typeof(GUILayoutOption[]) }), "Prefix_ContentArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Button", new[] { typeof(string), typeof(GUILayoutOption[]) }), "Prefix_StrArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Button", new[] { typeof(string), typeof(GUIStyle), typeof(GUILayoutOption[]) }), "Prefix_StrArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Button", new[] { typeof(GUIContent), typeof(GUILayoutOption[]) }), "Prefix_ContentArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Button", new[] { typeof(GUIContent), typeof(GUIStyle), typeof(GUILayoutOption[]) }), "Prefix_ContentArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Box", new[] { typeof(string), typeof(GUILayoutOption[]) }), "Prefix_StrArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Box", new[] { typeof(string), typeof(GUIStyle), typeof(GUILayoutOption[]) }), "Prefix_StrArg0");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Toggle", new[] { typeof(bool), typeof(string), typeof(GUILayoutOption[]) }), "Prefix_StrArg1");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Toggle", new[] { typeof(bool), typeof(string), typeof(GUIStyle), typeof(GUILayoutOption[]) }), "Prefix_StrArg1");

            PatchSafe(harmony, typeof(GUI).GetMethod("Toggle", new[] { typeof(Rect), typeof(bool), typeof(GUIContent) }), "Prefix_ContentArg2");
            PatchSafe(harmony, typeof(GUI).GetMethod("Toggle", new[] { typeof(Rect), typeof(bool), typeof(GUIContent), typeof(GUIStyle) }), "Prefix_ContentArg2");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Toggle", new[] { typeof(bool), typeof(GUIContent), typeof(GUILayoutOption[]) }), "Prefix_ContentArg1");
            PatchSafe(harmony, typeof(GUILayout).GetMethod("Toggle", new[] { typeof(bool), typeof(GUIContent), typeof(GUIStyle), typeof(GUILayoutOption[]) }), "Prefix_ContentArg1");

            // Company names across all 11 languages (all 4,089 companies from Publisher.txt, including CT/JA/FR/DE/EN/etc.)
            try
            {
                var mPubGetName = typeof(publisherScript).GetMethod("GetName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                var postPub = typeof(LocalizationHooks).GetMethod("Postfix_PublisherGetName", BindingFlags.Static | BindingFlags.NonPublic);
                if (mPubGetName != null && postPub != null)
                    harmony.Patch(mPubGetName, postfix: new HarmonyMethod(postPub));
            }
            catch { }

            // Game & IP names across all 11 languages (charts, top sellers, GOTY, sequels, news, lists)
            try
            {
                var postGame = typeof(LocalizationHooks).GetMethod("Postfix_TranslateResult", BindingFlags.Static | BindingFlags.NonPublic);
                if (postGame != null)
                {
                    string[] gameMethods = { "GetNameSimple", "GetNameWithTag", "GetIpName", "GetIpName_NotTheMaingame" };
                    for (int i = 0; i < gameMethods.Length; i++)
                    {
                        var gm = typeof(gameScript).GetMethod(gameMethods[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                        if (gm != null)
                            harmony.Patch(gm, postfix: new HarmonyMethod(postGame));
                    }
                }
            }
            catch { }

            // Pick up saved language changes and settings readiness immediately.
            // The timer remains a fallback for mods that only assign language.
            const BindingFlags settingsMethods = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PatchSafe(harmony, typeof(settingsScript).GetMethod("LoadSettings", settingsMethods),
                "Postfix_VanillaSettingsUpdated", true);
            PatchSafe(harmony, typeof(settingsScript).GetMethod("SaveSettings", settingsMethods),
                "Postfix_VanillaSettingsUpdated", true);

            // Event-driven language button injection (eliminates periodic FindObjectOfType<Menu_*> polling!)
            try
            {
                var postMenu = typeof(LocalizationHooks).GetMethod("Postfix_MenuEnable", BindingFlags.Static | BindingFlags.NonPublic);
                if (postMenu != null)
                {
                    Type[] menuTypes = { typeof(Menu_Start), typeof(Menu_Options), typeof(Menu_InGameOptions) };
                    for (int i = 0; i < menuTypes.Length; i++)
                    {
                        var mOnEnable = menuTypes[i].GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (mOnEnable != null)
                            harmony.Patch(mOnEnable, postfix: new HarmonyMethod(postMenu));
                        else
                        {
                            var mStart = menuTypes[i].GetMethod("Start", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            if (mStart != null)
                                harmony.Patch(mStart, postfix: new HarmonyMethod(postMenu));
                        }
                    }
                }
            }
            catch { }
        }

        private static void PatchSafe(Harmony harmony, MethodBase target, string patchName, bool postfix = false)
        {
            if (target == null) return;
            try
            {
                var patch = typeof(LocalizationHooks).GetMethod(patchName, BindingFlags.Static | BindingFlags.NonPublic);
                if (patch == null) return;
                if (postfix) harmony.Patch(target, postfix: new HarmonyMethod(patch));
                else harmony.Patch(target, prefix: new HarmonyMethod(patch));
            }
            catch (Exception ex)
            {
                if (LocalizationPlugin.Log != null)
                    LocalizationPlugin.Log.LogWarning("Skip patch " + target.Name + ": " + ex.Message);
            }
        }

        private sealed class TextOwnership
        {
            internal Transform Parent;
            internal int CheckedFrame;
            internal InputField Input;
            internal TMP_InputField TmpInput;
            internal bool Dropdown;
            internal setText VanillaText;
        }

        private static readonly ConditionalWeakTable<Component, TextOwnership> TextOwners =
            new ConditionalWeakTable<Component, TextOwnership>();

        internal static bool ShouldSkipUiText(Component component, string value)
        {
            TextOwnership owner;
            int frame = Time.frameCount;
            Transform parent = component.transform.parent;
            if (!TextOwners.TryGetValue(component, out owner))
            {
                owner = new TextOwnership();
                owner.CheckedFrame = frame - 30;
                TextOwners.Add(component, owner);
            }
            // Check direct reparenting immediately and periodically revalidate
            // changes to ancestors and components on an already active object.
            if (owner.Parent != parent || frame - owner.CheckedFrame >= 30)
            {
                owner.Parent = parent;
                owner.CheckedFrame = frame;
                if (component is Text)
                {
                    owner.Input = component.GetComponentInParent<InputField>();
                    owner.Dropdown = component.GetComponentInParent<Dropdown>() != null;
                }
                else
                {
                    owner.TmpInput = component.GetComponentInParent<TMP_InputField>();
                    owner.Dropdown = component.GetComponentInParent<TMP_Dropdown>() != null;
                }
                owner.VanillaText = component.GetComponent<setText>();
            }
            if (owner.Dropdown ||
                (owner.Input != null && owner.Input.textComponent == component) ||
                (owner.TmpInput != null && owner.TmpInput.textComponent == component))
                return true;

            // setText.enabled and the dictionary exception can both change.
            return owner.VanillaText != null && owner.VanillaText.enabled &&
                !LocalizationEngine.HasExactModMatch(value);
        }

        private static bool Prefix_UiTextSet(Text __instance, ref string __0)
        {
            if (LocalizationEngine.SuppressUiHook) return true;
            if (LocalizationEngine.ActiveLang == "zh-CN")
            {
                __0 = LocalizationEngine.RewriteCredit(__0);
                // Mirror the native Text setter's no-op for identical values.
                // The credit rewrite must run before the equality test.
                return !string.Equals(__instance.text, __0, StringComparison.Ordinal);
            }
            __0 = LocalizationEngine.TranslateUiAssignment(__instance, __0);
            return true;
        }

        private static void Prefix_TmpTextSet(TMP_Text __instance, ref string __0)
        {
            if (LocalizationEngine.SuppressUiHook) return;
            __0 = LocalizationEngine.ActiveLang == "zh-CN"
                ? LocalizationEngine.RewriteCredit(__0)
                : LocalizationEngine.TranslateUiAssignment(__instance, __0);
        }

        private static bool Prefix_TmpSetText(TMP_Text __instance, ref string __0,
            bool ___m_IsTextBackingStringDirty, bool ___m_havePropertiesChanged, int ___m_inputSource)
        {
            if (LocalizationEngine.SuppressUiHook) return true;
            Prefix_TmpTextSet(__instance, ref __0);
            // The two-argument SetText overload rebuilds the backing arrays even
            // for an identical string. Keep that rebuild when TMP has changes
            // pending or the existing string came from a different input path.
            const int TextStringInput = 3;
            return ___m_IsTextBackingStringDirty || ___m_havePropertiesChanged ||
                ___m_inputSource != TextStringInput || __0 == null ||
                !string.Equals(__instance.text, __0, StringComparison.Ordinal);
        }
        private static void Postfix_TmpFormattedText(TMP_Text __instance, string __0)
        {
            // TMP has already applied its numeric formats. Read the rendered value
            // so translation preserves the same precision and padding.
            if (!LocalizationEngine.SuppressUiHook && !string.IsNullOrEmpty(__0) &&
                LocalizationEngine.HasCjkOrFullwidth(__0))
                LocalizationEngine.ReapplyUiText(__instance);
        }

        private static void Postfix_TmpBuilderText(TMP_Text __instance, StringBuilder __0, int __1, int __2)
        {
            if (LocalizationEngine.SuppressUiHook || __0 == null || __1 < 0 || __2 <= 0) return;
            int end = __1 + Math.Min(__2, __0.Length - __1);
            for (int i = __1; i < end; i++)
            {
                if (!LocalizationEngine.IsCjkOrFullwidth(__0[i])) continue;
                LocalizationEngine.ReapplyUiText(__instance);
                return;
            }
        }

        private static void Postfix_TmpCharArray(TMP_Text __instance, char[] __0, int __1, int __2)
        {
            if (LocalizationEngine.SuppressUiHook || __0 == null || __1 < 0 || __2 <= 0) return;
            int end = __1 + Math.Min(__2, __0.Length - __1);
            for (int i = __1; i < end; i++)
            {
                if (!LocalizationEngine.IsCjkOrFullwidth(__0[i])) continue;
                LocalizationEngine.ReapplyUiText(__instance);
                return;
            }
        }

        private static void Postfix_TextEnabled(Component __instance)
        {
            TextOwners.Remove(__instance);
            if (!LocalizationEngine.SuppressUiHook)
                LocalizationEngine.ReapplyUiText(__instance);
        }

        private static void Prefix_StrArg0(ref string __0)
        {
            if (!string.IsNullOrEmpty(__0)) __0 = LocalizationEngine.Translate(__0);
        }

        private static void Prefix_StrArg1(ref string __1)
        {
            if (!string.IsNullOrEmpty(__1)) __1 = LocalizationEngine.Translate(__1);
        }

        private static void Prefix_StrArg2(ref string __2)
        {
            if (!string.IsNullOrEmpty(__2)) __2 = LocalizationEngine.Translate(__2);
        }

        private static void Prefix_StrArg3(ref string __3)
        {
            if (!string.IsNullOrEmpty(__3)) __3 = LocalizationEngine.Translate(__3);
        }

        private static GUIContent TranslateContentCopy(GUIContent c)
        {
            if (c == null) return null;
            string t = c.text;
            string tip = c.tooltip;
            string nt = string.IsNullOrEmpty(t) ? t : LocalizationEngine.Translate(t);
            string ntip = string.IsNullOrEmpty(tip) ? tip : LocalizationEngine.Translate(tip);
            if (string.ReferenceEquals(nt, t) && string.ReferenceEquals(ntip, tip)) return c;
            var copy = new GUIContent();
            copy.text = nt;
            copy.image = c.image;
            copy.tooltip = ntip;
            return copy;
        }

        private static void Prefix_ContentArg0(ref GUIContent __0)
        {
            if (__0 != null) __0 = TranslateContentCopy(__0);
        }

        private static void Prefix_ContentArg1(ref GUIContent __1)
        {
            if (__1 != null) __1 = TranslateContentCopy(__1);
        }

        private static void Prefix_ContentArg2(ref GUIContent __2)
        {
            if (__2 != null) __2 = TranslateContentCopy(__2);
        }

        private static void Prefix_ContentArg3(ref GUIContent __3)
        {
            if (__3 != null) __3 = TranslateContentCopy(__3);
        }

        private static void Postfix_PublisherGetName(publisherScript __instance, ref string __result)
        {
            if (__instance == null || __instance.isPlayer) return;
            string loc = CompanyAndGameLocalizer.GetCompanyName(__instance.myID, LocalizationEngine.ActiveLang);
            if (!string.IsNullOrEmpty(loc))
                __result = loc;
        }

        private static void Postfix_TranslateResult(gameScript __instance, ref string __result)
        {
            if (string.IsNullOrEmpty(__result)) return;
            if (string.Equals(LocalizationEngine.ActiveLang, "zh-CN", StringComparison.OrdinalIgnoreCase)) return;
            if (!LocalizationEngine.HasCjkOrFullwidth(__result)) return;
            var main = __instance.mS_;
            if (main != null && __instance.developerID == main.myID) return;
            __result = LocalizationEngine.Translate(__result);
        }

        private static void Postfix_VanillaSettingsUpdated(settingsScript __instance)
        {
            LocalizationEngine.OnVanillaSettingsUpdated(__instance);
        }

        private static void Postfix_MenuEnable(MonoBehaviour __instance)
        {
            if (__instance == null) return;
            if (__instance is Menu_Start)
                NativeLanguageWindow.InjectButtonOn(__instance, "MGT2_LangBtn_Start", new Vector2(-18f, -18f));
            else if (__instance is Menu_Options)
                NativeLanguageWindow.InjectButtonOn(__instance, "MGT2_LangBtn_Options", new Vector2(-58f, -14f));
            else if (__instance is Menu_InGameOptions)
                NativeLanguageWindow.InjectButtonOn(__instance, "MGT2_LangBtn_InGameOpt", new Vector2(-58f, -14f));
        }
    }
}
