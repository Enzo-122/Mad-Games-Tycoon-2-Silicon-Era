using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SiliconEra.UI;

namespace Mgt2SiliconEraWorld
{
    // Isolated native UGUI workbench. All controls live under SiliconEraDockAndHubBridge's overlay canvas.
    internal static class NativeOptimizationWindow
    {
        private static readonly Color ColBg = new Color32(236, 239, 243, 255);
        private static readonly Color ColHeader = new Color32(34, 118, 190, 255);
        private static readonly Color ColCard = new Color32(248, 250, 252, 255);
        private static readonly Color ColSubtle = new Color32(224, 230, 238, 255);
        private static readonly Color ColBtn = new Color32(230, 235, 242, 255);
        private static readonly Color ColBlue = new Color32(41, 116, 184, 255);
        private static readonly Color ColGreen = new Color32(34, 148, 86, 255);
        private static readonly Color ColRed = new Color32(196, 56, 56, 255);
        private static readonly Color ColDark = new Color32(28, 36, 46, 255);
        private static readonly Color ColMuted = new Color32(92, 106, 122, 255);
        private static readonly Color ColInfo = new Color32(218, 236, 254, 255);
        private static readonly Color ColGood = new Color32(214, 246, 226, 255);
        private static readonly Color ColBad = new Color32(253, 224, 224, 255);

        private static GameObject _root;
        private static RectTransform _content;
        private static ScrollRect _scroll;
        private static Text _status;
        private static Font _font;
        private static Sprite _sprite;
        private static int _tab;
        private static string _windowLanguage;
        private static int _selectedGameId = -1;
        private static bool _useAi;
        private static string _notice = "";
        private static float _nextRefresh;
        private static MethodInfo _translate;

        internal static bool IsOpen { get { return _root != null && _root.activeSelf; } }

        internal static bool EnsureThemeReady()
        {
            if (!NativeWorldHubWindow.EnsureThemeReady()) return false;
            _font = NativeWorldHubWindow.ThemeFont;
            _sprite = NativeWorldHubWindow.RoundedSprite;
            return _font != null && _sprite != null;
        }

        internal static void Toggle()
        {
            if (IsOpen) Close(); else Open();
        }

        internal static void Open()
        {
            mainScript main = SiliconEraWorldPlugin.GetMainCached();
            if (!SiliconEraDockAndHubBridge.IsInActiveGameplay(main)) return;
            if (!EnsureThemeReady()) return;
            string language = AiReviewEngine.DetectActiveLang();
            if (_root != null && _windowLanguage != language)
            {
                Close();
                UnityEngine.Object.Destroy(_root);
                _root = null;
            }
            if (_root == null)
            {
                _windowLanguage = language;
                BuildWindow();
            }
            NativeWorldHubWindow.Close();
            SiliconEraDockAndHubBridge.CloseQuickMenu();
            if (_root == null) return;
            _root.SetActive(true);
            WorldWindowDragHandle.FitAndClamp((RectTransform)_root.transform);
            _root.transform.SetAsLastSibling();
            _notice = "";
            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
            RefreshIfChanged();
            FocusFirstContentButton();
            _nextRefresh = Time.unscaledTime + 4f;
        }

        internal static void OpenTab(int tab)
        {
            _tab = Mathf.Clamp(tab, 0, 2);
            _selectedGameId = -1;
            Open();
        }

        internal static void Close()
        {
            ClearSelection();
            if (_root != null) _root.SetActive(false);
        }

        private static void FocusFirstContentButton()
        {
            EventSystem events = EventSystem.current;
            if (events == null || _content == null) return;
            Button first = _content.GetComponentInChildren<Button>();
            if (first) events.SetSelectedGameObject(first.gameObject);
        }

        private static void ClearSelection()
        {
            EventSystem events = EventSystem.current;
            if (events == null || _root == null || events.currentSelectedGameObject == null) return;
            if (events.currentSelectedGameObject.transform.IsChildOf(_root.transform))
                events.SetSelectedGameObject(null);
        }

        internal static void ResetUiState()
        {
            Close();
            _selectedGameId = -1;
            _notice = "";
            _tab = 0;
            _useAi = false;
            if (_scroll != null) _scroll.verticalNormalizedPosition = 1f;
        }

        // Only rebuild visible cards when their data changes. UI actions refresh immediately.
        private static long _displayKey, _structureKey;
        private static bool _bound;
        private static long ReadStructureKey()
        {
            unchecked
            {
                long key = UiPool.LanguageKey * 31L + _tab;
                key = key * 31 + UiPool.GamesKey(SiliconEraWorldPlugin.GetMainCached());
                key = key * 31 + _selectedGameId;
                key = key * 31 + (_useAi ? 1 : 0);
                return key;
            }
        }
        private static void RefreshIfChanged()
        {
            if (!_bound || _structureKey!=ReadStructureKey() || _displayKey!=ReadDisplayKey()) RefreshUi();
        }
        private static long ReadDisplayKey()
        {
            mainScript main = SiliconEraWorldPlugin.GetMainCached();
            if (main == null) return long.MinValue;
            unchecked
            {
                long key = (main.year * 13L + main.month) * 6L + main.week;
                key = key * 31 + (_notice ?? "").GetHashCode();
                key = key * 31 + (main.multiplayer || main.mpLobbyOpen ? 1 : 0);
                key = key * 31 + OptimizationEngine.State.CraftLevel;
                if (_tab == 1) key = key * 31 + TechDragReadout.ProjectsKey(main);
                var research = OptimizationEngine.State.Research;
                key = key * 31 + (research == null ? 0 : research.WeeksRemaining);
                return key;
            }
        }

        internal static void TickWhileOpen()
        {
            if (!IsOpen) return;
            WorldWindowDragHandle.FitAndClamp((RectTransform)_root.transform);
            if (!SiliconEraDockAndHubBridge.IsInActiveGameplay(SiliconEraWorldPlugin.GetMainCached())) { Close(); return; }
            if (Time.unscaledTime < _nextRefresh) return;
            if (_windowLanguage != AiReviewEngine.DetectActiveLang()) { Open(); return; }
            _nextRefresh = Time.unscaledTime + (_tab == 1 ? 1f : 4f);
            if (_tab != 2) RefreshIfChanged();
        }

        private static string T(string text)
        {
            if (_translate == null)
            {
                try
                {
                    Type t = EscapeKeyGuard.FindType("Mgt2Localization.LocalizationEngine");
                    if (t != null) _translate = t.GetMethod("Translate", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(string) }, null);
                }
                catch { }
            }
            if (_translate != null)
            {
                try { return (string)_translate.Invoke(null, new object[] { text }); }
                catch { }
            }
            return text;
        }

        internal static string TranslateForBridge(string text)
        {
            return T(text);
        }

        private static string F(string format, params object[] values)
        {
            string translated = T(format);
            try { return string.Format(CultureInfo.CurrentCulture, translated, values); }
            catch { return translated; }
        }

        private static void BuildWindow()
        {
            _bound = false;
            Transform canvas = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas();
            if (canvas == null) return;
            _root = new GameObject("MGT2_SiliconEra_OptimizationWorkbench", typeof(RectTransform), typeof(Image));
            _root.transform.SetParent(canvas, false);
            RectTransform rt = _root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1060f, 720f);
            rt.anchoredPosition = Vector2.zero;
            Image bg = _root.GetComponent<Image>();
            bg.sprite = _sprite; bg.type = Image.Type.Sliced; bg.color = ColBg;
            VanillaSkinKit.Surface(bg, "window");
            Outline outline = _root.AddComponent<Outline>();
            outline.effectColor = new Color32(42, 58, 78, 220);
            outline.effectDistance = new Vector2(2f, -2f);

            GameObject hdr = Box(_root.transform, "Header", ColHeader, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -48f), Vector2.zero);
            hdr.AddComponent<WorldWindowDragHandle>().Initialize(rt);
            VanillaSkinKit.Title(Label(hdr.transform, "硅谷纪元 · 制作优化工作台", 19, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-120f, 0f)), "research");
            Button(hdr.transform, "关闭", ColRed, Color.white, new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-82f, -15f), new Vector2(-12f, 15f), delegate { Close(); });

            GameObject tabs = Box(_root.transform, "Tabs", ColSubtle, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -92f), new Vector2(0f, -48f));
            string[] names = new string[] { "引擎工艺研发", "在研项目优化", "错峰移植记录" };
            for (int i = 0; i < names.Length; i++)
            {
                int ix = i;
                Button(tabs.transform, names[i], ColBlue, Color.white,
                    new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(14f + 326f * i, -16f), new Vector2(330f + 326f * i, 16f), delegate { _tab = ix; _notice = ""; RefreshUi(); });
            }

            GameObject banner = Box(_root.transform, "StatusBanner", ColCard, Vector2.zero, new Vector2(1f, 0f), new Vector2(12f, 10f), new Vector2(-12f, 43f));
            _status = Label(banner.transform, "", 15, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));

            GameObject scroll = new GameObject("Scroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            scroll.transform.SetParent(_root.transform, false);
            RectTransform srt = scroll.GetComponent<RectTransform>();
            srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one;
            srt.offsetMin = new Vector2(12f, 50f); srt.offsetMax = new Vector2(-12f, -100f);
            scroll.GetComponent<Image>().color = new Color32(242, 245, 248, 255);
            GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scroll.transform, false);
            _content = contentGo.GetComponent<RectTransform>();
            _content.anchorMin = new Vector2(0f, 1f); _content.anchorMax = new Vector2(1f, 1f); _content.pivot = new Vector2(.5f, 1f);
            _content.offsetMin = Vector2.zero; _content.offsetMax = Vector2.zero;
            VerticalLayoutGroup v = contentGo.GetComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(10, 10, 10, 12); v.spacing = 9f; v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll = scroll.GetComponent<ScrollRect>(); _scroll.content = _content; _scroll.viewport = srt; _scroll.horizontal = false; _scroll.vertical = true; _scroll.scrollSensitivity = 30f; _scroll.movementType = ScrollRect.MovementType.Clamped;
            _root.SetActive(false);
        }

        private static void RefreshUi()
        {
            _displayKey = ReadDisplayKey();
            if (_root == null || _content == null) return;
            float scrollPosition = _scroll != null ? _scroll.verticalNormalizedPosition : 1f;
            string selectedButtonName = null;
            EventSystem events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null && events.currentSelectedGameObject.transform.IsChildOf(_content))
                selectedButtonName = events.currentSelectedGameObject.name;
            using (UiPool.Begin(_content, _tab))
            {
                mainScript mS = SiliconEraWorldPlugin.GetMainCached();
                if (mS == null)
                {
                    AddCard("工作台将在进入存档后开放。", ColBad, new Color32(168, 30, 30, 255), 54f);
                    SetStatus(); RestoreInteractionState(scrollPosition, selectedButtonName); return;
                }
                if (_tab == 0) BuildResearchTab(mS);
                else if (_tab == 1) BuildProjectsTab(mS);
                else BuildPortsTab(mS);
                SetStatus();
                RestoreInteractionState(scrollPosition, selectedButtonName);
            }
            _structureKey=ReadStructureKey();
            _displayKey=ReadDisplayKey();
            _bound=true;
        }

        private static void RestoreInteractionState(float scrollPosition, string selectedButtonName)
        {
            Canvas.ForceUpdateCanvases();
            if (_scroll != null) _scroll.verticalNormalizedPosition = scrollPosition;
            EventSystem events = EventSystem.current;
            if (events == null || _content == null) return;
            Button[] buttons = _content.GetComponentsInChildren<Button>(false);
            if (buttons == null || buttons.Length == 0) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && !string.IsNullOrEmpty(selectedButtonName) && buttons[i].gameObject.name == selectedButtonName)
                {
                    events.SetSelectedGameObject(buttons[i].gameObject);
                    return;
                }
            }
            events.SetSelectedGameObject(buttons[0].gameObject);
        }

        private static void SetStatus()
        {
            bool writable = SiliconEraWorldPlugin.GetMainCached() != null && OptimizationEngine.CanWrite(SiliconEraWorldPlugin.GetMainCached());
            _status.text = !string.IsNullOrEmpty(_notice) ? T(_notice) : (writable ? T("Ctrl+Shift+O 打开工作台 · Esc 关闭") : T("联机模式：只读查看 · Ctrl+Shift+O · Esc 关闭"));
        }

        private static void BuildResearchTab(mainScript mS)
        {
            OptimizationResearch research = OptimizationEngine.State.Research;
            int level = OptimizationEngine.State.CraftLevel;
            AddCard(F("引擎优化工艺 · Lv{0} / Lv5", level), ColInfo, new Color32(24, 82, 160, 255), 58f);
            AddCard("已研发工艺会由所有自研引擎继承。第三方引擎维持 Lv1 基准。", ColCard, ColDark, 50f);
            if (research != null)
            {
                AddCard(F("研发进行中：目标 Lv{0} · 剩余 {1}/{2} 周 · 预算 {3}{4}", research.TargetLevel, research.WeeksRemaining, research.TotalWeeks, Money(research.Cost), research.UsesAi ? T(" · AI 算力加速") : ""), ColGood, new Color32(14, 102, 56, 255), 62f);
            }
            else if (level >= 5)
            {
                AddCard("全部工艺已完成。", ColGood, new Color32(14, 102, 56, 255), 48f);
            }
            else
            {
                OptimizationResearch quote = OptimizationEngine.QuoteResearch(mS, _useAi);
                if (quote != null)
                {
                    AddCard(F("下一等级 Lv{0} · {1} 周 · 资金 {2}{3}", quote.TargetLevel, quote.TotalWeeks, Money(quote.Cost), _useAi ? T(" · AI 加速方案") : T(" · 常规方案")), ColCard, ColDark, 60f);
                    GameObject aiCard = NewCard("AiOption", ColCard, 54f);
                    bool aiAvailable = OptimizationEngine.HasAiCompute(mS);
                    Button aiButton = Button(aiCard.transform, _useAi ? "切换为常规研发" : (aiAvailable ? "启用 AI 加速研发" : "AI 算力不可用"), aiAvailable ? ColBlue : ColSubtle, aiAvailable ? Color.white : ColMuted,
                        Vector2.zero, Vector2.one, new Vector2(10f, 5f), new Vector2(-10f, -5f), delegate { _useAi = !_useAi && OptimizationEngine.HasAiCompute(mS); RefreshUi(); });
                    aiButton.interactable = aiAvailable || _useAi;
                    GameObject row = NewCard("ResearchActions", ColCard, 56f);
                    Button(row.transform, "开始研发", ColGreen, Color.white, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 10f), new Vector2(210f, 46f), delegate { ApplyResult(OptimizationEngine.TryStartResearch(mS, _useAi)); });
                    AddText(row.transform, _useAi ? "启用后将按引擎研发规则缩短周期与成本。" : "研发期间可继续制作游戏。", 15, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft,
                        new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(230f, 4f), new Vector2(-10f, -4f));
                }
            }
            if (!OptimizationEngine.CanWrite(mS)) AddCard("当前存档处于联机状态，研发及项目方案修改已禁用。", ColBad, new Color32(168, 30, 30, 255), 50f);
        }

        private static void BuildProjectsTab(mainScript mS)
        {
            List<gameScript> games = OptimizationEngine.GetInDevelopment(mS);
            if (games == null || games.Count == 0)
            {
                AddCard("目前没有可调整的平台在研项目。", ColCard, ColMuted, 56f); return;
            }
            for (int i = 0; i < games.Count; i++)
            {
                gameScript game = games[i];
                if (game == null) continue;
                OptimizationReport report = OptimizationEngine.Evaluate(mS, game);
                bool selected = _selectedGameId == game.myID;
                string name = string.IsNullOrEmpty(game.myName) ? ("#" + game.myID) : game.myName;
                string drag = TechDragReadout.ProjectLine(game);
                bool affected = drag.Length > 0;
                float height = selected ? 86f : 66f;
                GameObject card = NewCard("Project_" + game.myID, selected ? ColInfo : ColCard, height + (affected ? 28f : 0f));
                AddText(card.transform, report != null ? F("{0} · 档位 {1} · 引擎 Lv{2} · 玩法特性 {3}", name, report.GameSize, report.TechLevel, report.FeatureCount) : F("{0} · 制作中", name), 17, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -45f), new Vector2(-172f, -5f));
                if (affected)
                    AddText(card.transform, drag, 15, FontStyle.Bold, ColBlue, TextAnchor.MiddleLeft,
                        new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(14f, -75f), new Vector2(-164f, -43f));
                Button(card.transform, selected ? "已选项目" : "配置方案", selected ? ColBlue : ColBtn, selected ? Color.white : ColDark,
                    new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-152f, -19f), new Vector2(-12f, 19f), delegate { _selectedGameId = game.myID; RefreshUi(); });
                if (!selected || report == null) continue;
                AddText(card.transform, F("预估品质影响：{0}{1}% · {2}", report.QualityModifier >= 0 ? "+" : "", (report.QualityModifier * 100f).ToString("0.#"), T(report.Severe ? "体积严重超限" : (report.Good ? "体积与调校表现良好" : "可继续调整平台方案"))), 15, FontStyle.Normal,
                    report.Severe ? (Color)new Color32(168, 30, 30, 255) : (report.Good ? (Color)new Color32(14, 102, 56, 255) : ColMuted), TextAnchor.MiddleLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(14f, 8f), new Vector2(-12f, 34f));
                if (report.Platforms == null) continue;
                for (int p = 0; p < report.Platforms.Count; p++)
                {
                    OptimizationPlatformReport platform = report.Platforms[p];
                    if (platform == null) continue;
                    AddPlatformControls(mS, game, platform);
                }
            }
        }

        private static void AddPlatformControls(mainScript mS, gameScript game, OptimizationPlatformReport platform)
        {
            GameObject card = NewCard("Platform_" + platform.PlatformId, ColSubtle, 122f);
            AddText(card.transform, F("{0} · {1} / {2} · {3}% 容量", T(platform.Name), FormatMb(platform.SizeMb), FormatMb(platform.CapacityMb), (platform.Ratio * 100d).ToString("0")), 16, FontStyle.Bold, ColDark, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -32f), new Vector2(-12f, -6f));
            string depthText = platform.Depth == OptimizationDepth.Deep ? "深度调校" : (platform.Depth == OptimizationDepth.Standard ? "普通调校" : "无调校");
            string compressionText = platform.Compression == OptimizationCompression.AggressiveAi ? "激进 AI 压缩" : (platform.Compression == OptimizationCompression.Standard ? "标准压缩" : "无压缩");
            AddText(card.transform, F("{0} · {1}{2}", T(depthText), T(compressionText), platform.Oversize ? T(" · 超过平台容量") : ""), 15, FontStyle.Normal,
                platform.Oversize ? (Color)new Color32(168, 30, 30, 255) : ColMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -56f), new Vector2(-12f, -32f));
            OptimizationDepth nextDepth = platform.Depth == OptimizationDepth.None ? OptimizationDepth.Standard : (platform.Depth == OptimizationDepth.Standard ? OptimizationDepth.Deep : OptimizationDepth.None);
            long depthCost = OptimizationEngine.GetProjectPlanCost(mS, game, platform.PlatformId, nextDepth, platform.Compression);
            string nextDepthName = nextDepth == OptimizationDepth.None ? "无" : (nextDepth == OptimizationDepth.Standard ? "普通" : "深度");
            Button(card.transform, F("调校：{0} · {1}", T(nextDepthName), Money(depthCost)), ColBlue, Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(10f, 8f), new Vector2(495f, 42f), delegate
                {
                    ApplyPlan(mS, game, platform.PlatformId, nextDepth, platform.Compression);
                });
            OptimizationCompression nextCompression = platform.Compression == OptimizationCompression.None ? OptimizationCompression.Standard : (platform.Compression == OptimizationCompression.Standard ? (OptimizationEngine.HasAiCompute(mS) ? OptimizationCompression.AggressiveAi : OptimizationCompression.None) : OptimizationCompression.None);
            long compressionCost = OptimizationEngine.GetProjectPlanCost(mS, game, platform.PlatformId, platform.Depth, nextCompression);
            string nextCompressionName = nextCompression == OptimizationCompression.None ? "无" : (nextCompression == OptimizationCompression.Standard ? "标准" : "激进 AI");
            Button(card.transform, F("压缩：{0} · {1}", T(nextCompressionName), Money(compressionCost)), ColGreen, Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(505f, 8f), new Vector2(990f, 42f), delegate
                {
                    ApplyPlan(mS, game, platform.PlatformId, platform.Depth, nextCompression);
                });
        }

        private static void BuildPortsTab(mainScript mS)
        {
            List<OptimizationPortWindow> windows = OptimizationEngine.GetPortWindows(mS);
            AddCard("错峰策略窗口 · 首发后间隔 6–28 周，再通过原版移植功能推出后续版本。", ColInfo, new Color32(24, 82, 160, 255), 58f);
            if (windows == null || windows.Count == 0) AddCard("暂无可追踪的首发项目。", ColCard, ColMuted, 48f);
            else
            {
                for (int i = 0; i < windows.Count; i++)
                {
                    OptimizationPortWindow w = windows[i];
                    float forecast = OptimizationEngine.GetStaggerBonus(w.ElapsedWeeks);
                    AddCard(F("{0} · 首发平台 {1} · 已过 {2} 周 ({3}/{4}/{5}) · 错峰窗口第 6–28 周 · 预计评分上限 +{6}%", w.GameName, PlatformName(w.SourceType), w.ElapsedWeeks, w.Year, w.Month, w.Week, (forecast * 100f).ToString("0.#")), ColCard, ColDark, 58f);
                }
            }
            List<OptimizationPortRecord> history = OptimizationEngine.GetPortHistory();
            AddCard("已完成的诚意移植", ColGood, new Color32(14, 102, 56, 255), 48f);
            if (history == null || history.Count == 0) AddCard("完成符合时机的原版移植后，战绩会显示在这里。", ColCard, ColMuted, 48f);
            else
            {
                int start = Math.Max(0, history.Count - 30);
                for (int i = history.Count - 1; i >= start; i--)
                {
                    OptimizationPortRecord h = history[i];
                    AddCard(F("{0} · {1} → {2} · 间隔 {3} 周 · 评分上限 +{4}%", h.GameName, PlatformName(h.SourceType), PlatformName(h.TargetType), h.GapWeeks, (h.QualityBonus * 100f).ToString("0.#")), ColCard, ColDark, 54f);
                }
            }
            AddCard("错峰奖励仅跟随原版移植流程结算，不会模拟点击或改写立项界面。", ColCard, ColMuted, 46f);
        }

        private static void ApplyPlan(mainScript mS, gameScript game, int platformId, OptimizationDepth depth, OptimizationCompression compression)
        {
            if (!OptimizationEngine.CanWrite(mS)) { _notice = "联机模式下不能修改项目优化方案。"; RefreshUi(); return; }
            OptimizationActionResult result = OptimizationEngine.TrySetProjectPlan(mS, game, platformId, depth, compression);
            ApplyResult(result);
        }

        private static void ApplyResult(OptimizationActionResult result)
        {
            switch (result)
            {
                case OptimizationActionResult.Success: _notice = "方案已更新。"; break;
                case OptimizationActionResult.ReadOnly: _notice = "联机模式下工作台为只读。"; break;
                case OptimizationActionResult.AlreadyResearching: _notice = "已有一项工艺研发正在进行。"; break;
                case OptimizationActionResult.MaxLevel: _notice = "引擎优化工艺已达最高等级。"; break;
                case OptimizationActionResult.InsufficientFunds: _notice = "资金不足，无法开始研发。"; break;
                case OptimizationActionResult.AiUnavailable: _notice = "未检测到可用 AI 算力。"; break;
                case OptimizationActionResult.InvalidProject: _notice = "项目状态已变化，请重新选择。"; break;
                case OptimizationActionResult.InvalidPlatform: _notice = "目标平台不可用。"; break;
                default: _notice = "无法应用此项优化方案。"; break;
            }
            RefreshUi();
        }

        private static string PlatformName(int type)
        {
            switch (type)
            {
                case 0: return T("PC"); case 1: return T("主机"); case 2: return T("掌机"); case 3: return T("移动平台"); case 4: return T("街机"); default: return T("未知平台");
            }
        }
        private static string Money(long value) { return value.ToString("N0") + " $"; }
        private static string FormatMb(double value)
        {
            if (value >= 1024d) return (value / 1024d).ToString("0.##") + " " + T("GB");
            if (value > 0d && value < 1d) return (value * 1024d).ToString("0") + " " + T("KB");
            return value.ToString("0.#") + " " + T("MB");
        }

        private static void AddCard(string text, Color bg, Color fg, float height)
        {
            GameObject card = NewCard("InfoCard", bg, height);
            AddText(card.transform, T(text), 16, FontStyle.Normal, fg, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));
        }
        private static GameObject NewCard(string name, Color color, float height)
        {
            GameObject go = UiPool.Get(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(_content, false);
            Image img = go.GetComponent<Image>(); img.sprite = _sprite; img.type = Image.Type.Sliced; img.color = color;
            VanillaSkinKit.Surface(img, "card");
            go.GetComponent<LayoutElement>().preferredHeight = height;
            return go;
        }
        private static GameObject Box(Transform parent, string name, Color color, Vector2 amin, Vector2 amax, Vector2 omin, Vector2 omax)
        {
            GameObject go = UiPool.Get(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>(); rt.anchorMin = amin; rt.anchorMax = amax; rt.offsetMin = omin; rt.offsetMax = omax;
            Image img = go.GetComponent<Image>(); img.sprite = _sprite; img.type = Image.Type.Sliced; img.color = color;
            VanillaSkinKit.Surface(img, name == "Header" ? "header" : "card"); return go;
        }
        private static Text Label(Transform parent, string text, int size, FontStyle style, Color color, TextAnchor align, Vector2 amin, Vector2 amax, Vector2 omin, Vector2 omax)
        {
            GameObject go = UiPool.Get("Label", typeof(RectTransform), typeof(Text)); go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>(); rt.anchorMin = amin; rt.anchorMax = amax; rt.offsetMin = omin; rt.offsetMax = omax;
            Text t = go.GetComponent<Text>(); t.font = _font; t.fontSize = Mathf.Max(size, 13); t.fontStyle = style; t.color = color; t.alignment = align; UiPool.Label(t, T(text)); t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.raycastTarget = false; t.font = VanillaSkinKit.FontOr(_font); VanillaSkinKit.Fit(t); return t;
        }
        private static void AddText(Transform parent, string text, int size, FontStyle style, Color color, TextAnchor align, Vector2 amin, Vector2 amax, Vector2 omin, Vector2 omax)
        {
            Label(parent, text, size, style, color, align, amin, amax, omin, omax);
        }
        private static Button Button(Transform parent, string label, Color color, Color textColor, Vector2 amin, Vector2 amax, Vector2 omin, Vector2 omax, UnityEngine.Events.UnityAction action)
        {
            GameObject go = UiPool.Get("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button)); go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>(); rt.anchorMin = amin; rt.anchorMax = amax; rt.offsetMin = omin; rt.offsetMax = omax;
            Image img = go.GetComponent<Image>(); img.sprite = _sprite; img.type = Image.Type.Sliced; img.color = color;
            Button b = go.GetComponent<Button>(); b.targetGraphic = img; b.interactable = true;

            if (action != null) b.onClick.AddListener(action);
            VanillaSkinKit.StyleButton(b, label == "关闭" ? "close" : "button");
            Label(go.transform, label == "关闭" ? "" : T(label), 15, FontStyle.Bold, textColor, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(6f, 2f), new Vector2(-6f, -2f));
            return b;
        }
    }
}
