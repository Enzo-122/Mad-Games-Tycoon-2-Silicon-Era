using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    // v1.1.2: Guaranteed mouse-clickable UI access to ALL Silicon Era hubs without memorizing hotkeys:
    //  1. Injects a clean native UGUI "硅谷纪元" Quick-Launcher button directly into the vanilla
    //     in-game top toolbar (GUI_MainButtons.Start), opening a sleek 5-button dropdown menu:
    //       - 行业生态中心 (Ctrl+Shift+W)
    //       - 专利、引擎与评奖
    //       - 子公司主动运营 (Ctrl+Shift+S)
    //       - 自定义众筹 (Ctrl+Shift+C)
    //       - 11 国语言设置 (Ctrl+Shift+L)
    //  2. Also injects a dedicated "硅谷纪元生态与经营" button row into MGT2_NativeHub's existing
    //     "模组" Command Center window (HubUiR54Plugin.BusinessPrefix Postfix) so players who click
    //     the top-bar Mod icon see direct buttons for every Silicon Era feature too!
    internal static class SiliconEraDockAndHubBridge
    {
        private static GameObject _quickMenuRoot;
        private static bool _hubHooked;
        private static MethodInfo _miHubClose;
        private static GUIStyle _hubSectionStyle;
        private static GUIStyle _hubBtnStyle;

        private static readonly Color ColHeader = new Color32(34, 118, 190, 255);
        private static readonly Color ColPanel = new Color32(236, 240, 246, 252);
        private static readonly Color ColBtn = new Color32(41, 116, 184, 255);
        private static readonly Color ColBtnGreen = new Color32(34, 148, 86, 255);
        private static readonly Color ColBtnWarn = new Color32(204, 122, 22, 255);
        private static readonly Color ColBtnMuted = new Color32(84, 98, 116, 255);

        internal static bool IsQuickMenuOpen
        {
            get { return _quickMenuRoot != null && _quickMenuRoot.activeSelf; }
        }

        internal static void CloseQuickMenu()
        {
            if (_quickMenuRoot != null) _quickMenuRoot.SetActive(false);
        }

        internal static void Install(Harmony harmony)
        {
            if (harmony == null) return;
            const BindingFlags bf = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            // 1. Hook GUI_MainButtons.Start() to inject native top-bar button right beside vanilla buttons
            try
            {
                var startM = typeof(GUI_MainButtons).GetMethod("Start", bf);
                if (startM != null)
                {
                    var post = typeof(SiliconEraDockAndHubBridge).GetMethod("Postfix_MainButtonsStart", sbf);
                    harmony.Patch(startM, postfix: new HarmonyMethod(post));
                }
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("MainButtons dock hook skipped: " + ex.Message);
            }

            // 2. Hook MGT2_NativeHub_R54UI's BusinessPrefix Postfix to add Silicon Era rows inside "模组" panel
            try
            {
                Type hubR54 = EscapeKeyGuard.FindType("Mgt2NativeHubR61.HubUiR54Plugin");
                if (hubR54 != null)
                {
                    var biz = hubR54.GetMethod("BusinessPrefix", sbf);
                    if (biz != null)
                    {
                        var post = typeof(SiliconEraDockAndHubBridge).GetMethod("Postfix_HubBusiness", sbf);
                        harmony.Patch(biz, postfix: new HarmonyMethod(post));
                        _hubHooked = true;
                    }
                }
                Type hubPanel = EscapeKeyGuard.FindType("MGT2NativeHub.HubPanel");
                if (hubPanel != null)
                    _miHubClose = hubPanel.GetMethod("Close", sbf);
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("NativeHub bridge hook skipped: " + ex.Message);
            }

            if (SiliconEraWorldPlugin.Log != null)
                SiliconEraWorldPlugin.Log.LogInfo("SiliconEraDockAndHubBridge v1.1.2 active (TopBarButton=True, NativeHubBridge=" + _hubHooked + ").");
        }

        internal static void TryInjectTopBarNow(GUI_MainButtons mainButtons)
        {
            if (mainButtons == null || !NativeWorldHubWindow.EnsureThemeReady()) return;
            try
            {
                // Find BUTTON_Statistics in GUI_MainButtons (same anchor bar as MGT2_NativeHub!)
                Button statsBtn = FindButtonByHandler(mainButtons.gameObject, "BUTTON_Statistics");
                Transform barParent = statsBtn != null ? statsBtn.transform.parent : null;
                if (barParent == null) return;
                if (barParent.Find("MGT2_SiliconEra_TopBtn") != null) return;

                var go = new GameObject("MGT2_SiliconEra_TopBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
                go.transform.SetParent(barParent, false);

                // Match vanilla top-bar button height cleanly
                var statsRt = statsBtn.GetComponent<RectTransform>();
                float h = (statsRt != null && statsRt.rect.height > 16f) ? statsRt.rect.height : 36f;
                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(88f, h);

                var le = go.GetComponent<LayoutElement>();
                le.preferredWidth = 88f;
                le.minWidth = 82f;
                le.preferredHeight = h;
                le.minHeight = h;

                // Place right next to BUTTON_Statistics / Hub_ModButton
                go.transform.SetSiblingIndex(statsBtn.transform.GetSiblingIndex() + 1);

                var img = go.GetComponent<Image>();
                img.sprite = NativeWorldHubWindow.RoundedSprite;
                img.type = Image.Type.Sliced;
                img.color = ColHeader;

                var ol = go.AddComponent<Outline>();
                ol.effectColor = new Color32(18, 42, 74, 220);
                ol.effectDistance = new Vector2(1.2f, -1.2f);

                var btn = go.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(delegate { ToggleQuickMenu(); });

                var txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(go.transform, false);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(4f, 2f);
                trt.offsetMax = new Vector2(-4f, -2f);
                var t = txtGo.GetComponent<Text>();
                t.font = NativeWorldHubWindow.ThemeFont;
                t.fontSize = 13;
                t.fontStyle = FontStyle.Bold;
                t.color = Color.white;
                t.alignment = TextAnchor.MiddleCenter;
                t.text = "硅谷纪元";

                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogInfo("SiliconEraDock: injected 「硅谷纪元」 quick-launch button onto GUI_MainButtons top bar.");
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("SiliconEraDock TopBar inject error: " + ex.Message);
            }
        }

        private static void Postfix_MainButtonsStart(GUI_MainButtons __instance)
        {
            TryInjectTopBarNow(__instance);
        }

        internal static void ToggleQuickMenu()
        {
            if (IsQuickMenuOpen) { CloseQuickMenu(); return; }
            if (!NativeWorldHubWindow.EnsureThemeReady()) return;
            EnsureQuickMenuBuilt();
            if (_quickMenuRoot == null) return;
            _quickMenuRoot.SetActive(true);
            _quickMenuRoot.transform.SetAsLastSibling();
        }

        private static void EnsureQuickMenuBuilt()
        {
            if (_quickMenuRoot != null) return;
            var canvas = NativeWorldHubWindow.CanvasRoot;
            var font = NativeWorldHubWindow.ThemeFont;
            var sprite = NativeWorldHubWindow.RoundedSprite;
            if (canvas == null || font == null) return;

            _quickMenuRoot = new GameObject("MGT2_SiliconEraQuickLauncher", typeof(RectTransform), typeof(Image));
            _quickMenuRoot.transform.SetParent(canvas, false);
            var rt = _quickMenuRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -66f);
            rt.sizeDelta = new Vector2(310f, 258f);

            var bg = _quickMenuRoot.GetComponent<Image>();
            bg.sprite = sprite;
            bg.type = Image.Type.Sliced;
            bg.color = ColPanel;

            var ol = _quickMenuRoot.AddComponent<Outline>();
            ol.effectColor = new Color32(26, 48, 76, 230);
            ol.effectDistance = new Vector2(2f, -2f);

            // Header bar
            var hdr = new GameObject("Header", typeof(RectTransform), typeof(Image));
            hdr.transform.SetParent(_quickMenuRoot.transform, false);
            var hrt = hdr.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.offsetMin = new Vector2(0f, -34f);
            hrt.offsetMax = Vector2.zero;
            var himg = hdr.GetComponent<Image>();
            himg.sprite = sprite;
            himg.type = Image.Type.Sliced;
            himg.color = ColHeader;

            MakeLabel(hdr.transform, font, "硅谷纪元 · 快捷功能入口", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-38f, 0f));

            MakeQuickButton(hdr.transform, font, sprite, "X", new Color32(196, 56, 56, 255),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, -11f), new Vector2(-6f, 11f),
                delegate { CloseQuickMenu(); });

            // 5 clear 1-click buttons
            AddLauncherRow(_quickMenuRoot.transform, font, sprite, 0, "行业生态中心  [Ctrl+Shift+W]", ColBtn,
                delegate { CloseQuickMenu(); NativeWorldHubWindow.OpenTab(0); });
            AddLauncherRow(_quickMenuRoot.transform, font, sprite, 1, "专利、引擎与年度评奖", ColBtn,
                delegate { CloseQuickMenu(); NativeWorldHubWindow.OpenTab(1); });
            AddLauncherRow(_quickMenuRoot.transform, font, sprite, 2, "子公司主动运营  [Ctrl+Shift+S]", ColBtnGreen,
                delegate { CloseQuickMenu(); OpenOpsTab(0); });
            AddLauncherRow(_quickMenuRoot.transform, font, sprite, 3, "自定义众筹与风控  [Ctrl+Shift+C]", ColBtnWarn,
                delegate { CloseQuickMenu(); OpenOpsTab(1); });
            AddLauncherRow(_quickMenuRoot.transform, font, sprite, 4, "11 国语言切换  [Ctrl+Shift+L]", ColBtnMuted,
                delegate { CloseQuickMenu(); OpenLanguagePicker(); });

            _quickMenuRoot.SetActive(false);
        }

        private static void AddLauncherRow(Transform parent, Font font, Sprite sprite, int index, string text, Color bg, UnityAction onClick)
        {
            float top = -44f - index * 41f;
            MakeQuickButton(parent, font, sprite, text, bg,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(12f, top - 34f), new Vector2(-12f, top),
                onClick);
        }

        private static void MakeQuickButton(Transform parent, Font font, Sprite sprite, string label, Color bg,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, UnityAction onClick)
        {
            var go = new GameObject("QuickBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = bg;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(onClick);
            MakeLabel(go.transform, font, label, 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(6f, 2f), new Vector2(-6f, -2f));
        }

        private static void MakeLabel(Transform parent, Font font, string text, int size, FontStyle style, Color col, TextAnchor align,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.text = text;
        }

        private static Button FindButtonByHandler(GameObject root, string methodName)
        {
            if (root == null) return null;
            var btns = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < btns.Length; i++)
            {
                var ev = btns[i].onClick;
                int count = ev.GetPersistentEventCount();
                for (int j = 0; j < count; j++)
                {
                    if (ev.GetPersistentMethodName(j) == methodName)
                        return btns[i];
                }
            }
            return null;
        }

        // Cross-plugin reflective launchers (so MGT2_SiliconEraWorld never hard-depends on Ops or Localization DLLs!)
        internal static void OpenOpsTab(int tabIdx)
        {
            try
            {
                Type t = EscapeKeyGuard.FindType("Mgt2SiliconEraOps.NativeOpsHubWindow");
                if (t == null) return;
                var m = t.GetMethod("OpenTab", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (m != null) m.Invoke(null, new object[] { tabIdx });
            }
            catch { }
        }

        internal static void OpenLanguagePicker()
        {
            try
            {
                Type t = EscapeKeyGuard.FindType("Mgt2Localization.NativeLanguageWindow");
                if (t == null) return;
                var m = t.GetMethod("Open", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                     ?? t.GetMethod("Toggle", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (m != null) m.Invoke(null, null);
            }
            catch { }
        }

        private static void CloseNativeHubPanel()
        {
            if (_miHubClose == null) return;
            try { _miHubClose.Invoke(null, null); } catch { }
        }

        // Appends a Silicon Era quick-button row right inside MGT2_NativeHub's "模组" -> "经营" tab!
        private static void Postfix_HubBusiness()
        {
            try
            {
                if (_hubSectionStyle == null)
                {
                    _hubSectionStyle = new GUIStyle(GUI.skin.label);
                    _hubSectionStyle.fontStyle = FontStyle.Bold;
                    _hubSectionStyle.normal.textColor = new Color(0.55f, 0.85f, 1f, 1f);
                }
                if (_hubBtnStyle == null)
                {
                    _hubBtnStyle = new GUIStyle(GUI.skin.button);
                    _hubBtnStyle.fontStyle = FontStyle.Bold;
                }

                GUILayout.Space(6f);
                GUILayout.Label("硅谷纪元生态与经营", _hubSectionStyle);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("行业生态与专利 [Ctrl+Shift+W]", _hubBtnStyle, GUILayout.Height(28f)))
                {
                    CloseNativeHubPanel();
                    NativeWorldHubWindow.OpenTab(0);
                }
                if (GUILayout.Button("子公司主动运营 [Ctrl+Shift+S]", _hubBtnStyle, GUILayout.Height(28f)))
                {
                    CloseNativeHubPanel();
                    OpenOpsTab(0);
                }
                if (GUILayout.Button("自定义众筹 [Ctrl+Shift+C]", _hubBtnStyle, GUILayout.Height(28f)))
                {
                    CloseNativeHubPanel();
                    OpenOpsTab(1);
                }
                GUILayout.EndHorizontal();
            }
            catch { }
        }
    }
}
