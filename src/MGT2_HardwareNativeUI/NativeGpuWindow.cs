using SiliconEra.UI;
using System;
using System.Globalization;
using System.Reflection;
using Mgt2Industry;
using Mgt2HardwareSuite;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    // 100% Native Unity UGUI window for GPU R&D (1996+ Reference & 2007+ Custom), Hardware Room Progress, Production, Super Refresh & AI Transfer.
    internal static class NativeGpuWindow
    {
        private delegate bool LocalCashAction(ref long cash, out string error);

        private sealed class CashActionShim
        {
            private readonly LocalCashAction _fn;
            public CashActionShim(LocalCashAction fn) { _fn = fn; }
            public bool Invoke(ref long cash, out string error) { return _fn(ref cash, out error); }
        }

        private static readonly BindingFlags BF = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static FieldInfo _fState, _fBonus, _fNotice;
        private static PropertyInfo _pYear;
        private static MethodInfo _mExecute;
        private static Type _tCashAction;
        private static MethodInfo _mShimInvoke;
        private static bool _reflected;

        private static GameObject _root;
        private sealed class BatchLabel
        {
            internal Text Label;
            internal int Limit, Units;
            internal long UnitCost;
            internal void Update(long funds)
            {
                int qty=(int)Math.Min(Limit, Math.Max(1L, funds / UnitCost));
                if(Units==qty)return;
                Units=qty;
                UiPool.Label(Label,HardwareText.Get("满产 ("+qty.ToString("N0")+")"));
            }
        }
        private static readonly System.Collections.Generic.List<BatchLabel> BatchLabels=new System.Collections.Generic.List<BatchLabel>();
        private static long _shownCash;
        private static ulong _lastUiKey;
        private static ulong _lastStructure;
        private static bool _hasUiKey;
        private static RectTransform _bodyParent;
        private static Text _statusBanner;
        private static Image _statusBannerBg;
        private static Text _noticeText;
        private static Button[] _tabBtns;

        private static int _preferredRoomId = -1;
        private static int _tab; // 0=Design, 1=Products
        private static int _marketIndex; // 0=Gaming, 1=Compute
        private static int _refIndex, _vendorIndex, _tierIndex = 1, _vramIndex, _selectedShellIndex = 1;
        private static bool _showInactiveProducts;
        private static string _cardName = "新一代显卡";
        private static string _priceStr = "";
        private static string _notice = "";
        private static float _nextAutoRefresh;

        internal static void ResetUi()
        {
            if (_root)
            {
                Close();
                UnityEngine.Object.Destroy(_root);
            }
            BatchLabels.Clear(); _root = null; _bodyParent = null; _hasUiKey = false;
            _showInactiveProducts = false;
            _preferredRoomId = -1;
            _tab = _marketIndex = _refIndex = _vendorIndex = _vramIndex = 0;
            _tierIndex = _selectedShellIndex = 1;
            _cardName = "新一代显卡";
            _priceStr = _notice = "";
            _nextAutoRefresh = 0f;
            _noticeText = null;
            _tabBtns = null;
            _statusBanner = null;
            _statusBannerBg = null;
        }

        internal static bool IsOpen { get { return _root != null && _root.activeSelf; } }

        private static void EnsureReflection()
        {
            if (_reflected) return;
            _reflected = true;
            var t = typeof(IndustryPlugin);
            _fState = t.GetField("State", BF);
            _fBonus = t.GetField("GpuBonus", BF);
            _fNotice = t.GetField("Notice", BF);
            _pYear = t.GetProperty("Year", BF);
            _mExecute = t.GetMethod("Execute", BF);
            _tCashAction = t.GetNestedType("CashAction", BindingFlags.NonPublic | BindingFlags.Public);
            _mShimInvoke = typeof(CashActionShim).GetMethod("Invoke", BF);
        }

        private static IndustryState GetState(IndustryPlugin ind) { EnsureReflection(); return ind && _fState != null ? _fState.GetValue(ind) as IndustryState : null; }
        private static GpuSynergy GetBonus(IndustryPlugin ind) { EnsureReflection(); return ind && _fBonus != null ? _fBonus.GetValue(ind) as GpuSynergy : new GpuSynergy(); }
        private static int GetYear(IndustryPlugin ind) { EnsureReflection(); return ind && _pYear != null ? (int)_pYear.GetValue(ind, null) : (NativeThemeKit.Main ? NativeThemeKit.Main.year : 2020); }

        private static bool RunExecute(IndustryPlugin ind, LocalCashAction action, string successMsg, out string resultNotice)
        {
            if (!CanWrite(NativeThemeKit.Main))
            {
                resultNotice = "";
                return false;
            }
            EnsureReflection();
            if (ind && _mExecute != null && _tCashAction != null && _mShimInvoke != null)
            {
                var shim = new CashActionShim(action);
                var del = Delegate.CreateDelegate(_tCashAction, shim, _mShimInvoke);
                _mExecute.Invoke(ind, new object[] { del, successMsg });
                resultNotice = _fNotice != null ? Convert.ToString(_fNotice.GetValue(ind)) : successMsg;
                return resultNotice != null && resultNotice.IndexOf(successMsg, StringComparison.Ordinal) >= 0;
            }
            resultNotice = HardwareText.Get("游戏未就绪");
            return false;
        }

        private static bool CanWrite(mainScript main)
        {
            return main && main.officeLoaded && !main.multiplayer && !main.mpLobbyOpen;
        }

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
            _root = NativeThemeKit.CreateWindowShell("NativeGpuWindow", "硬件部 · 独立显卡研发与制造", 980f, 720f, Close, out content);

            var vlg = UiPool.Add<VerticalLayoutGroup>(content.gameObject);
            vlg.spacing = 8f;
            vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            var tabRow = MakeRow(content, 6f);
            var tle = UiPool.Add<LayoutElement>(tabRow);
            tle.minHeight = 34f; tle.preferredHeight = 34f; tle.flexibleHeight = 0f;
            _tabBtns = new Button[2];
            _tabBtns[0] = NativeThemeKit.CreateButton(tabRow.transform, "显卡立项研发", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate { _tab = 0; _notice = ""; Rebuild(); }, -1f, 34f, 14);
            _tabBtns[1] = NativeThemeKit.CreateButton(tabRow.transform, "产线与在售显卡", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate { _tab = 1; _notice = ""; Rebuild(); }, -1f, 34f, 14);
            NativeThemeKit.CreateButton(tabRow.transform, "打开完整 AI/运营终端", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText, delegate { HardwareNativeUiPlugin.OpenFullIndustryTerminal(); }, 180f, 34f, 13);

            var banner = NativeThemeKit.CreateBanner(content, "正在检测硬件工程部状态...", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
            _statusBannerBg = banner.GetComponent<Image>();
            _statusBanner = banner.GetComponentInChildren<Text>();

            ScrollRect sr;
            _bodyParent = NativeThemeKit.CreateScrollView(content, out sr);
            var sle = UiPool.Add<LayoutElement>(sr.gameObject);
            sle.minHeight = 240f; sle.flexibleHeight = 1f;

            var foot = NativeThemeKit.CreatePanel(content, NativeThemeKit.ColCardBg, true);
            var fle = UiPool.Add<LayoutElement>(foot);
            fle.minHeight = 30f; fle.preferredHeight = 30f; fle.flexibleHeight = 0f;
            var fhlg = UiPool.Add<HorizontalLayoutGroup>(foot);
            if (UiPool.NeedsLayout(fhlg.gameObject)) fhlg.padding = new RectOffset(10, 10, 4, 4);
            fhlg.childControlWidth = true; fhlg.childControlHeight = true; fhlg.childForceExpandWidth = false;
            var nGo = NativeThemeKit.CreateText(foot.transform, "就绪 · 显卡研发占用硬件工程部，由工程师技能推进。", 12, FontStyle.Normal, NativeThemeKit.ColInfoText, TextAnchor.MiddleLeft);
            UiPool.Add<LayoutElement>(nGo).flexibleWidth = 1f;
            _noticeText = nGo.GetComponent<Text>();
            NativeThemeKit.CreateText(foot.transform, "Esc 关闭", 12, FontStyle.Normal, NativeThemeKit.ColTextMuted, TextAnchor.MiddleRight);

            _root.SetActive(false);
        }

        private static void Rebuild()
        {
            if (!_root || !_bodyParent) return;
            var key = NativeHardwareKeys.Start(0);
            key.Add(_tab); key.Add(CanWrite(NativeThemeKit.Main)); key.Add(_preferredRoomId); key.Add(_marketIndex); key.Add(_refIndex);
            key.Add(_vendorIndex); key.Add(_tierIndex); key.Add(_vramIndex); key.Add(_selectedShellIndex); key.Add(_showInactiveProducts); key.Add(_notice);
            var cashMain=NativeThemeKit.Main;
            if (_hasUiKey && _lastUiKey == key.Value)
            {
                if(cashMain && cashMain.money!=_shownCash)
                {
                    _shownCash=cashMain.money;
                    for(int i=0;i<BatchLabels.Count;i++)BatchLabels[i].Update(cashMain.money);
                }
                return;
            }
            _shownCash=cashMain?cashMain.money:0L;
            BatchLabels.Clear();
            var structure = NativeHardwareKeys.Structure(0);
            structure.Add(_tab); structure.Add(_marketIndex); structure.Add(_refIndex); structure.Add(_vendorIndex); structure.Add(_tierIndex); structure.Add(_vramIndex); structure.Add(_selectedShellIndex); structure.Add(_showInactiveProducts);
            bool sameStructure = _hasUiKey && _lastStructure == structure.Value;
            _lastStructure = structure.Value;
            _lastUiKey = key.Value; _hasUiKey = true;
            for (int i = 0; i < _tabBtns.Length; i++)
            {
                bool act = (_tab == i);
                _tabBtns[i].GetComponent<Image>().color = act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal;
                _tabBtns[i].GetComponentInChildren<Text>().color = act ? Color.white : NativeThemeKit.ColTextDark;
            }

            var ind = IndustryPlugin.Instance;
            var ms = NativeThemeKit.Main;
            var state = GetState(ind);
            if (!ind || !ms || !ms.officeLoaded || state == null || state.gpu == null || state.gpu.products == null)
            {
                _statusBannerBg.color = NativeThemeKit.ColWarnBg;
                _statusBanner.color = NativeThemeKit.ColWarnText;
                _statusBanner.text = "请先进入已载入的游戏存档。";
                return;
            }

            string roomReason;
            int readyRoom = HardwareDepartment.FindRoom(ms, _preferredRoomId, out roomReason);
            int year = GetYear(ind);
            if (readyRoom >= 0)
            {
                _statusBannerBg.color = NativeThemeKit.ColGoodBg;
                _statusBanner.color = NativeThemeKit.ColGoodText;
                _statusBanner.text = string.Format("硬件部 #{0} 就绪 · {1} 年 · 口碑 {2:0.0}/100 · 上周 RMA ${3:N0} · 共享周产能 {4}/{5} 张",
                    readyRoom, year, state.gpu.brandReputation, state.gpu.lastWeekRmaCost, state.gpu.producedThisWeek, GpuBusiness.Capacity(state.gpu));
            }
            else
            {
                _statusBannerBg.color = NativeThemeKit.ColWarnBg;
                _statusBanner.color = NativeThemeKit.ColWarnText;
                _statusBanner.text = HardwareText.Get("硬件工程部未就绪，请建造硬件工程部并安排至少 1 名空闲技术人员。");
                bool chinese = _statusBanner.text.StartsWith("硬件工程部", StringComparison.Ordinal);
                if (chinese && !string.IsNullOrEmpty(roomReason)) _statusBanner.text += " · " + roomReason;
            }

            if (!string.IsNullOrEmpty(_notice)) _noticeText.text = _notice;

            using (UiPool.Begin(_bodyParent, _tab, sameStructure))
            {
                if (_tab == 0) BuildDesignTab(ind, ms, state, year, readyRoom);
                else BuildProductsTab(ind, ms, state, year);
            }
        }

        private static void BuildDesignTab(IndustryPlugin ind, mainScript ms, IndustryState state, int year, int readyRoom)
        {
            var bonus = GetBonus(ind);
            var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var vlg = UiPool.Add<VerticalLayoutGroup>(card);
            if (UiPool.NeedsLayout(vlg.gameObject)) vlg.padding = new RectOffset(10, 10, 8, 8); vlg.spacing = 6f;
            vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true;

            // Market toggle
            var mRow = MakeRow(card.transform, 6f);
            NativeThemeKit.CreateButton(mRow.transform, "游戏显卡 (1996+)", _marketIndex == 0 ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                _marketIndex == 0 ? Color.white : NativeThemeKit.ColTextDark, delegate { _marketIndex = 0; _refIndex = 0; Rebuild(); }, -1f, 30f, 13);
            NativeThemeKit.CreateButton(mRow.transform, "算力显卡 (2008+)", _marketIndex == 1 ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                _marketIndex == 1 ? Color.white : NativeThemeKit.ColTextDark, delegate { _marketIndex = 1; _refIndex = 0; Rebuild(); }, -1f, 30f, 13);

            CardMarket market = (CardMarket)_marketIndex;
            string[] vendors = GpuBusiness.Vendors(market, year);
            int[] vrams = GpuBusiness.AvailableVram(market, year);
            _vramIndex = Mathf.Clamp(_vramIndex, 0, Math.Max(0, vrams.Length - 1));
            var refs = GpuBusiness.AvailableReferences(market, year);
            bool hasCustom = vendors.Length > 0 && vrams.Length > 0;
            if (!hasCustom && refs.Length == 0)
            {
                NativeThemeKit.CreateBanner(card.transform, string.Format("当前年份（{0} 年）尚未解锁此类显卡业务（游戏显卡 1996 年起，算力显卡 2008 年起）。", year), NativeThemeKit.ColWarnBg, NativeThemeKit.ColWarnText);
                return;
            }

            // Name & Price row
            var npRow = MakeRow(card.transform, 8f);
            var nl = NativeThemeKit.CreateText(npRow.transform, "显卡名称", 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
            UiPool.Add<LayoutElement>(nl).preferredWidth = 68f;
            var nInp = NativeThemeKit.CreateInputField(npRow.transform, _cardName, "输入显卡型号...", 240f, 28f);
            nInp.onValueChanged.AddListener(delegate (string v) { _cardName = v; });

            var pl = NativeThemeKit.CreateText(npRow.transform, "发售价($)", 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
            UiPool.Add<LayoutElement>(pl).preferredWidth = 72f;
            var pInp = NativeThemeKit.CreateInputField(npRow.transform, _priceStr, "留空采用建议价", 150f, 28f);
            pInp.onValueChanged.AddListener(delegate (string v) { _priceStr = v; });

            // 6 Branded GPU Shell Appearance Selector
            var shellRow = MakeRow(card.transform, 6f);
            var shBox = NativeThemeKit.CreatePanel(shellRow.transform, Color.white, true);
            var shLe = UiPool.Add<LayoutElement>(shBox);
            shLe.minWidth = 54f; shLe.preferredWidth = 54f; shLe.minHeight = 54f; shLe.preferredHeight = 54f;
            var shImgGo = UiPool.Get("GpuShellPreview", typeof(RectTransform), typeof(Image));
            UiPool.Place(shImgGo, shBox.transform);
            NativeThemeKit.Stretch(shImgGo.GetComponent<RectTransform>(), 3f, 3f);
            var shImg = shImgGo.GetComponent<Image>();
            shImg.sprite = GpuShellAssets.GetSpriteByIndex(_selectedShellIndex);
            shImg.preserveAspect = true;

            var shCol = UiPool.Get("GpuShellBtns", typeof(RectTransform), typeof(VerticalLayoutGroup));
            UiPool.Place(shCol, shellRow.transform);
            UiPool.Add<LayoutElement>(shCol).flexibleWidth = 1f;
            var shVlg = shCol.GetComponent<VerticalLayoutGroup>();
            shVlg.spacing = 4f; shVlg.childControlWidth = true; shVlg.childControlHeight = true; shVlg.childForceExpandWidth = true;
            var sr1 = MakeRow(shCol.transform, 4f);
            var sr2 = MakeRow(shCol.transform, 4f);
            for (int i = 0; i < GpuShellAssets.ShellLabels.Length; i++)
            {
                int idx = i; bool act = _selectedShellIndex == idx;
                NativeThemeKit.CreateButton(idx < 3 ? sr1.transform : sr2.transform, (act ? "● " : "") + GpuShellAssets.ShellLabels[idx],
                    act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal, act ? Color.white : NativeThemeKit.ColTextDark,
                    delegate { _selectedShellIndex = idx; Rebuild(); }, -1f, 25f, 11);
            }

            // Architecture / Reference Template Selector (supports 1996-2006 historical GPUs + 2007+ custom!)
            int offset = hasCustom ? 1 : 0;
            int totalOpts = refs.Length + offset;
            _refIndex = Math.Max(0, Math.Min(_refIndex, totalOpts - 1));

            BuildDesignChoices(card.transform, "研发方案", totalOpts, _refIndex, 4,
                delegate(int i) { return i < offset ? "自定义技术路线" : refs[i - offset].Name + " · " + refs[i - offset].Year; },
                delegate(int i) { _refIndex = i; });

            Func<string, GpuDesign> createDesign;
            GpuDesign draft;
            try
            {
                string safeName = string.IsNullOrWhiteSpace(_cardName) ? "新一代显卡" : _cardName.Trim();
                safeName = safeName.Substring(0, Math.Min(safeName.Length, 60));
                if (_refIndex < offset)
                {
                    _vendorIndex = Math.Max(0, Math.Min(_vendorIndex, vendors.Length - 1));
                    BuildDesignChoices(card.transform, "技术路线", vendors.Length, _vendorIndex, 5,
                        delegate(int i) { return vendors[i]; }, delegate(int i) { _vendorIndex = i; });

                    var tRow = MakeRow(card.transform, 5f);
                    var tl = NativeThemeKit.CreateText(tRow.transform, "产品档次", 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
                    UiPool.Add<LayoutElement>(tl).preferredWidth = 68f;
                    string[] tiers = { "入门级", "主流级", "旗舰级" };
                    for (int i = 0; i < 3; i++)
                    {
                        int idx = i; bool act = _tierIndex == idx;
                        NativeThemeKit.CreateButton(tRow.transform, tiers[idx], act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                            act ? Color.white : NativeThemeKit.ColTextDark, delegate { _tierIndex = idx; Rebuild(); }, -1f, 28f, 12);
                    }

                    BuildDesignChoices(card.transform, "显存容量", vrams.Length, _vramIndex, 8,
                        delegate(int i) { return vrams[i] + " GB"; }, delegate(int i) { _vramIndex = i; });

                    string vendor = vendors[_vendorIndex];
                    int tier = _tierIndex + 1;
                    int vram = vrams[_vramIndex];
                    createDesign = name => GpuBusiness.CreateDesign(name, vendor, market, year, tier, vram);
                }
                else
                {
                    string referenceId = refs[_refIndex - offset].Id;
                    createDesign = name => GpuBusiness.CreateReferenceDesign(name, referenceId, year);
                }
                draft = createDesign(safeName);
            }
            catch (Exception ex)
            {
                NativeThemeKit.CreateBanner(card.transform, ex.Message, NativeThemeKit.ColWarnBg, NativeThemeKit.ColWarnText);
                return;
            }

            long suggestedPrice = draft.price;

            var pCard = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var pv = UiPool.Add<VerticalLayoutGroup>(pCard);
            if (UiPool.NeedsLayout(pv.gameObject)) pv.padding = new RectOffset(10, 10, 8, 8); pv.spacing = 6f;
            pv.childControlWidth = true; pv.childControlHeight = true; pv.childForceExpandWidth = true;

            string memText = draft.memoryMb > 0 ? (draft.memoryMb + " MB") : (draft.vramGb + " GB");
            NativeThemeKit.CreateText(pCard.transform, string.Format(
                "<b>{0} · {1}</b>  ·  性能 {2:0.#}  ·  带宽 {3:0}  ·  功耗 {4}W  ·  生态 {5:P0}",
                draft.vendor, memText, draft.performance, draft.bandwidth, draft.powerWatts, draft.ecosystem), 13, FontStyle.Normal, NativeThemeKit.ColTextDark);
            var previewText = NativeThemeKit.CreateText(pCard.transform, "", 13, FontStyle.Normal, NativeThemeKit.ColInfoText).GetComponent<Text>();
            Func<GpuDesign> currentDesign = delegate
            {
                _cardName = nInp.text;
                _priceStr = pInp.text;
                string name = string.IsNullOrWhiteSpace(_cardName) ? "新一代显卡" : _cardName.Trim();
                var design = createDesign(name.Substring(0, Math.Min(name.Length, 60)));
                long customPrice;
                design.price = long.TryParse(_priceStr, out customPrice) && customPrice > 0
                    ? Math.Min(GpuBusiness.MaxPrice, customPrice) : suggestedPrice;
                return design;
            };
            var startBtn = NativeThemeKit.CreateButton(pCard.transform, "",
                readyRoom >= 0 ? NativeThemeKit.ColBtnGreen : NativeThemeKit.ColSubtleBg,
                readyRoom >= 0 ? Color.white : NativeThemeKit.ColTextMuted,
                delegate
                {
                    var design = currentDesign();
                    string res;
                    if (RunExecute(ind, delegate (ref long cash, out string err)
                    {
                        return GpuBusiness.StartResearch(state.gpu, design, year, ref cash, bonus, ms, _preferredRoomId, out err);
                    }, "显卡研发已启动", out res))
                    {
                        GpuShellAssets.Assign(design.name, _selectedShellIndex);
                        _notice = res;
                        _tab = 1;
                        Rebuild();
                    }
                    else { _notice = res; _noticeText.text = res; }
                }, -1f, 38f, 15);
            startBtn.interactable = readyRoom >= 0 && CanWrite(ms);
            var startLabel = startBtn.GetComponentInChildren<Text>();
            Action updatePreview = delegate
            {
                var design = currentDesign();
                long researchCost = GpuBusiness.ResearchCost(design, bonus);
                UiPool.Label(previewText, string.Format(
                    HardwareText.Get("单张成本 ${0:N0}  ·  发售价 <b>${1:N0}</b>  ·  单张毛利 ${2:N0}  ·  档内周需求 {3:N0} 张  ·  <b>研发启动费 ${4:N0}</b>"),
                    design.unitCost, design.price, design.price - design.unitCost,
                    GpuBusiness.EstimateWeeklyDemand(design, year, bonus), researchCost));
                UiPool.Label(startLabel, string.Format(
                    HardwareText.Get("在硬件工程部启动显卡研发 · 支付 ${0}"),
                    researchCost.ToString("N0", CultureInfo.InvariantCulture)));
            };
            nInp.onEndEdit.AddListener(delegate { updatePreview(); });
            pInp.onEndEdit.AddListener(delegate { updatePreview(); });
            updatePreview();
        }

        private static void BuildDesignChoices(Transform parent, string label, int count, int selected, int columns,
            Func<int, string> text, Action<int> select)
        {
            for (int start = 0; start < count; start += columns)
            {
                var row = MakeRow(parent, 5f);
                var heading = NativeThemeKit.CreateText(row.transform, start == 0 ? label : "", 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
                UiPool.Add<LayoutElement>(heading).preferredWidth = 68f;
                for (int i = start; i < Math.Min(start + columns, count); i++)
                {
                    int index = i;
                    bool active = index == selected;
                    NativeThemeKit.CreateButton(row.transform, text(index),
                        active ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                        active ? Color.white : NativeThemeKit.ColTextDark, delegate { select(index); Rebuild(); }, -1f, 28f, 12);
                }
            }
        }

        private static void BuildProductsTab(IndustryPlugin ind, mainScript ms, IndustryState state, int year)
        {
            var bonus = GetBonus(ind);
            var s = state.gpu;

            int inactiveCount = 0;
            for (int i = 0; i < s.products.Count; i++)
            {
                var gp = s.products[i];
                if (gp != null && gp.researchWeeksLeft <= 0 && (gp.discontinued || !gp.onMarket))
                    inactiveCount++;
            }

            var capCard = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var ch = UiPool.Add<HorizontalLayoutGroup>(capCard);
            if (UiPool.NeedsLayout(ch.gameObject)) ch.padding = new RectOffset(10, 10, 8, 8); ch.spacing = 8f;
            ch.childControlWidth = true; ch.childControlHeight = true; ch.childForceExpandWidth = false;
            var ct = NativeThemeKit.CreateText(capCard.transform, string.Format("<b>共享显卡制造产线</b> · 本周已用 {0} / {1} 张", s.producedThisWeek, GpuBusiness.Capacity(s)),
                13, FontStyle.Normal, NativeThemeKit.ColTextDark);
            UiPool.Add<LayoutElement>(ct).flexibleWidth = 1f;
            if (inactiveCount > 0)
            {
                string filterLbl = string.Format(
                    HardwareText.Get(_showInactiveProducts ? "隐藏停售/停产 ({0})" : "显示停售/停产 ({0})"),
                    inactiveCount);
                NativeThemeKit.CreateButton(capCard.transform, filterLbl,
                    _showInactiveProducts ? NativeThemeKit.ColWarnBg : NativeThemeKit.ColBtnNormal,
                    _showInactiveProducts ? NativeThemeKit.ColWarnText : NativeThemeKit.ColTextDark, delegate
                    {
                        _showInactiveProducts = !_showInactiveProducts;
                        Rebuild();
                    }, 158f, 30f, 12);
            }
            long upCost = GpuBusiness.CapacityUpgradeCost(s);
            if (upCost > 0)
            {
                NativeThemeKit.CreateButton(capCard.transform, "扩建产线 · $" + upCost.ToString("N0"), NativeThemeKit.ColBtnGreen, Color.white, delegate
                {
                    string res;
                    if (RunExecute(ind, delegate (ref long cash, out string err) { return GpuBusiness.UpgradeCapacity(s, ref cash, out err); }, "产线已扩建", out res))
                    { _notice = res; Rebuild(); }
                    else { _notice = res; _noticeText.text = res; }
                }, 190f, 30f, 12);
            }

            if (s.products.Count == 0)
            {
                NativeThemeKit.CreateBanner(_bodyParent, "当前还没有已立项或已发售的自研显卡，请先在「显卡立项研发」页启动项目。", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
                return;
            }

            int week = WeekGate.AbsoluteWeek(Mathf.Clamp(ms.year, 1976, 9999), Mathf.Clamp(ms.month, 1, 12), Mathf.Clamp(ms.week, 1, 5));
            int shownCount = 0;
            for (int i = s.products.Count - 1; i >= 0; i--)
            {
                var p = s.products[i];
                if (p == null || p.design == null) continue;
                bool inDev = p.researchWeeksLeft > 0;
                if (!_showInactiveProducts && !inDev && (p.discontinued || !p.onMarket))
                    continue;
                shownCount++;
                int idx = i;
                var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
                var vlg = UiPool.Add<VerticalLayoutGroup>(card);
                if (UiPool.NeedsLayout(vlg.gameObject)) vlg.padding = new RectOffset(10, 10, 8, 8); vlg.spacing = 5f;
                vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true;

                var hRow = MakeRow(card.transform, 8f);
                var gSp = GpuShellAssets.GetSpriteForGpu(p.design.name, p.design.market == CardMarket.Compute);
                if (gSp != null)
                {
                    var icGo = UiPool.Get("GpuShellIcon", typeof(RectTransform), typeof(Image));
                    UiPool.Place(icGo, hRow.transform);
                    var ile = UiPool.Add<LayoutElement>(icGo);
                    ile.minWidth = 36f; ile.preferredWidth = 36f; ile.minHeight = 36f; ile.preferredHeight = 36f;
                    var iImg = icGo.GetComponent<Image>();
                    iImg.sprite = gSp; iImg.preserveAspect = true;
                }
                string cat = p.design.market == CardMarket.Compute ? "算力显卡" : "游戏显卡";
                var nt = NativeThemeKit.CreateText(hRow.transform, "<b>" + p.design.name + "</b>  ·  " + cat + "  ·  " + p.design.vendor, 14, FontStyle.Bold, NativeThemeKit.ColTextDark);
                UiPool.Add<LayoutElement>(nt).flexibleWidth = 1f;

                if (inDev)
                {
                    float ratio = p.devPointsTotal > 0.001f ? Mathf.Clamp01(p.devPointsDone / p.devPointsTotal) : 0f;
                    NativeThemeKit.CreateText(hRow.transform, "硬件室 #" + p.roomId + " · " + Mathf.RoundToInt(ratio * 100f) + "%", 13, FontStyle.Bold, NativeThemeKit.ColInfoText);
                    NativeThemeKit.CreateProgressBar(card.transform, ratio, NativeThemeKit.ColHeaderBlue, 10f);
                    NativeThemeKit.CreateText(card.transform, string.Format("研发进度 {0:0.0} / {1:0.0} 点", p.devPointsDone, p.devPointsTotal), 12, FontStyle.Normal, NativeThemeKit.ColTextMuted);
                    if (!string.IsNullOrEmpty(p.pauseReason))
                        NativeThemeKit.CreateBanner(card.transform, "研发暂停：" + p.pauseReason, NativeThemeKit.ColBadBg, NativeThemeKit.ColBadText);
                    NativeThemeKit.CreateButton(card.transform, "取消研发 · 退还剩余费用 50%", NativeThemeKit.ColBtnDanger, Color.white, delegate
                    {
                        string res;
                        if (RunExecute(ind, delegate (ref long cash, out string err) { return GpuBusiness.CancelResearch(s, idx, ref cash, out err); }, "显卡研发已取消", out res))
                        { _notice = res; Rebuild(); }
                        else { _notice = res; _noticeText.text = res; }
                    }, 220f, 28f, 12);
                    continue;
                }

                string superTag = p.superRefreshWeeksLeft > 0 ? " <color=#1D4ED8>[Super 改款中]</color>"
                    : (p.superRefreshed ? " <color=#0F6E3C>[Super +6%]</color>" : "");
                string stateTag = p.discontinued
                    ? HardwareText.Get("<color=#64748B>[已停产]</color>")
                    : (p.onMarket ? HardwareText.Get("<color=#0F6E3C>[在售]</color>") : HardwareText.Get("<color=#64748B>[已停售]</color>"));
                NativeThemeKit.CreateText(hRow.transform, stateTag + superTag, 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
                if (p.weeklySalesHistory != null && p.weeklySalesHistory.Length > 0)
                    NativeThemeKit.CreateMiniBarChart(card.transform, p.weeklySalesHistory, new Color32(96, 165, 250, 240), NativeThemeKit.ColHeaderBlue, 28f);

                NativeThemeKit.CreateText(card.transform, string.Format(
                    "售价 <b>${0:N0}</b>  ·  库存 {1:N0} 张  ·  本周销量 {2:N0}  ·  累计售出 {3:N0} 张  ·  累计收入 ${4:N0}",
                    p.design.price, p.stock, p.lastWeekSales, p.unitsSold, p.revenue), 12, FontStyle.Normal, NativeThemeKit.ColTextDark);

                if (p.onMarket && !p.discontinued)
                {
                    bool auto = GpuRestock.IsEnabled(p);
                    var restockRow = MakeRow(card.transform, 5f);
                    var toggle = NativeThemeKit.CreateButton(restockRow.transform,
                        HardwareText.Get(auto ? "自动补货:开" : "自动补货:关"),
                        auto ? NativeThemeKit.ColBtnGreen : NativeThemeKit.ColBtnNormal,
                        auto ? Color.white : NativeThemeKit.ColTextDark, delegate
                        {
                            if (GpuRestock.TrySet(p, !auto)) Rebuild();
                        }, 155f, 26f, 12);
                    toggle.interactable = NativeThemeKit.Main && !NativeThemeKit.Main.multiplayer;
                }

                var actRow = MakeRow(card.transform, 5f);
                NativeThemeKit.CreateButton(actRow.transform, "降价 5%", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
                { if (CanWrite(ms)) SetPrice(s, idx, Math.Max(10L, (long)(p.design.price * 0.95))); }, 68f, 26f, 11);
                NativeThemeKit.CreateButton(actRow.transform, "涨价 5%", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
                { if (CanWrite(ms)) SetPrice(s, idx, Math.Min(GpuBusiness.MaxPrice, (long)(p.design.price * 1.05))); }, 68f, 26f, 11);

                int remCap = Math.Max(0, Math.Min(GpuBusiness.Capacity(s) - s.producedThisWeek, GpuBusiness.MaxStock - p.stock));
                bool isCompute = p.design.market == CardMarket.Compute;
                if (!p.discontinued && remCap > 0)
                {
                    int batch1 = isCompute ? ComputeBatchSize(p, year, week, bonus, 1, remCap) : 1000;
                    int batch2 = isCompute ? ComputeBatchSize(p, year, week, bonus, 4, remCap) : 5000;
                    AddProductionButton(actRow.transform, ind, s, idx, batch1, bonus, ms);
                    if (batch2 != batch1) AddProductionButton(actRow.transform, ind, s, idx, batch2, bonus, ms);
                }
                if (!p.discontinued && remCap > 0)
                {
                    long unitCost = Math.Max(1L, GpuBusiness.ProjectedUnitCost(p.design, bonus));
                    int maxAfford = (int)Math.Min(remCap, Math.Max(1L, ms.money / unitCost));
                    var batchLabel=new BatchLabel { Limit=remCap, UnitCost=unitCost, Units=maxAfford };
                    var batchButton=NativeThemeKit.CreateButton(actRow.transform, "满产 (" + maxAfford.ToString("N0") + ")", NativeThemeKit.ColBtnActive, Color.white, delegate
                    {
                        string res;
                        if (RunExecute(ind, delegate (ref long cash, out string err) { return GpuBusiness.Produce(s, idx, (int)Math.Min(batchLabel.Limit,Math.Max(1L,cash/batchLabel.UnitCost)), ref cash, bonus, out err); }, "显卡已满产入库", out res))
                        { _notice = res; Rebuild(); }
                        else { _notice = res; _noticeText.text = res; }
                    }, 106f, 26f, 11);
                    batchButton.interactable = CanWrite(ms);
                    batchLabel.Label=batchButton.GetComponentInChildren<Text>(true);
                    BatchLabels.Add(batchLabel);
                }
                if (!p.discontinued)
                {
                    NativeThemeKit.CreateButton(actRow.transform, p.onMarket ? "暂停销售" : "恢复销售", NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate
                    {
                        if (!CanWrite(ms)) return;
                        p.onMarket = !p.onMarket;
                        _notice = p.onMarket ? "已开放市场销售。" : "已暂停市场销售（已折叠至停售列表，可在顶部展开恢复）。";
                        Rebuild();
                    }, 76f, 26f, 11);
                }

                if (p.launchWeek >= 0 && !p.discontinued && !p.superRefreshed && p.superRefreshWeeksLeft <= 0)
                {
                    long rCost = GpuBusiness.SuperRefreshCost(p, bonus);
                    NativeThemeKit.CreateButton(actRow.transform, "Super 改款 · $" + rCost.ToString("N0"), NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText, delegate
                    {
                        string res;
                        if (RunExecute(ind, delegate (ref long cash, out string err) { return GpuBusiness.RefreshSuper(s, idx, ref cash, bonus, out err); }, "Super 改款已开始", out res))
                        { _notice = res; Rebuild(); }
                        else { _notice = res; _noticeText.text = res; }
                    }, 144f, 26f, 11);
                }

                if (p.design.market == CardMarket.Gaming && !p.discontinued && !p.driverOptimized)
                {
                    long dCost = IndustryNativeApi.DriverOptimizationCost(idx);
                    if (dCost > 0)
                    {
                        NativeThemeKit.CreateButton(actRow.transform, "驱动优化 · $" + dCost.ToString("N0"), NativeThemeKit.ColGoodBg, NativeThemeKit.ColGoodText, delegate
                        {
                            if (!CanWrite(ms)) return;
                            if (IndustryNativeApi.OptimizeDriver(idx)) { _notice = "驱动优化已完成，性能口碑提升、返修率下降！"; Rebuild(); }
                            else _noticeText.text = "驱动优化未完成，请检查现金。";
                        }, 136f, 26f, 11);
                    }
                }

                if (isCompute && year >= 2015 && p.stock > 0 && !p.discontinued)
                {
                    var transfers = MakeRow(card.transform, 5f);
                    int maxTransfer = MaximumComputeTransfer(state, p, year);
                    if (maxTransfer == 0)
                        NativeThemeKit.CreateText(transfers.transform, HardwareText.Get("AI 机房没有可接收的算力容量。"),
                            12, FontStyle.Normal, NativeThemeKit.ColTextMuted);
                    else
                    {
                        AddTransferButton(transfers.transform, ind, ms, state, p, Math.Min(10, maxTransfer), "调拨 {0:N0} 张至 AI 机房");
                        int batch = Math.Min(100, maxTransfer);
                        if (year >= 2020 && batch > 10)
                            AddTransferButton(transfers.transform, ind, ms, state, p, batch, "批量调拨 {0:N0} 张至 AI 机房");
                        if (maxTransfer > (year >= 2020 ? 100 : 10))
                            AddTransferButton(transfers.transform, ind, ms, state, p, maxTransfer, "调拨最大批次（{0:N0} 张）");
                    }
                }
            }

            if (shownCount == 0 && inactiveCount > 0)
            {
                NativeThemeKit.CreateBanner(_bodyParent,
                    string.Format(HardwareText.Get("当前没有研发中或在售的自研显卡（另有 {0} 张已停售/停产显卡已折叠，点击上方按钮可展开查看或恢复销售）。"), inactiveCount),
                    NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
            }
        }

        private static void SetPrice(GpuState state, int index, long price)
        {
            string error;
            GpuBusiness.SetPrice(state, index, price, out error);
            _notice = string.IsNullOrEmpty(error) ? "已更新售价。" : error;
            Rebuild();
        }

        private static int ComputeBatchSize(GpuProduct product, int year, int week, GpuSynergy bonus, int weeks, int capacity)
        {
            int demand = GpuBusiness.EstimateProductDemand(product, year, week, bonus);
            int segment = GpuBusiness.SegmentCapacity(product.design, year);
            long target = Math.Max(1, Math.Min(demand, segment)) * (long)weeks;
            int step = target < 25 ? 1 : target < 250 ? 10 : target < 1000 ? 25 : 50;
            return (int)Math.Min(capacity, ((target + step - 1) / step) * step);
        }

        private static void AddProductionButton(Transform parent, IndustryPlugin ind, GpuState state, int index,
            int quantity, GpuSynergy bonus, mainScript main)
        {
            var button = NativeThemeKit.CreateButton(parent, string.Format(HardwareText.Get("生产 {0:N0} 张"), quantity),
                NativeThemeKit.ColBtnGreen, Color.white, delegate
                {
                    string notice;
                    RunExecute(ind, delegate(ref long cash, out string error)
                    {
                        return GpuBusiness.Produce(state, index, quantity, ref cash, bonus, out error);
                    }, "显卡已入库", out notice);
                    _notice = notice;
                    Rebuild();
                }, 110f, 26f, 11);
            button.interactable = CanWrite(main);
        }

        private static int MaximumComputeTransfer(IndustryState state, GpuProduct product, int year)
        {
            if (state.ai == null || product.stock <= 0) return 0;
            double perCard = GpuBusiness.EffectivePerformance(product);
            if (!(perCard > 0d)) return 0;

            // The industry API validates this fleet limit before consuming inventory.
            // Use the same installed-compute total and single-precision transfer amount.
            var profile = state.ai.fleetProfile;
            double installed = state.fleetCompute;
            if (profile != null && profile.computeByMemory != null)
            {
                installed = profile.legacyCompute;
                for (int i = 0; i < profile.computeByMemory.Length; i++) installed += profile.computeByMemory[i];
            }
            double spare = 1000000d - installed;
            if (!(spare > 0d)) return 0;
            int segment = GpuBusiness.SegmentCapacity(product.design, year);
            int reasonableBatch = Math.Max(year >= 2020 ? 100 : 10, segment);
            int quantity = (int)Math.Min(Math.Min(product.stock, reasonableBatch), Math.Floor(spare / perCard));
            while (quantity > 0 && (float)(quantity * perCard) > spare) quantity--;
            return quantity;
        }

        private static void AddTransferButton(Transform parent, IndustryPlugin industry, mainScript main, IndustryState state,
            GpuProduct product, int quantity, string label)
        {
            var button = NativeThemeKit.CreateButton(parent, string.Format(HardwareText.Get(label), quantity),
                NativeThemeKit.ColGoodBg, NativeThemeKit.ColGoodText, delegate
                {
                    if (!CanWrite(main) || !ReferenceEquals(GetState(industry), state)) return;
                    int index = state.gpu.products.IndexOf(product);
                    int currentYear = GetYear(industry);
                    int count = Math.Min(quantity, MaximumComputeTransfer(state, product, currentYear));
                    string error;
                    if (index >= 0 && count > 0)
                        _notice = state.InstallCompute(index, count, currentYear, out error)
                            ? string.Format(HardwareText.Get("已将 {0:N0} 张算力卡转入自用 AI 机房。"), count) : error;
                    else
                        _notice = HardwareText.Get("AI 机房没有可接收的算力容量。");
                    Rebuild();
                }, -1f, 26f, 11);
            button.interactable = CanWrite(main);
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
