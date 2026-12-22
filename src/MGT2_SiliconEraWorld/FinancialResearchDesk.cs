using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using HarmonyLib;
using MiyoStockMarket;

namespace Mgt2SiliconEraWorld
{
    // Forecasts never feed back into prices. The only write outside the desk is an ordinary
    // company expense. Use a private deterministic hash, never Unity's market RNG.
    internal static class FinancialResearchDesk
    {
        internal sealed class Pick
        {
            internal int Id, Signal, Risk;
            internal string Name;
            internal float Price;
            internal bool Up, Focus;
            internal double Strength;
            internal int Band = -1, Rank;
            internal long Cap;
        }

        internal static readonly List<Pick> Report = new List<Pick>(10);
        internal static int Level, Hits, Trials, FocusHits, FocusTrials, Skipped, LastHits, LastTrials, ReportLevel;
        internal static int Published = -1, Processed = -1;
        internal static bool Paused, Ai;
        internal static long LastBill;
        private static readonly Dictionary<int,long> Anchors = new Dictionary<int,long>();
        private static int _anchorMonth;
        private static MethodInfo _find, _baseline;
        private static FieldInfo _industry, _state, _ai, _owned, _fleet;
        private static bool _warned;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly long[] Setups = {0,1500000,4500000,12000000};
        private static readonly long[] Maintenance = {0,27500,75000,175000};
        internal static readonly int[] Counts = {0,5,8,10};
        internal static readonly int[] Targets = {0,55,65,72};

        internal static void Install(Harmony h)
        {
            Type history = AccessTools.TypeByName("Mgt2HistoricalMarket.HistoricalMarketPlugin");
            if (history != null)
            {
                _find = AccessTools.Method(history,"Find",new Type[]{ typeof(mainScript), typeof(int) });
                _baseline = AccessTools.Method(history,"BaselineValue");
            }
            Type industry = AccessTools.TypeByName("Mgt2Industry.IndustryPlugin");
            if (industry != null)
            {
                _industry = AccessTools.Field(industry,"Instance");
                _state = AccessTools.Field(industry,"State");
                if (_state != null)
                {
                    _ai = AccessTools.Field(_state.FieldType,"ai");
                    _fleet = AccessTools.Field(_state.FieldType,"fleetCompute");
                    if (_ai != null) _owned = AccessTools.Field(_ai.FieldType,"ownedCompute");
                }
            }
            var hook = new HarmonyMethod(typeof(FinancialResearchDesk),"AfterMarket");
            hook.priority = Priority.Last;
            hook.after = new[] { "mgt2.realstock", "mgt2.siliconerabalance.stockrepair" };
            h.Patch(AccessTools.Method(typeof(StockMarketManager),"UpdateStocks"), postfix:hook);
            FinancialDeskWindow.Install(h);
        }

        internal static void Reset()
        {
            Report.Clear();
            Watch.Clear(); Tracking.Clear();
            Anchors.Clear();
            _anchorMonth = Level = Hits = Trials = FocusHits = FocusTrials = Skipped = LastHits = LastTrials = ReportLevel = 0;
            Published = Processed = -1;
            Paused = Ai = false;
            LastBill = 0;
        }

        internal static bool HasCompute()
        {
            if (_industry == null || _state == null) return false;
            object instance = _industry.GetValue(null);
            object state = instance == null ? null : _state.GetValue(instance);
            if (state == null) return false;
            object ai = _ai == null ? null : _ai.GetValue(state);
            return (ai != null && _owned != null && Convert.ToSingle(_owned.GetValue(ai)) > 0f)
                || (_fleet != null && Convert.ToSingle(_fleet.GetValue(state)) > 0f);
        }

        internal static long Cost(int year, int tier, bool weekly, bool compute)
        {
            double scale = Math.Max(.08, Math.Min(1, Math.Pow(1.058, year - 2020)));
            double amount = weekly ? Maintenance[tier] : Setups[tier];
            return (long)Math.Round(amount * scale * (weekly && tier == 3 && compute ? .8 : 1));
        }

        internal static string Upgrade(mainScript main)
        {
            if (main == null || main.multiplayer) return "联机模式只读";
            if (Level >= 3) return "已达最高等级";
            var market = StockMarketManager.Instance;
            if (market == null || !market.IsInitialized || market.Companies == null || market.Companies.Count == 0)
                return "等待行情更新";
            long amount = Cost(main.year,Level+1,false,false);
            if (main.money < amount) return "公司资金不足";
            main.Pay(amount,12);
            Level++;
            // Establishment includes the first issue. Upgrades never reroll a published issue.
            if (Level == 1 && !MarketCalendar.IsClosed(main))
                Publish(main, market, market.GetCurrentGameWeek(), true);
            return ReportLevel == Level ? "本周研报已发布" : "升级将在下期研报生效";
        }

        private static void AfterMarket(StockMarketManager __instance, mainScript ___mS_, bool ___loadSessionPending)
        {
            if (Level == 0 || ___mS_ == null || ___mS_.multiplayer || ___loadSessionPending ||
                !__instance.IsInitialized || __instance.Companies == null || MarketCalendar.IsClosed(___mS_)) return;
            try
            {
                int week = __instance.GetCurrentGameWeek();
                if (week <= Processed || __instance != StockMarketManager.Instance) return;
                bool settled = false;
                foreach (StockCompany co in __instance.Companies)
                    if (Eligible(co) && co.LastProcessedGameWeek == week) { settled = true; break; }
                if (!settled) return;
                Publish(___mS_,__instance,week,Published<0);
                FinancialDeskWindow.Refresh("");
            }
            catch (Exception ex)
            {
                if (!_warned) { _warned = true; SiliconEraWorldPlugin.Log.LogWarning("Research desk: " + ex.Message); }
            }
        }

        internal const int WatchLimit = 5;
        internal static readonly List<int> Watch = new List<int>(WatchLimit);
        internal static readonly List<Pick> Tracking = new List<Pick>(WatchLimit);

        internal static bool ToggleWatch(mainScript main,int id)
        {
            if (!main || main.multiplayer || Level <= 0) return false;
            if (Watch.Remove(id)) return true;
            if (Watch.Count >= WatchLimit) return false;
            var manager = StockMarketManager.Instance;
            if (manager == null || manager.Companies == null) return false;
            foreach (var company in manager.Companies)
                if (Eligible(company) && company.ID == id) { Watch.Add(id); return true; }
            return false;
        }

        internal static bool Eligible(StockCompany c)
        {
            return c != null && !c.IsPlayer && c.IsListed && c.StockShares > 0 &&
                c.CurrentPrice > 0 && !float.IsInfinity(c.CurrentPrice) && (c.Script == null || !c.Script.tf_geschlossen);
        }

        private static void Score(Dictionary<int,StockCompany> live, int week)
        {
            LastHits = LastTrials = 0;
            foreach (Pick p in Report)
            {
                StockCompany c;
                if (!live.TryGetValue(p.Id,out c) || c.LastProcessedGameWeek != week) { Skipped++; continue; }
                double adjusted = p.Price;
                if (c.CorporateEvents != null)
                    foreach (var ev in c.CorporateEvents)
                        if (ev != null && ev.GameWeek > Published && ev.GameWeek <= week &&
                            (ev.Type == CorporateActionType.Split || ev.Type == CorporateActionType.ReverseSplit) &&
                            ev.OldShares > 0 && ev.NewShares > 0) adjusted *= (double)ev.OldShares / ev.NewShares;
                if (Math.Abs(c.CurrentPrice - adjusted) < .0001) { Skipped++; continue; }
                LastTrials++;
                bool correct = (c.CurrentPrice > adjusted) == p.Up;
                if (correct) LastHits++;
                if (p.Focus) { FocusTrials++; if (correct) FocusHits++; }
            }
            Trials += LastTrials;
            Hits += LastHits;
        }

        private static long Anchor(mainScript m, StockCompany c)
        {
            int month = m.year*100 + m.month;
            if (_anchorMonth != month) { Anchors.Clear(); _anchorMonth = month; }
            long amount;
            int id = c.Script == null ? c.ID : c.Script.myID;
            if (Anchors.TryGetValue(id,out amount)) return amount;
            if (_find != null && _baseline != null)
            {
                object profile = _find.Invoke(null,new object[]{m,id});
                if (profile != null) amount = (long)_baseline.Invoke(null,new object[]{profile,month,true,true,true,true,true});
            }
            Anchors[id] = amount;
            return amount;
        }

        private static double Noise(int id, int week)
        {
            unchecked
            {
                uint z = (uint)week * 2654435761u ^ (uint)id * 2246822519u ^ 0x9731d45du;
                z ^= z >> 16; z *= 0x7feb352du; z ^= z >> 15; z *= 0x846ca68bu; z ^= z >> 16;
                return (z / 2147483648.0) - 1.0;
            }
        }
        private static double Bound(double x) { return Math.Max(-1,Math.Min(1,x)); }
        private static double Trend(StockCompany c, out double volatility)
        {
            volatility = 0;
            var h = c.PriceHistory;
            if (h == null || h.Count < 2) return 0;
            double sum = 0;
            int n = Math.Min(h.Count-1,4);
            for (int i=h.Count-n; i<h.Count; i++)
            {
                if (h[i-1] <= 0) continue;
                double move = Bound((h[i]/h[i-1]-1.0)*8);
                volatility = Math.Max(volatility,Math.Abs(move));
                sum += move;
            }
            return Bound(sum/n*2.4);
        }

        // Compare the last quote with its own trailing geometric average. Normalize
        // by recent realized volatility. Never ask a simulator for a future price.
        private static double Reversion(StockCompany c, out double dispersion)
        {
            var h = c.PriceHistory;
            double mean = 0, sum = 0, latest = c.CurrentPrice;
            int count = 0;
            if (h != null)
                for (int i=h.Count-1; i>=0 && count<64; --i)
                {
                    double old = h[i];
                    if (old <= 0 || double.IsInfinity(old) || double.IsNaN(old)) break;
                    double change = Math.Log(latest / old);
                    if (Math.Abs(change) > .45) break; // split / change of pricing basis
                    if (count <= 10) sum += change*change;
                    mean += Math.Log(old / c.CurrentPrice);
                    latest = old;
                    count++;
                }
            dispersion = count < 3 ? .04 : Math.Sqrt(.0004 + .70 * sum / Math.Min(10,count-1));
            return count < 2 ? 0 : (mean / count) / dispersion;
        }

        internal static int ByCapital(StockCompany a, StockCompany b)
        {
            int order = b.MarketCap.CompareTo(a.MarketCap);
            return order != 0 ? order : a.ID.CompareTo(b.ID);
        }

        internal static int BandAt(int rank,int count)
        {
            return rank < (3*count+9)/10 ? 0 : rank < (7*count+9)/10 ? 1 : 2;
        }

        // Missing candles are neutral. Sparse turnover is not a strong buy signal.
        private static double Liquidity(StockCompany company)
        {
            var bars=company.Candles;
            if (bars==null || bars.Count==0) return .5;
            double traded=0;
            int n=0;
            for(int i=bars.Count-1;i>=0 && n<4;i--)
            {
                var candle=bars[i];
                if (candle==null) continue;
                traded+=Math.Max(0L,candle.volume);
                n++;
            }
            if(n==0) return .5;
            return Math.Min(1.0,Math.Sqrt(traded / n / Math.Max(1.0,company.StockShares*.003)));
        }

        private static void SelectIssue(List<Pick> candidates, List<Pick> issue, int size)
        {
            candidates.Sort(delegate(Pick a,Pick b) {
                int cmp=b.Strength.CompareTo(a.Strength);
                return cmp==0?a.Id.CompareTo(b.Id):cmp;
            });
            int[] quota = size==5 ? new[]{3,1,1} : size==8 ? new[]{4,3,1} : new[]{5,3,2};
            // Cover market leaders even when the strongest signals within the upper
            // 30% cluster just above its boundary. This does not alter their forecasts.
            int leaders=(quota[0]+1)/2;
            for(int pass=0;pass<2;pass++)
            {
                int eligible=pass==0 ? 10 : (candidates.Count+19)/20;
                int target=pass==0?1:leaders;
                foreach(var p in candidates)
                {
                    if(issue.Count>=target)break;
                    if(p.Band!=0 || p.Rank>=eligible || issue.Contains(p))continue;
                    issue.Add(p);quota[0]--;
                }
            }
            // On smaller markets only the two larger bands may fill empty slots.
            for (int band=0;band<3;band++)
                foreach (Pick pick in candidates)
                {
                    if (quota[band]==0) break;
                    if (pick.Band!=band || issue.Contains(pick)) continue;
                    issue.Add(pick);
                    quota[band]--;
                }
            foreach (Pick pick in candidates)
            {
                if (issue.Count==size) break;
                if (pick.Band<2 && !issue.Contains(pick)) issue.Add(pick);
            }
        }

        private static void Publish(mainScript m, StockMarketManager market, int week, bool included)
        {
            if (Level <= 0 || week <= Processed || m.multiplayer) return;
            var live = new Dictionary<int,StockCompany>();
            double index = 0, weight = 0;
            foreach (var c in market.Companies)
            {
                if (!Eligible(c)) continue;
                live[c.ID] = c;
                double unused;
                double w = Math.Sqrt(Math.Max(1,c.MarketCap));
                index += Trend(c,out unused)*w;
                weight += w;
            }
            if (live.Count == 0) return;
            index /= Math.Max(1,weight);
            bool ai = Level == 3 && HasCompute();
            long bill = included ? 0 : Cost(m.year,Level,true,ai);
            var releases = new Dictionary<int,double>();
            if (m.games_ != null && m.games_.arrayGamesScripts != null)
                foreach (var g in m.games_.arrayGamesScripts)
                {
                    if (g == null || !g.isOnMarket || g.weeksOnMarket > 3 || g.reviewTotal < 1) continue;
                    double v = Bound((g.reviewTotal-65)/30.0);
                    releases[g.developerID] = v;
                    if (g.publisherID >= 0 && g.publisherID != g.developerID) releases[g.publisherID] = v*.7;
                }

            var next = new List<Pick>(10);
            var ranked = new List<StockCompany>(live.Values);
            ranked.Sort(ByCapital);
            int n = ranked.Count;
            double median = Math.Max(1.0,(ranked[n/2].MarketCap + (double)ranked[(n-1)/2].MarketCap)*.5);
            var candidates = new List<Pick>(n);
            if (included || bill <= m.money)
            for (int rank=0;rank<n;rank++)
            {
                StockCompany c = ranked[rank];
                double liquidity=Liquidity(c);
                double depth=Math.Min(1.0, Math.Max(0.0,c.MarketCap/(median*.15)));
                double sizeWeight=.9+.2*(n-rank)/(double)n;
                double vol, launch;
                double trend = Trend(c,out vol);
                int publisher = c.Script == null ? c.ID : c.Script.myID;
                releases.TryGetValue(publisher,out launch);
                long basis = Anchor(m,c);
                double ratio = basis > 0 ? (double)c.MarketCap / basis : 1;
                double value = Bound(1-ratio);
                double dispersion;
                double reversion = Reversion(c,out dispersion);
                double revenue = Bound((c.CurrentWeeklyRevenue - (double)c.PreviousWeeklyRevenue) /
                    Math.Max(10000.0,Math.Abs((double)c.PreviousWeeklyRevenue)));
                double ops = Bound(9*(c.LastSalesEffect+c.LastSalesMomentum+c.LastHardwareMomentum+c.LastFanMomentum));
                bool distress = c.Cash < 0 || (c.CurrentActiveGames == 0 && c.PreviousActiveGames > 0 && revenue < -.5);
                // Mean reversion matters more when firm-wide price moves overwhelm
                // fundamentals. Give a genuine sales shock or launch independent weight.
                double operating = 1.25*ops + .44*revenue + 1.0*launch - (distress ? 1.45 : 0);
                double fairGap = basis <= 0 ? 0 : .22*value / dispersion;
                // The annual opening price is a public, split-adjusted reference used by
                // the hardware economy. Normalize deviations by realized volatility.
                double anchor = c.YearOpenPrice > 0 && !float.IsInfinity(c.YearOpenPrice)
                    ? Bound(Math.Log(c.YearOpenPrice / (double)c.CurrentPrice)) / dispersion : reversion;
                double signal = .80*anchor + .20*reversion + .14*fairGap + operating - .20*trend + .10*index;
                // The senior team estimates how much of the latest revenue is sustainable.
                // With a data centre, compare the continuation and fade scenarios against
                // the actual sales trend. All inputs belong to the published week or earlier.
                double coverage = 0;
                if (Level == 3 && c.YearOpenPrice > 0 && !float.IsInfinity(c.YearOpenPrice))
                {
                    double reference = Math.Max(1000.0,(double)c.YearOpenPrice*c.StockShares);
                    double now = Math.Max(0.0,c.CurrentWeeklyRevenue);
                    double prior = Math.Max(0.0,c.PreviousWeeklyRevenue);
                    double sustainable = .65*now + .35*Math.Min(now,prior);
                    if (ai)
                    {
                        double demand = Bound(c.LastSalesMomentum + c.LastHardwareMomentum);
                        double carry = Math.Max(-.25,Math.Min(.15,.24*revenue + .25*demand + .12*launch));
                        sustainable = now*(1+carry);
                    }
                    coverage = Math.Log(1+Math.Min(1.0,150.0*sustainable/reference))/dispersion;
                    coverage *= (.18 + .82*depth)*(.36+.64*liquidity);
                    double normalized = anchor + coverage + (.001-.5*dispersion*dispersion)/(.04*dispersion);
                    double evidence = ai ? .92 : .72;
                    signal = evidence*normalized + (1-evidence)*signal + .75*operating + .06*fairGap;
                    if (distress) signal -= .5;
                }
                if (double.IsNaN(signal) || double.IsInfinity(signal)) continue;
                double strength = Math.Abs(signal);
                double priority=strength * sizeWeight * (.80+.20*liquidity) * (.30+.70*depth);
                int reason = distress ? 5 : Math.Abs(launch) >= .45 ? 2 : coverage > Math.Abs(anchor) || Math.Abs(operating) > Math.Abs(reversion) ? 1 :
                    Math.Abs(anchor) > 1 ? 7 : Math.Abs(fairGap) > Math.Abs(reversion) ? 3 :
                    Math.Abs(reversion) > 1 ? 6 : Math.Abs(trend) > .05 ? 0 : 4;
                // The target is a calibration goal, never a fabricated hit. Noise is fixed
                // by company and issue so reopening the UI or save cannot reroll the call.
                double noise = Level == 1 ? 2.20 : Level == 2 ? 1.01 : ai ? .42 : .74;
                // Strong calls are tagged up front. All ten calls still count in the main rate.
                bool focus = Level == 3 && strength >= (ai ? 13.5 : 12.0);
                var pick = new Pick { Id = c.ID, Price = c.CurrentPrice, Signal = reason, Strength = priority, Rank=rank, Band=BandAt(rank,n), Cap=c.MarketCap,
                    Focus = focus, Up = signal + Noise(c.ID,week)*noise*(1.7+.74*strength) >= 0,
                    Risk = distress ? 3 : ratio > 1.55 ? 2 : vol > .64 ? 1 : 0,
                    Name = c.Script != null && !string.IsNullOrEmpty(c.Script.name_EN) ? c.Script.name_EN : c.Name };
                candidates.Add(pick);
            }
            SelectIssue(candidates,next,Counts[Level]);
            // Watch coverage is independent of both the quotas and the scoring denominator.
            Tracking.Clear();
            foreach (var pick in candidates) if (Watch.Contains(pick.Id)) Tracking.Add(pick);
            Processed = week;
            Score(live,week);
            Report.Clear();
            Paused = next.Count == 0;
            LastBill = 0;
            if (Paused) return;
            if (bill > 0) m.Pay(bill,12);
            LastBill = bill;
            Ai = ai;
            ReportLevel = Level;
            Published = week;
            Report.AddRange(next);
        }

        internal static void WriteState(StringBuilder b)
        {
            if (Level <= 0) return;
            b.Append("DESK\t").Append(Level).Append('\t').Append(Published).Append('\t').Append(Processed)
             .Append('\t').Append(Hits).Append('\t').Append(Trials).Append('\t').Append(Skipped)
             .Append('\t').Append(LastHits).Append('\t').Append(LastTrials).Append('\t').Append(ReportLevel)
             .Append('\t').Append(Ai?1:0).Append('\t').Append(Paused?1:0).Append('\t').Append(LastBill)
             .Append('\t').Append(FocusHits).Append('\t').Append(FocusTrials).AppendLine();
            foreach (var id in Watch) b.Append("DESKW\t").Append(id).AppendLine();
            WritePicks(b,Report,"DESKP\t");
            WritePicks(b,Tracking,"DESKT\t");
        }

        private static void WritePicks(StringBuilder b,List<Pick> source,string tag)
        {
            foreach (var p in source)
                b.Append(tag).Append(p.Id).Append('\t').Append(p.Price.ToString("R",Inv))
                 .Append('\t').Append(p.Up?1:0).Append('\t').Append(p.Signal).Append('\t').Append(p.Risk)
                 .Append('\t').Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(p.Name ?? ""))).Append('\t').Append(p.Focus?1:0)
                 .Append('\t').Append(p.Band).Append('\t').Append(p.Cap).AppendLine();
        }

        internal static bool ReadStateRow(string[] c)
        {
            if (c[0] != "DESK" && c[0] != "DESKP" && c[0] != "DESKW" && c[0] != "DESKT") return false;
            try
            {
                if (c[0] == "DESK" && c.Length >= 13)
                {
                    Level = Math.Min(3, Math.Max(0,int.Parse(c[1],Inv)));
                    Published = int.Parse(c[2],Inv); Processed = int.Parse(c[3],Inv);
                    Trials = Math.Max(0,int.Parse(c[5],Inv)); Hits = Math.Max(0,Math.Min(Trials,int.Parse(c[4],Inv)));
                    Skipped = Math.Max(0,int.Parse(c[6],Inv));
                    LastTrials = Math.Max(0,Math.Min(10,int.Parse(c[8],Inv)));
                    LastHits = Math.Max(0,Math.Min(LastTrials,int.Parse(c[7],Inv)));
                    ReportLevel = Math.Max(0,Math.Min(Level,int.Parse(c[9],Inv)));
                    Ai = c[10]=="1"; Paused = c[11]=="1"; LastBill = Math.Max(0,long.Parse(c[12],Inv));
                    if (c.Length >= 15)
                    {
                        FocusTrials = Math.Min(Trials,Math.Max(0,int.Parse(c[14],Inv)));
                        FocusHits = Math.Min(FocusTrials,Math.Max(0,int.Parse(c[13],Inv)));
                    }
                }
                else if (c[0]=="DESKW" && c.Length>=2 && Watch.Count<WatchLimit)
                {
                    int id=int.Parse(c[1],Inv);
                    if (!Watch.Contains(id)) Watch.Add(id);
                }
                else if (c.Length>=7 && ((c[0]=="DESKP" && Report.Count<Counts[ReportLevel]) ||
                         (c[0]=="DESKT" && Tracking.Count<WatchLimit)))
                {
                    var p = new Pick { Id=int.Parse(c[1],Inv), Price=float.Parse(c[2],Inv), Up=c[3]=="1",
                        Signal=int.Parse(c[4],Inv), Risk=int.Parse(c[5],Inv), Focus=c.Length>7 && c[7]=="1", Name=Encoding.UTF8.GetString(Convert.FromBase64String(c[6])) };
                    if (p.Price>0 && !float.IsInfinity(p.Price) && p.Signal>=0 && p.Signal<8 && p.Risk>=0 && p.Risk<4)
                    {
                        if (c.Length>=10) { p.Band=Math.Max(-1,Math.Min(2,int.Parse(c[8],Inv))); p.Cap=long.Parse(c[9],Inv); }
                        if (c[0]=="DESKP") Report.Add(p);
                        else if (Watch.Contains(p.Id)) Tracking.Add(p);
                    }
                }
            }
            catch (FormatException) { if (c[0]=="DESK") Reset(); }
            catch (OverflowException) { if (c[0]=="DESK") Reset(); }
            return true;
        }
    }
}
