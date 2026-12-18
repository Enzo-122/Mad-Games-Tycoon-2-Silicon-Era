using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    // v1.2.1 Hotfix: 100% isolated Silicon Era Quick-Launcher & NativeHub Bridge!
    // NEVER mutates vanilla GUI_MainButtons or CanvasInGameMenu child hierarchy (which previously
    // triggered Transform child out of bounds during Menu_NewGameSettings.BUTTON_OK / map init!).
    //
    // Instead:
    //  1. Renders a compact, draggable "硅谷纪元" quick-launch pill and menu on its own
    //     isolated ScreenSpaceOverlay Canvas (sortingOrder = 55), ONLY visible while actively in-game
    //     (hidden on Start / New Game / CEO / Map Selection screens!).
    //  2. Also appends a "硅谷纪元生态与经营" button row inside MGT2_NativeHub's existing "模组" panel.
    internal static class SiliconEraDockAndHubBridge
    {
        private static GameObject _overlayCanvasGo;
        private static GameObject _dockBtnGo;
        private static GameObject _quickMenuRoot;
        private static Text _strategicCaption;
        private static Text _optimizationCaption;
        private static RectTransform _canvasRect;
        private static RectTransform _dockRect;
        private static RectTransform _menuRect;
        private static ConfigFile _dockConfig;
        private static ConfigEntry<float> _dockPosX;
        private static ConfigEntry<float> _dockPosY;
        private static ConfigEntry<bool> _showFloatingDockPill;
        private static Vector2 _lastRequestedPosition;
        private static Rect _lastCanvasRect;
        private static Rect _lastScreenSafeArea;
        private static bool _hasDockLayout;
        private static bool _hubHooked;
        private static MethodInfo _miHubClose;
        private static readonly GUILayoutOption[] HubShortcutSize =
            { GUILayout.Height(36f), GUILayout.ExpandWidth(true) };
        private static float _nextDockCheck;

        private const float DockMargin = 8f;
        private const float MenuGap = 6f;
        private static readonly Vector2 DefaultDockPosition = new Vector2(-168f, -58f);
        private static readonly Vector2 DockSize = new Vector2(106f, 30f);
        private static readonly Vector2 MenuSize = new Vector2(360f, 638f);
        private static MethodInfo _openParts;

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
            _hasDockLayout = false;
        }

        internal static void OnSceneLoaded()
        {
            CloseNativeHubPanel();
            ControlCenterLayoutFix.Reset();
            HideAll();
            if (_dockBtnGo != null) UnityEngine.Object.Destroy(_dockBtnGo);
            if (_quickMenuRoot != null) UnityEngine.Object.Destroy(_quickMenuRoot);
            _dockBtnGo = null;
            _quickMenuRoot = null;
            _dockRect = null;
            _menuRect = null;
            _nextDockCheck = 0f;
        }

        internal static void Configure(ConfigFile config)
        {
            _dockConfig = config;
            _dockPosX = config.Bind("Dock", "DockPosX", DefaultDockPosition.x,
                "Dock X position in canvas units from the top-center anchor. Positive moves right.");
            _dockPosY = config.Bind("Dock", "DockPosY", DefaultDockPosition.y,
                "Dock Y position in canvas units from the top-center anchor. Negative moves down.");
            _showFloatingDockPill = SiliconEraWorldPlugin.CfgShowFloatingDockPill;
        }

        internal static void Install(Harmony harmony)
        {
            if (harmony == null) return;
            const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

            // Hook MGT2_NativeHub_R54UI's BusinessPrefix Postfix (pure IMGUI, zero Transform mutation!)
            try
            {
                Type parts = EscapeKeyGuard.FindType("Mgt2HardwareSuite.HardwareSuitePlugin");
                if (parts != null) _openParts = parts.GetMethod("OpenPanel", BindingFlags.Static | BindingFlags.Public);
                Type hubR54 = EscapeKeyGuard.FindType("Mgt2NativeHubR61.HubUiR54Plugin");
                if (hubR54 != null)
                {
                    var biz = hubR54.GetMethod("BusinessPrefix", sbf);
                    if (biz != null)
                    {
                        var post = typeof(SiliconEraDockAndHubBridge).GetMethod("Postfix_HubBusiness", sbf);
                        harmony.Patch(biz, prefix: new HarmonyMethod(typeof(ControlCenterLayoutFix), "BeginBusiness"),
                            postfix: new HarmonyMethod(post));
                        _hubHooked = true;
                    }
                }
                Type hubPanel = EscapeKeyGuard.FindType("MGT2NativeHub.HubPanel");
                if (hubPanel != null)
                    _miHubClose = hubPanel.GetMethod("Close", sbf);
                if (hubPanel != null && hubR54 != null)
                    ControlCenterLayoutFix.Install(harmony, hubPanel, hubR54);
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("NativeHub bridge hook skipped: " + ex.Message);
            }

            if (SiliconEraWorldPlugin.Log != null)
                SiliconEraWorldPlugin.Log.LogInfo("SiliconEraDockAndHubBridge v1.6.0 active (IsolatedOverlayDock=True, NativeHubBridge=" + _hubHooked + ").");
        }

        // Throttled check (every 0.5s): show compact "硅谷纪元" dock pill ONLY while actively in-game!
        internal static void TickDock()
        {
            if (Time.unscaledTime < _nextDockCheck) return;
            _nextDockCheck = Time.unscaledTime + 0.5f;
            WorldUiScale.RefreshIfChanged();

            var mS = SiliconEraWorldPlugin.GetMainCached();
            bool inGameplay = IsInActiveGameplay(mS);
            if (!inGameplay)
            {
                HideAll();
                return;
            }

            if (_showFloatingDockPill != null && !_showFloatingDockPill.Value)
            {
                if (NativeWorldHubWindow.EnsureThemeReady()) GetOrCreateOverlayCanvas();
                HideAll();
                return;
            }

            if (mS.guiMain_ != null && mS.guiMain_.menuOpen)
            {
                HideAll();
                return;
            }

            if (!NativeWorldHubWindow.EnsureThemeReady()) return;
            EnsureOverlayBuilt();
            if (_dockBtnGo != null && !_dockBtnGo.activeSelf)
            {
                RefreshDockLayout(false);
                _dockBtnGo.SetActive(true);
            }
        }

        internal static Transform GetOrCreateOverlayCanvas()
        {
            if (_overlayCanvasGo == null)
            {
                _overlayCanvasGo = new GameObject("MGT2_SiliconEra_OverlayCanvas",
                    typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                UnityEngine.Object.DontDestroyOnLoad(_overlayCanvasGo);
                _canvasRect = _overlayCanvasGo.GetComponent<RectTransform>();

                var canvas = _overlayCanvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 55;

                var scaler = _overlayCanvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                WorldUiScale.Apply();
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
            if (_optimizationCaption != null) _optimizationCaption.text = NativeOptimizationWindow.TranslateForBridge("制作优化 [Ctrl+Shift+O]");
            if (_strategicCaption != null) _strategicCaption.text = NativeOptimizationWindow.TranslateForBridge("战略股东与入股");
            if (_scaleCaption != null)
                _scaleCaption.text = NativeOptimizationWindow.TranslateForBridge("界面缩放：") + WorldUiScale.GetPercentLabel();
            RefreshDockLayout(false);
            PositionQuickMenu(GetSafeCanvasBounds(_canvasRect.rect, Screen.safeArea));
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
                _dockBtnGo = new GameObject("MGT2_SiliconEra_DockPill", typeof(RectTransform), typeof(Image), typeof(Button), typeof(SiliconEraDockDragHandle));
                _dockBtnGo.transform.SetParent(_overlayCanvasGo.transform, false);
                _dockRect = _dockBtnGo.GetComponent<RectTransform>();
                // Start below the top bar, between LeftNews and the sales panel.
                _dockRect.anchorMin = new Vector2(0.5f, 1f);
                _dockRect.anchorMax = _dockRect.anchorMin;
                _dockRect.pivot = _dockRect.anchorMin;
                _dockRect.anchoredPosition = ReadDockPosition();
                _dockRect.sizeDelta = DockSize;
                _hasDockLayout = false;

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
                _menuRect = _quickMenuRoot.GetComponent<RectTransform>();
                _menuRect.anchorMin = _dockRect.anchorMin;
                _menuRect.anchorMax = _menuRect.anchorMin;
                _menuRect.pivot = new Vector2(0f, 1f);
                _menuRect.sizeDelta = MenuSize;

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

                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 0, "行业生态与 AI 评测  [Ctrl+Shift+W]", ColBtn,
                    delegate { CloseQuickMenu(); NativeWorldHubWindow.OpenTab(0); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 1, "游戏剧情设定工坊  [Ctrl+Shift+G]", new Color32(118, 72, 186, 255),
                    delegate { CloseQuickMenu(); NativeWorldHubWindow.OpenTab(4); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 2, "专利、引擎与年度评奖", ColBtn,
                    delegate { CloseQuickMenu(); NativeWorldHubWindow.OpenTab(1); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 3, NativeOptimizationWindow.TranslateForBridge("制作优化 [Ctrl+Shift+O]"), ColBtnGreen,
                    delegate { CloseQuickMenu(); NativeOptimizationWindow.Open(); });
                _optimizationCaption = _quickMenuRoot.transform.GetChild(_quickMenuRoot.transform.childCount - 1).GetComponentInChildren<Text>(true);
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 4, "子公司主动运营  [Ctrl+Shift+S]", ColBtnGreen,
                    delegate { CloseQuickMenu(); OpenOpsTab(0); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 5, "自定义众筹与风控  [Ctrl+Shift+C]", ColBtnWarn,
                    delegate { CloseQuickMenu(); OpenOpsTab(1); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 6, NativeOptimizationWindow.TranslateForBridge("战略股东与入股"), ColBtnGreen,
                    delegate { CloseQuickMenu(); OpenOpsTab(2); });
                _strategicCaption = _quickMenuRoot.transform.GetChild(_quickMenuRoot.transform.childCount - 1).GetComponentInChildren<Text>(true);
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 7, "11 国语言切换  [Ctrl+Shift+L]", ColBtnMuted,
                    delegate { CloseQuickMenu(); OpenLanguagePicker(); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 8, "重置按钮位置", ColBtnMuted, ResetDockPosition);
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 9, "模组总控台 (MGT2 Mods Hub)", ColBtn, OpenModsHub);
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 10, NativeOptimizationWindow.TranslateForBridge("核心配件全家桶  [F11]"), ColBtnGreen,
                    delegate { CloseQuickMenu(); if (_openParts != null) _openParts.Invoke(null, null); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 11, NativeOptimizationWindow.TranslateForBridge("股市投研  [Ctrl+Shift+F]"), ColBtn, FinancialDeskWindow.Open);
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 12, NativeOptimizationWindow.TranslateForBridge("商城与直播 [Ctrl+Shift+D]"), ColBtnGreen, delegate { OpenPlatform(0); });
                AddLauncherRow(_quickMenuRoot.transform, font, sprite, 13, NativeOptimizationWindow.TranslateForBridge("界面缩放：") + WorldUiScale.GetPercentLabel(), ColBtnMuted, CycleUiScale);
                _scaleCaption = _quickMenuRoot.transform.GetChild(_quickMenuRoot.transform.childCount - 1).GetComponentInChildren<Text>(true);

                _quickMenuRoot.SetActive(false);
            }
        }

        private static Vector2 ReadDockPosition()
        {
            float x = _dockPosX == null ? DefaultDockPosition.x : _dockPosX.Value;
            float y = _dockPosY == null ? DefaultDockPosition.y : _dockPosY.Value;
            if (float.IsNaN(x) || float.IsInfinity(x)) x = DefaultDockPosition.x;
            if (float.IsNaN(y) || float.IsInfinity(y)) y = DefaultDockPosition.y;
            return new Vector2(x, y);
        }

        private static void SaveDockPosition(Vector2 position)
        {
            if (_dockConfig == null) return;
            try
            {
                bool saveOnSet = _dockConfig.SaveOnConfigSet;
                try
                {
                    _dockConfig.SaveOnConfigSet = false;
                    _dockPosX.Value = position.x;
                    _dockPosY.Value = position.y;
                }
                finally
                {
                    _dockConfig.SaveOnConfigSet = saveOnSet;
                }
                _dockConfig.Save();
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("Could not save Silicon Era dock position: " + ex.Message);
            }
        }

        private static void ResetDockPosition()
        {
            SaveDockPosition(DefaultDockPosition);
            RefreshDockLayout(false);
        }

        private static Text _scaleCaption;

        private static void CycleUiScale()
        {
            WorldUiScale.Cycle();
            if (_scaleCaption != null)
                _scaleCaption.text = NativeOptimizationWindow.TranslateForBridge("界面缩放：") + WorldUiScale.GetPercentLabel();
            RefreshDockLayout(false);
        }

        private static void OpenModsHub()
        {
            CloseQuickMenu();
            try
            {
                Type panel = EscapeKeyGuard.FindType("MGT2NativeHub.HubPanel");
                if (panel != null)
                {
                    MethodInfo open = panel.GetMethod("Open", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (open == null) open = panel.GetMethod("Toggle", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (open != null) { open.Invoke(null, null); return; }
                }
                Type manager = EscapeKeyGuard.FindType("MGT2ModManager");
                if (manager != null)
                {
                    MethodInfo[] methods = manager.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    for (int i = 0; i < methods.Length; i++)
                    {
                        if (methods[i].GetParameters().Length == 0 && (methods[i].Name == "Open" || methods[i].Name == "Toggle" || methods[i].Name == "Show"))
                        { methods[i].Invoke(null, null); return; }
                    }
                }
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null) SiliconEraWorldPlugin.Log.LogWarning("Mods Hub launcher failed: " + ex.Message);
            }
        }

        internal static void ApplyOverlayScale(float scale)
        {
            if (_overlayCanvasGo == null) return;
            CanvasScaler scaler = _overlayCanvasGo.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            // CanvasScaler uses a logarithmic blend at match = 0.5.
            float ratio = Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
            float aspect = Mathf.Sqrt(Mathf.Max(0.001f, ratio * 9f / 16f));
            float fit = Mathf.Min(1920f * aspect / 1084f, 1080f / (744f * aspect));
            float effective = Mathf.Min(Mathf.Clamp(scale, 0.90f, 1.40f), fit);
            scaler.referenceResolution = new Vector2(1920f / effective, 1080f / effective);
            _hasDockLayout = false;
        }

        internal static void InjectNativeEntry(Transform parentMenu, string btnName, string label, UnityAction onClick, Vector2 anchoredPos)
        {
            if (parentMenu == null || !NativeWorldHubWindow.EnsureThemeReady()) return;
            Transform target = NativeWorldHubWindow.FindPopupWindowFrame(parentMenu);
            if (target == null) return;
            Transform existing = target.Find(btnName);
            if (existing != null)
            {
                Button oldButton = existing.GetComponent<Button>();
                if (oldButton != null)
                {
                    oldButton.onClick.RemoveAllListeners();
                    if (onClick != null) oldButton.onClick.AddListener(onClick);
                }
                return;
            }
            var go = new GameObject(btnName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(target, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = rt.anchorMin;
            rt.pivot = rt.anchorMin;
            // The stock trend strip intercepts the header on tall dialogs at 720p.
            // Keep actions attached to WindowMain, clearing both HUD and close button.
            int row = btnName == "SE_NextGenResearch" ? 2 :
                (btnName == "SE_Optimization" || btnName == "SE_DevOptimization" ? 1 : 0);
            bool wing = target.name == "WindowMain";
            if (wing)
            {
                rt.pivot = new Vector2(0f, 1f);
                float canvasWidth = Screen.width / Mathf.Max(0.01f, target.lossyScale.x);
                float margin = (canvasWidth - ((RectTransform)target).rect.width) * 0.5f;
                rt.sizeDelta = new Vector2(Mathf.Clamp(margin - 16f, 96f, 178f), 36f);
                rt.anchoredPosition = new Vector2(4f, -92f - row * 40f);
            }
            else
            {
                rt.anchoredPosition = anchoredPos;
                rt.sizeDelta = new Vector2(158f, 28f);
            }
            var img = go.GetComponent<Image>();
            img.sprite = NativeWorldHubWindow.RoundedSprite;
            img.type = Image.Type.Sliced;
            img.color = ColHeader;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(onClick);
            MakeLabel(go.transform, NativeWorldHubWindow.ThemeFont, NativeOptimizationWindow.TranslateForBridge(label), 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f));
            go.transform.SetAsLastSibling();
        }

        // Read config on the UI thread so both F1 edits and ConfigFile.Reload() update the live dock.
        internal static void RefreshDockLayout(bool dragging)
        {
            if (_dockRect == null || _canvasRect == null) return;
            Rect canvas = _canvasRect.rect;
            if (canvas.width <= 0f || canvas.height <= 0f) return;
            Rect screenSafeArea = Screen.safeArea;
            Vector2 requested = dragging ? _dockRect.anchoredPosition : ReadDockPosition();
            if (_hasDockLayout && canvas.Equals(_lastCanvasRect) && screenSafeArea.Equals(_lastScreenSafeArea)
                && requested.Equals(_lastRequestedPosition)) return;

            _lastRequestedPosition = requested;
            _lastCanvasRect = canvas;
            _lastScreenSafeArea = screenSafeArea;
            _hasDockLayout = true;
            PlaceDock(requested, GetSafeCanvasBounds(canvas, screenSafeArea));
        }

        private static Rect GetSafeCanvasBounds(Rect canvas, Rect screenSafeArea)
        {
            Vector2 min;
            Vector2 max;
            if (screenSafeArea.width > 0f && screenSafeArea.height > 0f
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenSafeArea.min, null, out min)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenSafeArea.max, null, out max))
            {
                Rect safe = Rect.MinMaxRect(Mathf.Max(canvas.xMin, min.x), Mathf.Max(canvas.yMin, min.y),
                    Mathf.Min(canvas.xMax, max.x), Mathf.Min(canvas.yMax, max.y));
                if (safe.width > 0f && safe.height > 0f) canvas = safe;
            }

            float xPad = Mathf.Min(DockMargin, canvas.width * 0.1f);
            float yPad = Mathf.Min(DockMargin, canvas.height * 0.1f);
            return Rect.MinMaxRect(canvas.xMin + xPad, canvas.yMin + yPad, canvas.xMax - xPad, canvas.yMax - yPad);
        }

        private static float FitScale(Vector2 size, Rect bounds)
        {
            return Mathf.Min(1f, Mathf.Min(bounds.width / size.x, bounds.height / size.y));
        }

        private static Vector2 TopCenter(Rect canvas)
        {
            return new Vector2(canvas.center.x, canvas.yMax);
        }

        private static void PlaceDock(Vector2 requested, Rect bounds)
        {
            float scale = FitScale(DockSize, bounds);
            _dockRect.localScale = new Vector3(scale, scale, 1f);
            Vector2 origin = TopCenter(_canvasRect.rect);
            Vector2 pivot = origin + requested;
            float halfWidth = DockSize.x * scale * 0.5f;
            pivot.x = Mathf.Clamp(pivot.x, bounds.xMin + halfWidth, bounds.xMax - halfWidth);
            pivot.y = Mathf.Clamp(pivot.y, bounds.yMin + DockSize.y * scale, bounds.yMax);
            _dockRect.anchoredPosition = pivot - origin;
            if (IsQuickMenuOpen) PositionQuickMenu(bounds);
        }

        private static void PositionQuickMenu(Rect bounds)
        {
            if (_menuRect == null || bounds.width <= 0f || bounds.height <= 0f) return;
            float scale = FitScale(MenuSize, bounds);
            Vector2 size = MenuSize * scale;
            _menuRect.localScale = new Vector3(scale, scale, 1f);
            Rect canvas = _canvasRect.rect;
            Vector2 origin = TopCenter(canvas);
            Vector2 dockTop = origin + _dockRect.anchoredPosition;
            Vector2 dockSize = DockSize * _dockRect.localScale.x;
            float dockLeft = dockTop.x - dockSize.x * 0.5f;
            float dockRight = dockTop.x + dockSize.x * 0.5f;
            float dockBottom = dockTop.y - dockSize.y;
            bool dockOnLeft = dockTop.x <= canvas.center.x;
            bool dockOnTop = dockTop.y - dockSize.y * 0.5f >= canvas.center.y;
            bool canOpenBelow = dockBottom - MenuGap - size.y >= bounds.yMin;
            bool canOpenAbove = dockTop.y + MenuGap + size.y <= bounds.yMax;
            bool openBelow = dockOnTop ? canOpenBelow || !canOpenAbove : !canOpenAbove && canOpenBelow;
            float x = dockOnLeft ? dockLeft : dockRight - size.x;
            float y = openBelow ? dockBottom - MenuGap : dockTop.y + MenuGap + size.y;
            if (!canOpenBelow && !canOpenAbove)
            {
                bool canOpenRight = dockRight + MenuGap + size.x <= bounds.xMax;
                bool canOpenLeft = dockLeft - MenuGap - size.x >= bounds.xMin;
                if (canOpenRight || canOpenLeft)
                {
                    x = canOpenRight && (dockOnLeft || !canOpenLeft) ? dockRight + MenuGap : dockLeft - MenuGap - size.x;
                    y = dockOnTop ? dockTop.y : dockBottom + size.y;
                }
                else
                {
                    y = dockOnTop ? dockBottom - MenuGap : dockTop.y + MenuGap + size.y;
                }
            }
            x = Mathf.Clamp(x, bounds.xMin, bounds.xMax - size.x);
            y = Mathf.Clamp(y, bounds.yMin + size.y, bounds.yMax);
            _menuRect.anchoredPosition = new Vector2(x, y) - origin;
        }

        internal static bool TryGetCanvasPoint(Vector2 screenPoint, Camera camera, out Vector2 canvasPoint)
        {
            canvasPoint = Vector2.zero;
            return _canvasRect != null
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPoint, camera, out canvasPoint);
        }

        internal static void MoveDock(Vector2 position)
        {
            if (_canvasRect == null || _dockRect == null) return;
            Rect bounds = GetSafeCanvasBounds(_canvasRect.rect, Screen.safeArea);
            if (bounds.width <= 0f || bounds.height <= 0f) return;
            PlaceDock(position, bounds);
            _hasDockLayout = false;
        }

        internal static void SaveDroppedPosition()
        {
            if (_dockRect != null) SaveDockPosition(_dockRect.anchoredPosition);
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
            t.fontSize = Mathf.Max(size, 13);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 9;
            t.resizeTextMaxSize = Mathf.Max(13, size);
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.raycastTarget = false;
            t.text = text;
        }

        private static readonly Type Platform = Type.GetType("Mgt2SiliconEraOps.PlatformBridge, MGT2_SiliconEraOps", false);
        private static readonly Action<int> OpenPlatformUi = Platform == null ? null :
            Delegate.CreateDelegate(typeof(Action<int>), Platform, "Open", false, false) as Action<int>;
        private static readonly Action ClosePlatformUi = Platform == null ? null :
            Delegate.CreateDelegate(typeof(Action), Platform, "Close", false, false) as Action;
        internal static readonly Func<gameScript, float> CampaignFactor = Platform == null ? null :
            Delegate.CreateDelegate(typeof(Func<gameScript, float>), Platform, "SaleFactor", false, false) as Func<gameScript, float>;
        internal static void OpenPlatform(int tab)
        {
            CloseQuickMenu();
            if (OpenPlatformUi != null) OpenPlatformUi(tab);
        }
        internal static void ClosePlatform()
        {
            if (ClosePlatformUi != null) ClosePlatformUi();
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

        // Let the existing localization hooks translate each caption once.
        // Finish the IMGUI groups before opening a different window.
        private static void Postfix_HubBusiness()
        {
            GUIStyle button = ControlCenterLayoutFix.Shortcut;
            GUILayout.Space(6f);
            GUILayout.Label("硅谷纪元生态与经营", ControlCenterLayoutFix.Section);
            GUILayout.BeginHorizontal();
            bool world = GUILayout.Button("行业生态与专利 [Ctrl+Shift+W]", button, HubShortcutSize);
            bool story = GUILayout.Button("游戏剧情工坊 [Ctrl+Shift+G]", button, HubShortcutSize);
            bool funding = GUILayout.Button("自定义众筹 [Ctrl+Shift+C]", button, HubShortcutSize);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            bool optimization = GUILayout.Button("制作优化工作台 [Ctrl+Shift+O]", button, HubShortcutSize);
            bool platform = GUILayout.Button("商城与直播 [Ctrl+Shift+D]", button, HubShortcutSize);
            bool subsidiaries = GUILayout.Button("子公司主动运营 [Ctrl+Shift+S]", button, HubShortcutSize);
            GUILayout.EndHorizontal();
            ControlCenterLayoutFix.EndBusiness();

            if (!world && !story && !funding && !optimization && !subsidiaries && !platform) return;
            CloseNativeHubPanel();
            if (world) NativeWorldHubWindow.OpenTab(0);
            else if (story) NativeWorldHubWindow.OpenTab(4);
            else if (funding) OpenOpsTab(1);
            else if (optimization) NativeOptimizationWindow.Open();
            else if (platform) OpenPlatform(0);
            else OpenOpsTab(0);
        }
    }

    internal sealed class SiliconEraDockDragHandle : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float DragThresholdSquared = 25f;
        private RectTransform _rect;
        private Vector2 _pressScreenPosition;
        private Vector2 _pressCanvasPosition;
        private Vector2 _initialDockPosition;
        private int _pointerId;
        private bool _pressed;
        private bool _dragging;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
        }

        private void LateUpdate()
        {
            SiliconEraDockAndHubBridge.RefreshDockLayout(_dragging);
        }

        private void OnDisable()
        {
            _pressed = false;
            _dragging = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_pressed || eventData.button != PointerEventData.InputButton.Left
                || !SiliconEraDockAndHubBridge.TryGetCanvasPoint(eventData.position, eventData.pressEventCamera, out _pressCanvasPosition)) return;
            _pointerId = eventData.pointerId;
            _pressScreenPosition = eventData.position;
            _initialDockPosition = _rect.anchoredPosition;
            _pressed = true;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            // Only this pointer's dock gesture uses the custom five-pixel threshold.
            if (IsCurrentPress(eventData)) eventData.useDragThreshold = false;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            UpdateDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateDrag(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!IsCurrentPress(eventData)) return;
            UpdateDrag(eventData);
            // If the pointer moved on the release frame, UGUI may not issue an end-drag event.
            if (!eventData.dragging) FinishDrag();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!IsCurrentPress(eventData)) return;
            UpdateDrag(eventData);
            FinishDrag();
        }

        private bool IsCurrentPress(PointerEventData eventData)
        {
            return _pressed && eventData.pointerId == _pointerId && eventData.button == PointerEventData.InputButton.Left;
        }

        private void UpdateDrag(PointerEventData eventData)
        {
            if (!IsCurrentPress(eventData)) return;
            if (!_dragging && (eventData.position - _pressScreenPosition).sqrMagnitude <= DragThresholdSquared) return;
            eventData.eligibleForClick = false;
            _dragging = true;
            Vector2 now;
            if (SiliconEraDockAndHubBridge.TryGetCanvasPoint(eventData.position, eventData.pressEventCamera, out now))
                SiliconEraDockAndHubBridge.MoveDock(_initialDockPosition + now - _pressCanvasPosition);
        }

        private void FinishDrag()
        {
            if (_dragging) SiliconEraDockAndHubBridge.SaveDroppedPosition();
            _pressed = false;
            _dragging = false;
        }
    }
}
