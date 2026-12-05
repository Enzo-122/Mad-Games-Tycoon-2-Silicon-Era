using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2Localization
{
    internal static class LocalizationHooks
    {
        internal static void Apply(Harmony harmony)
        {
            // 1. UnityEngine.UI.Text.set_text
            PatchSafe(harmony, typeof(Text).GetProperty("text").GetSetMethod(), "Prefix_UiTextSet");

            // 2. UnityEngine.GUIContent constructors & setters (covers almost all IMGUI mods)
            PatchSafe(harmony, typeof(GUIContent).GetConstructor(new[] { typeof(string) }), "Prefix_GuiContentStr1");
            PatchSafe(harmony, typeof(GUIContent).GetConstructor(new[] { typeof(string), typeof(string) }), "Prefix_GuiContentStr2");
            PatchSafe(harmony, typeof(GUIContent).GetConstructor(new[] { typeof(string), typeof(Texture) }), "Prefix_GuiContentStr1");
            PatchSafe(harmony, typeof(GUIContent).GetConstructor(new[] { typeof(string), typeof(Texture), typeof(string) }), "Prefix_GuiContentStrTexStr");
            PatchSafe(harmony, typeof(GUIContent).GetProperty("text").GetSetMethod(), "Prefix_StrArg0");
            PatchSafe(harmony, typeof(GUIContent).GetProperty("tooltip").GetSetMethod(), "Prefix_StrArg0");

            // 3. Direct string & GUIContent overloads of GUI & GUILayout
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

            // 4. Company names across all 11 languages (all 4,089 companies from Publisher.txt, including CT/JA/FR/DE/EN/etc.)
            try
            {
                var mPubGetName = typeof(publisherScript).GetMethod("GetName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                var postPub = typeof(LocalizationHooks).GetMethod("Postfix_PublisherGetName", BindingFlags.Static | BindingFlags.NonPublic);
                if (mPubGetName != null && postPub != null)
                    harmony.Patch(mPubGetName, postfix: new HarmonyMethod(postPub));
            }
            catch { }

            // 5. Game & IP names across all 11 languages (charts, top sellers, GOTY, sequels, news, lists)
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

            // 6. Event-driven language button injection (eliminates periodic FindObjectOfType<Menu_*> polling!)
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

        private static void PatchSafe(Harmony harmony, MethodBase target, string prefixName)
        {
            if (target == null) return;
            try
            {
                var pre = typeof(LocalizationHooks).GetMethod(prefixName, BindingFlags.Static | BindingFlags.NonPublic);
                if (pre != null)
                    harmony.Patch(target, prefix: new HarmonyMethod(pre));
            }
            catch (Exception ex)
            {
                if (LocalizationPlugin.Log != null)
                    LocalizationPlugin.Log.LogWarning("Skip patch " + target.Name + ": " + ex.Message);
            }
        }

        private static bool ShouldSkipUiText(Text t, string value)
        {
            if (t == null) return true;
            var parent = t.transform != null ? t.transform.parent : null;
            if (parent != null)
            {
                var inp = parent.GetComponent<InputField>();
                if (inp != null && inp.textComponent == t) return true;
                // Never intercept vanilla Dropdown labels (e.g. language dropdown options)
                if (parent.GetComponent<Dropdown>() != null) return true;
            }
            // Skip vanilla setText labels UNLESS the text is an explicit mod UI string (cloned vanilla menu items!)
            var st = t.GetComponent<setText>();
            if (st != null && st.enabled && !LocalizationEngine.HasExactModMatch(value))
                return true;
            return false;
        }

        private static void Prefix_UiTextSet(Text __instance, ref string value)
        {
            if (LocalizationEngine.SuppressUiHook || string.IsNullOrEmpty(value)) return;
            // Fast-path: skip ASCII-only HUD/counter strings BEFORE any GetComponent calls!
            bool hasCjk = LocalizationEngine.HasCjkOrFullwidth(value);
            if (!hasCjk)
            {
                if (value.IndexOf("By Enzo", StringComparison.OrdinalIgnoreCase) >= 0)
                    value = value.Replace("By Enzo", "· zjjans / Enzo-122 / hhx79").Replace("by Enzo", "· zjjans / Enzo-122 / hhx79");
                return;
            }
            if (ShouldSkipUiText(__instance, value)) return;
            if (value.IndexOf("By Enzo", StringComparison.OrdinalIgnoreCase) >= 0)
                value = value.Replace("By Enzo", "· zjjans / Enzo-122 / hhx79").Replace("by Enzo", "· zjjans / Enzo-122 / hhx79");

            LocalizationEngine.RecordOriginalUiText(__instance, value);
            if (!string.Equals(LocalizationEngine.ActiveLang, "zh-CN", StringComparison.OrdinalIgnoreCase))
                value = LocalizationEngine.Translate(value);
        }

        private static void Prefix_GuiContentStr1(ref string text)
        {
            if (!string.IsNullOrEmpty(text)) text = LocalizationEngine.Translate(text);
        }

        private static void Prefix_GuiContentStr2(ref string text, ref string tooltip)
        {
            if (!string.IsNullOrEmpty(text)) text = LocalizationEngine.Translate(text);
            if (!string.IsNullOrEmpty(tooltip)) tooltip = LocalizationEngine.Translate(tooltip);
        }

        private static void Prefix_GuiContentStrTexStr(ref string text, ref string tooltip)
        {
            if (!string.IsNullOrEmpty(text)) text = LocalizationEngine.Translate(text);
            if (!string.IsNullOrEmpty(tooltip)) tooltip = LocalizationEngine.Translate(tooltip);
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

        private static void Postfix_TranslateResult(ref string __result)
        {
            if (string.IsNullOrEmpty(__result)) return;
            if (string.Equals(LocalizationEngine.ActiveLang, "zh-CN", StringComparison.OrdinalIgnoreCase)) return;
            if (!LocalizationEngine.HasCjkOrFullwidth(__result)) return;
            __result = LocalizationEngine.Translate(__result);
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
