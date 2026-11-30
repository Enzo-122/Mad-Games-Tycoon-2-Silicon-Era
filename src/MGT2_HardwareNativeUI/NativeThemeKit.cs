using System;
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

        private static Sprite _whiteRounded;

        internal static bool EnsureReady()
        {
            if (!Main) Main = UnityEngine.Object.FindObjectOfType<mainScript>();
            if (!GuiMain && Main) GuiMain = Main.guiMain_;
            if (!GuiMain) GuiMain = UnityEngine.Object.FindObjectOfType<GUI_Main>();
            if (!Sfx && Main) Sfx = Main.sfx_;
            if (!Sfx) Sfx = UnityEngine.Object.FindObjectOfType<sfxScript>();
            if (!GuiMain) return false;

            if (!UiCanvasRoot)
            {
                if (GuiMain.uiObjects != null)
                {
                    for (int i = 0; i < GuiMain.uiObjects.Length; i++)
                    {
                        var go = GuiMain.uiObjects[i];
                        if (go != null && go.transform.parent != null && go.transform.parent.GetComponentInParent<Canvas>() != null)
                        {
                            UiCanvasRoot = go.transform.parent;
                            break;
                        }
                    }
                }
                if (!UiCanvasRoot)
                {
                    var canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
                    if (canvas) UiCanvasRoot = canvas.transform;
                }
            }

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
            if (!_whiteRounded)
                _whiteRounded = CreateRoundedSprite(16, 4);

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
            try { if (Sfx) Sfx.PlaySound(3, true); } catch { }
        }

        private static bool _modalOwned;

        internal static void OpenModal()
        {
            if (!_modalOwned)
            {
                try { if (GuiMain) { GuiMain.OpenMenu(true); _modalOwned = true; } } catch { }
            }
            PlayClick();
        }

        internal static void CloseModal()
        {
            if (_modalOwned)
            {
                _modalOwned = false;
                try { if (GuiMain) GuiMain.CloseMenu(); } catch { }
            }
            PlayClick();
        }

        private static Sprite CreateRoundedSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = x < radius ? radius - x : (x >= size - radius ? x - (size - radius - 1) : 0);
                    int dy = y < radius ? radius - y : (y >= size - radius ? y - (size - radius - 1) : 0);
                    bool inside = (dx * dx + dy * dy) <= radius * radius;
                    pixels[y * size + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        internal static GameObject CreateWindowShell(string objName, string title, float width, float height, UnityAction onClose, out RectTransform contentRoot)
        {
            // Fullscreen subtle dim blocker (blocks 3D world clicks just like vanilla modals)
            var root = new GameObject(objName, typeof(RectTransform), typeof(Image));
            root.transform.SetParent(UiCanvasRoot, false);
            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            var dim = root.GetComponent<Image>();
            dim.color = new Color32(15, 23, 35, 110);

            // Outer metallic border frame
            var frame = new GameObject("WindowFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
            frame.transform.SetParent(root.transform, false);
            var frameRt = frame.GetComponent<RectTransform>();
            frameRt.anchorMin = frameRt.anchorMax = new Vector2(0.5f, 0.5f);
            frameRt.pivot = new Vector2(0.5f, 0.5f);
            frameRt.sizeDelta = new Vector2(width, height);
            var frameImg = frame.GetComponent<Image>();
            frameImg.sprite = WindowBgSprite ? WindowBgSprite : _whiteRounded;
            frameImg.type = Image.Type.Sliced;
            frameImg.color = WindowBgSprite ? Color.white : ColWindowBg;
            var outline = frame.GetComponent<Outline>();
            outline.effectColor = new Color32(60, 74, 92, 180);
            outline.effectDistance = new Vector2(2f, -2f);

            // Authentic MGT2 Blue Header Bar
            var hdr = new GameObject("Header", typeof(RectTransform), typeof(Image));
            hdr.transform.SetParent(frame.transform, false);
            var hdrRt = hdr.GetComponent<RectTransform>();
            hdrRt.anchorMin = new Vector2(0f, 1f);
            hdrRt.anchorMax = new Vector2(1f, 1f);
            hdrRt.pivot = new Vector2(0.5f, 1f);
            hdrRt.offsetMin = new Vector2(6f, -54f);
            hdrRt.offsetMax = new Vector2(-6f, -6f);
            var hdrImg = hdr.GetComponent<Image>();
            hdrImg.sprite = _whiteRounded;
            hdrImg.type = Image.Type.Sliced;
            hdrImg.color = ColHeaderBlue;

            // Left hardware icon
            if (ChipIconSprite)
            {
                var ic = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                ic.transform.SetParent(hdr.transform, false);
                var icRt = ic.GetComponent<RectTransform>();
                icRt.anchorMin = icRt.anchorMax = new Vector2(0f, 0.5f);
                icRt.pivot = new Vector2(0f, 0.5f);
                icRt.anchoredPosition = new Vector2(12f, 0f);
                icRt.sizeDelta = new Vector2(34f, 34f);
                var icImg = ic.GetComponent<Image>();
                icImg.sprite = ChipIconSprite;
                icImg.preserveAspect = true;
            }

            // Header Title
            var titleGo = CreateText(hdr.transform, title, 20, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            var tRt = titleGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0f, 0f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.offsetMin = new Vector2(ChipIconSprite ? 56f : 18f, 0f);
            tRt.offsetMax = new Vector2(-56f, 0f);
            var sh = titleGo.AddComponent<Shadow>();
            sh.effectColor = new Color32(0, 0, 0, 120);
            sh.effectDistance = new Vector2(1f, -1f);

            // Native Circular Close Button
            var closeGo = new GameObject("BtnClose", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(hdr.transform, false);
            var cRt = closeGo.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(1f, 0.5f);
            cRt.pivot = new Vector2(1f, 0.5f);
            cRt.anchoredPosition = new Vector2(-10f, 0f);
            cRt.sizeDelta = new Vector2(34f, 34f);
            var cImg = closeGo.GetComponent<Image>();
            cImg.sprite = CloseBtnSprite ? CloseBtnSprite : _whiteRounded;
            cImg.color = CloseBtnSprite ? Color.white : ColBtnDanger;
            if (!CloseBtnSprite)
            {
                var xTxt = CreateText(closeGo.transform, "×", 20, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                Stretch(xTxt.GetComponent<RectTransform>());
            }
            var cBtn = closeGo.GetComponent<Button>();
            cBtn.onClick.AddListener(onClose);

            // Inner Content Area
            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(frame.transform, false);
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
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = NativeFont;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return go;
        }

        internal static GameObject CreatePanel(Transform parent, Color bgColor, bool addOutline = true)
        {
            var go = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = _whiteRounded;
            img.type = Image.Type.Sliced;
            img.color = bgColor;
            if (addOutline)
            {
                var o = go.AddComponent<Outline>();
                o.effectColor = ColBorder;
                o.effectDistance = new Vector2(1f, -1f);
            }
            return go;
        }

        internal static Button CreateButton(Transform parent, string label, Color bgColor, Color textColor, UnityAction onClick, float width = -1f, float height = 32f, int fontSize = 14)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            if (width > 0f) { le.minWidth = width; le.preferredWidth = width; }
            else le.flexibleWidth = 1f;

            var img = go.GetComponent<Image>();
            img.sprite = ButtonSprite ? ButtonSprite : _whiteRounded;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.95f, 0.97f, 1f, 1f);
            cb.pressedColor = new Color(0.85f, 0.89f, 0.94f, 1f);
            cb.disabledColor = new Color(0.78f, 0.80f, 0.83f, 0.7f);
            btn.colors = cb;
            btn.onClick.AddListener(delegate { PlayClick(); if (onClick != null) onClick(); });

            var txt = CreateText(go.transform, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(txt.GetComponent<RectTransform>(), 6f, 2f);
            return btn;
        }

        internal static InputField CreateInputField(Transform parent, string initial, string placeholder, float width = 260f, float height = 30f)
        {
            var go = CreatePanel(parent, Color.white, true);
            go.name = "Input";
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height;
            if (width > 0f) { le.minWidth = width; le.preferredWidth = width; }
            else le.flexibleWidth = 1f;

            var textGo = CreateText(go.transform, "", 14, FontStyle.Normal, ColTextDark, TextAnchor.MiddleLeft);
            Stretch(textGo.GetComponent<RectTransform>(), 8f, 2f);
            var phGo = CreateText(go.transform, placeholder, 13, FontStyle.Italic, ColTextMuted, TextAnchor.MiddleLeft);
            Stretch(phGo.GetComponent<RectTransform>(), 8f, 2f);

            var inp = go.AddComponent<InputField>();
            inp.textComponent = textGo.GetComponent<Text>();
            inp.placeholder = phGo.GetComponent<Text>();
            inp.text = initial ?? "";
            return inp;
        }

        internal static RectTransform CreateScrollView(Transform parent, out ScrollRect scrollRect)
        {
            var go = new GameObject("ScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            go.transform.SetParent(parent, false);
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0f);

            var vp = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            vp.transform.SetParent(go.transform, false);
            Stretch(vp.GetComponent<RectTransform>());
            vp.GetComponent<Image>().color = Color.white;
            vp.GetComponent<Mask>().showMaskGraphic = false;

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(vp.transform, false);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(4, 4, 4, 8);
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
            var ble = p.AddComponent<LayoutElement>();
            ble.minHeight = 32f; ble.preferredHeight = 32f; ble.flexibleHeight = 0f;
            var hlg = p.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 5, 5);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            var t = CreateText(p.transform, text, 13, FontStyle.Bold, fg, TextAnchor.MiddleLeft);
            t.AddComponent<LayoutElement>().minHeight = 20f;
            return p;
        }

        internal static void CreateProgressBar(Transform parent, float ratio, Color fillCol, float height = 10f)
        {
            var track = CreatePanel(parent, ColSubtleBg, false);
            var le = track.AddComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height; le.flexibleWidth = 1f;

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(track.transform, false);
            var frt = fill.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;
            var img = fill.GetComponent<Image>();
            img.sprite = _whiteRounded;
            img.type = Image.Type.Sliced;
            img.color = fillCol;
        }

        internal static void CreateMiniBarChart(Transform parent, int[] values, Color barCol, Color lastCol, float height = 28f)
        {
            var box = CreatePanel(parent, ColSubtleBg, false);
            var le = box.AddComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height; le.flexibleWidth = 1f;
            if (values == null || values.Length == 0) return;

            int maxV = 1;
            for (int i = 0; i < values.Length; i++) if (values[i] > maxV) maxV = values[i];

            var row = new GameObject("Bars", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(box.transform, false);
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
                var bar = new GameObject("B" + i, typeof(RectTransform), typeof(Image));
                bar.transform.SetParent(row.transform, false);
                var brt = bar.GetComponent<RectTransform>();
                float bh = Mathf.Max(3f, maxH * ((float)values[i] / maxV));
                brt.sizeDelta = new Vector2(0f, bh);
                bar.GetComponent<Image>().color = (i == values.Length - 1) ? lastCol : barCol;
            }
        }
    }
}
