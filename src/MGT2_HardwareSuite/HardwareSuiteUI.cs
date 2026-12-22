using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mgt2HardwareSuite
{
    public sealed class HardwareSuiteUI
    {
        private Rect _windowRect = new Rect(110f, 70f, 1020f, 680f);
        private int _tabIndex = 1; // 0=总览, 1..5=5大品类, 6=笔记本联动
        private Vector2 _scrollMain;
        private Vector2 _scrollLaptop;

        // Per-category draft settings
        private readonly Dictionary<PartCategory, PartMarket> _draftMarket = new Dictionary<PartCategory, PartMarket>();
        private readonly Dictionary<PartCategory, ArchStyle> _draftArch = new Dictionary<PartCategory, ArchStyle>();
        private readonly Dictionary<PartCategory, int> _draftTier = new Dictionary<PartCategory, int>();
        private readonly Dictionary<PartCategory, string> _draftName = new Dictionary<PartCategory, string>();

        // Inline custom rename state
        private string _renamingProductId = "";
        private string _renameBuffer = "";

        private GUIStyle _boxStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _tabBtnStyle;
        private GUIStyle _tabActiveStyle;
        private GUIStyle _labelBold;
        private GUIStyle _smallLabel;
        private GUIStyle _pillStyle;
        private Texture2D _texBg;
        private Texture2D _texCard;
        private Texture2D _texActive;
        private Texture2D _texBtn;
        private bool _stylesReady;

        private static readonly string[] TabNames = new[]
        {
            "总览与生态", "CPU 处理器", "内存 RAM", "硬盘存储", "显示屏幕", "电池模块", "笔记本联动装配"
        };

        public HardwareSuiteUI()
        {
            for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
            {
                var c = HardwareSuiteState.AllCategories[i];
                _draftMarket[c] = PartMarket.Consumer;
                _draftArch[c] = ArchStyle.Balanced;
                _draftTier[c] = 3;
                _draftName[c] = "";
            }
        }

        private Texture2D MakeTex(Color col)
        {
            var t = new Texture2D(2, 2);
            var cols = new[] { col, col, col, col };
            t.SetPixels(cols);
            t.Apply();
            return t;
        }

        private void EnsureStyles()
        {
            if (_stylesReady) return;
            _stylesReady = true;

            _texBg = MakeTex(new Color(0.11f, 0.13f, 0.17f, 0.96f));
            _texCard = MakeTex(new Color(0.16f, 0.19f, 0.25f, 0.96f));
            _texActive = MakeTex(new Color(0.18f, 0.45f, 0.72f, 1.0f));
            _texBtn = MakeTex(new Color(0.24f, 0.28f, 0.35f, 1.0f));

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = _texCard;
            _boxStyle.padding = new RectOffset(10, 10, 8, 8);
            _boxStyle.margin = new RectOffset(4, 4, 4, 4);

            _headerStyle = new GUIStyle(GUI.skin.label);
            _headerStyle.fontSize = 15;
            _headerStyle.fontStyle = FontStyle.Bold;
            _headerStyle.normal.textColor = new Color(0.85f, 0.93f, 1f);

            _labelBold = new GUIStyle(GUI.skin.label);
            _labelBold.fontStyle = FontStyle.Bold;
            _labelBold.richText = true;
            _labelBold.normal.textColor = Color.white;

            _smallLabel = new GUIStyle(GUI.skin.label);
            _smallLabel.fontSize = 12;
            _smallLabel.richText = true;
            _smallLabel.wordWrap = true;
            _smallLabel.normal.textColor = new Color(0.84f, 0.88f, 0.93f);

            _tabBtnStyle = new GUIStyle(GUI.skin.button);
            _tabBtnStyle.normal.background = _texBtn;
            _tabBtnStyle.normal.textColor = new Color(0.88f, 0.90f, 0.94f);
            _tabBtnStyle.fontSize = 13;

            _tabActiveStyle = new GUIStyle(GUI.skin.button);
            _tabActiveStyle.normal.background = _texActive;
            _tabActiveStyle.normal.textColor = Color.white;
            _tabActiveStyle.fontStyle = FontStyle.Bold;
            _tabActiveStyle.fontSize = 13;

            _pillStyle = new GUIStyle(GUI.skin.button);
            _pillStyle.normal.background = _texActive;
            _pillStyle.normal.textColor = Color.white;
            _pillStyle.fontStyle = FontStyle.Bold;
            _pillStyle.fontSize = 12;
        }

        public void Draw(HardwareSuitePlugin plugin)
        {
            if (plugin == null || !plugin.IsGameReady) return;
            EnsureStyles();

            if (plugin.ShowCornerButton)
            {
                float x = Screen.width - 172f;
                float y = 112f;
                string btnText = plugin.WindowOpen ? HardwareText.Get("硬件全家桶 [关闭]") : HardwareText.Get("硬件全家桶 (") + plugin.HotkeyLabel + ")";
                if (GUI.Button(new Rect(x, y, 160f, 28f), btnText, _pillStyle))
                {
                    plugin.WindowOpen = !plugin.WindowOpen;
                }
            }

            if (!plugin.WindowOpen) return;

            var winStyle = new GUIStyle(GUI.skin.window);
            winStyle.normal.background = _texBg;
            winStyle.onNormal.background = _texBg;
            winStyle.normal.textColor = Color.white;
            winStyle.fontSize = 14;
            winStyle.fontStyle = FontStyle.Bold;

            _windowRect.width = Mathf.Min(1040f, Screen.width - 40f);
            _windowRect.height = Mathf.Min(700f, Screen.height - 40f);
            _windowRect.x = Mathf.Clamp(_windowRect.x, 10f, Mathf.Max(10f, Screen.width - _windowRect.width - 10f));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 10f, Mathf.Max(10f, Screen.height - _windowRect.height - 10f));

            _windowRect = GUI.Window(74921, _windowRect, id => DrawWindowContents(plugin),
                HardwareText.Get("硬件全家桶研发中心 · CPU / 内存 / 硬盘 / 屏幕 / 电池（") + plugin.HotkeyLabel + HardwareText.Get(" 开关）"), winStyle);
        }

        private void DrawWindowContents(HardwareSuitePlugin plugin)
        {
            var main = plugin.Main;
            var state = plugin.State;

            // Top bar: tabs + close
            GUILayout.BeginHorizontal();
            for (int i = 0; i < TabNames.Length; i++)
            {
                if (GUILayout.Button(HardwareText.Get(TabNames[i]), _tabIndex == i ? _tabActiveStyle : _tabBtnStyle, GUILayout.Height(30f)))
                {
                    _tabIndex = i;
                }
            }
            if (GUILayout.Button("✕", _tabBtnStyle, GUILayout.Width(32f), GUILayout.Height(30f)))
            {
                plugin.WindowOpen = false;
            }
            GUILayout.EndHorizontal();

            // Status / notice bar
            GUILayout.BeginHorizontal(_boxStyle);
            float ecoPct = HardwareBusiness.TotalPcGameEcosystemBonus(state) * 100f;
            GUILayout.Label(string.Format(HardwareText.Get("<b>当前年份：</b>{0}年 {1}月 第{2}周  |  <b>公司资金：</b><color=#7CE89B>{3}</color>  |  <b>PC游戏生态加成：</b><color=#7CC4FF>+{4:0.0}%</color>"),
                main.year, main.month, main.week, main.GetMoney(main.money, true), ecoPct), _smallLabel);
            GUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(plugin.StatusMessage))
            {
                GUILayout.BeginHorizontal(_boxStyle);
                GUILayout.Label("<color=#FFD166>▶ " + plugin.StatusMessage + "</color>", _smallLabel);
                if (GUILayout.Button(HardwareText.Get("清除"), GUILayout.Width(48f))) plugin.StatusMessage = "";
                GUILayout.EndHorizontal();
            }

            if (_tabIndex == 0)
            {
                DrawOverviewTab(main, state);
            }
            else if (_tabIndex >= 1 && _tabIndex <= 5)
            {
                PartCategory cat = HardwareSuiteState.AllCategories[_tabIndex - 1];
                DrawCategoryTab(plugin, main, state, cat);
            }
            else
            {
                DrawLaptopLinkTab(plugin, main, state);
            }

            GUI.DragWindow(new Rect(0f, 0f, 10000f, 26f));
        }

        private void DrawOverviewTab(mainScript main, HardwareSuiteState state)
        {
            _scrollMain = GUILayout.BeginScrollView(_scrollMain);

            long sumRev = 0, sumCost = 0, sumUnits = 0, sumLastRev = 0;
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label(HardwareText.Get("五大自研配件经营总览"), _headerStyle);
            GUILayout.Space(4f);

            GUILayout.BeginHorizontal();
            GUILayout.Label(HardwareText.Get("<b>品类</b>"), _smallLabel, GUILayout.Width(110f));
            GUILayout.Label(HardwareText.Get("<b>产能等级</b>"), _smallLabel, GUILayout.Width(90f));
            GUILayout.Label(HardwareText.Get("<b>产品数</b>"), _smallLabel, GUILayout.Width(70f));
            GUILayout.Label(HardwareText.Get("<b>品牌声望</b>"), _smallLabel, GUILayout.Width(85f));
            GUILayout.Label(HardwareText.Get("<b>累计装机量</b>"), _smallLabel, GUILayout.Width(120f));
            GUILayout.Label(HardwareText.Get("<b>总营收</b>"), _smallLabel, GUILayout.Width(140f));
            GUILayout.Label(HardwareText.Get("<b>总投入</b>"), _smallLabel, GUILayout.Width(140f));
            GUILayout.Label(HardwareText.Get("<b>净收益</b>"), _smallLabel, GUILayout.Width(140f));
            GUILayout.EndHorizontal();

            for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
            {
                var cat = HardwareSuiteState.AllCategories[i];
                var st = state.GetCategory(cat);
                long profit = st.totalRevenue - st.totalCost;
                sumRev += st.totalRevenue;
                sumCost += st.totalCost;
                sumUnits += st.lifetimeSales;
                sumLastRev += st.lastWeekRevenue;

                GUILayout.BeginHorizontal();
                if (GUILayout.Button(HardwareCatalog.CategoryName(cat), GUILayout.Width(106f))) _tabIndex = i + 1;
                GUILayout.Label("Lv." + st.capacityLevel, _smallLabel, GUILayout.Width(90f));
                GUILayout.Label(st.products.Count + " / " + HardwareBusiness.MaxProductsPerCategory, _smallLabel, GUILayout.Width(70f));
                GUILayout.Label((st.brandReputation * 100f).ToString("0") + "%", _smallLabel, GUILayout.Width(85f));
                GUILayout.Label(st.lifetimeSales.ToString("N0"), _smallLabel, GUILayout.Width(120f));
                GUILayout.Label(main.GetMoney(st.totalRevenue, true), _smallLabel, GUILayout.Width(140f));
                GUILayout.Label(main.GetMoney(st.totalCost, true), _smallLabel, GUILayout.Width(140f));
                string pCol = profit >= 0 ? "#7CE89B" : "#FF8A80";
                GUILayout.Label("<color=" + pCol + ">" + main.GetMoney(profit, true) + "</color>", _smallLabel, GUILayout.Width(140f));
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8f);
            long totalProfit = sumRev - sumCost;
            GUILayout.Label(string.Format(HardwareText.Get("<b>全家桶合计：</b>累计出货/装机 <b>{0:N0}</b> 件  |  上周总营收 <b>{1}</b>  |  累计净利润 <color={2}><b>{3}</b></color>"),
                sumUnits, main.GetMoney(sumLastRev, true), totalProfit >= 0 ? "#7CE89B" : "#FF8A80", main.GetMoney(totalProfit, true)), _labelBold);
            GUILayout.EndVertical();

            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label(HardwareText.Get("玩法说明与生态联动"), _headerStyle);
            GUILayout.Label(
                HardwareText.Get("1. <b>还原显卡研发模式</b>：需要「硬件工程部」在岗技术人员推进研发；可从硬件工程部原生菜单、商业中心 Hub 或快捷键（默认 F11）打开。\n") +
                HardwareText.Get("2. <b>笔记本设计界面直接装配</b>：在原版「自研笔记本」设计页里即可直接选用自研 CPU/内存/硬盘/屏幕/电池（实时预览性能/功耗/续航/成本），立项研发自动绑定，无需再去其他窗口手动关联。\n") +
                HardwareText.Get("3. <b>无缝融入原版主机/掌机配件池</b>：自研完工的 CPU / 显卡(自动同步) / 内存 / 硬盘 / 掌机屏幕 会以原版分类图标和自定义名称自动出现在游戏原版主机研发选件列表中，与原版年份解锁硬件<b>同屏共存对比</b>（绝不屏蔽原版硬件！），且自研配件自带更低研发集成费用与更高性能上限。\n") +
                HardwareText.Get("4. <b>自定义命名与生态反哺</b>：立项前可自由命名，完工后仍可随时点击「改名」即时同步到原版主机列表；累计装机量同时反哺 PC 游戏生态（最高 +15%）。\n") +
                HardwareText.Get("5. <b>存档</b>：硬件业务状态与配件索引随当前游戏存档一起保存。"),
                _smallLabel);
            GUILayout.EndVertical();

            GUILayout.EndScrollView();
        }

        private void DrawCategoryTab(HardwareSuitePlugin plugin, mainScript main, HardwareSuiteState state, PartCategory cat)
        {
            var catSt = state.GetCategory(cat);
            int year = main.year;
            var eraRef = HardwareCatalog.BestReferenceForYear(cat, year);

            _scrollMain = GUILayout.BeginScrollView(_scrollMain);

            // ========== 1. 设计立项区 ==========
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label(HardwareText.Get("【立项研发】") + HardwareCatalog.CategoryName(cat) + HardwareText.Get("  （当代基准参考：") + HardwareText.Get(eraRef.Name) + " · " + HardwareText.Get(eraRef.SpecLabel) + "）", _headerStyle);

            PartMarket curMarket = _draftMarket[cat];
            ArchStyle curArch = _draftArch[cat];
            int curTier = _draftTier[cat];
            string curName = _draftName[cat];

            // Row 1: Market + Tier
            GUILayout.BeginHorizontal();
            GUILayout.Label(HardwareText.Get("目标市场："), _smallLabel, GUILayout.Width(72f));
            if (GUILayout.Button(HardwareCatalog.MarketName(cat, PartMarket.Consumer), curMarket == PartMarket.Consumer ? _tabActiveStyle : _tabBtnStyle, GUILayout.Width(135f)))
                _draftMarket[cat] = PartMarket.Consumer;
            if (GUILayout.Button(HardwareCatalog.MarketName(cat, PartMarket.Enterprise), curMarket == PartMarket.Enterprise ? _tabActiveStyle : _tabBtnStyle, GUILayout.Width(135f)))
                _draftMarket[cat] = PartMarket.Enterprise;

            GUILayout.Space(16f);
            GUILayout.Label(HardwareText.Get("规格档位："), _smallLabel, GUILayout.Width(72f));
            for (int t = 1; t <= 4; t++)
            {
                if (GUILayout.Button(HardwareCatalog.TierName(t), curTier == t ? _tabActiveStyle : _tabBtnStyle, GUILayout.Width(96f)))
                    _draftTier[cat] = t;
            }
            GUILayout.EndHorizontal();

            // Row 2: Architecture route
            GUILayout.BeginHorizontal();
            GUILayout.Label(HardwareText.Get("架构路线："), _smallLabel, GUILayout.Width(72f));
            for (int a = 0; a <= 2; a++)
            {
                var style = (ArchStyle)a;
                if (GUILayout.Button(HardwareCatalog.ArchName(cat, style), curArch == style ? _tabActiveStyle : _tabBtnStyle, GUILayout.Width(175f)))
                    _draftArch[cat] = style;
            }
            GUILayout.EndHorizontal();

            // Row 3: Name + Preview + Start button
            var preview = HardwareBusiness.CreateDesign(cat, _draftMarket[cat], _draftArch[cat], year, _draftTier[cat], curName);
            long resCost = HardwareBusiness.ResearchCost(preview);
            float resPts = HardwareBusiness.ResearchDevPoints(preview);
            string roomReason;
            int roomId = HardwareBusiness.FindAvailableHardwareRoom(main, state, out roomReason);
            float work = HardwareBusiness.ComputeRoomWork(main, HardwareBusiness.FindRoomById(main, roomId), out roomReason);
            int estWeeks = HardwareBusiness.EstimateResearchWeeks(resPts, work);

            GUILayout.BeginHorizontal();
            GUILayout.Label(HardwareText.Get("产品型号："), _smallLabel, GUILayout.Width(72f));
            _draftName[cat] = GUILayout.TextField(curName, 36, GUILayout.Width(210f));
            GUILayout.Label(HardwareText.Get("（留空自动命名为 ") + preview.name + "）", _smallLabel);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label(string.Format(
                HardwareText.Get("<b>预估指标：</b>性能 <color=#7CC4FF>{0:0.0}</color>（当代基准 {1:0.0}） · 功耗 <b>{2}W</b> · 能效 <b>{3:0.00}</b> · 单件成本 <b>{4}</b> · 建议售价 <b>{5}</b> · 研发费 <color=#FFD166>{6}</color>（约 {7} 周）"),
                preview.performance, eraRef.Perf, preview.powerWatts, preview.efficiency,
                main.GetMoney(preview.unitCost, true), main.GetMoney(preview.price, true),
                main.GetMoney(resCost, true), estWeeks > 0 ? estWeeks.ToString() : "—"), _smallLabel);

            if (GUILayout.Button(HardwareText.Get("立项研发"), _tabActiveStyle, GUILayout.Width(108f), GUILayout.Height(28f)))
            {
                string msg;
                var design = HardwareBusiness.CreateDesign(cat, _draftMarket[cat], _draftArch[cat], main.year, _draftTier[cat], _draftName[cat]);
                if (HardwareBusiness.StartResearch(main, state, design, out msg))
                {
                    _draftName[cat] = "";
                }
                plugin.StatusMessage = msg;
            }
            GUILayout.EndHorizontal();

            if (_draftMarket[cat] == PartMarket.Enterprise)
            {
                GUILayout.Label(HardwareText.Get("<color=#B0BEC5>提示：企业级产品单价与利润更高，但仅「消费/笔记本级」产品可用于挂载到自研笔记本。</color>"), _smallLabel);
            }
            GUILayout.EndVertical();

            // ========== 2. 产线产能栏 ==========
            int capPerWeek = HardwareBusiness.CapacityPerWeek(catSt.capacityLevel, year);
            int remainCap = Math.Max(0, capPerWeek - catSt.producedThisWeek);
            GUILayout.BeginHorizontal(_boxStyle);
            GUILayout.Label(string.Format(
                HardwareText.Get("<b>{0} 产线：</b>Lv.{1}/{2}  |  本周剩余产能 <b>{3:N0} / {4:N0}</b>  |  品牌声望 <b>{5:0}%</b>  |  上周营收 <b>{6}</b>"),
                HardwareCatalog.CategoryShort(cat), catSt.capacityLevel, HardwareBusiness.MaxCapacityLevel,
                remainCap, capPerWeek, catSt.brandReputation * 100f, main.GetMoney(catSt.lastWeekRevenue, true)), _smallLabel);

            if (catSt.capacityLevel < HardwareBusiness.MaxCapacityLevel)
            {
                long upCost = HardwareBusiness.CapacityUpgradeCost(catSt.capacityLevel, year);
                if (GUILayout.Button(HardwareText.Get("升级产能 (") + main.GetMoney(upCost, true) + ")", _tabBtnStyle, GUILayout.Width(185f)))
                {
                    string msg;
                    HardwareBusiness.UpgradeCapacity(main, state, cat, out msg);
                    plugin.StatusMessage = msg;
                }
            }
            else
            {
                GUILayout.Label(HardwareText.Get("<color=#7CE89B><b>产能已满级</b></color>"), _smallLabel, GUILayout.Width(90f));
            }
            GUILayout.EndHorizontal();

            // ========== 3. 产品列表 ==========
            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label(HardwareText.Get("已立项 / 在售产品列表（") + catSt.products.Count + " / " + HardwareBusiness.MaxProductsPerCategory + "）", _headerStyle);

            if (catSt.products.Count == 0)
            {
                GUILayout.Label(HardwareText.Get("暂无该品类自研产品，请在上方立项研发第一款产品。"), _smallLabel);
            }
            else
            {
                for (int i = 0; i < catSt.products.Count; i++)
                {
                    var p = catSt.products[i];
                    if (p == null || p.design == null) continue;
                    DrawProductRow(plugin, main, state, catSt, p, remainCap);
                }
            }
            GUILayout.EndVertical();

            GUILayout.EndScrollView();
        }

        private void DrawProductRow(HardwareSuitePlugin plugin, mainScript main, HardwareSuiteState state, CategoryState catSt, HardwareProduct p, int remainCap)
        {
            GUILayout.BeginVertical(_boxStyle);
            float effPerf = HardwareBusiness.EffectivePerformance(p);
            int effPow = HardwareBusiness.EffectivePowerWatts(p);

            string statusTag;
            if (p.researchWeeksLeft > 0)
            {
                float pct = p.devPointsTotal > 0 ? Mathf.Clamp01(p.devPointsDone / p.devPointsTotal) * 100f : 0f;
                statusTag = string.Format(HardwareText.Get("<color=#FFD166>[研发中 {0:0}% · 约剩 {1} 周{2}]</color>"),
                    pct, p.researchWeeksLeft, string.IsNullOrEmpty(p.pauseReason) ? "" : (" · " + HardwareText.Get(p.pauseReason)));
            }
            else if (p.discontinued)
            {
                statusTag = HardwareText.Get("<color=#9E9E9E>[已停产]</color>");
            }
            else
            {
                string extra = "";
                if (p.refreshWeeksLeft > 0) extra += HardwareText.Get(" · 改款剩") + p.refreshWeeksLeft + HardwareText.Get("周");
                else if (p.refreshed) extra += HardwareText.Get(" · Super改款");
                if (p.firmwareOptimized) extra += HardwareText.Get(" · 固件已优");
                statusTag = HardwareText.Get("<color=#7CE89B>[在售") + extra + "]</color>";
            }

            GUILayout.BeginHorizontal();
            if (_renamingProductId == p.id)
            {
                GUILayout.Label(HardwareText.Get("新名称："), _smallLabel, GUILayout.Width(54f));
                _renameBuffer = GUILayout.TextField(_renameBuffer ?? "", 36, GUILayout.Width(220f));
                if (GUILayout.Button(HardwareText.Get("保存改名"), _tabActiveStyle, GUILayout.Width(76f)))
                {
                    string trimmed = (_renameBuffer ?? "").Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        p.design.name = trimmed;
                        NativeHardwareInjector.SyncAll();
                        plugin.StatusMessage = HardwareText.Get("已重命名为「") + trimmed + HardwareText.Get("」，原版主机/笔记本选件名已同步更新。");
                    }
                    _renamingProductId = "";
                }
                if (GUILayout.Button(HardwareText.Get("取消"), GUILayout.Width(48f)))
                {
                    _renamingProductId = "";
                }
            }
            else
            {
                string consoleBadge = "";
                if (p.researchWeeksLeft == 0 && NativeHardwareInjector.CategorySupportsVanillaConsole(p.design.category))
                {
                    var inj = NativeHardwareInjector.GetInjectInfo(p.id);
                    if (inj != null)
                        consoleBadge = string.Format(HardwareText.Get(" <color=#7CC4FF>[原版主机池·Tech {0}/性能 {1}]</color>"), inj.TechLevel, inj.Performance);
                    else
                        consoleBadge = HardwareText.Get(" <color=#7CC4FF>[原版主机池可用]</color>");
                }

                GUILayout.Label(string.Format("<b>{0}</b> ({1} · {2} · {3}) {4}{5}",
                    p.design.name, p.design.year, HardwareCatalog.MarketName(p.design.category, p.design.market),
                    HardwareCatalog.TierName(p.design.tier), statusTag, consoleBadge), _labelBold);

                if (GUILayout.Button(HardwareText.Get("改名"), GUILayout.Width(48f)))
                {
                    _renamingProductId = p.id;
                    _renameBuffer = p.design.name ?? "";
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.Label(string.Format(
                HardwareText.Get("有效性能 <b>{0:0.0}</b>  ·  功耗 <b>{1}W</b>  ·  成本 <b>{2}</b>  ·  售价 <b>{3}</b>  ·  库存 <color=#7CC4FF><b>{4:N0}</b></color>  ·  上周销量 <b>{5:N0}</b>  ·  累计出货 <b>{6:N0}</b>  ·  累计营收 <b>{7}</b>"),
                effPerf, effPow, main.GetMoney(p.design.unitCost, true), main.GetMoney(p.design.price, true),
                p.stock, p.lastWeekSales, p.unitsSold, main.GetMoney(p.revenue, true)), _smallLabel);

            GUILayout.BeginHorizontal();
            if (p.researchWeeksLeft > 0)
            {
                if (GUILayout.Button(HardwareText.Get("取消研发 (退50%)"), GUILayout.Width(130f)))
                {
                    string msg;
                    HardwareBusiness.CancelResearch(main, state, p, out msg);
                    plugin.StatusMessage = msg;
                }
            }
            else
            {
                if (!p.discontinued)
                {
                    // Production buttons
                    if (GUILayout.Button(HardwareText.Get("+5千"), GUILayout.Width(52f))) { string m; HardwareBusiness.Produce(main, state, p, 5000, out m); plugin.StatusMessage = m; }
                    if (GUILayout.Button(HardwareText.Get("+2万"), GUILayout.Width(52f))) { string m; HardwareBusiness.Produce(main, state, p, 20000, out m); plugin.StatusMessage = m; }
                    if (GUILayout.Button(HardwareText.Get("+10万"), GUILayout.Width(58f))) { string m; HardwareBusiness.Produce(main, state, p, 100000, out m); plugin.StatusMessage = m; }
                    if (GUILayout.Button(HardwareText.Get("拉满产能"), GUILayout.Width(72f))) { string m; HardwareBusiness.Produce(main, state, p, Math.Max(1, remainCap), out m); plugin.StatusMessage = m; }

                    bool newAuto = GUILayout.Toggle(p.autoProduce, HardwareText.Get("自动补货"), GUILayout.Width(74f));
                    p.autoProduce = newAuto;

                    GUILayout.Space(8f);
                    // Price buttons
                    if (GUILayout.Button(HardwareText.Get("降价10%"), GUILayout.Width(64f)))
                        p.design.price = Math.Max(p.design.unitCost + 5L, (long)Math.Round(p.design.price * 0.90));
                    if (GUILayout.Button(HardwareText.Get("涨价10%"), GUILayout.Width(64f)))
                        p.design.price = Math.Min(99999L, (long)Math.Round(p.design.price * 1.10));

                    GUILayout.Space(8f);
                    if (!p.refreshed && p.refreshWeeksLeft == 0)
                    {
                        if (GUILayout.Button(HardwareText.Get("Super改款(+6%)"), GUILayout.Width(105f)))
                        {
                            string m; HardwareBusiness.StartRefresh(main, state, p, out m); plugin.StatusMessage = m;
                        }
                    }
                    if (!p.firmwareOptimized)
                    {
                        if (GUILayout.Button(HardwareText.Get("固件优化(+3%)"), GUILayout.Width(102f)))
                        {
                            string m;
                            if (HardwareBusiness.OptimizeFirmware(main, state, p, out m))
                                NativeHardwareInjector.SyncAll();
                            plugin.StatusMessage = m;
                        }
                    }
                    if (GUILayout.Button(HardwareText.Get("停产"), GUILayout.Width(48f)))
                    {
                        p.discontinued = true;
                        p.autoProduce = false;
                        plugin.StatusMessage = HardwareText.Get("已停产「") + p.design.name + "」";
                    }
                }
                else
                {
                    if (GUILayout.Button(HardwareText.Get("恢复发售"), GUILayout.Width(80f)))
                    {
                        p.discontinued = false;
                        NativeHardwareInjector.SyncAll();
                        plugin.StatusMessage = HardwareText.Get("已恢复发售「") + p.design.name + "」";
                    }
                    if (GUILayout.Button(HardwareText.Get("归档删除"), GUILayout.Width(80f)))
                    {
                        NativeHardwareInjector.HideArchivedSlot(p.nativeHardwareId);
                        catSt.products.Remove(p);
                        plugin.StatusMessage = HardwareText.Get("已归档移除「") + p.design.name + "」";
                    }
                }
            }
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
        }

        private void DrawLaptopLinkTab(HardwareSuitePlugin plugin, mainScript main, HardwareSuiteState state)
        {
            _scrollLaptop = GUILayout.BeginScrollView(_scrollLaptop);

            GUILayout.BeginVertical(_boxStyle);
            GUILayout.Label(HardwareText.Get("自研配件 × 自研笔记本 深度联动装配中心"), _headerStyle);
            GUILayout.Label(
                HardwareText.Get("在这里可以把你自研的 <b>CPU / 内存 / 硬盘 / 屏幕 / 电池</b>（消费/笔记本级且已研发完成）直接装配到你的自研笔记本上（与原有自研 GPU 完美共存！）。\n") +
                HardwareText.Get("装配后立即生效：<b>提升笔记本综合性能与原生平台等级 + 替换功耗与续航 + 免除对应配件外购 BOM 费用</b>，出货时自动消耗本仓库库存（缺货部分自动按外购价补齐，不会卡死生产）。"),
                _smallLabel);
            GUILayout.EndVertical();

            if (!LaptopBridge.Available)
            {
                GUILayout.BeginVertical(_boxStyle);
                GUILayout.Label(HardwareText.Get("<color=#FF8A80>未检测到 MGT2_LaptopBiz 插件，笔记本联动不可用。</color>"), _smallLabel);
                GUILayout.EndVertical();
                GUILayout.EndScrollView();
                return;
            }

            var laptops = LaptopBridge.GetPlayerLaptops();
            if (laptops.Count == 0)
            {
                GUILayout.BeginVertical(_boxStyle);
                GUILayout.Label(HardwareText.Get("你还没有研发任何笔记本电脑。先按 <b>F9</b> 打开笔记本业务立项/发售一台笔记本后，即可在这里装配全家桶自研配件！"), _smallLabel);
                GUILayout.EndVertical();
                GUILayout.EndScrollView();
                return;
            }

            for (int i = 0; i < laptops.Count; i++)
            {
                var lap = laptops[i];
                var lk = state.GetLaptopLinks(lap.LaptopId, true);
                lk.laptopName = lap.Name;

                GUILayout.BeginVertical(_boxStyle);
                string lapStatus = lap.DevelopmentPending ? HardwareText.Get("<color=#FFD166>[研发中]</color>")
                    : lap.Discontinued ? HardwareText.Get("<color=#9E9E9E>[已停产]</color>")
                    : HardwareText.Get("<color=#7CE89B>[在售]</color>");

                float tf = Mathf.Clamp(lap.ThermalLimit / Mathf.Max(1f, lap.PowerDraw), 0.35f, 1f);
                string gpuInfo = string.IsNullOrEmpty(lap.LinkedGpuName) ? HardwareText.Get("原厂GPU") : (HardwareText.Get("自研GPU:") + lap.LinkedGpuName);
                int bomSaved = Math.Max(0, lap.BomCost - lap.AssemblyCashCost);

                GUILayout.Label(string.Format(
                    HardwareText.Get("<b>{0}</b> ({1}年) {2}  |  当前综合性能 <color=#7CC4FF><b>{3:0.0}</b></color>  |  功耗 <b>{4:0}W / {5:0}W</b>（散热 {6:0}%）  |  续航 <b>{7:0.0}h</b>  |  组装现金BOM <b>${8}</b>（已省 <color=#7CE89B>${9}</color>）  |  {10}"),
                    lap.Name, lap.DesignYear, lapStatus, lap.Perf, lap.PowerDraw, lap.ThermalLimit, tf * 100f,
                    lap.BatteryHours, lap.AssemblyCashCost, bomSaved, gpuInfo), _smallLabel);

                GUILayout.Space(4f);
                for (int c = 0; c < HardwareSuiteState.AllCategories.Length; c++)
                {
                    var cat = HardwareSuiteState.AllCategories[c];
                    var candidates = GetEligibleProductsForLaptop(state, cat, main.year);
                    string curId = lk.Get(cat);
                    var curProd = state.FindProduct(cat, curId);

                    GUILayout.BeginHorizontal();
                    GUILayout.Label("<b>" + HardwareCatalog.CategoryShort(cat) + "：</b>", _smallLabel, GUILayout.Width(52f));

                    string curLabel = curProd != null
                        ? string.Format(HardwareText.Get("{0}（性能{1:0.0} · {2}W · 库存{3:N0}）"), curProd.design.name, HardwareBusiness.EffectivePerformance(curProd), HardwareBusiness.EffectivePowerWatts(curProd), curProd.stock)
                        : HardwareText.Get("原厂外购件（未挂载自研）");
                    GUILayout.Label(curProd != null ? "<color=#7CE89B>" + curLabel + "</color>" : curLabel, _smallLabel, GUILayout.Width(420f));

                    if (candidates.Count == 0)
                    {
                        GUILayout.Label(HardwareText.Get("<color=#9E9E9E>暂无可用自研") + HardwareCatalog.CategoryShort(cat) + HardwareText.Get("（需消费级且已研发完成）</color>"), _smallLabel);
                    }
                    else
                    {
                        if (GUILayout.Button(HardwareText.Get("切换自研型号 (") + candidates.Count + HardwareText.Get("款可选)"), _tabBtnStyle, GUILayout.Width(190f)))
                        {
                            int curIdx = -1;
                            for (int k = 0; k < candidates.Count; k++)
                            {
                                if (candidates[k].id == curId) { curIdx = k; break; }
                            }
                            int nextIdx = curIdx + 1;
                            if (nextIdx >= candidates.Count)
                            {
                                lk.Set(cat, "");
                                plugin.StatusMessage = HardwareText.Get("已将「") + lap.Name + HardwareText.Get("」的 ") + HardwareCatalog.CategoryShort(cat) + HardwareText.Get(" 恢复为原厂外购件");
                            }
                            else
                            {
                                var chosen = candidates[nextIdx];
                                lk.Set(cat, chosen.id);
                                plugin.StatusMessage = HardwareText.Get("已将自研「") + chosen.design.name + HardwareText.Get("」装配到「") + lap.Name + "」！";
                            }
                        }
                        if (curProd != null && GUILayout.Button(HardwareText.Get("卸下"), GUILayout.Width(52f)))
                        {
                            lk.Set(cat, "");
                            plugin.StatusMessage = HardwareText.Get("已卸下「") + lap.Name + HardwareText.Get("」的自研 ") + HardwareCatalog.CategoryShort(cat);
                        }
                    }
                    GUILayout.EndHorizontal();
                }

                GUILayout.EndVertical();
            }

            GUILayout.EndScrollView();
        }

        private static List<HardwareProduct> GetEligibleProductsForLaptop(HardwareSuiteState state, PartCategory cat, int year)
        {
            var res = new List<HardwareProduct>();
            var st = state.GetCategory(cat);
            for (int i = 0; i < st.products.Count; i++)
            {
                var p = st.products[i];
                if (HardwareBusiness.IsEligibleForLaptop(p, year))
                    res.Add(p);
            }
            return res;
        }
    }
}
