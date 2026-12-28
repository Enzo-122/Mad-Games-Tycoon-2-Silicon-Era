using SiliconEra.UI;
using System;
using System.Globalization;
using Mgt2Industry;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    // 100% Native Unity UGUI window for Industry Overview, AI Models / Compute Fleet & Acquisition Synergy.
    internal static partial class NativeAiWindow
    {
        private static GameObject _root;
        private static Func<long,string> _cashLabel;
        private static long _shownCash;
        private static ulong _lastUiKey;
        private static ulong _lastStructure;
        private static bool _hasUiKey;
        private static RectTransform _bodyParent;
        private static Text _bannerText;
        private static Image _bannerBg;
        private static Text _noticeText;
        private static Button[] _tabBtns;

        private static int _tab; // 0=Overview, 1=AI, 2=Acquisitions, 3=Enterprise, 4=Benchmarks
        private static string _modelName = "";
        private static int _modelTier;
        private static string _notice = "";
        private static float _nextRefresh;

        internal static void ResetUi()
        {
            _cashLabel=null; _root = null; _bodyParent = null; _hasUiKey = false;
            _bannerText = null;
            _bannerBg = null;
            _noticeText = null;
            _tabBtns = null;
            _tab = _modelTier = _architecture = _track = _awardPage = 0;
            _modelName = _notice = ""; _nextRefresh = 0f;
        }

        internal static bool IsOpen { get { return _root != null && _root.activeSelf; } }

        internal static void Open(int initialTab)
        {
            if (!NativeThemeKit.EnsureReady()) return;
            _tab = Math.Max(0, Math.Min(4, initialTab));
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
            if (!IsOpen || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 1.0f;
            // Never rebuild while user is typing in an InputField!
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.GetComponent<InputField>() != null)
                return;
            Rebuild();
        }

        private static void EnsureShell()
        {
            if (_root) return;
            _hasUiKey = false;
            RectTransform content;
            _root = NativeThemeKit.CreateWindowShell("NativeAiWindow", "科技产业 · AI 算力与经营总览", 980f, 720f, Close, out content);

            var vlg = UiPool.Add<VerticalLayoutGroup>(content.gameObject);
            vlg.spacing = 8f; vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

            var tabRow = MakeRow(content, 6f);
            var tle = UiPool.Add<LayoutElement>(tabRow);
            tle.minHeight = 34f; tle.preferredHeight = 34f; tle.flexibleHeight = 0f;
            _tabBtns = new Button[5];
            string[] names = { "经营总览", "AI 模型与算力机房", "收购协同", "企业合同与伦理", L("AI 排行榜") };
            for (int i = 0; i < names.Length; i++)
            {
                int idx = i;
                _tabBtns[i] = NativeThemeKit.CreateButton(tabRow.transform, names[i], NativeThemeKit.ColBtnNormal, NativeThemeKit.ColTextDark, delegate { _tab = idx; _notice = ""; Rebuild(); }, -1f, 34f, 14);
            }
            NativeThemeKit.CreateButton(tabRow.transform, "切至独立显卡", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText, delegate { HardwareNativeUiPlugin.OpenGpuProducts(); }, 120f, 34f, 12);
            NativeThemeKit.CreateButton(tabRow.transform, "切至发行运营", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText, delegate { HardwareNativeUiPlugin.OpenOperationsTab(0); }, 120f, 34f, 12);

            var banner = NativeThemeKit.CreateBanner(content, "正在读取产业状态...", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
            _bannerBg = banner.GetComponent<Image>();
            _bannerText = banner.GetComponentInChildren<Text>();

            ScrollRect sr;
            _bodyParent = NativeThemeKit.CreateScrollView(content, out sr);
            var sle = UiPool.Add<LayoutElement>(sr.gameObject);
            sle.minHeight = 240f; sle.flexibleHeight = 1f;

            var foot = NativeThemeKit.CreatePanel(content, NativeThemeKit.ColCardBg, true);
            var fle = UiPool.Add<LayoutElement>(foot);
            fle.minHeight = 30f; fle.preferredHeight = 30f; fle.flexibleHeight = 0f;
            var fhlg = UiPool.Add<HorizontalLayoutGroup>(foot);
            if (UiPool.NeedsLayout(fhlg.gameObject)) fhlg.padding = new RectOffset(10, 10, 4, 4); fhlg.childControlWidth = true; fhlg.childControlHeight = true; fhlg.childForceExpandWidth = false;
            var nGo = NativeThemeKit.CreateText(foot.transform, "就绪 · 产业数据随游戏存档自动保存。", 12, FontStyle.Normal, NativeThemeKit.ColInfoText, TextAnchor.MiddleLeft);
            UiPool.Add<LayoutElement>(nGo).flexibleWidth = 1f;
            _noticeText = nGo.GetComponent<Text>();
            NativeThemeKit.CreateText(foot.transform, "Esc 关闭", 12, FontStyle.Normal, NativeThemeKit.ColTextMuted, TextAnchor.MiddleRight);

            _root.SetActive(false);
        }

        private static void Rebuild()
        {
            if (!_root || !_bodyParent) return;
            var key = NativeHardwareKeys.Start(2);
            key.Add(_tab); key.Add(_modelTier); key.Add(_notice);
            key.Add(_architecture); key.Add(_track); key.Add(_awardPage);
            if (_tab >= 1 && Expansion.Revision != null) key.Add(Expansion.Revision());
            if ((_tab == 3 || _tab == 1 || _tab == 4) && Revision != null) key.Add(Revision());
            if (_tab == 1 && Lab.Revision != null) key.Add(Lab.Revision());
            var cashMain=NativeThemeKit.Main;
            if (_hasUiKey && _lastUiKey == key.Value)
            {
                if(cashMain && cashMain.money!=_shownCash)
                {
                    _shownCash=cashMain.money;
                    if(_cashLabel!=null)UiPool.Label(_bannerText,_cashLabel(cashMain.money));
                }
                return;
            }
            _shownCash=cashMain?cashMain.money:0L;
            var structure = NativeHardwareKeys.Structure(2);
            structure.Add(_tab);
            bool sameStructure = _hasUiKey && _lastStructure == structure.Value && _tab != 1 && _tab != 2 && _tab != 4;
            _lastStructure = structure.Value;
            _lastUiKey = key.Value; _hasUiKey = true;
            for (int i = 0; i < _tabBtns.Length; i++)
            {
                bool act = (_tab == i);
                _tabBtns[i].GetComponent<Image>().color = act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal;
                _tabBtns[i].GetComponentInChildren<Text>().color = act ? Color.white : NativeThemeKit.ColTextDark;
            }

            var snap = IndustryNativeApi.Snapshot();
            if (snap == null)
            {
                _bannerBg.color = NativeThemeKit.ColWarnBg; _bannerText.color = NativeThemeKit.ColWarnText;
                _bannerText.text = "请先进入已载入的游戏存档。";
                return;
            }

            string cyc = string.IsNullOrEmpty(snap.cycleDescription) ? "行业周期 · 市场平稳" : snap.cycleDescription;
            _bannerBg.color = NativeThemeKit.ColInfoBg; _bannerText.color = NativeThemeKit.ColInfoText;
            _cashLabel=delegate(long funds){return string.Format("{0} 年 · 现金 ${1:N0} · 自有算力 {2:0.#}（{3}） · {4}",
                snap.year, funds, snap.fleetCompute, snap.fleetOnline ? "在线" : "休眠", cyc);};
            UiPool.Label(_bannerText,_cashLabel(snap.cash));
            if (!string.IsNullOrEmpty(_notice)) _noticeText.text = _notice;
            else if (!string.IsNullOrEmpty(snap.notice)) _noticeText.text = L(snap.notice);

            using (UiPool.Begin(_bodyParent, _tab, sameStructure))
            {
                if (_tab == 0) BuildOverviewTab(snap);
                else if (_tab == 1) BuildAiTab(snap);
                else if (_tab==2) BuildAcquisitionsTab(snap);
                else if (_tab == 3) BuildEnterpriseTab();
                else BuildRankingTab(snap.year);
            }
        }

        private static readonly Type Enterprise=Type.GetType("Mgt2SiliconEraWorld.AiEcosystemEngine, MGT2_SiliconEraWorld",false);
        private static readonly Func<int> Revision=Connect<Func<int>>("UiRevision");
        private static readonly Func<string[]> Snapshot=Connect<Func<string[]>>("Dashboard");
        private static readonly Func<int,string> Command=Connect<Func<int,string>>("Execute");
        private static T Connect<T>(string method) where T:class
        {
            return Connect<T>(Enterprise, method);
        }
        private static void Choose(int id)
        {
            if(Command==null)return;
            _notice=Command(id);Rebuild();
        }
        private static void BuildEnterpriseTab()
        {
            var data=Snapshot==null?null:Snapshot();
            if(data==null || data.Length<5 || NativeThemeKit.Main.year<2015)
            {
                NativeThemeKit.CreateBanner(_bodyParent,"2015 年起开放企业 AI 合同。",NativeThemeKit.ColInfoBg,NativeThemeKit.ColInfoText);
                return;
            }
            var panel=NativeThemeKit.CreatePanel(_bodyParent,NativeThemeKit.ColCardBg,true);
            var group=UiPool.Add<VerticalLayoutGroup>(panel);
            if(UiPool.NeedsLayout(panel))group.padding=new RectOffset(12,12,10,10);
            group.spacing=9;group.childControlWidth=true;group.childControlHeight=true;group.childForceExpandHeight=false;
            NativeThemeKit.CreateText(panel.transform,data[2],15,FontStyle.Bold,NativeThemeKit.ColTextDark);
            NativeThemeKit.CreateText(panel.transform,data[3],14,FontStyle.Normal,NativeThemeKit.ColTextDark);
            var bar=MakeRow(panel.transform,6f);
            string[] names={"人工匠心认证","透明署名与分成","全栈 AI 工业化"};
            for(int i=0;i<3;i++)
            {
                int index=i;bool active=data[0]==i.ToString();
                var btn=NativeThemeKit.CreateButton(bar.transform,names[i],active?NativeThemeKit.ColBtnActive:NativeThemeKit.ColBtnNormal,
                    active?Color.white:NativeThemeKit.ColTextDark,delegate{Choose(index);},-1,36,14);
                btn.interactable=data[1]=="1";
            }
            NativeThemeKit.CreateText(panel.transform,data[4],14,FontStyle.Normal,NativeThemeKit.ColInfoText);
            NativeThemeKit.CreateText(panel.transform,"签约前请留足算力和现金。缺交当周没有收入，客户关系下降。",13,FontStyle.Normal,NativeThemeKit.ColTextMuted);
            if(data.Length==5)NativeThemeKit.CreateText(panel.transform,"模型上线后，订单每 6–10 周刷新。",14,FontStyle.Normal,NativeThemeKit.ColTextDark);
            for(int i=5;i+1<data.Length;i+=2)
            {
                int id=int.Parse(data[i]);
                var row=MakeRow(panel.transform,8f);
                var label=NativeThemeKit.CreateText(row.transform,data[i+1],14,FontStyle.Bold,NativeThemeKit.ColTextDark);
                var details = UiPool.Add<LayoutElement>(label);
                details.flexibleWidth = 1; details.minHeight = 46;
                var btn=NativeThemeKit.CreateButton(row.transform,id<0?"履行中":"签约",NativeThemeKit.ColBtnGreen,Color.white,
                    delegate{Choose(id);},108,40,14);
                btn.interactable=id>=0 && data[1]=="1";
            }
        }

        private static void BuildOverviewTab(IndustrySnapshot s)
        {
            long gpuNet = s.gpu.lastWeekRevenue - s.gpu.lastWeekCost;
            long aiNet = s.ai.lastWeekRevenue - s.ai.lastWeekCost;
            var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var v = UiPool.Add<VerticalLayoutGroup>(card);
            if (UiPool.NeedsLayout(v.gameObject)) v.padding = new RectOffset(12, 12, 10, 10); v.spacing = 6f;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true;

            NativeThemeKit.CreateText(card.transform, "<b>本周核心财务与产业链闭环</b>", 15, FontStyle.Bold, NativeThemeKit.ColTextDark);
            NativeThemeKit.CreateText(card.transform, string.Format(
                "显卡周收入 ${0:N0} · 显卡周净额 {1}  |  AI 周收入 ${2:N0} · AI 周净额 {3}",
                s.gpu.lastWeekRevenue, Signed(gpuNet), s.ai.lastWeekRevenue, Signed(aiNet)), 13, FontStyle.Normal, NativeThemeKit.ColTextDark);
            NativeThemeKit.CreateText(card.transform, string.Format(
                "游戏卡累计保有量 {0:N0} 张 · PC/笔记本游戏生态增益 +{1:P1}  |  显卡品牌口碑 {2:0.0}/100 · 上周 RMA ${3:N0}",
                s.gamingGpuInstalledUnits, s.pcGameDemandBonus, s.gpu.brandReputation, s.gpu.lastWeekRmaCost), 13, FontStyle.Bold, NativeThemeKit.ColGoodText);
            NativeThemeKit.CreateText(card.transform, string.Format(
                "AI 算力消耗 {0:0.#} · 外部租用 {1:0.#}（租金倍率 {2:0.##}x） · 显卡 {3} 款 · AI 模型 {4} 个 · 协同子公司 {5} 家",
                s.ai.lastWeekUsedCompute, s.ai.lastWeekRentedCompute, s.rentMultiplier, s.gpu.products.Count, s.ai.models.Count, s.acquisitions.Length),
                12, FontStyle.Normal, NativeThemeKit.ColTextMuted);
        }

        private static void BuildAiTab(IndustrySnapshot s)
        {
            // Fleet & Dev Assist Card
            var fCard = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var fv = UiPool.Add<VerticalLayoutGroup>(fCard);
            if (UiPool.NeedsLayout(fv.gameObject)) fv.padding = new RectOffset(10, 10, 8, 8); fv.spacing = 6f;
            fv.childControlWidth = true; fv.childControlHeight = true; fv.childForceExpandWidth = true;

            var fRow = MakeRow(fCard.transform, 8f);
            var ft = NativeThemeKit.CreateText(fRow.transform, string.Format("<b>自有算力机房</b> · {0:0.#} 单位（{1}）", s.fleetCompute, s.fleetOnline ? "在线运行中" : "已休眠"), 14, FontStyle.Bold, NativeThemeKit.ColTextDark);
            UiPool.Add<LayoutElement>(ft).flexibleWidth = 1f;
            NativeThemeKit.CreateButton(fRow.transform, s.fleetOnline ? "切换为休眠" : "启动机房上线", s.fleetOnline ? NativeThemeKit.ColBtnNormal : NativeThemeKit.ColBtnGreen,
                s.fleetOnline ? NativeThemeKit.ColTextDark : Color.white, delegate { IndustryNativeApi.SetFleetOnline(!s.fleetOnline); Rebuild(); }, 130f, 28f, 12);

            if (s.year < 2015)
            {
                NativeThemeKit.CreateBanner(_bodyParent, string.Format("AI 模型经营将于 2015 年起开放（当前 {0} 年）。", s.year), NativeThemeKit.ColWarnBg, NativeThemeKit.ColWarnText);
                return;
            }

            // AI Dev Assist 3 toggles
            var aRow = MakeRow(fCard.transform, 6f);
            string[] assistNames = { "AI 自动质检 (QA)", "AI 美术/音效加速", "AI 核心研发辅助" };
            for (int i = 0; i < 3; i++)
            {
                int feat = i;
                bool on = (feat == 0 && s.ai.assistQa) || (feat == 1 && s.ai.assistArtAudio) || (feat == 2 && s.ai.assistCoreDev);
                NativeThemeKit.CreateButton(aRow.transform, (on ? "● " : "") + assistNames[feat],
                    on ? NativeThemeKit.ColBtnGreen : NativeThemeKit.ColBtnNormal, on ? Color.white : NativeThemeKit.ColTextDark,
                    delegate { IndustryNativeApi.SetAiAssist(feat, !on); Rebuild(); }, -1f, 28f, 12);
            }

            BuildLab();
            // Start Training Card
            var tCard = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var tv = UiPool.Add<VerticalLayoutGroup>(tCard);
            if (UiPool.NeedsLayout(tv.gameObject)) tv.padding = new RectOffset(10, 10, 8, 8); tv.spacing = 6f;
            tv.childControlWidth = true; tv.childControlHeight = true; tv.childForceExpandWidth = true;

            var nRow = MakeRow(tCard.transform, 6f);
            var nl = NativeThemeKit.CreateText(nRow.transform, "模型名称", 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
            UiPool.Add<LayoutElement>(nl).preferredWidth = 68f;
            var inp = NativeThemeKit.CreateInputField(nRow.transform, _modelName, L("输入 AI 模型名称..."), 240f, 28f);
            inp.onValueChanged.AddListener(delegate (string v) { _modelName = v; });
            string[] tiers = { "轻量模型", "通用大模型", "旗舰前沿模型" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i; bool act = _modelTier == idx;
                NativeThemeKit.CreateButton(nRow.transform, tiers[idx], act ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                    act ? Color.white : NativeThemeKit.ColTextDark, delegate { _modelTier = idx; Rebuild(); }, -1f, 28f, 12);
            }
            RoutePicker(tCard.transform);
            long cost = Lab.Ready ? Lab.Cost(_modelTier + 1, _architecture) : IndustryNativeApi.TrainingCost(_modelTier + 1);
            var start = NativeThemeKit.CreateButton(tCard.transform, string.Format(L("启动训练 · 支付 ${0:N0}"), Math.Max(0L, cost)), NativeThemeKit.ColBtnGreen, Color.white, delegate
            {
                _modelName = inp.text;
                string name = string.IsNullOrWhiteSpace(_modelName) ? L("新一代模型") : _modelName;
                if (Lab.Ready) _notice = Lab.Train(name, _modelTier + 1, _architecture);
                else _notice = IndustryNativeApi.StartTraining(name, _modelTier + 1) ? "" : L("训练启动失败，请检查年份、现金或算力。");
                Rebuild();
            }, -1f, 34f, 14);
            start.interactable = s.year >= 2015 && NativeThemeKit.Main && !NativeThemeKit.Main.multiplayer && !NativeThemeKit.Main.mpLobbyOpen;

            // Existing Models
            for (int i = s.ai.models.Count - 1; i >= 0; i--)
            {
                var m = s.ai.models[i];
                int idx = i;
                var mc = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
                var mv = UiPool.Add<VerticalLayoutGroup>(mc);
                if (UiPool.NeedsLayout(mv.gameObject)) mv.padding = new RectOffset(10, 10, 8, 8); mv.spacing = 5f;
                mv.childControlWidth = true; mv.childControlHeight = true; mv.childForceExpandWidth = true;

                string status = m.retired ? L("已归档") : m.researchWeeksLeft > 0 ? L("训练中") : L("服务在线");
                NativeThemeKit.CreateText(mc.transform, string.Format(L("{0} · T{1} · {2} · 累计收入 ${3:N0}"),
                    m.name, m.sizeTier, status, m.totalRevenue), 13, FontStyle.Bold, NativeThemeKit.ColTextDark);
                ModelStatus(mc.transform, m);
                if (!m.retired && m.researchWeeksLeft == 0) BuildModelEvolution(mc.transform, m);
                if (m.researchWeeksLeft <= 0)
                {
                    var cr = MakeRow(mc.transform, 6f);
                    NativeThemeKit.CreateButton(cr.transform, (m.api ? "● API 开放" : "API 关闭"), m.api ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                        m.api ? Color.white : NativeThemeKit.ColTextDark, delegate { IndustryNativeApi.SetAiChannels(idx, !m.api, m.subscription, m.enterprise); Rebuild(); }, -1f, 26f, 12);
                    NativeThemeKit.CreateButton(cr.transform, (m.subscription ? "● 订阅开放" : "订阅关闭"), m.subscription ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                        m.subscription ? Color.white : NativeThemeKit.ColTextDark, delegate { IndustryNativeApi.SetAiChannels(idx, m.api, !m.subscription, m.enterprise); Rebuild(); }, -1f, 26f, 12);
                    NativeThemeKit.CreateButton(cr.transform, (m.enterprise ? "● 企业合约" : "企业关闭"), m.enterprise ? NativeThemeKit.ColBtnActive : NativeThemeKit.ColBtnNormal,
                        m.enterprise ? Color.white : NativeThemeKit.ColTextDark, delegate { IndustryNativeApi.SetAiChannels(idx, m.api, m.subscription, !m.enterprise); Rebuild(); }, -1f, 26f, 12);
                    NativeThemeKit.CreateButton(cr.transform, "归档", NativeThemeKit.ColBadBg, NativeThemeKit.ColBadText, delegate { IndustryNativeApi.ArchiveAi(idx); Rebuild(); }, 68f, 26f, 12);
                }
            }
        }

        private static void BuildAcquisitionsTab(IndustrySnapshot s)
        {
            BuildSupply();
            var card = NativeThemeKit.CreatePanel(_bodyParent, NativeThemeKit.ColCardBg, true);
            var v = UiPool.Add<VerticalLayoutGroup>(card);
            if (UiPool.NeedsLayout(v.gameObject)) v.padding = new RectOffset(12, 12, 10, 10); v.spacing = 6f;
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandWidth = true;

            NativeThemeKit.CreateText(card.transform, string.Format("<b>已收购科技子公司协同（{0} 家）</b>", s.acquisitions.Length), 15, FontStyle.Bold, NativeThemeKit.ColTextDark);
            NativeThemeKit.CreateText(card.transform, string.Format("显卡研发费减免 {0:P0} · 制造成本减免 {1:P0} · 游戏卡需求 +{2:P0} · 算力卡需求 +{3:P0}",
                s.gpuSynergy.researchDiscount, s.gpuSynergy.costDiscount, s.gpuSynergy.gamingBoost, s.gpuSynergy.computeBoost), 13, FontStyle.Normal, NativeThemeKit.ColInfoText);
            if (s.acquisitions.Length == 0)
                NativeThemeKit.CreateBanner(card.transform, "在股市中收购 Nvidia / AMD / OpenAI 等科技公司后，这里会自动激活产业链协同加成。", NativeThemeKit.ColInfoBg, NativeThemeKit.ColInfoText);
            else
                NativeThemeKit.CreateText(card.transform, "协同子公司：" + string.Join("、", s.acquisitions), 13, FontStyle.Bold, NativeThemeKit.ColGoodText);
        }

        private static string Signed(long v) { return (v >= 0 ? "+$" : "-$") + Math.Abs(v).ToString("N0", CultureInfo.InvariantCulture); }

        private static GameObject MakeRow(Transform parent, float spacing)
        {
            var go = UiPool.Get("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            UiPool.Place(go, parent);
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = false;
            return go;
        }
    }
}
