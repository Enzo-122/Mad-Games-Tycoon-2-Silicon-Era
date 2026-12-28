using System;
using UnityEngine;
using UnityEngine.UI;
using FilmEngine = Mgt2SiliconEraWorld.FilmAdaptationEngine;

namespace Mgt2SiliconEraWorld
{
    internal static partial class NativeWorldHubWindow
    {
        private static bool _filmWorkshop;
        private static int _filmIp = -1, _filmSession, _filmMedium, _filmBudget = 1, _filmRoute, _filmOpenSlot = -1;
        private static int _filmArchivePage, _filmCommunityPage;
        private static int _filmArchiveExpanded = -1, _filmCommunityExpanded = -1;
        private static int[] _filmTags = new int[5];
        private const int FilmPageSize = 4;
        private static Button _filmSubmit;
        private static GameObject _filmInsufficientFunds;
        private static long _filmCost;
        private static bool _filmEligible;
        private static int _filmFundsSession;

        private static void RefreshFilmFunds(mainScript main)
        {
            if (main == null || _activeTab != 1 || !_filmWorkshop || _filmSubmit == null ||
                _filmInsufficientFunds == null || _filmFundsSession != WorldState.SessionGeneration) return;
            bool enough = main.money >= _filmCost;
            _filmSubmit.interactable = _filmEligible && enough && OpinionEngine.CanWrite(main);
            bool show = _filmEligible && !enough;
            if (_filmInsufficientFunds.activeSelf != show) _filmInsufficientFunds.SetActive(show);
        }

        private static void ResetFilmUi()
        {
            _filmWorkshop = false;
            _filmSubmit = null;
            _filmInsufficientFunds = null;
            _filmIp = _filmOpenSlot = _filmArchiveExpanded = _filmCommunityExpanded = -1;
            _filmArchivePage = _filmCommunityPage = 0;
            Array.Clear(_filmTags, 0, _filmTags.Length);
        }

        private static long FilmUiStructureKey()
        {
            unchecked
            {
                long key = _filmWorkshop ? 1L : 0L;
                if (_activeTab == 1) key = key * 31 + BusinessAutoPilot.Revision;
                key = key * 31 + _filmOpenSlot;
                key = key * 31 + _filmArchiveExpanded;
                key = key * 31 + _filmCommunityExpanded;
                key = key * 31 + _filmArchivePage;
                key = key * 31 + _filmCommunityPage;
                foreach (FilmAdaptation film in WorldState.FilmAdaptations)
                    key = key * 31 + film.Id * 2L + (film.ReleaseYear > 0 ? 1 : 0);
                return key;
            }
        }

        private static void FilmOptions(string heading, string[] options, int picked, Action<int> apply)
        {
            var card = CreateLayoutCard(ColCard, 62f);
            CreateText(card.transform, FilmEngine.T(heading), 13, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                Vector2.up, Vector2.one, new Vector2(12f, -29f), new Vector2(-12f, -3f));
            for (int i = 0; i < options.Length; i++)
            {
                int option = i;
                bool current = i == picked;
                IpButton(card.transform, "FilmOption_" + heading + "_" + i, FilmEngine.T(options[i]),
                    current ? ColBtnActive : ColBtn, current ? Color.white : ColDark,
                    new Vector2(i / (float)options.Length, 0f), new Vector2((i + 1f) / options.Length, 0f),
                    new Vector2(10f, 5f), new Vector2(-10f, 32f), delegate { apply(option); RefreshUi(); });
            }
        }

        private static void BuildFilmWorkshop(mainScript main, gameScript ip)
        {
            if (!_filmWorkshop) return;
            BuildBusinessAutoPilot(main);
            var source = FilmEngine.FindSource(main, ip);
            int[] baseline = FilmEngine.Baseline(source);
            for (int i = 0; i < baseline.Length; i++)
                baseline[i] = Mathf.Clamp(baseline[i], 0, GameStoryEngine.Slots[i].Tags.Length - 1);
            if (_filmIp != ip.myID || _filmSession != WorldState.SessionGeneration)
            {
                _filmIp = ip.myID;
                if (_filmSession != WorldState.SessionGeneration)
                {
                    _filmMedium = BusinessAutoPilot.Medium;
                    _filmBudget = BusinessAutoPilot.Budget;
                    _filmRoute = BusinessAutoPilot.Route;
                }
                _filmSession = WorldState.SessionGeneration;
                _filmOpenSlot = -1;
                _filmTags = (int[])baseline.Clone();
            }

            AddSectionTitle(FilmEngine.T("IP 影视动画改编工坊"));
            string sourceText = source.Story == null ? FilmEngine.T("原作暂无剧情编年史，可以直接设计五槽剧本。") :
                FilmEngine.F("原作剧情基准 · 《{0}》\n{1}", source.Game.GetNameSimple(), FilmEngine.TagsSummary(baseline));
            FilmTextCard(sourceText, ColInfoBg, ColDark);
            FilmOptions("改编媒介", FilmEngine.Media, _filmMedium, delegate(int i) { _filmMedium = i; });
            FilmOptions("制片投入", FilmEngine.Budgets, _filmBudget, delegate(int i) { _filmBudget = i; });
            FilmOptions("改编路线", FilmEngine.Routes, _filmRoute, delegate(int i) { _filmRoute = i; });
            for (int i = 0; i < _filmTags.Length; i++) FilmTagSlot(main, baseline, i);

            var preview = FilmEngine.Evaluate(main, source, _filmMedium, _filmBudget, _filmRoute, _filmTags);
            string numbers = FilmEngine.F("忠实度 {0}/100 · 题材协同 {1}/100 · 话题度 {2}/100 · 翻车风险 {3}/100",
                preview.Fidelity, preview.Harmony, preview.Buzz, preview.Risk);
            string assessment = FilmEngine.T(preview.Risk >= 55 ? "原作调性冲突或制片难度偏高，口碑可能两极分化。" :
                (preview.Fidelity >= 80 ? "剧本保留了原作重点，原作粉丝更容易接受。" : "新设定有破圈空间，原作粉丝会关注改写幅度。"));
            string heading = FilmEngine.T(ExactPreview ? "实时制片数值预览" : "创意总监手记");
            FilmTextCard(heading + "\n" + (ExactPreview ? numbers : assessment + "\n" + numbers), preview.Risk >= 55 ? ColWarnBg : ColInfoBg, ColDark);
            FilmTextCard(FilmEngine.F("联合出品 · 制片 {0} 周 · 出资 {1} · 上映后分账 12 周",
                FilmEngine.Durations[_filmMedium], FilmMoney(main, preview.Cost)), ColCard, ColDark);
            string reason;
            _filmEligible = FilmEngine.CanStart(main, ip, out reason);
            _filmCost = preview.Cost;
            _filmFundsSession = WorldState.SessionGeneration;
            if (!_filmEligible) FilmTextCard(FilmEngine.T(reason), ColWarnBg, ColWarnText);
            _filmInsufficientFunds = FilmTextCard(FilmEngine.T("资金不足，无法支付制片出资。"), ColWarnBg, ColWarnText);
            var footer = CreateLayoutCard(ColCard, 45f);
            var restore = IpButton(footer.transform, "FilmOriginalTags", FilmEngine.T("恢复原作标签"), ColBtn, ColDark,
                Vector2.zero, new Vector2(.48f, 1f), new Vector2(10f, 5f), new Vector2(-10f, -5f),
                delegate { _filmTags = (int[])baseline.Clone(); RefreshUi(); });
            restore.interactable = source.Story != null;
            _filmSubmit = IpButton(footer.transform, "FilmStart", FilmEngine.T("确认制片立项"), ColBtnGreen, Color.white,
                new Vector2(.49f, 0f), Vector2.one, new Vector2(10f, 5f), new Vector2(-10f, -5f), delegate
                {
                    FilmAdaptation film;
                    string message;
                    if (FilmEngine.Start(main, ip, _filmMedium, _filmBudget, _filmRoute, _filmTags, out film, out message))
                    {
                        _filmWorkshop = false;
                        _filmArchivePage = 0;
                        _filmArchiveExpanded = film.Id;
                    }
                    _noticeText = FilmEngine.T(message);
                    RefreshUi();
                });
            RefreshFilmFunds(main);
        }

        private static void FilmTagSlot(mainScript main, int[] baseline, int index)
        {
            var slot = GameStoryEngine.Slots[index];
            bool expanded = index == _filmOpenSlot;
            float height = expanded ? 39f + Mathf.Ceil(slot.Tags.Length / 4f) * 30f : 37f;
            var card = CreateLayoutCard(ColCard, height);
            IpButton(card.transform, "FilmTagSlot_" + index, (expanded ? "▼ " : "▶ ") +
                FilmEngine.T(slot.Name) + " · " + FilmEngine.T(slot.Tags[_filmTags[index]].Label),
                ColBtn, ColDark, Vector2.up, Vector2.one, new Vector2(10f, -34f), new Vector2(-10f, -3f),
                delegate { _filmOpenSlot = expanded ? -1 : index; RefreshUi(); });
            if (!expanded) return;
            for (int i = 0; i < slot.Tags.Length; i++)
            {
                int tag = i;
                bool ahead;
                bool unlocked = GameStoryEngine.IsTagUnlocked(main, index, i, out ahead) || baseline[index] == i;
                bool current = i == _filmTags[index];
                string label = FilmEngine.T(slot.Tags[i].Label);
                if (!unlocked) label += " (" + slot.Tags[i].UnlockYear + ")";
                else if (ahead) label = "★ " + label;
                float top = -38f - (i / 4) * 30f;
                var button = IpButton(card.transform, "FilmTag_" + index + "_" + i, label,
                    current ? ColBtnActive : ColBtn, current ? Color.white : ColDark,
                    new Vector2((i % 4) / 4f, 1f), new Vector2((i % 4 + 1) / 4f, 1f),
                    new Vector2(10f, top - 27f), new Vector2(-10f, top),
                    delegate { _filmTags[index] = tag; RefreshUi(); });
                button.interactable = unlocked;
            }
        }

        private static string FilmMoney(mainScript main, long amount) { return main.GetMoney(amount, true).Replace("\r", "").Replace("\n", " "); }

        private static GameObject FilmTextCard(string value, Color bg, Color fg)
        {
            var card = CreateLayoutCard(bg, 28f);
            float height = FlowText(card.transform, FilmPlain(value), 13, FontStyle.Normal, fg, 8f) + 8f;
            var layout = card.GetComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = height;
            return card;
        }

        private static string FilmPlain(string value)
        {
            return value.Replace('<', '‹').Replace('>', '›');
        }

        private static string FilmStatus(FilmAdaptation film)
        {
            if (film.ReleaseYear > 0)
                return film.GrossWeeks >= 12 ? FilmEngine.T("分账已结束") :
                    FilmEngine.F("正式上映 · 分账 {0}/12 周", film.GrossWeeks);
            int elapsed = FilmEngine.Durations[film.Medium] - film.ProductionLeft;
            string stage = elapsed < 4 ? "剧本打磨" : (film.ProductionLeft <= 4 ? "后期宣发" :
                (film.Medium == 0 ? "作画与配音" : "拍摄"));
            return FilmEngine.F("{0} · 剩余 {1} 周", FilmEngine.T(stage), film.ProductionLeft);
        }

        private static void BuildFilmArchive(mainScript main, bool community)
        {
            int count = 0;
            foreach (var film in WorldState.FilmAdaptations)
                if (!community || film.ReleaseYear > 0) count++;
            if (count == 0) return;
            int pages = (count + FilmPageSize - 1) / FilmPageSize;
            int page = Mathf.Clamp(community ? _filmCommunityPage : _filmArchivePage, 0, pages - 1);
            int expanded = community ? _filmCommunityExpanded : _filmArchiveExpanded;
            AddSectionTitle(FilmEngine.T(community ? "影视深度影评" : "影视制片与上映档案"));
            if (pages > 1)
            {
                var pager = CreateLayoutCard(ColCard, 36f);
                var previous = IpButton(pager.transform, "FilmPrevious", "◀", ColBtn, ColDark, Vector2.zero, new Vector2(.24f, 1f),
                    new Vector2(10f, 3f), new Vector2(-10f, -3f), delegate { FilmPage(community, page - 1); });
                var next = IpButton(pager.transform, "FilmNext", "▶", ColBtn, ColDark, new Vector2(.76f, 0f), Vector2.one,
                    new Vector2(10f, 3f), new Vector2(-10f, -3f), delegate { FilmPage(community, page + 1); });
                previous.interactable = page > 0;
                next.interactable = page + 1 < pages;
                CreateText(pager.transform, (page + 1) + " / " + pages, 13, FontStyle.Bold, ColDark, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(10f, 3f), new Vector2(-10f, -3f));
            }
            int index = 0;
            foreach (var film in WorldState.FilmAdaptations)
            {
                if (community && film.ReleaseYear == 0) continue;
                if (index++ < page * FilmPageSize) continue;
                if (index > (page + 1) * FilmPageSize) break;
                BuildFilmCard(main, film, community, expanded == film.Id);
            }
        }

        private static void FilmPage(bool community, int page)
        {
            if (community) { _filmCommunityPage = page; _filmCommunityExpanded = -1; }
            else { _filmArchivePage = page; _filmArchiveExpanded = -1; }
            RefreshUi();
        }

        private static void BuildFilmCard(mainScript main, FilmAdaptation film, bool community, bool expanded)
        {
            var card = CreateLayoutCard(ColCard, 34f);
            string title = FilmPlain(film.IpName) + " · " + FilmEngine.T(FilmEngine.Media[film.Medium]) + " · " + FilmStatus(film);
            IpButton(card.transform, "FilmArchive_" + film.Id, (expanded ? "▼ " : "▶ ") + title,
                ColBtn, ColDark, Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f), delegate
                {
                    if (community) _filmCommunityExpanded = expanded ? -1 : film.Id;
                    else _filmArchiveExpanded = expanded ? -1 : film.Id;
                    RefreshUi();
                });
            if (!expanded) return;
            FilmTextCard(FilmEngine.F("《{0}》 · {1} · {2}\n剧本标签：{3}\n忠实度 {4}/100 · 制片出资 {5}",
                film.SourceName, FilmEngine.T(FilmEngine.Budgets[film.Budget]), FilmEngine.T(FilmEngine.Routes[film.Route]),
                FilmEngine.TagsSummary(film.Tags), film.Fidelity, FilmMoney(main, film.Contribution)), ColCard, ColDark);
            if (film.ReleaseYear == 0) return;
            FilmTextCard(FilmEngine.F("媒体 {0}/100 · 观众 {1}/100 · 累计分账 {2}\nIP 声望 {3:+0;-0;0} · 粉丝 {4:+0;-0;0} · 原作销量 {5:+0;-0;0}%（剩余 {6} 周）",
                film.MediaScore, film.AudienceScore, FilmMoney(main, film.Revenue), film.PrestigeDelta, film.FansDelta,
                film.SalesPercent, Mathf.Max(0, 8 - film.GrossWeeks)), ColCard, ColDark);
            bool live = film.FromLlm && string.Equals(film.ReviewLanguage, AiReviewEngine.DetectActiveLang(), StringComparison.OrdinalIgnoreCase);
            AddSectionTitle(FilmEngine.T(live ? "实时 AI 深度影评" : "离线深度影评"));
            string[] reviews = live ? film.Reviews : AiReviewEngine.BuildOfflineFilmReviews(film);
            for (int i = 0; i < reviews.Length; i++)
                FilmTextCard(FilmEngine.T(AiReviewEngine.FilmReviewVoices[i]) + "\n" + reviews[i], ColCard, ColDark);
        }
    }
}
