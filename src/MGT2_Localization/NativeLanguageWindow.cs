using System;
using System.Reflection;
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
        private static Sprite _roundedSprite;
        private static GUI_Main _guiMain;
        private static sfxScript _sfx;
        private static float _nextInjectScan;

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
            _sfx = null;
        }

        private static bool _initialStartScanned;

        internal static void Tick()
        {
            // One-time startup check for Menu_Start in case it enabled before our Harmony hook attached;
            // afterwards all injection is 100% event-driven via Postfix_MenuEnable (0.000 ms/frame!).
            if (_initialStartScanned || Time.unscaledTime < _nextInjectScan) return;
            _nextInjectScan = Time.unscaledTime + 1.0f;
            var ms = UnityEngine.Object.FindObjectOfType<Menu_Start>();
            if (ms != null && ms.gameObject.activeInHierarchy)
            {
                _initialStartScanned = true;
                InjectButtonOn(ms, "MGT2_LangBtn_Start", new Vector2(-18f, -18f));
            }
        }

        internal static void InjectButtonOn(MonoBehaviour menu, string objName, Vector2 offset)
        {
            try
            {
                if (menu == null || !menu.gameObject.activeInHierarchy) return;
                for (var ancestor = menu.transform; ancestor != null; ancestor = ancestor.parent)
                {
                    if (ancestor.name == "GUI_MainButtons" || ancestor.name == "CanvasInGameMenu") return;
                }
                if (menu.transform.Find(objName) != null) return;

                EnsureAssets();
                var go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(menu.transform, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = offset;
                rt.sizeDelta = new Vector2(142f, 30f);

                var img = go.GetComponent<Image>();
                img.sprite = _roundedSprite;
                img.type = _roundedSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                img.color = ColHeaderBlue;

                var btn = go.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(delegate { Open(); });

                var txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(go.transform, false);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(6f, 0f);
                trt.offsetMax = new Vector2(-6f, 0f);

                var txt = txtGo.GetComponent<Text>();
                txt.font = _uiFont;
                txt.fontSize = 13;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = Color.white;
                txt.text = "语言设置";
            }
            catch { }
        }

        private static Transform FindSafeCanvas()
        {
            var world = GameObject.Find("MGT2_SiliconEra_OverlayCanvas");
            if (world != null && world.GetComponent<Canvas>() != null) return world.transform;

            if (_fallbackCanvas == null)
            {
                _fallbackCanvas = new GameObject("MGT2_LanguageOverlayCanvas",
                    typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = _fallbackCanvas.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 60;
                var scaler = _fallbackCanvas.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                ApplyLanguageScale(scaler);
                scaler.matchWidthOrHeight = 0.5f;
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
            if (_roundedSprite == null)
            {
                var imgs = Resources.FindObjectsOfTypeAll<Image>();
                for (int i = 0; i < imgs.Length; i++)
                {
                    if (imgs[i] != null && imgs[i].sprite != null && imgs[i].type == Image.Type.Sliced
                        && imgs[i].sprite.name.IndexOf("Window", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        _roundedSprite = imgs[i].sprite;
                        break;
                    }
                }
            }
            if (_sfx == null) _sfx = UnityEngine.Object.FindObjectOfType<sfxScript>();
        }

        private static void PlayClick()
        {
            try
            {
                if (_sfx == null) _sfx = UnityEngine.Object.FindObjectOfType<sfxScript>();
                if (_sfx != null) _sfx.PlaySound(3, true);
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
            modalCanvas.sortingOrder = 61;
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
            fimg.sprite = _roundedSprite;
            fimg.type = _roundedSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            fimg.color = ColOuterFrame;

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
            var hlg = hdr.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 8, 4, 4);
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            _titleText = CreateText(hdr.transform, "语言设置 / Language Settings", 17, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            _titleText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var closeBtn = CreateButton(hdr.transform, "×", new Color32(190, 48, 48, 255), Color.white, Close, 32f, 30f, 18);
            closeBtn.gameObject.name = "CloseBtn";

            // Auto-Follow Game Language Bar
            var autoBtn = CreateButton(frame.transform, "跟随游戏语言 (自动) / Follow Game Language (Auto)", ColBtnNormal, ColInk, delegate
            {
                LocalizationEngine.SetLanguage("auto", false);
                PlayClick();
            }, 0f, 38f, 14);
            _autoBg = autoBtn.GetComponent<Image>();
            _autoLabel = autoBtn.GetComponentInChildren<Text>();

            // 2-Column Grid of all 11 Languages
            var gridCard = new GameObject("LangGridCard", typeof(RectTransform), typeof(Image), typeof(GridLayoutGroup), typeof(LayoutElement));
            gridCard.transform.SetParent(frame.transform, false);
            gridCard.GetComponent<LayoutElement>().flexibleHeight = 1f;
            gridCard.GetComponent<Image>().color = ColInnerCard;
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
                PlayClick();
            }, 0f, 34f, 13);
            _syncBg = syncBtn.GetComponent<Image>();
            _syncLabel = syncBtn.GetComponentInChildren<Text>();

            // Footer
            _footerText = CreateText(frame.transform, "", 12, FontStyle.Normal, ColMuted, TextAnchor.MiddleCenter);
            _footerText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;
        }

        internal static void RefreshContent()
        {
            if (_root == null || !_root.activeSelf) return;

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
                _syncLabel.text = (LocalizationEngine.SyncBaseGameLanguage ? "[✓] " : "[  ] ")
                    + LocalizationEngine.Translate("同时切换游戏本体语言");

                var activeInfo = LocalizationEngine.GetInfo(LocalizationEngine.ActiveLang);
                _footerText.text = LocalizationEngine.Translate("当前生效语言") + ": " + activeInfo.NativeName
                    + " (" + activeInfo.EnglishName + ")   ·   Ctrl+Shift+L";

                // Rebuild 11 language buttons
                for (int i = _gridRoot.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.Destroy(_gridRoot.GetChild(i).gameObject);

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
                        PlayClick();
                    }, 0f, 46f, 13);
                }
            }
            finally
            {
                LocalizationEngine.SuppressUiHook = previousSuppress;
            }
        }

        private static Text CreateText(Transform parent, string text, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _uiFont;
            t.fontSize = Mathf.Max(size, 13);
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = text;
            return t;
        }

        private static Button CreateButton(Transform parent, string label, Color32 bg, Color fg, Action onClick, float width, float height, int fontSize)
        {
            var go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            if (width > 0f) le.preferredWidth = width;
            if (height > 0f) le.preferredHeight = height;

            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = _roundedSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bg;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(delegate
            {
                if (onClick != null) onClick();
            });

            var t = CreateText(go.transform, label, fontSize, FontStyle.Bold, fg, TextAnchor.MiddleCenter);
            var trt = t.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 2f);
            trt.offsetMax = new Vector2(-8f, -2f);
            return btn;
        }
    }
}
