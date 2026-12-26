using UnityEngine;
using UnityEngine.UI;
namespace Mgt2SiliconEraWorld
{
    internal static partial class NativeWorldHubWindow
    {
        private static int _onlinePage;
        private static int _onlineType;
        private const int OnlinePageSize = 8;

        private static string OnlineLabel(string zh, string en)
        {
            return OpinionEngine.CommunityCopy(zh, en);
        }

        private static void OnlineHeading(Transform parent, string value, float a, float b, TextAnchor align, bool heading, Color color)
        {
            CreateText(parent, value, 14, heading ? FontStyle.Bold : FontStyle.Normal, color, align,
                new Vector2(a, 0), new Vector2(b, 1), new Vector2(8f, 2f), new Vector2(-8f, -2f));
        }

        private static void OpenOnlineMarket()
        {
            _onlinePage = 0;
            _onlineType = 0;
            _communityFilter = 3;
            _noticeText = "";
            SetThreadNotice(null);
            RefreshUi();
        }

        private static void BuildOnlineMarket(mainScript main)
        {
            NpcOnlineMarket.Refresh(main);
            var snap = NpcOnlineMarket.GetSnapshot();
            var card = CreateLayoutCard(ColInfoBg, 80f);
            bool ready = snap != null && snap.IsAvailable;
            string caption = ready
                ? OnlineLabel("周活跃合计（按作品）", "Weekly active players by title") + "  " + snap.TotalActivePlayers.ToString("N0") +
                  "     ·     " + snap.Year + " / " + snap.Month + "   W" + snap.Week
                : OnlineLabel("当前没有可用的网游数据", "No activity data for this session");
            CreateText(card.transform, caption, 15, FontStyle.Bold, ColInfoText, TextAnchor.MiddleLeft,
                new Vector2(0f,1f), Vector2.one, new Vector2(12f,-36f), new Vector2(-10f,-4f));
            int count = 0;
            if (ready)
            {
                for (int i = 0; i < snap.Titles.Count; i++)
                    if (_onlineType == 0 || _onlineType == snap.Titles[i].BusinessModel) count++;
            }
            int pages = Mathf.Max(1, (count + OnlinePageSize - 1) / OnlinePageSize);
            _onlinePage = Mathf.Clamp(_onlinePage, 0, pages-1);
            for (int mode = 0; mode <= 2; mode++)
            {
                int choice = mode;
                bool selected = choice == _onlineType;
                CreateButton(card.transform, mode == 0 ? OnlineLabel("全部网游","All online") : mode == 1 ? "MMO" : "F2P",
                    selected ? ColBtnActive : ColBtn, selected ? Color.white : ColDark, 13, Vector2.zero, Vector2.zero,
                    new Vector2(12f + 124f * mode, 9f), new Vector2(130f + 124f * mode, 38f),
                    delegate { _onlineType = choice; _onlinePage = 0; RefreshUi(); });
            }
            CreateButton(card.transform, OnlineLabel("上一页","Previous"), ColBtn, ColDark, 13,
                Vector2.right, Vector2.right, new Vector2(-314f,9f),new Vector2(-214f,38f),
                delegate { _onlinePage--; RefreshUi(); }).interactable = _onlinePage > 0;
            CreateText(card.transform, (_onlinePage+1)+" / "+pages, 13, FontStyle.Bold, ColDark, TextAnchor.MiddleCenter,
                Vector2.right, Vector2.right, new Vector2(-214f,9f),new Vector2(-112f,38f));
            CreateButton(card.transform, OnlineLabel("下一页","Next"), ColBtn, ColDark, 13,
                Vector2.right, Vector2.right, new Vector2(-112f,9f),new Vector2(-12f,38f),
                delegate { _onlinePage++; RefreshUi(); }).interactable = _onlinePage < pages-1;
            if (count == 0)
            {
                var empty = CreateLayoutCard(ColCard, 56f);
                string reason = main.multiplayer && !ready
                    ? OnlineLabel("联机时请在房主端查看活跃榜。","View the online chart on the host.")
                    : OnlineLabel("当前没有符合条件的在运营作品。","No eligible online games in this category yet.");
                OnlineHeading(empty.transform, reason, 0, 1, TextAnchor.MiddleCenter, false, ColMuted);
                return;
            }
            var header = CreateLayoutCard(ColCard, 34f).transform;
            OnlineHeading(header, OnlineLabel("作品","Title"),0,.47f,TextAnchor.MiddleLeft,true,ColInfoText);
            OnlineHeading(header, OnlineLabel("评分","Score"),.47f,.59f,TextAnchor.MiddleRight,true,ColInfoText);
            OnlineHeading(header, OnlineLabel("周活跃估算","Est. weekly active"),.59f,.84f,TextAnchor.MiddleRight,true,ColInfoText);
            OnlineHeading(header, OnlineLabel("总份额","Overall share"),.84f,1f,TextAnchor.MiddleRight,true,ColInfoText);
            int pos = 0, first = _onlinePage * OnlinePageSize;
            for(int i=0;i<snap.Titles.Count && pos < first+OnlinePageSize;i++)
            {
                var game = snap.Titles[i];
                if (_onlineType != 0 && (int)game.BusinessModel != _onlineType) continue;
                if (pos++ < first) continue;
                var row = CreateLayoutCard(pos % 2 == 0 ? ColInfoBg : ColCard, 44f).transform;
                string name = (pos.ToString()+"   "+(game.BusinessModel == 1 ? "MMO" : "F2P")+"   "+game.Name);
                OnlineHeading(row, name,0,.47f,TextAnchor.MiddleLeft,true,ColDark);
                OnlineHeading(row, game.Review > 0 ? game.Review.ToString() : "—",.47f,.59f,TextAnchor.MiddleRight,false,ColDark);
                OnlineHeading(row, game.ActivePlayers.ToString("N0"),.59f,.84f,TextAnchor.MiddleRight,true,ColDark);
                OnlineHeading(row, game.MarketShare.ToString("P2"),.84f,1f,TextAnchor.MiddleRight,false,ColInfoText);
            }
            var footer = CreateLayoutCard(ColInfoBg,44f);
            OnlineHeading(footer.transform,OnlineLabel("仅列 NPC。合计和份额包含玩家在运营的网游，同一玩家可能在多款作品中出现。",
                "NPC titles only. Totals include player titles and count activity per game, not unique users."),
                0,1,TextAnchor.MiddleLeft,false,ColMuted);
            CreateLayoutCard(Color.clear,34f);
        }
    }
}