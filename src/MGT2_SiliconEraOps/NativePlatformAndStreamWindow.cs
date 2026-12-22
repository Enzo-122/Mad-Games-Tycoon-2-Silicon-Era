using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SiliconEra.UI;
using Store = Mgt2SiliconEraOps.DigitalStorefront;
using Live = Mgt2SiliconEraOps.CreatorEcosystem;
using Hub = Mgt2SiliconEraOps.NativeOpsHubWindow;

namespace Mgt2SiliconEraOps
{
    // Composed on the Ops overlay, never on a game HUD. Work is event/settlement driven.
    internal static class NativePlatformAndStreamWindow
    {
        private static GameObject _root;
        private static RectTransform _body;
        private static mainScript _main;
        private static InputField _input;
        private static string _notice="", _draft;
        private static int _tab, _page, _selected=-1;
        private static bool _success;
        private static readonly Color Blue=new Color32(34,118,190,255), Green=new Color32(31,134,94,255),
            Ink=new Color32(28,48,70,255), Muted=new Color32(80,101,124,255), Soft=new Color32(230,237,245,255),
            Pale=new Color32(248,250,252,255), Warn=new Color32(150,66,24,255), Paper=Color.white;
        internal static bool IsOpen { get { return _root!=null && _root.activeSelf; } }
        private static string T(string s) { return Hub.T(s); }
        private static string F(string key, params object[] args) { return string.Format(T(key),args); }
        private static string Money(long n) { return "$"+n.ToString("N0"); }
        internal static void Open(mainScript main,int tab)
        {
            if(main==null || !Hub.EnsureThemeReady()) return;
            if(_main!=main) Cleanup();
            _main=main;
            if (_root==null)
            {
                _root=new GameObject("MGT2_SiliconEra_Platform",typeof(RectTransform),typeof(Image));
                var rt=(RectTransform)_root.transform;
                rt.SetParent(Hub.GetOrCreateOverlayCanvas(),false);
                rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);
                rt.anchoredPosition=Vector2.zero;
                rt.sizeDelta=new Vector2(1120,716);
                Back(rt,new Color32(236,239,243,255));
            }
            _root.transform.SetAsLastSibling(); _root.SetActive(true);
            OpsWindowDragHandle.FitAndClamp((RectTransform)_root.transform);
            _draft=Store.Name; _tab=tab; _notice=""; RefreshIfOpen();
        }
        private static void Show(int tab)
        {
            _tab=tab; _notice=""; Render();
        }
        internal static void Close()
        {
            if(_root!=null)_root.SetActive(false);
        }
        internal static void Cleanup()
        {
            Close();
            if(_root!=null) UnityEngine.Object.Destroy(_root);
            _root=null; _input=null; _body=null; _main=null; _selected=-1; _page=0; _draft=null; _notice="";
        }
        internal static void RefreshIfOpen()
        {
            if(IsOpen && (_input==null || !_input.isFocused) && (_body==null || _key!=ReadKey())) Render();
        }
        private static void Done(bool ok,string msg)
        {
            _notice=msg; _success=ok; Render();
        }
        private static RectTransform Place(Transform p,string name,float x,float y,float w,float h)
        {
            var a=UiPool.Get(name,typeof(RectTransform),name=="Text"?typeof(Text):typeof(Image));
            var r=(RectTransform)a.transform; r.SetParent(p,false);
            r.anchorMin=r.anchorMax=r.pivot=Vector2.up;
            r.anchoredPosition=new Vector2(x,-y); r.sizeDelta=new Vector2(w,h); return r;
        }
        private static Image Back(RectTransform r,Color c)
        {
            var bg=UiPool.Add<Image>(r.gameObject);
            if (Hub._roundedSprite!=null) { bg.sprite=Hub._roundedSprite; bg.type=Image.Type.Sliced; }
            bg.color=c;
            VanillaSkinKit.Surface(bg, r == (RectTransform)_root.transform ? "window" : r.name == "Header" ? "header" : "card");
            return bg;
        }
        private static RectTransform Card(string name,int x,int y,int w,int h,Color c)
        {
            var r=Place(_body,name,x,y,w,h); Back(r,c); return r;
        }
        private static Text Label(Transform parent,string s,int x,int y,int w,int h,int size,Color c,bool bold=false,bool center=false)
        {
            var t=Place(parent,"Text",x,y,w,h).GetComponent<Text>();
            t.font=Hub._font; t.supportRichText=false;
            t.resizeTextForBestFit=true; t.resizeTextMinSize=11;t.resizeTextMaxSize=size;
            t.fontSize=size;t.color=c;t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            t.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Truncate;
            UiPool.Label(t,s);t.font=VanillaSkinKit.FontOr(t.font);VanillaSkinKit.Fit(t);return t;
        }
        private static void Btn(Transform p,string name,string value,int x,int y,int w,int h,Color c,UnityAction run,bool enabled=true)
        {
            var r=Place(p,name,x,y,w,h);
            var image=Back(r,enabled?c:Soft);
            var btn=UiPool.Add<Button>(r.gameObject); btn.targetGraphic=image;
            VanillaSkinKit.StyleButton(btn, name == "Close" ? "close" : "button");
            btn.navigation=new Navigation{mode=Navigation.Mode.None};
            btn.interactable=enabled;
            if(enabled) btn.onClick.AddListener(run);
            Label(r,name == "Close" ? "" : value,6,1,w-12,h-2,16,enabled?(c==Soft?Ink:Paper):Muted,true,true);
        }
        private static long _key;
        private static long ReadKey()
        {
            unchecked {
                long key=(UiPool.LanguageKey*31L+_tab)*31+_page;
                key=((key*31+_selected)*31+_notice.GetHashCode())*31+(_draft??"").GetHashCode();
                key=key*31+(_main.year*60+_main.month*5+_main.week);
                key=((key*31+Store.Level)*31+Store.Commission)*31+Store.Mau;
                key=(((key*31+Live.Level)*31+Live.LastWeeklyIncome)*31+Store.HardwareUnits)*31+Store.LastCommission;
                return key*31+UiPool.GamesKey(_main)+(SiliconEraOpsPlugin.CanMutate(_main)?1:0);
            }
        }
        private static void Render()
        {
            if(!IsOpen || _main==null) return;
            using(UiPool.Begin(_root.transform,_tab))
            {
            _input=null;
            _body=Place(_root.transform,"Content",0,0,1120,716);
            var head=Card("Header",0,0,1120,58,Blue);
            UiPool.Add<OpsWindowDragHandle>(head.gameObject).Initialize((RectTransform)_root.transform);
            VanillaSkinKit.Title(Label(head,T("数字平台与创作者生态"),22,3,810,50,24,Paper,true), "marketing");
            Label(head,"Ctrl + Shift + D",846,6,164,44,15,Paper,false,true);
            Btn(head,"Close",T("关闭"),1012,10,94,38,Soft,Close);
            for(int i=0;i<2;i++)
            {
                int tab=i;
                Btn(_body,"Tab"+i,T(i==0?"数字发行平台":"直播与直面会生态"),18+546*i,71,538,43,
                    _tab==i?Blue:Soft,delegate{Show(tab);});
            }
            if(_tab==0) DrawStore();else DrawLive();
            bool readOnly=!SiliconEraOpsPlugin.CanMutate(_main);
            string help=readOnly?"档案只读，无法执行操作。":_notice.Length>0?_notice:
                _tab==0?"打造自有数字渠道，以长期运营积累玩家与合作伙伴。":"与主播和创作者建立长期合作，让作品触达新的玩家群体。";
            var foot=Card("Status",18,652,1084,48,Pale);
            Label(foot,T(help),18,3,1048,42,16,readOnly?Warn:_notice.Length==0?Muted:_success?Green:Warn,true);
            }
            _key=ReadKey();
        }
        private static void Metric(int i,string caption,string value)
        {
            var card=Card("Metric"+i,18+i*182,127,174,86,Paper);
            Label(card,T(caption),6,4,162,32,15,Muted,false,true);
            Label(card,value,6,35,162,42,21,Ink,true,true);
        }
        private static void DrawStore()
        {
            int lv=Store.Level, build=Store.BuildWeeks(_main);
            bool write=SiliconEraOpsPlugin.CanMutate(_main), ready=lv>0 && write, fresh=lv==0 && build==0;
            Metric(0,"月活用户",Store.Mau.ToString("N0"));Metric(1,"合作发行商",Store.Publishers.ToString("N0"));
            Metric(2,"每周佣金",Money(Store.LastCommission)); Metric(3,"服务器与带宽",Money(Store.LastMaintenance));
            Metric(4,"独占返还",Money(Store.LastRebate));Metric(5,"硬件装机量合计",Store.HardwareUnits.ToString("N0"));
            var left=Card("Store",18,225,415,414,Paper);
            Label(left,T("平台名称"),18,8,380,32,16,Muted,true);
            var ed=Place(left,"Name",18,44,379,42);var field=Back(ed,Soft);
            VanillaSkinKit.Surface(field, "input");
            _input=UiPool.Add<InputField>(ed.gameObject);_input.targetGraphic=field;
            _input.textComponent=Label(ed,"",10,2,359,38,18,Ink,true);
            _input.characterLimit=32; _input.text=_draft??Store.Name;
            _input.onValueChanged.AddListener(delegate(string text){_draft=text;});
            Btn(left,"Preset1","Silicon Store",18,94,178,37,Soft,delegate{_input.text=Store.DefaultName;});
            Btn(left,"Preset2",T("硅谷数字商城"),204,94,193,37,Soft,delegate{_input.text=T("硅谷数字商城");});
            Btn(left,"Rename",T("更新名称"),18,140,379,37,Blue,delegate{
                string n;bool ok=Store.Rename(_main,_draft,out n);if(ok)_draft=Store.Name;Done(ok,n);
            },write&&!fresh);
            Label(left,T("创立与升级"),18,191,379,32,16,Muted,true);
            string phase=build>0?F("筹建中 · 剩余 {0} 周",build):T(new[]{"尚未创立","自家启动器","第三方数字商城","全球云游戏旗舰"}[lv]);
            Label(left,"Lv."+lv+"   "+phase,18,225,379,40,20,Ink,true);
            Label(left,lv==0?T("2003 年或提前研发联网技术后开放。筹建需 4 周。"):lv<3?
                F("下一级需 {0} 月活用户",lv==1?"50,000":"350,000"):T("已达最高等级"),18,264,379,60,16,Muted);
            string action=lv==3?T("已达最高等级"):T(lv==0?"创立平台":"升级平台")+"   "+Money(lv==0?Store.StartCost:Store.UpgradeCost());
            Btn(left,"Develop",action,18,342,379,52,Green,delegate{
                string n; bool ok=lv==0?Store.Open(_main,_draft,out n):Store.Upgrade(_main,out n);
                if(ok)_draft=Store.Name;Done(ok,n);
            },write && (lv>0 || Store.IsUnlocked(_main)) && build==0 && lv<3);
            var right=Card("Growth",445,225,657,414,Paper);
            Label(right,T("营收与增长"),18,8,625,32,18,Ink,true);
            string[] rates={"12% 激进让利","20% 均衡分成","30% 行业标准"};
            for(int i=0;i<3;i++)
            {
                int rate=i==0?12:i==1?20:30;
                Btn(right,"Rate"+rate,T(rates[i]),18+210*i,46,201,43,Store.Commission==rate?Blue:Soft,
                    delegate{string n;bool ok=Store.SetCommission(_main,rate,out n);Done(ok,n);},ready);
            }
            Btn(right,"Exclusive",T(Store.Exclusive?"首发独占已开启":"首发独占已关闭"),18,110,621,42,
                Store.Exclusive?Green:Soft,delegate{string n;bool ok=Store.SetExclusive(_main,!Store.Exclusive,out n);Done(ok,n);},ready);
            Label(right,T("首发独占 4 周，返还自家 PC 数字收入的 30%，但会损失部分销量。"),18,155,621,60,16,Muted);
            Label(right,T("大促持续 2 周，冷却 16 周。免费送可提升月活，冷却 8 周。"),18,224,621,58,16,Muted);
            int sale=Store.SaleCooldown(_main),gift=Store.GiftCooldown(_main),leftWeeks=Store.SaleWeeks(_main);
            Btn(right,"Sale",T("举办季节性大促")+"\n"+Money(Store.SaleCost()),18,289,305,60,Blue,
                delegate{string n;bool ok=Store.StartSale(_main,out n);Done(ok,n);},ready&&sale==0);
            Btn(right,"Gift",T("每周喜加一免费送")+"\n"+Money(Store.GiftCost()),333,289,306,60,Blue,
                delegate{string n;bool ok=Store.StartGift(_main,out n);Done(ok,n);},ready&&gift==0);
            Label(right,leftWeeks>0?F("大促剩余 {0} 周",leftWeeks):F("活动冷却 {0} 周",sale),18,352,305,42,15,Muted,false,true);
            Label(right,F("活动冷却 {0} 周",gift),333,352,306,42,15,Muted,false,true);
        }
        private static void DrawLive()
        {
            var games=Live.GetGames(_main,false);
            var previews=Live.GetGames(_main,true);
            var left=Card("Titles",18,127,415,512,Paper);
            Label(left,T("选择合作作品（在售或开发中）"),18,8,381,52,18,Ink,true);
            int pages=Math.Max(1,(games.Count+6)/7);_page=Mathf.Clamp(_page,0,pages-1);
            gameScript choice=null;
            if(games.Count==0)Label(left,T("没有符合条件的作品。"),20,95,375,90,17,Muted,false,true);
            for(int i=0;i<7&&i+7*_page<games.Count;i++)
            {
                gameScript game=games[i+7*_page];int id=game.myID;
                if(i==0 && !games.Exists(delegate(gameScript g){return g.myID==_selected;}))_selected=id;
                if(_selected==id)choice=game;
                string state=game.inDevelopment?T("开发中"):T("在售中")+"  "+game.reviewTotal+"%";
                Btn(left,"Title"+i,game.GetNameSimple()+"  ·  "+state,18,65+54*i,379,49,id==_selected?Blue:Soft,
                    delegate{_selected=id;Render();});
            }
            Btn(left,"Prev","<",18,455,95,40,Soft,delegate{_page--;_selected=-1;Render();},_page>0);
            Label(left,(_page+1)+" / "+pages,118,455,179,40,16,Muted,true,true);
            Btn(left,"Next",">",302,455,95,40,Soft,delegate{_page++;_selected=-1;Render();},_page+1<pages);
            bool ready=Live.Unlocked(_main)&&SiliconEraOpsPlugin.CanMutate(_main);
            var right=Card("Sponsorship",445,127,657,214,Paper);
            Label(right,T("赞助主播团"),18,7,245,37,18,Ink,true);
            Label(right,Live.PromotionSummary(_main,choice),268,6,371,40,15,Blue,true);
            string[] tiers={"垂类主播团","头部主播","全球顶流"};
            for(int i=0;i<3;i++)
            {
                int tier=i+1;
                Btn(right,"Sponsor"+tier,T(tiers[i])+"\n"+Money(Live.SponsorCost(tier)),18+210*i,55,201,68,i==2?Green:Blue,
                    delegate{string n;bool ok=Live.Sponsor(_main,choice,tier,out n);Done(ok,n);},ready&&choice!=null);
            }
            Label(right,T(Live.Unlocked(_main)?"低分作品请顶流有翻车风险，佳作可能引发持续 6 周的二次创作。":"直播合作于 2008 年开放。"),
                18,127,621,78,16,Muted);
            var direct=Card("StudioDirect",445,353,657,145,Paper);
            Label(direct,T("直面会最多展示 3 款开发中作品"),18,8,374,47,17,Ink,true);
            string lineup="";
            for(int i=0;i<Math.Min(3,previews.Count);i++)lineup+=(i==0?"":"   /   ")+previews[i].GetNameSimple();
            Label(direct,lineup.Length>0?lineup:T("暂无可参展的在研游戏。"),18,57,374,77,16,Muted);
            int cooldown=Live.DirectCooldown(_main);
            Btn(direct,"Direct",T("举办官方直面会")+"\n"+Money(Live.DirectCost),404,15,235,70,Blue,
                delegate{string n;bool ok=Live.HoldDirect(_main,out n);Done(ok,n);},ready && cooldown==0 && previews.Count>0);
            Label(direct,F("活动冷却 {0} 周",cooldown),404,89,235,45,15,Muted,false,true);
            var share=Card("Partner",445,510,657,129,Paper);
            Label(share,T("提升创作者分成")+"    Lv."+Live.Level,18,11,354,46,17,Ink,true);
            Label(share,T("上周直播分成")+"   "+Money(Live.LastWeeklyIncome),18,59,355,47,16,Muted);
            Btn(share,"UpgradeShare",Live.Level==3?T("已达最高等级"):T("提升创作者分成")+"\n"+Money(Live.UpgradeCost()),
                390,29,249,70,Green,delegate{string n;bool ok=Live.Upgrade(_main,out n);Done(ok,n);},ready && Live.Level<3);
        }
    }
}
