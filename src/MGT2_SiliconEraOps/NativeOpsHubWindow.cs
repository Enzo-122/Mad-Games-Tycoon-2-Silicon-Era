using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Mgt2SiliconEraOps
{
    // 100% Native Unity UGUI Executive Hub for Active Subsidiary Operations & Custom Crowdfunding.
    // Reuses vanilla MGT2 Canvas, fonts, sprites, and palette; zero per-frame FindObjectOfType scans.
    internal static class NativeOpsHubWindow
    {
        private static GameObject _overlayCanvasGo;
        private static GameObject _root;
        private static RectTransform _contentArea;
        private static Text _statusBanner;
        private static Button[] _tabBtns;
        private static Image[] _tabImgs;
        private static Text[] _tabLbls;

        private static Font _font;
        private static Sprite _roundedSprite;
        private static Transform _canvasRoot;

        private static int _activeTab;
        private static float _nextRefresh;
        private static string _noticeText = "";

        // Crowdfunding selection state
        private static int _selectedGameId = -1;
        private static float _goalMultiplier = 1.0f;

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

        private static Transform GetOrCreateOverlayCanvas()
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

        private static bool EnsureThemeReady()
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
                _roundedSprite = CreateRoundedSprite(16, 4);

            return _canvasRoot != null && _font != null;
        }

        private static Sprite CreateRoundedSprite(int size, int r)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = x < r ? r - x : (x >= size - r ? x - (size - 1 - r) : 0);
                    int dy = y < r ? r - y : (y >= size - r ? y - (size - 1 - r) : 0);
                    byte a = (dx * dx + dy * dy <= r * r) ? (byte)255 : (byte)0;
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static Transform FindPopupWindowFrame(Transform parentMenu)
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
            if (parentMenu == null || !EnsureThemeReady()) return;
            Transform target = FindPopupWindowFrame(parentMenu);
            if (target == null) return;

            var existing = target.Find(btnName);
            if (existing != null)
            {
                existing.SetAsLastSibling();
                return;
            }

            var go = new GameObject(btnName, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(target, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(156f, 28f);

            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = ColHeader;

            var ol = go.AddComponent<Outline>();
            ol.effectColor = new Color32(16, 38, 66, 220);
            ol.effectDistance = new Vector2(1.2f, -1.2f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            int captured = tabIdx;
            btn.onClick.AddListener(delegate { OpenTab(captured); });

            var tGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            tGo.transform.SetParent(go.transform, false);
            var trt = tGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(6f, 2f);
            trt.offsetMax = new Vector2(-6f, -2f);
            var txt = tGo.GetComponent<Text>();
            txt.font = _font;
            txt.fontSize = 13;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;
            txt.text = label;
            go.transform.SetAsLastSibling();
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
            if (!EnsureThemeReady()) return;
            if (_root == null) BuildWindow();
            _activeTab = tabIdx;
            _noticeText = "";
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            RefreshUi();
            _nextRefresh = Time.unscaledTime + 1.0f;
        }

        internal static void Close()
        {
            if (_root != null) _root.SetActive(false);
        }

        // Only rebuild visible cards when their data changes. UI actions refresh immediately.
        private static long _displayKey;
        private static long ReadDisplayKey()
        {
            mainScript main = SiliconEraOpsPlugin.GetMainCached();
            if (main == null) return long.MinValue;
            unchecked
            {
                long key = (main.year * 13L + main.month) * 6L + main.week;
                key = key * 31 + main.money;
                key = key * 31 + (main.multiplayer || main.mpLobbyOpen ? 1 : 0);
                key = key * 31 + OpsState.Policies.Count;
                key = key * 31 + OpsState.Campaigns.Count;
                key = key * 31 + OpsState.ActivityLog.Count;
                if (OpsState.ActivityLog.Count > 0) key = key * 31 + OpsState.ActivityLog[0].GetHashCode();
                return key;
            }
        }

        internal static void TickWhileOpen()
        {
            if (!IsOpen) return;
            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + 1.0f;
                if (_displayKey != ReadDisplayKey()) RefreshUi();
            }
        }

        private static void BuildWindow()
        {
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

            var outline = _root.AddComponent<Outline>();
            outline.effectColor = new Color32(45, 62, 82, 220);
            outline.effectDistance = new Vector2(2f, -2f);

            // Header bar
            var hdr = CreateBox(_root.transform, "Header", ColHeader, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -46f), Vector2.zero);
            CreateText(hdr.transform, "硅谷纪元 · 企业运营中心（子公司与众筹）", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(16f, 0f), new Vector2(-120f, 0f));

            CreateButton(hdr.transform, "关闭", ColBtnDanger, Color.white, 13,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-78f, -14f), new Vector2(-12f, 14f),
                delegate { Close(); });

            // Tab bar
            var tabBar = CreateBox(_root.transform, "TabBar", ColSubtle, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -88f), new Vector2(0f, -46f));
            string[] tabTitles = new string[] { "子公司主动运营 (Ctrl+Shift+S)", "自定义众筹管理 (Ctrl+Shift+C)", "运营动态日志" };
            _tabBtns = new Button[3];
            _tabImgs = new Image[3];
            _tabLbls = new Text[3];
            float w = 270f;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var b = CreateButton(tabBar.transform, tabTitles[i], ColBtn, ColDark, 14,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(12f + i * (w + 10f), -16f), new Vector2(12f + i * (w + 10f) + w, 16f),
                    delegate { _activeTab = idx; _noticeText = ""; RefreshUi(); });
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

            for (int i = 0; i < 3; i++)
            {
                bool sel = (i == _activeTab);
                _tabImgs[i].color = sel ? ColBtnActive : ColBtn;
                _tabLbls[i].color = sel ? Color.white : ColDark;
            }

            // Clear old rows
            for (int i = _contentArea.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(_contentArea.GetChild(i).gameObject);

            var mS = SiliconEraOpsPlugin.GetMainCached();
            if (mS == null)
            {
                AddInfoCard("游戏尚未进入存档，请先开始或读取存档。", ColWarnBg, ColWarnText);
                return;
            }

            if (_activeTab == 0) BuildSubsidiaryTab(mS);
            else if (_activeTab == 1) BuildCrowdfundingTab(mS);
            else BuildLogTab();

            _statusBanner.text = string.IsNullOrEmpty(_noticeText)
                ? "快捷键：Ctrl+Shift+S 子公司主动运营 · Ctrl+Shift+C 自定义众筹 · Esc 关闭窗口"
                : _noticeText;
        }

        // =====================================================================
        // TAB 0: ACTIVE SUBSIDIARY OPERATIONS
        // =====================================================================
        private static void BuildSubsidiaryTab(mainScript mS)
        {
            AddInfoCard("子公司主动运营：已收购子公司不再只是被动收钱账户，可自动维护老游戏（除虫/更新/回血热度）、培育旗下 IP 声望，并加速或由你一键批准自主立项开发新作。", ColCard, ColDark);

            var subs = SubsidiaryOpsEngine.GetActiveSubsidiaries(mS);
            if (subs.Count == 0)
            {
                AddInfoCard("当前暂无已收购的在运营子公司。请在原版「发行商/开发商」收购工作室后，在此分配运营指令！", ColWarnBg, ColWarnText);
                return;
            }

            for (int i = 0; i < subs.Count; i++)
            {
                var sub = subs[i];
                var pol = OpsState.GetOrCreatePolicy(sub.myID);
                var devGame = sub.FindGameInDevelopment();

                var card = CreateLayoutCard(ColCard, 118f);
                string devStatus = devGame != null
                    ? ("正在研发：《" + devGame.GetNameSimple() + "》")
                    : ("空闲待命（距下次自主立项约 " + Math.Max(1, sub.newGameInWeeks) + " 周）");

                CreateText(card.transform, sub.GetName() + "   ·   " + devStatus, 15, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -30f), new Vector2(-160f, -8f));

                string statsLine = string.Format("累计维护补丁：{0} 次   ·   累计修复缺陷：{1}   ·   IP 声望培育：+{2}   ·   已批准立项：{3} 款",
                    pol.PatchesShipped, pol.BugsFixedTotal, pol.IpPointsGained, pol.ProjectsGreenlit);
                CreateText(card.transform, statsLine, 12, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -56f), new Vector2(-160f, -32f));

                // Greenlight autonomous project button
                var capturedSub = sub;
                bool canGreenlight = (devGame == null && pol.Mode != SubsidiaryMode.Passive);
                CreateButton(card.transform, devGame != null ? "研发进行中" : "立即批准立项",
                    canGreenlight ? ColBtnGreen : ColSubtle, canGreenlight ? Color.white : ColMuted, 13,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-148f, -44f), new Vector2(-12f, -10f),
                    delegate
                    {
                        string msg;
                        SubsidiaryOpsEngine.GreenlightProject(mS, capturedSub, out msg, true);
                        _noticeText = msg;
                        RefreshUi();
                    });

                // 4 directive mode buttons
                string[] modeNames = new string[] { "全权协同运营", "老游戏与 IP 维护", "专注自主立项", "仅被动分红" };
                float bw = 186f;
                for (int m = 0; m < 4; m++)
                {
                    int capturedMode = m;
                    bool isCur = ((int)pol.Mode == m);
                    CreateButton(card.transform, modeNames[m],
                        isCur ? ColBtnActive : ColBtn, isCur ? Color.white : ColDark, 12,
                        new Vector2(0f, 0f), new Vector2(0f, 0f),
                        new Vector2(12f + m * (bw + 8f), 12f), new Vector2(12f + m * (bw + 8f) + bw, 42f),
                        delegate
                        {
                            pol.Mode = (SubsidiaryMode)capturedMode;
                            _noticeText = capturedSub.GetName() + " 运营指令已切换为：" + modeNames[capturedMode];
                            RefreshUi();
                        });
                }
            }
        }

        // =====================================================================
        // TAB 1: CUSTOM CROWDFUNDING & PUBLIC BACKLASH
        // =====================================================================
        private static void BuildCrowdfundingTab(mainScript mS)
        {
            AddInfoCard("自定义众筹与反噬机制：为开发中游戏自由设定筹款目标。目标越高收益越大，但过度画饼会触发舆论反噬（掉粉、IP 受损），且发售评分低于承诺线将引发支持者口碑崩盘！", ColCard, ColDark);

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
                // Game selector row
                var selCard = CreateLayoutCard(ColCard, 66f);
                CreateText(selCard.transform, "选择开发中作品（每款限发起一次）：", 13, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -26f), new Vector2(-12f, -6f));

                int maxShow = Math.Min(eligible.Count, 4);
                float gw = 190f;
                for (int i = 0; i < maxShow; i++)
                {
                    var g = eligible[i];
                    bool isSel = g.myID == selected.myID;
                    CreateButton(selCard.transform, g.GetNameSimple(),
                        isSel ? ColBtnActive : ColBtn, isSel ? Color.white : ColDark, 12,
                        new Vector2(0f, 0f), new Vector2(0f, 0f),
                        new Vector2(12f + i * (gw + 8f), 8f), new Vector2(12f + i * (gw + 8f) + gw, 36f),
                        delegate { _selectedGameId = g.myID; _goalMultiplier = 1.0f; RefreshUi(); });
                }

                // Goal customizer & live risk preview
                long safeGoal = CrowdfundingEngine.ComputeSafeGoal(mS, selected);
                long customGoal = Math.Max(20000L, (long)(Math.Round((safeGoal * (double)_goalMultiplier) / 10000.0) * 10000.0));
                var risk = CrowdfundingEngine.EvaluateRisk(mS, selected, customGoal);

                var cfgCard = CreateLayoutCard(ColCard, 178f);
                CreateText(cfgCard.transform, "自定义筹款目标：" + mS.GetMoney(risk.TargetGoal, true)
                    + "   （信任安全基准：" + mS.GetMoney(risk.SafeGoal, true) + " · 倍率 " + risk.GoalRatio.ToString("0.00") + "x）",
                    15, FontStyle.Bold, ColDark, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -34f), new Vector2(-12f, -8f));

                // Preset goal tier buttons
                float[] presets = new float[] { 0.6f, 1.0f, 1.6f, 2.5f, 4.0f };
                string[] presetNames = new string[] { "0.6x 稳健", "1.0x 基准", "1.6x 激进", "2.5x 贪婪", "4.0x 豪赌" };
                for (int p = 0; p < presets.Length; p++)
                {
                    float pv = presets[p];
                    bool active = Math.Abs(_goalMultiplier - pv) < 0.05f;
                    CreateButton(cfgCard.transform, presetNames[p],
                        active ? ColBtnActive : ColBtn, active ? Color.white : ColDark, 12,
                        new Vector2(0f, 1f), new Vector2(0f, 1f),
                        new Vector2(12f + p * 114f, -72f), new Vector2(12f + p * 114f + 106f, -42f),
                        delegate { _goalMultiplier = pv; RefreshUi(); });
                }

                // Fine adjust -10% / +10%
                CreateButton(cfgCard.transform, "-10%", ColSubtle, ColDark, 12,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(590f, -72f), new Vector2(655f, -42f),
                    delegate { _goalMultiplier = Mathf.Clamp(_goalMultiplier - 0.1f, 0.4f, 5.0f); RefreshUi(); });
                CreateButton(cfgCard.transform, "+10%", ColSubtle, ColDark, 12,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(663f, -72f), new Vector2(728f, -42f),
                    delegate { _goalMultiplier = Mathf.Clamp(_goalMultiplier + 0.1f, 0.4f, 5.0f); RefreshUi(); });

                // Live risk bar
                Color rBg = risk.GoalRatio <= 1.15f ? ColGoodBg : (risk.GoalRatio <= 1.85f ? ColWarnBg : ColBadBg);
                Color rTxt = risk.GoalRatio <= 1.15f ? ColGoodText : (risk.GoalRatio <= 1.85f ? ColWarnText : ColBadText);
                var rBox = CreateBox(cfgCard.transform, "RiskBox", rBg,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -126f), new Vector2(-12f, -80f));
                string riskText = string.Format(
                    "风险评估：【{0}】   ·   筹款成功率：{1}%   ·   过度画饼即时反噬风险：{2}%   ·   发售达标评分线：≥{3}%",
                    risk.RiskLabel, risk.SuccessChancePct, risk.ImmediateBacklashRiskPct, risk.RequiredReviewBar);
                CreateText(rBox.transform, riskText, 13, FontStyle.Bold, rTxt, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, new Vector2(10f, 0f), new Vector2(-10f, 0f));

                // Launch campaign button
                var capturedGame = selected;
                long capturedTarget = risk.TargetGoal;
                CreateText(cfgCard.transform, "筹备与平台宣传费（4%）：" + mS.GetMoney(risk.CampaignSetupCost, true) + "   ·   周期：4 周",
                    12, FontStyle.Normal, ColMuted, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0f), new Vector2(0.65f, 0f), new Vector2(12f, 10f), new Vector2(0f, 40f));

                Color launchCol = risk.GoalRatio > 2.2f ? ColBtnDanger : (risk.GoalRatio > 1.4f ? ColBtnWarn : ColBtnGreen);
                CreateButton(cfgCard.transform, "启动自定义众筹", launchCol, Color.white, 14,
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-210f, 10f), new Vector2(-12f, 42f),
                    delegate
                    {
                        string msg;
                        CrowdfundingEngine.StartCampaign(mS, capturedGame, capturedTarget, out msg);
                        _noticeText = msg;
                        RefreshUi();
                    });
            }
            else
            {
                AddInfoCard("当前没有可发起新众筹的开发项目（请在开发部门立项新游戏后再开启众筹）。", ColWarnBg, ColWarnText);
            }

            // Active & Past Campaigns list
            if (OpsState.Campaigns.Count > 0)
            {
                AddSectionTitle("众筹项目与发售口碑追踪");
                foreach (var kv in OpsState.Campaigns)
                {
                    var c = kv.Value;
                    Color cardCol = !c.Finished ? ColCard : (c.OverpromiseBacklashTriggered || c.OutcomeSummary.Contains("翻车") ? ColBadBg : ColGoodBg);
                    var card = CreateLayoutCard(cardCol, 64f);
                    string line1 = string.Format("《{0}》   目标：{1}   已筹：{2}   （达标评分线 ≥{3}%）",
                        c.GameName, mS.GetMoney(c.TargetGoal, true), mS.GetMoney(c.RaisedAmount, true), c.RequiredReview);
                    string line2 = !c.Finished
                        ? ("状态：众筹进行中，剩余 " + c.WeeksLeft + " 周")
                        : ("结果：" + c.OutcomeSummary);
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
        private static void BuildLogTab()
        {
            if (OpsState.ActivityLog.Count == 0)
            {
                AddInfoCard("暂无运营动态记录。开启子公司运营或发起众筹后，每周进展将实时记录于此。", ColCard, ColMuted);
                return;
            }
            for (int i = 0; i < OpsState.ActivityLog.Count; i++)
            {
                string entry = OpsState.ActivityLog[i];
                bool isBad = entry.Contains("反噬") || entry.Contains("失败");
                AddInfoCard(entry, isBad ? ColBadBg : ColCard, isBad ? ColBadText : ColDark);
            }
        }

        // =====================================================================
        // UGUI BUILDER HELPERS
        // =====================================================================
        private static GameObject CreateBox(Transform parent, string name, Color col, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = col;
            return go;
        }

        private static GameObject CreateLayoutCard(Color col, float height)
        {
            var go = new GameObject("Card", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(_contentArea, false);
            var img = go.GetComponent<Image>();
            img.sprite = _roundedSprite;
            img.type = Image.Type.Sliced;
            img.color = col;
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
            var go = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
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
            t.text = text;
            return t;
        }

        private static Button CreateButton(Transform parent, string label, Color bg, Color fg, int size,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, UnityAction onClick)
        {
            var go = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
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
            CreateText(go.transform, label, size, FontStyle.Bold, fg, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, new Vector2(4f, 2f), new Vector2(-4f, -2f));
            return btn;
        }
    }
}
