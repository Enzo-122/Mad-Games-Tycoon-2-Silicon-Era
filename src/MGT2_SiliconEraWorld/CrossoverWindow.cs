using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    internal static partial class NativeWorldHubWindow
    {
        private static int _host = -1, _guest = -1, _theme;
        private static string X(string key,params object[] args) { return CrossoverEngine.Text(key,args); }
        private static string GameCaption(gameScript g)
        {
            if (g==null) return X("暂无可选作品。");
            string name=g.GetNameSimple();
            if (name.Length>34) name=name.Substring(0,33)+"…";
            return name+"  ·  "+X(g.inDevelopment || g.releaseDate>0?"在研":g.isOnMarket?"在售":"已退市");
        }
        private static int PickGame(Transform parent, List<gameScript> games, bool host, float x)
        {
            int id=host?_host:_guest;
            int idx=games.FindIndex(delegate(gameScript g){return g.myID==id;});
            if(idx<0) idx=0;
            CreateText(parent,X(host?"主游戏":"客座作品"),14,FontStyle.Bold,ColInfoText,TextAnchor.MiddleLeft,
                Vector2.up,Vector2.up,new Vector2(x,-27),new Vector2(x+307,-4));
            CreateText(parent,games.Count==0?"0 / 0":(idx+1)+" / "+games.Count,13,FontStyle.Normal,ColMuted,TextAnchor.MiddleRight,
                Vector2.up,Vector2.up,new Vector2(x+313,-27),new Vector2(x+412,-4));
            if(games.Count==0)
            {
                CreateText(parent,GameCaption(null),13,FontStyle.Normal,ColMuted,TextAnchor.MiddleCenter,Vector2.up,Vector2.up,
                    new Vector2(x,-68),new Vector2(x+412,-30));
                return -1;
            }
            CreateText(parent,GameCaption(games[idx]),14,FontStyle.Bold,ColDark,TextAnchor.MiddleCenter,Vector2.up,Vector2.up,
                new Vector2(x+47,-72),new Vector2(x+365,-27)).supportRichText=false;
            foreach(int step in new[]{-1,1})
            {
                int delta=step;
                float bx=x+(step<0?0:372);
                CreateButton(parent,step<0?"◀":"▶",ColBtnActive,Color.white,14,Vector2.up,Vector2.up,
                    new Vector2(bx,-67),new Vector2(bx+40,-31),delegate{
                        var next=games[(idx+delta+games.Count)%games.Count];
                        if(next==null)return;
                        if(host)_host=next.myID;else _guest=next.myID;
                        _noticeText=""; RefreshUi();
                    }).interactable=games.Count>1;
            }
            return games[idx].myID;
        }
        private static void CrossoverCards(mainScript main)
        {
            if(!SiliconEraWorldPlugin.CfgEnablePatentsAndIp.Value) return;
            AddSectionTitle(X("自家与子公司 · 双向 IP 联动 DLC"));
            var hosts=new List<gameScript>();
            var guests=new List<gameScript>();
            if(main.games_!=null && main.games_.arrayGamesScripts!=null)
            {
                foreach(var game in main.games_.arrayGamesScripts)
                {
                    if (!CrossoverEngine.GuestEligible(main,game)) continue;
                    guests.Add(game);
                    if (CrossoverEngine.HostEligible(main,game)) hosts.Add(game);
                }
            }
            Comparison<gameScript> order=delegate(gameScript a, gameScript b) {
                if(a.inDevelopment!=b.inDevelopment)return a.inDevelopment?-1:1;
                if(a.isOnMarket!=b.isOnMarket)return a.isOnMarket?-1:1;
                int n=a.weeksOnMarket.CompareTo(b.weeksOnMarket);
                return n!=0?n:a.myID.CompareTo(b.myID);
            };
            hosts.Sort(order); guests.Sort(order);
            var panel=CreateLayoutCard(ColInfoBg,164f).transform;
            _host=PickGame(panel,hosts,true,14f);
            guests.RemoveAll(delegate(gameScript game){return game.myID==_host;});
            _guest=PickGame(panel,guests,false,455f);
            for(int i=0;i<3;i++)
            {
                int theme=i;
                float left=14+i*216;
                CreateButton(panel,X(CrossoverEngine.Themes[theme]),_theme==theme?ColBtnActive:ColBtn,
                    _theme==theme?Color.white:ColDark,14,Vector2.up,Vector2.up,new Vector2(left,-113),new Vector2(left+207,-79),
                    delegate{_theme=theme;RefreshUi();});
            }
            bool can=OpinionEngine.CanWrite(main);
            CreateButton(panel,can?X("拟定联动计划"):X("联机只读"),ColBtnGreen,Color.white,14,Vector2.up,Vector2.up,
                new Vector2(665,-113),new Vector2(867,-79),delegate{
                    string reason; CrossoverEngine.Plan(main,_host,_guest,_theme,out reason); _noticeText=X(reason); RefreshUi();
                }).interactable=can && _host>=0 && _guest>=0;
            CreateText(panel,X(hosts.Count==0||guests.Count==0?"主游戏需支持资料片。可选自家或子公司作品，客座作品也可尚未发售。":
                "新联动不收立项费。需自行承担原版资料片的开发成本，评分低于 65 会引发反噬。"),13,FontStyle.Normal,ColInfoText,
                TextAnchor.MiddleLeft,Vector2.up,Vector2.one,new Vector2(14,-161),new Vector2(-12,-115));
            int now=CrossoverEngine.Week(main);
            for (int i=CrossoverEngine.Plans.Count-1;i>=0;i--)
            {
                var plan=CrossoverEngine.Plans[i];
                if(!plan.Live(now))continue;
                bool pending=plan.Start<0, bad=!pending&&plan.Score<65;
                string heading=plan.Pair+" · "+X(CrossoverEngine.Themes[plan.Theme]);
                if(pending)heading+=" · "+X("待制作联动 DLC");
                string info=pending ? X("请为主游戏《{0}》制作并发售一款新资料片以激活联动。",plan.HostName) :
                    X("{0} 分 · 主游戏 +{1}%（{2} 周） · 客座 +{3}%（{4} 周）",plan.Score,plan.HostRate,Math.Max(0,plan.Start+8-now),
                        plan.GuestRate,plan.GuestStart<0?4:Math.Max(0,plan.GuestStart+plan.GuestDuration-now));
                if(!pending&&plan.GuestStart<0)info+="\n"+X("待客座作品发售 · 首月销量 +{0}%",plan.GuestRate);
                if(bad)info+="\n"+X("低于 65 分，销量增幅减半。");
                var card=CreateLayoutCard(pending?ColWarnBg:bad?ColBadBg:ColGoodBg,pending?88f:108f);
                CreateText(card.transform,heading+"\n"+info,14,FontStyle.Normal,ColDark,TextAnchor.MiddleLeft,
                    Vector2.zero,Vector2.one,new Vector2(12,4),new Vector2(pending?-162:-12,-4)).supportRichText=false;
                if(pending)CreateButton(card.transform,X("取消企划"),ColBtnWarn,Color.white,13,Vector2.right,Vector2.one,
                    new Vector2(-152,18),new Vector2(-12,-18),delegate {
                        if(CrossoverEngine.Cancel(main,plan))_noticeText=X("已取消待制作企划。");
                        RefreshUi();
                    }).interactable=can;
            }
        }
    }
}
