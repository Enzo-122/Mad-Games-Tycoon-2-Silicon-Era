using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using MiyoStockMarket;
using UnityEngine;

namespace Mgt2PerfFix
{
    // Opt out rather than guessing when a loaded save still lacks relationship data.
    internal static class DormantStudios
    {
        private static ConfigEntry<bool> enabled;
        private static readonly FieldInfo Exclusive=AccessTools.Field(typeof(mainScript),"exkklusivVertragScript_");
        private static readonly HashSet<int> Protected = new HashSet<int>();
        private static readonly HashSet<int> Players = new HashSet<int>();
        private static mainScript active;
        private static int frame;
        private static bool ready;
        private static publisherScript[] members;
        private static Action<HashSet<int>> world, operations;
        private static bool bindingsOk;
        private static readonly HashSet<int> deferred = new HashSet<int>();
        internal static int Skipped;

        internal static void Install(Harmony h, ConfigFile config)
        {
            enabled=config.Bind("Performance","SleepLegacyFillerStudios",true,
                "Pause idle 2026 filler studios in older saves. Never deletes studios or IPs. All multiplayer peers must use the same setting. 旧档闲置填充厂商休眠，联机各端须保持一致。");
            enabled.SettingChanged += delegate { frame=-1; };
            bindingsOk=Bind("Mgt2SiliconEraWorld.AiEcosystemEngine",out world) &
                       Bind("Mgt2SiliconEraOps.ParentAffiliationEngine",out operations);
            h.Patch(AccessTools.Method(typeof(publisherScript),"CreateNewGame2",new[]{typeof(bool),typeof(bool)}),
                prefix:new HarmonyMethod(typeof(DormantStudios),"BeforeCreation"){priority=Priority.First});
            h.Patch(AccessTools.Method(typeof(unlockScript),"CheckUnlock",new[]{typeof(bool)}),
                transpiler:new HarmonyMethod(typeof(DormantStudios),"UnlockLoop"));
        }

        private static bool Bind(string name, out Action<HashSet<int>> handler)
        {
            handler=null;
            Type t=AccessTools.TypeByName(name);
            if(t==null)return true;
            MethodInfo mi=t.GetMethod("CollectActivePartners",BindingFlags.Static|BindingFlags.Public);
            if (mi==null) return false;
            handler=(Action<HashSet<int>>)Delegate.CreateDelegate(typeof(Action<HashSet<int>>),mi,false);
            return handler!=null;
        }

        internal static void Reset()
        {
            active=null;members=null;ready=false;frame=-1;
            deferred.Clear();Players.Clear();Protected.Clear();Skipped=0;
        }

        // Date/role/name checks exclude ID reuse by other packs. Name tags are
        // derived from the original release at build time, not from users' saves.
        private static bool Candidate(publisherScript p)
        {
            if(!p || p.myID<906 || p.myID>4083 || p.isPlayer || !p.developer || p.publisher ||
                p.ownerID!=-1 || p.ownPlatform || p.date_year!=2026 || p.date_month<1 || p.date_month>11 ||
                string.IsNullOrEmpty(p.name_EN)) return false;
            uint key=LegacyStudioNames.Values[p.myID-906];
            if(key==0)return false;
            uint value=2166136261U;
            for(int k=0;k<p.name_EN.Length;k++)value=unchecked((value^p.name_EN[k])*16777619U);
            return key==value;
        }

        private static void CollectShares(StockCompany c)
        {
            if (c==null || c.Shareholders==null) return;
            foreach(int pid in Players)
            {
                long amount;
                if(c.Shareholders.TryGetValue(pid,out amount)&&amount>0) { Protected.Add(c.ID); break; }
            }
            if(c.IsPlayer)
                foreach(var holder in c.Shareholders)
                    if(holder.Value>0)Protected.Add(holder.Key);
        }

        internal static void Refresh(mainScript m)
        {
            if(!ReferenceEquals(active,m) || !ReferenceEquals(members,m.arrayPublisherScripts))
            {
                deferred.Clear();active=m;members=m.arrayPublisherScripts;
            }
            frame=Time.frameCount;
            ready=false;
            Protected.Clear();Players.Clear();
            if (!bindingsOk || members==null || !m.games_ || m.games_.arrayGamesScripts==null ||
                m.arrayPlatformsScripts==null || !m.officeLoaded) return;
            Players.Add(m.myID);
            foreach(var p in members) if(p && p.isPlayer)Players.Add(p.myID);
            Protected.Add(m.exklusivVertrag_ID);
            var exclusive = Exclusive != null ? Exclusive.GetValue(m) as publisherScript : null;
            if(exclusive) Protected.Add(exclusive.myID);
            foreach(var p in m.arrayPlatformsScripts) if(p)Protected.Add(p.ownerID);
            foreach(var g in m.games_.arrayGamesScripts)
            {
                if(!g)continue;
                if(Players.Contains(g.ownerID) || Players.Contains(g.developerID) || Players.Contains(g.publisherID))
                {
                    Protected.Add(g.publisherID); Protected.Add(g.developerID); Protected.Add(g.ownerID);
                }
            }
            foreach(var job in UnityEngine.Object.FindObjectsOfType<contractWork>())
                if(job && job.angenommen) Protected.Add(job.auftraggeberID);
            var manager=StockMarketManager.Instance;
            if (!manager || !manager.IsInitialized || manager.Companies==null) return;
            foreach(var c in manager.Companies) if(c!=null && c.IsPlayer) Players.Add(c.ID);
            foreach(var c in manager.Companies) CollectShares(c);
            if(manager.LimitOrders!=null)foreach(var order in manager.LimitOrders)
                if(order!=null && order.Amount>0)Protected.Add(order.CompanyId);
            if(world!=null)world(Protected);
            if(operations!=null)operations(Protected);
            ready=true;
        }

        internal static bool Sleep(publisherScript p)
        {
            if(enabled==null || !enabled.Value || !Candidate(p))return false;
            var m=p.mS_;
            if(!m || p.exklusive) return false;
            if(frame!=Time.frameCount || !ReferenceEquals(active,m) || !ReferenceEquals(members,m.arrayPublisherScripts))
                Refresh(m);
            return ready && !Protected.Contains(p.myID);
        }
        private static bool BeforeCreation(publisherScript __instance, ref gameScript __result)
        {
            if(!__instance.isUnlocked || !Sleep(__instance))return true;
            __result=null;Skipped++;return false;
        }

        private static bool CountsAgainstLimit(publisherScript p) {return p.isUnlocked && !Sleep(p);}
        private static bool SkipAdmission(publisherScript p)
        {
            if(p.isUnlocked)return true;
            if(Sleep(p))
            {
                if(p.mS_.year==p.date_year && p.mS_.month==p.date_month)deferred.Add(p.myID);
                return true;
            }
            return false;
        }
        private static int AdmissionYear(publisherScript p)
        {
            return deferred.Contains(p.myID) && p.mS_ && p.mS_.year>=p.date_year ? p.mS_.year : p.date_year;
        }
        private static int AdmissionMonth(publisherScript p)
        {
            return deferred.Contains(p.myID) && p.mS_ && p.mS_.year>=p.date_year ? p.mS_.month : p.date_month;
        }

        // Intercept only the publisher admission checks, before the competitor
        // counter is incremented. Keep actual unlock flags and shutdown paths intact.
        private static IEnumerable<CodeInstruction> UnlockLoop(IEnumerable<CodeInstruction> instructions)
        {
            int seen=0;
            var flag=AccessTools.Field(typeof(publisherScript),"isUnlocked");
            var year=AccessTools.Field(typeof(publisherScript),"date_year");
            var month=AccessTools.Field(typeof(publisherScript),"date_month");
            var unlock=AccessTools.Method(typeof(publisherScript),"Unlock");
            bool done=false;
            foreach(var i in instructions)
            {
                string name=null;
                if(!done && i.LoadsField(flag)) name=++seen==1?"CountsAgainstLimit":"SkipAdmission";
                else if(!done && seen==2 && i.LoadsField(year))name="AdmissionYear";
                else if(!done && seen==2 && i.LoadsField(month))name="AdmissionMonth";
                else if(i.Calls(unlock))done=true;
                if(name!=null){i.opcode=OpCodes.Call;i.operand=AccessTools.Method(typeof(DormantStudios),name);}
                yield return i;
            }
            if(!done || seen!=2)throw new InvalidOperationException("Unexpected publisher admission loop.");
        }
    }
}