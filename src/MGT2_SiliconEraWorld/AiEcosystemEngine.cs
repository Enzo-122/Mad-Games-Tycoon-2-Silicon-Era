using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Mgt2Industry;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // Settle only after training and inference. An idle unit can be delivered only once.
    public static partial class AiEcosystemEngine
    {
        private sealed class Order
        {
            internal int Id, Client, Type, Level, Units, Weeks, Fee;
            internal string Model;
            internal int Cost {get{return Units*310+Level*1000;}}
        }
        private static readonly List<Order> Offers = new List<Order>(3);
        private static readonly FieldInfo StateField = AccessTools.Field(typeof(IndustryPlugin),"State");
        private static readonly FieldInfo MainField = AccessTools.Field(typeof(IndustryPlugin),"Main");
        private static Order contract;
        private static int policy, selectedWeek, settled, refresh, quarter, rank, nextRisk, lastIncome, lastCost, lastUnits, missed, paidThrough;
        public static int Revision {get;private set;}
        internal static float BenchmarkPremium
        {
            get
            {
                var plugin=IndustryPlugin.Instance;
                var main=OwnerMain(plugin);
                return main ? PremiumForRank(LiveRank(main,State(plugin),Week(main)/12)) : 0f;
            }
        }
        private static float PremiumForRank(int place){return place==1 ? .08f : place>=2 && place<=3 ? .04f : 0f;}
        private static string T(string x) {return NativeOptimizationWindow.TranslateForBridge(x);}
        private static int Week(mainScript m) {return (m.year-1976)*48+(m.month-1)*4+Math.Max(0,m.week-1);}
        private static mainScript OwnerMain(IndustryPlugin p) {return p ? MainField.GetValue(p) as mainScript : null;}
        private static AiState State(IndustryPlugin p)
        {
            var state=p ? StateField.GetValue(p) as IndustryState : null;
            return state==null?null:state.ai;
        }
        internal static IndustryState PlayerIndustry(mainScript main)
        {
            var plugin=IndustryPlugin.Instance;
            return main && OwnerMain(plugin)==main ? StateField.GetValue(plugin) as IndustryState : null;
        }
        public static void CollectActivePartners(HashSet<int> ids)
        {
            if (ids == null) return;
            if (contract != null && contract.Weeks > 0 && contract.Client >= 0) ids.Add(contract.Client);
            foreach (IpDealRecord deal in WorldState.IpDeals)
                if (deal != null && !deal.Completed && deal.WeeksLeft > 0 && deal.PartnerId >= 0)
                    ids.Add(deal.PartnerId);

            if (CrossoverEngine.Plans.Count == 0) return;
            mainScript main = SiliconEraWorldPlugin.GetMainCached();
            if (!main) return;
            int week = CrossoverEngine.Week(main);
            foreach (CrossoverPlan plan in CrossoverEngine.Plans)
            {
                if (!plan.Live(week)) continue;
                gameScript host = CrossoverEngine.Find(main, plan.Host);
                gameScript guest = CrossoverEngine.Find(main, plan.Guest);
                if (host && host.ownerID >= 0 && host.ownerID != main.myID) ids.Add(host.ownerID);
                if (guest && guest.ownerID >= 0 && guest.ownerID != main.myID) ids.Add(guest.ownerID);
            }
        }

        internal static void Reset()
        {
            policy=selectedWeek=settled=quarter=paidThrough=-1;
            refresh=rank=nextRisk=lastIncome=lastCost=lastUnits=missed=0;
            contract=null;Offers.Clear();Revision++;
            Architectures.Clear();
            currentRanks=new QuarterRanks();previousRanks=new QuarterRanks();
            newsMask=requestedArchitecture=0;
        }
        internal static void Install(Harmony h)
        {
            Reset();
            Type helper=typeof(IndustryPlugin).Assembly.GetType("Mgt2Industry.AiDevAssist",true);
            h.Patch(AccessTools.Method(typeof(IndustryPlugin),"Tick"),postfix:new HarmonyMethod(typeof(AiEcosystemEngine),"AfterLedger"));
            h.Patch(AccessTools.Method(helper,"Configure"),prefix:new HarmonyMethod(typeof(AiEcosystemEngine),"BeforeConfigure"));
            h.Patch(AccessTools.Method(helper,"CheckControversy"),prefix:new HarmonyMethod(typeof(AiEcosystemEngine),"BeforeControversy"),
                postfix:new HarmonyMethod(typeof(AiEcosystemEngine),"AfterControversy"));
            h.Patch(AccessTools.Method(typeof(AiBusiness),"StartTraining"),prefix:new HarmonyMethod(typeof(AiEcosystemEngine),"BeforeTraining"),
                postfix:new HarmonyMethod(typeof(AiEcosystemEngine),"AfterTraining"));
            h.Patch(AccessTools.Method(typeof(AiBusiness),"QuoteServices"),postfix:new HarmonyMethod(typeof(AiExpansion),"AdjustEnterpriseQuote"));
            h.Patch(AccessTools.Method(helper,"ArtStep"),postfix:new HarmonyMethod(typeof(AiEcosystemEngine),"ArtBonus"));
            h.Patch(AccessTools.Method(helper,"AudioStep"),postfix:new HarmonyMethod(typeof(AiEcosystemEngine),"AudioBonus"));
            Type qa=typeof(IndustryPlugin).Assembly.GetType("Mgt2Industry.AiQaProgress",true);
            h.Patch(AccessTools.Method(qa,"Prefix"),prefix:new HarmonyMethod(typeof(AiEcosystemEngine),"BeforeQa"),
                postfix:new HarmonyMethod(typeof(AiEcosystemEngine),"AfterQa"));
            h.Patch(AccessTools.Method(helper,"CoreStep"),postfix:new HarmonyMethod(typeof(AiEcosystemEngine),"CoreBonus"));
        }
        private static bool BeforeConfigure(IndustryPlugin __0,int __1,bool __2,ref string __3,ref bool __result)
        {
            if(policy!=0 || !__2 || (__1!=2 && __1!=4) || !OpinionEngine.CanWrite(OwnerMain(__0)))return true;
            __3=T("手作认证期间，美术与核心辅助暂停。");__result=false;return false;
        }
        private static bool BeforeControversy(IndustryPlugin __0,int __1,out int __state)
        {
            __state=-1;
            mainScript m=OwnerMain(__0);
            if(!OpinionEngine.CanWrite(m))return true;
            AiState state=State(__0);
            if(policy==0 || (policy==1 && m.money>=Royalty(state) && (__1/12)%5!=0))return false;
            if(ActiveSpecialist(state,4,1) && Rand(__1,m.myID+129,4)!=0)return false;
            if(state!=null)__state=state.controversyCooldownWeeks;
            return true;
        }
        private static void AfterControversy(IndustryPlugin __0,int __state)
        {
            if(__state!=0)return;
            mainScript main=OwnerMain(__0);
            AiState state=State(__0);
            if(OpinionEngine.CanWrite(main) && state!=null && state.controversyCooldownWeeks>0)
                StudioReputationEngine.Observe(main,"ai.controversy",main.GetCompanyName(),0);
        }
        private static void CoreBonus(taskGame __0,ref float __result)
        {
            if(__result<=1f || !__0 || !__0.gS_ || !OpinionEngine.CanWrite(__0.gS_.mS_))return;
            if(policy==2)__result*=1.06f;
            if(ActiveSpecialist(PlayerAi(__0.gS_.mS_),1,3))__result*=1.06f;
        }
        internal static bool ArtisanCertified(gameScript game)
        {
            return policy==0 && game && game.mS_ && game.developerID==game.mS_.myID && !game.typ_contractGame &&
                game.reviewTotal>=80 && selectedWeek>=0 && Week(game.mS_)-selectedWeek>=4 && OpinionEngine.CanWrite(game.mS_);
        }
        private static int Tier(AiState state)
        {
            int tier=0;
            if(state!=null && state.models!=null)
                foreach(AiModel model in state.models)
                    if(Finished(model))tier=Math.Max(tier,model.sizeTier);
            return tier;
        }
        private static int Spare(AiState a)
        {
            if(a==null || a.operationsPaused)return 0;
            return (int)Math.Max(0,Math.Min(15000,a.ownedCompute-Math.Max(0,a.lastWeekUsedCompute-a.lastWeekRentedCompute)));
        }
        private static int Royalty(AiState a){return a==null?2000:(int)Math.Min(500000L,2000L+Math.Max(0L,a.lastWeekRevenue)/40);}
        private static int Rand(int week,int id,int n)
        {
            unchecked {uint x=(uint)(week*1664525+id*1013904223);x^=x>>13;x*=2654435761u;x^=x>>16;return (int)(x%(uint)n);}
        }
        private static string Client(int id)
        {
            RivalProfile r;return WorldState.Rivals.TryGetValue(id,out r)?r.Name:T("企业客户");
        }
        private static readonly string[] JobLabels = {
            "角色对话内核","多语本地化管线","电竞反作弊识别","代码与引擎推理","视觉创意生成","多模态企业平台"
        };
        private static readonly int[] JobTracks = {3,3,4,1,2,0};
        private static string Job(int type){return T(JobLabels[type]);}
        private static void Generate(mainScript m,AiState state,int week,int tier,int spare)
        {
            Offers.Clear();refresh=week+6+Rand(week,m.myID,5);
            LivingWorldAndAiEngine.EnsureRivalsSeeded(m);
            var clients=new List<int>();
            if(m.arrayPublisherScripts!=null)foreach(var p in m.arrayPublisherScripts)
                if(p && p.isUnlocked && !p.isPlayer && !p.tf_geschlossen && !p.IsMyTochterfirma() && WorldState.Rivals.ContainsKey(p.myID))
                    clients.Add(p.myID);
            if(clients.Count==0)return;
            int count=tier==1?2:3;
            for(int i=0;i<count;i++)
            {
                int level=Math.Max(1,tier-i), units=level*4+Math.Min(Math.Max(0,spare-level*4)/3,level*12);
                Offers.Add(new Order{Id=week*4+i+1,Client=clients[(Rand(week,61,clients.Count)+i)%clients.Count],
                    Level=level,Units=units,Type=(week/6+i)%JobLabels.Length,Weeks=12+Rand(week,i+2,13),Fee=Quote(units,level,0f,0f)});
            }
            Order first=Offers[0];
            float unused;
            if(ContractModel(m,state,first,out unused)==null && !state.operationsPaused)
            {
                int original=first.Type;
                for(int offset=1;offset<JobLabels.Length;offset++)
                {
                    first.Type=(original+offset)%JobLabels.Length;
                    if(ContractModel(m,state,first,out unused)!=null)break;
                }
            }
        }
        private static AiModel ContractModel(mainScript main,AiState state,Order order,out float premium)
        {
            premium=0f;
            if(state==null || state.operationsPaused)return null;
            var entries=BuildRanking(main,state,Week(main)/12,JobTracks[order.Type]);
            AiModel best=null;
            for(int i=0;i<entries.Count;i++)
            {
                var entry=entries[i];
                if(entry.Model==null || entry.Model.sizeTier<order.Level)continue;
                float match=ContractMatchPremium(entry.Architecture,JobTracks[order.Type],i+1);
                if(entry.Architecture!=0 && match<=0f)continue;
                if(best!=null && match<=premium)continue;
                best=entry.Model;premium=match;
            }
            return best;
        }
        private static float ContractMatchPremium(int architecture,int track,int place)
        {
            if(architecture>0)return architecture==track ? .18f : 0f;
            return place==1 ? .12f : place>=2 && place<=3 ? .09f : 0f;
        }
        private static int Quote(int units,int level,float benchmark,float match)
        {
            return (int)Math.Round((units*(675+level*105)+level*1750)*(1d+benchmark+match));
        }
        private static void RefreshBenchmark(mainScript main,AiState state,int week)
        {
            int updated=LiveRank(main,state,week/12);
            quarter=week/12;
            if(rank==updated)return;
            rank=updated;
            Revision++;
        }
        private static bool CanDeliver(AiState state,Order order,int tier)
        {
            if(tier<order.Level)return false;
            if(order.Model==null)return true;
            foreach(AiModel model in state.models)
                if(Finished(model) && model.sizeTier>=order.Level &&
                    string.Equals(model.name,order.Model,StringComparison.OrdinalIgnoreCase))return true;
            return false;
        }
        private static void AfterLedger(IndustryPlugin __instance,mainScript __0)
        {
            if(!OpinionEngine.CanWrite(__0) || OwnerMain(__instance)!=__0)return;
            int week=Week(__0);
            var industry=StateField.GetValue(__instance) as IndustryState;
            if(industry==null || industry.clock==null || industry.clock.lastWeek!=week)return;
            BusinessSignals.Observe(__0,industry,week);
            AiState a=industry.ai;
            AiExpansion.AfterMarket(__0,week);
            if(a==null)return;
            if(a.hasTicked && a.lastTickWeek==week && week>settled)
            {
                AiTrainingLabEngine.AfterLedger(__0,industry,week);
                Settle(__0,a,week);
            }
        }
        private static void Settle(mainScript m,AiState a,int week)
        {
            if(!OpinionEngine.CanWrite(m) || a==null || week<=settled || m.year<2015)return;
            settled=week;lastIncome=lastCost=lastUnits=0;Revision++;
            int tier=Tier(a), spare=Spare(a);
            PruneArchitectures(a);
            AiExpansion.MaintainModels(m,a,week);
            UpdateQuarter(m,a,week);
            AwardBenchmarks(m,a,week);
            RefreshBenchmark(m,a,week);
            MaintainDialogueSentiment(m,a,week);
            if(tier==0){Offers.Clear();refresh=0;}
            else if(week>=refresh)Generate(m,a,week,tier,spare);
            if(policy==0)
            {
                a.assistArtAudio=a.assistCoreDev=false;
                if(tier>0 && week%4==0 && week-selectedWeek>=4)
                {WorldState.PlayerSentiment=Math.Min(100,WorldState.PlayerSentiment+1);OpinionEngine.Touch();}
            }
            if(policy==1 && tier>0)
            {
                int fee=Royalty(a);
                if(m.money>=fee)
                {
                    m.Pay(fee,11);lastCost+=fee;paidThrough=week;
                    StudioReputationEngine.Observe(m,"ai.transparent",m.GetCompanyName(),0);
                }
            }
            if(policy==2 && tier>0 && !a.operationsPaused)
            {
                int bonus=(int)Math.Min(250000L,Math.Max(0L,a.lastWeekRevenue-a.lastWeekCost)/15);
                if(bonus>0){m.Earn(bonus,11);lastIncome+=bonus;}
                if(week>=nextRisk && week-selectedWeek>=6)
                {
                    if(!ActiveSpecialist(a,4,1) || Rand(week,m.myID+38,4)==0)
                        DeepEvents.Controversy(m,week,tier);
                    nextRisk=week+18+Rand(week,12,13);
                }
            }
            if(contract==null)return;
            Order c=contract;
            bool delivered=CanDeliver(a,c,tier) && spare>=c.Units && m.money>=c.Cost;
            RivalProfile r;WorldState.Rivals.TryGetValue(c.Client,out r);
            if(delivered)
            {
                m.Pay(c.Cost,11);lastCost+=c.Cost;lastUnits=c.Units;
                m.Earn(c.Fee,11);lastIncome+=c.Fee;
                if(r!=null && c.Weeks%4==0)r.Relation=Math.Min(100,r.Relation+1);
            }
            else {missed++;if(r!=null)r.Relation=Math.Max(-100,r.Relation-1);}
            if(--c.Weeks==0)
            {
                OpinionEngine.Pulse(m,"ai.contract",Client(c.Client),Job(c.Type),missed==0?3:-2,missed==0?4:-2);
                contract=null;
            }
        }
        public static string Execute(int command)
        {
            IndustryPlugin p=IndustryPlugin.Instance;mainScript m=OwnerMain(p);
            if(!OpinionEngine.CanWrite(m)||m.year<2015)return T("当前仅可查看。");
            AiState a=State(p);int tier=Tier(a);
            if(tier==0)return T("请先完成模型训练。");
            int week=Week(m);
            if(command>=0 && command<=2)
            {
                if(command==policy)return "";
                if(selectedWeek>=0 && week-selectedWeek<4)return T("路线调整后需执行满四周。");
                if(command==1 && m.money<Royalty(a))return T("资金不足");
                policy=command;selectedWeek=week;
                if(policy==0)a.assistArtAudio=a.assistCoreDev=false;
                if(policy==2 && nextRisk<=0)nextRisk=week+12+Rand(week,1,13);
                Revision++;return T("经营路线已切换。");
            }
            if(contract!=null || week>=refresh)return T("订单已失效或有合同尚未完成。");
            foreach(Order c in Offers)if(c.Id==command)
            {
                if(c.Level>tier || Spare(a)<c.Units || m.money<c.Cost)return T("模型、闲置算力或现金不足。");
                float match;
                AiModel model=ContractModel(m,a,c,out match);
                if(model==null)return T("没有满足合同架构要求的已完成模型。");
                c.Model=model.name;
                c.Fee=Quote(c.Units,c.Level,PremiumForRank(LiveRank(m,a,week/12)),match+AiExpansion.LicensePremium(model));
                contract=c;Offers.Clear();missed=0;Revision++;
                return T("合同已签署，按周验收。");
            }
            return T("订单已失效或有合同尚未完成。");
        }
        public static int UiRevision(){return Revision;}
        public static string[] Dashboard()
        {
            var p=IndustryPlugin.Instance;var a=State(p);mainScript m=OwnerMain(p);
            if(a==null || !m)return new string[0];
            int week=Week(m);
            if(m.year>=2015 && OpinionEngine.CanWrite(m))RefreshBenchmark(m,a,week);
            var rows=new List<string>();
            rows.Add(policy.ToString());rows.Add(OpinionEngine.CanWrite(m)?"1":"0");
            rows.Add(string.Format(T("季度排名 {0}  ·  合同溢价 {1:P0}  ·  闲置算力 {2}  ·  距换单 {3} 周"),
                rank==0?"—":"#"+rank,PremiumForRank(rank),Spare(a),Math.Max(0,refresh-week)));
            rows.Add(string.Format(T("上周新增收入 $ {0:N0}  ·  支出 $ {1:N0}  ·  交付算力 {2}  ·  缺交 {3} 周"),lastIncome,lastCost,lastUnits,missed));
            rows.Add(T(policy<0?"请选择经营路线。每次选择至少维持四周。":policy==0?"手作认证期间，美术与核心辅助暂停。":policy==1 && paidThrough==week?"本周分成已付，版权风险已降低。":policy==2?"核心研发提速，算力增收，可能引发抵制。":"分成按收入的 2.5% 加 $2,000 收取，欠付时无保护。"));
            if(contract!=null)Append(rows,m,a,contract,true);
            else foreach(Order c in Offers)Append(rows,m,a,c,false);
            return rows.ToArray();
        }
        private static void Append(List<string> rows,mainScript main,AiState state,Order c,bool running)
        {
            float match=0f;
            AiModel model=running ? null : ContractModel(main,state,c,out match);
            int fee=running ? c.Fee : Quote(c.Units,c.Level,PremiumForRank(rank),match+AiExpansion.LicensePremium(model));
            string assigned=running ? c.Model : model==null ? null : model.name;
            string detail=string.Format(T("偏好 {0}  ·  交付模型 {1}"),ArchitectureName(JobTracks[c.Type]),assigned ?? "—");
            if(!running && match>0)detail+="  ·  "+string.Format(T("架构溢价 {0:P0}"),match);
            if(model!=null)detail+="  ·  "+string.Format(T("发布策略溢价 {0:P0}"),AiExpansion.LicensePremium(model));
            rows.Add(running?"-1":c.Id.ToString());
            rows.Add(string.Format(T("{0} · {1}  |  T{2} · {3} 算力 · {4} 周  |  每周 $ {5:N0} − $ {6:N0}"),
                Client(c.Client),Job(c.Type),c.Level,c.Units,c.Weeks,fee,c.Cost)+"\n"+detail);
        }
        internal static void Write(List<string> lines)
        {
            lines.Add("V2AI\tS\t"+string.Join("\t",new int[]{policy,selectedWeek,settled,refresh,quarter,rank,nextRisk,lastIncome,lastCost,lastUnits,missed,paidThrough}));
            if(contract!=null)SaveOrder(lines,contract,true);
            foreach(Order c in Offers)SaveOrder(lines,c,false);
            if(contract!=null && contract.Model!=null)lines.Add("V2AI\tB\t"+contract.Id.ToString(Invariant)+"\t"+EncodeAiName(contract.Model));
            WriteBenchmarks(lines);
        }
        private static void SaveOrder(List<string> lines,Order c,bool active)
        {
            lines.Add("V2AI\t"+(active?"C":"O")+"\t"+string.Join("\t",new int[]{c.Id,c.Client,c.Type,c.Level,c.Units,c.Weeks,c.Fee}));
        }
        internal static void Read(string[] p)
        {
            if(ReadBenchmarks(p))return;
            int orderId;
            if(p.Length==4 && p[1]=="B" && contract!=null && int.TryParse(p[2],out orderId) && orderId==contract.Id)
            {contract.Model=DecodeAiName(p[3],64);return;}
            if(p.Length<9)return;
            int[] x=new int[p.Length-2];
            for(int i=0;i<x.Length;i++)if(!int.TryParse(p[i+2],out x[i]))return;
            if(p[1]=="S" && x.Length==12)
            {
                if(x[0]<-1||x[0]>2||x[5]<0||x[5]>Labs.Length+24)return;
                policy=x[0];selectedWeek=x[1];settled=x[2];refresh=x[3];quarter=x[4];rank=x[5];nextRisk=x[6];
                lastIncome=x[7];lastCost=x[8];lastUnits=x[9];missed=x[10];paidThrough=x[11];
            }
            else if(x.Length==7 && x[0]>2 && x[2]>=0 && x[2]<JobLabels.Length && x[3]>=1 && x[3]<=3 && x[4]>0 && x[4]<=48 && x[5]>0 && x[5]<=24 && x[6]>0 && x[6]<=100000)
            {
                var c=new Order{Id=x[0],Client=x[1],Type=x[2],Level=x[3],Units=x[4],Weeks=x[5],Fee=x[6]};
                if(p[1]=="C")contract=c;else if(p[1]=="O" && Offers.Count<3)Offers.Add(c);
            }
            Revision++;
        }
    }
}
