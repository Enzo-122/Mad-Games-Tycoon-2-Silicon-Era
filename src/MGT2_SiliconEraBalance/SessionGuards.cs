using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MiyoStockMarket;
using UnityEngine.SceneManagement;

[assembly: AssemblyVersion("2.3.2.0")]
[assembly: AssemblyFileVersion("2.3.2.0")]
[assembly: AssemblyInformationalVersion("2.3.2")]

namespace Mgt2SiliconEraBalance
{
    public sealed partial class SiliconEraBalancePlugin
    {
        private static readonly FieldInfo _stockOwner = AccessTools.Field(typeof(StockMarketManager), "mS_");
        private static mainScript _marketOwner;
        private static StockMarketManager _marketSource;
        private static int _marketCount;
        private static FieldInfo _realInstance, _realWeek, _data;
        private static bool _costReported;
        private static readonly Dictionary<string, Series> Curves = new Dictionary<string, Series>(StringComparer.OrdinalIgnoreCase);

        private void InstallSessionGuards()
        {
            var reset = new HarmonyMethod(typeof(SiliconEraBalancePlugin), "ResetSessionCaches", null) { priority = Priority.First };
            _harmony.Patch(AccessTools.Method(typeof(mainScript), "InitNewGame"), prefix:reset);
            _harmony.Patch(AccessTools.Method(typeof(savegameScript), "Load", new[]{typeof(int)}), prefix:reset);
            SceneManager.sceneLoaded += OnSceneLoaded;
            var valuationChanged = new HarmonyMethod(typeof(SiliconEraBalancePlugin), "InvalidateCompanyValuations");
            _harmony.Patch(AccessTools.Method(typeof(games), "SellAllGames"), postfix: valuationChanged);
            _harmony.Patch(AccessTools.Method(typeof(gameScript), "AddIpPoints"), postfix: valuationChanged);
            foreach (Type menu in new[] { typeof(Menu_W_IpHandel_Buy), typeof(Menu_Result_IpVerkauf) })
            {
                var confirm = AccessTools.Method(menu, "BUTTON_Yes");
                if (confirm != null) _harmony.Patch(confirm, postfix: valuationChanged);
            }
            var invalidate = new HarmonyMethod(typeof(SiliconEraBalancePlugin), "InvalidateQuotes", null) { priority = Priority.Last };
            foreach (string name in new[]{"Init","UpdateStocks","CompleteLoad","ExecuteTradeCore"})
                _harmony.Patch(AccessTools.Method(typeof(StockMarketManager), name),postfix:invalidate);

            if (_tHistPlugin!=null && _miHistFind!=null && _miHistBaseline!=null)
            {
                var targets=AccessTools.Method(_tHistPlugin,"PrepareSmallOpeningTargets");
                if(targets!=null)
                    _harmony.Patch(targets,prefix:new HarmonyMethod(typeof(SiliconEraBalancePlugin),"BeforeOpeningTargets"),
                        postfix:new HarmonyMethod(typeof(SiliconEraBalancePlugin),"ScaleOpeningPremium"));
            }
            Type lap = FindType("LaptopBiz.PlayerLaptop");
            if (lap != null)
            {
                var floor = new HarmonyMethod(typeof(SiliconEraBalancePlugin), "MinimumAssemblyCost", null) {priority=Priority.Last};
                _harmony.Patch(AccessTools.PropertyGetter(lap,"AssemblyCashCost"),postfix:floor);
            }
            // IndustryBusiness normally detaches the absolute-price writer. Never reconnect it.
            // Other load orders can leave the original postfix active. Guard the writer itself.
            Type rs=FindType("Mgt2RealStock.RealStockPlugin");
            if (rs==null) return;
            _realInstance=AccessTools.Field(rs,"Instance");
            _realWeek=AccessTools.Field(rs,"lastAppliedWeek");
            _data=AccessTools.Field(rs,"byName");
            var apply=AccessTools.Method(rs,"ApplyRealPrices");
            if(apply!=null && _realWeek!=null && _data!=null)
                _harmony.Patch(apply,prefix:new HarmonyMethod(typeof(SiliconEraBalancePlugin),"UseRelativeReturns"));
        }

        // r47 sets a difficulty floor plus a rank premium. For tiny estimates
        // soften the premium at issuance only. Keep the ordering and the established
        // 1.5 to 2.5 times starting-capital band. Never resize existing holdings.
        private static void BeforeOpeningTargets(Dictionary<int,long> ___smallOpeningTargets, out bool __state)
        {
            // The original is a lazy initializer and returns immediately for subsequent lookups.
            __state = ___smallOpeningTargets == null;
        }

        private static void ScaleOpeningPremium(bool __state, mainScript __0, int ___scenario, Dictionary<int,long> ___smallOpeningTargets)
        {
            if(!__state || !__0 || ___scenario!=2020 || __0.year!=2020 || __0.multiplayer ||
                ___smallOpeningTargets==null || ___smallOpeningTargets.Count==0) return;
            const long floor=37500000L;
            const long fullPremium=1000000L;
            int ym=__0.year*100+__0.month;
            var keys=new List<int>(___smallOpeningTargets.Keys);
            foreach(int id in keys)
            {
                long initial=___smallOpeningTargets[id];
                if(initial<=floor || initial>62500000L)continue;
                var profile=_miHistFind.Invoke(null,new object[]{__0,id});
                if(profile==null)continue;
                long estimate=(long)_miHistBaseline.Invoke(null,new object[]{profile,ym,true,true,true,true,true});
                if(estimate<=0 || estimate>=fullPremium)continue;
                long premium=(initial-floor)*estimate/fullPremium;
                ___smallOpeningTargets[id]=floor+Math.Max(1000L,((premium+500L)/1000L)*1000L);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            ResetCompanyValuationCache();
        }
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode==LoadSceneMode.Single) ResetSessionCaches();
        }

        private static void InvalidateQuotes()
        {
            _cachedMarketStamp=-1;
            _marketCount=0;
            _marketCapById.Clear();
        }


        private static void ResetSessionCaches()
        {
            SidecarRecoveryGuard.ResetSession();
            InvalidateQuotes();
            ResetIpValuationCache();
            ResetCompanyValuationCache();
            _marketOwner=null;
            _marketSource=null;
            _qualityBoostApplied.Clear();
            _nextEcoRefresh=-1f;
            _aiMaxTier=_gpuDriverOptCount=0;
            _aiOwnedCompute=_gpuBrandRep=_aiPower=0f;
            _aiCoreOn=_aiArtOn=_aiQaOn=_gpuActiveOnMarket=false;
            _gpuInstalled=0;
            _costReported=_loggedMarketErr=false;
            Curves.Clear();
            object real=_realInstance==null?null:_realInstance.GetValue(null);
            if(real!=null && _realWeek!=null) _realWeek.SetValue(real,-1);
        }

        private static void MinimumAssemblyCost(ref int __result)
        {
            if (__result>0) return;
            __result=1;
            if(_costReported) return;
            _costReported=true;
            Log.LogInfo("Assembly charge clamped to one after part credits.");
        }

        // The stock calendar has five slots per month. The old 1976 + index/48
        // decoder yields year 4501 in a 2020 save. Read the actual calendar.
        private sealed class Series
        {
            internal List<int> Years;
            internal List<float> Prices;
            internal int Ipo;

            internal double Rate(int year,int month,int week)
            {
                if(Years==null || Prices==null || Years.Count!=Prices.Count || Years.Count<2 ||
                    Ipo<0 || year<Ipo || year<=Years[0] || year>Years[Years.Count-1]) return 1;
                int i=Years.BinarySearch(year);
                if(i<0)i=~i;
                if(i<1 || i>=Years.Count) return 1;
                double a=Prices[i-1], b=Prices[i];
                if(!(a>0 && b>0) || double.IsInfinity(a+b)) return 1;
                int weeks=(Years[i]-Years[i-1])*48;
                if(weeks<=0 || week<1 || week>4 || month<1 || month>12) return 1;
                int slot=(year-Years[i-1]-1)*48+(month-1)*4+week;
                double step=(b-a)/weeks;
                return Math.Max(.90, Math.Min(1.10,1+step/(a+step*(slot-1))));
            }
        }

        private static void ReadSeries(IDictionary prices)
        {
            if(prices==null) return;
            foreach(DictionaryEntry entry in prices)
            {
                if(entry.Value==null || !(entry.Key is string))continue;
                Type type=entry.Value.GetType();
                var years=type.GetField("Years");var quotes=type.GetField("Prices");var ipo=type.GetField("IpoYear");
                if(years==null || quotes==null || ipo==null)continue;
                Curves[(string)entry.Key]=new Series{Years=years.GetValue(entry.Value) as List<int>,
                    Prices=quotes.GetValue(entry.Value) as List<float>, Ipo=(int)ipo.GetValue(entry.Value)};
            }
        }

        private static bool UseRelativeReturns(object __instance,StockMarketManager __0)
        {
            if(__0==null || !__0.IsInitialized || __0.Companies==null) return false;
            var main=_stockOwner.GetValue(__0) as mainScript;
            if(!main || main.multiplayer || MarketCalendar.IsClosed(main))return false;
            int stamp=__0.GetCurrentGameWeek();
            if(stamp==(int)_realWeek.GetValue(__instance))return false;
            _realWeek.SetValue(__instance,stamp);
            if(Curves.Count==0)ReadSeries(_data.GetValue(__instance) as IDictionary);
            foreach(var sc in __0.Companies)
            {
                Series series;
                if(sc==null || sc.IsPlayer || !sc.IsListed || sc.StockShares<=0 || string.IsNullOrEmpty(sc.Name) ||
                    !Curves.TryGetValue(sc.Name,out series) || sc.Candles==null || sc.Candles.Count==0) continue;
                var bar=sc.Candles[sc.Candles.Count-1];
                if(bar==null || bar.year!=main.year || bar.month!=main.month || bar.week!=main.week ||
                    !(bar.open>0) || !(sc.CurrentPrice>0) || float.IsInfinity(sc.CurrentPrice)) continue;
                double ratio=series.Rate(main.year,main.month,main.week);
                if(ratio==1)continue;
                // A bounded weekly return on the in-game price, never a split-adjusted absolute close.
                float price=(float)Math.Max(.01,sc.CurrentPrice*ratio);
                if(!(price>0) || (double)price*sc.StockShares>=long.MaxValue)continue;
                bar.close=sc.CurrentPrice=price;
                bar.high=Math.Max(bar.high,price);
                bar.low=Math.Min(bar.low,price);
                if(sc.PriceHistory!=null && sc.PriceHistory.Count>0)sc.PriceHistory[sc.PriceHistory.Count-1]=price;
                if(sc.TradingYear==main.year)
                {
                    sc.YearClosePrice=price;
                    sc.YearLowPrice=sc.YearLowPrice>0?Math.Min(sc.YearLowPrice,price):price;
                    sc.YearHighPrice=Math.Max(sc.YearHighPrice,price);
                }
                if(price>sc.AllTimeHigh){sc.AllTimeHigh=price;sc.AllTimeHighWeek=stamp;}
                if(sc.AllTimeLow<=0 || price<sc.AllTimeLow){sc.AllTimeLow=price;sc.AllTimeLowWeek=stamp;}
                long cap=sc.MarketCap;
                sc.AllTimeHighCap=Math.Max(sc.AllTimeHighCap,cap);
                sc.AllTimeLowCap=sc.AllTimeLowCap<=0?cap:Math.Min(sc.AllTimeLowCap,cap);
            }
            InvalidateQuotes();
            return false;
        }
    }
}
