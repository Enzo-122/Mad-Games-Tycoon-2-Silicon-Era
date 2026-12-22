using SiliconEra.UI;
using System;
using System.Globalization;
using Mgt2Industry;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    // 100% Native Unity UGUI window for Launch Planning (with Crisis PR), Online Seasons (with Ecosystem Badges & Fatigue) & Studio Collaboration.
    internal static class NativeOperationsWindow
    {
        private static GameObject _root;
        private static Func<long,string> _cashLabel;
        private static long _shownCash;
        private static ulong _lastUiKey;
        private static ulong _lastStructure;
        private static bool _hasUiKey;
        private static RectTransform _bodyParent;
        private static Text _bannerText;
        private static Text _noticeText;
        private static Button[] _tabBtns;

        private static int _tab; // 0=Launch, 1=Seasons, 2=Studios
        private static int _launchSub; // 0=Campaigns, 1=Reports
        private static int _selLaunchGame = -1, _selChannel, _selTier;
        private static int _selSeasonGame = -1, _seasonInv, _seasonPrice = 1, _seasonDur;
        private static string _notice = "";
        private static float _nextRefresh;

        internal static void ResetUi()
        {
            _cashLabel=null; _root = null; _bodyParent = null; _hasUiKey = false;
            _bannerText = null;
            _noticeText = null;
            _tabBtns = null;
        }

        internal static bool IsOpen { get { return _root != null && _root.activeSelf; } }

        internal static void Open(int initialTab)
        {
            if (!NativeThemeKit.EnsureReady()) return;
            _tab = Math.Max(0, Math.Min(2, initialTab));
            _notice = "";
            EnsureShell();
            if (!_root.activeSelf)
            {
                _root.SetActive(true);
                _root.transform.SetAsLastSibling();
                NativeThemeKit.OpenModal();
            }
            Rebuild();
        }

        internal static void Close()
        {
            if (_root != null && _root.activeSelf)
            {
                _root.SetActive(false);
                NativeThemeKit.CloseModal();
            }
        }

        internal static void Tick()
        {
            if (!IsOpen || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 1.0f;
            Rebuild();
        }

        private static void EnsureShell()
        {
            if (_root) return;
            _hasUiKey = false;
            RectTransform content;
            _root = NativeThemeKit.CreateWindowShell("NativeOperationsWindow", "发行与运营中心 · 发售策划 / 在线赛季 / 工作室协作", 980f, 720f, Close, out content);

            var vlg = UiPool.Add<VerticalLayoutGroup>(content.gameObject);
            vlg.spacing = 8f; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            var tabRow = MakeRow(content, 6f);
            var tle = UiPool.Add<LayoutElement>(tabRow);
            tle.minHeight = 34f; tle.preferredHeight = 34f; tle.flexibleHeight = 0f;
            _tabBtns = new Button[3];
            string[] names = { "发售策划", "在线赛季运营", "工作室自动协作" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                _tabBtns[i] = NativeThemeKit.CreateButton(tabRow.transform, names[i], NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate { _tab = idx; _notice = ""; Rebuild(); }, -1f, 34f, 14);
            }
            NativeThemeKit.CreateButton(tabRow.transform, "订阅首发预约", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText, delegate { HardwareNativeUiPlugin.OpenDayOne(); }, 118f, 34f, 12);
            NativeThemeKit.CreateButton(tabRow.transform, "电竞赞助", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText, delegate { HardwareNativeUiPlugin.OpenEsports(); }, 96f, 34f, 12);

            var banner = NativeThemeKit.CreateBanner(content, "正在读取发行与运营数据...", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
            _bannerText = banner.GetComponentInChildren<Text>();

            ScrollRect sr;
            _bodyParent = NativeThemeKit.CreateScrollView(content, out sr);
            var sle = UiPool.Add<LayoutElement>(sr.gameObject);
            sle.minHeight = 240f; sle.flexibleHeight = 1f;

            var foot = NativeThemeKit.CreatePanel(content, NativeThemeKit.ColCardBg, true);
            var fle = UiPool.Add<LayoutElement>(foot);
            fle.minHeight = 30f; fle.preferredHeight = 30f; fle.flexibleHeight = 0f;
            var fhlg = UiPool.Add<HorizontalLayoutGroup>(foot);
            if (UiPool.NeedsLayout(fhlg.gameObject)) fhlg.padding = new RectOffset(10, 10, 4, 4); fhlg.childControlWidth = true; fhlg.childControlHeight = true; fhlg.childForceExpandWidth = false;
            var nGo = NativeThemeKit.CreateText(foot.transform, "就绪 · 所有运营指令自动同步并随存档保存。", 12, FontStyle.Normal, NativeThemeKit.ColInfoText, TextAnchor.MiddleLeft);
            UiPool.Add<LayoutElement>(nGo).flexibleWidth = 1f;
            _noticeText = nGo.GetComponent<Text>();
            NativeThemeKit.CreateText(foot.transform, "Esc 关闭", 12, FontStyle.Normal, NativeThemeKit.ColTextMuted, TextAnchor.MiddleRight);

            _root.SetActive(false);
        }

        private static void Rebuild()
        {
            if (!_root || !_bodyParent) return;
            var key = NativeHardwareKeys.Start(3);
            key.Add(_tab); key.Add(_launchSub); key.Add(_selLaunchGame); key.Add(_selChannel); key.Add(_selTier);
            key.Add(_selSeasonGame); key.Add(_seasonInv); key.Add(_seasonPrice); key.Add(_seasonDur); key.Add(_notice);
            var cashMain=NativeThemeKit.Main;
            if (_hasUiKey && _lastUiKey == key.Value)
            {
                if(cashMain && cashMain.money!=_shownCash)
                {
                    _shownCash=cashMain.money;
                    if(_cashLabel!=null)UiPool.Label(_bannerText,_cashLabel(cashMain.money));
                }
                return;
            }
            _shownCash=cashMain?cashMain.money:0L;
            var structure = NativeHardwareKeys.Structure(3);
            structure.Add(_tab); structure.Add(_launchSub); structure.Add(_selLaunchGame); structure.Add(_selSeasonGame);
            bool sameStructure = _hasUiKey && _lastStructure == structure.Value;
            _lastStructure = structure.Value;
            _lastUiKey = key.Value; _hasUiKey = true;
            for (int i = 0; i < _tabBtns.Length; i++)
            {
                bool act = (_tab == i);
                _tabBtns[i].GetComponent<Image>().color = act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal;
                _tabBtns[i].GetComponentInChildren<Text>().color = act ? Color.white : NativeThemeKit.ColTextDark;
            }

            var snap = IndustryNativeApi.Snapshot();
            if (snap == null) { _bannerText.text = "请先进入已载入的游戏存档。"; return; }
            _cashLabel=delegate(long funds){return string.Format("{0} 年 · 现金 ${1:N0} · 赛季累计净额 {2} · 首发计划 {3} 份",
                snap.year, funds, Signed(snap.seasons.totalRevenue - snap.seasons.totalCost), snap.launch.plans.Count);};
            UiPool.Label(_bannerText,_cashLabel(snap.cash));
            if (!string.IsNullOrEmpty(_notice)) _noticeText.text = _notice;
            else if (!string.IsNullOrEmpty(snap.notice)) _noticeText.text = snap.notice;

            using (UiPool.Begin(_bodyParent, _tab * 10 + _launchSub, sameStructure))
            {
                if (_tab == 0) BuildLaunchTab(snap);
                else if (_tab == 1) BuildSeasonTab(snap);
                else BuildStudioTab(snap);
            }
        }

        private static void BuildLaunchTab(IndustrySnapshot s)
        {
            var subRow = MakeRow(_bodyParent, 6f);
            NativeThemeKit.CreateButton(subRow.transform, "安排首发宣传", _launchSub == 0 ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                _launchSub == 0 ? Color.white : NativeThemeKit.ColTextDark, delegate { _launchSub = 0; Rebuild(); }, -1f, 30f, 13);
            NativeThemeKit.CreateButton(subRow.transform, "四周复盘与危机公关 (" + s.launch.plans.Count + ")", _launchSub == 1 ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                _launchSub == 1 ? Color.white : NativeThemeKit.ColTextDark, delegate { _launchSub = 1; Rebuild(); }, -1f, 30f, 13);

            if (_launchSub == 0)
            {
                var cands = IndustryNativeApi.LaunchCandidates();
                if (cands.Length == 0)
                {
                    NativeThemeKit.CreateBanner(_bodyParent, "当前没有开发中或待发售的自研买断制作品可安排宣传。", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
                    return;
                }
                var cur = cands[0];
                for (int i = 0; i < cands.Length; i++) if (cands[i].gameId == _selLaunchGame) { cur = cands[i]; break; }
                _selLaunchGame = cur.gameId;

                var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
                var v = UiPool.Add<VerticalLayoutGroup>(card);
                if (UiPool.NeedsLayout(v.gameObject)) v.padding = new RectOffset(10, 10, 8, 8); v.spacing = 6f;
                v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true;

                var gRow = MakeRow(card.transform, 5f);
                for (int i = 0; i < Math.Min(4, cands.Length); i++)
                {
                    int gid = cands[i].gameId; bool act = gid == _selLaunchGame;
                    NativeThemeKit.CreateButton(gRow.transform, "《" + cands[i].title + "》", act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                        act ? Color.white : NativeThemeKit.ColTextDark, delegate { _selLaunchGame = gid; Rebuild(); }, -1f, 28f, 12);
                }

                string[] chNames = { "零售展示", "媒体试玩", "数字愿望单", "主播试玩" };
                var cRow = MakeRow(card.transform, 5f);
                for (int i = 0; i < chNames.Length; i++)
                {
                    int ci = i; bool act = _selChannel == ci;
                    NativeThemeKit.CreateButton(cRow.transform, chNames[ci], act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                        act ? Color.white : NativeThemeKit.ColTextDark, delegate { _selChannel = ci; Rebuild(); }, -1f, 28f, 12);
                }
                string[] tNames = { "小规模", "定向推广", "广泛推广" };
                var tRow = MakeRow(card.transform, 5f);
                for (int i = 0; i < tNames.Length; i++)
                {
                    int ti = i; bool act = _selTier == ti;
                    NativeThemeKit.CreateButton(tRow.transform, tNames[ti], act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                        act ? Color.white : NativeThemeKit.ColTextDark, delegate { _selTier = ti; Rebuild(); }, -1f, 28f, 12);
                }

                var quote = IndustryNativeApi.LaunchQuote(_selLaunchGame, _selChannel, _selTier + 1);
                if (quote == null)
                {
                    NativeThemeKit.CreateBanner(card.transform, "当前年代尚未开放此宣传渠道。", NativeThemeKit.ColWarnBg, NativeThemeKit.ColWarnText);
                    return;
                }
                NativeThemeKit.CreateText(card.transform, string.Format("费用 <b>${0:N0}</b> · 准备 {1} 周 · 预计{2} {3:N0} · 受众匹配 {4}% · 意向 {5:N0}–{6:N0}",
                    quote.cost, quote.leadWeeks, quote.audienceName, quote.audience, quote.audienceFit, quote.qualifiedLow, quote.qualifiedHigh), 13, FontStyle.Normal, NativeThemeKit.ColTextDark);
                if (_selTier == 2)
                    NativeThemeKit.CreateBanner(card.transform, "风险提示：广泛推广若发售评分低于 60 或剩余缺陷超过 15，将引发口碑反噬（第 2–4 周需求 -25%）。", NativeThemeKit.ColWarnBg, NativeThemeKit.ColWarnText);

                NativeThemeKit.CreateButton(card.transform, "委托" + quote.name + " · 支付 $" + quote.cost.ToString("N0"), NativeThemeKit.ColBtnGreen, Color.white, delegate
                {
                    if (IndustryNativeApi.SubmitLaunch(_selLaunchGame, quote.channel, quote.tier, quote.week, quote.cost))
                    { _notice = "已委托《" + cur.title + "》的" + quote.name + "宣传。"; _launchSub = 1; Rebuild(); }
                    else _noticeText.text = "委托失败，请检查现金、重复委托或发售周期。";
                }, -1f, 34f, 14);
            }
            else
            {
                if (s.launch.plans.Count == 0)
                {
                    NativeThemeKit.CreateBanner(_bodyParent, "暂无首发复盘账本，请先委托宣传。", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
                    return;
                }
                for (int i = s.launch.plans.Count - 1; i >= 0; i--)
                {
                    var plan = s.launch.plans[i];
                    var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
                    var v = UiPool.Add<VerticalLayoutGroup>(card);
                    if (UiPool.NeedsLayout(v.gameObject)) v.padding = new RectOffset(10, 10, 8, 8); v.spacing = 5f;
                    v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true;

                    long spend = 0;
                    for (int c = 0; c < plan.campaigns.Count; c++) spend += plan.campaigns[c].cost;
                    NativeThemeKit.CreateText(card.transform, string.Format("<b>《{0}》</b> · 首发宣传支出 ${1:N0} · 首周原始需求 {2:N0} · 额外需求 +{3:N0}",
                        plan.title, spend, plan.baseDemand, plan.extraDemand), 13, FontStyle.Bold, NativeThemeKit.ColTextDark);

                    if (plan.backlashTriggered)
                    {
                        if (plan.crisisPrUsed)
                            NativeThemeKit.CreateBanner(card.transform, "危机公关已生效 · 支付 $" + plan.crisisPrCost.ToString("N0") + "，剩余周需求降幅已收窄至 -10%。", NativeThemeKit.ColGoodBg, NativeThemeKit.ColGoodText);
                        else
                        {
                            long prCost = Math.Max(15000L, spend * 40 / 100);
                            NativeThemeKit.CreateBanner(card.transform, "口碑反噬 · 第 2–4 周需求 -25%；启动危机公关可将降幅减至 -10%。", NativeThemeKit.ColBadBg, NativeThemeKit.ColBadText);
                            NativeThemeKit.CreateButton(card.transform, "启动危机公关 · 支付 $" + prCost.ToString("N0"), NativeThemeKit.ColBtnActive, Color.white, delegate
                            {
                                if (IndustryNativeApi.CrisisPr(plan.gameId, plan.developerId, plan.startYear, plan.startMonth))
                                { _notice = "已启动《" + plan.title + "》危机公关！"; Rebuild(); }
                            }, 240f, 30f, 13);
                        }
                    }

                    long totU = 0, totR = 0;
                    for (int w = 0; w < plan.results.Length; w++) if (plan.results[w] != null) { totU += plan.results[w].units; totR += plan.results[w].revenue; }
                    NativeThemeKit.CreateText(card.transform, string.Format("前四周累计售出 {0:N0} 份 · 销售收入 ${1:N0}", totU, totR), 12, FontStyle.Normal, NativeThemeKit.ColTextMuted);
                }
            }
        }

        private static void BuildSeasonTab(IndustrySnapshot s)
        {
            var cands = IndustryNativeApi.SeasonCandidates();
            if (cands.Length == 0)
            {
                NativeThemeKit.CreateBanner(_bodyParent, "发行一款 MMO、免费游戏或含「在线多人游戏」的作品后即可筹备在线赛季。", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
                return;
            }
            var cur = cands[0];
            for (int i = 0; i < cands.Length; i++) if (cands[i].gameId == _selSeasonGame) { cur = cands[i]; break; }
            _selSeasonGame = cur.gameId;

            var gRow = MakeRow(_bodyParent, 5f);
            for (int i = 0; i < Math.Min(4, cands.Length); i++)
            {
                int gid = cands[i].gameId; bool act = gid == _selSeasonGame;
                NativeThemeKit.CreateButton(gRow.transform, cands[i].name, act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                    act ? Color.white : NativeThemeKit.ColTextDark, delegate { _selSeasonGame = gid; Rebuild(); }, -1f, 28f, 12);
            }

            var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var v = UiPool.Add<VerticalLayoutGroup>(card);
            if (UiPool.NeedsLayout(v.gameObject)) v.padding = new RectOffset(10, 10, 8, 8); v.spacing = 6f;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true;

            NativeThemeKit.CreateText(card.transform, string.Format("<b>{0}</b> · 可触达玩家 {1:N0} · 媒体评分 {2}", cur.name, cur.reach, cur.review), 14, FontStyle.Bold, NativeThemeKit.ColTextDark);

            // 3 Ecosystem Synergy Badges
            var ecoRow = MakeRow(card.transform, 6f);
            NativeThemeKit.CreateBanner(ecoRow.transform, cur.subscription ? "订阅目录 · 曝光 +8%" : "订阅目录 · 未加入",
                cur.subscription ? NativeThemeKit.ColGoodBg : NativeThemeKit.ColSubtleBg, cur.subscription ? NativeThemeKit.ColGoodText : NativeThemeKit.ColTextMuted);
            NativeThemeKit.CreateBanner(ecoRow.transform, cur.dayOne ? "首日订阅 · 触达 +18%" : "首日订阅 · 未加入",
                cur.dayOne ? NativeThemeKit.ColInfoBg : NativeThemeKit.ColSubtleBg, cur.dayOne ? NativeThemeKit.ColInfoText : NativeThemeKit.ColTextMuted);
            NativeThemeKit.CreateBanner(ecoRow.transform, "电竞留存 +" + (cur.esportsRetention / 10.0).ToString("0.#", CultureInfo.InvariantCulture) + " 个百分点",
                cur.esportsRetention > 0 ? NativeThemeKit.ColInfoBg : NativeThemeKit.ColSubtleBg, cur.esportsRetention > 0 ? NativeThemeKit.ColInfoText : NativeThemeKit.ColTextMuted);

            bool running = cur.history != null && cur.history.status == 1;
            if (running)
            {
                NativeThemeKit.CreateBanner(card.transform, string.Format("第 {0} 赛季进行中 · 已交付 {1}/{2} 周 · 净额 {3}",
                    cur.history.number, cur.history.completedWeeks, cur.history.duration, Signed(cur.history.revenue - cur.history.cost)), NativeThemeKit.ColGoodBg, NativeThemeKit.ColGoodText);
                NativeThemeKit.CreateButton(card.transform, "提前结束赛季（信任 -9）", NativeThemeKit.ColBtnDanger, Color.white, delegate
                {
                    if (IndustryNativeApi.SubmitSeason(cur.gameId, cur.releaseYear, cur.releaseMonth, cur.history.number, true, -1, -1, 0))
                    { _notice = "已提前结束赛季。"; Rebuild(); }
                }, 200f, 30f, 13);
            }
            else
            {
                int[] prices = { 0, 5, 10, 20 };
                string[] invLbls = { "基础 $5K/周", "标准 $18K/周", "重点 $50K/周" };
                string[] pLbls = { "免费", "$5", "$10", "$20" };
                string[] dLbls = { "4 周", "8 周" };

                var r1 = MakeRow(card.transform, 5f);
                for (int i = 0; i < 3; i++) { int idx = i; NativeThemeKit.CreateButton(r1.transform, invLbls[idx], _seasonInv == idx ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal, _seasonInv == idx ? Color.white : NativeThemeKit.ColTextDark, delegate { _seasonInv = idx; Rebuild(); }, -1f, 26f, 12); }
                var r2 = MakeRow(card.transform, 5f);
                for (int i = 0; i < 4; i++) { int idx = i; NativeThemeKit.CreateButton(r2.transform, pLbls[idx], _seasonPrice == idx ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal, _seasonPrice == idx ? Color.white : NativeThemeKit.ColTextDark, delegate { _seasonPrice = idx; Rebuild(); }, -1f, 26f, 12); }
                var r3 = MakeRow(card.transform, 5f);
                for (int i = 0; i < 2; i++) { int idx = i; NativeThemeKit.CreateButton(r3.transform, dLbls[idx], _seasonDur == idx ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal, _seasonDur == idx ? Color.white : NativeThemeKit.ColTextDark, delegate { _seasonDur = idx; Rebuild(); }, -1f, 26f, 12); }

                int dur = _seasonDur == 0 ? 4 : 8;
                var q = IndustryNativeApi.SeasonQuote(cur.gameId, _seasonInv, prices[_seasonPrice], dur);
                if (q != null)
                {
                    Color fBg = q.fatigueLevel <= 0 ? NativeThemeKit.ColGoodBg : (q.fatigueLevel == 1 ? NativeThemeKit.ColWarnBg : NativeThemeKit.ColBadBg);
                    Color fFg = q.fatigueLevel <= 0 ? NativeThemeKit.ColGoodText : (q.fatigueLevel == 1 ? NativeThemeKit.ColWarnText : NativeThemeKit.ColBadText);
                    NativeThemeKit.CreateBanner(card.transform, string.Format("疲劳 {0} 级 · 连续高价 {1} 季 · 报名 -{2}% · 信任 -{3}（免费/$5/重点投入可重置疲劳）",
                        q.fatigueLevel, q.consecutiveHighPrice, q.fatigueLevel * 12, q.fatigueLevel * 3), fBg, fFg);
                    NativeThemeKit.CreateText(card.transform, string.Format("首周估算：加入 {0:N0} · 收入 ${1:N0} · 支出 ${2:N0} · 净额 {3}",
                        q.join, q.revenue, q.cost, Signed(q.revenue - q.cost)), 13, FontStyle.Normal, NativeThemeKit.ColTextDark);

                    NativeThemeKit.CreateButton(card.transform, "公布新赛季", NativeThemeKit.ColBtnGreen, Color.white, delegate
                    {
                        int exp = cur.history == null ? 0 : cur.history.number;
                        if (IndustryNativeApi.SubmitSeason(cur.gameId, cur.releaseYear, cur.releaseMonth, exp, false, _seasonInv, prices[_seasonPrice], dur))
                        { _notice = "已公布《" + cur.name + "》新赛季！"; Rebuild(); }
                    }, 180f, 32f, 14);
                }
            }
        }

        private static void BuildStudioTab(IndustrySnapshot s)
        {
            var rooms = IndustryNativeApi.StudioRooms();
            var devRooms = new System.Collections.Generic.List<StudioRoomSnapshot>();
            var subRooms = new System.Collections.Generic.List<StudioRoomSnapshot>();
            for (int i = 0; i < rooms.Length; i++)
            {
                if (rooms[i].development) devRooms.Add(rooms[i]);
                else subRooms.Add(rooms[i]);
            }
            if (devRooms.Count == 0 || subRooms.Count == 0)
            {
                NativeThemeKit.CreateBanner(_bodyParent, "需要至少 1 间开发室和 1 间图形/音效/QA 工作室，才能配置自动协作。", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
                return;
            }
            for (int i = 0; i < subRooms.Count; i++)
            {
                var r = subRooms[i];
                var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
                var hr = UiPool.Add<HorizontalLayoutGroup>(card);
                if (UiPool.NeedsLayout(hr.gameObject)) hr.padding = new RectOffset(10, 10, 8, 8); hr.spacing = 8f; hr.childAlignment = TextAnchor.MiddleLeft;
                hr.childControlWidth = true; hr.childControlHeight = true; hr.childForceExpandWidth = false;

                bool on = r.assignment != null && r.assignment.enabled;
                int curDevId = (r.assignment != null && r.assignment.developmentId > 0) ? r.assignment.developmentId : devRooms[0].id;
                string devName = devRooms[0].name;
                int devIdx = 0;
                for (int d = 0; d < devRooms.Count; d++)
                    if (devRooms[d].id == curDevId) { devName = devRooms[d].name; devIdx = d; break; }

                var t = NativeThemeKit.CreateText(card.transform, string.Format("<b>{0}</b>（{1} · #{2}） · 目标：{3} · {4}",
                    r.name, r.kind, r.id, devName, on ? "<color=#0F6E3C>自动协作中</color>" : "未启用"), 13, FontStyle.Normal, NativeThemeKit.ColTextDark);
                UiPool.Add<LayoutElement>(t).flexibleWidth = 1f;

                if (devRooms.Count > 1)
                {
                    int nextDevId = devRooms[(devIdx + 1) % devRooms.Count].id;
                    NativeThemeKit.CreateButton(card.transform, "切换目标开发室", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
                    {
                        long budget = r.assignment != null && r.assignment.weeklyBudget > 0 ? r.assignment.weeklyBudget : 20000L;
                        IndustryNativeApi.SubmitStudio(r.id, nextDevId, on, budget, true);
                        Rebuild();
                    }, 116f, 28f, 11);
                }

                int targetDevId = curDevId;
                NativeThemeKit.CreateButton(card.transform, on ? "停用协作" : "启用自动协作", on ? NativeThemeKit.ColBtnNormal : NativeThemeKit.ColBtnGreen,
                    on ? NativeThemeKit.ColTextDark : Color.white, delegate
                    {
                        long budget = r.assignment != null && r.assignment.weeklyBudget > 0 ? r.assignment.weeklyBudget : 20000L;
                        IndustryNativeApi.SubmitStudio(r.id, targetDevId, !on, budget, true);
                        Rebuild();
                    }, 116f, 28f, 12);
            }
        }

        private static string Signed(long v) { return (v >= 0 ? "+$" : "-$") + Math.Abs(v).ToString("N0", CultureInfo.InvariantCulture); }

        private static GameObject MakeRow(Transform parent, float spacing)
        {
            var go = UiPool.Get("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            UiPool.Place(go, parent);
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            return go;
        }
    }
}
