using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SiliconEra.UI;

namespace Mgt2SiliconEraOps
{
    // 100% Native Unity UGUI Executive Hub for Active Subsidiary Operations & Custom Crowdfunding.
    // Reuses vanilla MGT2 Canvas, fonts, sprites, and palette; zero per-frame FindObjectOfType scans.
    internal static partial class NativeOpsHubWindow
    {
        private static GameObject _overlayCanvasGo;
        private static GameObject _root;
        private static RectTransform _contentArea;
        private static Text _statusBanner;
        private static Text _hubTitle;
        private static Button[] _tabBtns;
        private static Image[] _tabImgs;
        private static Text[] _tabLbls;

        internal static Font _font;
        internal static Sprite _roundedSprite;
        private static Transform _canvasRoot;

        private static int _activeTab;
        private static float _nextRefresh;
        private static string _noticeText = "";

        // Crowdfunding selection state
        private static int _selectedGameId = -1;
        private static float _goalMultiplier = 1.0f;
        private static int _equityPercent = 5;
        private static int _equityConfirmId = -1;
        private static int _buybackConfirmId = -1;
        private static int _equityPage;
        private static string _equitySearch = "";
        private static InputField _equityInput;
        private static long _confirmedPrice;
        private static readonly string[] TabNames = { "子公司主动运营", "自定义众筹管理", "战略股东与入股", "母公司与赎身" };
        private static readonly string[] ModeNames = { "全权协同运营", "老游戏与 IP 维护", "专注自主立项", "仅被动分红", "抽调联合开发" };
        private static readonly int[] Shares = { 5, 10, 15 };
        private static MethodInfo _uiTranslateMethod;
        private static bool _uiTranslateResolved;
        private const int EquityPageSize = 10;

        // Vanilla MGT2 authentic palette
        private static readonly Color ColBg = new Color32(236, 239, 243, 255);
        private static readonly Color ColHeader = new Color32(34, 118, 190, 255);
        private static readonly Color ColCard = new Color32(248, 250, 252, 255);
        private static readonly Color ColSubtle = new Color32(224, 230, 238, 255);
        private static readonly Color ColBtn = new Color32(230, 235, 242, 255);
        private static readonly Color ColBtnActive = new Color32(41, 116, 184, 255);
        private static readonly Color ColBtnGreen = new Color32(34, 148, 86, 255);
        private static readonly Color ColBtnWarn = new Color32(214, 130, 24, 255);
        private static readonly Color ColBtnDanger = new Color32(196, 56, 56, 255);
        private static readonly Color ColDark = new Color32(28, 36, 46, 255);
        private static readonly Color ColMuted = new Color32(92, 106, 122, 255);
        private static readonly Color ColGoodBg = new Color32(214, 246, 226, 255);
        private static readonly Color ColGoodText = new Color32(14, 102, 56, 255);
        private static readonly Color ColWarnBg = new Color32(254, 240, 200, 255);
        private static readonly Color ColWarnText = new Color32(146, 72, 12, 255);
        private static readonly Color ColBadBg = new Color32(253, 224, 224, 255);
        private static readonly Color ColBadText = new Color32(168, 30, 30, 255);

        internal static bool IsOpen
        {
            get { return _root != null && _root.activeSelf; }
        }

        internal static Transform GetOrCreateOverlayCanvas()
        {
            if (_overlayCanvasGo == null)
            {
                _overlayCanvasGo = new GameObject("MGT2_SiliconEra_OpsCanvas",
                    typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                UnityEngine.Object.DontDestroyOnLoad(_overlayCanvasGo);

                var canvas = _overlayCanvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 56;

                var scaler = _overlayCanvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                float initialScale = 1.10f;
                try
                {
                    Type scaleType = Type.GetType("Mgt2SiliconEraWorld.WorldUiScale, MGT2_SiliconEraWorld");
                    if (scaleType != null)
                    {
                        var value = scaleType.GetProperty("Value", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                        if (value != null) initialScale = Convert.ToSingle(value.GetValue(null, null));
                    }
                }
                catch { }
                ApplyUiScale(initialScale);
            }
            return _overlayCanvasGo.transform;
        }

        internal static void ApplyUiScale(float scale)
        {
            if (_overlayCanvasGo == null) return;
            CanvasScaler scaler = _overlayCanvasGo.GetComponent<CanvasScaler>();
            if (scaler == null) return;
            // CanvasScaler uses a logarithmic blend at match = 0.5.
            float ratio = Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f;
            float aspect = Mathf.Sqrt(Mathf.Max(0.001f, ratio * 9f / 16f));
            float fit = Mathf.Min(1920f * aspect / 1084f, 1080f / (744f * aspect));
            float effective = Mathf.Min(Mathf.Clamp(scale, 0.90f, 1.40f), fit);
            scaler.referenceResolution = new Vector2(1920f / effective, 1080f / effective);
        }

        internal static bool EnsureThemeReady()
        {
            _canvasRoot = GetOrCreateOverlayCanvas();
            if (_font == null)
            {
                var mS = SiliconEraOpsPlugin.GetMainCached();
                var gui = mS != null ? mS.guiMain_ : null;
                if (gui != null && gui.uiObjects != null)
                {
                    for (int i = 0; i < gui.uiObjects.Length; i++)
                    {
                        var go = gui.uiObjects[i];
                        if (go != null)
                        {
                            var txt = go.GetComponentInChildren<Text>(true);
                            if (txt != null && txt.font != null) { _font = txt.font; break; }
                        }
                    }
                }
                if (_font == null)
                {
                    var anyText = UnityEngine.Object.FindObjectOfType<Text>();
                    if (anyText != null && anyText.font != null) _font = anyText.font;
                }
                if (_font == null)
                    _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            if (_roundedSprite == null)
                _roundedSprite = VanillaSkinKit.Get("button");

            _font = VanillaSkinKit.FontOr(_font);
            return _canvasRoot != null && _font != null;
        }

        internal static Transform FindPopupWindowFrame(Transform parentMenu)
        {
            if (parentMenu == null) return null;
            var wm = parentMenu.Find("WindowMain");
            if (wm != null) return wm;
            var mn = parentMenu.Find("Menue");
            if (mn != null) return mn;
            for (int i = 0; i < parentMenu.childCount; i++)
            {
                var c = parentMenu.GetChild(i);
                if (c == null) continue;
                if (c.name == "WindowMain") return c;
                var sub = c.Find("WindowMain");
                if (sub != null) return sub;
            }
            Transform best = null;
            float bestArea = 0f;
            for (int i = 0; i < parentMenu.childCount; i++)
            {
                var rt = parentMenu.GetChild(i) as RectTransform;
                if (rt == null || !rt.gameObject.activeSelf) continue;
                if (rt.GetComponent<Image>() == null) continue;
                float w = rt.rect.width;
                float h = rt.rect.height;
                if (w >= 260f && w <= 1500f && h >= 180f && h <= 980f)
                {
                    float area = w * h;
                    if (area > bestArea) { bestArea = area; best = rt; }
                }
            }
            return best != null ? best : parentMenu;
        }

        internal static void InjectEntryButton(Transform parentMenu, string btnName, string label, int tabIdx, Vector2 anchoredPos)
        {
            OpsMenuOverlay.Bind(parentMenu, btnName, label, delegate { OpenTab(tabIdx); });
        }

        internal static void ToggleTab(int tabIdx)
        {
            if (IsOpen && _activeTab == tabIdx)
            {
                Close();
                return;
            }
            OpenTab(tabIdx);
        }

        internal static void OpenTab(int tabIdx)
        {
            PlatformBridge.Close();
            if (!EnsureThemeReady()) return;
            if (_root == null) BuildWindow();
            _activeTab = Mathf.Clamp(tabIdx, 0, TabNames.Length - 1);
            ResetLicensedIpPage();
            ResetConfirmation();
            ScrollToStart();
            _noticeText = "";
            _root.SetActive(true);
            OpsWindowDragHandle.FitAndClamp((RectTransform)_root.transform);
            _root.transform.SetAsLastSibling();
            RefreshIfChanged();
            _nextRefresh = Time.unscaledTime + 1.0f;
        }

        internal static void ResetSceneUi()
        {
            Close();
            if(_root)UnityEngine.Object.Destroy(_root);
            _root=null;_contentArea=null;_statusBanner=null;_hubTitle=null;
            _tabBtns=null;_tabImgs=null;_tabLbls=null;_bound=false;
        }

        internal static void Close()
        {
            ResetConfirmation();
            _equitySearch = "";
            _equityPage = 0;
            ResetLicensedIpPage();
            if (_root != null) _root.SetActive(false);
        }

        private static void ResetConfirmation()
        {
            _equityConfirmId = _buybackConfirmId = -1;
            _confirmedPrice = -1L;
            _noticeText = "";
            _parentAction = null;
            _parentActionQuote = 0L;
        }

        private static void ScrollToStart()
        {
            if (_contentArea == null) return;
            var scroll = _contentArea.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.StopMovement();
            _contentArea.anchoredPosition = Vector2.zero;
        }

        private static string Money(mainScript main, long amount)
        {
            return main.GetMoney(amount, true).Replace("\r", "").Replace("\n", " ");
        }

        private static void ChangePage(int page)
        {
            _equityPage = page;
            ResetConfirmation();
            ScrollToStart();
            RefreshUi();
        }

        // Only rebuild visible cards when their data changes. UI actions refresh immediately.
        private static long _displayKey, _structureKey;
        private static bool _bound;
        private static long ReadStructureKey()
        {
            unchecked
            {
                long key = UiPool.LanguageKey * 31L + _activeTab;
                key = key * 31 + UiPool.GamesKey(SiliconEraOpsPlugin.GetMainCached());
                key = key * 31 + _equityPage;
                key = key * 31 + _equityPercent;
                key = key * 31 + _selectedGameId;
                key = key * 31 + _equityConfirmId;
                key = key * 31 + _buybackConfirmId;
                key = key * 31 + (_equitySearch == null ? 0 : _equitySearch.GetHashCode());
                key = key * 31 + OpsState.Shareholders.Count;
                if (_activeTab == 3) key = key * 31 + ParentStructureKey();
                if (_activeTab == 0) key = key * 31 + LicensedIpStructureKey();
                return key;
            }
        }
        private static void RefreshIfChanged()
        {
            if (!_bound || _structureKey!=ReadStructureKey() || _displayKey!=ReadDisplayKey()) RefreshUi();
        }
        private static long ReadDisplayKey()
        {
            mainScript main = SiliconEraOpsPlugin.GetMainCached();
            if (main == null) return long.MinValue;
            unchecked
            {
                long key = (main.year * 13L + main.month) * 6L + main.week;
                key = key * 31 + (_noticeText ?? "").GetHashCode();
                key = key * 31 + (main.multiplayer || main.mpLobbyOpen ? 1 : 0);
                key = key * 31 + OpsState.Policies.Count;
                key = key * 31 + OpsState.Campaigns.Count;
                key = key * 31 + OpsState.ActivityLog.Count;
                if (OpsState.ActivityLog.Count > 0) key = key * 31 + OpsState.ActivityLog[0].GetHashCode();
                if (_activeTab == 3) key = key * 31 + ParentDisplayKey(main);
                if (_activeTab == 0) key = (key * 31 + CoDevSupportEngine.GetDisplayKey(main)) * 31 + LicensedIpDisplayKey(main);
                else if (_activeTab == 1)
                {
                    var game = CrowdfundingEngine.FindGameById(main, _selectedGameId);
                    if (game != null) key = key * 31 + game.hype.GetHashCode();
                }
                return key;
            }
        }

        internal static void TickWhileOpen()
        {
            if (!IsOpen) return;
            OpsWindowDragHandle.FitAndClamp((RectTransform)_root.transform);
            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 1.0f;
                if (_activeTab == 2 && _equityInput != null && _equityInput.isFocused) return;
                RefreshIfChanged();
            }
        }

        private static void BuildWindow()
        {
            _bound = false;
            _root = new GameObject("MGT2_SiliconEraOpsHub", typeof(RectTransform), typeof(Image));
            _root.transform.SetParent(_canvasRoot, false);
            var rt = _root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(860f, 620f);
            rt.anchoredPosition = Vector2.zero;

            var bg = _root.GetComponent<Image>();
            bg.sprite = _roundedSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ColBg;
            VanillaSkinKit.Surface(bg, "window");

            var outline = _root.AddComponent<Outline>();
            outline.effectColor = new Color32(45, 62, 82, 220);
            outline.effectDistance = new Vector2(2f, -2f);

            // Header bar
            var hdr = CreateBox(_root.transform, "Header", ColHeader, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -46f), Vector2.zero);
            _hubTitle = CreateText(hdr.transform, T("硅谷纪元 · 企业运营中心"), 18, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 0f), new Vector2(-120f, 0f));

            CreateButton(hdr.transform, "关闭", ColBtnDanger, Color.white, 13,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-78f, -14f), new Vector2(-12f, 14f),
                delegate { Close(); });

            VanillaSkinKit.Title(_hubTitle, "world");
            hdr.AddComponent<OpsWindowDragHandle>().Initialize(rt);

            // Tab bar
            var tabBar = CreateBox(_root.transform, "TabBar", ColSubtle, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -88f), new Vector2(0f, -46f));
            string[] tabTitles = TabNames;
            _tabBtns = new Button[tabTitles.Length];
            _tabImgs = new Image[tabTitles.Length];
            _tabLbls = new Text[tabTitles.Length];
            for (int i = 0; i < tabTitles.Length; i++)
            {
                int idx = i;
                var b = CreateButton(tabBar.transform, tabTitles[i], ColBtn, ColDark, 14,
                    new Vector2((float)i / tabTitles.Length, 0.5f), new Vector2((float)(i + 1) / tabTitles.Length, 0.5f),
                    new Vector2(8f, -16f), new Vector2(-8f, 16f),
                    delegate { _activeTab = idx; ResetConfirmation(); ScrollToStart(); RefreshUi(); });
                _tabBtns[i] = b;
                _tabImgs[i] = b.GetComponent<Image>();
                _tabLbls[i] = b.GetComponentInChildren<Text>();
            }

            // Status banner
            var ban = CreateBox(_root.transform, "Banner", ColCard, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 10f), new Vector2(-12f, 40f));
            _statusBanner = CreateText(ban.transform, "", 13, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));

            // Scroll viewport
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            scrollGo.transform.SetParent(_root.transform, false);
            var srt = scrollGo.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(12f, 48f);
            srt.offsetMax = new Vector2(-12f, -96f);
            var simg = scrollGo.GetComponent<Image>();
            simg.color = new Color32(242, 245, 248, 255);
            scrollGo.GetComponent<Mask>().showMaskGraphic = true;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollGo.transform, false);
            _contentArea = contentGo.GetComponent<RectTransform>();
            _contentArea.anchorMin = new Vector2(0f, 1f);
            _contentArea.anchorMax = new Vector2(1f, 1f);
            _contentArea.pivot = new Vector2(0.5f, 1f);
            _contentArea.offsetMin = Vector2.zero;
            _contentArea.offsetMax = Vector2.zero;

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(8, 8, 8, 12);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = _contentArea;
            sr.viewport = srt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 30f;
            sr.movementType = ScrollRect.MovementType.Clamped;
        }

        private static void RefreshUi()
        {
            _displayKey = ReadDisplayKey();
            if (_root == null || _contentArea == null) return;
            _hubTitle.text = T("硅谷纪元 · 企业运营中心");

            for (int i = 0; i < TabNames.Length; i++)
            {
                bool sel = (i == _activeTab);
                _tabImgs[i].color = sel ? ColBtnActive : ColBtn;
                _tabLbls[i].text = T(TabNames[i]);
                _tabLbls[i].color = sel ? Color.white : ColDark;
            }

            // Clear old rows
            using (UiPool.Begin(_contentArea, _activeTab, _bound && _structureKey==ReadStructureKey()))
            {
                var mS = SiliconEraOpsPlugin.GetMainCached();
                if (mS == null)
                {
                    AddInfoCard("游戏尚未进入存档，请先开始或读取存档。", ColWarnBg, ColWarnText);
                    return;
                }

                if (_activeTab == 0 && _licenseStage >= 0) BuildLicensedIpPage(mS);
                else if (_activeTab == 0) BuildSubsidiaryTab(mS);
                else if (_activeTab == 1) BuildCrowdfundingTab(mS);
                else if (_activeTab == 2) BuildEquityTab(mS);
                else BuildParentTab(mS);

                _statusBanner.text = string.IsNullOrEmpty(_noticeText)
                    ? "快捷键：Ctrl+Shift+S 子公司主动运营 · Ctrl+Shift+C 自定义众筹 · Esc 关闭窗口"
                    : _noticeText;
            }
            _structureKey=ReadStructureKey();
            _displayKey=ReadDisplayKey();
            _bound=true;
        }

        // =====================================================================
        // TAB 0: ACTIVE SUBSIDIARY OPERATIONS
        // =====================================================================
        private static void BuildSubsidiaryTab(mainScript mS)
        {
            AddLicensedIpEntry(mS);
            CoDevStatus cd = SubsidiaryOpsEngine.GetCoDevStatus(mS);
            string coDevLine;
            bool editable = CoDevSupportEngine.Enabled(mS);
            if (!SiliconEraOpsPlugin.CanMutate(mS)) coDevLine = T("联机模式只读");
            else if (!cd.HasProject)
            {
                List<publisherScript> subsidiaries = SubsidiaryOpsEngine.GetActiveSubsidiaries(mS);
                List<string> assigned = new List<string>();
                for (int i = 0; i < subsidiaries.Count; i++)
                {
                    SubsidiaryPolicy policy = OpsState.GetOrCreatePolicy(subsidiaries[i].myID);
                    if (policy.Mode == SubsidiaryMode.CoDevSupport) assigned.Add(subsidiaries[i].GetName());
                }
                if (assigned.Count == 0) coDevLine = T("尚未指定联合开发子公司") + " · " + Money(mS, 0L);
                else coDevLine = string.Format(T("本周无在研项目，免收协同津贴：{0} · 周成本 {1}"), string.Join(", ", assigned.ToArray()), Money(mS, 0L));
            }
            else if (cd.StudioNames.Count == 0)
                coDevLine = (cd.PausedForCash ? T("资金不足，协同暂停") : T("尚未指定联合开发子公司")) + " · " + Money(mS, 0L);
            else
                coDevLine = string.Format(T("联合开发状态：+{0}% · {1} · 周成本 {2}{3}"), (cd.Bonus * 100f).ToString("0"), string.Join(", ", cd.StudioNames.ToArray()), Money(mS, cd.WeeklyCost), cd.PausedForCash ? " · " + T("资金不足，协同暂停") : "");
            AddInfoCard(coDevLine, cd.PausedForCash ? ColWarnBg : ColGoodBg, cd.PausedForCash ? ColWarnText : ColGoodText);
            if (cd.AheadFeatureCount > 0)
            {
                string progress = string.Format(T("《{0}》 · 超前技术 {1} 项 · 开发阻力 −{2}%"),
                    cd.ProjectName, cd.AheadFeatureCount, cd.DragPercent);
                string net = string.Format(T("实际开发速度 {0}% · 额外缺陷 +{1}% → +{2}%"),
                    (cd.ProgressBasisPoints / 100.0).ToString("0.##"), cd.ExtraBugs, cd.RemainingExtraBugs);
                AddInfoCard(progress, ColCard, ColDark);
                AddInfoCard(net, ColCard, ColDark);
            }
            AddInfoCard("子公司主动运营：已收购子公司不再只是被动收钱账户，可自动维护老游戏（除虫/更新/回血热度）、培育旗下 IP 声望，并加速或由你一键批准自主立项开发新作。", ColCard, ColDark);

            var subs = SubsidiaryOpsEngine.GetActiveSubsidiaries(mS);
            if (subs.Count == 0)
            {
                AddInfoCard("当前暂无已收购的在运营子公司。请在原版「发行商/开发商」收购工作室后，在此分配运营指令！", ColWarnBg, ColWarnText);
            }

            var development = new Dictionary<int, gameScript>();
            if (subs.Count > 0 && mS.games_ && mS.games_.arrayGamesScripts != null)
                foreach (gameScript game in mS.games_.arrayGamesScripts)
                    if (game && game.inDevelopment && !game.isOnMarket && !development.ContainsKey(game.developerID))
                        development.Add(game.developerID, game);

            for (int i = 0; i < subs.Count; i++)
            {
                var sub = subs[i];
                SubsidiaryPolicy pol;
                if (!OpsState.Policies.TryGetValue(sub.myID, out pol))
                    pol = editable ? OpsState.GetOrCreatePolicy(sub.myID) : new SubsidiaryPolicy { PublisherId = sub.myID };
                gameScript devGame;
                if (sub.games_ == mS.games_) development.TryGetValue(sub.myID, out devGame);
                else devGame = sub.games_ && sub.games_.arrayGamesScripts != null ? sub.FindGameInDevelopment() : null;

                var card = CreateLayoutCard(ColCard, 128f);
                bool loaned = pol.Mode == SubsidiaryMode.CoDevSupport;
                string devStatus = devGame != null
                    ? string.Format(T("正在研发：《{0}》"), devGame.GetNameSimple())
                    : (loaned ? T("联合开发中，暂停独立立项") :
                        string.Format(T("预计 {0} 周后自主立项"), Math.Max(1, sub.newGameInWeeks)));
                CreateText(card.transform, sub.GetName() + "   ·   " + devStatus, 15, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -30f), new Vector2(-160f, -8f));

                string statsLine = string.Format("累计维护补丁：{0} 次   ·   累计修复缺陷：{1}   ·   IP 声望培育：+{2}   ·   已批准立项：{3} 款",
                    pol.PatchesShipped, pol.BugsFixedTotal, pol.IpPointsGained, pol.ProjectsGreenlit);
                CreateText(card.transform, statsLine, 12, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -56f), new Vector2(-160f, -32f));

                // Greenlight autonomous project button
                var capturedSub = sub;
                bool canGreenlight = editable && devGame == null && !loaned && pol.Mode != SubsidiaryMode.Passive;
                var start = CreateButton(card.transform, devGame != null ? T("研发进行中") : (loaned ? T("抽调联合开发") : T("立即批准立项")),
                    canGreenlight ? ColBtnGreen : ColSubtle, canGreenlight ? Color.white : ColMuted, 13,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-148f, -44f), new Vector2(-12f, -10f),
                    delegate
                    {
                        if (!SiliconEraOpsPlugin.CanMutate(mS)) return;
                        string msg;
                        SubsidiaryOpsEngine.GreenlightProject(mS, capturedSub, out msg, true);
                        _noticeText = msg;
                        RefreshUi();
                    });
                start.interactable = canGreenlight;

                const float bw = 156f;
                for (int m = 0; m < ModeNames.Length; m++)
                {
                    int mode = m;
                    bool isCur = ((int)pol.Mode == m);
                    var pick = CreateButton(card.transform, T(ModeNames[m]),
                        isCur ? ColBtnActive : ColBtn, isCur ? Color.white : ColDark, 12,
                        new Vector2(0f, 0f), new Vector2(0f, 0f),
                        new Vector2(12f + m * (bw + 4f), 10f), new Vector2(12f + m * (bw + 4f) + bw, 53f),
                        delegate
                        {
                            if (!SubsidiaryOpsEngine.SetMode(mS, capturedSub, (SubsidiaryMode)mode)) return;
                            _noticeText = string.Format(T("{0} 运营指令已切换为：{1}"), capturedSub.GetName(), T(ModeNames[mode]));
                            RefreshUi();
                        });
                    pick.interactable = editable;
                }
            }
            if (OpsState.ActivityLog.Count > 0)
            {
                AddSectionTitle("运营动态日志");
                BuildLogTab(mS);
            }
        }

        private static void BuildEquityTab(mainScript mS)
        {
            if (ParentAffiliationEngine.IsAffiliated(mS))
            {
                AddInfoCard(T("母公司持有期间不可邀请战略股东。"), ColWarnBg, ColWarnText);
                return;
            }
            bool listed = StrategicEquityEngine.IsPlayerListed(mS);
            bool editable = SiliconEraOpsPlugin.CanMutate(mS);
            int total = StrategicEquityEngine.GetTotalPercent();
            long value = StrategicEquityEngine.GetCompanyValuation(mS);
            AddSectionTitle(T("当前战略股东与回购") + "   ·   " +
                string.Format(T("外部股东合计持股 {0}% / 45% · 公司估值 {1}"), total, Money(mS, value)));
            AddInfoCard(T("战略投资将注入资金并共享擅长类型加成。股东分红按季度盈利结算，回购价格含 20% 溢价。"), ColGoodBg, ColGoodText);
            if (!editable) AddInfoCard(T("联机模式只读"), ColWarnBg, ColWarnText);
            else if (!listed) AddInfoCard(T("玩家公司必须先上市，才能邀请战略股东。"), ColWarnBg, ColWarnText);

            List<StrategicShareholder> holders = StrategicEquityEngine.GetShareholders(mS);
            if (holders.Count == 0) AddInfoCard(T("当前暂无战略股东。"), ColCard, ColMuted);
            foreach (var sh in holders)
            {
                int heldId = sh.PublisherId;
                var pub = StrategicEquityEngine.GetPublisher(mS, heldId);
                string name = pub == null ? "#" + heldId : pub.GetName();
                long price = StrategicEquityEngine.GetBuybackQuote(mS, heldId);
                if (_buybackConfirmId == heldId && _confirmedPrice != price) ResetConfirmation();
                bool confirm = _buybackConfirmId == heldId;
                var card = CreateLayoutCard(ColCard, 70f);
                CreateText(card.transform, string.Format(T("{0} · 持股 {1}% · 回购金额 {2}"), name, sh.Percent, Money(mS, price)),
                    13, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(10f, -42f), new Vector2(-264f, -3f));
                string benefit = pub != null ? T("擅长类型") + "  " + GetGenreName(mS, pub.fanGenre) : T("未知类型");
                CreateText(card.transform, confirm ? T("确认后将支付回购金额并解除类型协同。") : benefit,
                    12, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(1f, 0f),
                    new Vector2(10f, 2f), new Vector2(-264f, 30f));
                Button buyback = CreateButton(card.transform, T(confirm ? "确认回购" : "溢价回购"), confirm ? ColBtnDanger : ColBtnWarn,
                    Color.white, 12, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-140f, -20f), new Vector2(-8f, 20f),
                    delegate
                    {
                        long now = StrategicEquityEngine.GetBuybackQuote(mS, heldId);
                        if (_buybackConfirmId != heldId || _confirmedPrice != now)
                        {
                            ResetConfirmation();
                            _buybackConfirmId = heldId;
                            _confirmedPrice = now;
                            _noticeText = T("将支付显示的回购金额，是否继续？");
                        }
                        else
                        {
                            ResetConfirmation();
                            string error = StrategicEquityEngine.TryBuyback(mS, heldId);
                            _noticeText = T(string.IsNullOrEmpty(error) ? "股权回购完成" : error);
                        }
                        RefreshUi();
                    });
                buyback.interactable = editable;
                if (confirm) AddCancelButton(card.transform);
            }

            AddSectionTitle(T("战略入股候选"));
            var searchCard = CreateLayoutCard(ColCard, 52f);
            CreateSearchInput(searchCard.transform, Vector2.zero, new Vector2(0f, 1f), new Vector2(12f, 7f), new Vector2(470f, -7f),
                _equitySearch, delegate(string query)
                {
                    query = (query ?? "").Trim();
                    if (_equitySearch == query) return;
                    _equitySearch = query;
                    _equityPage = 0;
                    ResetConfirmation();
                    RefreshUi();
                });
            for (int j = 0; j < Shares.Length; j++)
            {
                int pct = Shares[j];
                CreateButton(searchCard.transform, pct + "%", _equityPercent == pct ? ColBtnActive : ColBtn,
                    _equityPercent == pct ? Color.white : ColDark, 12, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(-216f + j * 66f, -13f), new Vector2(-156f + j * 66f, 13f),
                    delegate { _equityPercent = pct; ResetConfirmation(); RefreshUi(); });
            }
            List<publisherScript> candidates = StrategicEquityEngine.GetCandidates(mS);
            candidates.Sort(delegate(publisherScript a, publisherScript b)
            {
                int n = string.Compare(a.GetName(), b.GetName(), StringComparison.OrdinalIgnoreCase);
                return n != 0 ? n : a.myID.CompareTo(b.myID);
            });
            if (_equitySearch.Length > 0)
                candidates.RemoveAll(delegate(publisherScript p) { return p.GetName().IndexOf(_equitySearch, StringComparison.OrdinalIgnoreCase) < 0; });
            int pageCount = Math.Max(1, (candidates.Count + EquityPageSize - 1) / EquityPageSize);
            _equityPage = Mathf.Clamp(_equityPage, 0, pageCount - 1);
            long quote = StrategicEquityEngine.GetInvestmentQuote(mS, _equityPercent);
            if (_equityConfirmId >= 0 && _confirmedPrice != quote) ResetConfirmation();
            int start = _equityPage * EquityPageSize;
            int end = Math.Min(candidates.Count, start + EquityPageSize);
            if (total + _equityPercent > StrategicEquityEngine.MaxExternalPercent)
                AddInfoCard(T("外部战略持股总额不得超过 45%"), ColWarnBg, ColWarnText);
            for (int i = start; i < end; i++)
            {
                var pub = candidates[i];
                int id = pub.myID;
                bool confirm = _equityConfirmId == id;
                var card = CreateLayoutCard(ColCard, 66f);
                CreateText(card.transform, pub.GetName() + " · " + T("擅长类型") + "  " + GetGenreName(mS, pub.fanGenre),
                    14, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(10f, -40f), new Vector2(-264f, -2f));
                CreateText(card.transform, T("融资") + "  " + Money(mS, quote) + "   ·   " + _equityPercent + "%",
                    13, FontStyle.Bold, ColGoodText, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(1f, 0f),
                    new Vector2(10f, 4f), new Vector2(-264f, 29f));
                var invite = CreateButton(card.transform, T(confirm ? "确认入股" : "邀约入股"), confirm ? ColBtnWarn : ColBtnGreen,
                    Color.white, 12, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-140f, -20f), new Vector2(-8f, 20f),
                    delegate
                    {
                        long now = StrategicEquityEngine.GetInvestmentQuote(mS, _equityPercent);
                        if (_equityConfirmId != id || _confirmedPrice != now)
                        {
                            ResetConfirmation();
                            _equityConfirmId = id;
                            _confirmedPrice = now;
                            _noticeText = string.Format(T("确认向该厂商出让 {0}% 股权？再次点击确认。"), _equityPercent);
                        }
                        else
                        {
                            ResetConfirmation();
                            string error = StrategicEquityEngine.TryInvite(mS, pub, _equityPercent);
                            _noticeText = T(string.IsNullOrEmpty(error) ? "战略入股签约完成" : error);
                            if (string.IsNullOrEmpty(error)) { _equitySearch = ""; _equityPage = 0; ScrollToStart(); }
                        }
                        RefreshUi();
                    });
                invite.interactable = listed && editable && total + _equityPercent <= StrategicEquityEngine.MaxExternalPercent;
                if (confirm) AddCancelButton(card.transform);
            }
            if (candidates.Count == 0) AddInfoCard(T("未找到匹配厂商"), ColWarnBg, ColWarnText);
            var pager = CreateLayoutCard(ColSubtle, 40f);
            CreateText(pager.transform, string.Format(T("第 {0} / {1} 页"), _equityPage + 1, pageCount),
                13, FontStyle.Bold, ColDark, TextAnchor.MiddleCenter, new Vector2(.25f, 0f), new Vector2(.75f, 1f), Vector2.zero, Vector2.zero);
            Button prev = CreateButton(pager.transform, T("上一页"), ColBtn, ColDark, 12, new Vector2(0f, .5f), new Vector2(0f, .5f),
                new Vector2(8f, -15f), new Vector2(128f, 15f), delegate { ChangePage(Math.Max(0, _equityPage - 1)); });
            Button next = CreateButton(pager.transform, T("下一页"), ColBtn, ColDark, 12, new Vector2(1f, .5f), new Vector2(1f, .5f),
                new Vector2(-128f, -15f), new Vector2(-8f, 15f), delegate { ChangePage(Math.Min(pageCount - 1, _equityPage + 1)); });
            prev.interactable = _equityPage > 0;
            next.interactable = _equityPage < pageCount - 1;
        }

        private static void AddCancelButton(Transform parent)
        {
            CreateButton(parent, T("取消确认"), ColBtn, ColDark, 11, new Vector2(1f, .5f), new Vector2(1f, .5f),
                new Vector2(-256f, -20f), new Vector2(-148f, 20f), delegate { ResetConfirmation(); RefreshUi(); });
        }

        internal static string T(string key)
        {
            if (!_uiTranslateResolved)
            {
                _uiTranslateResolved = true;
                try
                {
                    Type type = Type.GetType("Mgt2SiliconEraWorld.NativeOptimizationWindow, MGT2_SiliconEraWorld");
                    if (type != null) _uiTranslateMethod = type.GetMethod("TranslateForBridge", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new Type[] { typeof(string) }, null);
                }
                catch { _uiTranslateMethod = null; }
            }
            if (_uiTranslateMethod != null)
            {
                try { return (string)_uiTranslateMethod.Invoke(null, new object[] { key }) ?? key; }
                catch { }
            }
            return key;
        }

        private static string GetGenreName(mainScript mS, int genreId)
        {
            try
            {
                if (mS != null && mS.genres_ != null && mS.genres_.genres_FANS != null && genreId >= 0 && genreId < mS.genres_.genres_FANS.Length)
                    return mS.genres_.GetName(genreId);
            }
            catch { }
            return T("未知类型");
        }

        private static void CreateSearchInput(Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, string value, UnityAction<string> onSubmit)
        {
            var go = UiPool.Get("CompanySearch", typeof(RectTransform), typeof(Image), typeof(InputField));
            UiPool.Place(go,parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            Image image = go.GetComponent<Image>(); image.sprite = _roundedSprite; image.type = Image.Type.Sliced; image.color = Color.white;
            VanillaSkinKit.Surface(image, "input");
            var textGo = UiPool.Get("InputText", typeof(RectTransform), typeof(Text)); textGo.transform.SetParent(go.transform, false);
            RectTransform textRt = textGo.GetComponent<RectTransform>(); textRt.anchorMin = Vector2.zero; textRt.anchorMax = Vector2.one; textRt.offsetMin = new Vector2(8f, 2f); textRt.offsetMax = new Vector2(-8f, -2f);
            Text inputText = textGo.GetComponent<Text>(); inputText.font = _font; inputText.fontSize = 13; inputText.color = ColDark; inputText.alignment = TextAnchor.MiddleLeft; inputText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var placeholderGo = UiPool.Get("Placeholder", typeof(RectTransform), typeof(Text)); placeholderGo.transform.SetParent(go.transform, false);
            RectTransform phRt = placeholderGo.GetComponent<RectTransform>(); phRt.anchorMin = Vector2.zero; phRt.anchorMax = Vector2.one; phRt.offsetMin = new Vector2(8f, 2f); phRt.offsetMax = new Vector2(-8f, -2f);
            Text placeholder = placeholderGo.GetComponent<Text>(); placeholder.font = _font; placeholder.fontSize = 13; placeholder.color = ColMuted; placeholder.fontStyle = FontStyle.Italic; placeholder.alignment = TextAnchor.MiddleLeft; placeholder.text = T("搜索公司");
            InputField field = go.GetComponent<InputField>(); _equityInput = field; field.textComponent = inputText; field.placeholder = placeholder; field.lineType = InputField.LineType.SingleLine; field.text = value ?? "";
            field.onEndEdit.AddListener(delegate(string text) { if (onSubmit != null) onSubmit(text); });
        }

        // =====================================================================
        // TAB 1: CUSTOM CROWDFUNDING & PUBLIC BACKLASH
        // =====================================================================
        private static void BuildCrowdfundingTab(mainScript mS)
        {
            AddInfoCard(T("自定义众筹与反噬机制：为开发中游戏自由设定筹款目标。目标越高收益越大，但过度画饼会触发舆论反噬（掉粉、IP 受损），且发售评分低于承诺线将引发支持者口碑崩盘！"), ColCard, ColDark);

            var eligible = CrowdfundingEngine.GetEligibleGames(mS);
            gameScript selected = null;
            for (int i = 0; i < eligible.Count; i++)
            {
                if (eligible[i].myID == _selectedGameId) { selected = eligible[i]; break; }
            }
            if (selected == null && eligible.Count > 0)
            {
                selected = eligible[0];
                _selectedGameId = selected.myID;
            }

            if (selected != null)
            {
                int rows = (eligible.Count + 3) / 4;
                var selCard = CreateLayoutCard(ColCard, 30f + rows * 36f);
                CreateText(selCard.transform, T("选择开发中作品（每款限发起一次）："), 13, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -26f), new Vector2(-12f, -6f));

                for (int i = 0; i < eligible.Count; i++)
                {
                    var game = eligible[i];
                    bool isSelected = game.myID == selected.myID;
                    int column = i % 4;
                    float top = -32f - (i / 4) * 36f;
                    CreateButton(selCard.transform, game.GetNameSimple(),
                        isSelected ? ColBtnActive : ColBtn, isSelected ? Color.white : ColDark, 12,
                        new Vector2(column * 0.25f, 1f), new Vector2((column + 1) * 0.25f, 1f),
                        new Vector2(12f, top - 28f), new Vector2(-8f, top),
                        delegate { _selectedGameId = game.myID; _goalMultiplier = 1f; RefreshUi(); });
                }

                var profile = CrowdfundingEngine.GetIpProfile(mS, selected);
                float maxMultiplier = profile.MaxGoalMultiplier;
                _goalMultiplier = Mathf.Clamp(_goalMultiplier, 0.4f, maxMultiplier);
                long safe = CrowdfundingEngine.ComputeSafeGoalWithProfile(mS, selected, profile);
                long target = (long)Math.Round(safe * (double)_goalMultiplier);
                var risk = CrowdfundingEngine.PreviewRisk(selected, safe, target, profile.IpClout);
                var baselineRisk = CrowdfundingEngine.PreviewRisk(selected, safe, target, 0f);

                var cfgCard = CreateLayoutCard(ColCard, 248f);
                string badge = T(profile.IpTierLabel);
                int stars = Mathf.Clamp(Mathf.CeilToInt(profile.IpPoints / 200f), 0, 5);
                if (profile.IsExistingIp && stars > 0)
                    badge += " · " + new string('★', stars);
                CreateText(cfgCard.transform, badge, 17, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -36f), new Vector2(-12f, -6f));

                string review = profile.PastTitleCount == 0 ? "—" : profile.AvgPastReview.ToString("0.#") + "%";
                string history = string.Format(T("系列营收 {0} · 历史均分 {1}"), Money(mS, profile.FranchiseRevenue), review);
                string trust = string.Format(T("IP 信任加成 +{0} 个百分点"), risk.SuccessChancePct - baselineRisk.SuccessChancePct);
                CreateText(cfgCard.transform, history + "   ·   " + trust, 13, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -62f), new Vector2(-12f, -38f));

                string goals = string.Format(T("安全基准 {0} · 目标 {1} · 倍率 {2:0.00}x / 最高 {3:0.0}x"),
                    Money(mS, risk.SafeGoal), Money(mS, risk.TargetGoal), risk.GoalRatio, maxMultiplier);
                CreateText(cfgCard.transform, goals, 15, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -90f), new Vector2(-12f, -64f));

                float[] presets = { 0.6f, 1.0f, 1.6f, 2.5f, Mathf.Min(4f, maxMultiplier), maxMultiplier };
                int presetCount = maxMultiplier > 4f ? presets.Length : presets.Length - 1;
                for (int p = 0; p < presetCount; p++)
                {
                    float preset = presets[p];
                    bool active = Math.Abs(_goalMultiplier - preset) < 0.05f;
                    CreateButton(cfgCard.transform, preset.ToString("0.0") + "x",
                        active ? ColBtnActive : ColBtn, active ? Color.white : ColDark, 12,
                        new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(12f + p * 86f, -126f), new Vector2(90f + p * 86f, -96f),
                        delegate { _goalMultiplier = preset; RefreshUi(); });
                }

                var decrease = CreateButton(cfgCard.transform, "−0.1x", ColSubtle, ColDark, 12,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-150f, -126f), new Vector2(-85f, -96f),
                    delegate { _goalMultiplier = Mathf.Max(0.4f, _goalMultiplier - 0.1f); RefreshUi(); });
                decrease.interactable = _goalMultiplier > 0.4001f;
                var increase = CreateButton(cfgCard.transform, "+0.1x", ColSubtle, ColDark, 12,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-77f, -126f), new Vector2(-12f, -96f),
                    delegate { _goalMultiplier = Mathf.Min(maxMultiplier, _goalMultiplier + 0.1f); RefreshUi(); });
                increase.interactable = _goalMultiplier < maxMultiplier - 0.0001f;

                Color rBg = risk.GoalRatio <= 1.15f ? ColGoodBg : (risk.GoalRatio <= 1.85f ? ColWarnBg : ColBadBg);
                Color rTxt = risk.GoalRatio <= 1.15f ? ColGoodText : (risk.GoalRatio <= 1.85f ? ColWarnText : ColBadText);
                var rBox = CreateBox(cfgCard.transform, "RiskBox", rBg,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -191f), new Vector2(-12f, -136f));
                string riskText = string.Format(T("风险评估：【{0}】   ·   筹款成功率：{1}%   ·   过度画饼即时反噬风险：{2}%   ·   发售达标评分线：≥{3}%"),
                    T(risk.RiskLabel), risk.SuccessChancePct, risk.ImmediateBacklashRiskPct, risk.RequiredReviewBar);
                CreateText(rBox.transform, riskText, 13, FontStyle.Bold, rTxt, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));

                bool canStart = SiliconEraOpsPlugin.CanMutate(mS) && SiliconEraOpsPlugin.CfgEnableCrowdfunding.Value;
                string terms = mS.multiplayer || mS.mpLobbyOpen ? T("联机模式为只读。")
                    : T("筹备与平台宣传费（4%）：") + Money(mS, risk.CampaignSetupCost) + "   ·   " + T("周期：4 周");
                if (PlatformBridge.FundingConversion(mS) < 1d) terms += "   ·   " + T("抢先体验失信 −50%");
                CreateText(cfgCard.transform, terms, 12, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0f), new Vector2(0.65f, 0f), new Vector2(12f, 10f), new Vector2(0f, 42f));

                Color launchCol = risk.GoalRatio > 2.2f ? ColBtnDanger : (risk.GoalRatio > 1.4f ? ColBtnWarn : ColBtnGreen);
                var launch = CreateButton(cfgCard.transform, T("启动自定义众筹"), launchCol, Color.white, 14,
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-210f, 10f), new Vector2(-12f, 42f),
                    delegate
                    {
                        string message;
                        CrowdfundingEngine.StartCampaign(mS, selected, risk.TargetGoal, out message);
                        _noticeText = message;
                        RefreshUi();
                    });
                launch.interactable = canStart;
            }
            else
            {
                AddInfoCard(T("当前没有可发起新众筹的开发项目（请在开发部门立项新游戏后再开启众筹）。"), ColWarnBg, ColWarnText);
            }

            // Active & Past Campaigns list
            if (OpsState.Campaigns.Count > 0)
            {
                AddSectionTitle(T("众筹项目与发售口碑追踪"));
                foreach (var kv in OpsState.Campaigns)
                {
                    var c = kv.Value;
                    Color cardCol = !c.Finished ? ColCard : (c.OverpromiseBacklashTriggered || c.OutcomeSummary.Contains("翻车") ? ColBadBg : ColGoodBg);
                    var card = CreateLayoutCard(cardCol, 64f);
                    string line1 = string.Format(T("《{0}》   目标：{1}   已筹：{2}   （达标评分线 ≥{3}%）"),
                        c.GameName, mS.GetMoney(c.TargetGoal, true), mS.GetMoney(c.RaisedAmount, true), c.RequiredReview);
                    string line2 = !c.Finished
                        ? string.Format(T("状态：众筹进行中，剩余 {0:d} 周"), c.WeeksLeft)
                        : string.Format(T("结果：{0}"), c.OutcomeSummary);
                    CreateText(card.transform, line1, 13, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -30f), new Vector2(-12f, -6f));
                    CreateText(card.transform, line2, 12, FontStyle.Normal, ColMuted, TextAnchor.LowerLeft,
                        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-12f, 30f));
                }
            }
        }

        // =====================================================================
        // TAB 2: ACTIVITY LOG
        // =====================================================================
        private static string FormatActivity(mainScript main, string line)
        {
            if (line.StartsWith("@SE18|", StringComparison.Ordinal))
            {
                int sep = line.IndexOf('|', 6);
                if (sep < 0) return "";
                string text = T(line.Substring(6, sep-6));
                return sep == line.Length-1 ? text : line.Substring(sep+1) + " · " + text;
            }
            if (!line.StartsWith("@SE17|", StringComparison.Ordinal)) return line;
            string[] fields = line.Split('|');
            int id, stake;
            long amount;
            if (fields.Length != 7 || !int.TryParse(fields[2], out id) || !long.TryParse(fields[3], out amount) ||
                !int.TryParse(fields[4], out stake)) return "";
            try
            {
                var publisher = StrategicEquityEngine.GetPublisher(main, id);
                string name = publisher != null ? publisher.GetName() :
                    System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(fields[5]));
                string value = Money(main, amount);
                switch (fields[1])
                {
                    case "invite": return string.Format(T("战略入股：{0} 获得 {1}% 股权，注资 {2}。"), name, stake, value);
                    case "buyback": return string.Format(T("已支付 {1} 回购 {0} 的战略股权。"), name, value);
                    case "synergy": return string.Format(T("战略协同：{0} 助力《{1}》发售。"), name,
                        System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(fields[6])));
                    case "loss": return string.Format(T("季度亏损 {1}，{0} 本季度无分红。"), name, value);
                    case "dividend": return string.Format(T("{0} 收到季度分红 {1}。"), name, value);
                    case "missed": return string.Format(T("现金不足，未能向 {0} 支付季度分红 {1}。"), name, value);
                }
            }
            catch (FormatException) { return ""; }
            return "";
        }

        private static void BuildLogTab(mainScript main)
        {
            if (OpsState.ActivityLog.Count == 0)
            {
                AddInfoCard("暂无运营动态记录。开启子公司运营或发起众筹后，每周进展将实时记录于此。", ColCard, ColMuted);
                return;
            }
            for (int i = 0; i < OpsState.ActivityLog.Count; i++)
            {
                string row = OpsState.ActivityLog[i];
                string entry = FormatActivity(main, row);
                if (string.IsNullOrEmpty(entry)) continue;
                bool isBad = row.StartsWith("@SE17|missed|", StringComparison.Ordinal) ||
                    row.StartsWith("@SE17|loss|", StringComparison.Ordinal) || entry.Contains("反噬") || entry.Contains("失败");
                AddInfoCard(entry, isBad ? ColBadBg : ColCard, isBad ? ColBadText : ColDark);
            }
        }

        // =====================================================================
        // UGUI BUILDER HELPERS
        // =====================================================================
        private static GameObject CreateBox(Transform parent, string name, Color col, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = UiPool.Get(name, typeof(RectTransform), typeof(Image));
            UiPool.Place(go,parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = col;
            VanillaSkinKit.Surface(img, name == "Header" ? "header" : "card");
            return go;
        }

        private static GameObject CreateLayoutCard(Color col, float height)
        {
            var go = UiPool.Get("Card", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            UiPool.Place(go,_contentArea);
            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = col;
            VanillaSkinKit.Surface(img, "card");
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return go;
        }

        private static void AddInfoCard(string text, Color bg, Color fg)
        {
            var card = CreateLayoutCard(bg, 46f);
            CreateText(card.transform, text, 13, FontStyle.Normal, fg, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(12f, 4f), new Vector2(-12f, -4f));
        }

        private static void AddSectionTitle(string title)
        {
            var card = CreateLayoutCard(ColSubtle, 30f);
            CreateText(card.transform, title, 13, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));
        }

        private static Text CreateText(Transform parent, string text, int size, FontStyle style, Color col, TextAnchor align,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = UiPool.Get("Txt", typeof(RectTransform), typeof(Text));
            UiPool.Place(go,parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.fontSize = Mathf.Max(size, 13);
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            UiPool.Label(t, text);
            t.font = VanillaSkinKit.FontOr(_font);
            t.raycastTarget = false;
            VanillaSkinKit.Fit(t);
            return t;
        }

        private static Button CreateButton(Transform parent, string label, Color bg, Color fg, int size,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, UnityAction onClick)
        {
            var go = UiPool.Get("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
            UiPool.Place(go,parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = bg;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            VanillaSkinKit.StyleButton(btn, label == "关闭" ? "close" : label == "◀" ? "left" : label == "▶" ? "right" : "button");
            if (onClick != null) btn.onClick.AddListener(onClick);
            Text caption = CreateText(go.transform, label == "关闭" || label == "◀" || label == "▶" ? "" : label, size, FontStyle.Bold, fg, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f));
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 10;
            caption.resizeTextMaxSize = Mathf.Max(size, 13);
            return btn;
        }
    }
}
