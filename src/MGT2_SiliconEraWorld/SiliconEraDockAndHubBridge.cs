using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    // v1.2.1 Hotfix: 100% isolated Silicon Era Quick-Launcher & NativeHub Bridge!
    // NEVER mutates vanilla GUI_MainButtons or CanvasInGameMenu child hierarchy (which previously
    // triggered Transform child out of bounds during Menu_NewGameSettings.BUTTON_OK / map init!).
    //
    // Instead:
    //  1. Renders a compact, non-intrusive "硅谷纪元" quick-launch pill + 5-item dropdown on its OWN
    //     isolated ScreenSpaceOverlay Canvas (sortingOrder = 55), ONLY visible while actively in-game
    //     (hidden on Start / New Game / CEO / Map Selection screens!).
    //  2. Also appends a "硅谷纪元生态与经营" button row inside MGT2_NativeHub's existing "模组" panel.
    internal static class SiliconEraDockAndHubBridge
    {
        private static GameObject _overlayCanvasGo;
        private static GameObject _dockBtnGo;
        private static GameObject _quickMenuRoot;
        private static bool _hubHooked;
        private static MethodInfo _miHubClose;
        private static GUIStyle _hubSectionStyle;
        private static GUIStyle _hubBtnStyle;
        private static float _nextDockCheck;

        private static readonly Color ColHeader = new Color32(34, 118, 190, 245);
        private static readonly Color ColPanel = new Color32(236, 240, 246, 252);
        private static readonly Color ColBtn = new Color32(41, 116, 184, 255);
        private static readonly Color ColBtnGreen = new Color32(34, 148, 86, 255);
        private static readonly Color ColBtnWarn = new Color32(204, 122, 22, 255);
        private static readonly Color ColBtnMuted = new Color32(84, 98, 116, 255);

        internal static bool IsQuickMenuOpen
        {
            get { return _quickMenuRoot != null && _quickMenuRoot.activeSelf; }
        }

        internal static bool IsDockVisible
        {
            get { return _dockBtnGo != null && _dockBtnGo.activeSelf; }
        }

        internal static void CloseQuickMenu()
        {
            if (_quickMenuRoot != null) _quickMenuRoot.SetActive(false);
        }

        internal static void HideAll()
        {
            CloseQuickMenu();
            if (_dockBtnGo != null) _dockBtnGo.SetActive(false);
        }

        internal static void Install(Harmony harmony)
        {
            if (harmony == null) return;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            // Hook MGT2_NativeHub_R54UI's BusinessPrefix Postfix (pure IMGUI, zero Transform mutation!)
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
                SiliconEraWorldPlugin.Log.LogInfo("SiliconEraDockAndHubBridge v1.2.1 active (IsolatedOverlayDock=True, NativeHubBridge=" + _hubHooked + ").");
        }

        // Throttled check (every 0.5s): show compact "硅谷纪元" dock pill ONLY while actively in-game!
        internal static void TickDock()
        {
            if (Time.unscaledTime < _nextDockCheck) return;
            _nextDockCheck = Time.unscaledTime + 0.5f;

            var mS = SiliconEraWorldPlugin.GetMainCached();
            bool inGameplay = IsInActiveGameplay(mS);
            if (!inGameplay)
            {
                if (_dockBtnGo != null && _dockBtnGo.activeSelf) _dockBtnGo.SetActive(false);
                if (_quickMenuRoot != null && _quickMenuRoot.activeSelf) _quickMenuRoot.SetActive(false);
                return;
            }

            if (!NativeWorldHubWindow.EnsureThemeReady()) return;
            EnsureOverlayBuilt();
            if (_dockBtnGo != null && !_dockBtnGo.activeSelf)
                _dockBtnGo.SetActive(true);
        }

        internal static Transform GetOrCreateOverlayCanvas()
        {
            if (_overlayCanvasGo == null)
            {
                _overlayCanvasGo = new GameObject("MGT2_SiliconEra_OverlayCanvas",
                    typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                UnityEngine.Object.DontDestroyOnLoad(_overlayCanvasGo);

                var canvas = _overlayCanvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 55;

                var scaler = _overlayCanvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
            return _overlayCanvasGo.transform;
        }

        internal static bool IsInActiveGameplay(mainScript mS)
        {
            if (mS == null || mS.guiMain_ == null || mS.guiMain_.uiObjects == null) return false;
            var ui = mS.guiMain_.uiObjects;
            // uiObjects[1] is GUI_MainButtons (only active once inside a playable session)
            if (ui.Length <= 163 || ui[1] == null || !ui[1].activeInHierarchy) return false;
            // Ensure Start / NewGame / CEO / MapSelection / Sandbox screens are all inactive!
            if (ui[151] != null && ui[151].activeSelf) return false;
            if (ui[159] != null && ui[159].activeSelf) return false;
            if (ui[162] != null && ui[162].activeSelf) return false;
            if (ui[163] != null && ui[163].activeSelf) return false;
            if (ui.Length > 425 && ui[425] != null && ui[425].activeSelf) return false;
            return true;
        }

        internal static void ToggleQuickMenu()
        {
            if (IsQuickMenuOpen) { CloseQuickMenu(); return; }
            if (!NativeWorldHubWindow.EnsureThemeReady()) return;
            EnsureOverlayBuilt();
            if (_quickMenuRoot == null) return;
            _quickMenuRoot.SetActive(true);
            _quickMenuRoot.transform.SetAsLastSibling();
        }

        private static void EnsureOverlayBuilt()
        {
            if (_overlayCanvasGo != null && _dockBtnGo != null && _quickMenuRoot != null) return;
            var font = NativeWorldHubWindow.ThemeFont;
            var sprite = NativeWorldHubWindow.RoundedSprite;
            if (font == null) return;

            if (_overlayCanvasGo == null)
                GetOrCreateOverlayCanvas();

            if (_dockBtnGo == null)
            {
                _dockBtnGo = new GameObject("MGT2_SiliconEra_DockPill", typeof(RectTransform), typeof(Image), typeof(Button));
                _dockBtnGo.transform.SetParent(_overlayCanvasGo.transform, false);
                var rt = _dockBtnGo.GetComponent<RectTransform>();
                // Clean top-right corner placement just below the top bar, never overlapping vanilla HUD or LeftNews
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-18f, -58f);
                rt.sizeDelta = new Vector2(106f, 30f);

                var img = _dockBtnGo.GetComponent<Image>();
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = ColHeader;

                var ol = _dockBtnGo.AddComponent<Outline>();
                ol.effectColor = new Color32(16, 36, 62, 220);
                ol.effectDistance = new Vector2(1.2f, -1.2f);

                var btn = _dockBtnGo.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(delegate { ToggleQuickMenu(); });

                MakeLabel(_dockBtnGo.transform, font, "硅谷纪元", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f));
                _dockBtnGo.SetActive(false);
            }

            if (_quickMenuRoot == null)
            {
                _quickMenuRoot = new GameObject("MGT2_SiliconEraQuickLauncher", typeof(RectTransform), typeof(Image));
                _quickMenuRoot.transform.SetParent(_overlayCanvasGo.transform, false);
                var rt = _quickMenuRoot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-18f, -94f);
                rt.sizeDelta = new Vector2(310f, 344f);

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

                // 7 clear 1-click buttons
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 0, "行业生态与 AI 评测  [Ctrl+Shift+W]", ColBtn,
                    delegate { CloseQuickMenu(); NativeWorldHubWindow.OpenTab(0); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 1, "游戏剧情设定工坊  [Ctrl+Shift+G]", new Color32(118, 72, 186, 255),
                    delegate { CloseQuickMenu(); NativeWorldHubWindow.OpenTab(4); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 2, "专利、引擎与年度评奖", ColBtn,
                    delegate { CloseQuickMenu(); NativeWorldHubWindow.OpenTab(1); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 3, NativeOptimizationWindow.TranslateForBridge("制作优化工作台  [Ctrl+Shift+O]"), ColBtnGreen,
                    delegate { CloseQuickMenu(); NativeOptimizationWindow.Open(); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 4, "子公司主动运营  [Ctrl+Shift+S]", ColBtnGreen,
                    delegate { CloseQuickMenu(); OpenOpsTab(0); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 5, "自定义众筹与风控  [Ctrl+Shift+C]", ColBtnWarn,
                    delegate { CloseQuickMenu(); OpenOpsTab(1); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 6, "11 国语言切换  [Ctrl+Shift+L]", ColBtnMuted,
                    delegate { CloseQuickMenu(); OpenLanguagePicker(); });

                _quickMenuRoot.SetActive(false);
            }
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
                if (GUILayout.Button("游戏剧情工坊 [Ctrl+Shift+G]", _hubBtnStyle, GUILayout.Height(28f)))
                {
                    CloseNativeHubPanel();
                    NativeWorldHubWindow.OpenTab(4);
                }
                if (GUILayout.Button(NativeOptimizationWindow.TranslateForBridge("制作优化工作台 [Ctrl+Shift+O]"), _hubBtnStyle, GUILayout.Height(28f)))
                {
                    CloseNativeHubPanel();
                    NativeOptimizationWindow.Open();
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
