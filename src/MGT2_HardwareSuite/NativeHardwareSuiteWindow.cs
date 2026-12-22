using SiliconEra.UI;
﻿using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Mgt2HardwareSuite
{
    /// <summary>
    /// 100% native Mad Games Tycoon 2 uGUI window powered by Mgt2HardwareNativeUI.NativeThemeKit.
    /// Matches the game's glossy blue header, rounded light panels, native buttons, progress bars,
    /// mini sales charts, modal lock, and click SFX — with automatic fallback to IMGUI if NativeThemeKit is absent.
    /// </summary>
    public static class NativeHardwareSuiteWindow
    {
        // ThemeKit reflection cache
        private static bool _themeResolved;
        private static bool _themeAvailable;
        private static Type _tThemeKit;
        private static MethodInfo _mEnsureReady;
        private static MethodInfo _mPlayClick;
        private static FieldInfo _themeCanvas;
        private static GUI_Main _modalOwner;
        private static GameObject _overlay;
        private static MethodInfo _mCreateWindowShell;
        private static MethodInfo _mCreateText;
        private static MethodInfo _mCreatePanel;
        private static MethodInfo _mCreateButton;
        private static MethodInfo _mCreateInputField;
        private static MethodInfo _mCreateScrollView;
        private static MethodInfo _mCreateBanner;
        private static MethodInfo _mCreateProgressBar;
        private static MethodInfo _mCreateMiniBarChart;

        private static FieldInfo _fColCardBg;
        private static FieldInfo _fColSubtleBg;
        private static FieldInfo _fColBtnNormal;
        private static FieldInfo _fColBtnActive;
        private static FieldInfo _fColBtnGreen;
        private static FieldInfo _fColBtnDanger;
        private static FieldInfo _fColTextDark;
        private static FieldInfo _fColTextMuted;
        private static FieldInfo _fColGoodBg;
        private static FieldInfo _fColGoodText;
        private static FieldInfo _fColWarnBg;
        private static FieldInfo _fColWarnText;
        private static FieldInfo _fColInfoBg;
        private static FieldInfo _fColInfoText;

        // Window UI state
        private static GameObject _root;
        private static long _shownCash;
        private static ulong _lastUiKey;
        private static ulong _lastStructure;
        private static bool _hasUiKey;
        private static RectTransform _bodyParent;
        private static ScrollRect _scrollRect;
        private static Text _statusBannerText;
        private static Text _researchBannerText;
        private static GameObject _noticeRow;
        private static Text _noticeText;
        private static Button[] _tabBtns;
        private static int _tabIndex = 1; // 0=总览, 1..5=5大品类, 6=笔记本装配
        private static float _nextAutoRefresh;

        // Draft state per category
        private static readonly Dictionary<PartCategory, PartMarket> _draftMarket = new Dictionary<PartCategory, PartMarket>();
        private static readonly Dictionary<PartCategory, ArchStyle> _draftArch = new Dictionary<PartCategory, ArchStyle>();
        private static readonly Dictionary<PartCategory, int> _draftTier = new Dictionary<PartCategory, int>();
        private static readonly Dictionary<PartCategory, string> _draftName = new Dictionary<PartCategory, string>();
        private static bool _draftsInitialized;

        // Inline rename state
        private static string _renamingProductId = "";
        private static string _renameBuffer = "";

        private static readonly string[] TabLabels = new[]
        {
            "总览与生态", "CPU 处理器", "内存 RAM", "硬盘存储", "显示屏幕", "电池模块", "笔记本装配"
        };

        public static bool IsAvailable
        {
            get
            {
                EnsureThemeResolved();
                return _themeAvailable;
            }
        }

        public static bool IsOpen
        {
            get { return _root != null && _root.activeSelf; }
        }

        private static void EnsureDraftsInitialized()
        {
            if (_draftsInitialized) return;
            _draftsInitialized = true;
            for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
            {
                var c = HardwareSuiteState.AllCategories[i];
                _draftMarket[c] = PartMarket.Consumer;
                _draftArch[c] = ArchStyle.Balanced;
                _draftTier[c] = 3;
                _draftName[c] = "";
            }
        }

        private static void EnsureThemeResolved()
        {
            if (_themeResolved) return;
            _themeResolved = true;
            try
            {
                var asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < asms.Length; i++)
                {
                    var t = asms[i].GetType("Mgt2HardwareNativeUI.NativeThemeKit");
                    if (t != null) { _tThemeKit = t; break; }
                }
                if (_tThemeKit == null) return;

                const BindingFlags bf = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                _mEnsureReady = _tThemeKit.GetMethod("EnsureReady", bf);
                _mPlayClick = _tThemeKit.GetMethod("PlayClick", bf);
                _themeCanvas = _tThemeKit.GetField("UiCanvasRoot", bf);
                _mCreateWindowShell = _tThemeKit.GetMethod("CreateWindowShell", bf);
                _mCreateText = _tThemeKit.GetMethod("CreateText", bf);
                _mCreatePanel = _tThemeKit.GetMethod("CreatePanel", bf);
                _mCreateButton = _tThemeKit.GetMethod("CreateButton", bf);
                _mCreateInputField = _tThemeKit.GetMethod("CreateInputField", bf);
                _mCreateScrollView = _tThemeKit.GetMethod("CreateScrollView", bf);
                _mCreateBanner = _tThemeKit.GetMethod("CreateBanner", bf);
                _mCreateProgressBar = _tThemeKit.GetMethod("CreateProgressBar", bf);
                _mCreateMiniBarChart = _tThemeKit.GetMethod("CreateMiniBarChart", bf);

                _fColCardBg = _tThemeKit.GetField("ColCardBg", bf);
                _fColSubtleBg = _tThemeKit.GetField("ColSubtleBg", bf);
                _fColBtnNormal = _tThemeKit.GetField("ColBtnNormal", bf);
                _fColBtnActive = _tThemeKit.GetField("ColBtnActive", bf);
                _fColBtnGreen = _tThemeKit.GetField("ColBtnGreen", bf);
                _fColBtnDanger = _tThemeKit.GetField("ColBtnDanger", bf);
                _fColTextDark = _tThemeKit.GetField("ColTextDark", bf);
                _fColTextMuted = _tThemeKit.GetField("ColTextMuted", bf);
                _fColGoodBg = _tThemeKit.GetField("ColGoodBg", bf);
                _fColGoodText = _tThemeKit.GetField("ColGoodText", bf);
                _fColWarnBg = _tThemeKit.GetField("ColWarnBg", bf);
                _fColWarnText = _tThemeKit.GetField("ColWarnText", bf);
                _fColInfoBg = _tThemeKit.GetField("ColInfoBg", bf);
                _fColInfoText = _tThemeKit.GetField("ColInfoText", bf);

                _themeAvailable = _mEnsureReady != null
                    && _themeCanvas != null
                    && _mCreateWindowShell != null
                    && _mCreateScrollView != null
                    && _mCreatePanel != null
                    && _mCreateText != null
                    && _mCreateButton != null;
            }
            catch (Exception ex)
            {
                HardwareSuitePlugin.LogWarn("NativeHardwareSuiteWindow theme resolve error: " + ex.Message);
                _themeAvailable = false;
            }
        }

        // ==================== THEMEKIT HELPERS ====================

        private static Color Col(FieldInfo f, Color fallback)
        {
            if (f == null) return fallback;
            try { return (Color)f.GetValue(null); } catch { return fallback; }
        }

        private static Color CCardBg { get { return Col(_fColCardBg, new Color(0.96f, 0.97f, 0.98f, 1f)); } }
        private static Color CSubtleBg { get { return Col(_fColSubtleBg, new Color(0.90f, 0.92f, 0.95f, 1f)); } }
        private static Color CBtnNormal { get { return Col(_fColBtnNormal, new Color(0.84f, 0.87f, 0.92f, 1f)); } }
        private static Color CBtnActive { get { return Col(_fColBtnActive, new Color(0.16f, 0.45f, 0.78f, 1f)); } }
        private static Color CBtnGreen { get { return Col(_fColBtnGreen, new Color(0.13f, 0.56f, 0.30f, 1f)); } }
        private static Color CBtnDanger { get { return Col(_fColBtnDanger, new Color(0.76f, 0.22f, 0.22f, 1f)); } }
        private static Color CTextDark { get { return Col(_fColTextDark, new Color(0.12f, 0.15f, 0.20f, 1f)); } }
        private static Color CTextMuted { get { return Col(_fColTextMuted, new Color(0.42f, 0.47f, 0.54f, 1f)); } }
        private static Color CGoodBg { get { return Col(_fColGoodBg, new Color(0.86f, 0.96f, 0.90f, 1f)); } }
        private static Color CGoodText { get { return Col(_fColGoodText, new Color(0.06f, 0.44f, 0.22f, 1f)); } }
        private static Color CWarnBg { get { return Col(_fColWarnBg, new Color(1.0f, 0.95f, 0.82f, 1f)); } }
        private static Color CWarnText { get { return Col(_fColWarnText, new Color(0.58f, 0.35f, 0.04f, 1f)); } }
        private static Color CInfoBg { get { return Col(_fColInfoBg, new Color(0.87f, 0.93f, 1.0f, 1f)); } }
        private static Color CInfoText { get { return Col(_fColInfoText, new Color(0.10f, 0.34f, 0.65f, 1f)); } }

        private static bool CallEnsureReady()
        {
            if (_mEnsureReady == null) return false;
            try { return Convert.ToBoolean(_mEnsureReady.Invoke(null, null)); } catch { return false; }
        }

        private static void PlayClick()
        {
            try { if (_mPlayClick != null) _mPlayClick.Invoke(null, null); } catch { }
        }

        private static void OpenModal()
        {
            var plugin = HardwareSuitePlugin.Instance;
            if (plugin == null || !plugin.IsGameReady || _modalOwner != null) return;
            _modalOwner = plugin.Main.guiMain_;
            _modalOwner.OpenMenu(true);
        }

        private static void CloseModal()
        {
            var owner = _modalOwner;
            _modalOwner = null;
            if (owner != null) owner.CloseMenu();
        }

        private static GameObject CreatePanel(Transform parent, Color col, bool border)
        {
            return (GameObject)_mCreatePanel.Invoke(null, new object[] { parent, col, border });
        }

        private static GameObject CreateText(Transform parent, string text, int fontSize, FontStyle style, Color col, TextAnchor anchor)
        {
            var go = (GameObject)_mCreateText.Invoke(null, new object[] { parent, text, fontSize, style, col, anchor });
            if (go != null)
            {
                var t = go.GetComponent<Text>();
                if (t != null) t.supportRichText = true;
            }
            return go;
        }

        private static Button CreateButton(Transform parent, string text, Color bg, Color fg, UnityAction onClick, float width, float height, int fontSize)
        {
            var button = (Button)_mCreateButton.Invoke(null, new object[] { parent, text, bg, fg, onClick, width, height, fontSize });
            var label = button != null ? button.GetComponentInChildren<Text>(true) : null;
            if (label != null)
            {
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = Mathf.Clamp(fontSize - 2, 9, 10);
                label.resizeTextMaxSize = fontSize;
            }
            return button;
        }

        private static InputField CreateInputField(Transform parent, string value, string placeholder, float width, float height)
        {
            if (_mCreateInputField == null) return null;
            return (InputField)_mCreateInputField.Invoke(null, new object[] { parent, value, placeholder, width, height });
        }

        private static GameObject CreateBanner(Transform parent, string text, Color bg, Color fg)
        {
            if (_mCreateBanner == null) return null;
            return (GameObject)_mCreateBanner.Invoke(null, new object[] { parent, text, bg, fg });
        }

        private static void CreateProgressBar(Transform parent, float pct, Color fillCol, float height)
        {
            if (_mCreateProgressBar == null) return;
            _mCreateProgressBar.Invoke(null, new object[] { parent, pct, fillCol, height });
        }

        private static void CreateMiniBarChart(Transform parent, int[] values, Color barCol, Color bgCol, float height)
        {
            if (_mCreateMiniBarChart == null) return;
            _mCreateMiniBarChart.Invoke(null, new object[] { parent, values, barCol, bgCol, height });
        }

        private static GameObject MakeRow(Transform parent, float spacing)
        {
            var go = UiPool.Get("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            UiPool.Place(go, parent);
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            return go;
        }

        private static GameObject MakeCard(Transform parent, Color bg, bool border, int padX, int padY, float spacing)
        {
            var card = CreatePanel(parent, bg, border);
            var vlg = UiPool.Add<VerticalLayoutGroup>(card);
            if (UiPool.NeedsLayout(vlg.gameObject)) vlg.padding = new RectOffset(padX, padX, padY, padY);
            vlg.spacing = spacing;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return card;
        }

        private static void SetFixedWidth(GameObject go, float w)
        {
            if (go == null) return;
            var le = go.GetComponent<LayoutElement>() ?? UiPool.Add<LayoutElement>(go);
            le.minWidth = w;
            le.preferredWidth = w;
            le.flexibleWidth = 0f;
        }

        private static void SetFlexWidth(GameObject go, float flex)
        {
            if (go == null) return;
            var le = go.GetComponent<LayoutElement>() ?? UiPool.Add<LayoutElement>(go);
            le.flexibleWidth = flex;
        }

        // ==================== LIFECYCLE ====================

        public static bool TryOpen()
        {
            EnsureThemeResolved();
            if (!_themeAvailable) return false;
            var plugin = HardwareSuitePlugin.Instance;
            if (plugin == null || !plugin.IsGameReady || !CallEnsureReady()) return false;

            EnsureDraftsInitialized();
            EnsureShell();
            if (_root == null) return false;

            bool wasActive = _root.activeSelf;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            if (!wasActive) OpenModal();

            NativeHardwareInjector.SyncAll();
            Rebuild(true);
            _nextAutoRefresh = Time.unscaledTime + 1.0f;
            return true;
        }

        public static void Close()
        {
            if (_root != null && _root.activeSelf) _root.SetActive(false);
            if (_modalOwner != null) CloseModal();
            _renamingProductId = "";
        }

        internal static void ResetUi()
        {
            Close();
            if (_overlay != null)
            {
                _overlay.SetActive(false);
                UnityEngine.Object.Destroy(_overlay);
            }
            _overlay = null;
            _lastWidth = _lastHeight = 0;
            _root = null;
            _hasUiKey = false;
            _bodyParent = null;
            _scrollRect = null;
            _statusBannerText = null;
            _researchBannerText = null;
            _noticeRow = null;
            _noticeText = null;
            _tabBtns = null;
            _tabIndex = 1;
            _renameBuffer = "";
            _draftsInitialized = false;
            _draftMarket.Clear();
            _draftArch.Clear();
            _draftTier.Clear();
            _draftName.Clear();
        }

        public static void Tick()
        {
            if (!IsOpen) return;
            RefreshUiScale();

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                HardwareSuitePlugin.MarkEscape();
                PlayClick();
                Close();
                return;
            }

            if (Time.unscaledTime < _nextAutoRefresh) return;
            _nextAutoRefresh = Time.unscaledTime + 1.0f;

            // Do not interrupt user while typing in an InputField
            if (AnyInputFocused()) return;

            var plugin = HardwareSuitePlugin.Instance;
            if (plugin == null || !plugin.IsGameReady)
            {
                Close();
                return;
            }
            Rebuild(false);
        }

        private static bool AnyInputFocused()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            var selected = events == null ? null : events.currentSelectedGameObject;
            var input = selected == null ? null : selected.GetComponent<InputField>();
            return input != null && input.isFocused;
        }


        private static float _lastScale;
        private static int _lastWidth, _lastHeight;

        private static void RefreshUiScale()
        {
            if (_overlay == null) return;
            float scale = HardwareUiScale.Read();
            if (_lastWidth == Screen.width && _lastHeight == Screen.height && Mathf.Approximately(_lastScale, scale)) return;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _lastScale = scale;
            float aspect = Mathf.Sqrt(Mathf.Max(0.001f, (Screen.height > 0 ? Screen.width / (float)Screen.height : 16f / 9f) * 9f / 16f));
            float fit = Mathf.Min(1920f * aspect / 1160f, 1080f / (800f * aspect));
            float effective = Mathf.Min(Mathf.Clamp(scale, 0.90f, 1.40f), fit);
            _overlay.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920f / effective, 1080f / effective);
        }

        private static void EnsureShell()
        {
            if (_root != null) return;
            _hasUiKey = false;

            object[] args = new object[]
            {
                "NativeHardwareSuiteWindow",
                HardwareText.Get("硬件工程部 · 核心配件研发与制造中心"),
                1040f,
                740f,
                new UnityAction(Close),
                null
            };
            _overlay = new GameObject("HardwareSuiteOverlay", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = _overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1860;
            var scaler = _overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            RefreshUiScale();
            var previousParent = _themeCanvas.GetValue(null);
            try
            {
                _themeCanvas.SetValue(null, _overlay.transform);
                _root = (GameObject)_mCreateWindowShell.Invoke(null, args);
            }
            finally
            {
                _themeCanvas.SetValue(null, previousParent);
            }
            var contentRoot = args[5] as RectTransform;
            if (_root == null || contentRoot == null)
            {
                ResetUi();
                return;
            }

            _root.SetActive(false);
            var rootVlg = UiPool.Add<VerticalLayoutGroup>(contentRoot.gameObject);
            rootVlg.spacing = 8f;
            rootVlg.childControlWidth = true;
            rootVlg.childControlHeight = true;
            rootVlg.childForceExpandWidth = true;
            rootVlg.childForceExpandHeight = false;

            // Tab bar
            var tabRow = MakeRow(contentRoot, 6f);
            var tabLe = UiPool.Add<LayoutElement>(tabRow);
            tabLe.minHeight = 34f;
            tabLe.preferredHeight = 34f;
            tabLe.flexibleHeight = 0f;

            _tabBtns = new Button[TabLabels.Length];
            for (int i = 0; i < TabLabels.Length; i++)
            {
                int idx = i;
                var btn = CreateButton(tabRow.transform, HardwareText.Get(TabLabels[i]), CBtnNormal, CTextDark, () =>
                {
                    _tabIndex = idx;
                    _renamingProductId = "";
                    Rebuild(true);
                }, -1f, 34f, 13);
                _tabBtns[i] = btn;
            }

            // Status banner
            var statusBanner = CreateBanner(contentRoot, HardwareText.Get("正在读取硬件工程部状态..."), CInfoBg, CInfoText);
            if (statusBanner != null)
            {
                _statusBannerText = statusBanner.GetComponentInChildren<Text>();
                if (_statusBannerText != null) _statusBannerText.supportRichText = true;
            }

            var researchBanner = CreateBanner(contentRoot, "", CInfoBg, CInfoText);
            if (researchBanner != null) _researchBannerText = researchBanner.GetComponentInChildren<Text>();

            // Notice bar (hidden when empty)
            _noticeRow = MakeRow(contentRoot, 8f);
            var noticePanel = CreatePanel(_noticeRow.transform, CWarnBg, true);
            SetFlexWidth(noticePanel, 1f);
            var npHlg = UiPool.Add<HorizontalLayoutGroup>(noticePanel);
            if (UiPool.NeedsLayout(npHlg.gameObject)) npHlg.padding = new RectOffset(10, 10, 5, 5);
            npHlg.spacing = 8f;
            npHlg.childControlWidth = true;
            npHlg.childControlHeight = true;
            npHlg.childForceExpandWidth = false;

            var ntGo = CreateText(noticePanel.transform, "", 12, FontStyle.Bold, CWarnText, TextAnchor.MiddleLeft);
            SetFlexWidth(ntGo, 1f);
            _noticeText = ntGo.GetComponent<Text>();

            CreateButton(noticePanel.transform, HardwareText.Get("关闭提示"), CBtnNormal, CTextDark, () =>
            {
                if (HardwareSuitePlugin.Instance != null) HardwareSuitePlugin.Instance.StatusMessage = "";
                if (_noticeRow != null) _noticeRow.SetActive(false);
            }, 72f, 22f, 11);
            _noticeRow.SetActive(false);

            // Scroll view body
            object[] svArgs = new object[] { contentRoot, null };
            _bodyParent = (RectTransform)_mCreateScrollView.Invoke(null, svArgs);
            _scrollRect = svArgs[1] as ScrollRect;
            if (_scrollRect != null)
            {
                var svLe = _scrollRect.gameObject.GetComponent<LayoutElement>() ?? UiPool.Add<LayoutElement>(_scrollRect.gameObject);
                svLe.flexibleHeight = 1f;
                svLe.minHeight = 200f;
            }
        }

        public static void Rebuild(bool resetScroll)
        {
            if (_root == null || _bodyParent == null) return;
            var plugin = HardwareSuitePlugin.Instance;
            if (plugin == null || !plugin.IsGameReady || plugin.State == null) return;
            var key = HardwareUiKey.Start(plugin.Main, _tabIndex);
            key.Add(HardwareSuiteUiKeys.Get(plugin.Main, plugin.State, _tabIndex, plugin.StatusMessage, _renamingProductId));
            foreach (var cat in HardwareSuiteState.AllCategories)
            {
                key.Add((int)_draftMarket[cat]); key.Add((int)_draftArch[cat]); key.Add(_draftTier[cat]);
            }
            var cashMain=plugin.Main;
            if (_hasUiKey && _lastUiKey == key.Value)
            {
                if(cashMain && cashMain.money!=_shownCash)
                {
                    _shownCash=cashMain.money;
                    UpdateTabsAndBanners(plugin);
                }
                return;
            }
            _shownCash=cashMain?cashMain.money:0L;
            var structure = HardwareSuiteUiKeys.Structure(plugin.Main, plugin.State, _tabIndex, _renamingProductId);
            for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
            {
                var cat = HardwareSuiteState.AllCategories[i];
                unchecked { structure = (structure ^ (uint)_draftMarket[cat]) * 1099511628211UL; structure = (structure ^ (uint)_draftArch[cat]) * 1099511628211UL; structure = (structure ^ (uint)_draftTier[cat]) * 1099511628211UL; }
            }
            bool sameStructure = _hasUiKey && _lastStructure == structure;
            _lastStructure = structure;
            _lastUiKey = key.Value; _hasUiKey = true;


            UpdateTabsAndBanners(plugin);
            UpdateResearchBanner(plugin);

            using (UiPool.Begin(_bodyParent, _tabIndex, sameStructure))
            {
                if (_tabIndex == 0)
                {
                    BuildOverviewTab(plugin.Main, plugin.State);
                }
                else if (_tabIndex >= 1 && _tabIndex <= 5)
                {
                    BuildCategoryTab(plugin, plugin.Main, plugin.State, HardwareSuiteState.AllCategories[_tabIndex - 1]);
                }
                else
                {
                    BuildLaptopLinkTab(plugin, plugin.Main, plugin.State);
                }


                if (_scrollRect != null && resetScroll) _scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private static void UpdateTabsAndBanners(HardwareSuitePlugin plugin)
        {
            if (_tabBtns != null)
            {
                for (int i = 0; i < _tabBtns.Length; i++)
                {
                    if (_tabBtns[i] == null) continue;
                    bool active = (i == _tabIndex);
                    var img = _tabBtns[i].GetComponent<Image>();
                    if (img != null) img.color = active ? CBtnActive : CBtnNormal;
                    var txt = _tabBtns[i].GetComponentInChildren<Text>();
                    if (txt != null)
                    {
                        txt.text = HardwareText.Get(TabLabels[i]);
                        txt.color = active ? Color.white : CTextDark;
                        txt.fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
                    }
                }
            }

            if (_statusBannerText != null && plugin.Main != null)
            {
                var main = plugin.Main;
                int freeRooms = CountFreeHardwareRooms(main, plugin.State);
                float ecoPct = HardwareBusiness.TotalPcGameEcosystemBonus(plugin.State) * 100f;
                UiPool.Label(_statusBannerText,string.Format(
                    HardwareText.Get("<b>{0}年 {1}月 第{2}周</b>   ·   公司资金 <b>{3}</b>   ·   空闲硬件工程部 <b>{4}</b> 间   ·   PC/笔记本游戏生态需求加成 <b>+{5:0.0}%</b>"),
                    main.year, main.month, main.week, main.GetMoney(main.money, true), freeRooms, ecoPct));
            }

            if (_noticeRow != null && _noticeText != null)
            {
                bool hasMsg = !string.IsNullOrEmpty(plugin.StatusMessage);
                _noticeRow.SetActive(hasMsg);
                if (hasMsg) _noticeText.text = "▶ " + plugin.StatusMessage;
            }
        }

        private static void UpdateResearchBanner(HardwareSuitePlugin plugin)
        {
            if (!_researchBannerText || !plugin.Main) return;
            var main = plugin.Main;
            string reason;
            int roomId = HardwareBusiness.FindAvailableHardwareRoom(main, plugin.State, out reason);
            if (roomId < 0 && main.arrayRoomScripts != null)
            {
                foreach (var room in main.arrayRoomScripts)
                {
                    if (!room || room.typ != 8) continue;
                    if (roomId < 0) roomId = room.myID;
                    if (!HardwareBusiness.IsRoomUsedBySuite(plugin.State, room.myID)) continue;
                    roomId = room.myID;
                    break;
                }
            }
            int technicians;
            float work = HardwareBusiness.GetRoomResearchWork(main, HardwareBusiness.FindRoomById(main, roomId), out technicians, out reason);
            if (work <= 0f)
            {
                UiPool.Label(_researchBannerText, reason);
                return;
            }
            var reference = HardwareBusiness.CreateDesign(PartCategory.Cpu, PartMarket.Enterprise, ArchStyle.HighPerf, main.year, 4, "");
            float points = HardwareBusiness.ResearchDevPoints(reference);
            int weeks = HardwareBusiness.EstimateResearchWeeks(points, work);
            int benchmark = HardwareBusiness.EstimateResearchWeeks(points, HardwareBusiness.FourExpertResearchWork);
            UiPool.Label(_researchBannerText, string.Format(
                HardwareText.Get("硬件工程部 #{0} · 在岗 {1} 人 · 研发算力 {2:0.0} 点/周 · 旗舰 CPU 预计 {3} 周（4 名满技能技师：{4} 周）"),
                roomId, technicians, work, weeks, benchmark));
        }

        private static int CountFreeHardwareRooms(mainScript main, HardwareSuiteState state)
        {
            int count = 0;
            if (main == null || main.arrayRoomScripts == null) return 0;
            for (int i = 0; i < main.arrayRoomScripts.Length; i++)
            {
                var r = main.arrayRoomScripts[i];
                if (r == null || r.typ != 8) continue;
                if (HardwareBusiness.IsRoomUsedBySuite(state, r.myID) || HardwareBusiness.IsRoomReservedExternally(main, r.myID)) continue;
                string reason;
                if (HardwareBusiness.ComputeRoomWork(main, r, out reason) > 0f) count++;
            }
            return count;
        }

        // ==================== TAB 0: OVERVIEW ====================

        private static void BuildOverviewTab(mainScript main, HardwareSuiteState state)
        {
            long sumRev = 0, sumCost = 0, sumUnits = 0, sumLastRev = 0;
            for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
            {
                var st = state.GetCategory(HardwareSuiteState.AllCategories[i]);
                sumRev += st.totalRevenue;
                sumCost += st.totalCost;
                sumUnits += st.lifetimeSales;
                sumLastRev += st.lastWeekRevenue;
            }
            long totalProfit = sumRev - sumCost;
            float ecoPct = HardwareBusiness.TotalPcGameEcosystemBonus(state) * 100f;

            // KPI Row
            var kpiRow = MakeRow(_bodyParent, 8f);
            AddKpiCard(kpiRow.transform, HardwareText.Get("累计出货 / 装机"), sumUnits.ToString("N0") + HardwareText.Get(" 件"), CInfoText);
            AddKpiCard(kpiRow.transform, HardwareText.Get("上周五大品类营收"), main.GetMoney(sumLastRev, true), CGoodText);
            AddKpiCard(kpiRow.transform, HardwareText.Get("累计净收益"), main.GetMoney(totalProfit, true), totalProfit >= 0 ? CGoodText : CBtnDanger);
            AddKpiCard(kpiRow.transform, HardwareText.Get("PC 游戏生态加成"), "+" + ecoPct.ToString("0.0") + "%", CInfoText);

            // Table Card
            var tableCard = MakeCard(_bodyParent, CCardBg, true, 12, 10, 6f);
            CreateText(tableCard.transform, HardwareText.Get("<b>五大自研核心配件经营总览</b>"), 15, FontStyle.Bold, CTextDark, TextAnchor.MiddleLeft);

            var hdr = MakeRow(tableCard.transform, 8f);
            AddFixedCell(hdr.transform, HardwareText.Get("<b>品类</b>"), 120f, CTextMuted);
            AddFixedCell(hdr.transform, HardwareText.Get("<b>产线等级</b>"), 82f, CTextMuted);
            AddFixedCell(hdr.transform, HardwareText.Get("<b>产品数</b>"), 72f, CTextMuted);
            AddFixedCell(hdr.transform, HardwareText.Get("<b>品牌声望</b>"), 76f, CTextMuted);
            AddFixedCell(hdr.transform, HardwareText.Get("<b>累计装机</b>"), 112f, CTextMuted);
            AddFixedCell(hdr.transform, HardwareText.Get("<b>总营收</b>"), 136f, CTextMuted);
            AddFixedCell(hdr.transform, HardwareText.Get("<b>总投入</b>"), 136f, CTextMuted);
            AddFlexCell(hdr.transform, HardwareText.Get("<b>净收益</b>"), CTextMuted);

            for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
            {
                int tabTarget = i + 1;
                var cat = HardwareSuiteState.AllCategories[i];
                var st = state.GetCategory(cat);
                long profit = st.totalRevenue - st.totalCost;

                var rowBg = CreatePanel(tableCard.transform, i % 2 == 0 ? CSubtleBg : CCardBg, false);
                var hlg = UiPool.Add<HorizontalLayoutGroup>(rowBg);
                if (UiPool.NeedsLayout(hlg.gameObject)) hlg.padding = new RectOffset(6, 6, 4, 4);
                hlg.spacing = 8f;
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;

                CreateButton(rowBg.transform, HardwareCatalog.CategoryName(cat), CBtnNormal, CTextDark, () =>
                {
                    _tabIndex = tabTarget;
                    Rebuild(true);
                }, 116f, 26f, 12);

                AddFixedCell(rowBg.transform, "Lv." + st.capacityLevel + " / " + HardwareBusiness.MaxCapacityLevel, 82f, CTextDark);
                AddFixedCell(rowBg.transform, st.products.Count + " / " + HardwareBusiness.MaxProductsPerCategory, 72f, CTextDark);
                AddFixedCell(rowBg.transform, (st.brandReputation * 100f).ToString("0") + "%", 76f, CInfoText);
                AddFixedCell(rowBg.transform, st.lifetimeSales.ToString("N0"), 112f, CTextDark);
                AddFixedCell(rowBg.transform, main.GetMoney(st.totalRevenue, true), 136f, CTextDark);
                AddFixedCell(rowBg.transform, main.GetMoney(st.totalCost, true), 136f, CTextMuted);
                AddFlexCell(rowBg.transform, "<b>" + main.GetMoney(profit, true) + "</b>", profit >= 0 ? CGoodText : CBtnDanger);
            }

            // Guide Card
            var guideCard = MakeCard(_bodyParent, CCardBg, true, 12, 10, 5f);
            CreateText(guideCard.transform, HardwareText.Get("<b>生态联动与无缝融合说明</b>"), 14, FontStyle.Bold, CInfoText, TextAnchor.MiddleLeft);
            CreateText(guideCard.transform,
                HardwareText.Get("1. <b>还原硬件工程部研发体验</b>：每个在研项目占用 1 间硬件工程部，由在岗技术人员推进研发；可多建工程部同时研发 CPU / 内存 / 硬盘 / 屏幕 / 电池。\n") +
                HardwareText.Get("2. <b>笔记本设计界面直接选配</b>：在「开发笔记本电脑」设计页里即可直接选用已完工的消费级自研配件（实时预览性能/功耗/续航/成本），立项自动绑定，无需再去单独窗口装配。\n") +
                HardwareText.Get("3. <b>无缝融入原版主机 / 掌机硬件池</b>：已完工的自研 CPU / 显卡(自动同步) / 内存 / 硬盘 / 掌机屏幕会以<b>原版分类图标与你的自定义名称</b>出现在原版主机研发选件列表中，与原版年份解锁硬件<b>同屏共存对比</b>（绝不屏蔽原版硬件！），且自研配件自带更低研发集成费用与更高性能上限。\n") +
                HardwareText.Get("4. <b>命名与存档</b>：点「改名」会同步主机配件列表中的型号名称，硬件业务状态随当前游戏存档一起保存。"),
                12, FontStyle.Normal, CTextDark, TextAnchor.UpperLeft);
        }

        private static void AddKpiCard(Transform parent, string label, string value, Color valCol)
        {
            var card = MakeCard(parent, CCardBg, true, 12, 8, 3f);
            SetFlexWidth(card, 1f);
            CreateText(card.transform, label, 12, FontStyle.Normal, CTextMuted, TextAnchor.MiddleLeft);
            CreateText(card.transform, "<b>" + value + "</b>", 16, FontStyle.Bold, valCol, TextAnchor.MiddleLeft);
        }

        private static void AddFixedCell(Transform parent, string text, float w, Color col)
        {
            var go = CreateText(parent, text, 12, FontStyle.Normal, col, TextAnchor.MiddleLeft);
            SetFixedWidth(go, w);
        }

        private static void AddFlexCell(Transform parent, string text, Color col)
        {
            var go = CreateText(parent, text, 12, FontStyle.Normal, col, TextAnchor.MiddleLeft);
            SetFlexWidth(go, 1f);
        }

        // ==================== TABS 1..5: CATEGORY R&D + PRODUCTION ====================

        private static void BuildCategoryTab(HardwareSuitePlugin plugin, mainScript main, HardwareSuiteState state, PartCategory cat)
        {
            var catSt = state.GetCategory(cat);
            int year = main.year;
            var eraRef = HardwareCatalog.BestReferenceForYear(cat, year);

            // --- Card 1: Capacity & Line Status ---
            int capPerWeek = HardwareBusiness.CapacityPerWeek(catSt.capacityLevel, year);
            int remainCap = Math.Max(0, capPerWeek - catSt.producedThisWeek);
            float usedRatio = capPerWeek > 0 ? Mathf.Clamp01((float)catSt.producedThisWeek / (float)capPerWeek) : 0f;

            var capCard = MakeCard(_bodyParent, CCardBg, true, 12, 10, 6f);
            var capRow = MakeRow(capCard.transform, 10f);
            var capTitle = CreateText(capRow.transform, string.Format(
                HardwareText.Get("<b>{0} 产线 Lv.{1}/{2}</b>   ·   本周剩余产能 <b>{3:N0} / {4:N0}</b>   ·   品牌声望 <b>{5:0}%</b>   ·   上周营收 <b>{6}</b>"),
                HardwareCatalog.CategoryName(cat), catSt.capacityLevel, HardwareBusiness.MaxCapacityLevel,
                remainCap, capPerWeek, catSt.brandReputation * 100f, main.GetMoney(catSt.lastWeekRevenue, true)),
                13, FontStyle.Normal, CTextDark, TextAnchor.MiddleLeft);
            SetFlexWidth(capTitle, 1f);

            if (catSt.capacityLevel < HardwareBusiness.MaxCapacityLevel)
            {
                long upCost = HardwareBusiness.CapacityUpgradeCost(catSt.capacityLevel, year);
                CreateButton(capRow.transform, HardwareText.Get("升级产线 (") + main.GetMoney(upCost, true) + ")", CBtnActive, Color.white, () =>
                {
                    string msg;
                    HardwareBusiness.UpgradeCapacity(main, state, cat, out msg);
                    plugin.StatusMessage = msg;
                    Rebuild(false);
                }, 188f, 28f, 12);
            }
            else
            {
                var maxLbl = CreateText(capRow.transform, HardwareText.Get("<b>产线已满级</b>"), 12, FontStyle.Bold, CGoodText, TextAnchor.MiddleRight);
                SetFixedWidth(maxLbl, 88f);
            }
            CreateProgressBar(capCard.transform, 1f - usedRatio, CBtnActive, 8f);

            // --- Card 2: New Hardware R&D Designer ---
            var designCard = MakeCard(_bodyParent, CCardBg, true, 12, 10, 8f);
            CreateText(designCard.transform,
                string.Format(HardwareText.Get("<b>立项研发新 {0}</b>   <color=#5A6577>（当代基准：{1} · {2}）</color>"),
                    HardwareCatalog.CategoryName(cat), HardwareText.Get(eraRef.Name), HardwareText.Get(eraRef.SpecLabel)),
                14, FontStyle.Bold, CInfoText, TextAnchor.MiddleLeft);

            PartMarket curMarket = _draftMarket[cat];
            ArchStyle curArch = _draftArch[cat];
            int curTier = _draftTier[cat];
            string curName = _draftName[cat];

            // Row 1: Market + Tier
            var row1 = MakeRow(designCard.transform, 6f);
            AddFixedCell(row1.transform, HardwareText.Get("<b>目标市场</b>"), 68f, CTextDark);
            CreateButton(row1.transform, HardwareCatalog.MarketName(cat, PartMarket.Consumer),
                curMarket == PartMarket.Consumer ? CBtnActive : CBtnNormal,
                curMarket == PartMarket.Consumer ? Color.white : CTextDark,
                () => { _draftMarket[cat] = PartMarket.Consumer; Rebuild(false); }, 138f, 28f, 12);
            CreateButton(row1.transform, HardwareCatalog.MarketName(cat, PartMarket.Enterprise),
                curMarket == PartMarket.Enterprise ? CBtnActive : CBtnNormal,
                curMarket == PartMarket.Enterprise ? Color.white : CTextDark,
                () => { _draftMarket[cat] = PartMarket.Enterprise; Rebuild(false); }, 138f, 28f, 12);

            var spacer = UiPool.Get("Sp", typeof(RectTransform), typeof(LayoutElement));
            UiPool.Place(spacer, row1.transform);
            spacer.GetComponent<LayoutElement>().preferredWidth = 14f;

            AddFixedCell(row1.transform, HardwareText.Get("<b>规格档位</b>"), 68f, CTextDark);
            for (int t = 1; t <= 4; t++)
            {
                int tierVal = t;
                bool sel = (curTier == t);
                CreateButton(row1.transform, HardwareCatalog.TierName(t),
                    sel ? CBtnActive : CBtnNormal,
                    sel ? Color.white : CTextDark,
                    () => { _draftTier[cat] = tierVal; Rebuild(false); }, 94f, 28f, 12);
            }

            // Row 2: Architecture Route
            var row2 = MakeRow(designCard.transform, 6f);
            AddFixedCell(row2.transform, HardwareText.Get("<b>架构路线</b>"), 94f, CTextDark);
            for (int a = 0; a <= 2; a++)
            {
                var styleVal = (ArchStyle)a;
                bool sel = (curArch == styleVal);
                CreateButton(row2.transform, HardwareCatalog.ArchName(cat, styleVal),
                    sel ? CBtnActive : CBtnNormal,
                    sel ? Color.white : CTextDark,
                    () => { _draftArch[cat] = styleVal; Rebuild(false); }, 178f, 28f, 12);
            }

            var preview = HardwareBusiness.CreateDesign(cat, curMarket, curArch, year, curTier, curName);
            long resCost = HardwareBusiness.ResearchCost(preview);
            float resPts = HardwareBusiness.ResearchDevPoints(preview);
            string roomReason;
            int roomId = HardwareBusiness.FindAvailableHardwareRoom(main, state, out roomReason);
            float work = HardwareBusiness.ComputeRoomWork(main, HardwareBusiness.FindRoomById(main, roomId), out roomReason);
            int estWeeks = HardwareBusiness.EstimateResearchWeeks(resPts, work);

            // Row 3: Custom Name InputField (never calls Rebuild on value changed!)
            var row3 = MakeRow(designCard.transform, 8f);
            AddFixedCell(row3.transform, HardwareText.Get("<b>自定义名称</b>"), 78f, CTextDark);
            var nameInput = CreateInputField(row3.transform, curName, HardwareText.Get("留空自动命名：").TrimEnd() + " " + preview.name, 280f, 30f);
            if (nameInput != null)
            {
                nameInput.characterLimit = 36;
                nameInput.onValueChanged.AddListener(v => { _draftName[cat] = v ?? ""; });
            }
            string hint = curMarket == PartMarket.Enterprise
                ? HardwareText.Get("提示：企业级利润更高且可注入原版主机池；消费级还可直接装入自研笔记本。")
                : (NativeHardwareInjector.CategorySupportsVanillaConsole(cat)
                    ? HardwareText.Get("完工后将同时自动进入「笔记本直选」与「原版主机/掌机选件池」！")
                    : HardwareText.Get("完工后可在「开发笔记本电脑」设计界面中直接选用，大幅拉长续航！"));
            AddFlexCell(row3.transform, hint, CTextMuted);

            // Row 4: Preview Metrics Inset + Green Launch Button
            var previewBox = MakeCard(designCard.transform, CSubtleBg, false, 10, 8, 6f);
            var pRow = MakeRow(previewBox.transform, 10f);
            var metricsGo = CreateText(pRow.transform, string.Format(
                HardwareText.Get("<b>预估性能：</b>{0:0.0}（当代基准 {1:0.0}）  ·  <b>功耗：</b>{2}W  ·  <b>能效：</b>{3:0.00}\n") +
                HardwareText.Get("<b>单件成本：</b>{4}  ·  <b>建议售价：</b>{5}  ·  <b>预计研发周期：</b>约 {6} 周"),
                preview.performance, eraRef.Perf, preview.powerWatts, preview.efficiency,
                main.GetMoney(preview.unitCost, true), main.GetMoney(preview.price, true), estWeeks > 0 ? estWeeks.ToString() : "—"),
                12, FontStyle.Normal, CTextDark, TextAnchor.MiddleLeft);
            SetFlexWidth(metricsGo, 1f);

            CreateButton(pRow.transform, HardwareText.Get("启动研发 · 支付 ").TrimEnd() + " " + main.GetMoney(resCost, true), CBtnGreen, Color.white, () =>
            {
                var finalDesign = HardwareBusiness.CreateDesign(cat, _draftMarket[cat], _draftArch[cat], main.year, _draftTier[cat], nameInput ? nameInput.text : _draftName[cat]);
                string msg;
                if (HardwareBusiness.StartResearch(main, state, finalDesign, out msg))
                {
                    _draftName[cat] = "";
                }
                plugin.StatusMessage = msg;
                Rebuild(false);
            }, 220f, 38f, 13);

            // --- Card 3: Product List ---
            var listCard = MakeCard(_bodyParent, CCardBg, true, 12, 10, 8f);
            CreateText(listCard.transform,
                string.Format(HardwareText.Get("<b>已立项 / 在售 {0} 列表（{1} / {2}）</b>"),
                    HardwareCatalog.CategoryShort(cat), catSt.products.Count, HardwareBusiness.MaxProductsPerCategory),
                14, FontStyle.Bold, CTextDark, TextAnchor.MiddleLeft);

            if (catSt.products.Count == 0)
            {
                CreateText(listCard.transform, HardwareText.Get("暂无该品类自研产品，请在上方配置参数并点击「启动研发」。"), 12, FontStyle.Normal, CTextMuted, TextAnchor.MiddleLeft);
            }
            else
            {
                for (int i = 0; i < catSt.products.Count; i++)
                {
                    var p = catSt.products[i];
                    if (p == null || p.design == null) continue;
                    BuildProductCard(listCard.transform, plugin, main, state, catSt, p, remainCap);
                }
            }
        }

        private static void BuildProductCard(Transform parent, HardwareSuitePlugin plugin, mainScript main, HardwareSuiteState state, CategoryState catSt, HardwareProduct p, int remainCap)
        {
            var card = MakeCard(parent, CSubtleBg, true, 10, 8, 6f);
            float effPerf = HardwareBusiness.EffectivePerformance(p);
            int effPow = HardwareBusiness.EffectivePowerWatts(p);

            // Header row (Name / Rename + Status + Native Console Badge)
            var headRow = MakeRow(card.transform, 8f);
            if (_renamingProductId == p.id)
            {
                AddFixedCell(headRow.transform, HardwareText.Get("<b>新名称</b>"), 50f, CTextDark);
                var inp = CreateInputField(headRow.transform, _renameBuffer, HardwareText.Get("输入自定义配件名..."), 240f, 28f);
                if (inp != null)
                {
                    inp.characterLimit = 36;
                    inp.onValueChanged.AddListener(v => { _renameBuffer = v ?? ""; });
                }
                CreateButton(headRow.transform, HardwareText.Get("保存改名"), CBtnGreen, Color.white, () =>
                {
                    string trimmed = (inp ? inp.text : _renameBuffer ?? "").Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        p.design.name = trimmed;
                        NativeHardwareInjector.SyncAll();
                        plugin.StatusMessage = HardwareText.Get("已重命名为「") + trimmed + HardwareText.Get("」，原版主机/笔记本选件名已即时同步。");
                    }
                    _renamingProductId = "";
                    Rebuild(false);
                }, 80f, 26f, 12);
                CreateButton(headRow.transform, HardwareText.Get("取消"), CBtnNormal, CTextDark, () =>
                {
                    _renamingProductId = "";
                    Rebuild(false);
                }, 56f, 26f, 12);
            }
            else
            {
                string statusText;
                if (p.researchWeeksLeft > 0)
                {
                    float pct = p.devPointsTotal > 0f ? Mathf.Clamp01(p.devPointsDone / p.devPointsTotal) * 100f : 0f;
                    string reason;
                    float work = HardwareBusiness.ComputeRoomWork(main, HardwareBusiness.FindRoomById(main, p.roomId), out reason);
                    int weeks = HardwareBusiness.EstimateResearchWeeks(p.devPointsTotal - p.devPointsDone, work);
                    statusText = string.Format(HardwareText.Get("<color=#B45309>[研发中 {0:0}% · 约剩 {1} 周{2}]</color>"),
                        pct, weeks > 0 ? weeks.ToString() : "—", string.IsNullOrEmpty(reason) ? "" : (" · " + reason));
                }
                else if (p.discontinued)
                {
                    statusText = HardwareText.Get("<color=#6B7280>[已停产]</color>");
                }
                else
                {
                    string extra = "";
                    if (p.refreshWeeksLeft > 0) extra += HardwareText.Get(" · 改款剩") + p.refreshWeeksLeft + HardwareText.Get("周");
                    else if (p.refreshed) extra += HardwareText.Get(" · Super改款");
                    if (p.firmwareOptimized) extra += HardwareText.Get(" · 固件已优");
                    statusText = HardwareText.Get("<color=#0F6E3C>[在售") + extra + "]</color>";
                }

                string consoleBadge = "";
                if (p.researchWeeksLeft == 0 && NativeHardwareInjector.CategorySupportsVanillaConsole(p.design.category))
                {
                    var inj = NativeHardwareInjector.GetInjectInfo(p.id);
                    consoleBadge = inj != null
                        ? string.Format(HardwareText.Get("  <color=#1A56DB>[原版主机池 · Tech {0} / 性能 {1}]</color>"), inj.TechLevel, inj.Performance)
                        : HardwareText.Get("  <color=#1A56DB>[原版主机池可用]</color>");
                }

                var titleGo = CreateText(headRow.transform,
                    string.Format("<b>{0}</b>  ({1} · {2} · {3})  {4}{5}",
                        p.design.name, p.design.year, HardwareCatalog.MarketName(p.design.category, p.design.market),
                        HardwareCatalog.TierName(p.design.tier), statusText, consoleBadge),
                    13, FontStyle.Normal, CTextDark, TextAnchor.MiddleLeft);
                SetFlexWidth(titleGo, 1f);

                CreateButton(headRow.transform, HardwareText.Get("改名"), CBtnNormal, CTextDark, () =>
                {
                    _renamingProductId = p.id;
                    _renameBuffer = p.design.name ?? "";
                    Rebuild(false);
                }, 76f, 24f, 12);
            }

            // Metrics row
            CreateText(card.transform, string.Format(
                HardwareText.Get("有效性能 <b>{0:0.0}</b>  ·  功耗 <b>{1}W</b>  ·  成本 <b>{2}</b>  ·  售价 <b>{3}</b>  ·  库存 <b>{4:N0}</b>  ·  上周销量 <b>{5:N0}</b>  ·  累计出货 <b>{6:N0}</b>  ·  累计营收 <b>{7}</b>"),
                effPerf, effPow, main.GetMoney(p.design.unitCost, true), main.GetMoney(p.design.price, true),
                p.stock, p.lastWeekSales, p.unitsSold, main.GetMoney(p.revenue, true)),
                12, FontStyle.Normal, CTextDark, TextAnchor.MiddleLeft);

            if (p.researchWeeksLeft > 0)
            {
                float pct = p.devPointsTotal > 0f ? Mathf.Clamp01(p.devPointsDone / p.devPointsTotal) : 0f;
                CreateProgressBar(card.transform, pct, CBtnActive, 10f);

                var actRow = MakeRow(card.transform, 8f);
                CreateButton(actRow.transform, HardwareText.Get("取消研发（退回50%经费）"), CBtnDanger, Color.white, () =>
                {
                    string msg;
                    HardwareBusiness.CancelResearch(main, state, p, out msg);
                    plugin.StatusMessage = msg;
                    Rebuild(false);
                }, 178f, 26f, 12);
            }
            else
            {
                // Mini sales trend chart if product has sales history
                if (p.unitsSold > 0 && p.weeklySalesHistory != null)
                {
                    CreateMiniBarChart(card.transform, p.weeklySalesHistory, CBtnActive, CCardBg, 28f);
                }

                var actRow = MakeRow(card.transform, 6f);
                if (!p.discontinued)
                {
                    CreateButton(actRow.transform, HardwareText.Get("+5千"), CBtnNormal, CTextDark, () =>
                    {
                        string m; HardwareBusiness.Produce(main, state, p, 5000, out m); plugin.StatusMessage = m; Rebuild(false);
                    }, 52f, 26f, 11);
                    CreateButton(actRow.transform, HardwareText.Get("+2万"), CBtnNormal, CTextDark, () =>
                    {
                        string m; HardwareBusiness.Produce(main, state, p, 20000, out m); plugin.StatusMessage = m; Rebuild(false);
                    }, 52f, 26f, 11);
                    CreateButton(actRow.transform, HardwareText.Get("+10万"), CBtnNormal, CTextDark, () =>
                    {
                        string m; HardwareBusiness.Produce(main, state, p, 100000, out m); plugin.StatusMessage = m; Rebuild(false);
                    }, 58f, 26f, 11);
                    CreateButton(actRow.transform, HardwareText.Get("拉满产能"), CBtnActive, Color.white, () =>
                    {
                        string m; HardwareBusiness.Produce(main, state, p, Math.Max(1, remainCap), out m); plugin.StatusMessage = m; Rebuild(false);
                    }, 92f, 26f, 11);

                    CreateButton(actRow.transform, p.autoProduce ? HardwareText.Get("自动补货:开") : HardwareText.Get("自动补货:关"),
                        p.autoProduce ? CBtnGreen : CBtnNormal,
                        p.autoProduce ? Color.white : CTextDark, () =>
                    {
                        p.autoProduce = !p.autoProduce;
                        Rebuild(false);
                    }, 112f, 26f, 11);

                    CreateButton(actRow.transform, HardwareText.Get("降价10%"), CBtnNormal, CTextDark, () =>
                    {
                        p.design.price = Math.Max(p.design.unitCost + 5L, (long)Math.Round(p.design.price * 0.90));
                        Rebuild(false);
                    }, 66f, 26f, 11);
                    CreateButton(actRow.transform, HardwareText.Get("涨价10%"), CBtnNormal, CTextDark, () =>
                    {
                        p.design.price = Math.Min(99999L, (long)Math.Round(p.design.price * 1.10));
                        Rebuild(false);
                    }, 66f, 26f, 11);

                    if (!p.refreshed && p.refreshWeeksLeft == 0)
                    {
                        CreateButton(actRow.transform, HardwareText.Get("Super改款(+6%)"), CBtnActive, Color.white, () =>
                        {
                            string m; HardwareBusiness.StartRefresh(main, state, p, out m); plugin.StatusMessage = m; Rebuild(false);
                        }, 124f, 26f, 11);
                    }
                    if (!p.firmwareOptimized)
                    {
                        CreateButton(actRow.transform, HardwareText.Get("固件优化(+3%)"), CBtnActive, Color.white, () =>
                        {
                            string m;
                            if (HardwareBusiness.OptimizeFirmware(main, state, p, out m))
                                NativeHardwareInjector.SyncAll();
                            plugin.StatusMessage = m;
                            Rebuild(false);
                        }, 102f, 26f, 11);
                    }
                    CreateButton(actRow.transform, HardwareText.Get("停产"), CBtnDanger, Color.white, () =>
                    {
                        p.discontinued = true;
                        p.autoProduce = false;
                        NativeHardwareInjector.HideArchivedSlot(p.nativeHardwareId);
                        plugin.StatusMessage = HardwareText.Get("已停产「") + p.design.name + "」";
                        Rebuild(false);
                    }, 104f, 26f, 11);
                }
                else
                {
                    CreateButton(actRow.transform, HardwareText.Get("恢复发售"), CBtnGreen, Color.white, () =>
                    {
                        p.discontinued = false;
                        NativeHardwareInjector.SyncAll();
                        plugin.StatusMessage = HardwareText.Get("已恢复发售「") + p.design.name + "」";
                        Rebuild(false);
                    }, 86f, 26f, 12);
                    CreateButton(actRow.transform, HardwareText.Get("归档删除"), CBtnDanger, Color.white, () =>
                    {
                        NativeHardwareInjector.HideArchivedSlot(p.nativeHardwareId);
                        catSt.products.Remove(p);
                        plugin.StatusMessage = HardwareText.Get("已归档移除「") + p.design.name + "」";
                        Rebuild(false);
                    }, 86f, 26f, 12);
                }
            }
        }

        // ==================== TAB 6: EXISTING LAPTOP LINK MANAGER ====================

        private static void BuildLaptopLinkTab(HardwareSuitePlugin plugin, mainScript main, HardwareSuiteState state)
        {
            var infoCard = MakeCard(_bodyParent, CCardBg, true, 12, 10, 5f);
            CreateText(infoCard.transform, HardwareText.Get("<b>自研笔记本 · 既有型号配件换装中心</b>"), 14, FontStyle.Bold, CInfoText, TextAnchor.MiddleLeft);
            CreateText(infoCard.transform,
                HardwareText.Get("新立项笔记本可以直接在「开发笔记本电脑」设计界面中选配自研配件；对于<b>已经立项或在售的笔记本</b>，也可在此随时更换或升级你的自研 CPU / 内存 / 硬盘 / 屏幕 / 电池，立即免除外购 BOM 成本并提升性能与续航。"),
                12, FontStyle.Normal, CTextDark, TextAnchor.MiddleLeft);

            if (!LaptopBridge.Available)
            {
                var warn = MakeCard(_bodyParent, CWarnBg, true, 12, 10, 4f);
                CreateText(warn.transform, HardwareText.Get("未检测到 MGT2_LaptopBiz 插件，无法读取笔记本列表。"), 13, FontStyle.Bold, CWarnText, TextAnchor.MiddleLeft);
                return;
            }

            var laptops = LaptopBridge.GetPlayerLaptops();
            if (laptops.Count == 0)
            {
                var empty = MakeCard(_bodyParent, CCardBg, true, 12, 10, 4f);
                CreateText(empty.transform, HardwareText.Get("目前还没有已立项的自研笔记本。请前往硬件工程部「开发笔记本电脑」中设计你的第一台笔记本（设计界面内即可直接选配自研全家桶配件）。"), 12, FontStyle.Normal, CTextMuted, TextAnchor.MiddleLeft);
                return;
            }

            for (int i = 0; i < laptops.Count; i++)
            {
                var lap = laptops[i];
                var lk = state.GetLaptopLinks(lap.LaptopId, true);
                lk.laptopName = lap.Name;

                var card = MakeCard(_bodyParent, CCardBg, true, 12, 10, 6f);
                string stLabel = lap.DevelopmentPending ? HardwareText.Get("<color=#B45309>[研发中]</color>")
                    : (lap.Discontinued ? HardwareText.Get("<color=#6B7280>[已停产]</color>")
                    : (lap.OnMarket ? HardwareText.Get("<color=#0F6E3C>[在售]</color>") : HardwareText.Get("<color=#6B7280>[未发售]</color>")));

                CreateText(card.transform,
                    string.Format(HardwareText.Get("<b>{0}</b>  ({1}年立项)  {2}   ·   已关联自研显卡：{3}"),
                        lap.Name, lap.DesignYear, stLabel,
                        string.IsNullOrEmpty(lap.LinkedGpuName) ? HardwareText.Get("无") : ("<b>" + lap.LinkedGpuName + "</b>")),
                    13, FontStyle.Normal, CTextDark, TextAnchor.MiddleLeft);

                CreateText(card.transform, string.Format(
                    HardwareText.Get("综合性能 <b>{0:0.0}</b>  ·  功耗 <b>{1:0}W</b> / 散热上限 <b>{2:0}W</b>  ·  续航 <b>{3:0.0}h</b>  ·  原BOM <b>${4:N0}</b> → 实际组装支出 <color=#0F6E3C><b>${5:N0}</b></color>  ·  累计销量 <b>{6:N0}</b>"),
                    lap.Perf, lap.PowerDraw, lap.ThermalLimit, lap.BatteryHours, lap.BomCost, lap.AssemblyCashCost, lap.UnitsSold),
                    12, FontStyle.Normal, CTextDark, TextAnchor.MiddleLeft);

                for (int c = 0; c < HardwareSuiteState.AllCategories.Length; c++)
                {
                    PartCategory cat = HardwareSuiteState.AllCategories[c];
                    var eligible = new List<HardwareProduct>();
                    var catSt = state.GetCategory(cat);
                    for (int k = 0; k < catSt.products.Count; k++)
                    {
                        var pr = catSt.products[k];
                        if (pr != null && pr.design != null && pr.researchWeeksLeft == 0 && pr.design.market == PartMarket.Consumer)
                            eligible.Add(pr);
                    }

                    string curId = lk.Get(cat);
                    var curProd = state.FindProduct(cat, curId);

                    var row = MakeRow(card.transform, 8f);
                    AddFixedCell(row.transform, "<b>" + HardwareCatalog.CategoryShort(cat) + "</b>", 64f, CTextDark);

                    string valText = curProd != null
                        ? string.Format(HardwareText.Get("★ {0}  (性能 {1:0.0} · {2}W · 库存 {3:N0})"), curProd.design.name, HardwareBusiness.EffectivePerformance(curProd), HardwareBusiness.EffectivePowerWatts(curProd), curProd.stock)
                        : (eligible.Count == 0 ? HardwareText.Get("外购原厂件（暂无已完工消费级自研") + HardwareCatalog.CategoryShort(cat) + "）" : HardwareText.Get("外购原厂件（可选 ") + eligible.Count + HardwareText.Get(" 款自研配件）"));
                    AddFlexCell(row.transform, valText, curProd != null ? CGoodText : CTextMuted);

                    if (eligible.Count > 0)
                    {
                        LaptopPartLinks capturedLk = lk;
                        PartCategory capturedCat = cat;
                        List<HardwareProduct> capturedList = eligible;
                        string capturedCurId = curId;

                        CreateButton(row.transform, curProd != null ? HardwareText.Get("切换自研") : HardwareText.Get("装配自研"),
                            curProd != null ? CBtnActive : CBtnNormal,
                            curProd != null ? Color.white : CTextDark, () =>
                        {
                            int idx = -1;
                            for (int k = 0; k < capturedList.Count; k++)
                            {
                                if (string.Equals(capturedList[k].id, capturedCurId, StringComparison.Ordinal)) { idx = k; break; }
                            }
                            int next = idx + 1;
                            capturedLk.Set(capturedCat, next >= capturedList.Count ? "" : capturedList[next].id);
                            plugin.StatusMessage = HardwareText.Get("已更新「") + lap.Name + HardwareText.Get("」的自研") + HardwareCatalog.CategoryShort(capturedCat) + HardwareText.Get("装配。");
                            Rebuild(false);
                        }, 84f, 24f, 12);

                        if (curProd != null)
                        {
                            CreateButton(row.transform, HardwareText.Get("拆下"), CBtnNormal, CTextDark, () =>
                            {
                                capturedLk.Set(capturedCat, "");
                                plugin.StatusMessage = HardwareText.Get("已恢复「") + lap.Name + HardwareText.Get("」使用外购") + HardwareCatalog.CategoryShort(capturedCat) + "。";
                                Rebuild(false);
                            }, 52f, 24f, 12);
                        }
                    }
                }
            }
        }
    }
}
