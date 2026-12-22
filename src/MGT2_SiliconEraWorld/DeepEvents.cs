using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal static class DeepEvents
    {
        private static readonly Type Parent=Type.GetType("Mgt2SiliconEraOps.ParentAffiliationEngine, MGT2_SiliconEraOps",false);
        private static readonly Func<mainScript,int,string> Accept=Link<Func<mainScript,int,string>>("AcceptOffer");
        private static readonly Func<mainScript,int,string> Decline=Link<Func<mainScript,int,string>>("DeclineOffer");
        private static readonly Func<mainScript,bool> IsOwned=Link<Func<mainScript,bool>>("IsAffiliated");
        internal static readonly Func<gameScript,float> ParentSales=Link<Func<gameScript,float>>("SaleFactor");
        internal static bool Affiliated(mainScript m){return IsOwned!=null && IsOwned(m);}
        private static T Link<T>(string name) where T:class
        {
            if(Parent==null)return null;
            return Delegate.CreateDelegate(typeof(T),Parent,name,false,false) as T;
        }
        internal static void Install()
        {
            if(Parent==null)return;
            FieldInfo field=Parent.GetField("Notification");
            if(field!=null)field.SetValue(null,new Action<mainScript,string,int,string,long,int>(Publish));
        }
        private static string T(string s){return NativeOptimizationWindow.TranslateForBridge(s);}
        private static void Publish(mainScript m,string key,int id,string company,long cash,int weeks)
        {
            if(!OpinionEngine.CanWrite(m))return;
            if(key=="parent.decline")
            {
                foreach(var pending in WorldState.Events)
                    if(pending.EventTypeId==2003 && pending.TargetPublisherId==id && !pending.Resolved)
                    {pending.Resolved=true;pending.ResolutionText=T("拒绝要约");}
                OpinionEngine.Touch();return;
            }
            bool offer=key=="parent.offer", distress=key=="parent.pressure";
            bool exit=key=="parent.mbo" || key=="parent.exit";
            if(offer||exit||key=="parent.join")
                foreach(var e in WorldState.Events)if(e.EventTypeId==2003 && !e.Resolved){e.Resolved=true;e.ResolutionText=T("要约已结束");}
            string label=T(offer?"并购要约":key=="parent.join"?"并入集团":exit?"重获独立":distress?"董事会施压":key=="parent.kpi"?"研发补贴":key=="parent.credit"?"紧急授信":"联合开发");
            string title=label+" · "+company;
            string detail=cash>0?"$"+cash.ToString("N0"):"";
            OpinionEngine.Pulse(m,key,company,detail,exit?9:distress?-5:2,exit?6:distress?-6:4);
            PatentAndIpEngine.PostLeftNews(m,title+" "+detail,33);
            if(!offer && !distress)return;
            var evt=new IndustryEventDilemma{Id=WorldState.AllocId(),EventTypeId=offer?2003:2004,Title=title,
                TargetPublisherId=id,TargetName=company,ScaleAmount=cash,WeeksRemaining=offer?Math.Max(1,weeks):8,
                Description=offer?detail+" · "+T("先清偿战略股东，周净利上缴 35%。"):T("连续考核失败，集团暂停宣发。"),
                ChoiceAText=T(offer?"接受并购":"公开致歉"), ChoiceBText=T(offer?"拒绝要约":"专注研发"),ChoiceCText=T("暂不表态")};
            WorldState.AddEvent(evt);
            WorldAlertHud.ShowToast(title,evt.Description,3,2);
        }
        internal static void Controversy(mainScript m,int week,int tier)
        {
            if(!OpinionEngine.CanWrite(m))return;
            foreach(var e in WorldState.Events)if(e.EventTypeId==2002 && !e.Resolved)return;
            long fee=50000L*tier;
            var ev=new IndustryEventDilemma{Id=WorldState.AllocId(),EventTypeId=2002,ScaleAmount=fee,WeeksRemaining=6,
                Title=T("画师质疑训练来源"),Description=T("玩家发起抵制，最近十二周有 90 分新作可凭品质回应。"),
                ChoiceAText=T("版权和解")+" $"+fee.ToString("N0"),ChoiceBText=T("让作品说话"),ChoiceCText=T("承担抵制")};
            WorldState.AddEvent(ev);
            OpinionEngine.Pulse(m,"ai.controversy",ev.Title,ev.Description,-8,-5);
            PatentAndIpEngine.PostLeftNews(m,ev.Title+"\n"+ev.Description,34);
            WorldAlertHud.ShowToast(ev.Title,ev.Description,3,2);
        }
        internal static string Resolve(mainScript m,IndustryEventDilemma e,int option)
        {
            if(!OpinionEngine.CanWrite(m) || e==null || e.Resolved || option<0 || option>2)return T("当前仅可查看。");
            string summary="";
            if(e.EventTypeId==2003)
            {
                if(option==2)return T("暂不表态");
                var action=option==0?Accept:Decline;
                if(action==null)return T("当前仅可查看。");
                string error=action(m,e.TargetPublisherId);
                if(!string.IsNullOrEmpty(error))return T(error);
                summary=option==0?e.ChoiceAText:e.ChoiceBText;
            }
            else if(e.EventTypeId==2002)
            {
                if(option==0)
                {
                    if(m.money<e.ScaleAmount)return T("资金不足");
                    m.Pay(e.ScaleAmount,11);
                }
                bool hit=false;
                if(option==1 && m.games_ && m.games_.arrayGamesScripts!=null)
                    foreach(var game in m.games_.arrayGamesScripts)
                        if(game && game.developerID==m.myID && !game.typ_contractGame && game.isOnMarket && game.weeksOnMarket<=12 && game.reviewTotal>=90){hit=true;break;}
                summary=option==0?e.ChoiceAText:hit?e.ChoiceBText:e.ChoiceCText;
                OpinionEngine.Pulse(m,"ai.ethics",e.Title,summary,option==0?6:hit?10:-6,option==0?2:hit?6:-4);
            }
            else if(e.EventTypeId==2004)
            {
                summary=option==0?e.ChoiceAText:option==1?e.ChoiceBText:e.ChoiceCText;
                OpinionEngine.Pulse(m,"parent.pressure",e.TargetName,summary,option==0?2:0,option==1?1:-1);
            }
            else return T("当前仅可查看。");
            e.Resolved=true;e.ResolutionText=summary;OpinionEngine.Touch();return summary;
        }
    }
}