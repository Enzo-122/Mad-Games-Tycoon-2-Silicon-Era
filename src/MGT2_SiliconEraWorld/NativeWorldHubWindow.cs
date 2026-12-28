using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SiliconEra.UI;

namespace Mgt2SiliconEraWorld
{
    // 100% Native Unity UGUI Living World Hub (Ctrl + Shift + W):
    // Tab 0: Live Player Community, Press Reviews & Rival Reactions
    // Tab 1: Game Patent Office & IP Licensing / Cross-Studio Crossovers
    // Tab 2: Rival Studios, Personalities, Agendas & Executive Diplomacy
    // Tab 3: Choice-Driven Dynamic Industry Events
    internal static partial class NativeWorldHubWindow
    {
        private static GameObject _root;
        private static RectTransform _contentArea;
        private static Text _statusBanner;
        private static Image[] _tabImgs;
        private static Text[] _tabLbls;

        private static Font _font;
        private static Sprite _roundedSprite;
        private static Transform _canvasRoot;

        private static int _activeTab;
        private static Text _heading;
        private static Text _difficultyBadge;
        private static Button _workbenchButton;
        private static bool _focusedPage;
        private const string FullHeading = "硅谷纪元 · 行业生态中心（AI 评测 / 专利引擎评奖 / 宿敌狙击 / 动态事件 / 剧情工坊）";
        private static float _nextRefresh;
        private static string _noticeText = "";
        private static int _communityFilter;

        private static int _selectedIpGameId = -1;
        private static int _selectedPartnerId = -1;
        private static bool _showWorldContextPreview;
        private static int _expandedReviewId = -1;
        private static int _contextReviewGameId = -1;

        // v1.3.0 Game Story Workshop UI state
        private static int _storySelectedGameId = -1;
        private static bool _storyShowChronicle;
        private static readonly int[] _storyDraftSlots = new int[5];
        private static int _storyDraftLoadedGameId = -1;
        private static int _storyDraftSession;
        private static bool _lastExactPreview;
        private static bool ExactPreview
        {
            get { return SiliconEraWorldPlugin.CfgShowExactStoryNumbers != null && SiliconEraWorldPlugin.CfgShowExactStoryNumbers.Value; }
        }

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
        private static readonly Color ColInfoBg = new Color32(218, 236, 254, 255);
        private static readonly Color ColInfoText = new Color32(24, 82, 160, 255);

        internal static Transform CanvasRoot { get { return _canvasRoot; } }
        internal static Font ThemeFont { get { return _font; } }
        internal static Sprite RoundedSprite { get { return _roundedSprite; } }

        internal static bool IsOpen
        {
            get { return _root != null && _root.activeSelf; }
        }

        internal static bool EnsureThemeReady()
        {
            _canvasRoot = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas();
            if (_font == null)
            {
                var mS = SiliconEraWorldPlugin.GetMainCached();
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
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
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
            // Fallback: pick first reasonably sized RectTransform child (dialog box) rather than fullscreen dimmer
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
            WorldMenuOverlay.Bind(parentMenu, btnName, label, delegate { OpenTab(tabIdx); });
        }

        internal static void ToggleTab(int tabIdx)
        {
            if (IsOpen && _activeTab == tabIdx) { Close(); return; }
            OpenTab(tabIdx);
        }

        internal static void OpenTab(int tabIdx)
        {
            OpenPage(tabIdx, null, -1, false);
        }

        internal static void OpenFocused(int tabIdx)
        {
            OpenPage(tabIdx, tabIdx == 1 ? "专利局" : "剧情工坊", -1, false);
        }

        internal static void OpenReviewForGame(gameScript game)
        {
            if (game == null) { OpenTab(0); return; }
            bool found = false;
            for (int i = 0; i < WorldState.AiReviews.Count; i++)
                if (WorldState.AiReviews[i].GameId == game.myID) { found = true; break; }
            if (!found && game.mS_ != null && !game.mS_.multiplayer && !game.mS_.mpLobbyOpen)
                AiReviewEngine.DispatchLaunchReview(game.mS_, game, true);
            _expandedReviewId = -1;
            OpenPage(0, "AI 深度评测", game.myID, false);
        }

        internal static void OpenStoryChronicle()
        {
            OpenPage(4, "剧情编年史", -1, true);
        }

        private static void OpenPage(int tabIdx, string heading, int reviewId, bool history)
        {
            SiliconEraDockAndHubBridge.ClosePlatform();
            if (!EnsureThemeReady()) return;
            NativeOptimizationWindow.Close();
            NextGenResearchWindow.Close();
            if (_root == null) BuildWindow();
            ResetSnipeChoice();
            _activeTab = tabIdx;
            _contextReviewGameId = reviewId;
            _storyShowChronicle = history;
            _focusedPage = heading != null;
            _heading.text = heading ?? FullHeading;
            _root.transform.Find("TabBar").gameObject.SetActive(!_focusedPage);
            _workbenchButton.gameObject.SetActive(!_focusedPage);
            _workbenchButton.GetComponentInChildren<Text>(true).text = NativeOptimizationWindow.TranslateForBridge("制作优化工作台 [Ctrl+Shift+O]");
            var scroll = _root.transform.Find("Scroll").GetComponent<ScrollRect>();
            ((RectTransform)scroll.transform).offsetMax = new Vector2(-12f, _focusedPage ? -54f : -96f);
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
            _contentArea.anchoredPosition = Vector2.zero;
            _noticeText = "";
            WorldAlertHud.HideToast();
            _root.SetActive(true);
            WorldWindowDragHandle.FitAndClamp((RectTransform)_root.transform);
            _root.transform.SetAsLastSibling();
            RefreshIfChanged();
            _nextRefresh = Time.unscaledTime + 1.0f;
        }

        internal static void Close()
        {
            if (_root != null) _root.SetActive(false);
        }

        internal static void ResetUiState()
        {
            Close();
            if (_root) UnityEngine.Object.Destroy(_root);
            _root=null;_contentArea=null;_statusBanner=null;_heading=null;
            _difficultyBadge = null;
            _tabImgs=null;_tabLbls=null;_workbenchButton=null;
            _bound = false;
            ResetFilmUi();
            _openReputation = false;
            _leadId = -1;
            ResetSnipeChoice();
            _communityFilter = 0;
            _expandedThread = null;
            _selectedIpGameId = -1;
            _host = _guest = -1; _theme = 0;
            _selectedPartnerId = -1;
            _expandedReviewId = -1;
            _storySelectedGameId = -1;
            _storyDraftLoadedGameId = -1;
            _storyShowChronicle = false;
            _noticeText = "";
            for (int k = 0; k < _storyDraftSlots.Length; k++) _storyDraftSlots[k] = 0;
        }

        // Only rebuild visible cards when their data changes. UI actions refresh immediately.
        private static long _displayKey, _structureKey;
        private static CommunityPost _expandedThread;
        private static CommunityPost _originalThread;
        private static string _threadNotice;
        private static string _threadNoticeLanguage;
        private static bool _bound;
        private static long ReadStructureKey()
        {
            unchecked
            {
                long key = UiPool.LanguageKey * 31L + _activeTab;
                key = key * 31 + UiPool.GamesKey(SiliconEraWorldPlugin.GetMainCached());
                key = key * 31 + (_focusedPage ? 1 : 0);
                key = key * 31 + _contextReviewGameId;
                key = key * 31 + _communityFilter;
                if (_activeTab == 0 && _communityFilter == 3)
                    key = key * 311 + _onlinePage * 3 + _onlineType;
                if (_activeTab == 0)
                {
                    key = key * 31 + (_showWorldContextPreview ? 1 : 0);
                    key = key * 31 + (StudioReputationEngine.Enabled ? 1 : 0);
                    key = key * 31 + (CommunityPromptStore.HasLegacyStylePatch ? 1 : 0);
                    key = key * 31 + WorldState.Feed.Count;
                    key = key * 31 + WorldState.AiReviews.Count;
                    key = key * 31 + (_expandedThread == null ? 0 : _expandedThread.GetHashCode());
                    key = key * 31 + (_originalThread == null ? 0 : _originalThread.GetHashCode());
                    key = key * 31 + (_expandedThread == null ? 0 : _expandedThread.Replies.Count);
                    for (int i = 0; i < WorldState.Feed.Count; i++)
                    {
                        var p = WorldState.Feed[i];
                        if (p == null) continue;
                        // Equal-length feeds can replace a visible thread without changing its type.
                        // The pooled action must then bind to the new post, not the previous object.
                        key = key * 31 + p.GetHashCode();
                        key = key * 31 + (int)p.Kind;
                        key = key * 31 + (p.Replies.Count > 0 ? 1 : 0);
                        key = key * 31 + (p.ActionGameId >= 0 ? 1 : 0);
                    }
                }
                key = key * 31 + _expandedReviewId;
                key = key * 31 + _selectedIpGameId;
                key = key * 31 + _storySelectedGameId;
                key = key * 31 + (_storyShowChronicle ? 1 : 0);
                key = key * 31 + WorldState.Stories.Count;
                key = key * 31 + WorldState.IpDeals.Count;
                key = key * 31 + WorldState.Patents.Count;
                key = key * 31 + FilmUiStructureKey();
                if (_activeTab == 2) key = key * 31 + SnipeKey(SiliconEraWorldPlugin.GetMainCached(), false);
                if (_activeTab == 3) key = key * 31 + CopycatUi.LegalCount;
                if (_activeTab == 5) key = key * 31 + EarlyAccessStructureKey(SiliconEraWorldPlugin.GetMainCached());
                return key;
            }
        }
        private static void RefreshIfChanged()
        {
            if (!_bound || _structureKey!=ReadStructureKey() || _displayKey!=ReadDisplayKey()) RefreshUi();
            RefreshFilmFunds(SiliconEraWorldPlugin.GetMainCached());
        }
        private static long ReadDisplayKey()
        {
            mainScript main = SiliconEraWorldPlugin.GetMainCached();
            if (main == null) return long.MinValue;
            unchecked
            {
                long key = (main.year * 13L + main.month) * 6L + main.week;
                key = key * 31 + StudioDifficulty.Mode;
                key = key * 31 + (_noticeText ?? "").GetHashCode();
                key = key * 31 + (_threadNotice ?? "").GetHashCode();
                key = key * 31 + FilmAdaptationEngine.Revision;
                key = key * 31 + (main.multiplayer || main.mpLobbyOpen ? 1 : 0);
                key = key * 31 + WorldState.NextId;
                key = key * 31 + WorldState.CountPendingEvents();
                key = key * 31 + WorldState.AiReviews.Count;
                key = key * 31 + (AiReviewEngine.IsBusy ? 1 : 0);
                key = key * 31 + AiReviewEngine.ActiveContinueCount;
                key = key * 31 + WorldState.Feed.Count;
                key = key * 31 + OpinionEngine.Revision;
                if (_activeTab == 2) key = key * 31 + SnipeKey(main,true);
                if (_activeTab == 3) key = key * 31 + CopycatUi.LegalKey(main);
                if (_activeTab == 5) key = key * 31 + EarlyAccessDisplayKey(main);
                if (_expandedThread != null) key = key * 31 + _expandedThread.Replies.Count;
                if (AiReviewEngine.LastStatusMessage != null) key = key * 31 + AiReviewEngine.LastStatusMessage.GetHashCode();
                return key;
            }
        }

        internal static void TickWhileOpen()
        {
            if (!IsOpen) return;
            RefreshWindowBounds();
            // Don't auto-rebuild DOM every 1.5s while the player is scrolling & picking Story Workshop tags!
            if (_activeTab == 4)
            {
                if (_lastExactPreview != ExactPreview) RefreshUi();
                return;
            }
            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 1.5f;
                LivingWorldAndAiEngine.DrainLlmQueue();
                RefreshIfChanged();
            }
        }

        private static void BuildWindow()
        {
            _bound = false;
            _root = new GameObject("MGT2_SiliconEraWorldHub", typeof(RectTransform), typeof(Image));
            _root.transform.SetParent(_canvasRoot, false);
            var rt = _root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(920f, 650f);
            rt.anchoredPosition = Vector2.zero;

            var bg = _root.GetComponent<Image>();
            bg.sprite = _roundedSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ColBg;
            VanillaSkinKit.Surface(bg, "window");

            var ol = _root.AddComponent<Outline>();
            ol.effectColor = new Color32(42, 58, 78, 220);
            ol.effectDistance = new Vector2(2f, -2f);

            // Header
            var hdr = CreateBox(_root.transform, "Header", ColHeader, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -46f), Vector2.zero);
            hdr.AddComponent<WorldWindowDragHandle>().Initialize(rt);
            _heading = CreateText(hdr.transform, FullHeading, 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-482f, 0f));

            VanillaSkinKit.Title(_heading, "world");
            GameObject badge = CreateBox(hdr.transform, "StudioDifficulty", ColMuted,
                new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-470f, -13f), new Vector2(-305f, 13f));
            _difficultyBadge = CreateText(badge.transform, StudioDifficulty.Label, 13, FontStyle.Bold, Color.white,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(3f, 0f), new Vector2(-3f, 0f));
            _workbenchButton = CreateButton(hdr.transform, NativeOptimizationWindow.TranslateForBridge("制作优化工作台 [Ctrl+Shift+O]"), ColBtnGreen, Color.white, 11,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-296f, -14f), new Vector2(-90f, 14f),
                delegate { Close(); NativeOptimizationWindow.Open(); });

            CreateButton(hdr.transform, "关闭", ColBtnDanger, Color.white, 13,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-78f, -14f), new Vector2(-12f, 14f),
                delegate { Close(); });

            // Keep the same 920-unit frame and two 12-unit margins.
            var tabBar = CreateBox(_root.transform, "TabBar", ColSubtle, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -88f), new Vector2(0f, -46f));
            string[] titles = new string[] { "社区与媒体热评", "专利、引擎与评奖", "行业宿敌与狙击", "动态事件中心", "剧情设定工坊", "抢先体验" };
            _tabImgs = new Image[titles.Length];
            _tabLbls = new Text[titles.Length];
            float tw = (896f - 9f * (titles.Length - 1)) / titles.Length;
            for (int i = 0; i < titles.Length; i++)
            {
                int idx = i;
                var b = CreateButton(tabBar.transform, titles[i], ColBtn, ColDark, 13,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f + i * (tw + 9f), -20f), new Vector2(12f + i * (tw + 9f) + tw, 20f),
                    delegate {
                        ResetSnipeChoice();
                        _activeTab = idx; _noticeText = ""; RefreshUi();
                        var viewport = _contentArea.GetComponentInParent<ScrollRect>();
                        if (viewport) { viewport.StopMovement(); viewport.verticalNormalizedPosition = 1f; }
                        _contentArea.anchoredPosition=Vector2.zero;
                    });
                _tabImgs[i] = b.GetComponent<Image>();
                _tabLbls[i] = b.GetComponentInChildren<Text>();
            }

            // Status footer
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
            scrollGo.GetComponent<Image>().color = new Color32(242, 245, 248, 255);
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

            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = _contentArea;
            sr.viewport = srt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 32f;
            sr.movementType = ScrollRect.MovementType.Clamped;
        }

        private static void RefreshUi()
        {
            _lastExactPreview = ExactPreview;
            _displayKey = ReadDisplayKey();
            if (_root == null || _contentArea == null) return;
            RefreshDifficultyBadge();

            int pending = WorldState.CountPendingEvents() + CopycatUi.LegalCount;
            int blitzes = WorldState.CountActiveBlitzes();
            string[] titles = new string[]
            {
                "社区与媒体热评",
                "专利、引擎与评奖",
                blitzes > 0 ? ("行业宿敌与狙击 (" + blitzes + ")") : "行业宿敌与狙击",
                pending > 0 ? ("动态事件中心 (" + pending + ")") : "动态事件中心",
                WorldState.Stories.Count > 0 ? ("剧情设定工坊 (" + WorldState.Stories.Count + ")") : "剧情设定工坊",
                Commerce.T("抢先体验","Early Access")
            };
            for (int i = 0; i < titles.Length; i++)
            {
                bool sel = (i == _activeTab);
                bool alertTab = (i == 3 && pending > 0) || (i == 2 && blitzes > 0);
                _tabImgs[i].color = sel ? ColBtnActive : (i == 3 && pending > 0 ? ColBtnWarn : (i == 2 && blitzes > 0 ? ColBtnDanger : ColBtn));
                _tabLbls[i].color = (sel || alertTab) ? Color.white : ColDark;
                _tabLbls[i].text = titles[i];
            }

            using (UiPool.Begin(_contentArea, _activeTab, _bound && _structureKey==ReadStructureKey()))
            {
                var mS = SiliconEraWorldPlugin.GetMainCached();
                if (mS == null)
                {
                    AddInfoCard("游戏尚未进入存档，请先开始或读取存档。", ColWarnBg, ColWarnText, 46f);
                    return;
                }

                LivingWorldAndAiEngine.EnsureRivalsSeeded(mS);
                LivingWorldAndAiEngine.DrainLlmQueue();

                if (_activeTab == 0) BuildCommunityTab(mS);
                else if (_activeTab == 1) BuildPatentsAndIpTab(mS);
                else if (_activeTab == 2) BuildRivalsTab(mS);
                else if (_activeTab == 3) BuildEventsTab(mS);
                else if (_activeTab == 5) BuildEarlyAccessTab(mS);
                else BuildStoryWorkshopTab(mS);

                string notice = _activeTab == 0 && !string.IsNullOrEmpty(_threadNotice) && _threadNoticeLanguage == AiReviewEngine.DetectActiveLang()
                    ? _threadNotice : _noticeText;
                _statusBanner.text = string.IsNullOrEmpty(notice)
                    ? OpinionEngine.CommunityCopy("快捷键：Ctrl+Shift+W 行业生态中心 · Ctrl+Shift+G 剧情设定工坊 · Esc 关闭",
                        "Ctrl+Shift+W World Hub · Ctrl+Shift+G Story Workshop · Esc Close")
                    : notice;
            }
            _structureKey=ReadStructureKey();
            _displayKey=ReadDisplayKey();
            _bound=true;
        }

        internal static void RefreshDifficultyBadge()
        {
            if (_difficultyBadge != null) _difficultyBadge.text = StudioDifficulty.Label;
        }

        // =====================================================================
        // TAB 0: LIVE PLAYER COMMUNITY, WORLD-AWARE AI PRESS & BRIDGE CONTROL
        // =====================================================================
        private static void BuildCommunityTab(mainScript mS)
        {
            if (_contextReviewGameId >= 0) { BuildDossiers(mS); return; }
            BuildOpinionBar(mS);
            if (_communityFilter == 3) { BuildOnlineMarket(mS); return; }
            // Put the latest opinions in view immediately. A long review must never
            // push the active filter or a freshly generated bulletin off screen.
            if (_communityFilter == 2) { BuildPostList(0, int.MaxValue); return; }
            BuildReputationWall(mS);
            BuildPostList(0, 2);
            BuildPressControls(mS);
            BuildDossiers(mS);
            BuildFilmArchive(mS, true);
            BuildPostList(2, int.MaxValue);
        }

        private static void BuildOpinionBar(mainScript mS)
        {
            int player = WorldState.PlayerSentiment;
            int investor = WorldState.InvestorSentiment;
            var card = CreateLayoutCard(ColInfoBg, 132f);
            CreateText(card.transform, NativeOptimizationWindow.TranslateForBridge("全网舆论与股吧晴雨表") + "   ·   " + NativeOptimizationWindow.TranslateForBridge("玩家口碑") + " " + (player >= 0 ? "+" : "") + player + "   ·   " + NativeOptimizationWindow.TranslateForBridge("股民信心") + " " + (investor >= 0 ? "+" : "") + investor,
                14, FontStyle.Bold, ColInfoText, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -36f), new Vector2(-12f, -6f));
            string effect = player >= 35 ? NativeOptimizationWindow.TranslateForBridge("正向口碑提升新作热度并带来周涨粉") : (player <= -35 ? NativeOptimizationWindow.TranslateForBridge("负面口碑压低新作热度并提高评测挑剔度") : NativeOptimizationWindow.TranslateForBridge("当前口碑影响较轻"));
            effect += "   ·   " + NativeOptimizationWindow.TranslateForBridge("股民信心影响评测语气，不改变股价");
            CreateText(card.transform, effect, 12, FontStyle.Normal, ColDark, TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 70f), new Vector2(-12f, 94f));
            string[] labels = new string[] { "全部", "媒体与玩家", "股吧热议" };
            for (int i = 0; i < labels.Length; i++)
            {
                int filter = i;
                CreateButton(card.transform, NativeOptimizationWindow.TranslateForBridge(labels[i]),
                    _communityFilter == i ? ColBtnActive : ColBtn, _communityFilter == i ? Color.white : ColDark, 12,
                    Vector2.zero, Vector2.zero, new Vector2(12f + i * 148f, 38f), new Vector2(152f + i * 148f, 66f),
                    delegate { _communityFilter = filter; _noticeText = ""; SetThreadNotice(null); RefreshUi(); });
            }
            CreateButton(card.transform, OnlineLabel("NPC 网游活跃榜","NPC online chart"),
                _communityFilter == 3 ? ColBtnActive : ColBtn, _communityFilter == 3 ? Color.white : ColDark,
                12,Vector2.zero,Vector2.zero,new Vector2(456f,38f),new Vector2(654f,66f),OpenOnlineMarket);
            var brief = CreateButton(card.transform, NativeOptimizationWindow.TranslateForBridge("生成当前局势舆论速报"),
                ColBtnGreen, Color.white, 12, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-338f, 6f), new Vector2(-12f, 34f), delegate
                {
                    string msg;
                    OpinionEngine.GenerateBriefing(mS, out msg);
                    SetThreadNotice(null);
                    _noticeText = msg;
                    RefreshUi();
                });
            brief.interactable = OpinionEngine.CanWrite(mS);
            CreateButton(card.transform, OpinionEngine.CommunityText("福布斯财富榜"), ColBtn, ColDark, 12,
                Vector2.zero, Vector2.zero, new Vector2(12f, 6f), new Vector2(192f, 34f), ForbesRankingWindow.Open);
        }

        internal static void ClearCommunitySession()
        {
            _expandedThread = null;
            _originalThread = null;
            _threadNotice = null;
            _threadNoticeLanguage = null;
            _noticeText = "";
        }

        internal static void OnThreadContinued(CommunityPost post)
        {
            if (_expandedThread != post) _originalThread = null;
            _expandedThread = post;
        }

        internal static void SetThreadNotice(string notice)
        {
            _threadNotice = notice;
            _threadNoticeLanguage = AiReviewEngine.DetectActiveLang();
        }

        private static void ConfigureMultilineText(Text t)
        {
            if (t == null) return;
            t.resizeTextForBestFit = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private static float MeasureMultilineHeight(Text t, float maxWidth)
        {
            if (t == null) return 22f;
            var settings = t.GetGenerationSettings(new Vector2(maxWidth, 0f));
            settings.resizeTextForBestFit = false;
            settings.horizontalOverflow = HorizontalWrapMode.Wrap;
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            float ppu = t.pixelsPerUnit > 0.001f ? t.pixelsPerUnit : 1f;
            return t.cachedTextGeneratorForLayout.GetPreferredHeight(t.text, settings) / ppu;
        }

        private static void BuildPressControls(mainScript mS)
        {
            if (CommunityPromptStore.HasLegacyStylePatch)
            {
                AddInfoCard(
                    OpinionEngine.CommunityCopy("检测到旧版 MGT2_WorldCommunityStyle.dll，请移除该文件以避免重复挂载和 F10 快捷键冲突。",
                        "Legacy MGT2_WorldCommunityStyle.dll detected. Remove it to avoid duplicate hooks and F10 shortcut conflicts."),
                    ColWarnBg, ColWarnText, 56f);
            }

            // v1.2.0 AI Deep Press & Living World Bridge Control Panel
            bool llmOn = SiliconEraWorldPlugin.CfgLlmEnabled.Value;
            string llmMode = llmOn
                ? OpinionEngine.CommunityCopy("实时 AI 已开启 · 模型 {0} · 并发上限 {1} · 提示词 BepInEx/config/SiliconEra_LLM_*.txt",
                    "Live AI · Model {0} · Concurrent requests {1} · Prompts BepInEx/config/SiliconEra_LLM_*.txt",
                    SiliconEraWorldPlugin.CfgLlmModel.Value, AiReviewEngine.MaxConcurrentRequests)
                : OpinionEngine.CommunityCopy("当前使用离线评测。按 F1 → Silicon Era Living World 可设置实时 AI。",
                    "Offline reviews are active. To set up live AI, open F1 → Silicon Era Living World.");
            string statusLine = !string.IsNullOrEmpty(AiReviewEngine.LastStatusMessage)
                ? "\n" + AiReviewEngine.LastStatusMessage : "";

            var ctrlCard = CreateLayoutCard(ColInfoBg, 94f);
            CreateText(ctrlCard.transform, llmMode + statusLine, 12, FontStyle.Normal, ColInfoText, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -54f), new Vector2(-12f, -6f));

            CreateButton(ctrlCard.transform, OpinionEngine.CommunityCopy("为最新发售游戏生成深度评测", "Review latest release"), ColBtnGreen, Color.white, 12,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 8f), new Vector2(280f, 36f),
                delegate
                {
                    string msg;
                    AiReviewEngine.GenerateReviewForLatestPlayerGame(mS, out msg);
                    SetThreadNotice(null);
                    _noticeText = msg;
                    RefreshUi();
                });

            CreateButton(ctrlCard.transform, _showWorldContextPreview
                ? OpinionEngine.CommunityCopy("隐藏世界上下文预览", "Hide world context")
                : OpinionEngine.CommunityCopy("预览注入 AI 的行业世界状态", "Preview AI world context"),
                _showWorldContextPreview ? ColBtnWarn : ColBtnActive, Color.white, 12,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(290f, 8f), new Vector2(560f, 36f),
                delegate
                {
                    _showWorldContextPreview = !_showWorldContextPreview;
                    RefreshUi();
                });

            CreateButton(ctrlCard.transform, AiReviewEngine.IsBusy
                ? OpinionEngine.CommunityCopy("AI 请求中…", "AI working…")
                : OpinionEngine.CommunityCopy("测试 AI 接口连通性", "Test AI connection"),
                llmOn ? ColBtnActive : ColSubtle, llmOn ? Color.white : ColMuted, 12,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(570f, 8f), new Vector2(868f, 36f),
                delegate
                {
                    SetThreadNotice(null);
                    if (!llmOn)
                    {
                        _noticeText = OpinionEngine.CommunityCopy("请先按 F1 → Silicon Era Living World 开启 EnableLiveLlmReviews 并填入 API Key 或本地 Ollama 地址。",
                            "Open F1 → Silicon Era Living World to enable EnableLiveLlmReviews and set an API key or local Ollama address.");
                    }
                    else
                    {
                        AiReviewEngine.TestConnectionAsync();
                        _noticeText = AiReviewEngine.LastStatusMessage;
                    }
                    RefreshUi();
                });

            // Optional inline World Context Bridge preview (live snapshot fed into AI reviews!)
            if (_showWorldContextPreview)
            {
                string ctx = WorldContextBridge.BuildWorldContext(mS, 6, 6, 6, 4);
                if (string.IsNullOrEmpty(ctx))
                    ctx = "【行业世界状态】当前存档尚无专利、宿敌狙击或社区热帖，游玩几周或发售首作后自动填充。";
                var ctxCard = CreateLayoutCard(ColWarnBg, 90f);
                Text ctxText = CreateText(ctxCard.transform, ctx, 11, FontStyle.Normal, ColDark, TextAnchor.UpperLeft,
                    Vector2.zero, Vector2.one, new Vector2(12f, 8f), new Vector2(-12f, -8f));
                ConfigureMultilineText(ctxText);
                float measuredCtx = MeasureMultilineHeight(ctxText, 816f);
                var ctxLe = ctxCard.GetComponent<LayoutElement>();
                ctxLe.minHeight = ctxLe.preferredHeight = Mathf.Max(84f, Mathf.Ceil(measuredCtx) + 22f);
            }

        }

        private static void BuildDossiers(mainScript mS)
        {
            // v1.2.0 Era-Locked 3-Outlet Deep Press & Player Review Dossiers
            int contextualReviewCount = 0;
            for (int i = 0; i < WorldState.AiReviews.Count; i++)
                if (_contextReviewGameId < 0 || WorldState.AiReviews[i].GameId == _contextReviewGameId) contextualReviewCount++;
            if (contextualReviewCount > 0)
            {
                AddSectionTitle("时代深度首发评测特刊（三家分歧媒体 + 玩家口碑 + 行业世界联动）");
                int shownRev = 0;
                for (int i = 0; i < WorldState.AiReviews.Count && shownRev < 5; i++)
                {
                    var rev = WorldState.AiReviews[i];
                    if (_contextReviewGameId >= 0 && rev.GameId != _contextReviewGameId) continue;
                    bool expanded = (_expandedReviewId == rev.Id) || (shownRev == 0 && _expandedReviewId == -1);
                    shownRev++;
                    string badge = rev.FromLlm ? "[AI 实时大模型]" : "[世界感知离线版]";
                    string trail = (!string.IsNullOrEmpty(rev.TrailblazerVerdict) && rev.TrailblazerVerdict != "无开创性" && rev.TrailblazerVerdict != "None")
                        ? (" · 开创性：" + rev.TrailblazerVerdict)
                        : "";

                    if (!expanded)
                    {
                        var capId = rev.Id;
                        var mini = CreateLayoutCard(rev.Score >= 80 ? ColGoodBg : (rev.Score < 65 ? ColBadBg : ColCard), 48f);
                        CreateText(mini.transform, "[" + rev.Year + "Y W" + rev.Week + "] " + badge + " 《" + rev.GameName + "》 综合评分 " + rev.Score + "/100" + trail,
                            13, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                            Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-120f, 0f));
                        CreateButton(mini.transform, "展开全文", ColBtnActive, Color.white, 11,
                            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-106f, -13f), new Vector2(-12f, 13f),
                            delegate { _expandedReviewId = capId; RefreshUi(); });
                    }
                    else
                    {
                        int lines = 2;
                        for (int c = 0; c < rev.FullText.Length; c++) if (rev.FullText[c] == '\n') lines++;
                        float cardH = Mathf.Clamp(lines * 19f + 68f, 175f, 390f);
                        var full = CreateLayoutCard(rev.Score >= 80 ? ColGoodBg : (rev.Score < 65 ? ColBadBg : ColCard), cardH);
                        CreateText(full.transform, "[" + rev.Year + "Y W" + rev.Week + "] " + badge + " 《" + rev.GameName + "》 综合评分 " + rev.Score + "/100" + trail,
                            14, FontStyle.Bold, rev.Score >= 80 ? ColGoodText : (rev.Score < 65 ? ColBadText : ColDark), TextAnchor.UpperLeft,
                            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -30f), new Vector2(-115f, -6f));
                        CreateButton(full.transform, "收起", ColSubtle, ColDark, 11,
                            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-88f, -30f), new Vector2(-12f, -6f),
                            delegate { _expandedReviewId = -2; RefreshUi(); });
                        Text reviewBody = CreateText(full.transform, CrossoverPress.Display(rev), 12, FontStyle.Normal, ColDark, TextAnchor.UpperLeft,
                            new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 8f), new Vector2(-12f, -34f));
                        ConfigureMultilineText(reviewBody);
                        float measured = MeasureMultilineHeight(reviewBody, 816f);
                        var cardLayout = full.GetComponent<LayoutElement>();
                        cardLayout.minHeight = cardLayout.preferredHeight = Mathf.Max(cardH, 54f + Mathf.Ceil(measured));
                    }
                }
            }

            if (_contextReviewGameId >= 0)
            {
                if (contextualReviewCount == 0) AddInfoCard("本作暂无深度评测。", ColCard, ColMuted, 48f);
                return;
            }

        }

        private static void BuildPostList(int skip, int limit)
        {
            int matching = 0;
            int shown = 0;
            for (int i = 0; i < WorldState.Feed.Count && shown < limit; i++)
            {
                var post = WorldState.Feed[i];
                bool forum = post.Kind == PostKind.InvestorForum;
                if (_communityFilter == 1 && forum || _communityFilter == 2 && !forum) continue;
                if (matching++ < skip) continue;
                if (shown++ == 0 && skip == 0)
                    AddSectionTitle(_communityFilter == 2 ? NativeOptimizationWindow.TranslateForBridge("股吧热议") :
                        OpinionEngine.CommunityCopy("实时社区热帖与大厂舆论动态", "Community and industry discussions"));
                Color bg = post.Sentiment > 0 ? ColGoodBg : (post.Sentiment < 0 ? ColBadBg : ColCard);
                Color titleColor = post.Sentiment > 0 ? ColGoodText : (post.Sentiment < 0 ? ColBadText : ColDark);
                var card = CreateLayoutCard(bg, 94f);
                string meta = OpinionEngine.CommunityCopy("[{0}Y W{1}] {2}{3}   ·   点赞 {4:N0}",
                    "[{0}Y W{1}] {2}{3}   ·   {4:N0} likes",
                    post.Year, post.Week, OpinionEngine.PostAuthor(post), post.FromLlm ? " [LLM]" : "", post.Upvotes);
                CreateText(card.transform, meta, 11, FontStyle.Bold, ColMuted, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), Vector2.one, new Vector2(12f, -24f), new Vector2(-12f, -4f));
                OpinionEngine.PopulateReplies(post);
                string tag = OpinionEngine.CommunityText(post.TopicTag);
                bool original = _expandedThread == post && _originalThread == post;
                string heading = (string.IsNullOrEmpty(tag) ? "" : "[" + tag + "] ") +
                    (original ? post.Title : OpinionEngine.PostTitle(post));
                float bottom = FlowText(card.transform, heading, 14, FontStyle.Bold, titleColor, 24f);
                bottom = FlowText(card.transform, original ? post.Body : OpinionEngine.PostBody(post),
                    13, FontStyle.Normal, ColDark, bottom + 2f);
                if (post.Replies.Count != 0)
                    bottom = BuildThreadDetails(card.transform, post, bottom + 5f, SiliconEraWorldPlugin.GetMainCached());
                var le = card.GetComponent<LayoutElement>();
                le.minHeight = le.preferredHeight = Mathf.Max(82f, bottom + 7f);
            }
            if (shown == 0 && skip == 0)
                AddInfoCard(_communityFilter == 2 ? NativeOptimizationWindow.TranslateForBridge("暂无股吧热帖，可在上方生成速报。") :
                    "社区暂时风平浪静。当你或行业大厂发售新作、注册专利、签约联动或爆发行业事件时，媒体锐评与玩家讨论帖将实时刷新于此！", ColCard, ColMuted, 56f);
        }

        private static float BuildThreadDetails(Transform parent, CommunityPost post, float top, mainScript main)
        {
            var localized = OpinionEngine.VisibleReplies(post);
            bool expanded = _expandedThread == post;
            bool original = expanded && _originalThread == post;
            int total = post.Replies.Count;
            bool differs = localized.Count != total || (post.FromLlm && !OpinionEngine.GeneratedLanguageMatches(post));
            string count = total.ToString();
            if (differs && !original)
                count = OpinionEngine.CommunityCopy("{0}/{1}", "{0}/{1}", localized.Count, total);
            string toggle = expanded ? OpinionEngine.CommunityCopy("收起热评楼层（{0}）", "Hide replies ({0})", count)
                : OpinionEngine.CommunityCopy("展开热评楼层（{0}）", "Show replies ({0})", count);
            bool allowed;
            string action = CommunityLifecycle.ActionLabel(main, post, out allowed);
            bool canContinueKind = post.Kind == PostKind.CommunityThread || post.Kind == PostKind.InvestorForum;
            bool hasAction = action != null;

            float toggleRight = hasAction ? 0.32f : (canContinueKind ? 0.50f : 0.42f);
            CreateButton(parent, toggle, ColBtn, ColDark, 12,
                new Vector2(0f, 1f), new Vector2(toggleRight, 1f), new Vector2(12f, -top - 26f), new Vector2(-4f, -top),
                delegate { _expandedThread = expanded ? null : post; _originalThread = null; RefreshUi(); });

            if (hasAction)
            {
                float actionRight = canContinueKind ? 0.72f : 1f;
                var button = CreateButton(parent, OpinionEngine.CommunityText(action), ColBtnGreen, Color.white, 12,
                    new Vector2(toggleRight, 1f), new Vector2(actionRight, 1f), new Vector2(4f, -top - 26f), new Vector2(canContinueKind ? -4f : -12f, -top),
                    delegate
                    {
                        if (CommunityLifecycle.Respond(main, post)) _expandedThread = post;
                        RefreshUi();
                    });
                button.interactable = allowed;
            }

            if (canContinueKind)
            {
                float contLeft = hasAction ? 0.72f : toggleRight;
                bool continuing = AiReviewEngine.IsContinuing(post);
                bool capped = post.Replies.Count >= OpinionEngine.MaxThreadReplies;
                bool llmOn = SiliconEraWorldPlugin.CfgLlmEnabled != null && SiliconEraWorldPlugin.CfgLlmEnabled.Value;
                string contLabel = continuing
                    ? OpinionEngine.CommunityCopy("AI 盖楼中…", "Replies pending…")
                    : (capped ? OpinionEngine.CommunityCopy("已满 20 楼", "20-reply limit") :
                        OpinionEngine.CommunityCopy("继续盖楼 (LLM)", "Add AI replies"));
                Color contBg = continuing ? ColBtnWarn : (capped ? ColSubtle : (llmOn ? ColBtnActive : ColBtn));
                Color contFg = (continuing || (llmOn && !capped)) ? Color.white : ColMuted;
                var contBtn = CreateButton(parent, contLabel, contBg, contFg, 12,
                    new Vector2(contLeft, 1f), new Vector2(1f, 1f), new Vector2(4f, -top - 26f), new Vector2(-12f, -top),
                    delegate
                    {
                        string msg;
                        AiReviewEngine.QueueContinueThread(main, post, out msg);
                        SetThreadNotice(msg);
                        RefreshUi();
                    });
                contBtn.interactable = !continuing && !capped && OpinionEngine.CanWrite(main);
            }

            top += 30f;
            if (!expanded) return top;
            if (differs || original)
            {
                string mode = original ? OpinionEngine.CommunityCopy("返回本地化预览", "Back to localized preview")
                    : OpinionEngine.CommunityCopy("查看原帖（{0} 楼）", "View original thread ({0} replies)", total);
                CreateButton(parent, mode, ColBtn, ColDark, 12,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -top - 26f), new Vector2(-12f, -top),
                    delegate { _originalThread = original ? null : post; RefreshUi(); });
                top += 30f;
                if (!original)
                    top = FlowText(parent, OpinionEngine.CommunityCopy("本地化预览 · 显示 {0} / {1} 楼",
                        "Localized preview · {0} of {1} replies", localized.Count, total), 12, FontStyle.Normal, ColMuted, top);
            }
            var replies = original ? post.Replies : localized;
            for (int i = 0; i < replies.Count; i++)
            {
                CommunityReply r = replies[i];
                Color color = r.Sentiment > 0 ? ColGoodText : r.Sentiment < 0 ? ColBadText : ColDark;
                int originalIndex = post.Replies.IndexOf(r);
                string floor = !differs || original || originalIndex >= 0 ? "#" + (originalIndex >= 0 ? originalIndex + 1 : i + 1) + "  " : "";
                string identity = floor + r.Author + "  ·  " +
                    (original ? r.Role : OpinionEngine.CommunityText(r.Role)) + "  ·  " +
                    OpinionEngine.CommunityCopy("赞 {0:N0}", "{0:N0} likes", r.Likes);
                top = FlowText(parent, identity, 12, FontStyle.Bold, color, top + 3f);
                string body = original || r.Role != "工作室官方" ? r.Body : OpinionEngine.CommunityText(r.Body);
                top = FlowText(parent, body, 12, FontStyle.Normal, ColDark, top);
            }
            return top;
        }

        private static float FlowText(Transform parent, string value, int size, FontStyle style, Color color, float top)
        {
            var text = CreateText(parent, value, size, style, color, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), Vector2.one, new Vector2(12f, -top - 22f), new Vector2(-12f, -top));
            ConfigureMultilineText(text);
            float measured = MeasureMultilineHeight(text, 816f);
            float bottom = top + Mathf.Max(22f, Mathf.Ceil(measured) + 6f);
            text.rectTransform.offsetMin = new Vector2(12f, -bottom);
            return bottom;
        }

        // =====================================================================
        // TAB 1: GAME PATENTS & IP LICENSING / CROSS-STUDIO CROSSOVERS
        // =====================================================================
        private static void BuildPatentsAndIpTab(mainScript mS)
        {
            BuildBusinessAutoPilot(mS);
            CrossoverCards(mS);
            // =================================================================
            // v1.1.1: PROPRIETARY IN-HOUSE ENGINE ONBOARDING & MASTERY CARD
            // =================================================================
            AddSectionTitle("自研引擎权衡：磨合成本 vs 团队精通护城河（第三方或对外出售引擎保持中性）");
            var myEngines = EngineAndAwardEngine.GetPlayerEngines(mS);
            if (myEngines.Count == 0)
            {
                AddInfoCard("尚未研发自有游戏引擎。私有不出售的自研引擎前 2 作会经历团队磨合期（开发较慢、Bug 较多），第 3 作起逐步解锁独家速度与品质上限加成！", ColCard, ColMuted, 46f);
            }
            else
            {
                int showEng = Math.Min(myEngines.Count, 4);
                for (int i = 0; i < showEng; i++)
                {
                    var eng = myEngines[i];
                    var mod = EngineAndAwardEngine.EvaluateEngineObject(mS, eng);
                    string eName = !string.IsNullOrEmpty(eng.myName) ? eng.myName : eng.GetName();
                    Color bg = mod.IsSoldPublicly ? ColCard : (mod.Familiarity >= 3 ? ColGoodBg : (mod.Familiarity <= 1 ? ColWarnBg : ColInfoBg));
                    var eCard = CreateLayoutCard(bg, 44f);
                    string info = mod.IsSoldPublicly
                        ? ("《" + eName + "》  |  " + mod.StageLabel)
                        : ("《" + eName + "》  ·  已发售 " + mod.Familiarity + " 作  |  " + mod.StageLabel);
                    CreateText(eCard.transform, info, 12, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                        Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));
                }
            }

            AddSectionTitle("游戏专利局（开放授权收周版税 / 独家封锁品质护城河与维权）");
            float moatBonus = PatentAndIpEngine.GetExclusiveQualityBonus(mS.year) * 100f;
            FilmTextCard(FilmAdaptationEngine.F("有效专利 {0}/{1} 项 · 独家专利品质加成 +{2:0.0}% · 维权胜率 {3}%",
                PatentAndIpEngine.CountActivePatents(mS.year), PatentAndIpEngine.PatentLimit, moatBonus,
                PatentAndIpEngine.PatentWinChance), ColCard, ColDark);
            string filingReason;
            bool canFile = PatentAndIpEngine.CanFile(mS, out filingReason);
            if (!canFile) FilmTextCard(FilmAdaptationEngine.T(filingReason), ColWarnBg, ColWarnText);

            // File new patent bar (4 categories)
            var fileCard = CreateLayoutCard(ColCard, 66f);
            CreateText(fileCard.transform, "申请原创游戏专利（有效期 12 年）：", 13, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -26f), new Vector2(-12f, -6f));

            string[] catLabels = new string[] { "玩法机制专利", "图形渲染专利", "联机与 AI 专利", "硬件交互专利" };
            float bw = 208f;
            for (int c = 0; c < 4; c++)
            {
                var cat = (PatentCategory)c;
                long cost = PatentAndIpEngine.GetPatentFilingCost(mS, cat);
                CreateButton(fileCard.transform, catLabels[c] + " (" + mS.GetMoney(cost, true) + ")",
                    ColBtnGreen, Color.white, 11,
                    new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(12f + c * (bw + 8f), 8f), new Vector2(12f + c * (bw + 8f) + bw, 36f),
                    delegate
                    {
                        string msg;
                        PatentAndIpEngine.FileNewPatent(mS, cat, out msg);
                        _noticeText = msg;
                        RefreshUi();
                    }).interactable = canFile;
            }

            // Active patents list
            for (int i = 0; i < WorldState.Patents.Count; i++)
            {
                var pat = WorldState.Patents[i];
                bool expired = pat.ExpiresYear < mS.year;
                var card = CreateLayoutCard(expired ? ColSubtle : ColCard, 62f);
                string modeStr = pat.OpenLicensing
                    ? ("开放授权中（被授权厂商：" + pat.ActiveLicensees + " 家）")
                    : "独家封锁护城河（自家游戏品质 +3.5%）";
                CreateText(card.transform, "《" + PatentAndIpEngine.DisplayPatentName(pat.Name) + "》   ·   有效至 " + pat.ExpiresYear + " 年   ·   " + modeStr,
                    13, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -28f), new Vector2(-280f, -6f));
                CreateText(card.transform, "累计专利版税与维权收益：" + mS.GetMoney(pat.TotalRoyalties, true),
                    12, FontStyle.Normal, ColMuted, TextAnchor.LowerLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-280f, 30f));

                if (!expired && OpinionEngine.CanWrite(mS))
                {
                    var captured = pat;
                    CreateButton(card.transform, pat.OpenLicensing ? "改为独家封锁" : "改为开放授权",
                        ColBtnActive, Color.white, 11,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-264f, -14f), new Vector2(-144f, 14f),
                        delegate
                        {
                            if (!OpinionEngine.CanWrite(mS)) return;
                            captured.OpenLicensing = !captured.OpenLicensing;
                            _noticeText = "专利《" + PatentAndIpEngine.DisplayPatentName(captured.Name) + "》已切换为" + (captured.OpenLicensing ? "开放授权" : "独家封锁护城河");
                            RefreshUi();
                        });
                    bool canSue = !pat.OpenLicensing && pat.EnforceCooldownWeeks <= 0;
                    CreateButton(card.transform, pat.EnforceCooldownWeeks > 0 ? ("冷却 " + pat.EnforceCooldownWeeks + "W") : "发起维权诉讼",
                        canSue ? ColBtnDanger : ColSubtle, canSue ? Color.white : ColMuted, 11,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-136f, -14f), new Vector2(-12f, 14f),
                        delegate
                        {
                            string msg;
                            PatentAndIpEngine.EnforcePatentDispute(mS, captured, out msg);
                            _noticeText = msg;
                            RefreshUi();
                        });
                }
            }

            BuildIpLicensing(mS);
            BuildFilmArchive(mS, false);

            // Active & past IP deals
            for (int i = 0; i < WorldState.IpDeals.Count; i++)
            {
                var d = WorldState.IpDeals[i];
                var card = CreateLayoutCard(d.Completed ? ColSubtle : ColGoodBg, 46f);
                string st = d.Completed ? "已完成" : ("剩余 " + d.WeeksLeft + " 周 · 周版税 " + mS.GetMoney(d.WeeklyRoyalty, true));
                CreateText(card.transform, "《" + d.IpName + "》× " + d.PartnerName + "   |   " + st + "   |   累计收益：" + mS.GetMoney(d.TotalEarned, true),
                    12, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));
            }

            // =================================================================
            // v1.1.1: ANNUAL AWARD LOBBYING & BRIBERY SCANDAL BACKLASH
            // =================================================================
            AddSectionTitle("年度游戏大赏公关游说（提高提名与夺奖权重 · 低分强行买奖大概率触发贿赂丑闻反噬！）");
            long lobbyCost = EngineAndAwardEngine.GetAwardLobbyCost(mS);
            var eligible = EngineAndAwardEngine.GetEligibleAwardGames(mS);
            if (eligible.Count == 0)
            {
                AddInfoCard("暂无待参评的本年度已发售游戏（发售新作品后可在年度评奖前进行公关造势，需经费 " + mS.GetMoney(lobbyCost, true) + "）。", ColCard, ColMuted, 44f);
            }
            else
            {
                int showAw = Math.Min(eligible.Count, 4);
                for (int i = 0; i < showAw; i++)
                {
                    var g = eligible[i];
                    var existing = WorldState.GetPendingAwardLobby(g.myID);
                    int risk = EngineAndAwardEngine.GetBacklashChancePercent(g.reviewTotal);
                    Color bg = existing != null ? ColInfoBg : (risk >= 50 ? ColBadBg : (risk > 0 ? ColWarnBg : ColGoodBg));
                    var awCard = CreateLayoutCard(bg, 54f);
                    string riskTxt = risk <= 0 ? "反噬风险 0%（口碑过硬）" : ("贿赂反噬风险 " + risk + "%");
                    CreateText(awCard.transform, "《" + g.GetNameSimple() + "》  ·  媒体评分 " + g.reviewTotal + "%  ·  " + riskTxt,
                        13, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                        Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-220f, 0f));

                    if (existing != null)
                    {
                        CreateText(awCard.transform, "公关已生效（待颁奖）", 12, FontStyle.Bold, ColInfoText, TextAnchor.MiddleRight,
                            new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-210f, 0f), new Vector2(-12f, 0f));
                    }
                    else
                    {
                        var capG = g;
                        Color btnCol = risk >= 50 ? ColBtnDanger : (risk > 0 ? ColBtnWarn : ColBtnGreen);
                        CreateButton(awCard.transform, "评奖公关 (" + mS.GetMoney(lobbyCost, true) + ")",
                            btnCol, Color.white, 11,
                            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-206f, -15f), new Vector2(-12f, 15f),
                            delegate
                            {
                                string msg;
                                EngineAndAwardEngine.StartAwardLobby(mS, capG, out msg);
                                _noticeText = msg;
                                RefreshUi();
                            });
                    }
                }
            }

            int showHist = Math.Min(WorldState.AwardLobbies.Count, 4);
            for (int i = 0; i < showHist; i++)
            {
                var a = WorldState.AwardLobbies[i];
                if (!a.Resolved) continue;
                var hCard = CreateLayoutCard(a.BacklashTriggered ? ColBadBg : ColGoodBg, 46f);
                CreateText(hCard.transform, "[" + a.Year + "Y] " + a.Summary, 12, FontStyle.Normal,
                    a.BacklashTriggered ? ColBadText : ColGoodText, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, new Vector2(12f, 2f), new Vector2(-12f, -2f));
            }
        }

        // =====================================================================
        // TAB 2: RIVAL STUDIOS, ACTIVE SALES BLITZES & DIPLOMACY
        // =====================================================================
        private static void BuildRivalsTab(mainScript mS)
        {
            AddInfoCard(StudioDifficulty.IsHardcore ? SplitLedger.T("硬核模式下，关系降至 −24 即可能遭狙击，销量下降 26% 至 36%。评分高出对手 4 分仍能反杀。") : "行业宿敌与动态狙击：每家大厂都有独立审美与商业野心。关系 ≤ -30 会对你发动 8 周真实销量狙击（-22%~-32%）；若你的评分高于对手标杆 ≥ 4 分，将触发「口碑反杀」反向暴涨销量 +22%~+35%！", ColCard, ColDark, 52f);

            // v1.1.1: Active Rival Sales Blitzes & Quality Counter-Crushes right at top!
            if (WorldState.CountActiveBlitzes() > 0)
            {
                AddSectionTitle("正在进行的宿敌销量狙击战 / 口碑反杀");
                for (int i = 0; i < WorldState.ActiveBlitzes.Count; i++)
                {
                    var b = WorldState.ActiveBlitzes[i];
                    if (b.WeeksLeft <= 0) continue;
                    Color bg = b.IsCounterCrushed ? ColGoodBg : ColBadBg;
                    Color fg = b.IsCounterCrushed ? ColGoodText : ColBadText;
                    int pct = Mathf.RoundToInt(Mathf.Abs(b.SalesMultiplier - 1f) * 100f);
                    string tag = b.IsCounterCrushed
                        ? ("【口碑反杀 · 周销量 +" + pct + "%】")
                        : ("【宿敌狙击 · 周销量 -" + pct + "%】");
                    var bCard = CreateLayoutCard(bg, 56f);
                    CreateText(bCard.transform, tag + " " + b.RivalName + " vs 《" + b.GameName + "》  ·  剩余 " + b.WeeksLeft + " 周",
                        13, FontStyle.Bold, fg, TextAnchor.UpperLeft,
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -28f), new Vector2(-12f, -6f));
                    CreateText(bCard.transform, "对手质量标杆 " + b.RivalQualityBar + "% vs 你的媒体评分 " + b.PlayerScore + "%  |  当前实时周销量倍率：" + b.SalesMultiplier.ToString("0.00") + "x",
                        12, FontStyle.Normal, ColDark, TextAnchor.LowerLeft,
                        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 6f), new Vector2(-12f, 28f));
                }
            }

            var list = new List<RivalProfile>(WorldState.Rivals.Values);
            list.Sort(delegate(RivalProfile a, RivalProfile b) { return Math.Abs(b.Relation).CompareTo(Math.Abs(a.Relation)); });

            var targets = new Dictionary<int,gameScript>();
            var lead = BuildSnipeLeads(mS,targets);
            int show = list.Count;
            for (int i = 0; i < show; i++)
            {
                var r = list[i];
                Color bg = r.Relation >= 30 ? ColGoodBg : (r.Relation <= -25 ? ColBadBg : ColCard);
                var card = CreateLayoutCard(bg, 68f);

                string relBadge = r.Relation >= 35 ? "战略盟友" : (r.Relation >= 10 ? "友好" : (r.Relation <= LivingWorldAndAiEngine.HostileThreshold ? "头号宿敌" : (r.Relation < -10 ? "敌对" : "中立观察")));
                CreateText(card.transform, string.Format("{0}   [{1}]   关系：{2}{3}（{4}）",
                    r.Name, LivingWorldAndAiEngine.ArchetypeName(r.Archetype), r.Relation >= 0 ? "+" : "", r.Relation, relBadge),
                    14, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -30f), new Vector2(-260f, -6f));

                CreateText(card.transform, "当前战略野心：" + r.Agenda, 12, FontStyle.Normal, ColMuted, TextAnchor.LowerLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-260f, 32f));

                var capR = r;
                CreateButton(card.transform, "高层友好互访", ColBtnGreen, Color.white, 12,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-248f, -15f), new Vector2(-132f, 15f),
                    delegate
                    {
                        _noticeText = LivingWorldAndAiEngine.SendDiplomaticAction(mS, capR, true);
                        RefreshUi();
                    });
                CreateButton(card.transform, "公开行业叫板", ColBtnDanger, Color.white, 12,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-124f, -15f), new Vector2(-12f, 15f),
                    delegate
                    {
                        _noticeText = LivingWorldAndAiEngine.SendDiplomaticAction(mS, capR, false);
                        RefreshUi();
                    });
                BuildSnipeOffer(mS,r,lead,targets);
            }
        }

        // =====================================================================
        // TAB 3: CHOICE-DRIVEN DYNAMIC INDUSTRY EVENTS
        // =====================================================================
        private static void BuildEventsTab(mainScript mS)
        {
            BuildCopycatLegal(mS);
            AddInfoCard("动态行业随机事件：每 9~15 周随机爆发行业风波（主播爆红、大厂挖角、反垄断听证、演示泄露、专利流氓、高管叫板等），你的每一个抉择都会影响口碑、资金与大厂关系。", ColCard, ColDark, 48f);

            if (WorldState.Events.Count == 0)
            {
                if (CopycatUi.LegalCount > 0) return;
                AddInfoCard("当前暂无行业突发事件（距离下一次行业风波约 " + Math.Max(1, WorldState.WeeksUntilNextEvent) + " 周）。", ColInfoBg, ColInfoText, 46f);
                return;
            }

            for (int i = 0; i < WorldState.Events.Count; i++)
            {
                var ev = WorldState.Events[i];
                if (!ev.Resolved)
                {
                    var card = CreateLayoutCard(ColWarnBg, string.IsNullOrEmpty(ev.ChoiceCText) ? 148f : 186f);
                    CreateText(card.transform, "【待决策 · 剩余 " + ev.WeeksRemaining + " 周】" + ev.Title,
                        15, FontStyle.Bold, ColWarnText, TextAnchor.UpperLeft,
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -30f), new Vector2(-12f, -6f));
                    CreateText(card.transform, ev.Description, 12, FontStyle.Normal, ColDark, TextAnchor.UpperLeft,
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -66f), new Vector2(-12f, -30f));

                    var capEv = ev;
                    CreateButton(card.transform, "方案 A：" + ev.ChoiceAText, ColBtnActive, Color.white, 12,
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -104f), new Vector2(-12f, -72f),
                        delegate { _noticeText = IndustryEventsEngine.ResolveDilemma(mS, capEv, 0); RefreshUi(); });
                    CreateButton(card.transform, "方案 B：" + ev.ChoiceBText, ColBtnGreen, Color.white, 12,
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -142f), new Vector2(-12f, -110f),
                        delegate { _noticeText = IndustryEventsEngine.ResolveDilemma(mS, capEv, 1); RefreshUi(); });
                    if (!string.IsNullOrEmpty(ev.ChoiceCText)) CreateButton(card.transform, "方案 C：" + ev.ChoiceCText, ColSubtle, ColDark, 12,
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -180f), new Vector2(-12f, -148f),
                        delegate { _noticeText = IndustryEventsEngine.ResolveDilemma(mS, capEv, 2); RefreshUi(); });
                }
                else
                {
                    var card = CreateLayoutCard(ColCard, 58f);
                    CreateText(card.transform, "【已处理】" + ev.Title, 13, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -26f), new Vector2(-12f, -6f));
                    CreateText(card.transform, ev.ResolutionText, 12, FontStyle.Normal, ColMuted, TextAnchor.LowerLeft,
                        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(12f, 8f), new Vector2(-12f, 28f));
                }
            }
        }

        // =====================================================================
        // TAB 4: CUSTOM GAME STORY WORKSHOP & STUDIO CHRONICLE (v1.3.0)
        // =====================================================================
        private static string StoryNote(GameStoryEngine.StoryEvaluation e)
        {
            if (e.IsPureGameplay) return "剧情退到幕后，每一次操作的手感都会被玩家记住。";
            if (e.NarrativeDifficulty >= 2 || e.ControversyLevel >= 2)
            {
                if (e.DesignerCount > 0 && e.DesignerQualityBonus > 0.004f)
                    return "团队有把握驾驭这场冒险。只要伏笔落得准，结局也许会让玩家争论很多年。";
                if (e.DesignerCount > 0 && e.DesignerQualityBonus < -0.004f)
                    return "转折太密，团队可能顾不上铺垫。先让玩家在乎主角，再揭开最后的秘密。";
                return "这套构想野心十足。有人会奉它为经典，也有人可能在反转时失去耐心。";
            }
            if (e.TechAheadCount > 0) return "新技术给了故事一副新面孔。让玩家亲手发现它的妙处，惊喜才会长久。";
            if (e.HarmonyLevel >= 2) return "主角的愿望与这个世界的冲突紧紧相扣。最后的抉择或许会让玩家迟迟不愿按下确认。";
            if (e.DesignerCount > 0 && e.DesignerQualityBonus < -0.004f)
                return "故事的方向很清楚。留些时间打磨关键场景，别让人物的选择显得仓促。";
            return "故事的骨架已经立住了。一个让玩家意外的小细节，或许就能让角色活起来。";
        }

        private static string SignedEffect(float value)
        {
            return value.ToString("+0.##;-0.##;0", System.Globalization.CultureInfo.CurrentCulture);
        }

        private static string StoryNumbers(GameStoryEngine.StoryEvaluation e)
        {
            string format = NativeOptimizationWindow.TranslateForBridge("评测点数 {0}% · 发售热度 {1} · 首月话题销量 {2}% · 预计 IP 声望 {3}");
            return string.Format(System.Globalization.CultureInfo.CurrentCulture, format, SignedEffect(e.QualityBonus * 100f),
                SignedEffect(e.LaunchHypeBonus), SignedEffect(e.SalesBuzzMult > 1.01f ? (e.SalesBuzzMult - 1f) * 100f : 0f), SignedEffect(e.IpPreLaunchEstimate));
        }

        private static void BuildStoryWorkshopTab(mainScript mS)
        {
            // Top bar: Mode toggle (In-Dev Editor vs Studio Story Chronicle)
            var topCard = CreateLayoutCard(ColInfoBg, 94f);
            CreateText(topCard.transform,
                "【游戏剧情设定工坊】5 槽位 × 20 标签（320 万种组合）· 真实引擎研发可提前解锁 ★ 先驱标签 · 联动品质/热度/话题销量与 AI 深度评测！",
                12, FontStyle.Bold, ColInfoText, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -58f), new Vector2(-12f, -4f));

            CreateButton(topCard.transform,
                _storyShowChronicle ? "切换至：开发中游戏编剧" : "● 当前：开发中游戏编剧",
                !_storyShowChronicle ? ColBtnActive : ColBtn, !_storyShowChronicle ? Color.white : ColDark, 12,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 6f), new Vector2(220f, 32f),
                delegate { _storyShowChronicle = false; RefreshUi(); });

            CreateButton(topCard.transform,
                _storyShowChronicle ? ("● 当前：作品剧情编年史 (" + WorldState.Stories.Count + ")") : ("切换至：作品剧情编年史 (" + WorldState.Stories.Count + ")"),
                _storyShowChronicle ? ColBtnActive : ColBtn, _storyShowChronicle ? Color.white : ColDark, 12,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(230f, 6f), new Vector2(460f, 32f),
                delegate { _storyShowChronicle = true; RefreshUi(); });

            CreateText(topCard.transform, "当前纪年：" + mS.year + " 年 · ★ = 领先时代研发解锁", 12, FontStyle.Bold, ColDark, TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-360f, 6f), new Vector2(-12f, 32f));

            if (_storyShowChronicle)
            {
                BuildStoryChronicleView(mS);
                return;
            }

            var inDevGames = GameStoryEngine.GetPlayerGames(mS, true);
            if (inDevGames.Count == 0)
            {
                AddInfoCard("当前没有正在开发中的游戏项目。请先在开发室立项一款新游戏，再回到此处（快捷键 Ctrl+Shift+G）为其定制剧情标签、预览数值加成并接入发售 AI 深度评测！", ColWarnBg, ColWarnText, 64f);
                if (WorldState.Stories.Count > 0)
                    BuildStoryChronicleView(mS);
                return;
            }

            // Pick target game
            int selIdx = 0;
            for (int i = 0; i < inDevGames.Count; i++)
            {
                if (inDevGames[i].myID == _storySelectedGameId) { selIdx = i; break; }
            }
            var targetGame = inDevGames[selIdx];
            _storySelectedGameId = targetGame.myID;

            // Load existing story draft when switching to a different game
            if (_storyDraftLoadedGameId != targetGame.myID || _storyDraftSession != WorldState.SessionGeneration)
            {
                _storyDraftSession = WorldState.SessionGeneration;
                _storyDraftLoadedGameId = targetGame.myID;
                GameStoryRecord existing;
                if (WorldState.Stories.TryGetValue(targetGame.myID, out existing))
                {
                    _storyDraftSlots[0] = existing.Slot0;
                    _storyDraftSlots[1] = existing.Slot1;
                    _storyDraftSlots[2] = existing.Slot2;
                    _storyDraftSlots[3] = existing.Slot3;
                    _storyDraftSlots[4] = existing.Slot4;
                }
                else
                {
                    for (int k = 0; k < 5; k++) _storyDraftSlots[k] = 0;
                }
            }

            // Ensure all draft indices are unlocked in current year
            for (int k = 0; k < 5; k++)
            {
                bool aheadTmp;
                if (!GameStoryEngine.IsTagUnlocked(mS, k, _storyDraftSlots[k], out aheadTmp))
                    _storyDraftSlots[k] = 0;
            }

            bool hasSaved = WorldState.Stories.ContainsKey(targetGame.myID);

            // Target game selector bar
            var selCard = CreateLayoutCard(ColCard, 44f);
            CreateText(selCard.transform,
                "目标在研项目 (" + (selIdx + 1) + "/" + inDevGames.Count + ")：《" + targetGame.GetNameSimple() + "》"
                + (hasSaved ? "  [已保存设定]" : "  [尚未保存]"),
                14, FontStyle.Bold, hasSaved ? ColGoodText : ColDark, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 0f), new Vector2(-180f, 0f));

            if (inDevGames.Count > 1)
            {
                int prevIdx = (selIdx - 1 + inDevGames.Count) % inDevGames.Count;
                int nextIdx = (selIdx + 1) % inDevGames.Count;
                CreateButton(selCard.transform, "◀ 上一款", ColSubtle, ColDark, 12,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-170f, -13f), new Vector2(-92f, 13f),
                    delegate { _storySelectedGameId = inDevGames[prevIdx].myID; _storyDraftLoadedGameId = -1; RefreshUi(); });
                CreateButton(selCard.transform, "下一款 ▶", ColSubtle, ColDark, 12,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-86f, -13f), new Vector2(-10f, 13f),
                    delegate { _storySelectedGameId = inDevGames[nextIdx].myID; _storyDraftLoadedGameId = -1; RefreshUi(); });
            }

            // Live Synopsis & Real Gameplay Impact Preview Card
            var eval = GameStoryEngine.Evaluate(mS, targetGame, _storyDraftSlots);
            string syn = GameStoryEngine.BuildSynopsis(mS, targetGame, _storyDraftSlots);
            Color prevBg = eval.ControversyLevel >= 2 ? ColWarnBg : (eval.HarmonyLevel >= 2 || eval.TechAheadCount > 0 ? ColGoodBg : ColCard);
            Color prevHdr = eval.ControversyLevel >= 2 ? ColWarnText : (eval.HarmonyLevel >= 2 || eval.TechAheadCount > 0 ? ColGoodText : ColInfoText);

            var prevCard = CreateLayoutCard(prevBg, 182f);
            CreateText(prevCard.transform, ExactPreview ? "【实时剧情梗概与数值评估】" + eval.VerdictTitle : "创意总监手记", 14, FontStyle.Bold, prevHdr, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -26f), new Vector2(-12f, -6f));
            CreateText(prevCard.transform, syn, 12, FontStyle.Normal, ColDark, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -88f), new Vector2(-12f, -28f));
            Text directorNote = CreateText(prevCard.transform, ExactPreview ? StoryNumbers(eval) : StoryNote(eval), 12, FontStyle.Bold, prevHdr, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -138f), new Vector2(-12f, -90f));
            directorNote.name = "StoryDirectorNote";

            // 3 Action buttons: Random Inspiration, Reset, Save to Game
            CreateButton(prevCard.transform, "随机灵感组合", ColBtnActive, Color.white, 12,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 8f), new Vector2(148f, 36f),
                delegate
                {
                    for (int k = 0; k < 5; k++)
                    {
                        var unlocked = new List<int>();
                        for (int t = 0; t < GameStoryEngine.Slots[k].Tags.Length; t++)
                        {
                            bool ah;
                            if (GameStoryEngine.IsTagUnlocked(mS, k, t, out ah)) unlocked.Add(t);
                        }
                        _storyDraftSlots[k] = unlocked.Count > 0 ? unlocked[UnityEngine.Random.Range(0, unlocked.Count)] : 0;
                    }
                    _noticeText = "已生成一组符合当前时代与科技树的随机剧情灵感！";
                    RefreshUi();
                });

            CreateButton(prevCard.transform, "重置默认", ColSubtle, ColDark, 12,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(158f, 8f), new Vector2(256f, 36f),
                delegate
                {
                    for (int k = 0; k < 5; k++) _storyDraftSlots[k] = 0;
                    _noticeText = "已重置为默认标签组合。";
                    RefreshUi();
                });

            CreateButton(prevCard.transform, "保存剧情设定到《" + targetGame.GetNameSimple() + "》", ColBtnGreen, Color.white, 13,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-340f, 8f), new Vector2(-12f, 36f),
                delegate
                {
                    string msg;
                    GameStoryEngine.SaveStoryForGame(mS, targetGame, _storyDraftSlots, out msg);
                    _noticeText = msg;
                    RefreshUi();
                });

            // 5 Curated Tag Slots (4 columns x 5 rows = 20 tags per slot)
            Color colAheadBg = new Color32(114, 72, 184, 255);
            Color colLockedBg = new Color32(214, 218, 224, 255);
            Color colLockedFg = new Color32(142, 150, 160, 255);
            bool pureMode = (_storyDraftSlots[3] == 1);

            for (int s = 0; s < GameStoryEngine.Slots.Length; s++)
            {
                var slot = GameStoryEngine.Slots[s];
                bool ignoredTone = (s == 4 && pureMode);
                var scard = CreateLayoutCard(ColCard, 286f);
                CreateText(scard.transform,
                    "【槽位 " + (s + 1) + " · " + slot.Name + "】"
                    + (ignoredTone ? "（当前已选「无剧情纯玩法」，结局基调自动忽略）" : ("当前选择：" + slot.Tags[_storyDraftSlots[s]].Label)),
                    13, FontStyle.Bold, ignoredTone ? ColMuted : ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -26f), new Vector2(-12f, -4f));

                int cols = 4;
                float cellW = 208f;
                float gapX = 6f;
                float cellH = 46f;
                float gapY = 4f;

                for (int t = 0; t < slot.Tags.Length; t++)
                {
                    int row = t / cols;
                    int col = t % cols;
                    float x0 = 12f + col * (cellW + gapX);
                    float yTop = -30f - row * (cellH + gapY);

                    bool ahead;
                    bool unlocked = GameStoryEngine.IsTagUnlocked(mS, s, t, out ahead);
                    bool selected = (_storyDraftSlots[s] == t) && !ignoredTone;
                    var tagDef = slot.Tags[t];

                    string lbl;
                    Color bg, fg;
                    if (!unlocked)
                    {
                        lbl = tagDef.Label + " (" + tagDef.UnlockYear + ")";
                        bg = colLockedBg;
                        fg = colLockedFg;
                    }
                    else if (selected)
                    {
                        lbl = ahead ? ("★ " + tagDef.Label) : ("✓ " + tagDef.Label);
                        bg = ColBtnGreen;
                        fg = Color.white;
                    }
                    else if (ahead)
                    {
                        lbl = "★ " + tagDef.Label;
                        bg = colAheadBg;
                        fg = Color.white;
                    }
                    else
                    {
                        lbl = tagDef.Label;
                        bg = ColBtn;
                        fg = ColDark;
                    }

                    int capSlot = s;
                    int capTag = t;
                    var btn = CreateButton(scard.transform, lbl, bg, fg, 11,
                        new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(x0, yTop - cellH), new Vector2(x0 + cellW, yTop),
                        delegate
                        {
                            if (!unlocked || ignoredTone) return;
                            _storyDraftSlots[capSlot] = capTag;
                            RefreshUi();
                        });
                    if (!unlocked || ignoredTone) btn.interactable = false;
                }
            }
        }

        private static void BuildStoryChronicleView(mainScript mS)
        {
            AddSectionTitle("工作室历代作品剧情编年史（已保存的剧情档案将永久接入 AI 深度评测与系列传承）");
            if (WorldState.Stories.Count == 0)
            {
                AddInfoCard("尚未保存任何游戏剧情设定。切换到「开发中游戏编剧」为你的下一款大作撰写世界观与叙事标签吧！", ColCard, ColMuted, 48f);
                return;
            }

            var list = new List<GameStoryRecord>(WorldState.Stories.Values);
            list.Sort(delegate(GameStoryRecord a, GameStoryRecord b)
            {
                int ya = a.ReleaseYear > 0 ? a.ReleaseYear : a.YearCreated;
                int yb = b.ReleaseYear > 0 ? b.ReleaseYear : b.YearCreated;
                return yb.CompareTo(ya);
            });

            for (int i = 0; i < list.Count; i++)
            {
                var st = list[i];
                Color bg = st.ControversyLevel >= 2 ? ColWarnBg : (st.HarmonyLevel >= 2 || st.TechAheadCount > 0 ? ColGoodBg : ColCard);
                var card = CreateLayoutCard(bg, 108f);
                string yr = st.ReleaseYear > 0 ? (st.ReleaseYear + "年发售 · 评 " + st.ReleaseScore + "%") : (st.YearCreated + "年立项开发中");
                CreateText(card.transform, "《" + st.GameName + "》(" + yr + ") · " + st.VerdictTitle,
                    14, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -26f), new Vector2(-12f, -6f));
                CreateText(card.transform, "标签：" + st.TagSummary + (string.IsNullOrEmpty(st.LaunchOutcome) ? "" : ("  |  " + NativeOptimizationWindow.TranslateForBridge(st.LaunchOutcome))),
                    11, FontStyle.Bold, ColInfoText, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -46f), new Vector2(-12f, -26f));
                CreateText(card.transform, st.Synopsis, 12, FontStyle.Normal, ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(12f, 6f), new Vector2(-12f, -48f));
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

        private static void AddInfoCard(string text, Color bg, Color fg, float height)
        {
            var card = CreateLayoutCard(bg, height);
            CreateText(card.transform, text, 12, FontStyle.Normal, fg, TextAnchor.MiddleLeft,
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
            if (onClick != null) btn.onClick.AddListener(onClick);
            VanillaSkinKit.StyleButton(btn, label == "关闭" ? "close" : label == "◀" ? "left" : label == "▶" ? "right" : "button");
            CreateText(go.transform, label == "关闭" || label == "◀" || label == "▶" ? "" : label, size, FontStyle.Bold, fg, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f));
            return btn;
        }
    }
}
