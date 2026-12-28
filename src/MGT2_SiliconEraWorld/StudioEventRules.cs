using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal static partial class IndustryEventsEngine
    {
        // Each interval has its own endpoints. Do not interpolate across a platform-generation break.
        private static long Ramp(int year, int first, int last, long lo, long hi)
        {
            if (year <= first) return lo;
            if (year >= last) return hi;
            return lo + ((hi - lo) * (year - first) + (last - first) / 2) / (last - first);
        }
        internal static long EventBase(int year)
        {
            if (year <= 1982) return Ramp(year, 1976, 1982, 18000, 45000);
            if (year <= 1992) return Ramp(year, 1983, 1992, 60000, 220000);
            if (year <= 2004) return Ramp(year, 1993, 2004, 300000, 1200000);
            if (year <= 2014) return Ramp(year, 2005, 2014, 1500000, 4500000);
            return Ramp(year, 2015, 2035, 5000000, 18000000);
        }

        internal static long Quote(long amount, int mode, bool income)
        {
            int rate = income ? (mode == 1 ? 60 : mode == 2 ? 130 : 100) : (mode == 1 ? 135 : mode == 2 ? 85 : 100);
            return (Math.Max(0L, Math.Min(amount, 18000000L)) * rate + 50L) / 100L;
        }

        // 0..7 are the original dilemmas. Entries 8..11 cover the studio's early years.
        private static readonly int[,] CostPercent = {
            {100,25,0},{100,0,0},{100,200,0},{0,50,0},{100,200,0},{0,0,0},
            {100,0,0},{100,10,0},{25,8,0},{18,4,0},{60,8,22},{32,0,10}
        };
        internal static long ChoiceCost(IndustryEventDilemma e, int option)
        {
            return Quote(e.ScaleAmount, e.QuotePreset, false) * CostPercent[e.EventTypeId, option] / 100L;
        }

        internal static int Eligibility(int year, int fans, int released, int staff, bool platform,
            bool active, bool development, bool patent, bool reviewed, bool classic, long money)
        {
            if (year < 1976) return 0;
            int types = 1 << 8;
            if (year >= 2008 && active && fans >= 5000) types |= 1 << 0;
            if (released >= 1 && staff >= 8) types |= 1 << 1;
            if (year >= 1998 && (fans >= 150000 || platform || released >= 5)) types |= 1 << 2;
            if (development && (released > 0 || fans >= 2000)) types |= 1 << 3;
            if (year >= 1992 && (released >= 2 || patent)) types |= 1 << 4;
            if ((released >= 2 || reviewed) && fans >= 8000) types |= 1 << 5;
            if (classic) types |= 1 << 6;
            if (year >= 1995 && released >= 2 && money >= EventBase(year) * 2L) types |= 1 << 7;
            if (year <= 2005 && (active || development)) types |= 1 << 9;
            if (year <= 2012 && active) types |= 1 << 10;
            if (active) types |= 1 << 11;
            return types;
        }

        internal static int EligibleEvents(mainScript m, out bool small)
        {
            int fans = m.genres_ == null ? 0 : m.genres_.GetAmountFans(), releases = 0, employees = 0;
            bool platform = StudioReputationEngine.OwnsStore, active = false, development = false, classic = false, reviewed = false;
            if (m.arrayPlatformsScripts != null)
                foreach (var p in m.arrayPlatformsScripts)
                    if (p && p.ownerID == m.myID && !p.vomMarktGenommen) { platform = true; break; }
            if (m.arrayCharactersScripts != null)
                foreach (var person in m.arrayCharactersScripts)
                    if (person && person.mS_ == m && !person.picked && person.krank <= 0 && person.roomID >= 0) employees++;
            if (m.games_ != null && m.games_.arrayGamesScripts != null)
                foreach (var game in m.games_.arrayGamesScripts)
                {
                    if (!game || game.typ_contractGame || game.auftragsspiel || game.schublade || game.typ_bundle || game.typ_bundleAddon ||
                        game.typ_goty || game.typ_budget || game.typ_addon || game.typ_mmoaddon) continue;
                    bool ours = game.developerID == m.myID;
                    if (game.inDevelopment) { if (ours) development = true; continue; }
                    if (game.releaseDate > 0 || game.date_year > m.year || (!game.isOnMarket && game.weeksOnMarket <= 0)) continue;
                    if (game.ownerID == m.myID && game.date_year >= 1976 && m.year - game.date_year >= 5 &&
                        game.ipPunkte >= 80 && PatentAndIpEngine.IsRootIpGame(game)) classic = true;
                    if (!ours) continue;
                    releases++; active |= game.isOnMarket; reviewed |= game.reviewTotal >= 75;
                }
            small = releases < 3 || employees < 10 || fans < 20000;
            return Eligibility(m.year, fans, releases, employees, platform, active, development,
                PatentAndIpEngine.CountActivePatents(m.year) > 0, reviewed, classic, m.money);
        }

        private static int Pick(mainScript m)
        {
            bool small;
            int mask = EligibleEvents(m, out small), recent = -1;
            foreach (var e in WorldState.Events)
            {
                if (e.EventTypeId < 0 || e.EventTypeId > 11) continue;
                if (!e.Resolved) mask &= ~(1 << e.EventTypeId);
                if (recent < 0) recent = e.EventTypeId;
            }
            if (mask == 0) return -1;
            if ((mask & (mask - 1)) != 0 && recent >= 0) mask &= ~(1 << recent);
            int total = 0, selected = -1;
            for (int type = 0; type < 12; type++)
            {
                if ((mask & (1 << type)) == 0) continue;
                int weight = type < 8 ? 4 : small || m.year <= 1995 ? 7 : 1;
                total += weight;
                if (UnityEngine.Random.Range(0, total) < weight) selected = type;
            }
            return selected;
        }

        internal static readonly string[] StartupTitles = {
            "本地电脑展邀请试玩", "杂志社征集评测版", "首批游戏介质出现次品", "区域经销商洽谈铺货"
        };
        private static readonly string[] StartupBodies = {
            "附近有个面向玩家的小展会，最后一个摊位还空着。",
            "编辑愿意留出一期版面，截稿前还能寄去试玩版。",
            "首批出货抽检发现读盘故障。经销商在等处理方案。",
            "当地经销商愿意铺货，前提是拿到更高的分成。"
        };
        private static readonly string[] StartupChoices = {
            "租摊位，现场试玩", "免费派发试玩版", "省下经费，继续开发",
            "寄样并接受专访", "寄送普通评测版", "婉拒本期邀请",
            "整批返工，保住口碑", "挑拣出货，承担差评风险", "补货延后一周，附赠贴纸手册",
            "让利换取更多货架", "维持直营毛利", "先在几家店试卖"
        };
        internal static void FillEarly(mainScript m, IndustryEventDilemma e)
        {
            int n = e.EventTypeId - 8;
            e.Title = SplitLedger.T(StartupTitles[n]);
            e.Description = SplitLedger.T(StartupBodies[n]);
            e.ChoiceAText = Offer(m, e, 0); e.ChoiceBText = Offer(m, e, 1); e.ChoiceCText = Offer(m, e, 2);
        }
        private static string Offer(mainScript m, IndustryEventDilemma e, int action)
        {
            long fee = ChoiceCost(e, action);
            return SplitLedger.T(StartupChoices[(e.EventTypeId - 8) * 3 + action]) +
                (fee == 0 ? "" : "  −" + m.GetMoney(fee, true));
        }
        // Reuse the same action strings in the saved community story and in player-facing receipts.
        internal static string ChoiceCaption(int type, int option)
        {
            return StartupChoices[(type - 8) * 3 + option];
        }
        private static readonly int[,] EarlyHype = { {6,3,0},{10,5,0},{3,-5,0},{10,0,4} };
        private static readonly int[,] EarlyFans = { {320,190,0},{480,180,0},{260,-260,0},{350,0,125} };

        private static string ResolveStartup(mainScript main, IndustryEventDilemma e, int option)
        {
            int index = e.EventTypeId - 8;
            int hype = EarlyHype[index, option], fans = EarlyFans[index, option];
            if (hype != 0)
            {
                BoostPlayerGamesHype(main, hype, false);
                if (index <= 1) BoostPlayerGamesHype(main, hype, true);
            }
            if (fans != 0) PatentAndIpEngine.SafeAddFans(main, fans, -1);
            if (index == 2 && option == 2)
                e.DeliveryWeek = Commerce.Week(main) + 1;
            StudioReputationEngine.StartupAction(main, e.EventTypeId, option);
            return Offer(main, e, option) + "  ·  " + string.Format(SplitLedger.T("热度 {0} · 粉丝 {1}"),
                hype.ToString("+0;-0;0"), fans.ToString("+0;-0;0"));
        }
        private static void Deliver(mainScript main)
        {
            int now = Commerce.Week(main);
            foreach (var e in WorldState.Events)
            {
                if (e.EventTypeId != 10 || !e.Resolved || e.DeliveryWeek <= 0 || e.DeliveryWeek > now) continue;
                e.DeliveryWeek = -1;
                BoostPlayerGamesHype(main, 4f, false);
                PatentAndIpEngine.SafeAddFans(main, 240, -1);
                e.ResolutionText += "  ·  " + SplitLedger.T("补货到店，热度 +4，粉丝 +240。");
            }
        }

        // The extra row follows its EVT row. Original EVT field positions never change.
        internal static void SaveQuote(StringBuilder sb, IndustryEventDilemma e)
        {
            if (e.EventTypeId < 0 || e.EventTypeId > 11 || (e.Resolved && e.DeliveryWeek <= 0)) return;
            sb.Append("V2EVQ\t").Append(e.Id).Append('\t').Append(e.QuotePreset).Append('\t').Append(e.DeliveryWeek).AppendLine();
        }
        internal static bool Read(string[] row)
        {
            if (row.Length == 0 || row[0] != "V2EVQ") return false;
            int id, mode, due;
            if (row.Length == 4 && int.TryParse(row[1], out id) && int.TryParse(row[2], out mode) && mode >= 0 && mode <= 2 &&
                int.TryParse(row[3], out due))
                foreach (var e in WorldState.Events)
                    if (e.Id == id) { e.QuotePreset = mode; e.DeliveryWeek = due; break; }
            return true;
        }
    }
}