using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Mgt2SiliconEraOps
{
    internal sealed class StrategicShareholder
    {
        internal int PublisherId;
        internal int Percent;
        internal int NextSettlementWeek;
        internal int BasisYear;
        internal decimal CashBasis;
        internal decimal OperatingBasis;
    }

    internal static class StrategicEquityEngine
    {
        internal const int MaxExternalPercent = 45;
        private const int WeeksPerQuarter = 12;
        private const int CapitalTransferCategory = -1;
        private static FieldInfo _stockInstance;
        private static FieldInfo _stockMain;
        private static FieldInfo _stockInitialized;
        private static FieldInfo _stockCompanies;
        private static FieldInfo _stockCompanyId;
        private static FieldInfo _stockIsPlayer;
        private static FieldInfo _stockIsListed;
        private static MethodInfo _publishOpinion;
        private static bool _bridgesResolved;

        internal static bool IsPlayerListed(mainScript main)
        {
            if (main == null) return false;
            try
            {
                ResolveBridges();
                if (_stockInstance == null || _stockMain == null || _stockCompanies == null ||
                    _stockInitialized == null || _stockCompanyId == null || _stockIsPlayer == null || _stockIsListed == null)
                    return false;
                var manager = _stockInstance.GetValue(null) as UnityEngine.Object;
                if (manager == null || !ReferenceEquals(_stockMain.GetValue(manager), main) ||
                    !(bool)_stockInitialized.GetValue(manager))
                    return false;
                var companies = _stockCompanies.GetValue(manager) as IEnumerable;
                if (companies == null) return false;
                foreach (object company in companies)
                    if (company != null && (bool)_stockIsPlayer.GetValue(company) &&
                        (int)_stockCompanyId.GetValue(company) == main.myID)
                        return (bool)_stockIsListed.GetValue(company);
            }
            catch (Exception ex) { Warn("read listing", ex); }
            return false;
        }

        internal static List<publisherScript> GetCandidates(mainScript main)
        {
            var result = new List<publisherScript>();
            if (main == null || main.arrayPublisherScripts == null) return result;
            foreach (publisherScript company in main.arrayPublisherScripts)
                if (IsIndependentSpecialist(main, company) && company.GetRelation() > -50f &&
                    !OpsState.Shareholders.ContainsKey(company.myID))
                    result.Add(company);
            return result;
        }

        internal static publisherScript GetPublisher(mainScript main, int id)
        {
            if (main == null || main.arrayPublisherScripts == null) return null;
            foreach (publisherScript company in main.arrayPublisherScripts)
                if (company != null && company.myID == id) return company;
            return null;
        }

        private static bool IsIndependentSpecialist(mainScript main, publisherScript company)
        {
            return company != null && company.mS_ == main && company.myID != main.myID && !company.isPlayer &&
                company.isUnlocked && !company.Geschlossen() && !company.IsTochterfirma() &&
                main.genres_ != null && main.genres_.genres_FANS != null && company.fanGenre >= 0 &&
                company.fanGenre < main.genres_.genres_FANS.Length;
        }

        internal static List<StrategicShareholder> GetShareholders(mainScript main)
        {
            var result = new List<StrategicShareholder>();
            if (main == null) return result;
            result.AddRange(OpsState.Shareholders.Values);
            result.Sort(delegate(StrategicShareholder a, StrategicShareholder b) { return a.PublisherId.CompareTo(b.PublisherId); });
            return result;
        }

        internal static int GetTotalPercent()
        {
            int total = 0;
            foreach (StrategicShareholder shareholder in OpsState.Shareholders.Values) total += shareholder.Percent;
            return total;
        }

        internal static long GetCompanyValuation(mainScript main)
        {
            if (main == null) return 0L;
            decimal eraFloor = 1500000m + Math.Max(0, main.year - 1976) * 350000m;
            decimal unfinancedCash = (decimal)main.money - main.kredit - Math.Max(0m, OpsState.StrategicCapital);
            decimal annualProfit = OperatingProfit(main.finanzenJahrLast);
            decimal businessValue = eraFloor + Math.Max(0m, annualProfit) * 2m;
            decimal cashValue = Math.Min(businessValue * 0.15m, Math.Max(0m, unfinancedCash) * 0.5m);
            return MoneyAmount(businessValue + cashValue);
        }

        internal static long GetInvestmentQuote(mainScript main, int percent)
        {
            return (percent == 5 || percent == 10 || percent == 15)
                ? MoneyAmount(GetCompanyValuation(main) * (percent / 100m)) : 0L;
        }

        internal static long GetBuybackQuote(mainScript main, int publisherId)
        {
            StrategicShareholder shareholder;
            if (main == null || !OpsState.Shareholders.TryGetValue(publisherId, out shareholder)) return 0L;
            decimal currentStake = GetCompanyValuation(main) * (shareholder.Percent / 100m);
            return MoneyAmount(decimal.Ceiling(currentStake * 1.20m));
        }

        internal static string TryInvite(mainScript main, publisherScript company, int percent)
        {
            if (!SiliconEraOpsPlugin.CanMutate(main)) return "联机模式只读";
            if (ParentAffiliationEngine.IsAffiliated(main)) return "母公司持有期间不可邀请战略股东。";
            if (!IsPlayerListed(main)) return "请先让玩家公司上市";
            if (!IsIndependentSpecialist(main, company) || GetPublisher(main, company.myID) != company ||
                company.GetRelation() <= -50f || OpsState.Shareholders.ContainsKey(company.myID))
                return "该厂商不符合战略入股条件";
            if (percent != 5 && percent != 10 && percent != 15) return "战略股权比例必须为 5%、10% 或 15%";
            if (GetTotalPercent() + percent > MaxExternalPercent) return "外部战略持股总额不得超过 45%";
            long amount = GetInvestmentQuote(main, percent);
            if (amount <= 0 || main.money > long.MaxValue - amount || (main.settings_sandbox && main.sandbox_unlimitedMoney))
                return "当前无法完成战略融资";

            // Capital is reflected in real cash without booking it as operating revenue.
            main.money += amount;
            OpsState.StrategicCapital += amount;
            var holder = new StrategicShareholder { PublisherId = company.myID, Percent = percent };
            ResetBasis(main, holder, SiliconEraOpsPlugin.WeekIndex(main));
            OpsState.Shareholders.Add(holder.PublisherId, holder);
            string name = company.GetName();
            Record("invite", company.myID, name, amount, percent, null);
            if (OpsState.FormerOrCurrentInvestors.Add(holder.PublisherId))
                Publish(main, "invite", name, percent + "%", 0, 5);
            return "";
        }

        internal static string TryBuyback(mainScript main, int publisherId)
        {
            if (!SiliconEraOpsPlugin.CanMutate(main)) return "联机模式只读";
            if (!OpsState.Shareholders.ContainsKey(publisherId)) return "该战略股东已不存在";
            long amount = GetBuybackQuote(main, publisherId);
            if (main.money < amount || (main.settings_sandbox && main.sandbox_unlimitedMoney)) return "资金不足，无法回购";

            main.Pay(amount, CapitalTransferCategory);
            OpsState.StrategicCapital -= amount;
            OpsState.Shareholders.Remove(publisherId);
            string name = PublisherName(main, publisherId);
            string price = main.GetMoney(amount, true);
            Record("buyback", publisherId, name, amount, 0, null);
            Publish(main, "buyback", name, price, 0, 0);
            return "";
        }

        internal static float GetQualityBonus(gameScript game)
        {
            StrategicShareholder holder;
            publisherScript company;
            return TryGetSynergy(game, out holder, out company) ? 0.04f + (holder.Percent - 5) * 0.003f : 0f;
        }

        private static bool TryGetSynergy(gameScript game, out StrategicShareholder holder, out publisherScript studio)
        {
            holder = null;
            studio = null;
            if (game == null || !SiliconEraOpsPlugin.CanMutate(game.mS_) || game.developerID != game.mS_.myID ||
                game.typ_contractGame || game.auftragsspiel || game.typ_budget || game.typ_bundle ||
                game.typ_bundleAddon || game.typ_goty || OpsState.Shareholders.Count == 0)
                return false;

            foreach (StrategicShareholder candidate in OpsState.Shareholders.Values)
            {
                if (holder != null && (candidate.Percent < holder.Percent ||
                    (candidate.Percent == holder.Percent && candidate.PublisherId >= holder.PublisherId)))
                    continue;
                publisherScript company = GetPublisher(game.mS_, candidate.PublisherId);
                if (IsIndependentSpecialist(game.mS_, company) &&
                    (company.fanGenre == game.maingenre || company.fanGenre == game.subgenre))
                {
                    holder = candidate;
                    studio = company;
                }
            }
            return holder != null;
        }

        internal static void ApplyLaunch(gameScript game)
        {
            if (game == null || !game.isOnMarket || !SiliconEraOpsPlugin.CanMutate(game.mS_) ||
                game.developerID != game.mS_.myID || game.typ_contractGame ||
                !OpsState.StrategicLaunches.Add(game.myID))
                return;
            StrategicShareholder holder;
            publisherScript company;
            if (!TryGetSynergy(game, out holder, out company)) return;

            mainScript main = game.mS_;
            int genre = company.fanGenre;
            int fans = main.genres_.genres_FANS[genre];
            // A share of the title's expected launch audience, capped independently of
            // the installed fan base so repeat releases do not compound audience totals.
            int audience = Mathf.Clamp(fans / 30 + game.reviewTotal * 26 + game.gameSize * 250, 600, 40000);
            int rate = holder.Percent == 5 ? 15 : holder.Percent == 10 ? 21 : 28;
            int extraFans = (int)Math.Min(int.MaxValue - (long)fans, audience * rate / 100);
            if (game.hype < 100f) game.hype = Mathf.Clamp(game.hype + 8f, 0f, 100f);
            if (extraFans > 0) SubsidiaryOpsEngine.SafeAddFans(main, extraFans, genre);
            string companyName = company.GetName();
            string title = game.GetNameSimple();
            Record("synergy", company.myID, companyName, 0L, 0, title);
            Publish(main, "synergy", companyName, title, 3, 4);
        }

        internal static void TickQuarterly(mainScript main)
        {
            if (!SiliconEraOpsPlugin.CanMutate(main) || OpsState.Shareholders.Count == 0) return;
            int week = SiliconEraOpsPlugin.WeekIndex(main);
            decimal cash = CashForSettlement(main);
            decimal operating = OperatingProfit(main.finanzenJahr);
            decimal previousOperating = OperatingProfit(main.finanzenJahrLast);
            var settled = new List<StrategicShareholder>();
            foreach (StrategicShareholder holder in GetShareholders(main))
            {
                if (week < holder.NextSettlementWeek) continue;
                settled.Add(holder);
                if (main.year < holder.BasisYear || main.year - holder.BasisYear > 1) continue;
                decimal operatingChange = operating - holder.OperatingBasis +
                    (main.year != holder.BasisYear ? previousOperating : 0m);
                decimal profit = Math.Min(cash - holder.CashBasis, operatingChange);
                if (profit < 0m)
                {
                    string name = PublisherName(main, holder.PublisherId);
                    string loss = main.GetMoney(MoneyAmount(-profit), true);
                    Record("loss", holder.PublisherId, name, MoneyAmount(-profit), 0, null);
                    Publish(main, "loss", name, loss, 0, -1);
                    continue;
                }
                long dividend = MoneyAmount(profit * holder.Percent / 100m);
                if (dividend == 0L) continue;
                PayDividend(main, holder, dividend);
            }
            foreach (StrategicShareholder holder in settled) ResetBasis(main, holder, week);
        }

        private static void PayDividend(mainScript main, StrategicShareholder holder, long dividend)
        {
            publisherScript company = GetPublisher(main, holder.PublisherId);
            string name = PublisherName(main, holder.PublisherId);
            string amount = main.GetMoney(dividend, true);
            if (main.money >= dividend && !(main.settings_sandbox && main.sandbox_unlimitedMoney))
            {
                main.Pay(dividend, CapitalTransferCategory);
                Record("dividend", holder.PublisherId, name, dividend, 0, null);
                Publish(main, "dividend", name, amount, 0, 3);
            }
            else
            {
                if (company != null) company.relation = Mathf.Max(-100f, company.relation - 8f);
                Record("missed", holder.PublisherId, name, dividend, 0, null);
                Publish(main, "missed", name, amount, 0, -6);
            }
        }

        private static void ResetBasis(mainScript main, StrategicShareholder holder, int week)
        {
            holder.NextSettlementWeek = (week / WeeksPerQuarter + 1) * WeeksPerQuarter;
            holder.BasisYear = main.year;
            holder.CashBasis = CashForSettlement(main);
            holder.OperatingBasis = OperatingProfit(main.finanzenJahr);
        }

        private static decimal CashForSettlement(mainScript main)
        {
            return (decimal)main.money - main.kredit - OpsState.StrategicCapital;
        }

        internal static decimal OperatingProfit(long[] finances)
        {
            if (finances == null) return 0m;
            decimal total = 0m;
            for (int i = 0; i < finances.Length; i++)
                total += i < 50 ? -(decimal)finances[i] : finances[i];
            return total;
        }

        private static long MoneyAmount(decimal amount)
        {
            return (long)Math.Max(0m, Math.Min(long.MaxValue, amount));
        }

        private static string PublisherName(mainScript main, int id)
        {
            publisherScript company = GetPublisher(main, id);
            return company == null ? "#" + id : company.GetName();
        }

        // Only the new equity rows carry structured data. Existing plain-text
        // activity logs stay readable. Format money and names when the tab opens.
        private static void Record(string action, int publisher, string name, long amount, int stake, string title)
        {
            OpsState.AddLog(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "@SE17|{0}|{1}|{2}|{3}|{4}|{5}", action, publisher, amount, stake,
                Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(name ?? "")),
                Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(title ?? ""))));
        }

        private static void Publish(mainScript main, string action, string company, string subject, int playerDelta, int investorDelta)
        {
            try
            {
                ResolveBridges();
                if (_publishOpinion != null)
                    _publishOpinion.Invoke(null, new object[] { main, action, company, subject, playerDelta, investorDelta });
            }
            catch (Exception ex) { Warn("publish investor opinion", ex); }
        }

        private static void ResolveBridges()
        {
            if (_bridgesResolved) return;
            _bridgesResolved = true;
            const BindingFlags anyMember = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type market = asm.GetType("MiyoStockMarket.StockMarketManager", false);
                if (market != null)
                {
                    _stockInstance = market.GetField("Instance", anyMember);
                    _stockMain = market.GetField("mS_", anyMember);
                    _stockInitialized = market.GetField("IsInitialized", anyMember);
                    _stockCompanies = market.GetField("Companies", anyMember);
                    Type company = asm.GetType("MiyoStockMarket.StockCompany", false);
                    if (company != null)
                    {
                        _stockCompanyId = company.GetField("ID", anyMember);
                        _stockIsPlayer = company.GetField("IsPlayer", anyMember);
                        _stockIsListed = company.GetField("IsListed", anyMember);
                    }
                }
                Type world = asm.GetType("Mgt2SiliconEraWorld.WorldContextBridge", false);
                if (world != null)
                    _publishOpinion = world.GetMethod("PublishStrategicInvestorOpinion", anyMember, null,
                        new[] { typeof(mainScript), typeof(string), typeof(string), typeof(string), typeof(int), typeof(int) }, null);

            }
        }

        private static void Warn(string operation, Exception ex)
        {
            if (SiliconEraOpsPlugin.Log != null)
                SiliconEraOpsPlugin.Log.LogWarning("Strategic equity " + operation + ": " + ex.Message);
        }
    }
}
