using System;
using System.Reflection;
using System.Collections.Generic;
using SiliconEra.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2Localization
{
    // 100% Native Unity UGUI Language Picker Modal + Non-Intrusive Entry Button in Start/Options Menus.
    internal static class NativeLanguageWindow
    {
        private static GameObject _root;
        private static GameObject _fallbackCanvas;
        private static RectTransform _gridRoot;
        private static Text _titleText;
        private static Text _autoLabel;
        private static Image _autoBg;
        private static Text _syncLabel;
        private static Image _syncBg;
        private static Text _footerText;
        private static bool _modalOwned;

        private static Font _uiFont;
        private static GUI_Main _guiMain;
        private static float _nextInjectScan;
        private static float _nextEntryUpdate;
        private sealed class Entry
        {
            internal MonoBehaviour Menu;
            internal GameObject Button;
            internal Vector2 Offset;
        }
        private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>();
        private static readonly Vector3[] Corners = new Vector3[4];
        private static MethodInfo _markEscape;

        private static readonly Color32 ColHeaderBlue = new Color32(34, 118, 190, 255);
        private static readonly Color32 ColOuterFrame = new Color32(236, 240, 244, 252);
        private static readonly Color32 ColInnerCard = new Color32(252, 253, 255, 255);
        private static readonly Color32 ColBtnNormal = new Color32(226, 232, 240, 255);
        private static readonly Color32 ColBtnActive = new Color32(34, 118, 190, 255);
        private static readonly Color32 ColBtnGreen = new Color32(22, 132, 74, 255);
        private static readonly Color32 ColInk = new Color32(30, 41, 59, 255);
        private static readonly Color32 ColMuted = new Color32(100, 116, 139, 255);

        internal static bool IsOpen
        {
            get { return _root != null && _root.activeSelf; }
        }

        internal static void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        internal static void Open()
        {
            var canvas = FindSafeCanvas();
            EnsureAssets();
            if (_root == null) BuildWindow(canvas);

            _root.transform.SetParent(canvas, false);
            _root.transform.SetAsLastSibling();
            _root.SetActive(true);
            RefreshContent();

            try
            {
                if (_guiMain == null) _guiMain = UnityEngine.Object.FindObjectOfType<GUI_Main>();
                if (_guiMain != null && !_guiMain.menuOpen)
                {
                    _guiMain.OpenMenu(true);
                    _modalOwned = true;
                }
            }
            catch { }
            PlayClick();
        }

        internal static void Close()
        {
            if (_root != null) _root.SetActive(false);
            if (_modalOwned)
            {
                _modalOwned = false;
                try
                {
                    if (_guiMain != null) _guiMain.CloseMenu();
                }
                catch { }
            }
            PlayClick();
        }

        internal static void ResetForScene()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            if (_fallbackCanvas != null) UnityEngine.Object.Destroy(_fallbackCanvas);
            _root = null;
            _fallbackCanvas = null;
            _gridRoot = null;
            _titleText = _autoLabel = _syncLabel = _footerText = null;
            _autoBg = _syncBg = null;
            _modalOwned = false;
            _guiMain = null;
            Entries.Clear();
            _initialStartScanned = false;
            _nextInjectScan = _nextEntryUpdate = 0f;
        }

        private static bool _initialStartScanned;

        internal static void Tick()
        {
            if (!_initialStartScanned && Time.unscaledTime >= _nextInjectScan)
            {
                _nextInjectScan = Time.unscaledTime + 1f;
                var ms = UnityEngine.Object.FindObjectOfType<Menu_Start>();
                if (ms != null && ms.gameObject.activeInHierarchy)
                {
                    _initialStartScanned = true;
                    InjectButtonOn(ms, "MGT2_LangBtn_Start", new Vector2(-18f, -18f));
                }
            }
            if (Time.unscaledTime < _nextEntryUpdate) return;
            _nextEntryUpdate = Time.unscaledTime + 0.1f;
            foreach (var entry in Entries.Values) UpdateEntry(entry);
        }

        private static void UpdateEntry(Entry entry)
        {
            bool visible = entry.Menu != null && entry.Menu.gameObject.activeInHierarchy && !IsOpen;
            if (entry.Button == null) return;
            entry.Button.SetActive(visible);
            if (!visible) return;
            var menuRect = entry.Menu.transform as RectTransform;
            var canvasRect = _fallbackCanvas != null ? _fallbackCanvas.transform as RectTransform : null;
            if (menuRect == null || canvasRect == null) return;
            var menuCanvas = entry.Menu.GetComponentInParent<Canvas>();
            Camera camera = menuCanvas != null && menuCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? menuCanvas.worldCamera : null;
            menuRect.GetWorldCorners(Corners);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, Corners[2]);
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out local)) return;
            var rt = (RectTransform)entry.Button.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = local + entry.Offset;
            var label = entry.Button.GetComponentInChildren<Text>();
            string translated = LocalizationEngine.Translate("语言设置");
            if (label != null && label.text != translated) label.text = translated;
        }

        internal static void InjectButtonOn(MonoBehaviour menu, string objName, Vector2 offset)
        {
            if (menu == null || !menu.gameObject.activeInHierarchy) return;
            EnsureAssets();
            Transform canvas = FindSafeCanvas();
            Entry entry;
            if (!Entries.TryGetValue(objName, out entry) || entry.Button == null)
            {
                entry = new Entry();
                var go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(canvas, false);
                ((RectTransform)go.transform).sizeDelta = new Vector2(142f, 30f);
                var img = go.GetComponent<Image>();
                img.color = ColHeaderBlue;
                var btn = go.GetComponent<Button>();
                btn.targetGraphic = img;
                VanillaSkinKit.StyleButton(btn, "button", false);
                btn.onClick.AddListener(Open);
                var txt = CreateText(go.transform, "语言设置", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                txt.raycastTarget = false;
                var rt = txt.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(6f, 0f);
                rt.offsetMax = new Vector2(-6f, 0f);
                VanillaSkinKit.Fit(txt);
                entry.Button = go;
                Entries[objName] = entry;
            }
            entry.Menu = menu;
            entry.Offset = offset;
            UpdateEntry(entry);
        }

        private static Transform FindSafeCanvas()
        {
            if (_fallbackCanvas == null)
            {
                _fallbackCanvas = new GameObject("MGT2_Language_OverlayCanvas",
                    typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = _fallbackCanvas.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 1855;
                var scaler = _fallbackCanvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                ApplyLanguageScale(scaler);
            }
            return _fallbackCanvas.transform;
        }

        internal static void ApplyUiScale(float scale)
        {
            if (_fallbackCanvas == null) return;
            CanvasScaler scaler = _fallbackCanvas.GetComponent<CanvasScaler>();
            if (scaler != null) ApplyLanguageScale(scaler, scale);
        }

        private static void ApplyLanguageScale(CanvasScaler scaler)
        {
            float scale = 1.10f;
            try
            {
                Type type = Type.GetType("Mgt2SiliconEraWorld.WorldUiScale, MGT2_SiliconEraWorld");
                if (type != null)
                {
                    PropertyInfo value = type.GetProperty("Value", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (value != null) scale = Convert.ToSingle(value.GetValue(null, null));
                }
            }
            catch { }
            ApplyLanguageScale(scaler, scale);
        }

        private static void ApplyLanguageScale(CanvasScaler scaler, float scale)
        {
            // CanvasScaler uses a logarithmic blend at match = 0.5.
            float ratio = Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
            float aspect = Mathf.Sqrt(Mathf.Max(0.001f, ratio * 9f / 16f));
            float fit = Mathf.Min(1920f * aspect / 1084f, 1080f / (744f * aspect));
            float effective = Mathf.Min(Mathf.Clamp(scale, 0.90f, 1.40f), fit);
            scaler.referenceResolution = new Vector2(1920f / effective, 1080f / effective);
        }

        private static void EnsureAssets()
        {
            if (_uiFont == null)
            {
                var texts = Resources.FindObjectsOfTypeAll<Text>();
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null && texts[i].font != null)
                    {
                        _uiFont = texts[i].font;
                        break;
                    }
                }
                if (_uiFont == null)
                    _uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            _uiFont = VanillaSkinKit.FontOr(_uiFont);
        }

        private static void PlayClick() { VanillaSkinKit.Click(); }

        internal static void MarkEscape()
        {
            try
            {
                if (_markEscape == null)
                {
                    Type type = Type.GetType("Mgt2SiliconEraWorld.EscapeKeyGuard, MGT2_SiliconEraWorld");
                    if (type != null) _markEscape = type.GetMethod("MarkModConsumedEscape", BindingFlags.Public | BindingFlags.Static);
                }
                if (_markEscape != null) _markEscape.Invoke(null, null);
            }
            catch { }
        }

        private static void BuildWindow(Transform canvas)
        {
            // Fullscreen dimmed backdrop
            _root = new GameObject("MGT2_NativeLanguageModal", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster), typeof(Image));
            _root.transform.SetParent(canvas, false);
            var modalCanvas = _root.GetComponent<Canvas>();
            modalCanvas.overrideSorting = true;
            modalCanvas.sortingOrder = 1865;
            var rrt = _root.GetComponent<RectTransform>();
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = Vector2.zero;
            rrt.offsetMax = Vector2.zero;
            _root.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.48f);

            // Centered native metallic frame
            var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
            frame.transform.SetParent(_root.transform, false);
            var frt = frame.GetComponent<RectTransform>();
            frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0.5f);
            frt.pivot = new Vector2(0.5f, 0.5f);
            frt.sizeDelta = new Vector2(620f, 540f);
            var fimg = frame.GetComponent<Image>();
            fimg.color = ColOuterFrame;
            VanillaSkinKit.Surface(fimg, "window");
            LanguageWindowDrag.FitAndClamp((RectTransform)frame.transform);

            var vlg = frame.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Blue Header Bar
            var hdr = new GameObject("Header", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            hdr.transform.SetParent(frame.transform, false);
            hdr.GetComponent<LayoutElement>().preferredHeight = 40f;
            hdr.GetComponent<Image>().color = ColHeaderBlue;
            VanillaSkinKit.Surface(hdr.GetComponent<Image>(), "header");
            hdr.AddComponent<LanguageWindowDrag>().Initialize((RectTransform)frame.transform);
            var hlg = hdr.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 8, 4, 4);
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var titleArea = new GameObject("TitleArea", typeof(RectTransform), typeof(LayoutElement));
            titleArea.transform.SetParent(hdr.transform, false);
            titleArea.GetComponent<LayoutElement>().flexibleWidth = 1f;
            ((RectTransform)titleArea.transform).sizeDelta = new Vector2(480f, 32f);
            _titleText = CreateText(titleArea.transform, "语言设置 / Language Settings", 17, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            var titleRect = _titleText.rectTransform;
            titleRect.anchorMin = Vector2.zero;
            titleRect.anchorMax = Vector2.one;
            titleRect.offsetMin = titleRect.offsetMax = Vector2.zero;
            _titleText.raycastTarget = false;
            VanillaSkinKit.Title(_titleText, "settings");

            var closeBtn = CreateButton(hdr.transform, "×", new Color32(190, 48, 48, 255), Color.white, Close, 32f, 30f, 18);
            closeBtn.gameObject.name = "CloseBtn";

            // Auto-Follow Game Language Bar
            var autoBtn = CreateButton(frame.transform, "跟随游戏语言 (自动) / Follow Game Language (Auto)", ColBtnNormal, ColInk, delegate
            {
                LocalizationEngine.SetLanguage("auto", false);
            }, 0f, 38f, 14);
            _autoBg = autoBtn.GetComponent<Image>();
            _autoLabel = autoBtn.GetComponentInChildren<Text>();

            // 2-Column Grid of all 11 Languages
            var gridCard = new GameObject("LangGridCard", typeof(RectTransform), typeof(Image), typeof(GridLayoutGroup), typeof(LayoutElement));
            gridCard.transform.SetParent(frame.transform, false);
            gridCard.GetComponent<LayoutElement>().flexibleHeight = 1f;
            gridCard.GetComponent<Image>().color = ColInnerCard;
            VanillaSkinKit.Surface(gridCard.GetComponent<Image>(), "card");
            var glg = gridCard.GetComponent<GridLayoutGroup>();
            glg.padding = new RectOffset(12, 12, 12, 12);
            glg.spacing = new Vector2(10f, 8f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;
            glg.cellSize = new Vector2(282f, 46f);
            _gridRoot = gridCard.GetComponent<RectTransform>();

            // Sync Base Game Language Toggle
            var syncBtn = CreateButton(frame.transform, "", ColBtnNormal, ColInk, delegate
            {
                LocalizationEngine.SyncBaseGameLanguage = !LocalizationEngine.SyncBaseGameLanguage;
                if (LocalizationPlugin.CfgSyncBaseGame != null)
                    LocalizationPlugin.CfgSyncBaseGame.Value = LocalizationEngine.SyncBaseGameLanguage;
                else
                    RefreshContent();
            }, 0f, 34f, 13);
            _syncBg = syncBtn.GetComponent<Image>();
            _syncLabel = syncBtn.GetComponentInChildren<Text>();

            // Footer
            _footerText = CreateText(frame.transform, "", 12, FontStyle.Normal, ColMuted, TextAnchor.MiddleCenter);
            _footerText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
        }

        private static int _gridKey=-1;
        internal static void RefreshContent()
        {
            if (_root == null || !_root.activeSelf) return;

            int key=unchecked(UiPool.LanguageKey*31+(LocalizationEngine.ConfiguredLang??"").GetHashCode()+(LocalizationEngine.SyncBaseGameLanguage?1:0));
            if(_gridKey==key && _gridRoot.childCount>0)return;
            _gridKey=key;
            bool isAuto = string.Equals(LocalizationEngine.ConfiguredLang, "auto", StringComparison.OrdinalIgnoreCase);
            bool previousSuppress = LocalizationEngine.SuppressUiHook;
            LocalizationEngine.SuppressUiHook = true;
            try
            {
                _titleText.text = LocalizationEngine.Translate("语言设置") + "  ·  Language";
                _autoBg.color = isAuto ? ColBtnActive : ColBtnNormal;
                _autoLabel.color = isAuto ? Color.white : (Color)ColInk;
                _autoLabel.text = (isAuto ? "● " : "○ ") + LocalizationEngine.Translate("跟随游戏语言 (自动)");

                _syncBg.color = LocalizationEngine.SyncBaseGameLanguage ? ColBtnGreen : ColBtnNormal;
                _syncLabel.color = LocalizationEngine.SyncBaseGameLanguage ? Color.white : (Color)ColInk;
                VanillaSkinKit.ShowCheck(_syncLabel, LocalizationEngine.SyncBaseGameLanguage);
                _syncLabel.text = LocalizationEngine.Translate("同时切换游戏本体语言");

                var activeInfo = LocalizationEngine.GetInfo(LocalizationEngine.ActiveLang);
                _footerText.text = LocalizationEngine.Translate("当前生效语言") + ": " + activeInfo.NativeName
                    + " (" + activeInfo.EnglishName + ")   ·   Ctrl+Shift+L";

                using(UiPool.Begin(_gridRoot))
                {
                var langs = LocalizationEngine.SupportedLanguages;
                for (int i = 0; i < langs.Length; i++)
                {
                    var lang = langs[i];
                    bool selected = !isAuto && string.Equals(LocalizationEngine.ConfiguredLang, lang.Code, StringComparison.OrdinalIgnoreCase);
                    bool effective = string.Equals(LocalizationEngine.ActiveLang, lang.Code, StringComparison.OrdinalIgnoreCase);

                    string label = (selected ? "● " : (effective ? "◆ " : "")) + lang.NativeName + "  (" + lang.EnglishName + ")";
                    Color32 bg = selected ? ColBtnActive : (effective ? new Color32(209, 231, 250, 255) : ColBtnNormal);
                    Color fg = selected ? Color.white : (Color)ColInk;

                    string capturedCode = lang.Code;
                    CreateButton(_gridRoot, label, bg, fg, delegate
                    {
                        LocalizationEngine.SetLanguage(capturedCode, LocalizationEngine.SyncBaseGameLanguage);
                    }, 0f, 46f, 13);
                }
                }
            }
            finally
            {
                LocalizationEngine.SuppressUiHook = previousSuppress;
            }
        }

        private static Text CreateText(Transform parent, string text, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = UiPool.Get("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _uiFont;
            t.fontSize = Mathf.Max(size, 13);
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            UiPool.Label(t, text);
            return t;
        }

        private static Button CreateButton(Transform parent, string label, Color32 bg, Color fg, Action onClick, float width, float height, int fontSize)
        {
            var go = UiPool.Get("Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            if (width > 0f) le.preferredWidth = width;
            if (height > 0f) le.preferredHeight = height;

            var img = go.GetComponent<Image>();
            img.color = bg;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            bool close = label == "×";
            VanillaSkinKit.StyleButton(btn, close ? "close" : "button");
            btn.onClick.AddListener(delegate
            {
                if (onClick != null) onClick();
            });

            if (close) return btn;
            var t = CreateText(go.transform, label, fontSize, FontStyle.Bold, fg, TextAnchor.MiddleCenter);
            var trt = t.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 2f);
            trt.offsetMax = new Vector2(-8f, -2f);
            t.raycastTarget = false;
            VanillaSkinKit.Fit(t);
            return btn;
        }
    }
}
