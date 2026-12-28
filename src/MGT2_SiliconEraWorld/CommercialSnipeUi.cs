using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    internal static partial class NativeWorldHubWindow
    {
        private static int _leadId=-1, _confirmStudio=-1, _confirmTarget=-1, _confirmLead=-1, _confirmTier;
        private static long _confirmFee;
        private static void ResetSnipeChoice()
        {
            _confirmStudio=_confirmTarget=_confirmLead=-1;
            _confirmTier=0;
            _confirmFee=0L;
        }
        private static long SnipeKey(mainScript m, bool data)
        {
            if (!m) return 0;
            unchecked
            {
                long k=WorldState.Rivals.Count*397L+_leadId;
                k=k*397+_confirmStudio; k=k*397+_confirmTier;
                k=k*397+(CommercialSnipe.Enabled && Commerce.CanAct(m)?1:0);
                k=k*397+CommercialSnipe.Records.Count;
                foreach(var p in WorldState.Rivals.Values) k=k*397+p.PublisherId*131L+p.Relation;
                if (m.games_==null || m.games_.arrayGamesScripts==null) return k;
                foreach(var game in m.games_.arrayGamesScripts)
                {
                    if (!game) continue;
                    bool lead=game.developerID==m.myID;
                    if(lead ? !CommercialSnipe.CanLead(game,m) :
                      ((!WorldState.Rivals.ContainsKey(game.developerID) && !WorldState.Rivals.ContainsKey(game.publisherID)) ||
                       !CommercialSnipe.CanTarget(game,m))) continue;
                    k=k*397+game.myID;
                    if(data)
                    {
                        k=k*397+game.sellsTotal; k=k*397+game.reviewTotal;
                        k=k*397+game.weeksOnMarket; k=k*397+game.releaseDate;
                    }
                }
                return k;
            }
        }

        private static string SnipeSummary(gameScript g)
        {
            return g.GetNameSimple()+"   ·   "+(g.reviewTotal>0 ? g.reviewTotal+"/100" : Commerce.T("待评","Unrated"))+
                (g.inDevelopment || g.releaseDate>0 ? Commerce.T("   ·   即将发售","   ·   Upcoming") :
                 "   ·   "+g.sellsTotal.ToString("N0")+Commerce.T(" 份"," copies"));
        }
        private static void OfferTarget(Dictionary<int,gameScript> best, int studio,gameScript g)
        {
            if(!WorldState.Rivals.ContainsKey(studio))return;
            gameScript previous;
            if(!best.TryGetValue(studio,out previous) || (g.weeksOnMarket<=12 && previous.weeksOnMarket>12) ||
                (g.weeksOnMarket<=12)==(previous.weeksOnMarket<=12) && g.sellsTotal>previous.sellsTotal)
                best[studio]=g;
        }
        private static gameScript BuildSnipeLeads(mainScript m,Dictionary<int,gameScript> targets)
        {
            var leads=new List<gameScript>();
            if(m.games_ && m.games_.arrayGamesScripts!=null)
                foreach(var g in m.games_.arrayGamesScripts)
                {
                    if(!g)continue;
                    if(CommercialSnipe.CanLead(g,m))leads.Add(g);
                    else if((WorldState.Rivals.ContainsKey(g.developerID) || WorldState.Rivals.ContainsKey(g.publisherID)) &&
                           CommercialSnipe.CanTarget(g,m))
                    {
                        OfferTarget(targets,g.developerID,g);
                        OfferTarget(targets,g.publisherID,g);
                    }
                }
            AddSectionTitle(Commerce.T("主动狙击  /  主力对标作品","Counter-campaign  /  Your lead title"));
            AddInfoCard(Commerce.T("投放 8 周，单厂冷却 12 周。高出 4 分能吸引对手客流，落后 6 分会让对手反涨。未发售作品最多预留 8 周，撤项或错过档期不退费。",
                "8 weeks of ads, 12-week studio cooldown. Lead by 4 to draw buyers, trail by 6 and the rival gains sales. Upcoming games have 8 weeks to launch. No refunds.").Replace("6", StudioDifficulty.IsHardcore ? "4" : "6"),ColInfoBg,ColInfoText,52f);
            if(leads.Count==0)
            {
                AddInfoCard(Commerce.T("需要一款在售、开发进度达 85% 或 8 周内发售的自研本篇。","You need a self-developed title on sale, at 85% progress or due within 8 weeks."),ColWarnBg,ColWarnText,44f);
                return null;
            }
            int index=0;
            for(int i=0;i<leads.Count;i++)if(leads[i].myID==_leadId){index=i; break;}
            var lead=leads[index];
            _leadId=lead.myID;
            var row=CreateLayoutCard(ColCard,54f);
            CreateText(row.transform,(index+1)+" / "+leads.Count+"     "+SnipeSummary(lead),14,FontStyle.Bold,ColDark,TextAnchor.MiddleCenter,
                Vector2.zero,Vector2.one,new Vector2(60f,5f),new Vector2(-60f,-5f));
            int prev=leads[(index+leads.Count-1)%leads.Count].myID,next=leads[(index+1)%leads.Count].myID;
            CreateButton(row.transform,"◀",ColBtn,ColDark,13,Vector2.zero,new Vector2(0f,1f),new Vector2(8,8),new Vector2(50,-8),
                delegate{ _leadId=prev; ResetSnipeChoice(); _noticeText=""; RefreshUi(); }).interactable=leads.Count>1;
            CreateButton(row.transform,"▶",ColBtn,ColDark,13,new Vector2(1,0),Vector2.one,new Vector2(-50,8),new Vector2(-8,-8),
                delegate{ _leadId=next; ResetSnipeChoice(); _noticeText=""; RefreshUi(); }).interactable=leads.Count>1;
            return lead;
        }
        private static void BuildSnipeOffer(mainScript m,RivalProfile r,gameScript lead,Dictionary<int,gameScript> best)
        {
            SnipeRecord record;
            int now=Commerce.Week(m);
            if(CommercialSnipe.Records.TryGetValue(r.PublisherId,out record) && !record.Closed && record.Anchor+8>now)
            {
                string state=record.Activated<0 ? Commerce.T("等待发售","Waiting for launch") :
                    Commerce.T("对手销量 ","Rival sales ")+record.TargetPct.ToString("+0;-0;0")+"%  ·  "+
                    Commerce.T("己方销量 +","Your sales +")+record.PlayerPct+"%";
                AddInfoCard(record.PlayerName+"   vs   "+record.TargetName+"\n"+state+"    ·    "+
                    (record.Anchor+8-now)+Commerce.T(" 周剩余"," weeks left"),record.Outcome<0?ColBadBg:ColInfoBg,
                    record.Outcome<0?ColBadText:ColInfoText,56f);
                return;
            }
            gameScript target;
            if(!best.TryGetValue(r.PublisherId,out target))
            {
                AddInfoCard(Commerce.T("暂无符合条件的在售代表作","No eligible title currently on sale"),ColSubtle,ColMuted,33f);
                return;
            }
            string reason=CommercialSnipe.Blocked(m,r.PublisherId,target.myID,lead ? lead.myID : -1);
            string summary=Commerce.T("在售代表作   ","Featured title   ")+SnipeSummary(target);
            if(!lead || reason.Length>0)
            {
                AddInfoCard(summary+(reason.Length>0?"\n"+reason:""),ColSubtle,ColDark,reason.Length>0?54f:38f);
                return;
            }
            var row=CreateLayoutCard(ColSubtle,82f);
            CreateText(row.transform,summary,13,FontStyle.Normal,ColDark,TextAnchor.MiddleLeft,new Vector2(0,1),Vector2.one,
                new Vector2(12,-36),new Vector2(-12,-2));
            for(int i=1;i<=2;++i)
            {
                int tier=i, studio=r.PublisherId, id=target.myID, player=lead.myID;
                long fee=CommercialSnipe.Quote(m,target,i);
                bool confirm=studio==_confirmStudio && id==_confirmTarget && player==_confirmLead && tier==_confirmTier && _confirmFee==fee;
                string label=confirm ? Commerce.T("确认投放","Confirm campaign") : i==1 ?
                   Commerce.T("精准档期  −22% 至 −30%","Targeted  −22% to −30%") :
                   Commerce.T("全网围剿  −32% 至 −42%","All channels  −32% to −42%");
                CreateButton(row.transform,label+"    "+m.GetMoney(fee,true),confirm?ColBtnDanger:i==1?ColBtnActive:ColBtnWarn,Color.white,13,
                    new Vector2(i==1?0f:.5f,0),new Vector2(i==1?.5f:1f,0),new Vector2(8,6),new Vector2(-8,43),
                    delegate {
                        if(confirm)
                        {
                            ResetSnipeChoice();
                            _noticeText=CommercialSnipe.Start(m,studio,id,player,tier,fee);
                        }
                        else
                        {
                            _confirmStudio=studio;_confirmTarget=id;_confirmLead=player;_confirmFee=fee;_confirmTier=tier;
                            _noticeText=Commerce.T("再次点击同一档位确认扣款。与对方关系 ","Click the same tier again to pay. Rival relations ")+(StudioDifficulty.IsHardcore ? (tier==1?"−29":"−46") : (tier==1?"−25":"−40"));
                        }
                        RefreshUi();
                    });
            }
        }
    }
}