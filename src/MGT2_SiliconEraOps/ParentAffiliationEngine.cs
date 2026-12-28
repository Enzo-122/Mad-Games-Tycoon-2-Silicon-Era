using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using HarmonyLib;
using MiyoStockMarket;
using UnityEngine;

namespace Mgt2SiliconEraOps
{
    public static class ParentAffiliationEngine
    {
        public static Action<mainScript, string, int, string, long, int> Notification;

        internal static int ProposalCooldown, LicenseIp = -1;
        internal static bool KpiCompleted;
        internal static int ParentId = -1, OfferId = -1, OfferUntil, NextOffer;
        internal static int DividendRate, ChannelRate, LaunchHype, KpiDue, KpiPlatform = -1, Misses;
        internal static int NextLicense, LicenseGame = -1, LastWeek = -1, BasisYear;
        internal static long OfferGross, CreditLimit, CreditUsed, KpiReward, LastDividend, BuyoutFloor;
        internal static decimal CashBasis, ProfitBasis;
        internal static readonly Dictionary<int, int> Launches = new Dictionary<int, int>();
        private static readonly FieldInfo MarketMain = AccessTools.Field(typeof(StockMarketManager), "mS_");
        private static Func<publisherScript, long> _value;

        internal static void Reset()
        {
            ParentId = OfferId = KpiPlatform = LicenseGame = LastWeek = -1;
            OfferUntil = NextOffer = DividendRate = ChannelRate = LaunchHype = KpiDue = Misses = NextLicense = BasisYear = 0;
            OfferGross = CreditLimit = CreditUsed = KpiReward = LastDividend = BuyoutFloor = 0;
            CashBasis = ProfitBasis = 0m;
            ProposalCooldown = 0;
            KpiCompleted = false;
            LicenseIp = -1;
            Launches.Clear();
        }

        internal static bool Editable(mainScript main)
        {
            return SiliconEraOpsPlugin.CanMutate(main) && !(main.settings_sandbox && main.sandbox_unlimitedMoney);
        }

        public static bool IsAffiliated(mainScript main)
        {
            return main != null && ParentId >= 0;
        }

        public static void CollectActivePartners(HashSet<int> ids)
        {
            if (ids == null) return;
            if (ParentId >= 0) ids.Add(ParentId);
            foreach (int id in OpsState.Shareholders.Keys)
                if (id >= 0) ids.Add(id);

            mainScript main = SiliconEraOpsPlugin.GetMainCached();
            if (OfferId >= 0 && (!main || SiliconEraOpsPlugin.WeekIndex(main) < OfferUntil)) ids.Add(OfferId);
            LicensedIp.CollectActivePartners(main, ids);
        }

        internal static bool Active(mainScript main, publisherScript company)
        {
            return main != null && company != null && company.mS_ == main && company.myID != main.myID &&
                !company.isPlayer && company.isUnlocked && !company.Geschlossen() && !company.IsTochterfirma();
        }

        internal static publisherScript Parent(mainScript main)
        {
            return StrategicEquityEngine.GetPublisher(main, ParentId);
        }

        private static long Cap(mainScript main)
        {
            var market = StockMarketManager.Instance;
            if (market == null || !market.IsInitialized || market.Companies == null ||
                MarketMain == null || !ReferenceEquals(MarketMain.GetValue(market), main)) return 0;
            foreach (StockCompany item in market.Companies)
                if (item != null && item.IsPlayer && item.ID == main.myID && item.IsListed)
                    return Math.Max(0L, item.MarketCap);
            return 0;
        }

        internal static long StudioValue(mainScript main)
        {
            return Math.Max(Cap(main), StrategicEquityEngine.GetCompanyValuation(main));
        }

        internal static long CompanyValue(publisherScript company)
        {
            if (_value == null)
            {
                var type = AccessTools.TypeByName("Mgt2SiliconEraBalance.SiliconEraBalancePlugin");
                var method = type == null ? null : AccessTools.Method(type, "GetEffectiveFirmenwert");
                if (method != null)
                    _value = (Func<publisherScript, long>)Delegate.CreateDelegate(typeof(Func<publisherScript, long>), method);
            }
            return _value == null ? company.GetFirmenwert() : _value(company);
        }

        internal static List<publisherScript> Candidates(mainScript main)
        {
            var quotes = new List<KeyValuePair<publisherScript, long>>();
            if (main != null && main.arrayPublisherScripts != null)
            {
                long studio = StudioValue(main);
                foreach (publisherScript company in main.arrayPublisherScripts)
                {
                    if (!Active(main, company) || company.GetRelation() < -10f) continue;
                    long cap = CompanyValue(company);
                    if (cap >= studio * 1.8m) quotes.Add(new KeyValuePair<publisherScript, long>(company, cap));
                }
            }
            quotes.Sort(delegate(KeyValuePair<publisherScript, long> a, KeyValuePair<publisherScript, long> b)
            {
                int order = b.Value.CompareTo(a.Value);
                return order == 0 ? a.Key.myID.CompareTo(b.Key.myID) : order;
            });
            return quotes.ConvertAll(delegate(KeyValuePair<publisherScript, long> quote) { return quote.Key; });
        }

        internal static long GrossQuote(mainScript main, bool offer)
        {
            return Money(StudioValue(main) * (offer ? 1.50m : 1.25m));
        }

        internal static long Settlement(mainScript main)
        {
            decimal total = 0m;
            foreach (int id in OpsState.Shareholders.Keys) total += StrategicEquityEngine.GetBuybackQuote(main, id);
            return Money(total);
        }

        private static long Money(decimal amount)
        {
            return (long)Math.Max(0m, Math.Min(long.MaxValue, decimal.Floor(amount)));
        }

        internal static long MboQuote(mainScript main)
        {
            return Money(Math.Max(decimal.Ceiling(StudioValue(main) * 1.50m), BuyoutFloor) + CreditUsed);
        }

        internal static string Apply(mainScript main, int id)
        {
            return Join(main, id, false);
        }

        public static string AcceptOffer(mainScript main, int id)
        {
            return Join(main, id, true);
        }

        public static string DeclineOffer(mainScript main, int id)
        {
            if (!Editable(main)) return "当前无法签署母公司协议。";
            if (id != OfferId || id < 0) return "并购要约已失效。";
            OfferId = -1;
            NextOffer = SiliconEraOpsPlugin.WeekIndex(main) + 48;
            Publish(main, "parent.decline", StrategicEquityEngine.GetPublisher(main, id), 0L, 0);
            return "";
        }

        private static string Join(mainScript main, int id, bool offer)
        {
            if (!Editable(main) || ParentId >= 0) return "当前无法签署母公司协议。";
            int week = SiliconEraOpsPlugin.WeekIndex(main);
            if (offer && (OfferId != id || week >= OfferUntil)) return "并购要约已失效。";
            if (week < ProposalCooldown && !offer) return "近期已结束母公司协议，请等待冷却。";
            var company = StrategicEquityEngine.GetPublisher(main, id);
            if (!Active(main, company) || company.GetRelation() < -10f ||
                (!offer && CompanyValue(company) < StudioValue(main) * 1.8m))
                return "该厂商不符合并购条件。";

            long gross = offer ? OfferGross : GrossQuote(main, false);
            long settlement = Settlement(main);
            long net = gross - Math.Min(gross, settlement);
            if (net <= 0 || main.money > long.MaxValue - net) return "当前无法签署母公司协议。";
            main.money += net;
            OpsState.Shareholders.Clear();
            OpsState.StrategicCapital = 0m;
            Launches.Clear();
            ParentId = id;
            OfferId = -1;
            DividendRate = offer ? 35 : company.GetRelation() >= 25f ? 25 : 30;
            ChannelRate = offer ? 20 : company.GetRelation() >= 25f ? 18 : 12;
            LaunchHype = offer ? 25 : company.GetRelation() >= 25f ? 20 : 15;
            CreditLimit = Math.Max(100000L, gross / 3);
            BuyoutFloor = gross;
            CreditUsed = LastDividend = 0L;
            Misses = 0;
            NextLicense = week;
            LicenseGame = -1;
            LastWeek = week;
            SetBasis(main);
            SetKpi(main, company, week);
            Publish(main, "parent.join", company, net, 0);
            return "";
        }

        internal static string BuyOut(mainScript main)
        {
            if (!Editable(main) || ParentId < 0) return "当前无法签署母公司协议。";
            long price = MboQuote(main);
            if (main.money < price) return "资金不足，无法完成管理层收购。";
            var company = Parent(main);
            main.Pay(price, -1);
            Reset();
            ProposalCooldown = SiliconEraOpsPlugin.WeekIndex(main) + 48;
            NextOffer = ProposalCooldown;
            Publish(main, "parent.mbo", company, price, 0);
            return "";
        }

        internal static void TickWeekly(mainScript main)
        {
            if (!Editable(main)) return;
            int week = SiliconEraOpsPlugin.WeekIndex(main);
            if (LastWeek >= week) return;
            LastWeek = week;
            if (ParentId < 0)
            {
                ConsiderOffer(main, week);
                return;
            }

            var company = Parent(main);
            if (!Active(main, company))
            {
                // Unsettled emergency advances stay due at buyout if the issuing company closes.
                LastDividend = 0L;
                SetBasis(main);
                return;
            }

            decimal profit = StrategicEquityEngine.OperatingProfit(main.finanzenJahr);
            decimal change = main.year == BasisYear ? profit - ProfitBasis :
                main.year == BasisYear + 1 ? profit + StrategicEquityEngine.OperatingProfit(main.finanzenJahrLast) - ProfitBasis : 0m;
            decimal cashChange = (decimal)main.money - main.kredit - CashBasis;
            LastDividend = Math.Min(Math.Max(0L, main.money), Money(Math.Min(change, cashChange) * DividendRate / 100m));
            if (LastDividend > 0) main.Pay(LastDividend, -1);
            DrawCredit(main);
            if (!KpiCompleted && KpiPlatform >= 0 && !AvailablePlatform(main, company.myID, KpiPlatform))
            {
                KpiPlatform = -1;
                KpiDue = Math.Max(KpiDue, week + 24);
            }
            if (LicenseGame >= 0 && CrowdfundingEngine.FindGameById(main, LicenseGame) == null)
                LicenseGame = LicenseIp = -1;
            if (week >= KpiDue)
            {
                if (!KpiCompleted)
                {
                    Misses++;
                    company.relation = Mathf.Max(-100f, company.relation - (Misses >= 2 ? 15f : 7f));
                    if (Misses >= 2) Publish(main, "parent.pressure", company, 0L, 0);
                }
                SetKpi(main, company, week);
            }
            foreach (int id in new List<int>(Launches.Keys))
                if (Launches[id] <= week) Launches.Remove(id);
            SetBasis(main);
        }

        internal static void DrawCredit(mainScript main)
        {
            if (!Editable(main) || main.money >= 0 || ParentId < 0 || CreditUsed >= CreditLimit) return;
            var company = Parent(main);
            if (!Active(main, company)) return;
            long amount = Math.Min(CreditLimit - CreditUsed, Money(-(decimal)main.money + 100000m));
            if (amount <= 0) return;
            main.money += amount;
            CreditUsed += amount;
            // Financing advances do not count as cash-flow profit.
            CashBasis += amount;
            Publish(main, "parent.credit", company, amount, 0);
        }

        private static void SetBasis(mainScript main)
        {
            BasisYear = main.year;
            CashBasis = (decimal)main.money - main.kredit;
            ProfitBasis = StrategicEquityEngine.OperatingProfit(main.finanzenJahr);
        }

        private static void ConsiderOffer(mainScript main, int week)
        {
            if (OfferId >= 0)
            {
                if (week < OfferUntil) return;
                OfferId = -1;
            }
            if (week < NextOffer) return;
            NextOffer = week + 8;
            bool hit = false;
            if (main.games_ != null && main.games_.arrayGamesScripts != null)
                foreach (var game in main.games_.arrayGamesScripts)
                    if (OwnRelease(game) && game.isOnMarket && game.weeksOnMarket <= 12 &&
                        game.reviewTotal >= 88 && game.sellsTotal >= 10000)
                    {
                        hit = true;
                        break;
                    }
            if (main.money > StudioValue(main) / 18 && !hit) return;
            var candidates = Candidates(main);
            if (candidates.Count == 0) return;
            var company = candidates[0];
            OfferId = company.myID;
            OfferUntil = week + 8;
            OfferGross = GrossQuote(main, true);
            NextOffer = week + 48;
            Publish(main, "parent.offer", company, OfferGross, 8);
        }

        private static bool AvailablePlatform(mainScript main, int publisher, int platformId)
        {
            if (main.arrayPlatformsScripts == null) return false;
            foreach (var platform in main.arrayPlatformsScripts)
                if (platform != null && platform.myID == platformId && platform.ownerID == publisher &&
                    !platform.vomMarktGenommen) return true;
            return false;
        }

        private static void SetKpi(mainScript main, publisherScript company, int week)
        {
            KpiPlatform = -1;
            KpiCompleted = false;
            if (((week / 48 + Misses) & 1) != 0 && main.arrayPlatformsScripts != null)
                foreach (var platform in main.arrayPlatformsScripts)
                    if (platform != null && platform.ownerID == company.myID && !platform.vomMarktGenommen &&
                        (platform.date_year < main.year || (platform.date_year == main.year && platform.date_month <= main.month)))
                    {
                        KpiPlatform = platform.myID;
                        break;
                    }
            KpiDue = week + (KpiPlatform < 0 ? 96 : 72);
            KpiReward = Math.Max(50000L, StudioValue(main) / 25);
        }

        internal static bool OwnRelease(gameScript game)
        {
            return game != null && game.mS_ != null && game.developerID == game.mS_.myID &&
                (game.typ_standard || game.typ_nachfolger || game.typ_spinoff || game.typ_remaster) &&
                !game.typ_contractGame && !game.auftragsspiel;
        }

        internal static void OnRelease(gameScript game)
        {
            if (!OwnRelease(game) || !game.isOnMarket || !Editable(game.mS_) || ParentId < 0) return;
            mainScript main = game.mS_;
            var company = Parent(main);
            if (!Active(main, company)) return;
            int week = SiliconEraOpsPlugin.WeekIndex(main);
            if (Launches.ContainsKey(game.myID)) return;
            bool licensed = LicenseGame == game.myID;
            if (licensed) LicenseGame = LicenseIp = -1;
            if (Misses < 2 || licensed)
            {
                game.hype = Mathf.Max(game.hype, Mathf.Min(100f, game.hype + (Misses < 2 ? LaunchHype : 0) + (licensed ? 12 : 0)));
                if (Misses < 2) Launches[game.myID] = week + 6;
            }
            bool qualifies = KpiPlatform < 0 ? game.reviewTotal >= 78 :
                game.gamePlatform != null && Array.IndexOf(game.gamePlatform, KpiPlatform) >= 0;
            if (!qualifies || KpiCompleted || week >= KpiDue) return;
            long reward = KpiReward;
            if (main.money <= long.MaxValue - reward)
            {
                main.money += reward;
                CashBasis += reward;
            }
            else reward = 0;
            company.relation = Mathf.Min(100f, company.relation + 10f);
            Misses = 0;
            KpiCompleted = true;
            Publish(main, "parent.kpi", company, reward, 0);
        }

        public static float SaleFactor(gameScript game)
        {
            int expires;
            return ParentId >= 0 && Misses < 2 && OwnRelease(game) && game.isOnMarket && !game.inDevelopment &&
                SiliconEraOpsPlugin.CanMutate(game.mS_) && Launches.TryGetValue(game.myID, out expires) &&
                SiliconEraOpsPlugin.WeekIndex(game.mS_) < expires && Active(game.mS_, Parent(game.mS_)) ?
                1f + ChannelRate / 100f : 1f;
        }

        internal static gameScript Flagship(mainScript main)
        {
            if (ParentId < 0 || main.games_ == null || main.games_.arrayGamesScripts == null) return null;
            gameScript best = null;
            foreach (gameScript title in main.games_.arrayGamesScripts)
                if (title != null && title.ownerID == ParentId && !title.inDevelopment &&
                    (title.isOnMarket || title.weeksOnMarket > 0) && (title.typ_standard || title.typ_nachfolger) &&
                    (best == null || title.ipPunkte > best.ipPunkte ||
                        (title.ipPunkte == best.ipPunkte && title.sellsTotal > best.sellsTotal)))
                    best = title;
            return best;
        }

        internal static string License(mainScript main, gameScript project)
        {
            if (!Editable(main) || ParentId < 0 || !OwnRelease(project) || project.mS_ != main ||
                !project.inDevelopment || LicenseGame >= 0 || SiliconEraOpsPlugin.WeekIndex(main) < NextLicense ||
                !Active(main, Parent(main)))
                return "本期无法申请母公司 IP 联动。";
            var flagship = Flagship(main);
            if (flagship == null) return "本期无法申请母公司 IP 联动。";
            LicenseGame = project.myID;
            LicenseIp = flagship.myID;
            NextLicense = SiliconEraOpsPlugin.WeekIndex(main) + 48;
            Publish(main, "parent.ip", Parent(main), 0L, 0);
            return "";
        }

        private static void Publish(mainScript main, string key, publisherScript company, long amount, int weeks)
        {
            var notify = Notification;
            if (notify == null) return;
            try { notify(main, key, company == null ? -1 : company.myID, company == null ? "" : company.GetName(), amount, weeks); }
            catch (Exception ex)
            {
                if (SiliconEraOpsPlugin.Log != null) SiliconEraOpsPlugin.Log.LogWarning(key + ": " + ex.Message);
            }
        }

        internal static void Write(StringBuilder rows)
        {
            rows.AppendFormat(CultureInfo.InvariantCulture,
                "PARENT\t{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}\t{13}\t{14}\t{15}\t{16}\t{17}\t{18}\t{19}\t{20}\t{21}\t{22}\t{23}\t{24}",
                ParentId, OfferId, OfferUntil, NextOffer, DividendRate, ChannelRate, LaunchHype, KpiDue, KpiPlatform, Misses,
                NextLicense, LicenseGame, LastWeek, BasisYear, OfferGross, CreditLimit, CreditUsed, KpiReward, CashBasis, ProfitBasis, ProposalCooldown, KpiCompleted ? 1 : 0, LicenseIp, BuyoutFloor, LastDividend).AppendLine();
            foreach (var launch in Launches)
                rows.AppendFormat(CultureInfo.InvariantCulture, "PARENTLAUNCH\t{0}\t{1}", launch.Key, launch.Value).AppendLine();
        }

        internal static void Read(string[] col)
        {
            if (col[0] == "PARENTLAUNCH" && col.Length == 3)
            {
                int id, expiry;
                if (int.TryParse(col[1], out id) && int.TryParse(col[2], out expiry) && id >= 0 && expiry > 0)
                    Launches[id] = expiry;
                return;
            }
            if (col[0] != "PARENT" || col.Length < 21) return;
            var values = new int[14];
            for (int i = 0; i < values.Length; i++) if (!int.TryParse(col[i + 1], out values[i])) return;
            var amounts = new long[4];
            for (int i = 0; i < amounts.Length; i++) if (!long.TryParse(col[i + 15], out amounts[i]) || amounts[i] < 0) return;
            decimal cash, profit;
            if (!decimal.TryParse(col[19], NumberStyles.Number, CultureInfo.InvariantCulture, out cash) ||
                !decimal.TryParse(col[20], NumberStyles.Number, CultureInfo.InvariantCulture, out profit)) return;
            ParentId = Math.Max(-1, values[0]); OfferId = Math.Max(-1, values[1]); OfferUntil = values[2]; NextOffer = values[3];
            DividendRate = Mathf.Clamp(values[4], 25, 35); ChannelRate = Mathf.Clamp(values[5], 12, 20);
            LaunchHype = Mathf.Clamp(values[6], 15, 25); KpiDue = values[7]; KpiPlatform = values[8]; Misses = Math.Max(0, values[9]);
            NextLicense = values[10]; LicenseGame = values[11]; LastWeek = values[12]; BasisYear = values[13]; OfferGross = amounts[0];
            CreditLimit = amounts[1]; CreditUsed = Math.Min(amounts[2], CreditLimit); KpiReward = amounts[3]; CashBasis = cash; ProfitBasis = profit;
            if (col.Length > 21) int.TryParse(col[21], out ProposalCooldown);
            KpiCompleted = col.Length > 22 && col[22] == "1";
            int licensedIp;
            if (col.Length > 23 && int.TryParse(col[23], out licensedIp)) LicenseIp = licensedIp;
            if (col.Length > 24 && long.TryParse(col[24], out BuyoutFloor)) BuyoutFloor = Math.Max(0L, BuyoutFloor);
            if (col.Length > 25 && long.TryParse(col[25], out LastDividend)) LastDividend = Math.Max(0L, LastDividend);
        }
    }
}
