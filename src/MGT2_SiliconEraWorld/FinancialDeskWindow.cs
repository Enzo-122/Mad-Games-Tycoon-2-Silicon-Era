using System.Collections.Generic;
using HarmonyLib;
using MiyoStockMarket;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SiliconEra.UI;
using Desk = Mgt2SiliconEraWorld.FinancialResearchDesk;

namespace Mgt2SiliconEraWorld
{
    internal static class FinancialDeskWindow
    {
        private static readonly Color Surface = new Color32(236,239,243,255);
        private static readonly Color Ink = new Color32(31,48,65,255);
        private static readonly Color Blue = new Color32(34,107,174,255);
        private static readonly Color Green = new Color32(19,112,78,255);
        private static readonly Color Red = new Color32(177,55,49,255);
        private static readonly Color Gray = new Color32(75,97,116,255);
        private static readonly Color Light = new Color32(215,229,240,255);
        private static readonly string[] Teams = {"尚未设立","市场情报组","量化投研部","AI 首席投研团队"};
        private static readonly string[] Drivers = {"近期动量","销售与硬件动能","新作上市","偏离估值基准","大盘趋势","经营承压","偏离近期均价","偏离年初股价"};
        private static readonly string[] Risks = {"正常波动","波动较大","估值偏高","经营风险"};
        private static GameObject _root;
        private static Text _team, _stats, _price, _footer, _buy, _empty, _issue;
        private static Button _upgrade;
        private static readonly Text[,] Cells = new Text[10,7];
        private static readonly GameObject[] Rows = new GameObject[10];
        private static readonly string[] Sectors={"巨头蓝筹","中盘成长","小盘异动"};
        private static readonly List<StockCompany> Ranked=new List<StockCompany>();
        private static readonly List<int> Matches=new List<int>();
        private static readonly Button[] WatchButtons=new Button[10];
        private static readonly Text[] WatchLabels=new Text[10];
        private static readonly int[] RowIds=new int[10];
        private static Button _previous,_nextPage;
        private static Text _pager, _watchCounter, _weeklyText, _allText;
        private static InputField _search;
        private static int _mode,_page;
        private static bool _requested, _restore, _confirm, _pendingReturn;
        private static string _caption;
        private static readonly int[] SplitOptions = { 2, 3, 5, 10, -2, -5, -10 };
        private static readonly Button[] SplitButtons = new Button[SplitOptions.Length];
        private static Text _splitPreview, _splitAction, _splitStatus;
        private static Button _splitExecute;
        private static int _splitFactor = 2;
        private static bool _splitConfirm;
        private static float _nextSplitRefresh;
        private static string _splitResult;
        internal static bool IsOpen { get { return _root != null && _root.activeInHierarchy; } }

        internal static void Install(Harmony h)
        {
            h.Patch(AccessTools.Method(typeof(StockMarketUI),"DrawWindow"),
                postfix:new HarmonyMethod(typeof(FinancialDeskWindow),"StockButton"));
            var language = AccessTools.TypeByName("Mgt2Localization.LocalizationEngine");
            if (language != null)
                h.Patch(AccessTools.Method(language, "SetLanguage"),postfix:new HarmonyMethod(typeof(FinancialDeskWindow),"ChangeLanguage"));
        }

        private static void ChangeLanguage()
        {
            _caption = null;
            _valueKey=long.MinValue;
            if (_root != null)
            {
                bool opened = IsOpen;
                _root.SetActive(false);
                Object.Destroy(_root);
                _root = null;
                if (opened) { Build(); Refresh(""); }
            }
        }

        private static string T(string s) { return NativeOptimizationWindow.TranslateForBridge(s); }
        private static void StockButton(StockMarketUI __instance, Rect ___windowRect)
        {
            if (!__instance.IsVisible || __instance.showTradingWindow || __instance.showEquityWindow
                || __instance.showEventWindow || ___windowRect.width < 1100f) return;
            if (_caption == null) _caption = T("股市投研");
            // Leave the right-hand trading-calendar strip clear on compact F8 windows.
            float width = Mathf.Clamp(___windowRect.width - 1090f, 100f, 138f);
            float x = Mathf.Clamp(___windowRect.width - 805f - width, 222f, 338f);
            if (GUI.Button(new Rect(x,14,Mathf.Min(width, ___windowRect.width - 790f - x),36),_caption)) _requested = true;
        }

        internal static void Tick()
        {
            if (_pendingReturn)
            {
                _pendingReturn = false;
                if (StockMarketUI.Instance != null) StockMarketUI.Instance.ToggleVisibility(true);
            }
            if (IsOpen && Time.unscaledTime >= _nextSplitRefresh) RefreshSplit();
            if (!_requested) return;
            _requested = false;
            Open();
        }

        internal static void Open()
        {
            var main = SiliconEraWorldPlugin.GetMainCached();
            if (main == null || !main.officeLoaded || !NativeWorldHubWindow.EnsureThemeReady()) return;
            var stock = StockMarketUI.Instance;
            if (stock != null && stock.IsVisible)
            {
                if (stock.showTradingWindow || stock.showEquityWindow || stock.showEventWindow) return;
                stock.ToggleVisibility(false);
                _restore = true;
            }
            else if (!SiliconEraDockAndHubBridge.IsInActiveGameplay(main)) return;
            if (_root == null) Build();
            ForbesRankingWindow.Close();
            NativeWorldHubWindow.Close();
            NativeOptimizationWindow.Close();
            NextGenResearchWindow.Close();
            SiliconEraDockAndHubBridge.CloseQuickMenu();
            _root.transform.SetAsLastSibling();
            _valueKey=long.MinValue;
            _root.SetActive(true);
            WorldWindowDragHandle.FitAndClamp((RectTransform)_root.transform);
            _confirm = false;
            _splitConfirm = false; _splitResult = null;
            RefreshSplit();
            Refresh("");
        }

        internal static void Close()
        {
            if (_root != null)
            {
                var es = EventSystem.current;
                if (es != null && es.currentSelectedGameObject != null &&
                    es.currentSelectedGameObject.transform.IsChildOf(_root.transform)) es.SetSelectedGameObject(null);
                _root.SetActive(false);
                Ranked.Clear(); Matches.Clear();
            }
            if (_restore && StockMarketUI.Instance != null)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) _pendingReturn = true;
                else StockMarketUI.Instance.ToggleVisibility(true);
            }
            _restore = false;
        }

        internal static void ResetUiState()
        {
            _mode=_page=0;
            _splitFactor = 2; _splitConfirm = false; _splitResult = null;
            Ranked.Clear(); Matches.Clear();
            _weeklyText=_allText=null;
            _previous=_nextPage=null;
            _search=null; _pager=_watchCounter=null;
            System.Array.Clear(WatchButtons,0,10);
            System.Array.Clear(WatchLabels,0,10);
            _requested = _restore = _confirm = _pendingReturn = false;
            _caption = null;
            _valueKey=long.MinValue;
            Close();
            if (_root != null) Object.Destroy(_root);
            _root = null;
            _team = _stats = _price = _footer = _buy = _empty = _issue = null;
            _upgrade = null;
            System.Array.Clear(Cells,0,Cells.Length);
            System.Array.Clear(Rows,0,Rows.Length);
        }

        private static void Buy()
        {
            var m = SiliconEraWorldPlugin.GetMainCached();
            if (m == null || m.multiplayer || Desk.Level >= 3) return;
            if (!_confirm)
            {
                _confirm = true;
                _valueKey=long.MinValue;
                _buy.text = T("确认投入") + "  $" + Desk.Cost(m.year,Desk.Level+1,false,false).ToString("N0");
                return;
            }
            Refresh(Desk.Upgrade(m));
        }

        private static long _valueKey=long.MinValue;
        internal static void Refresh(string status)
        {
            if (!IsOpen) return;
            var m = SiliconEraWorldPlugin.GetMainCached();
            if (m == null) return;
            _confirm = false;
            int lvl = Desk.Level;
            bool compute = Desk.HasCompute();
            long key=unchecked((((((UiPool.LanguageKey*31L+m.year)*31+lvl)*31+Desk.Published)*31+Desk.Processed)*31+Desk.LastBill)*31+Desk.Hits);
            key=unchecked((key*31+(compute?1:0)+(m.multiplayer?2:0)+(Desk.Paused?4:0))*31+(status??"").GetHashCode());
            if (_valueKey==key)return;
            _valueKey=key;
            int next = Mathf.Min(3,lvl+1);
            _team.text = "Lv." + lvl + "    " + T(Teams[lvl]) + (compute && lvl==3 ? "    /    " + T("自有算力加持") : "");
            _price.text = T("每周维护") + "   $" + Desk.Cost(m.year,lvl,true,compute).ToString("N0") +
                (lvl < 3 ? "     /     " + T("下一级") + "   $" + Desk.Cost(m.year,next,true,compute).ToString("N0") : "    /    " + T("本周实付") + "   $" + Desk.LastBill.ToString("N0"));
            _upgrade.interactable = !m.multiplayer && lvl < 3;
            _buy.text = m.multiplayer ? T("联机模式只读") : lvl >= 3 ? T("已达最高等级") :
                T(lvl==0 ? "设立部门" : "升级部门") + "   $" + Desk.Cost(m.year,next,false,false).ToString("N0");
            _stats.text = lvl == 3 ? T("历史命中率") + "    " +
                (Desk.Trials == 0 ? "—" : (100.0*Desk.Hits/Desk.Trials).ToString("0.0")+"%") +
                "   (" + Desk.Hits + "/" + Desk.Trials + ")      " + T("上期命中") + "   " + Desk.LastHits + "/" + Desk.LastTrials +
                "     " + T("平盘或缺报") + "   " + Desk.Skipped +
                "     * " + T("重点信号") + "   " + Desk.FocusHits + "/" + Desk.FocusTrials :
                T("量化组解锁风险提示，AI 团队解锁历史命中率");
            _issue.text = lvl==0 ? T("首期周报包含在设立费内") :
                T("方向目标") + "   " + (Desk.Targets[lvl]+(lvl==3 && compute ? 4 : 0)) + "%   /   " +
                (Desk.Report.Count == 0 ? T("等待行情更新") : T("本期标的") + "   " + Desk.Report.Count);
            _empty.gameObject.SetActive(Desk.Report.Count==0);
            _empty.text = lvl==0 ? T("设立部门后，每个交易周跟踪公司动向。") + "\n\n" +
                "Lv.1    " + T(Teams[1]) + "    /    5    /    ~55%\n" +
                "Lv.2    " + T(Teams[2]) + "    /    8    /    ~65%\n" +
                "Lv.3    " + T(Teams[3]) + "    /    10    /    ~72%\n\n" +
                T("自有算力可为三级部门增加 4 个百分点的目标准度，维护费减免 20%。") :
                T(Desk.Paused ? "资金不足，已暂停本期研报" : "等待行情更新");
            _footer.text = m.multiplayer ? T("联机模式只读") : !string.IsNullOrEmpty(status) ? T(status) :
                T(Desk.Paused ? "资金不足，已暂停本期研报" : "预测仅供参考。按下期实际涨跌计分，平盘与缺报不计入命中率。");
            BindRows(m);
        }

        private static void Navigate(int mode,int page)
        {
            _mode=mode; _page=Mathf.Max(0,page);
            _valueKey=long.MinValue;
            Refresh("");
        }

        private static string Firm(StockCompany c)
        {
            return c.Script!=null && !string.IsNullOrEmpty(c.Script.name_EN)?c.Script.name_EN:c.Name??"";
        }

        private static Desk.Pick Rating(int id)
        {
            foreach(var p in Desk.Report) if (p.Id==id) return p;
            foreach(var p in Desk.Tracking) if (p.Id==id) return p;
            return null;
        }

        private static void BindRows(mainScript m)
        {
            var manager=StockMarketManager.Instance;
            Ranked.Clear();
            if(manager!=null && manager.Companies!=null)
                foreach(var c in manager.Companies) if(Desk.Eligible(c)) Ranked.Add(c);
            Ranked.Sort(Desk.ByCapital);
            Matches.Clear();
            bool browse=_mode==2;
            if(!browse && _search.text.Length>0)_search.SetTextWithoutNotify("");
            _weeklyText.color=_mode==0?Blue:Ink;
            _watchCounter.color=_mode==1?Blue:Ink;
            _allText.color=_mode==2?Blue:Ink;
            string query=_search.text.Trim();
            if(browse)
                for(int i=0;i<Ranked.Count;i++)
                {
                    var c=Ranked[i];
                    if(query.Length==0 || Firm(c).IndexOf(query,System.StringComparison.OrdinalIgnoreCase)>=0 ||
                        (c.Name??"").IndexOf(query,System.StringComparison.OrdinalIgnoreCase)>=0 || c.ID.ToString()==query)
                        Matches.Add(i);
                }
            int count=browse?Matches.Count:_mode==1?Desk.Watch.Count:Desk.Report.Count;
            int pages=Mathf.Max(1,(count+9)/10);
            _page=Mathf.Min(_page,pages-1);
            _pager.text=(_page+1)+" / "+pages;
            _watchCounter.text=T("自选追踪")+"  "+Desk.Watch.Count+"/"+Desk.WatchLimit;
            _previous.interactable=browse&&_page>0;
            _nextPage.interactable=browse&&_page+1<pages;
            _empty.gameObject.SetActive(count==0);
            if(_mode!=0)
            {
                _empty.text=T(browse?"未找到公司":"搜索公司");
                if(!m.multiplayer)_footer.text=T("自选从下期跟踪，不额外计入命中率。");
            }
            for(int i=0;i<Rows.Length;i++)
            {
                int at=_page*10+i;
                Rows[i].SetActive(at<count);
                if(at>=count)continue;
                int rank=browse?Matches[at]:-1;
                int id=browse?Ranked[rank].ID:_mode==1?Desk.Watch[at]:Desk.Report[at].Id;
                if (!browse)
                    for(int j=0;j<Ranked.Count;j++) if(Ranked[j].ID==id){rank=j;break;}
                RowIds[i]=id;
                var p=Rating(id);
                var live=rank<0?null:Ranked[rank];
                bool watch=Desk.Watch.Contains(id);
                int band=rank<0?(p==null?-1:p.Band):Desk.BandAt(rank,Ranked.Count);
                long cap=live!=null?live.MarketCap:p==null?0:p.Cap;
                Cells[i,0].text=live!=null ? Firm(live) : p!=null?p.Name:"#"+id;
                Cells[i,1].text=band<0?"—":T(Sectors[band]);
                Cells[i,2].text=cap>0?"$"+cap.ToString("N0"):"—";
                Cells[i,3].text=p==null?"—":"$"+p.Price.ToString("N2");
                Cells[i,4].text=p==null?"—":T(p.Up?"看涨":"看跌")+(p.Focus?" *":"");
                Cells[i,4].color=p==null?Gray:p.Up?Red:Green;
                Cells[i,5].text=p==null?"—":T(Drivers[p.Signal]);
                Cells[i,6].text=p==null||Desk.ReportLevel<2?"—":T(Risks[p.Risk]);
                Cells[i,6].color=p==null||Desk.ReportLevel<2||p.Risk==0?Gray:Red;
                WatchLabels[i].text=watch?"−":"+";
                WatchButtons[i].interactable=!m.multiplayer && Desk.Level>0 &&
                    (watch || (live!=null && Desk.Watch.Count<Desk.WatchLimit));
            }
        }

        internal static Button Control(Transform parent,string name,string caption,int x,int y,int width,int height,
                                      UnityEngine.Events.UnityAction action,out Text label)
        {
            var box=Box(parent,name,x,y,width,height,Blue);
            var button=UiPool.Add<Button>(box.gameObject);
            button.targetGraphic=box.GetComponent<Image>();
            VanillaSkinKit.StyleButton(button);
            label=Label(box,caption,4,0,width-8,height,15,Ink,true);
            label.alignment=TextAnchor.MiddleCenter;
            button.onClick.AddListener(action);
            return button;
        }

        internal static RectTransform Box(Transform p,string name,float x,float y,float w,float h,Color color)
        {
            var rt = UiPool.Get(name,typeof(RectTransform),typeof(Image)).GetComponent<RectTransform>();
            rt.SetParent(p,false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0,1);
            rt.anchoredPosition = new Vector2(x,-y);
            rt.sizeDelta = new Vector2(w,h);
            Image image = rt.GetComponent<Image>();
            image.color = color;
            VanillaSkinKit.Surface(image, name.StartsWith("MGT2_SiliconEra_", System.StringComparison.Ordinal) ? "window" : name == "Header" ? "header" : "card");
            return rt;
        }
        internal static Text Label(Transform p,string value,float x,float y,float width,float height,int size,Color color,bool bold)
        {
            var t = UiPool.Get("Text",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            var r = t.rectTransform;
            r.SetParent(p,false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0,1);
            r.anchoredPosition = new Vector2(x,-y);
            r.sizeDelta = new Vector2(width,height);
            t.font = NativeWorldHubWindow.ThemeFont;
            t.color = color;
            t.fontSize = t.resizeTextMaxSize = size;
            t.resizeTextMinSize = 11;
            t.resizeTextForBestFit = true;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = TextAnchor.MiddleLeft;
            t.raycastTarget = false;
            t.supportRichText = false;
            t.text = value;
            t.font = VanillaSkinKit.FontOr(t.font);
            VanillaSkinKit.Fit(t);
            return t;
        }
        private static void RefreshSplit()
        {
            _nextSplitRefresh = Time.unscaledTime + .4f;
            if (_splitExecute == null) return;
            var quote = SplitLedger.Preview(SiliconEraWorldPlugin.GetMainCached(), _splitFactor);
            UiPool.Label(_splitPreview, quote.Shares <= 0 ? "—" : SplitLedger.F("复权后股价 {0} · 总股本 {1} · 玩家持有 {2}",
                "$" + quote.Price.ToString("N2"), quote.Shares.ToString("N0"), quote.PlayerShares.ToString("N0")));
            string cooldown = SplitLedger.F("剩余冷却 {0} 周", quote.Cooldown);
            string adjustment = _splitResult ?? (quote.Status == null ? null : T(quote.Status));
            UiPool.Label(_splitStatus, adjustment == null ? cooldown : adjustment + " · " + cooldown);
            UiPool.Label(_splitAction, T(_splitConfirm ? "确认调整股本" : "执行拆股或合股"));
            _splitExecute.interactable = quote.Status == null;
            for (int i = 0; i < SplitOptions.Length; i++) SplitButtons[i].interactable = SplitOptions[i] != _splitFactor;
        }

        private static void ApplySplit()
        {
            if (!_splitConfirm) _splitConfirm = true;
            else
            {
                _splitConfirm = false;
                _splitResult = T(SplitLedger.Execute(SiliconEraWorldPlugin.GetMainCached(), _splitFactor));
            }
            RefreshSplit();
        }

        private static void Build()
        {
            var overlay = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas();
            var r = Box(overlay,"MGT2_SiliconEra_ResearchDesk",0,0,1040,798,Surface);
            _root = r.gameObject;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f);
            r.anchoredPosition = Vector2.zero;
            var edge = _root.AddComponent<Outline>();
            edge.effectColor = new Color32(38,63,84,190);
            edge.effectDistance = new Vector2(2,-2);
            var head = Box(r,"Header",0,0,1040,54,Blue);
            head.gameObject.AddComponent<WorldWindowDragHandle>().Initialize(r);
            VanillaSkinKit.Title(Label(head,T("股市投研分析部门"),21,0,495,54,22,Color.white,true), "money");
            _issue = Label(head,"",522,0,452,54,16,Color.white,true);
            _issue.alignment = TextAnchor.MiddleRight;
            var close = Box(head,"Close",990,8,38,38,Gray);
            Button closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = close.GetComponent<Image>();
            VanillaSkinKit.StyleButton(closeButton, "close");
            closeButton.onClick.AddListener(Close);
            Label(close,"",0,0,38,38,26,Color.white,true).alignment = TextAnchor.MiddleCenter;
            _team = Label(r,"",20,63,640,33,19,Ink,true);
            _price = Label(r,"",20,96,670,27,15,Gray,false);
            var action = Box(r,"Upgrade",710,71,310,44,Green);
            _upgrade = action.gameObject.AddComponent<Button>();
            _upgrade.targetGraphic = action.GetComponent<Image>();
            VanillaSkinKit.StyleButton(_upgrade);
            _upgrade.onClick.AddListener(Buy);
            _buy = Label(action,"",6,0,298,44,17,Color.white,true);
            _buy.alignment = TextAnchor.MiddleCenter;
            _stats = Label(r,"",20,126,1000,30,16,Blue,true);
            Text temp;
            Control(r,"Weekly",T("本周研报"),16,158,132,34,delegate{Navigate(0,0);},out _weeklyText);
            Control(r,"Watch","",153,158,180,34,delegate{Navigate(1,0);},out _watchCounter);
            Control(r,"All",T("全部公司"),338,158,133,34,delegate{Navigate(2,0);},out _allText);
            var field=Box(r,"Search",481,158,265,34,Color.white);
            VanillaSkinKit.Surface(field.GetComponent<Image>(),"input");
            _search=field.gameObject.AddComponent<InputField>();
            _search.targetGraphic=field.GetComponent<Image>();
            _search.textComponent=Label(field,"",9,0,247,34,16,Ink,false);
            _search.textComponent.resizeTextForBestFit=false;
            _search.textComponent.horizontalOverflow=HorizontalWrapMode.Wrap;
            _search.placeholder=Label(field,T("搜索公司"),9,0,247,34,15,Gray,false);
            _search.onValueChanged.AddListener(delegate(string query){Navigate(2,0);});
            _previous=Control(r,"Prev","<",755,158,55,34,delegate{Navigate(2,_page-1);},out temp);
            _pager=Label(r,"",816,158,146,34,15,Ink,true);
            _pager.alignment=TextAnchor.MiddleCenter;
            _nextPage=Control(r,"Next",">",969,158,55,34,delegate{Navigate(2,_page+1);},out temp);
            var bar=Box(r,"Columns",16,198,1008,32,Light);
            string[] titles={"关注公司","市值分层","总市值","基准股价","下周方向","主要信号","风险提示"};
            int[] x={9,204,319,475,579,682,833,959};
            for(int k=0;k<7;k++)Label(bar,T(titles[k]),x[k],0,x[k+1]-x[k]-4,32,14,Ink,true);
            for(int i=0;i<10;i++)
            {
                int row=i;
                var line=Box(r,"Pick"+i,16,232+39*i,1008,38,i%2==0 ? Color.white : (Color)new Color32(244,248,251,255));
                Rows[i]=line.gameObject;
                for(int k=0;k<7;k++)
                    Cells[i,k]=Label(line,"",x[k],0,x[k+1]-x[k]-4,38,15,k==5?Gray:Ink,k==0||k==4);
                WatchButtons[i]=Control(line,"Track","+",960,3,42,32,delegate{
                    if(Desk.ToggleWatch(SiliconEraWorldPlugin.GetMainCached(),RowIds[row]))Navigate(_mode,_page);
                },out WatchLabels[i]);
            }
            _empty = Label(r,"",65,240,910,340,20,Gray,false);
            _empty.alignment = TextAnchor.MiddleCenter;
            _footer = Label(r,"",20,625,1000,36,15,Gray,false);
            var capital = Box(r, "Capital", 16, 666, 1008, 120, Light);
            Label(capital, T("玩家股本管理"), 12, 1, 225, 36, 17, Ink, true);
            for (int i = 0; i < SplitOptions.Length; i++)
            {
                int factor = SplitOptions[i];
                string caption = factor > 0 ? SplitLedger.F("1 拆 {0}", factor) : SplitLedger.F("{0} 合 1", -factor);
                SplitButtons[i] = Control(capital, "Ratio" + i, caption, 250 + i * 103, 4, 98, 32,
                    delegate { _splitFactor = factor; _splitConfirm = false; _splitResult = null; RefreshSplit(); }, out temp);
            }
            _splitPreview = Label(capital, "", 12, 42, 970, 32, 16, Ink, true);
            _splitStatus = Label(capital, "", 12, 78, 665, 33, 15, Gray, false);
            _splitExecute = Control(capital, "ApplyCapitalAction", "", 686, 78, 312, 33, ApplySplit, out _splitAction);
        }
    }
}


