using System;
using System.Reflection;
using SiliconEra.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    // Harvests authentic vanilla MGT2 UGUI sprites, fonts, and audio to construct 100% native-looking windows.
    internal static class NativeThemeKit
    {
        internal static GUI_Main GuiMain;
        internal static mainScript Main;
        internal static sfxScript Sfx;
        internal static Transform UiCanvasRoot;

        internal static Font NativeFont;
        internal static Sprite WindowBgSprite;
        internal static Sprite HeaderBgSprite;
        internal static Sprite ButtonSprite;
        internal static Sprite CloseBtnSprite;
        internal static Sprite ChipIconSprite;
        internal static Sprite PcIconSprite;

        // Vanilla MGT2 visual palette (authentic metallic gray + blue gradient header + crisp dark text)
        internal static readonly Color ColWindowBg = new Color32(236, 239, 243, 255);
        internal static readonly Color ColHeaderBlue = new Color32(34, 118, 190, 255);
        internal static readonly Color ColCardBg = new Color32(248, 250, 252, 255);
        internal static readonly Color ColSubtleBg = new Color32(226, 232, 240, 255);
        internal static readonly Color ColBorder = new Color32(168, 179, 194, 255);
        internal static readonly Color ColBtnNormal = new Color32(232, 236, 241, 255);
        internal static readonly Color ColBtnActive = new Color32(41, 116, 184, 255);
        internal static readonly Color ColBtnGreen = new Color32(34, 148, 86, 255);
        internal static readonly Color ColBtnDanger = new Color32(198, 62, 62, 255);
        internal static readonly Color ColTextDark = new Color32(30, 38, 48, 255);
        internal static readonly Color ColTextMuted = new Color32(95, 108, 124, 255);
        internal static readonly Color ColGoodBg = new Color32(214, 246, 226, 255);
        internal static readonly Color ColGoodText = new Color32(14, 102, 56, 255);
        internal static readonly Color ColWarnBg = new Color32(254, 240, 200, 255);
        internal static readonly Color ColWarnText = new Color32(146, 72, 12, 255);
        internal static readonly Color ColBadBg = new Color32(253, 224, 224, 255);
        internal static readonly Color ColBadText = new Color32(168, 30, 30, 255);
        internal static readonly Color ColInfoBg = new Color32(218, 236, 254, 255);
        internal static readonly Color ColInfoText = new Color32(26, 86, 168, 255);

        private static GameObject _overlay;


        internal static void ResetUi()
        {
            CloseModal();
            if (_overlay) { _overlay.SetActive(false); UnityEngine.Object.Destroy(_overlay); }
            _overlay = null; UiCanvasRoot = null; Main = null; GuiMain = null; Sfx = null;
            NativeFont = null; WindowBgSprite = null; HeaderBgSprite = null; ButtonSprite = null;
            CloseBtnSprite = null; ChipIconSprite = null; PcIconSprite = null;
        }

        private static Transform ResolveOverlay()
        {
            if (_overlay == null)
            {
                _overlay = new GameObject("MGT2_Hardware_OverlayCanvas", typeof(RectTransform), typeof(Canvas),
                    typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = _overlay.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 1850;
                var scaler = _overlay.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                ApplyUiScale();
            }
            return _overlay.transform;
        }

        internal static void ApplyUiScale()
        {
            if (!_overlay) return;
            float scale = Mgt2HardwareSuite.HardwareUiScale.Read();
            float aspect = Mathf.Sqrt(Mathf.Max(0.001f, (Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f) * 9f / 16f));
            float fit = Mathf.Min(1920f * aspect / 1100f, 1080f / (780f * aspect));
            float effective = Mathf.Min(Mathf.Clamp(scale, 0.90f, 1.40f), fit);
            _overlay.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920f / effective, 1080f / effective);
        }

        private static float _lastScale;
        private static int _lastWidth, _lastHeight;
        private static float _nextScaleCheck;
        private static MethodInfo _markEscape;

        internal static void RefreshScaleIfChanged()
        {
            if (!_overlay || Time.unscaledTime < _nextScaleCheck) return;
            _nextScaleCheck = Time.unscaledTime + 0.5f;
            float scale = Mgt2HardwareSuite.HardwareUiScale.Read();
            if (_lastWidth == Screen.width && _lastHeight == Screen.height && Mathf.Approximately(_lastScale, scale)) return;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _lastScale = scale;
            ApplyUiScale();
        }

        internal static void MarkEscape()
        {
            try
            {
                if (_markEscape == null)
                {
                    var type = Type.GetType("Mgt2SiliconEraWorld.EscapeKeyGuard, MGT2_SiliconEraWorld");
                    if (type != null) _markEscape = type.GetMethod("MarkModConsumedEscape", BindingFlags.Public | BindingFlags.Static);
                }
                if (_markEscape != null) _markEscape.Invoke(null, null);
            }
            catch { }
        }

        internal static bool EnsureReady()
        {
            if (!Main) Main = UnityEngine.Object.FindObjectOfType<mainScript>();
            if (!GuiMain && Main) GuiMain = Main.guiMain_;
            if (!GuiMain) GuiMain = UnityEngine.Object.FindObjectOfType<GUI_Main>();
            if (!Sfx && Main) Sfx = Main.sfx_;
            if (!Sfx) Sfx = UnityEngine.Object.FindObjectOfType<sfxScript>();
            if (!GuiMain) return false;

            if (!UiCanvasRoot) UiCanvasRoot = ResolveOverlay();

            if (!NativeFont || !ButtonSprite)
            {
                if (GuiMain.uiObjects != null)
                {
                    for (int i = 0; i < GuiMain.uiObjects.Length; i++)
                    {
                        var go = GuiMain.uiObjects[i];
                        if (!go) continue;
                        var km = go.GetComponent<Menu_Dev_KonsoleMain>();
                        if (km != null) { HarvestFrom(km); break; }
                    }
                }
            }

            if (!NativeFont)
                NativeFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            NativeFont = VanillaSkinKit.FontOr(NativeFont);

            return UiCanvasRoot != null;
        }

        internal static void HarvestFrom(Menu_Dev_KonsoleMain km)
        {
            if (!km) return;
            var texts = km.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] && texts[i].font) { NativeFont = texts[i].font; break; }
            }
            var btns = km.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < btns.Length; i++)
            {
                var b = btns[i];
                if (!b || !b.image || !b.image.sprite) continue;
                var rt = b.GetComponent<RectTransform>();
                if (b.name.IndexOf("Close", StringComparison.OrdinalIgnoreCase) >= 0
                    || b.name.IndexOf("Abbrechen", StringComparison.OrdinalIgnoreCase) >= 0
                    || (rt && rt.rect.width <= 46f && rt.rect.height <= 46f && rt.rect.width >= 20f))
                {
                    if (!CloseBtnSprite) CloseBtnSprite = b.image.sprite;
                }
                else if (rt && rt.rect.width > 120f && !ButtonSprite)
                {
                    ButtonSprite = b.image.sprite;
                }
            }
            var imgs = km.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                var img = imgs[i];
                if (!img || !img.sprite) continue;
                var rt = img.rectTransform;
                if (!WindowBgSprite && rt.rect.width > 320f && rt.rect.height > 200f && img.color.a > 0.8f)
                    WindowBgSprite = img.sprite;
                if (!HeaderBgSprite && rt.rect.width > 300f && rt.rect.height >= 36f && rt.rect.height <= 80f && img.color.b > img.color.r * 1.15f)
                    HeaderBgSprite = img.sprite;
                if (!ChipIconSprite && rt.rect.width >= 24f && rt.rect.width <= 64f && rt.rect.height >= 24f && rt.rect.height <= 64f
                    && img.sprite != CloseBtnSprite && img.GetComponent<Button>() == null)
                    ChipIconSprite = img.sprite;
            }
            // Also find a PC/monitor/hardware icon from GUI_Main if available
            if (!PcIconSprite && GuiMain && GuiMain.uiSprites != null)
            {
                for (int i = 0; i < GuiMain.uiSprites.Length; i++)
                {
                    var s = GuiMain.uiSprites[i];
                    if (s && (s.name.IndexOf("PC", StringComparison.OrdinalIgnoreCase) >= 0
                        || s.name.IndexOf("Monitor", StringComparison.OrdinalIgnoreCase) >= 0
                        || s.name.IndexOf("Hardware", StringComparison.OrdinalIgnoreCase) >= 0))
                    { PcIconSprite = s; break; }
                }
            }
            if (!PcIconSprite) PcIconSprite = ChipIconSprite;
        }

        internal static void PlayClick()
        {
            VanillaSkinKit.Click();
        }

        private static bool _modalOwned;

        internal static void OpenModal()
        {
            if (!_modalOwned)
            {
                try { if (GuiMain) { GuiMain.OpenMenu(true); _modalOwned = true; } } catch { }
            }
        }

        internal static void CloseModal()
        {
            if (_modalOwned)
            {
                _modalOwned = false;
                try { if (GuiMain) GuiMain.CloseMenu(); } catch { }
            }
        }

        internal static GameObject CreateWindowShell(string objName, string title, float width, float height, UnityAction onClose, out RectTransform contentRoot)
        {
            // Fullscreen subtle dim blocker (blocks 3D world clicks just like vanilla modals)
            var root = new GameObject(objName, typeof(RectTransform), typeof(Image));
            UiPool.Place(root, UiCanvasRoot);
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            var dim = root.GetComponent<Image>();
            dim.color = new Color32(15, 23, 35, 110);

            // Outer metallic border frame
            var frame = new GameObject("WindowFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
            UiPool.Place(frame, root.transform);
            var frameRt = frame.GetComponent<RectTransform>();
            frameRt.anchorMin = frameRt.anchorMax = new Vector2(0.5f, 0.5f);
            frameRt.pivot = new Vector2(0.5f, 0.5f);
            frameRt.sizeDelta = new Vector2(width, height);
            var frameImg = frame.GetComponent<Image>();
            frameImg.sprite = VanillaSkinKit.Get("window");
            frameImg.type = Image.Type.Sliced;
            frameImg.color = ColWindowBg;
            VanillaSkinKit.Surface(frameImg, "window");
            HardwareWindowDrag.FitAndClamp(frameRt);
            var outline = frame.GetComponent<Outline>();
            outline.effectColor = new Color32(60, 74, 92, 180);
            outline.effectDistance = new Vector2(2f, -2f);

            // Authentic MGT2 Blue Header Bar
            var hdr = new GameObject("Header", typeof(RectTransform), typeof(Image));
            UiPool.Place(hdr, frame.transform);
            var hdrRt = hdr.GetComponent<RectTransform>();
            hdrRt.anchorMin = new Vector2(0f, 1f);
            hdrRt.anchorMax = new Vector2(1f, 1f);
            hdrRt.pivot = new Vector2(0.5f, 1f);
            hdrRt.offsetMin = new Vector2(6f, -54f);
            hdrRt.offsetMax = new Vector2(-6f, -6f);
            var hdrImg = hdr.GetComponent<Image>();
            hdrImg.sprite = VanillaSkinKit.Get("card");
            hdrImg.type = Image.Type.Sliced;
            hdrImg.color = ColHeaderBlue;
            VanillaSkinKit.Surface(hdrImg, "header");
            UiPool.Add<HardwareWindowDrag>(hdr).Initialize(frameRt);

            // Header title and native icon
            var titleGo = CreateText(hdr.transform, title, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            var tRt = titleGo.GetComponent<RectTransform>();
            Stretch(tRt, 18f, 0f);
            tRt.offsetMax = new Vector2(-56f, 0f);
            string icon = objName.IndexOf("Operations", StringComparison.OrdinalIgnoreCase) >= 0 ? "marketing"
                : objName.IndexOf("Esports", StringComparison.OrdinalIgnoreCase) >= 0 ? "trophy"
                : objName.IndexOf("DayOne", StringComparison.OrdinalIgnoreCase) >= 0 ? "marketing"
                : objName.IndexOf("Ai", StringComparison.OrdinalIgnoreCase) >= 0 ? "research" : "hardware";
            VanillaSkinKit.Title(titleGo.GetComponent<Text>(), icon);

            // Native Circular Close Button
            var closeGo = new GameObject("BtnClose", typeof(RectTransform), typeof(Image), typeof(Button));
            UiPool.Place(closeGo, hdr.transform);
            var cRt = closeGo.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(1f, 0.5f);
            cRt.pivot = new Vector2(1f, 0.5f);
            cRt.anchoredPosition = new Vector2(-10f, 0f);
            cRt.sizeDelta = new Vector2(34f, 34f);
            var cImg = closeGo.GetComponent<Image>();
            cImg.sprite = VanillaSkinKit.Get("close");
            cImg.color = Color.white;
            var cBtn = closeGo.GetComponent<Button>();
            cBtn.targetGraphic = cImg;
            VanillaSkinKit.StyleButton(cBtn, "close");
            cBtn.onClick.AddListener(onClose);

            // Inner Content Area
            var content = new GameObject("Content", typeof(RectTransform));
            UiPool.Place(content, frame.transform);
            contentRoot = content.GetComponent<RectTransform>();
            contentRoot.anchorMin = Vector2.zero;
            contentRoot.anchorMax = Vector2.one;
            contentRoot.offsetMin = new Vector2(14f, 14f);
            contentRoot.offsetMax = new Vector2(-14f, -62f);

            return root;
        }

        internal static void Stretch(RectTransform rt, float padX = 0f, float padY = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        internal static GameObject CreateText(Transform parent, string text, int fontSize, FontStyle style, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var go = UiPool.Get("Text", typeof(RectTransform), typeof(Text));
            UiPool.Place(go, parent);
            var t = go.GetComponent<Text>();
            t.font = NativeFont;
            UiPool.Label(t, text);
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            VanillaSkinKit.Fit(t);
            t.supportRichText = true;
            t.raycastTarget = false;
            return go;
        }

        internal static GameObject CreatePanel(Transform parent, Color bgColor, bool addOutline = true)
        {
            var go = UiPool.Get("Panel", typeof(RectTransform), typeof(Image));
            UiPool.Place(go, parent);
            var img = go.GetComponent<Image>();
            img.sprite = VanillaSkinKit.Get("card");
            img.type = Image.Type.Sliced;
            img.color = bgColor;
            VanillaSkinKit.Surface(img, "card");
            if (addOutline)
            {
                var o = UiPool.Add<Outline>(go);
                o.effectColor = new Color32(137, 163, 189, 36);
                o.effectDistance = new Vector2(1f, -1f);
            }
            return go;
        }

        internal static Button CreateButton(Transform parent, string label, Color bgColor, Color textColor, UnityAction onClick, float width = -1f, float height = 32f, int fontSize = 14)
        {
            var go = UiPool.Get("Button", typeof(RectTransform), typeof(Image), typeof(Button));
            UiPool.Place(go, parent);
            var le = UiPool.Add<LayoutElement>(go);
            le.minHeight = height;
            le.preferredHeight = height;
            if (width > 0f) { le.minWidth = width; le.preferredWidth = width; }
            else le.flexibleWidth = 1f;

            var img = go.GetComponent<Image>();
            img.sprite = VanillaSkinKit.Get("button");
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            bool arrow = label == "◀" || label == "▶";
            VanillaSkinKit.StyleButton(btn, arrow ? (label == "◀" ? "left" : "right") : "button");
            btn.onClick.AddListener(delegate { if (onClick != null) onClick(); });

            var txt = CreateText(go.transform, arrow ? "" : label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(txt.GetComponent<RectTransform>(), 3f, 0f);
            txt.GetComponent<Text>().raycastTarget = false;
            VanillaSkinKit.Fit(txt.GetComponent<Text>(), height < 30f ? 9 : 10);
            return btn;
        }

        internal static InputField CreateInputField(Transform parent, string initial, string placeholder, float width = 260f, float height = 30f)
        {
            var go = CreatePanel(parent, Color.white, true);
            go.name = "Input";
            var le = UiPool.Add<LayoutElement>(go);
            le.minHeight = height; le.preferredHeight = height;
            if (width > 0f) { le.minWidth = width; le.preferredWidth = width; }
            else le.flexibleWidth = 1f;

            var textGo = CreateText(go.transform, "", 14, FontStyle.Normal, ColTextDark, TextAnchor.MiddleLeft);
            Stretch(textGo.GetComponent<RectTransform>(), 8f, 2f);
            var phGo = CreateText(go.transform, placeholder, 13, FontStyle.Italic, ColTextMuted, TextAnchor.MiddleLeft);
            Stretch(phGo.GetComponent<RectTransform>(), 8f, 2f);

            VanillaSkinKit.Surface(go.GetComponent<Image>(), "input");
            var inp = UiPool.Add<InputField>(go);
            inp.textComponent = textGo.GetComponent<Text>();
            inp.placeholder = phGo.GetComponent<Text>();
            inp.text = initial ?? "";
            return inp;
        }

        internal static RectTransform CreateScrollView(Transform parent, out ScrollRect scrollRect)
        {
            var go = UiPool.Get("ScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            UiPool.Place(go, parent);
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0f);

            var vp = UiPool.Get("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            UiPool.Place(vp, go.transform);
            Stretch(vp.GetComponent<RectTransform>());
            vp.GetComponent<Image>().color = Color.white;
            vp.GetComponent<Mask>().showMaskGraphic = false;

            var content = UiPool.Get("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            UiPool.Place(content, vp.transform);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            if (UiPool.NeedsLayout(vlg.gameObject)) vlg.padding = new RectOffset(4, 4, 4, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect = go.GetComponent<ScrollRect>();
            scrollRect.viewport = vp.GetComponent<RectTransform>();
            scrollRect.content = crt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 36f;

            return crt;
        }

        internal static GameObject CreateBanner(Transform parent, string text, Color bg, Color fg)
        {
            var p = CreatePanel(parent, bg, false);
            var ble = UiPool.Add<LayoutElement>(p);
            ble.minHeight = 32f; ble.preferredHeight = 32f; ble.flexibleHeight = 0f;
            var hlg = UiPool.Add<HorizontalLayoutGroup>(p);
            if (UiPool.NeedsLayout(hlg.gameObject)) hlg.padding = new RectOffset(10, 10, 5, 5);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            var t = CreateText(p.transform, text, 13, FontStyle.Bold, fg, TextAnchor.MiddleLeft);
            UiPool.Add<LayoutElement>(t).minHeight = 20f;
            return p;
        }

        internal static void CreateProgressBar(Transform parent, float ratio, Color fillCol, float height = 10f)
        {
            var track = CreatePanel(parent, ColSubtleBg, false);
            var le = UiPool.Add<LayoutElement>(track);
            le.minHeight = height; le.preferredHeight = height; le.flexibleWidth = 1f;

            var fill = UiPool.Get("Fill", typeof(RectTransform), typeof(Image));
            UiPool.Place(fill, track.transform);
            var frt = fill.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            var img = fill.GetComponent<Image>();
            img.sprite = VanillaSkinKit.Get("card");
            img.type = Image.Type.Sliced;
            img.color = fillCol;
            VanillaSkinKit.Surface(img, "progress");
        }

        internal static void CreateMiniBarChart(Transform parent, int[] values, Color barCol, Color lastCol, float height = 28f)
        {
            var box = CreatePanel(parent, ColSubtleBg, false);
            var le = UiPool.Add<LayoutElement>(box);
            le.minHeight = height; le.preferredHeight = height; le.flexibleWidth = 1f;
            if (values == null || values.Length == 0) return;

            int maxV = 1;
            for (int i = 0; i < values.Length; i++) if (values[i] > maxV) maxV = values[i];

            var row = UiPool.Get("Bars", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            UiPool.Place(row, box.transform);
            Stretch(row.GetComponent<RectTransform>(), 4f, 3f);
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 2f;
            hlg.childAlignment = TextAnchor.LowerCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;

            float maxH = height - 6f;
            for (int i = 0; i < values.Length; i++)
            {
                var bar = UiPool.Get("B" + i, typeof(RectTransform), typeof(Image));
                UiPool.Place(bar, row.transform);
                var brt = bar.GetComponent<RectTransform>();
                float bh = Mathf.Max(3f, maxH * ((float)values[i] / maxV));
                brt.sizeDelta = new Vector2(0f, bh);
                bar.GetComponent<Image>().color = (i == values.Length - 1) ? lastCol : barCol;
            }
        }
    }
}
