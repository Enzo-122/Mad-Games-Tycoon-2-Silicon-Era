using SiliconEra.UI;
using System;
using Mgt2HardwareSuite;
using System.Collections.Generic;
using System.Globalization;
using LaptopBiz;
using Mgt2Industry;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    // 100% Native Unity UGUI window for Laptop Design, Production, PC-Platform Ecosystem & Tech Research.
    internal static class NativeLaptopWindow
    {
        private static readonly string[] CatNames = { "处理器 CPU", "显卡 GPU", "内存 RAM", "存储 SSD/HDD", "屏幕 Display", "电池 Battery", "机身 Chassis" };

        private static GameObject _root;
        private static ulong _lastUiKey;
        private static ulong _lastStructure;
        private static bool _hasUiKey;
        private static RectTransform _bodyParent;
        private static Text _statusBanner;
        private static Image _statusBannerBg;
        private static Text _noticeText;
        private static Button[] _tabBtns;

        private sealed class GpuChoice
        {
            internal string Name;
            internal bool Paused;
            internal int ProductIndex;
        }

        private static readonly System.Reflection.FieldInfo _fIndustryState =
            typeof(IndustryPlugin).GetField("State", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

        private static int _preferredRoomId = -1;
        private static int _tab; // 0=Design, 1=Products, 2=Research
        private static int[] _draftParts = new int[7];
        private static bool _draftInited;
        private static string _draftName = "Model 1";
        private static int _selectedShellIndex = 0;
        private static string _selectedGpuName = "";
        private static bool _showPausedGpus;
        private static string _notice = "";
        private static float _nextAutoRefresh;

        internal static void ResetUi()
        {
            _root = null; _bodyParent = null; _hasUiKey = false;
            _showPausedGpus = false;
            _noticeText = null;
            _tabBtns = null;
            _statusBanner = null;
            _statusBannerBg = null;
        }

        internal static bool IsOpen { get { return _root != null && _root.activeSelf; } }

        internal static void Open(int roomId, int initialTab)
        {
            if (!NativeThemeKit.EnsureReady()) return;
            _preferredRoomId = roomId;
            _tab = initialTab;
            _notice = "";
            EnsureShell();
            if (!_root.activeSelf)
            {
                _root.SetActive(true);
                _root.transform.SetAsLastSibling();
                NativeThemeKit.OpenModal();
            }
            EnsureDraftValid();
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
            if (!IsOpen) return;
            if (Time.unscaledTime < _nextAutoRefresh) return;
            _nextAutoRefresh = Time.unscaledTime + 1.0f;
            if (NativeHardwareKeys.InputFocused()) return;
            Rebuild();
        }

        private static void EnsureShell()
        {
            if (_root) return;
            _hasUiKey = false;
            RectTransform content;
            _root = NativeThemeKit.CreateWindowShell("NativeLaptopWindow", "硬件部 · 笔记本电脑研发与经营", 980f, 720f, Close, out content);

            var vlg = UiPool.Add<VerticalLayoutGroup>(content.gameObject);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Top Tab Bar
            var tabRow = UiPool.Get("Tabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            UiPool.Place(tabRow, content);
            var tle = UiPool.Add<LayoutElement>(tabRow);
            tle.minHeight = 34f; tle.preferredHeight = 34f; tle.flexibleHeight = 0f;
            var thlg = tabRow.GetComponent<HorizontalLayoutGroup>();
            thlg.spacing = 6f;
            thlg.childControlWidth = true; thlg.childControlHeight = true; thlg.childForceExpandWidth = true;

            _tabBtns = new Button[3];
            string[] labels = { "立项设计", "产品与 PC 平台", "产线与技术研发" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                _tabBtns[i] = NativeThemeKit.CreateButton(tabRow.transform, labels[i], NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
                {
                    _tab = idx;
                    _notice = "";
                    Rebuild();
                }, -1f, 34f, 14);
            }

            // Hardware Room Readiness Status Banner
            var banner = NativeThemeKit.CreateBanner(content, "正在检测硬件工程部状态...", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
            _statusBannerBg = banner.GetComponent<Image>();
            _statusBanner = banner.GetComponentInChildren<Text>();

            // Main Scrollable Body
            ScrollRect sr;
            _bodyParent = NativeThemeKit.CreateScrollView(content, out sr);
            var sle = UiPool.Add<LayoutElement>(sr.gameObject);
            sle.minHeight = 240f; sle.flexibleHeight = 1f;

            // Footer Notice Bar
            var foot = NativeThemeKit.CreatePanel(content, NativeThemeKit.ColCardBg, true);
            var fle = UiPool.Add<LayoutElement>(foot);
            fle.minHeight = 30f; fle.preferredHeight = 30f; fle.flexibleHeight = 0f;
            var fhlg = UiPool.Add<HorizontalLayoutGroup>(foot);
            if (UiPool.NeedsLayout(fhlg.gameObject)) fhlg.padding = new RectOffset(10, 10, 4, 4);
            fhlg.childControlWidth = true; fhlg.childControlHeight = true; fhlg.childForceExpandWidth = false;
            var nGo = NativeThemeKit.CreateText(foot.transform, "就绪 · 笔记本发售后自动注册为自研 PC 游戏平台。", 12, FontStyle.Normal, NativeThemeKit.ColInfoText, TextAnchor.MiddleLeft);
            UiPool.Add<LayoutElement>(nGo).flexibleWidth = 1f;
            _noticeText = nGo.GetComponent<Text>();
            NativeThemeKit.CreateText(foot.transform, "Esc 关闭", 12, FontStyle.Normal, NativeThemeKit.ColTextMuted, TextAnchor.MiddleRight);

            _root.SetActive(false);
        }

        private static void EnsureDraftValid()
        {
            for (int c = 0; c < 7; c++)
            {
                var avail = LaptopApi.GetAvailableParts(c);
                if (avail.Length == 0) continue;
                bool found = false;
                if (_draftInited)
                {
                    for (int i = 0; i < avail.Length; i++) if (avail[i].index == _draftParts[c]) { found = true; break; }
                }
                if (!found) _draftParts[c] = avail[avail.Length - 1].index;
            }
            if (!string.IsNullOrEmpty(_selectedGpuName))
            {
                var gpuNames = LaptopApi.GetAvailableGpuNames();
                bool stillValid = false;
                for (int i = 0; i < gpuNames.Length; i++)
                {
                    if (string.Equals(gpuNames[i], _selectedGpuName, StringComparison.OrdinalIgnoreCase))
                    {
                        stillValid = true;
                        break;
                    }
                }
                if (!stillValid) _selectedGpuName = "";
            }
            _draftInited = true;
        }

        private static List<GpuChoice> GetOrderedLaptopGpus(out int pausedCount)
        {
            pausedCount = 0;
            var result = new List<GpuChoice>();
            var rawNames = LaptopApi.GetAvailableGpuNames();
            if (rawNames == null || rawNames.Length == 0) return result;

            var productsByName = new Dictionary<string, GpuProduct>(StringComparer.OrdinalIgnoreCase);
            var indexByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var ind = IndustryPlugin.Instance;
            var state = (ind && _fIndustryState != null) ? _fIndustryState.GetValue(ind) as IndustryState : null;
            if (state != null && state.gpu != null && state.gpu.products != null)
            {
                var prods = state.gpu.products;
                for (int i = 0; i < prods.Count; i++)
                {
                    var p = prods[i];
                    if (p == null || p.design == null || string.IsNullOrEmpty(p.design.name)) continue;
                    if (p.design.market != CardMarket.Gaming) continue;
                    productsByName[p.design.name] = p;
                    indexByName[p.design.name] = i;
                }
            }

            for (int i = 0; i < rawNames.Length; i++)
            {
                string gn = rawNames[i];
                if (string.IsNullOrEmpty(gn)) continue;
                GpuProduct prod;
                bool hasProd = productsByName.TryGetValue(gn, out prod);
                if (hasProd && prod.discontinued) continue;
                bool paused = hasProd && !prod.onMarket;
                if (paused) pausedCount++;
                bool selected = string.Equals(_selectedGpuName, gn, StringComparison.OrdinalIgnoreCase);
                if (paused && !_showPausedGpus && !selected) continue;
                int prodIdx;
                if (!indexByName.TryGetValue(gn, out prodIdx)) prodIdx = i;
                result.Add(new GpuChoice { Name = gn, Paused = paused, ProductIndex = prodIdx });
            }

            result.Sort(delegate (GpuChoice a, GpuChoice b)
            {
                if (a.Paused != b.Paused) return a.Paused ? 1 : -1;
                return b.ProductIndex.CompareTo(a.ProductIndex);
            });
            return result;
        }

        private static void Rebuild()
        {
            if (!_root || !_bodyParent) return;
            EnsureDraftValid();
            var key = NativeHardwareKeys.Start(1);
            key.Add(_tab); key.Add(_preferredRoomId); key.Add(_selectedShellIndex); key.Add(_selectedGpuName);
            key.Add(_showPausedGpus);
            key.Add(NativeUiIntegration.GetDraftUiKey());
            for (int i = 0; i < _draftParts.Length; i++) key.Add(_draftParts[i]);
            key.Add(_notice);
            if (_hasUiKey && _lastUiKey == key.Value) return;
            var structure = NativeHardwareKeys.Structure(1);
            structure.Add(_tab); structure.Add(_selectedShellIndex); structure.Add(_selectedGpuName);
            structure.Add(_showPausedGpus);
            structure.Add(NativeUiIntegration.GetDraftStructureKey());
            bool sameStructure = _hasUiKey && _lastStructure == structure.Value;
            _lastStructure = structure.Value;
            _lastUiKey = key.Value; _hasUiKey = true;

            // Update tab button styles
            for (int i = 0; i < _tabBtns.Length; i++)
            {
                bool act = (_tab == i);
                _tabBtns[i].GetComponent<Image>().color = act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal;
                _tabBtns[i].GetComponentInChildren<Text>().color = act ? Color.white : NativeThemeKit.ColTextDark;
            }

            var st = LaptopApi.GetStatus(_preferredRoomId);
            if (st == null)
            {
                _statusBannerBg.color = NativeThemeKit.ColWarnBg;
                _statusBanner.color = NativeThemeKit.ColWarnText;
                _statusBanner.text = "请先进入已载入的游戏存档。";
                return;
            }

            if (!st.developmentUnlocked)
            {
                _statusBannerBg.color = NativeThemeKit.ColWarnBg;
                _statusBanner.color = NativeThemeKit.ColWarnText;
                _statusBanner.text = string.Format("尚未解锁 · 笔记本电脑立项将于 {0} 年开放（当前 {1} 年）", st.startYear, st.year);
            }
            else if (st.readyRoomId < 0)
            {
                _statusBannerBg.color = NativeThemeKit.ColWarnBg;
                _statusBanner.color = NativeThemeKit.ColWarnText;
                _statusBanner.text = HardwareText.Get("硬件工程部未就绪，请建造硬件工程部并安排至少 1 名空闲技术人员。");
                if (_statusBanner.text.StartsWith("硬件工程部", StringComparison.Ordinal) && !string.IsNullOrEmpty(st.roomReason))
                    _statusBanner.text += " · " + st.roomReason;
            }
            else
            {
                _statusBannerBg.color = NativeThemeKit.ColGoodBg;
                _statusBanner.color = NativeThemeKit.ColGoodText;
                _statusBanner.text = string.Format("硬件工程部 #{0} 就绪 · 品牌口碑 {1:0.0}/100 · 周产能 {2} 台 · 上周返修 ${3:N0}",
                    st.readyRoomId, st.reputation, st.capacity, st.lastWeekRmaCost);
            }

            if (!string.IsNullOrEmpty(_notice))
                _noticeText.text = _notice;

            using (UiPool.Begin(_bodyParent, _tab, sameStructure))
            {
                if (_tab == 0) BuildDesignTab(st);
                else if (_tab == 1) BuildProductsTab(st);
                else BuildResearchTab(st);
            }
        }

        private static void BuildDesignTab(LaptopStatus st)
        {
            // Name + Presets row
            var topCard = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var tvlg = UiPool.Add<VerticalLayoutGroup>(topCard);
            if (UiPool.NeedsLayout(tvlg.gameObject)) tvlg.padding = new RectOffset(10, 10, 8, 8); tvlg.spacing = 6f;
            tvlg.childControlWidth = true; tvlg.childControlHeight = true; tvlg.childForceExpandWidth = true;

            var nameRow = MakeRow(topCard.transform, 8f);
            var lbl = NativeThemeKit.CreateText(nameRow.transform, "机型名称", 14, FontStyle.Bold, NativeThemeKit.ColTextDark);
            UiPool.Add<LayoutElement>(lbl).preferredWidth = 76f;
            var inp = NativeThemeKit.CreateInputField(nameRow.transform, _draftName, "输入笔记本型号名...", 280f, 30f);
            inp.onValueChanged.AddListener(delegate (string v) { _draftName = v; });

            NativeThemeKit.CreateButton(nameRow.transform, "商务轻薄预设", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
            {
                ApplyPreset(false); Rebuild();
            }, 130f, 30f, 13);
            NativeThemeKit.CreateButton(nameRow.transform, "游戏性能预设", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
            {
                ApplyPreset(true); Rebuild();
            }, 130f, 30f, 13);

            // Branded Laptop Shell Appearance Selector (6 real studio-grade isometric shells!)
            var shellRow = MakeRow(topCard.transform, 6f);
            var shIconBox = NativeThemeKit.CreatePanel(shellRow.transform, Color.white, true);
            var shLe = UiPool.Add<LayoutElement>(shIconBox);
            shLe.minWidth = 54f; shLe.preferredWidth = 54f; shLe.minHeight = 54f; shLe.preferredHeight = 54f;
            var shImgGo = UiPool.Get("ShellPreview", typeof(RectTransform), typeof(Image));
            UiPool.Place(shImgGo, shIconBox.transform);
            NativeThemeKit.Stretch(shImgGo.GetComponent<RectTransform>(), 3f, 3f);
            var shImg = shImgGo.GetComponent<Image>();
            shImg.sprite = LaptopShellAssets.GetSpriteByIndex(_selectedShellIndex);
            shImg.preserveAspect = true;

            var shCol = UiPool.Get("ShellBtns", typeof(RectTransform), typeof(VerticalLayoutGroup));
            UiPool.Place(shCol, shellRow.transform);
            UiPool.Add<LayoutElement>(shCol).flexibleWidth = 1f;
            var shVlg = shCol.GetComponent<VerticalLayoutGroup>();
            shVlg.spacing = 4f; shVlg.childControlWidth = true; shVlg.childControlHeight = true; shVlg.childForceExpandWidth = true;
            var sr1 = MakeRow(shCol.transform, 4f);
            var sr2 = MakeRow(shCol.transform, 4f);
            for (int i = 0; i < LaptopShellAssets.ShellLabels.Length; i++)
            {
                int idx = i;
                bool act = _selectedShellIndex == idx;
                Transform targetRow = idx < 3 ? sr1.transform : sr2.transform;
                NativeThemeKit.CreateButton(targetRow, (act ? "● " : "") + LaptopShellAssets.ShellLabels[idx],
                    act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                    act ? Color.white : NativeThemeKit.ColTextDark,
                    delegate { _selectedShellIndex = idx; Rebuild(); }, -1f, 25f, 11);
            }

            // Self-developed GPU selector (active gaming GPUs newest-first, multi-row wrap without 3-card truncation)
            int pausedGpuCount;
            var visibleGpus = GetOrderedLaptopGpus(out pausedGpuCount);

            var gpuSec = UiPool.Get("GpuSupplySection", typeof(RectTransform), typeof(VerticalLayoutGroup));
            UiPool.Place(gpuSec, topCard.transform);
            var gsv = gpuSec.GetComponent<VerticalLayoutGroup>();
            gsv.spacing = 4f; gsv.childControlWidth = true; gsv.childControlHeight = true; gsv.childForceExpandWidth = true;

            var gpuHeadRow = MakeRow(gpuSec.transform, 6f);
            var glbl = NativeThemeKit.CreateText(gpuHeadRow.transform, "显卡供应链", 13, FontStyle.Bold, NativeThemeKit.ColInfoText);
            UiPool.Add<LayoutElement>(glbl).preferredWidth = 86f;
            NativeThemeKit.CreateButton(gpuHeadRow.transform, string.IsNullOrEmpty(_selectedGpuName) ? "● 外采通用显卡" : "外采通用显卡",
                string.IsNullOrEmpty(_selectedGpuName) ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                string.IsNullOrEmpty(_selectedGpuName) ? Color.white : NativeThemeKit.ColTextDark,
                delegate { _selectedGpuName = ""; Rebuild(); }, 135f, 26f, 12);

            if (visibleGpus.Count == 0)
            {
                string emptyHint = pausedGpuCount > 0
                    ? string.Format(HardwareText.Get("当前无在售同年代游戏显卡（有 {0} 张已停售显卡已折叠，点击右侧可展开）"), pausedGpuCount)
                    : "研发同年代游戏显卡后可纵向联动降本增效";
                var hintGo = NativeThemeKit.CreateText(gpuHeadRow.transform, emptyHint, 12, FontStyle.Normal, NativeThemeKit.ColTextMuted);
                UiPool.Add<LayoutElement>(hintGo).flexibleWidth = 1f;
            }
            else
            {
                var spacer = UiPool.Get("GpuSpacer", typeof(RectTransform), typeof(LayoutElement));
                UiPool.Place(spacer, gpuHeadRow.transform);
                spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;
            }

            if (pausedGpuCount > 0)
            {
                string toggleLbl = string.Format(
                    HardwareText.Get(_showPausedGpus ? "隐藏停售卡 ({0})" : "显示停售卡 ({0})"),
                    pausedGpuCount);
                NativeThemeKit.CreateButton(gpuHeadRow.transform, toggleLbl,
                    _showPausedGpus ? NativeThemeKit.ColWarnBg : NativeThemeKit.ColBtnNormal,
                    _showPausedGpus ? NativeThemeKit.ColWarnText : NativeThemeKit.ColTextDark,
                    delegate { _showPausedGpus = !_showPausedGpus; Rebuild(); }, 128f, 26f, 11);
            }

            if (visibleGpus.Count > 0)
            {
                const int perRow = 4;
                for (int start = 0; start < visibleGpus.Count; start += perRow)
                {
                    var btnRow = MakeRow(gpuSec.transform, 5f);
                    int end = Math.Min(start + perRow, visibleGpus.Count);
                    for (int i = start; i < end; i++)
                    {
                        var item = visibleGpus[i];
                        string gn = item.Name;
                        bool act = string.Equals(_selectedGpuName, gn, StringComparison.OrdinalIgnoreCase);
                        string btnLabel = (act ? "● " : "") + (item.Paused ? HardwareText.Get("[停售] ") : "") + gn;
                        Color bg = act ? NativeThemeKit.ColBtnGreen : (item.Paused ? NativeThemeKit.ColSubtleBg : NativeThemeKit.ColBtnNormal);
                        Color fg = act ? Color.white : (item.Paused ? NativeThemeKit.ColTextMuted : NativeThemeKit.ColTextDark);
                        NativeThemeKit.CreateButton(btnRow.transform, btnLabel, bg, fg,
                            delegate { _selectedGpuName = gn; Rebuild(); }, 215f, 26f, 12);
                    }
                }
            }

            // 7 Hardware Component Selectors
            var partsCard = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var pvlg = UiPool.Add<VerticalLayoutGroup>(partsCard);
            if (UiPool.NeedsLayout(pvlg.gameObject)) pvlg.padding = new RectOffset(10, 10, 8, 8); pvlg.spacing = 4f;
            pvlg.childControlWidth = true; pvlg.childControlHeight = true; pvlg.childForceExpandWidth = true;

            for (int c = 0; c < 7; c++)
            {
                int cat = c;
                if (cat == 1 && !string.IsNullOrEmpty(_selectedGpuName))
                {
                    var r = MakeRow(partsCard.transform, 8f);
                    var cl = NativeThemeKit.CreateText(r.transform, CatNames[cat], 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
                    UiPool.Add<LayoutElement>(cl).preferredWidth = 104f;
                    var sl = NativeThemeKit.CreateText(r.transform, "自研独显联动：" + _selectedGpuName + "（组装免外采显卡费）", 13, FontStyle.Bold, NativeThemeKit.ColGoodText);
                    UiPool.Add<LayoutElement>(sl).flexibleWidth = 1f;
                    continue;
                }
                var avail = LaptopApi.GetAvailableParts(cat);
                if (avail.Length == 0) continue;
                int pos = 0;
                for (int i = 0; i < avail.Length; i++) if (avail[i].index == _draftParts[cat]) { pos = i; break; }
                var cur = avail[pos];

                var row = MakeRow(partsCard.transform, 6f);
                var cLbl = NativeThemeKit.CreateText(row.transform, CatNames[cat], 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
                UiPool.Add<LayoutElement>(cLbl).preferredWidth = 104f;

                int prevIdx = pos > 0 ? avail[pos - 1].index : cur.index;
                int nextIdx = pos + 1 < avail.Length ? avail[pos + 1].index : cur.index;
                NativeThemeKit.CreateButton(row.transform, "◀", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate { _draftParts[cat] = prevIdx; Rebuild(); }, 34f, 26f, 12);
                var info = NativeThemeKit.CreateText(row.transform, string.Format("{0}  ({1}年 · ${2})", cur.name, cur.year, cur.cost), 13, FontStyle.Normal, NativeThemeKit.ColTextDark);
                UiPool.Add<LayoutElement>(info).flexibleWidth = 1f;
                NativeThemeKit.CreateButton(row.transform, "▶", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate { _draftParts[cat] = nextIdx; Rebuild(); }, 34f, 26f, 12);
                var perf = NativeThemeKit.CreateText(row.transform, "性能 " + cur.performance.ToString("0"), 12, FontStyle.Bold, NativeThemeKit.ColInfoText, TextAnchor.MiddleRight);
                UiPool.Add<LayoutElement>(perf).preferredWidth = 72f;
            }

            // Preview & Launch CTA Card
            LaptopPreview prev;
            string reason;
            var prevCard = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var drv = UiPool.Add<VerticalLayoutGroup>(prevCard);
            if (UiPool.NeedsLayout(drv.gameObject)) drv.padding = new RectOffset(10, 10, 8, 8); drv.spacing = 6f;
            drv.childControlWidth = true; drv.childControlHeight = true; drv.childForceExpandWidth = true;

            if (LaptopApi.Preview(_draftName, _draftParts, _selectedGpuName, out prev, out reason) && prev != null)
            {
                NativeThemeKit.CreateText(prevCard.transform, string.Format(
                    "<b>整机 BOM ${0}</b>  ·  组装支出 ${1}  ·  <b>综合性能 {2:0.0}</b>（当代 {3:0}）  ·  定位：{4}",
                    prev.bomCost, prev.assemblyCost, prev.performance, st.eraPerformance, prev.segment), 13, FontStyle.Normal, NativeThemeKit.ColTextDark);
                string therm = prev.power > prev.thermalLimit
                    ? "<color=#B91C1C>散热受限 " + Mathf.RoundToInt(prev.thermalFactor * 100f) + "%</color>"
                    : "<color=#0F6E3C>散热充足</color>";
                NativeThemeKit.CreateText(prevCard.transform, string.Format(
                    "重量 {0:0.00} kg  ·  功耗 {1:0}W / 上限 {2:0}W（{3}）  ·  续航 {4:0.0} 小时",
                    prev.weight, prev.power, prev.thermalLimit, therm, prev.batteryHours), 13, FontStyle.Normal, NativeThemeKit.ColTextDark);
                NativeThemeKit.CreateText(prevCard.transform, string.Format(
                    "建议售价 <b>${0}</b>  ·  单台毛利 ${1}  ·  预计周销 {2:N0} 台  ·  <b>研发启动费 ${3:N0}</b>",
                    prev.suggestedPrice, prev.grossMargin, prev.weeklySales, prev.researchFee), 13, FontStyle.Normal, NativeThemeKit.ColInfoText);

                var actBtn = NativeThemeKit.CreateButton(prevCard.transform,
                    "在硬件工程部启动笔记本研发 · 支付 $" + prev.researchFee.ToString("N0", CultureInfo.InvariantCulture),
                    (st.developmentUnlocked && st.readyRoomId >= 0) ? NativeThemeKit.ColBtnGreen : NativeThemeKit.ColSubtleBg,
                    (st.developmentUnlocked && st.readyRoomId >= 0) ? Color.white : NativeThemeKit.ColTextMuted,
                    delegate
                    {
                        _draftName = inp.text;
                        int pid; string err;
                        if (LaptopApi.StartDevelopment(_draftName, _draftParts, _selectedGpuName, _preferredRoomId, out pid, out err))
                        {
                            LaptopShellAssets.Assign(_draftName, -1, _selectedShellIndex);
                            _notice = "已立项研发《" + _draftName + "》，正在硬件工程部推进！";
                            _tab = 1;
                            Rebuild();
                        }
                        else { _notice = "立项失败：" + err; _noticeText.text = _notice; }
                    }, -1f, 38f, 15);
                actBtn.interactable = st.developmentUnlocked && st.readyRoomId >= 0;
            }
            else
            {
                NativeThemeKit.CreateText(prevCard.transform, "配置预览不可用：" + reason, 13, FontStyle.Bold, NativeThemeKit.ColWarnText);
            }
        }

        private static void BuildProductsTab(LaptopStatus st)
        {
            var prods = LaptopApi.GetProducts();
            if (prods.Length == 0)
            {
                NativeThemeKit.CreateBanner(_bodyParent, "当前还没有已立项或已发售的自研笔记本，请先在「立项设计」页启动研发。", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
                return;
            }

            for (int i = prods.Length - 1; i >= 0; i--)
            {
                var item = prods[i];
                int id = item.id;
                var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
                var vlg = UiPool.Add<VerticalLayoutGroup>(card);
                if (UiPool.NeedsLayout(vlg.gameObject)) vlg.padding = new RectOffset(10, 10, 8, 8); vlg.spacing = 5f;
                vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true;

                if (item.developmentPending || item.developmentCancelled)
                {
                    float ratio = item.devPointsTotal > 0.001f ? Mathf.Clamp01(item.devPointsDone / item.devPointsTotal) : 0f;
                    var hr = MakeRow(card.transform, 8f);
                    var nt = NativeThemeKit.CreateText(hr.transform, "<b>" + item.name + "</b>", 14, FontStyle.Bold, NativeThemeKit.ColTextDark);
                    UiPool.Add<LayoutElement>(nt).flexibleWidth = 1f;
                    NativeThemeKit.CreateText(hr.transform, item.developmentCancelled ? "已取消" : ("硬件室 #" + item.roomId + " · " + Mathf.RoundToInt(ratio * 100f) + "%"),
                        13, FontStyle.Bold, item.developmentCancelled ? NativeThemeKit.ColWarnText : NativeThemeKit.ColInfoText);

                    if (item.developmentPending)
                    {
                        NativeThemeKit.CreateProgressBar(card.transform, ratio, NativeThemeKit.ColHeaderBlue, 10f);
                        NativeThemeKit.CreateText(card.transform, string.Format("研发点数 {0:0.0} / {1:0.0} · 研发费 ${2:N0}", item.devPointsDone, item.devPointsTotal, item.developmentCost),
                            12, FontStyle.Normal, NativeThemeKit.ColTextMuted);
                        if (!string.IsNullOrEmpty(item.pauseReason))
                            NativeThemeKit.CreateBanner(card.transform, "研发暂停：" + item.pauseReason, NativeThemeKit.ColBadBg, NativeThemeKit.ColBadText);
                        NativeThemeKit.CreateButton(card.transform, "取消研发（退还剩余费用 50%）", NativeThemeKit.ColBtnDanger, Color.white, delegate
                        {
                            string err;
                            if (LaptopApi.CancelDevelopment(id, out err)) { _notice = "已取消《" + item.name + "》研发并释放硬件部。"; Rebuild(); }
                            else { _notice = err; _noticeText.text = err; }
                        }, 240f, 28f, 12);
                    }
                    continue;
                }

                // On-market / launched laptop card
                var hRow = MakeRow(card.transform, 8f);
                var prodSprite = LaptopShellAssets.GetSpriteForLaptop(item.platformId, item.name);
                if (prodSprite != null)
                {
                    var icGo = UiPool.Get("ShellIcon", typeof(RectTransform), typeof(Image));
                    UiPool.Place(icGo, hRow.transform);
                    var ile = UiPool.Add<LayoutElement>(icGo);
                    ile.minWidth = 36f; ile.preferredWidth = 36f; ile.minHeight = 36f; ile.preferredHeight = 36f;
                    var iImg = icGo.GetComponent<Image>();
                    iImg.sprite = prodSprite; iImg.preserveAspect = true;
                }
                string statusTag = item.onMarket ? "<color=#0F6E3C>[在售]</color>" : (item.discontinued ? "<color=#64748B>[已停产]</color>" : "<color=#B45309>[已下架/组装中]</color>");
                var titleT = NativeThemeKit.CreateText(hRow.transform, "<b>" + item.name + "</b>  " + statusTag, 14, FontStyle.Bold, NativeThemeKit.ColTextDark);
                UiPool.Add<LayoutElement>(titleT).flexibleWidth = 1f;
                NativeThemeKit.CreateText(hRow.transform, string.Format("性能 {0:0.0} · 续航 {1:0.0}h · {2:0.00}kg", item.performance, item.batteryHours, item.weight),
                    12, FontStyle.Normal, NativeThemeKit.ColTextMuted);

                // PC Platform Games Banner
                if (item.platformId > 0)
                {
                    var games = LaptopPlatforms.GetGames(item.platformId);
                    string gDesc;
                    if (games.Length == 0) gDesc = "PC 游戏平台已上线 · 装机量 " + item.unitsSold.ToString("N0") + " 台（开发新游戏时可选登陆此笔记本）";
                    else
                    {
                        var names = new List<string>();
                        for (int k = 0; k < Math.Min(4, games.Length); k++) names.Add("《" + games[k].Name + "》");
                        gDesc = "PC 平台 · 装机量 " + item.unitsSold.ToString("N0") + " 台 · 已登陆 " + games.Length + " 款游戏：" + string.Join("、", names.ToArray());
                    }
                    NativeThemeKit.CreateBanner(card.transform, gDesc, NativeThemeKit.ColGoodBg, NativeThemeKit.ColGoodText);
                }

                // 12-week mini bar chart
                if (item.weeklySalesHistory != null && item.weeklySalesHistory.Length > 0)
                    NativeThemeKit.CreateMiniBarChart(card.transform, item.weeklySalesHistory, new Color32(96, 165, 250, 240), NativeThemeKit.ColHeaderBlue, 28f);

                NativeThemeKit.CreateText(card.transform, string.Format(
                    "售价 <b>${0:N0}</b>  ·  库存 {1:N0}  ·  上周销量 {2:N0}  ·  累计 {3:N0} 台  ·  累计收入 ${4:N0}  ·  净收支 ${5:N0}",
                    item.price, item.stock, item.lastWeekSales, item.unitsSold, item.revenue, item.totalProfit),
                    12, FontStyle.Normal, NativeThemeKit.ColTextDark);

                DrawAssemblyStatus(card.transform, item);

                // Action Buttons Row
                var btnRow = MakeRow(card.transform, 5f);
                NativeThemeKit.CreateButton(btnRow.transform, "降价 5%", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
                { string e; LaptopApi.SetPrice(id, Mathf.Max(50, Mathf.RoundToInt(item.price * 0.95f)), out e); _notice = string.IsNullOrEmpty(e) ? "已调整售价。" : e; Rebuild(); }, 76f, 26f, 12);
                NativeThemeKit.CreateButton(btnRow.transform, "涨价 5%", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
                { string e; LaptopApi.SetPrice(id, Mathf.RoundToInt(item.price * 1.05f), out e); _notice = string.IsNullOrEmpty(e) ? "已调整售价。" : e; Rebuild(); }, 76f, 26f, 12);
                NativeThemeKit.CreateButton(btnRow.transform, item.onMarket ? "下架" : "上架", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
                { string e; LaptopApi.SetMarket(id, !item.onMarket, out e); _notice = string.IsNullOrEmpty(e) ? "已更新销售状态。" : e; Rebuild(); }, 64f, 26f, 12);
                NativeThemeKit.CreateButton(btnRow.transform, item.clearanceMode ? "停止清仓" : "清仓大促",
                    item.clearanceMode ? NativeThemeKit.ColWarnBg : NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
                    { string e; LaptopApi.SetClearance(id, !item.clearanceMode, out e); _notice = string.IsNullOrEmpty(e) ? "已更新清仓状态。" : e; Rebuild(); }, 86f, 26f, 12);
                if (!item.discontinued && item.optimizations < 3)
                {
                    NativeThemeKit.CreateButton(btnRow.transform, "性能+8%", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText, delegate
                    { string e; LaptopApi.Optimize(id, "performance", out e); _notice = string.IsNullOrEmpty(e) ? "已完成性能优化。" : e; Rebuild(); }, 80f, 26f, 12);
                    NativeThemeKit.CreateButton(btnRow.transform, "成本-8%", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText, delegate
                    { string e; LaptopApi.Optimize(id, "cost", out e); _notice = string.IsNullOrEmpty(e) ? "已完成成本优化。" : e; Rebuild(); }, 80f, 26f, 12);
                }
                if (!item.discontinued)
                {
                    NativeThemeKit.CreateButton(btnRow.transform, "停产", NativeThemeKit.ColBadBg, NativeThemeKit.ColBadText, delegate
                    { string e; LaptopApi.Discontinue(id, out e); _notice = string.IsNullOrEmpty(e) ? "已停产该机型。" : e; Rebuild(); }, 60f, 26f, 12);
                }
            }
        }

        private static void DrawAssemblyStatus(Transform parent, LaptopProductInfo item)
        {
            string status = item.discontinued ? "组装已停止" : item.clearanceMode ? "清仓期间暂停组装" : "组装产线已启用";
            NativeThemeKit.CreateText(parent, HardwareText.Get(status), 12, FontStyle.Normal, NativeThemeKit.ColTextMuted);
            if (string.IsNullOrEmpty(item.linkedGpuName)) return;

            int year = NativeThemeKit.Main.year;
            int stock = IndustryPlugin.LaptopGpuStock(item.linkedGpuName, year);
            int shortage = LaptopBridge.GetLastGpuShortage(item.id);
            bool replenishes = GpuRestock.IsLinkedGpuRestocking(item.linkedGpuName, year);
            string inventory = string.Format(HardwareText.Get("联动显卡 {0} · 库存 {1:N0} 张"), item.linkedGpuName, stock);
            NativeThemeKit.CreateText(parent, inventory, 12, FontStyle.Normal, NativeThemeKit.ColTextDark);
            if (item.discontinued || item.clearanceMode || (shortage <= 0 && stock > 0)) return;

            string shortageText = shortage > 0
                ? string.Format(HardwareText.Get("上周因显卡缺货少组装 {0:N0} 台。"), shortage)
                : HardwareText.Get("联动显卡暂无库存，组装需要补货。");
            string next = HardwareText.Get(replenishes
                ? "自动补货已开启，请检查共享产能和资金。"
                : "联动显卡未自动补货，请手动生产或开启自动补货。");
            NativeThemeKit.CreateBanner(parent, shortageText + " " + next, NativeThemeKit.ColWarnBg, NativeThemeKit.ColWarnText);
            NativeThemeKit.CreateButton(parent, HardwareText.Get("前往显卡产线"), NativeThemeKit.ColBtnNormal,
                NativeThemeKit.ColTextDark, delegate { Close(); NativeGpuWindow.Open(-1, 1); }, 170f, 26f, 12);
        }

        private static void BuildResearchTab(LaptopStatus st)
        {
            var capCard = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var cv = UiPool.Add<VerticalLayoutGroup>(capCard);
            if (UiPool.NeedsLayout(cv.gameObject)) cv.padding = new RectOffset(12, 12, 10, 10); cv.spacing = 6f;
            cv.childControlWidth = true; cv.childControlHeight = true; cv.childForceExpandWidth = true;
            NativeThemeKit.CreateText(capCard.transform, "<b>共享组装产线</b>", 15, FontStyle.Bold, NativeThemeKit.ColTextDark);
            NativeThemeKit.CreateText(capCard.transform, string.Format("当前产线等级 Lv.{0} · 每周最大组装产能 {1:N0} 台", st.capacityLevel, st.capacity), 13, FontStyle.Normal, NativeThemeKit.ColTextMuted);
            if (st.capacityUpgradeCost > 0)
            {
                NativeThemeKit.CreateButton(capCard.transform, "扩建笔记本组装产线 · 支付 $" + st.capacityUpgradeCost.ToString("N0"), NativeThemeKit.ColBtnGreen, Color.white, delegate
                {
                    string e;
                    if (LaptopApi.UpgradeCapacity(out e)) { _notice = "笔记本组装产线已扩建！"; Rebuild(); }
                    else { _notice = e; _noticeText.text = e; }
                }, 280f, 34f, 14);
            }

            var resCard = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var rv = UiPool.Add<VerticalLayoutGroup>(resCard);
            if (UiPool.NeedsLayout(rv.gameObject)) rv.padding = new RectOffset(12, 12, 10, 10); rv.spacing = 6f;
            rv.childControlWidth = true; rv.childControlHeight = true; rv.childForceExpandWidth = true;
            NativeThemeKit.CreateText(resCard.transform, "<b>新一代笔记本零件技术研发</b>", 15, FontStyle.Bold, NativeThemeKit.ColTextDark);
            NativeThemeKit.CreateText(resCard.transform, string.Format("当前已解锁零件档位 Tier {0} · 研究室状态：{1}",
                st.effectiveTier, st.researchRoomAvailable ? "已就绪" : "需要建造研究室"), 13, FontStyle.Normal, NativeThemeKit.ColTextMuted);
            if (st.researchTier > 0)
            {
                NativeThemeKit.CreateBanner(resCard.transform, string.Format("正在研发 Tier {0} 新世代零件 · 剩余 {1} 周", st.researchTier, st.researchWeeksLeft), NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
            }
            else if (st.researchCost > 0)
            {
                NativeThemeKit.CreateButton(resCard.transform, "启动新一代零件研发 · 支付 $" + st.researchCost.ToString("N0"), NativeThemeKit.ColBtnActive, Color.white, delegate
                {
                    string e;
                    if (LaptopApi.StartResearch(out e)) { _notice = "新一代零件技术研发已启动！"; Rebuild(); }
                    else { _notice = e; _noticeText.text = e; }
                }, 280f, 34f, 14);
            }
            else
            {
                NativeThemeKit.CreateBanner(resCard.transform, "当前全部零件档位已解锁。", NativeThemeKit.ColGoodBg, NativeThemeKit.ColGoodText);
            }
        }

        private static void ApplyPreset(bool gaming)
        {
            for (int c = 0; c < 7; c++)
            {
                var avail = LaptopApi.GetAvailableParts(c);
                if (avail.Length == 0) continue;
                int pick = avail[0].index;
                float best = float.MinValue;
                for (int i = 0; i < avail.Length; i++)
                {
                    var p = avail[i];
                    float score = gaming ? p.performance : (p.performance * 0.5f - p.weight * 30f - p.power * 0.4f);
                    if (score > best) { best = score; pick = p.index; }
                }
                _draftParts[c] = pick;
            }
            _notice = gaming ? "已应用「游戏性能」推荐配置。" : "已应用「商务轻薄」推荐配置。";
        }

        private static GameObject MakeRow(Transform parent, float spacing)
        {
            var go = UiPool.Get("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            UiPool.Place(go, parent);
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return go;
        }
    }
}
