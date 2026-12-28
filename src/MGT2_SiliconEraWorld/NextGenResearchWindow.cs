using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SiliconEra.UI;

namespace Mgt2SiliconEraWorld
{
    internal static class NextGenResearchWindow
    {
        private static readonly Color Surface = new Color32(236, 239, 243, 255);
        private static readonly Color Card = new Color32(250, 251, 252, 255);
        private static readonly Color Ink = new Color32(28, 36, 46, 255);
        private static readonly Color Muted = new Color32(74, 90, 108, 255);
        private static readonly Color Blue = new Color32(34, 107, 174, 255);
        private static readonly Color Green = new Color32(24, 115, 64, 255);
        private static readonly Color Red = new Color32(162, 45, 45, 255);
        private static readonly string[] RouteNames = { "游戏特性", "引擎特性", "硬件部件", "硬件功能" };
        private static readonly Image[] Tabs = new Image[RouteNames.Length];

        private static GameObject _root;
        private static RectTransform _content;
        private static ScrollRect _scroll;
        private static Text _status;
        private static Text _policy;
        private static NextGenRoute _route;
        private static int _year;
        private static long _key = long.MinValue, _statusKey=long.MinValue;
        private static long ListKey(mainScript main, bool hasRoom, int staff, int cooldown)
        {
            unchecked {
                long k = ((long)UiPool.LanguageKey*401+main.year)*7+(int)_route;
                k=k*31+WorldState.NextGenCompleted.Count;
                k=k*31+(WorldState.NextGenProject==null?0:1);
                k=k*31+(OpinionEngine.CanWrite(main)?1:0);
                k=k*31+StudioDifficulty.Mode;
                k=k*31+(hasRoom ? staff + 1 : 0);
                k=k*31+cooldown;
                return k*31+(OptimizationEngine.HasAiCompute(main)?1:0);
            }
        }

        internal static bool IsOpen { get { return _root != null && _root.activeInHierarchy; } }

        internal static void Open()
        {
            mainScript main = SiliconEraWorldPlugin.GetMainCached();
            if (!SiliconEraDockAndHubBridge.IsInActiveGameplay(main) || !NativeWorldHubWindow.EnsureThemeReady())
                return;
            if (_root == null) BuildWindow();
            if (_root == null) return;
            NativeWorldHubWindow.Close();
            NativeOptimizationWindow.Close();
            SiliconEraDockAndHubBridge.CloseQuickMenu();
            _root.SetActive(true);
            WorldWindowDragHandle.FitAndClamp((RectTransform)_root.transform);
            _root.transform.SetAsLastSibling();
            RefreshIfOpen(main, "");
        }

        internal static void Close()
        {
            if (_root == null) return;
            ClearSelectionInside(_root.transform);
            _root.SetActive(false);
        }

        internal static void ResetUiState()
        {
            Close();
            if (_root != null) Object.Destroy(_root);
            _root = null;
            _content = null;
            _scroll = null;
            _status = null;
            _policy = null;
            _route = NextGenRoute.Gameplay;
            _key=_statusKey=long.MinValue;
            _year = 0;
            System.Array.Clear(Tabs, 0, Tabs.Length);
        }

        private static void ClearSelectionInside(Transform root)
        {
            EventSystem events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject != null
                && events.currentSelectedGameObject.transform.IsChildOf(root))
                events.SetSelectedGameObject(null);
        }

        private static void BuildWindow()
        {
            Transform canvas = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas();
            if (canvas == null) return;
            Vector2 center = new Vector2(.5f, .5f);
            _root = Box(canvas, "MGT2_SiliconEra_NextGenResearch", Surface,
                center, center, new Vector2(-510f, -320f), new Vector2(510f, 320f)).gameObject;
            _root.SetActive(false);
            Image bg = _root.GetComponent<Image>();
            bg.sprite = NativeWorldHubWindow.RoundedSprite;
            bg.type = Image.Type.Sliced;
            VanillaSkinKit.Surface(bg, "window");
            Outline edge = _root.AddComponent<Outline>();
            edge.effectColor = new Color32(42, 58, 78, 210);
            edge.effectDistance = new Vector2(2f, -2f);

            Vector2 leftTop = new Vector2(0f, 1f);
            RectTransform header = Box(_root.transform, "Header", Blue, leftTop, Vector2.one,
                new Vector2(0f, -50f), Vector2.zero);
            header.gameObject.AddComponent<WorldWindowDragHandle>().Initialize((RectTransform)_root.transform);
            VanillaSkinKit.Title(Label(header, "Title", NextGenResearch.Translate("次世代超前研发"), 20, FontStyle.Bold,
                Color.white, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                new Vector2(16f, 0f), new Vector2(-130f, 0f)), "research");
            MakeButton(header, "Close", "关闭", Red, Color.white, Vector2.right, Vector2.one,
                new Vector2(-108f, 9f), new Vector2(-12f, -9f), Close);

            _policy = Label(_root.transform, "ResearchRules", "", 15, FontStyle.Normal, Ink,
                TextAnchor.MiddleLeft, leftTop, Vector2.one, new Vector2(16f, -113f), new Vector2(-16f, -53f));
            for (int i = 0; i < RouteNames.Length; i++)
            {
                NextGenRoute route = (NextGenRoute)i;
                Button button = MakeButton(_root.transform, route.ToString(), RouteNames[i], Card, Ink,
                    new Vector2(i / 4f, 1f), new Vector2((i + 1) / 4f, 1f),
                    new Vector2(10f, -156f), new Vector2(-10f, -115f),
                    delegate
                    {
                        if (_route == route) return;
                        _route = route;
                        RefreshIfOpen(SiliconEraWorldPlugin.GetMainCached(), "");
                    });
                Tabs[i] = button.GetComponent<Image>();
            }

            RectTransform viewport = Box(_root.transform, "TechnologyViewport", new Color32(227, 234, 242, 255),
                Vector2.zero, Vector2.one, new Vector2(12f, 61f), new Vector2(-12f, -166f));
            viewport.gameObject.AddComponent<RectMask2D>();
            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _content = Rect(viewport, "TechnologyList", leftTop, Vector2.one, Vector2.zero, Vector2.zero);
            _content.pivot = new Vector2(.5f, 1f);
            VerticalLayoutGroup layout = _content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 7f;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll.viewport = viewport;
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 32f;

            _status = Label(_root.transform, "ProjectStatus", "", 16, FontStyle.Bold, Muted, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.right, new Vector2(16f, 6f), new Vector2(-16f, 56f));
        }

        internal static void UpdateCalendar(mainScript main)
        {
            if (!IsOpen) return;
            int staff;
            bool hasRoom = NextGenResearch.ResearchStaff(main, out staff);
            if (_year != main.year || _key != ListKey(main, hasRoom, staff, NextGenResearch.CooldownLeft(main)))
                RefreshIfOpen(main, "");
            else if (WorldState.NextGenProject != null) SetStatus(main, "");
        }

        internal static void RefreshIfOpen(mainScript main, string notice)
        {
            if (!IsOpen) return;
            if (!SiliconEraDockAndHubBridge.IsInActiveGameplay(main))
            {
                Close();
                return;
            }
            int staff;
            bool hasRoom = NextGenResearch.ResearchStaff(main, out staff);
            int cooldown = NextGenResearch.CooldownLeft(main);
            long next = ListKey(main, hasRoom, staff, cooldown);
            if (_key==next) { SetStatus(main,notice);return; }
            _key=next;_statusKey=long.MinValue;
            _year = main.year;
            string requirement = !hasRoom ? NextGenResearch.Translate("超前研发需要科研部。")
                : NextGenResearch.Format("在岗科研人员：{0}/{1}", staff, NextGenResearch.RequiredStaff);
            _policy.text = NextGenResearch.Format("可超前研发 1–{0} 年的技术，同时只能进行一个项目。", NextGenResearch.MaximumLead)
                + "\n" + requirement
                + (cooldown > 0 ? " · " + NextGenResearch.Format("技术消化冷却：剩余 {0} 周", cooldown) : "")
                + "\n" + NextGenResearch.Translate(OptimizationEngine.HasAiCompute(main)
                    ? "AI 机房已将项目工期缩短 25%。" : "完成后将在原版研究菜单开放该技术。");
            bool canStart = OpinionEngine.CanWrite(main) && WorldState.NextGenProject == null
                && hasRoom && staff >= NextGenResearch.RequiredStaff && cooldown == 0;
            for (int i = 0; i < Tabs.Length; i++)
            {
                bool selected = i == (int)_route;
                Tabs[i].color = selected ? Blue : Card;
                Tabs[i].GetComponentInChildren<Text>().color = selected ? Color.white : Ink;
            }

            ClearSelectionInside(_content);
            _scroll.StopMovement();
            _content.anchoredPosition = Vector2.zero;

            using(UiPool.Begin(_content,(int)_route))
            {
            List<NextGenCandidate> candidates = NextGenResearch.GetCandidates(main, _route);
            foreach (NextGenCandidate candidate in candidates)
                AddCandidate(main, candidate, canStart);
            if (candidates.Count == 0)
            {
                RectTransform empty = NewRow("NoCandidates", 58f);
                Label(empty, "EmptyMessage", NextGenResearch.Translate("当前路线没有可超前研发的技术。"),
                    16, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    new Vector2(14f, 5f), new Vector2(-14f, -5f));
            }
            }
            SetStatus(main, notice);
        }

        private static void SetStatus(mainScript main, string notice)
        {
            long next = ((long)(notice??"").GetHashCode()<<32) + (WorldState.NextGenProject==null?-1:WorldState.NextGenProject.WeeksLeft);
            if(next==_statusKey)return;
            _statusKey=next;
            var lines = new List<string>(2);
            if (!OpinionEngine.CanWrite(main)) lines.Add(NextGenResearch.Translate("联机模式：仅可浏览。"));
            if (!string.IsNullOrEmpty(notice)) lines.Add(NextGenResearch.Translate(notice));
            NextGenProject project = WorldState.NextGenProject;
            if (project != null && lines.Count < 2)
                lines.Add(NextGenResearch.Format("项目进行中：{0} · 剩余 {1}/{2} 周",
                    NextGenResearch.Name(main, project), project.WeeksLeft, project.TotalWeeks));
            _status.text = string.Join("\n", lines.ToArray());
        }

        private static void AddCandidate(mainScript main, NextGenCandidate candidate, bool canStart)
        {
            RectTransform row = NewRow("Technology_" + candidate.Index, 67f);
            Label(row, "TechnologyName", candidate.Name, 17, FontStyle.Bold, Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, .5f), Vector2.one, new Vector2(14f, -2f), new Vector2(-190f, -5f));
            Label(row, "ResearchQuote", NextGenResearch.Format("原定 {0} 年 · {1} · {2} 周",
                candidate.ScheduledYear, main.GetMoney(candidate.Cost, true), candidate.Weeks),
                15, FontStyle.Normal, Muted, TextAnchor.MiddleLeft, Vector2.zero, new Vector2(1f, .5f),
                new Vector2(14f, 3f), new Vector2(-190f, 2f));
            Button start = MakeButton(row, "StartProject_" + candidate.Index, "启动项目", Green, Color.white,
                new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-176f, -20f), new Vector2(-12f, 20f),
                delegate
                {
                    mainScript session = SiliconEraWorldPlugin.GetMainCached();
                    if (session != main || !SiliconEraDockAndHubBridge.IsInActiveGameplay(session)) return;
                    string notice;
                    if (NextGenResearch.TryStart(session, candidate.Route, candidate.Index, out notice))
                        RefreshIfOpen(session, notice);
                    else
                        SetStatus(session, notice);
                });
            start.interactable = canStart;
        }

        private static RectTransform NewRow(string name, float height)
        {
            RectTransform row = Box(_content, name, Card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiPool.Add<LayoutElement>(row.gameObject).preferredHeight = height;
            return row;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, bool textOnly=false)
        {
            RectTransform rect = UiPool.Get(name, typeof(RectTransform),textOnly?typeof(Text):typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static RectTransform Box(Transform parent, string name, Color color, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rect = Rect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax);
            Image image = UiPool.Add<Image>(rect.gameObject);
            image.color = color;
            VanillaSkinKit.Surface(image, name == "Header" ? "header" : "card");
            return rect;
        }

        private static Text Label(Transform parent, string name, string value, int size, FontStyle style,
            Color color, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            Text label = UiPool.Add<Text>(Rect(parent, name, anchorMin, anchorMax, offsetMin, offsetMax,true).gameObject);
            label.font = NativeWorldHubWindow.ThemeFont;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = alignment;
            label.supportRichText = false;
            label.raycastTarget = false;
            UiPool.Label(label,value);
            label.font = VanillaSkinKit.FontOr(label.font);
            VanillaSkinKit.Fit(label);
            return label;
        }

        private static Button MakeButton(Transform parent, string name, string label, Color background, Color foreground,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, UnityEngine.Events.UnityAction action)
        {
            RectTransform rect = Box(parent, name, background, anchorMin, anchorMax, offsetMin, offsetMax);
            var button = UiPool.Add<Button>(rect.gameObject);
            button.targetGraphic = rect.GetComponent<Image>();
            VanillaSkinKit.StyleButton(button, name == "Close" ? "close" : "button");
            button.onClick.AddListener(action);
            Label(rect, "Label", name == "Close" ? "" : NextGenResearch.Translate(label), 15, FontStyle.Bold, foreground,
                TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(5f, 0f), new Vector2(-5f, 0f));
            return button;
        }
    }
}
