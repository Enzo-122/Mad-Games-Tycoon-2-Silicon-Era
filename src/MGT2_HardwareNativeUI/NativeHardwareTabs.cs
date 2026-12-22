using SiliconEra.UI;
using System;
using System.Globalization;
using Mgt2Industry;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    // 100% Native Unity UGUI right-edge hardware sales & R&D dock (matching vanilla konsoleTab visual language).
    internal static class NativeHardwareTabs
    {
        private static GameObject _dockRoot;
        private static RectTransform _cardsParent;
        private static Text _headerText;
        private static Text _toggleText;
        private static GameObject _cardsScroll;
        private static bool _collapsed;
        private static float _nextRefresh;
        private static ulong _lastSignature;
        private static bool _hasSignature;
        private static bool _hasCards;
        private static ulong _lastStructure;

        internal static void ResetUi()
        {
            _dockRoot = null; _cardsParent = null; _headerText = null; _toggleText = null;
            _cardsScroll = null; _hasSignature = false; _hasCards = false; _nextRefresh = 0f;
        }

        internal static void Tick()
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 0.5f;
            var ind = IndustryPlugin.Instance;
            if (!ind || !NativeThemeKit.EnsureReady() || !NativeThemeKit.Main || !NativeThemeKit.Main.officeLoaded
                || HardwareNativeUiPlugin.AnyModalOpen)
            {
                if (_dockRoot && _dockRoot.activeSelf) _dockRoot.SetActive(false);
                return;
            }

            ulong key = NativeHardwareKeys.Start(6).Value;
            if (_hasSignature && _lastSignature == key)
            {
                if (_hasCards && _dockRoot && !_dockRoot.activeSelf) _dockRoot.SetActive(true);
                return;
            }
            var items = HardwareCatalog.ReadLocal();
            int activeCount = 0;
            for (int i = 0; i < items.Length; i++)
            {
                var it = items[i];
                if (it == null) continue;
                bool dev = it.DevPointsTotal > 0f && it.DevPointsDone < it.DevPointsTotal;
                var h = it.WeeklySalesHistory;
                int lw = h != null && h.Length > 0 ? h[h.Length - 1] : 0;
                if (dev || it.UnitsSold > 0 || lw > 0 || it.PlatformId > 0) activeCount++;
            }
            ulong structure = NativeHardwareKeys.Structure(6).Value;
            bool sameStructure = _hasSignature && _lastStructure == structure;
            _lastStructure = structure; _hasCards = activeCount > 0;
            _lastSignature = key; _hasSignature = true;
            if (activeCount == 0)
            {
                if (_dockRoot && _dockRoot.activeSelf) _dockRoot.SetActive(false);
                return;
            }
            EnsureDock();
            if (_hasCards && _dockRoot && !_dockRoot.activeSelf) _dockRoot.SetActive(true);
            UiPool.Label(_headerText, "自研硬件 · " + activeCount + " 款");
            UiPool.Label(_toggleText, _collapsed ? "展开" : "收起");
            if (_cardsScroll.activeSelf == _collapsed) _cardsScroll.SetActive(!_collapsed);
            RebuildCards(items, sameStructure);
        }
        private static void EnsureDock()
        {
            if (_dockRoot) return;

            _dockRoot = new GameObject("NativeHardwareSalesDock", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            UiPool.Place(_dockRoot, NativeThemeKit.UiCanvasRoot);
            var rt = _dockRoot.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            // Dock cleanly to the LEFT of vanilla MGT2's right-edge gameTab/konsoleTab column so they never overlap!
            rt.anchoredPosition = new Vector2(-318f, -64f);
            rt.sizeDelta = new Vector2(232f, 0f);

            var vlg = _dockRoot.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = _dockRoot.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Vanilla blue header bar
            var hdr = NativeThemeKit.CreatePanel(_dockRoot.transform, NativeThemeKit.ColHeaderBlue, true);
            UiPool.Add<LayoutElement>(hdr).preferredHeight = 28f;
            var hlg = UiPool.Add<HorizontalLayoutGroup>(hdr);
            if (UiPool.NeedsLayout(hlg.gameObject)) hlg.padding = new RectOffset(8, 6, 3, 3);
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var titleGo = NativeThemeKit.CreateText(hdr.transform, "自研硬件", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            UiPool.Add<LayoutElement>(titleGo).flexibleWidth = 1f;
            _headerText = titleGo.GetComponent<Text>();

            var togBtn = NativeThemeKit.CreateButton(hdr.transform, "收起", new Color32(24, 86, 146, 255), Color.white, delegate
            {
                _collapsed = !_collapsed;
                _cardsScroll.SetActive(!_collapsed);
                _toggleText.text = _collapsed ? "展开" : "收起";
            }, 44f, 22f, 11);
            _toggleText = togBtn.GetComponentInChildren<Text>();

            // Cards container
            _cardsScroll = new GameObject("CardsContainer", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            UiPool.Place(_cardsScroll, _dockRoot.transform);
            var cvlg = _cardsScroll.GetComponent<VerticalLayoutGroup>();
            cvlg.spacing = 5f;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;
            _cardsScroll.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _cardsParent = _cardsScroll.GetComponent<RectTransform>();
        }

        private static void RebuildCards(HardwareProductInfo[] items, bool sameStructure)
        {
            using (UiPool.Begin(_cardsParent, 0, sameStructure))
            {
                int shown = 0;
                for (int i = 0; i < items.Length && shown < 5; i++)
                {
                    var it = items[i];
                    if (it == null) continue;
                    bool dev = it.DevPointsTotal > 0f && it.DevPointsDone < it.DevPointsTotal;
                    var h = it.WeeklySalesHistory;
                    int lw = (h != null && h.Length > 0) ? h[h.Length - 1] : 0;
                    if (!dev && it.UnitsSold <= 0 && lw <= 0 && it.PlatformId <= 0) continue;
                    shown++;
                    BuildCard(it, dev, lw);
                }
            }
        }

        private static void BuildCard(HardwareProductInfo it, bool dev, int lastWeek)
        {
            bool isLaptop = it.Category == "laptop";
            bool isCompute = it.Category == "compute";

            var card = NativeThemeKit.CreatePanel(_cardsParent, NativeThemeKit.ColCardBg, true);
            var btn = UiPool.Add<Button>(card);
            btn.targetGraphic = card.GetComponent<Image>();
            VanillaSkinKit.StyleButton(btn);
            card.GetComponent<Image>().color = NativeThemeKit.ColCardBg;
            btn.onClick.AddListener(delegate
            {
                if (isLaptop) HardwareNativeUiPlugin.OpenLaptopProducts();
                else HardwareNativeUiPlugin.OpenGpuProducts();
            });

            var vlg = UiPool.Add<VerticalLayoutGroup>(card);
            if (UiPool.NeedsLayout(vlg.gameObject)) vlg.padding = new RectOffset(8, 8, 6, 6);
            vlg.spacing = 4f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Top row: category badge + name
            var top = UiPool.Get("Top", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            UiPool.Place(top, card.transform);
            var thlg = top.GetComponent<HorizontalLayoutGroup>();
            thlg.spacing = 5f;
            thlg.childAlignment = TextAnchor.MiddleLeft;
            thlg.childControlWidth = true;
            thlg.childControlHeight = true;
            thlg.childForceExpandWidth = false;

            Sprite cardIcon = isLaptop ? LaptopShellAssets.GetSpriteForLaptop(it.PlatformId, it.Name) : GpuShellAssets.GetSpriteForGpu(it.Name, isCompute);
            if (cardIcon != null)
            {
                var ic = UiPool.Get("HwIcon", typeof(RectTransform), typeof(Image));
                UiPool.Place(ic, top.transform);
                var ile = UiPool.Add<LayoutElement>(ic);
                ile.minWidth = 26f; ile.preferredWidth = 26f; ile.minHeight = 26f; ile.preferredHeight = 26f;
                var iImg = ic.GetComponent<Image>();
                iImg.sprite = cardIcon; iImg.preserveAspect = true;
            }

            Color pBg = isLaptop ? NativeThemeKit.ColGoodBg : (isCompute ? (Color)new Color32(226, 230, 255, 255) : NativeThemeKit.ColInfoBg);
            Color pFg = isLaptop ? NativeThemeKit.ColGoodText : (isCompute ? (Color)new Color32(55, 48, 163, 255) : NativeThemeKit.ColInfoText);
            string tag = dev ? (isLaptop ? "笔记本研发" : (isCompute ? "算力研发" : "显卡研发"))
                : (isLaptop ? "笔记本·PC" : (isCompute ? "算力显卡" : "游戏显卡"));

            var badge = NativeThemeKit.CreatePanel(top.transform, pBg, false);
            var bl = UiPool.Add<HorizontalLayoutGroup>(badge);
            if (UiPool.NeedsLayout(bl.gameObject)) bl.padding = new RectOffset(5, 5, 1, 1);
            NativeThemeKit.CreateText(badge.transform, tag, 10, FontStyle.Bold, pFg, TextAnchor.MiddleCenter);

            var nm = NativeThemeKit.CreateText(top.transform, it.Name ?? "硬件", 12, FontStyle.Bold, NativeThemeKit.ColTextDark, TextAnchor.MiddleLeft);
            UiPool.Add<LayoutElement>(nm).flexibleWidth = 1f;

            if (dev)
            {
                float ratio = it.DevPointsTotal > 0.001f ? Mathf.Clamp01(it.DevPointsDone / it.DevPointsTotal) : 0f;
                NativeThemeKit.CreateProgressBar(card.transform, ratio, NativeThemeKit.ColHeaderBlue, 9f);

                var row = UiPool.Get("Info", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                UiPool.Place(row, card.transform);
                var rh = row.GetComponent<HorizontalLayoutGroup>();
                rh.childControlWidth = true; rh.childControlHeight = true; rh.childForceExpandWidth = false;
                var r1 = NativeThemeKit.CreateText(row.transform, "硬件室 #" + it.RoomId, 11, FontStyle.Normal, NativeThemeKit.ColTextMuted, TextAnchor.MiddleLeft);
                UiPool.Add<LayoutElement>(r1).flexibleWidth = 1f;
                NativeThemeKit.CreateText(row.transform, Mathf.RoundToInt(ratio * 100f) + "% (" + it.DevPointsDone.ToString("0.#") + "/" + it.DevPointsTotal.ToString("0.#") + ")",
                    11, FontStyle.Bold, NativeThemeKit.ColTextDark, TextAnchor.MiddleRight);

                if (!string.IsNullOrEmpty(it.PauseReason))
                    NativeThemeKit.CreateBanner(card.transform, "暂停：" + it.PauseReason, NativeThemeKit.ColBadBg, NativeThemeKit.ColBadText);
            }
            else
            {
                NativeThemeKit.CreateMiniBarChart(card.transform, it.WeeklySalesHistory, new Color32(96, 165, 250, 240), NativeThemeKit.ColHeaderBlue, 26f);

                var row = UiPool.Get("Sales", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                UiPool.Place(row, card.transform);
                var rh = row.GetComponent<HorizontalLayoutGroup>();
                rh.childControlWidth = true; rh.childControlHeight = true; rh.childForceExpandWidth = false;
                var s1 = NativeThemeKit.CreateText(row.transform, "本周 +" + Compact(lastWeek), 11, FontStyle.Bold, NativeThemeKit.ColTextDark, TextAnchor.MiddleLeft);
                UiPool.Add<LayoutElement>(s1).flexibleWidth = 1f;
                NativeThemeKit.CreateText(row.transform, "累计 " + Compact(it.UnitsSold), 11, FontStyle.Normal, NativeThemeKit.ColTextMuted, TextAnchor.MiddleRight);

                if (isLaptop && it.PlatformId > 0)
                {
                    int gc = LaptopPlatforms.GetGames(it.PlatformId).Length;
                    NativeThemeKit.CreateText(card.transform, "PC 平台 · 已登陆游戏 " + gc + " 款", 11, FontStyle.Bold, NativeThemeKit.ColGoodText, TextAnchor.MiddleLeft);
                }
            }
        }

        private static string Compact(long v)
        {
            if (v >= 1000000L) return (v / 1000000.0).ToString("0.##", CultureInfo.InvariantCulture) + "M";
            if (v >= 10000L) return (v / 1000.0).ToString("0.#", CultureInfo.InvariantCulture) + "K";
            return v.ToString("N0", CultureInfo.InvariantCulture);
        }
    }
}
