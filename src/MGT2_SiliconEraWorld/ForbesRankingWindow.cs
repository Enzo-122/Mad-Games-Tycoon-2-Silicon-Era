using System;
using System.Collections.Generic;
using SiliconEra.UI;
using UnityEngine;
using UnityEngine.UI;


namespace Mgt2SiliconEraWorld
{
    internal static class ForbesRankingWindow
    {
        private const int PageSize = 10;
        private const int Maximum = 30;
        private static readonly Color Ink = new Color32(31,48,65,255);
        private static readonly Color Blue = new Color32(34,107,174,255);
        private static readonly Color Light = new Color32(215,229,240,255);
        private static readonly Color Surface = new Color32(236,239,243,255);
        private static readonly Color[] AssetColors = { Blue, new Color32(48,142,116,255),
            new Color32(103,117,173,255), new Color32(193,131,58,255) };
        private static RectTransform _root, _body;
        private static Text _title;
        private static bool _execs;
        private static int _page, _revision = -1, _language = -1;
        internal static bool IsOpen { get { return _root != null && _root.gameObject.activeInHierarchy; } }

        internal static void Open()
        {
            var main = SiliconEraWorldPlugin.GetMainCached();
            if (main == null || !main.officeLoaded || !NativeWorldHubWindow.EnsureThemeReady()) return;
            NativeWorldHubWindow.Close();
            FinancialDeskWindow.Close();
            NativeOptimizationWindow.Close();
            NextGenResearchWindow.Close();
            SiliconEraDockAndHubBridge.CloseQuickMenu();
            if (_root == null) Build();
            _root.SetAsLastSibling();
            _root.gameObject.SetActive(true);
            WorldWindowDragHandle.FitAndClamp(_root);
            Refresh(main);
        }

        internal static void Close()
        {
            if (_root != null) _root.gameObject.SetActive(false);
        }

        internal static void ResetUiState()
        {
            Close();


            _page = 0;
            _execs = false;
            _revision = _language = -1;
            ForbesRankingEngine.Invalidate();
        }

        internal static void Tick()
        {
            if (!IsOpen) return;
            var main = SiliconEraWorldPlugin.GetMainCached();
            if (main == null || !main.officeLoaded) { Close(); return; }
            ForbesRankingEngine.Board(main, _execs);
            if (_revision != ForbesRankingEngine.Revision || _language != UiPool.LanguageKey) Refresh(main);
        }

        private static void Build()
        {
            _root = FinancialDeskWindow.Box(SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas(),
                "MGT2_SiliconEra_Forbes", 0, 0, 1000, 676, Surface);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(.5f, .5f);
            _root.anchoredPosition = Vector2.zero;
            var head = FinancialDeskWindow.Box(_root, "Header", 0, 0, 1000, 54, Blue);
            head.gameObject.AddComponent<WorldWindowDragHandle>().Initialize(_root);
            _title = FinancialDeskWindow.Label(head, "", 22, 0, 885, 54, 22, Color.white, true);
            VanillaSkinKit.Title(_title, "money");
            var close = FinancialDeskWindow.Box(head, "Close", 952, 8, 38, 38, Blue);
            var button = close.gameObject.AddComponent<Button>();
            button.targetGraphic = close.GetComponent<Image>();
            VanillaSkinKit.StyleButton(button, "close");
            button.onClick.AddListener(Close);
            _body = new GameObject("ForbesBody", typeof(RectTransform)).GetComponent<RectTransform>();
            _body.SetParent(_root, false);
            _body.anchorMin = _body.anchorMax = _body.pivot = new Vector2(0, 1);
            _body.sizeDelta = new Vector2(1000, 622);
            _body.anchoredPosition = new Vector2(0, -54);
        }

        private static void Navigate(bool executives, int page)
        {
            _execs = executives;
            _page = Math.Max(0, page);
            Refresh(SiliconEraWorldPlugin.GetMainCached());
        }

        private static void Refresh(mainScript main)
        {
            if (main == null) return;
            IList<ForbesRankingEngine.Entry> board = ForbesRankingEngine.Board(main, _execs);
            _revision = ForbesRankingEngine.Revision;
            _language = UiPool.LanguageKey;
            int last = Math.Max(0, (Math.Min(Maximum, board.Count) - 1) / PageSize);
            _page = Math.Min(_page, last);
            UiPool.Label(_title, SplitLedger.T("福布斯全球财富榜"));
            using (UiPool.Begin(_body))
            {
                Text buttonLabel;
                FinancialDeskWindow.Control(_body, "Empire", SplitLedger.T("全球游戏与科技帝国榜"), 16, 9, 249, 34,
                    delegate { Navigate(false, 0); }, out buttonLabel).interactable = _execs;
                FinancialDeskWindow.Control(_body, "Executive", SplitLedger.T("传奇掌门人富豪榜"), 274, 9, 249, 34,
                    delegate { Navigate(true, 0); }, out buttonLabel).interactable = !_execs;
                Label(_body, _execs ? SplitLedger.T("掌门人身价按持股估算") : SplitLedger.T("榜单每游戏周更新"), 562, 9, 420, 34, 15, false);
                int rank = -1;
                for (int i = 0; i < board.Count; i++) if (board[i].IsPlayer) { rank = i; break; }
                if (rank >= 0)
                    DrawPlayer(board[rank], rank + 1, rank == 0 ? 0 : board[rank - 1].Value(_execs) - board[rank].Value(_execs));

                int first = _page * PageSize;
                decimal leader = board.Count > 0 ? board[0].Value(_execs) : 0;
                for (int i = 0; i < PageSize; i++)
                    if (first + i < board.Count) DrawRow(board[first + i], first + i + 1, 165 + i * 41, leader);

                FinancialDeskWindow.Control(_body, "Prev", "‹", 353, 582, 84, 33,
                    delegate { Navigate(_execs, _page - 1); }, out buttonLabel).interactable = _page > 0;
                Label(_body, (_page + 1) + " / " + (last + 1), 462, 582, 90, 33, 15, true);
                FinancialDeskWindow.Control(_body, "Next", "›", 563, 582, 84, 33,
                    delegate { Navigate(_execs, _page + 1); }, out buttonLabel).interactable = _page < last;
            }
        }

        private static void DrawPlayer(ForbesRankingEngine.Entry entry, int rank, decimal gap)
        {
            var card = FinancialDeskWindow.Box(_body, "Player", 16, 52, 968, 107, Light);
            Label(card, SplitLedger.F("你的排名 #{0} · 净资产 {1}", rank, Money(entry.Value(_execs))), 13, 0, 536, 35, 18, true);
            Label(card, rank == 1 ? SplitLedger.T("当前位居榜首") : SplitLedger.F("距上一名 {0}", Money(gap)), 590, 0, 355, 35, 16, false);
            string[] names = { "现金与股权", "IP 组合", "硬件与商城", "全资子公司" };
            decimal[] amounts = { entry.Liquid, entry.Intellectual, entry.Technology, entry.Subsidiaries };
            float x = 13;
            for (int i = 0; i < 4; i++)
            {
                decimal portion = entry.Total > 0 ? amounts[i] / entry.Total : 0;
                float w = 942 * (float)portion;
                if (w > 0) Bar(card, "Asset" + i, x, 42, w, 12, AssetColors[i]);
                x += w;
                string info = SplitLedger.T(names[i]) + "  " + portion.ToString("P0") + "\n" + Money(amounts[i]);
                var label = Label(card, info, 13 + i * 237, 59, 228, 44, 14, true);
                label.color = AssetColors[i];
            }
        }

        private static void DrawRow(ForbesRankingEngine.Entry entry, int rank, int y, decimal leader)
        {
            var row = FinancialDeskWindow.Box(_body, "Rank" + rank % PageSize, 16, y, 968, 38, entry.IsPlayer ? Light : Color.white);
            Label(row, "#" + rank, 12, 0, 62, 38, 16, true);
            Sprite logo = entry.Publisher == null ? null : entry.Publisher.GetLogo();
            if (logo != null)
            {
                var img = Bar(row, "PublisherLogo", 74, 4, 36, 30, Color.white);
                img.sprite = logo;
                img.preserveAspect = true;
            }
            else Label(row, entry.Name == null || entry.Name.Length == 0 ? "•" : entry.Name.Substring(0, 1), 82, 0, 28, 38, 16, true);
            Label(row, _execs ? (entry.Executive == "玩家 CEO" ? SplitLedger.T(entry.Executive) : entry.Executive) : entry.Name, 121, 0, 261, 38, 17, true);
            Label(row, _execs ? entry.Name : SplitLedger.T(entry.Role), 398, 0, 175, 38, 14, false);
            Bar(row, "RelativeTrack", 582, 14, 160, 10, Light);
            decimal relative = leader > 0 ? entry.Value(_execs) / leader : 0;
            if (relative > 0) Bar(row, "RelativeValue", 582, 14, 160 * (float)relative, 10, Blue);
            var value = Label(row, Money(entry.Value(_execs)), 752, 0, 203, 38, 16, true);
            value.alignment = TextAnchor.MiddleRight;
        }

        private static Image Bar(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rt = UiPool.Get(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            var image = rt.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(Transform parent, string text, float x, float y, float w, float h, int size, bool bold)
        { return FinancialDeskWindow.Label(parent, text, x, y, w, h, size, Ink, bold); }

        private static string Money(decimal amount) { return "$" + amount.ToString("N0"); }
    }
}


