using System;
using System.Collections.Generic;
using SiliconEra.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    internal static class CopycatUi
    {
        private const int PerPage = 6;
        private const int Width = 940;
        private const int Height = 640;
        private static readonly Color Ink = new Color32(31, 48, 65, 255);
        private static readonly Color Muted = new Color32(74, 96, 113, 255);
        private static readonly Color Blue = new Color32(34, 107, 174, 255);
        private static readonly Color Surface = new Color32(236, 239, 243, 255);
        private static readonly int[] Years = { 0, 5, 10, 20 };
        private static readonly int[] Scores = { 0, 70, 80, 90 };
        private static readonly long[] Sales = { 0, 10000, 100000, 1000000 };
        private static readonly List<gameScript> Targets = new List<gameScript>();
        private static RectTransform _root, _body;
        private static Text _title;
        private static Menu_DevGame _menu;
        private static int _year, _score, _sales, _page, _selected = -1;
        private static bool _buyResearch, _hasDrawn;
        private static float _nextRefresh;
        private static long _structureKey, _displayKey;
        private static string _notice = "";

        internal static bool IsOpen { get { return _root && _root.gameObject.activeInHierarchy; } }

        internal static void Inject(Menu_DevGame menu)
        {
            if (!menu) return;
            CopycatEngine.ClearDraft(menu, false);
            if (menu == _menu) Close();
            SiliconEraDockAndHubBridge.InjectNativeEntry(menu.transform, "SE_Copycat", "拆解借鉴 / 抄袭爆款",
                delegate { Open(menu); }, new Vector2(-508f, -34f));
        }

        private static string T(string zh, string en) { return CopycatEngine.Text(zh, en); }
        private static string F(string zh, string en, params object[] objects) { return string.Format(T(zh, en), objects); }

        internal static void Close()
        {
            if (_root) _root.gameObject.SetActive(false);
            _menu = null;
            Targets.Clear();
        }

        internal static void Reset()
        {
            Close();
            _year = _score = _sales = _page = 0;
            _selected = -1;
            _buyResearch = false;
            _hasDrawn = false;
            _notice = "";
        }

        private static void Open(Menu_DevGame menu)
        {
            mainScript main = CopycatEngine.DesignMain(menu);
            if (!main || !main.officeLoaded || !CopycatEngine.Enabled || !NativeWorldHubWindow.EnsureThemeReady()) return;
            NativeWorldHubWindow.Close();
            FinancialDeskWindow.Close();
            ForbesRankingWindow.Close();
            NativeOptimizationWindow.Close();
            NextGenResearchWindow.Close();
            SiliconEraDockAndHubBridge.CloseQuickMenu();
            _menu = menu;
            _notice = "";
            if (!_root) Build();
            _root.SetAsLastSibling();
            _root.gameObject.SetActive(true);
            WorldWindowDragHandle.FitAndClamp(_root);
            Refresh(main);
        }

        internal static void Tick()
        {
            if (!IsOpen) return;
            mainScript main = CopycatEngine.DesignMain(_menu);
            if (!main || !main.officeLoaded || !_menu.gameObject.activeInHierarchy || !CopycatEngine.Enabled ||
                NativeWorldHubWindow.IsOpen || NativeOptimizationWindow.IsOpen || NextGenResearchWindow.IsOpen)
            {
                Close();
                return;
            }
            WorldWindowDragHandle.FitAndClamp(_root);
            if (Time.unscaledTime < _nextRefresh) return;
            Refresh(main);
        }

        private static void Build()
        {
            _root = FinancialDeskWindow.Box(SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas(),
                "MGT2_SiliconEra_Copycat", 0, 0, Width, Height, Surface);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(.5f, .5f);
            _root.anchoredPosition = Vector2.zero;
            var header = FinancialDeskWindow.Box(_root, "Header", 0, 0, Width, 54, Blue);
            header.gameObject.AddComponent<WorldWindowDragHandle>().Initialize(_root);
            _title = FinancialDeskWindow.Label(header, "", 18, 2, Width - 76, 48, 22, Color.white, true);
            VanillaSkinKit.Title(_title, "document");
            var close = FinancialDeskWindow.Box(header, "Close", Width - 50, 8, 38, 38, Blue);
            var button = close.gameObject.AddComponent<Button>();
            button.targetGraphic = close.GetComponent<Image>();
            VanillaSkinKit.StyleButton(button, "close");
            button.onClick.AddListener(Close);
            var go = new GameObject("CopycatBody", typeof(RectTransform));
            _body = (RectTransform)go.transform;
            _body.SetParent(_root, false);
            _body.anchorMin = _body.anchorMax = _body.pivot = Vector2.up;
            _body.anchoredPosition = new Vector2(0f, -54f);
            _body.sizeDelta = new Vector2(Width, Height - 54);
            _hasDrawn = false;
        }

        private static int CompareTargets(gameScript a, gameScript b)
        {
            int compare = b.sellsTotal.CompareTo(a.sellsTotal);
            if (compare == 0) compare = b.reviewTotal.CompareTo(a.reviewTotal);
            if (compare == 0) compare = b.date_year.CompareTo(a.date_year);
            return compare == 0 ? a.myID.CompareTo(b.myID) : compare;
        }

        private static void Collect(mainScript main)
        {
            Targets.Clear();
            if (!main.games_ || main.games_.arrayGamesScripts == null) return;
            int year = Years[_year] == 0 ? 0 : main.year - Years[_year] + 1;
            foreach (gameScript game in main.games_.arrayGamesScripts)
                if (CopycatEngine.IsTarget(main, game, year, Scores[_score], Sales[_sales]))
                    Targets.Add(game);
            Targets.Sort(CompareTargets);
            _page = Math.Min(_page, LastPage());
            if (!Targets.Exists(delegate(gameScript game) { return game.myID == _selected; })) _selected = -1;
        }

        private static int LastPage() { return Math.Max(0, (Targets.Count - 1) / PerPage); }

        private static int VisibleRows() { return Math.Min(PerPage, Math.Max(0, Targets.Count - _page * PerPage)); }

        private static long ReadStructureKey()
        {
            return UiPool.LanguageKey * 31L + VisibleRows();
        }

        private static long ReadDisplayKey(mainScript main, gameScript target, CopycatEngine.Design plan)
        {
            unchecked
            {
                long key = _year * 31L + _score;
                key = ((key * 31 + _sales) * 31 + _page) * 31 + Targets.Count;
                key = key * 31 + _selected;
                key = key * 31 + (_buyResearch ? 1 : 0);
                key = key * 31 + _notice.GetHashCode();
                key = key * 31 + (CopycatEngine.CanAct(main) ? 1 : 0);
                key = key * 31 + (CopycatEngine.IsNewDesign(_menu) ? 1 : 0);
                key = key * 31 + CopycatEngine.DraftName(_menu).GetHashCode();
                if (target)
                {
                    key = key * 31 + plan.Fee;
                    key = key * 31 + plan.Inherited;
                    key = key * 31 + plan.Locked;
                    key = key * 31 + (main.money >= plan.Fee ? 1 : 0);
                }
                int first = _page * PerPage;
                for (int i = 0; i < VisibleRows(); i++)
                {
                    gameScript game = Targets[first + i];
                    key = ((key * 31 + game.myID) * 31 + game.reviewTotal) * 31 + game.sellsTotal;
                    key = key * 31 + game.GetNameSimple().GetHashCode();
                }
                return key;
            }
        }

        private static void Refresh(mainScript main)
        {
            _nextRefresh = Time.unscaledTime + 1.2f;
            Collect(main);
            gameScript target = Targets.Find(delegate(gameScript game) { return game.myID == _selected; });
            CopycatEngine.Design plan = target ? CopycatEngine.Plan(_menu, target, _buyResearch) : null;
            long structure = ReadStructureKey();
            long display = ReadDisplayKey(main, target, plan);
            if (_hasDrawn && _structureKey == structure && _displayKey == display) return;
            UiPool.Label(_title, T("拆解借鉴 / 抄袭爆款", "Reverse Engineering"));
            using (UiPool.Begin(_body, 0, _hasDrawn && _structureKey == structure)) Draw(main, target, plan);
            _structureKey = structure;
            _displayKey = display;
            _hasDrawn = true;
        }

        private static void Draw(mainScript main, gameScript target, CopycatEngine.Design plan)
        {
            Control("Years", Years[_year] == 0 ? T("年份 · 全部", "Year · Any") :
                F("年份 · 最近 {0} 年", "Year · Last {0} years", Years[_year]), 16, 12, 222, 32,
                delegate { _year = (_year + 1) % Years.Length; ResetFilter(main); }, true);
            Control("Scores", Scores[_score] == 0 ? T("评分 · 全部", "Score · Any") :
                F("评分 · {0}+", "Score · {0}+", Scores[_score]), 246, 12, 222, 32,
                delegate { _score = (_score + 1) % Scores.Length; ResetFilter(main); }, true);
            Control("Sales", Sales[_sales] == 0 ? T("销量 · 全部", "Units · Any") :
                F("销量 · {0:N0}+", "Units · {0:N0}+", Sales[_sales]), 476, 12, 222, 32,
                delegate { _sales = (_sales + 1) % Sales.Length; ResetFilter(main); }, true);
            Label(F("共 {0} 款 · 按销量排序", "{0} games · Sorted by units sold", Targets.Count), 709, 12, 216, 32, 14, Muted);

            bool writable = CopycatEngine.CanAct(main) && CopycatEngine.IsNewDesign(_menu);
            for (int i = 0; i < VisibleRows(); i++)
            {
                gameScript game = Targets[_page * PerPage + i];
                publisherScript studio = CopycatEngine.Studio(main, game.developerID);
                int id = game.myID;
                int y = 53 + 42 * i;
                Label(game.GetNameSimple(), 20, y, 290, 37, 17, Ink);
                Label(studio ? studio.GetName() : "", 318, y, 185, 37, 14, Muted);
                Label(F("{0} 年 · {1} 分 · {2:N0} 份", "{0} · {1}/100 · {2:N0} units",
                    game.date_year, game.reviewTotal, game.sellsTotal), 512, y, 256, 37, 14, Muted);
                Control("Choose", id == _selected ? T("已选原作", "Selected") : T("选择", "Select"),
                    775, y + 2, 146, 32, delegate { _selected = id; _notice = ""; Refresh(main); }, id != _selected);
            }
            if (VisibleRows() == 0)
                Label(T("没有符合条件的 NPC 作品。", "No NPC games match these filters."), 20, 70, 900, 45, 16, Ink);
            Control("Prev", "‹", 344, 315, 80, 32, delegate { _page--; Refresh(main); }, _page > 0);
            Label((_page + 1) + " / " + (LastPage() + 1), 445, 315, 75, 32, 15, Ink);
            Control("Next", "›", 516, 315, 80, 32, delegate { _page++; Refresh(main); }, _page < LastPage());

            string draft = CopycatEngine.DraftName(_menu);
            string description = target ? F("原作《{0}》 · 继承 {1} 项 · 原作未解锁 {2} 项 · 跳过 {3} 项",
                "Source: {0} · {1} inherited · {2} require research · {3} skipped",
                target.GetNameSimple(), plan.Inherited, plan.Locked, CopycatEngine.TotalOn(target.gameGameplayFeatures) - plan.Inherited) :
                T("请选择原作以查看可继承的玩法特性。", "Choose a source to see which gameplay features can be inherited.");
            if (draft.Length > 0)
                description += "\n" + F("已应用到当前立项草稿：{0}", "Applied to this draft: {0}", draft);
            Label(description, 16, 351, 900, 50, 16, Ink);
            string research = _buyResearch ? T("临时研究 · 开", "Temporary research · On") : T("临时研究 · 关", "Temporary research · Off");
            Control("Research", research, 16, 410, 220, 38, delegate { _buyResearch = !_buyResearch; Refresh(main); },
                writable && target && (plan.Locked > 0 || _buyResearch));
            string fee = plan != null && plan.Fee > 0
                ? F("立项研究费 {0}，仅用于此项目。", "{0} research fee at project start. Applies to this project only.", main.GetMoney(plan.Fee, true))
                : T("无需研究费，未解锁的特性会跳过。", "No research fee. Locked features will be skipped.");
            Label(writable ? fee : T("仅单机有限资金模式下的自研新作可应用。", "Available for new in-house projects in finite-money single-player games."),
                245, 404, 676, 48, 14, Muted);
            bool canChoose = writable && target && (plan.Fee == 0 || main.money >= plan.Fee);
            Control("Pixel", T("像素级抄袭 · 2.0×", "Direct clone · 2.0×"), 16, 461, 250, 42,
                delegate { Apply(main, target, CopycatMode.Pixel); }, canChoose);
            Control("Homage", T("微创新借鉴 · 1.65×", "Design homage · 1.65×"), 275, 461, 250, 42,
                delegate { Apply(main, target, CopycatMode.Homage); }, canChoose);
            Control("Discard", T("清除当前借鉴标记", "Clear current draft tag"), 534, 461, 220, 42,
                delegate { CopycatEngine.ClearDraft(_menu, true); _notice = ""; Refresh(main); }, writable && draft.Length > 0);
            Label(_notice.Length > 0 ? _notice : T("像素级抄袭研发更快，媒体扣分和版权风险更高。返回立项菜单开始开发。",
                "Direct clones develop faster and face steeper review penalties and copyright risk. Start development in the original menu."),
                16, 507, 908, 70, 16, Ink);
        }

        private static void ResetFilter(mainScript main)
        {
            _page = 0;
            _selected = -1;
            _notice = "";
            Refresh(main);
        }

        private static void Apply(mainScript main, gameScript target, CopycatMode mode)
        {
            CopycatEngine.Apply(_menu, target, mode, _buyResearch, out _notice);
            Refresh(main);
        }

        private static void Control(string name, string label, int x, int y, int w, int h,
            UnityEngine.Events.UnityAction action, bool enabled)
        {
            Text caption;
            FinancialDeskWindow.Control(_body, name, label, x, y, w, h, action, out caption).interactable = enabled;
        }

        private static void Label(string text, int x, int y, int w, int h, int size, Color color)
        {
            FinancialDeskWindow.Label(_body, text, x, y, w, h, size, color, false);
        }

        private static bool ActiveCase(CopycatRecord r) { return r.Case == CopycatCase.Claim || r.Case == CopycatCase.Trial; }

        internal static int UnansweredCount
        {
            get
            {
                int count = 0;
                foreach (CopycatRecord r in WorldState.Copycats.Values)
                    if (r.Case == CopycatCase.Claim) count++;
                return count;
            }
        }

        internal static int LegalCount
        {
            get
            {
                int count = 0;
                foreach (CopycatRecord r in WorldState.Copycats.Values) if (ActiveCase(r)) count++;
                return count;
            }
        }

        internal static long LegalKey(mainScript main)
        {
            if (!main) return 0;
            unchecked
            {
                long key = Commerce.CanAct(main) ? 1 : 0;
                foreach (CopycatRecord r in WorldState.Copycats.Values)
                {
                    if (!ActiveCase(r)) continue;
                    key = ((key * 31 + r.GameId) * 31 + (int)r.Case) * 31 + r.DecisionWeek;
                    key = key * 31 + (main.money >= r.Settlement ? 1 : 0);
                    key = key * 31 + (main.money >= CopycatEngine.TrialFee(r) ? 1 : 0);
                }
                return key;
            }
        }

        internal static List<CopycatRecord> ActiveCases()
        {
            var cases = new List<CopycatRecord>();
            foreach (CopycatRecord r in WorldState.Copycats.Values) if (ActiveCase(r)) cases.Add(r);
            cases.Sort(delegate(CopycatRecord a, CopycatRecord b) { return b.GameId.CompareTo(a.GameId); });
            return cases;
        }
    }

    internal static partial class NativeWorldHubWindow
    {
        private static void BuildCopycatLegal(mainScript main)
        {
            if (CopycatUi.LegalCount == 0) return;
            AddSectionTitle(CopycatEngine.Text("借鉴作品 · 版权纠纷", "Reverse Engineering · Copyright Claims"));
            bool writable = Commerce.CanAct(main);
            foreach (CopycatRecord item in CopycatUi.ActiveCases())
            {
                CopycatRecord record = item;
                bool trial = record.Case == CopycatCase.Trial;
                var card = CreateLayoutCard(ColWarnBg, trial ? 78f : 128f);
                string detail = string.Format(CopycatEngine.Text(
                    "《{0}》遭 {1} 投诉，指其与《{2}》高度雷同。",
                    "{1} filed a claim that {0} closely resembles {2}."),
                    record.GameName, record.StudioName, record.SourceName);
                detail += trial
                    ? "\n" + string.Format(CopycatEngine.Text("预计 {0} 周后宣判。", "Ruling due in {0} weeks."),
                        Math.Max(0, record.DecisionWeek - Commerce.Week(main)))
                    : "\n" + string.Format(CopycatEngine.Text("请在 {0} 周内回应，逾期将按败诉处理。致歉会更名并下架。",
                        "Respond within {0} weeks to avoid a default judgment. A public apology renames and withdraws the game."),
                        Math.Max(0, record.DecisionWeek - Commerce.Week(main)));
                CreateText(card.transform, detail, 15, FontStyle.Normal, ColDark, TextAnchor.MiddleLeft,
                    Vector2.up, Vector2.one, new Vector2(12f, -71f), new Vector2(-12f, -6f)).supportRichText = false;
                if (trial) continue;
                string[] labels = {
                    CopycatEngine.Text("支付和解金 ", "Settle ") + main.GetMoney(record.Settlement, true),
                    CopycatEngine.Text("聘请法务 ", "Retain counsel ") + main.GetMoney(CopycatEngine.TrialFee(record), true),
                    CopycatEngine.Text("致歉、更名并下架", "Apologize and withdraw")
                };
                long[] fees = { record.Settlement, CopycatEngine.TrialFee(record), 0L };
                for (int i = 0; i < labels.Length; i++)
                {
                    int choice = i;
                    float x = 12f + 285f * i;
                    CreateButton(card.transform, labels[i], i == 2 ? ColBtnWarn : ColBtnActive, Color.white, 14,
                        Vector2.up, Vector2.up, new Vector2(x, -119f), new Vector2(x + 273f, -80f),
                        delegate {
                            CopycatEngine.Resolve(main, record, choice, out _noticeText);
                            RefreshUi();
                        }).interactable = writable && (fees[i] == 0 || main.money >= fees[i]);
                }
            }
        }
    }
}
