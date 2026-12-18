using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraOps
{
    internal static class CreatorEcosystem
    {
        private const int UnlockYear = 2008;
        private const int GameCooldownWeeks = 16;
        private const int DirectCooldownWeeks = 20;
        private const int DevelopmentDealLimit = 52;
        private const int UpgradeCooldownWeeks = 4;
        private const int MarketingExpense = 11;
        private const int MarketingAccount = 5;
        private const int CreatorRevenue = 11;
        private const int RevenueAccount = 61;
        internal const long DirectCost = 180000L;

        private static readonly long[] SponsorPrices = { 0L, 65000L, 260000L, 1100000L };
        private static readonly long[] UpgradePrices = { 0L, 1250000L, 4500000L, 12500000L };
        private static readonly long[] WeeklyShares = { 0L, 12500L, 45000L, 120000L };
        private static readonly int[] DiscountPercent = { 0, 15, 25, 35 };
        private static readonly int[] HypeGain = { 0, 6, 10, 18 };
        private static readonly Dictionary<int, Deal> Deals = new Dictionary<int, Deal>();
        private static int _lastTick = -1;
        private static int _lastSponsor = -1;
        private static int _nextDirect;
        private static int _nextUpgrade;

        internal static int Level { get; private set; }
        internal static long LastWeeklyIncome { get; private set; }

        private sealed class Deal
        {
            internal int Tier;
            internal int SignedWeek;
            // -1 means the premiere is waiting for the game to ship.
            internal int EndWeek = -1;
            internal int SalesPercent;
        }

        internal static void Reset()
        {
            Deals.Clear();
            Level = 0;
            LastWeeklyIncome = 0;
            _lastTick = _lastSponsor = -1;
            _nextDirect = _nextUpgrade = 0;
        }

        internal static bool Unlocked(mainScript main)
        {
            return main != null && main.year >= UnlockYear;
        }

        private static bool CanRun(mainScript main)
        {
            return Unlocked(main) && SiliconEraOpsPlugin.CanMutate(main);
        }

        private static bool Eligible(mainScript main, gameScript game)
        {
            return main != null && game != null && game.mS_ == main && game.myID >= 0 &&
                game.developerID == main.myID && !game.typ_contractGame && !game.auftragsspiel &&
                (game.inDevelopment || game.isOnMarket);
        }

        internal static List<gameScript> GetGames(mainScript main, bool developmentOnly)
        {
            var games = new List<gameScript>();
            if (main == null || main.games_ == null || main.games_.arrayGamesScripts == null) return games;
            foreach (gameScript game in main.games_.arrayGamesScripts)
                if (Eligible(main, game) && (!developmentOnly || (game.inDevelopment && !game.isOnMarket)))
                    games.Add(game);
            games.Sort(delegate(gameScript left, gameScript right)
            {
                int byHype = right.hype.CompareTo(left.hype);
                return byHype != 0 ? byHype : left.myID.CompareTo(right.myID);
            });
            return games;
        }

        internal static long SponsorCost(int tier)
        {
            return tier >= 1 && tier <= 3 ? SponsorPrices[tier] * (100 - DiscountPercent[Level]) / 100 : 0;
        }

        private static bool CanPay(mainScript main, long amount)
        {
            return amount > 0 && main.money >= amount && main.finanzenMonat != null &&
                main.finanzenMonat.Length > MarketingAccount && main.finanzenJahr != null &&
                main.finanzenJahr.Length > MarketingAccount &&
                main.finanzenMonat[MarketingAccount] <= long.MaxValue - amount &&
                main.finanzenJahr[MarketingAccount] <= long.MaxValue - amount;
        }

        private static bool BlocksSponsor(Deal deal, int week)
        {
            if (deal.EndWeek < 0) return week < deal.SignedWeek + DevelopmentDealLimit;
            return week - deal.SignedWeek < GameCooldownWeeks || week <= deal.EndWeek;
        }

        private static string SponsorBlock(mainScript main, gameScript game, int tier)
        {
            if (!CanRun(main)) return "直播合作在 2008 年起的单人游戏中开放。";
            if (tier < 1 || tier > 3 || !Eligible(main, game)) return "请选择有效的主播档位与自家游戏。";
            int week = PlatformBridge.Week(main);
            Deal existing;
            if (Deals.TryGetValue(game.myID, out existing) && BlocksSponsor(existing, week))
                return "此游戏已有主播合作，或仍在合作冷却期内。";
            if (week <= _lastSponsor) return "每周只能签约一次主播推广。";
            if (!CanPay(main, SponsorCost(tier))) return "资金不足，无法签约主播推广。";
            return null;
        }

        internal static bool CanSponsor(mainScript main, gameScript game, int tier)
        {
            return SponsorBlock(main, game, tier) == null;
        }

        internal static bool Sponsor(mainScript main, gameScript game, int tier, out string message)
        {
            message = SponsorBlock(main, game, tier);
            if (message != null) return false;
            int week = PlatformBridge.Week(main);
            var deal = new Deal { Tier = tier, SignedWeek = week };
            main.Pay(SponsorCost(tier), MarketingExpense);
            _lastSponsor = week;
            Deals[game.myID] = deal;
            if (game.inDevelopment && !game.isOnMarket)
            {
                game.AddHype(HypeGain[tier]);
                message = "已签约主播推广，直播试玩将在游戏发售时结算。";
                PlatformBridge.Pulse(main, "creator.sponsor", game.GetNameSimple(), 2, 1);
            }
            else
            {
                message = Premiere(game, deal, week, false);
            }
            return true;
        }

        internal static void OnRelease(gameScript game)
        {
            if (game == null || !game.isOnMarket || !CanRun(game.mS_) || !Eligible(game.mS_, game)) return;
            Deal deal;
            int week = PlatformBridge.Week(game.mS_);
            if (Deals.TryGetValue(game.myID, out deal) && deal.EndWeek < 0 && BlocksSponsor(deal, week))
                Premiere(game, deal, week, true);
        }

        private static int Roll(int gameId, int signedWeek, uint salt)
        {
            // Stable after reload, without consuming Unity's gameplay RNG.
            unchecked
            {
                uint value = (uint)gameId * 0x9e3779b9u ^ (uint)signedWeek ^ salt;
                value = (value ^ (value >> 16)) * 0x7feb352du;
                value = (value ^ (value >> 15)) * 0x846ca68bu;
                return (int)((value ^ (value >> 16)) % 100u);
            }
        }

        private static string Premiere(gameScript game, Deal deal, int week, bool warmedUp)
        {
            mainScript main = game.mS_;
            int tier = deal.Tier;
            int score = game.reviewTotal;
            int roll = Roll(game.myID, deal.SignedWeek, 0x51e3a271u);
            bool flop = tier == 3 && score < 68 && roll < 75;
            bool viral = tier == 3 && score >= 82 && roll < 40;
            string subject = game.GetNameSimple();
            string message;
            if (flop)
            {
                deal.SalesPercent = -12;
                deal.EndWeek = week + 4;
                game.AddHype(-20f);
                gameScript ip = game.script_mainIP != null ? game.script_mainIP : game;
                ip.ipPunkte = Mathf.Clamp(ip.ipPunkte - 10f, 0f, 1000f);
                PlatformBridge.Pulse(main, "creator.flop", subject, -13, -14);
                message = "顶流主播试玩翻车，游戏热度、IP 声望和短期销量下滑。";
            }
            else
            {
                int strength = Mathf.Clamp(score - 60, 0, 30);
                deal.SalesPercent = tier == 1 ? 8 + strength * 4 / 30 :
                    tier == 2 ? 14 + strength * 4 / 30 : 20 + strength * 6 / 30;
                deal.EndWeek = week + (viral ? 6 : tier == 3 ? 5 : 4);
                if (!warmedUp) game.AddHype(HypeGain[tier]);
                if (tier >= 2)
                {
                    int fans = (tier == 2 ? 700 : 1700) + Mathf.Clamp(score, 0, 100) * 18;
                    int crossoverGenre = CrossoverGenre(main, game);
                    int crossoverFans = crossoverGenre == game.maingenre ? 0 : fans / 2;
                    PlatformBridge.SafeAddFans(main, fans - crossoverFans, game.maingenre);
                    if (crossoverFans > 0) PlatformBridge.SafeAddFans(main, crossoverFans, crossoverGenre);
                }
                PlatformBridge.Pulse(main, viral ? "creator.viral" : "creator.sponsor", subject,
                    viral ? 12 : tier + 2, viral ? 10 : tier + 1);
                message = viral ? "顶流主播带动二创热潮，销量加成延长至 6 周。" : "主播试玩推广已生效。";
            }
            OpsState.AddLog("@SE18|" + message + "|" + subject);
            return message;
        }

        private static int CrossoverGenre(mainScript main, gameScript game)
        {
            if (main.genres_ == null || main.genres_.genres_FANS == null || main.genres_.genres_UNLOCK == null)
                return game.maingenre;
            int count = Math.Min(main.genres_.genres_FANS.Length, main.genres_.genres_UNLOCK.Length);
            if (game.subgenre >= 0 && game.subgenre < count && game.subgenre != game.maingenre &&
                main.genres_.genres_UNLOCK[game.subgenre])
                return game.subgenre;
            int best = game.maingenre;
            int fans = -1;
            for (int genre = 0; genre < count; genre++)
            {
                if (genre == game.maingenre || !main.genres_.genres_UNLOCK[genre] ||
                    main.genres_.genres_FANS[genre] <= fans) continue;
                best = genre;
                fans = main.genres_.genres_FANS[genre];
            }
            return best;
        }

        internal static string PromotionSummary(mainScript main, gameScript game)
        {
            Deal deal;
            if (game == null || !Deals.TryGetValue(game.myID, out deal)) return "";
            int week = PlatformBridge.Week(main);
            if (deal.EndWeek < 0 && BlocksSponsor(deal, week)) return NativeOpsHubWindow.T("预热合约待发售");
            if (deal.EndWeek < week) return NativeOpsHubWindow.T("直播赞助已结束");
            return string.Format(NativeOpsHubWindow.T("销量变化 {0}% · 剩余 {1} 周"),
                deal.SalesPercent.ToString("+0;-0;0"), Math.Max(0, deal.EndWeek - week));
        }

        internal static float SaleFactor(gameScript game)
        {
            if (game == null || !game.isOnMarket || game.inDevelopment || !CanRun(game.mS_) || !Eligible(game.mS_, game))
                return 1f;
            Deal deal;
            if (!Deals.TryGetValue(game.myID, out deal) || deal.EndWeek < PlatformBridge.Week(game.mS_)) return 1f;
            return 1f + deal.SalesPercent * 0.01f;
        }

        internal static void RetainHype(gameScript game, float hypeBefore)
        {
            if (Level == 0 || game == null || !game.isOnMarket || game.inDevelopment ||
                !CanRun(game.mS_) || !Eligible(game.mS_, game)) return;
            // Only recover part of the vanilla weekly decay (0.1 to 1 point).
            float drop = hypeBefore - game.hype;
            if (drop > 0f && drop <= 1.001f)
                game.AddHype(drop * Level * 0.1f);
        }

        internal static int DirectCooldown(mainScript main)
        {
            return main == null ? 0 : Math.Max(0, _nextDirect - PlatformBridge.Week(main));
        }

        internal static bool CanDirect(mainScript main)
        {
            return CanRun(main) && DirectCooldown(main) == 0 && CanPay(main, DirectCost) &&
                GetGames(main, true).Count > 0;
        }

        internal static bool HoldDirect(mainScript main, out string message)
        {
            if (!CanRun(main)) message = "官方直面会在 2008 年起的单人游戏中开放。";
            else if (DirectCooldown(main) > 0) message = "官方直面会仍在冷却期内。";
            else if (!CanPay(main, DirectCost)) message = "资金不足，无法举办官方直面会。";
            else
            {
                List<gameScript> games = GetGames(main, true);
                if (games.Count > 0)
                {
                    main.Pay(DirectCost, MarketingExpense);
                    _nextDirect = PlatformBridge.Week(main) + DirectCooldownWeeks;
                    var featured = new List<string>();
                    for (int i = 0; i < Math.Min(3, games.Count); i++)
                    {
                        games[i].AddHype(16f - i * 3f);
                        featured.Add(games[i].GetNameSimple());
                    }
                    string lineup = string.Join(" / ", featured.ToArray());
                    PlatformBridge.Pulse(main, "creator.direct", lineup, 6 + featured.Count, 4 + featured.Count);
                    message = "官方直面会已举办，参展新作获得预热。";
                    OpsState.AddLog("@SE18|" + message + "|" + lineup);
                    return true;
                }
                message = "暂无可参展的在研游戏。";
            }
            return false;
        }

        internal static long UpgradeCost()
        {
            return Level < 3 ? UpgradePrices[Level + 1] : 0;
        }

        internal static bool CanUpgrade(mainScript main)
        {
            return CanRun(main) && PlatformBridge.Week(main) >= _nextUpgrade && CanPay(main, UpgradeCost());
        }

        internal static bool Upgrade(mainScript main, out string message)
        {
            if (!CanRun(main)) message = "直播平台合作在 2008 年起的单人游戏中开放。";
            else if (Level >= 3) message = "创作者合作已达到最高等级。";
            else if (PlatformBridge.Week(main) < _nextUpgrade) message = "上一级合作仍在部署中。";
            else if (!CanPay(main, UpgradeCost())) message = "资金不足，无法升级创作者合作。";
            else
            {
                main.Pay(UpgradeCost(), MarketingExpense);
                Level++;
                _nextUpgrade = PlatformBridge.Week(main) + UpgradeCooldownWeeks;
                PlatformBridge.Pulse(main, "creator.invest", Level.ToString(CultureInfo.InvariantCulture), 2 + Level, 3 + Level);
                message = "创作者合作已升级。";
                OpsState.AddLog("@SE18|" + message + "|");
                return true;
            }
            return false;
        }

        internal static void Tick(mainScript main, int week)
        {
            if (!CanRun(main) || week <= _lastTick) return;
            _lastTick = week;
            LastWeeklyIncome = 0;
            long income = WeeklyShares[Level];
            if (income > 0 && main.money <= long.MaxValue - income && main.finanzenMonat != null &&
                main.finanzenMonat.Length > RevenueAccount && main.finanzenJahr != null &&
                main.finanzenJahr.Length > RevenueAccount &&
                main.finanzenMonat[RevenueAccount] <= long.MaxValue - income &&
                main.finanzenJahr[RevenueAccount] <= long.MaxValue - income)
            {
                main.Earn(income, CreatorRevenue);
                LastWeeklyIncome = income;
            }

            if (Deals.Count == 0) return;
            var expired = new List<int>();
            foreach (var pair in Deals)
                if (!BlocksSponsor(pair.Value, week)) expired.Add(pair.Key);
            foreach (int gameId in expired) Deals.Remove(gameId);
        }

        internal static void Write(StringBuilder output)
        {
            output.Append("CREATOR\t").Append(Level).Append('\t').Append(_lastTick).Append('\t')
                .Append(_lastSponsor).Append('\t').Append(_nextDirect).Append('\t').Append(_nextUpgrade)
                .Append('\t').Append(LastWeeklyIncome).AppendLine();
            foreach (var pair in Deals)
            {
                Deal deal = pair.Value;
                output.Append("CREATORDEAL\t").Append(pair.Key).Append('\t').Append(deal.Tier)
                    .Append('\t').Append(deal.SignedWeek).Append('\t').Append(deal.EndWeek)
                    .Append('\t').Append(deal.SalesPercent).AppendLine();
            }
        }

        internal static void Read(string[] columns)
        {
            if (columns == null || columns.Length == 0) return;
            if (columns[0] == "CREATOR" && columns.Length >= 7)
            {
                int level, lastTick, lastSponsor, nextDirect, nextUpgrade;
                long income;
                if (int.TryParse(columns[1], out level) && level >= 0 && level <= 3 &&
                    int.TryParse(columns[2], out lastTick) && lastTick >= -1 &&
                    int.TryParse(columns[3], out lastSponsor) && lastSponsor >= -1 &&
                    int.TryParse(columns[4], out nextDirect) && nextDirect >= 0 &&
                    int.TryParse(columns[5], out nextUpgrade) && nextUpgrade >= 0 &&
                    long.TryParse(columns[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out income) &&
                    income >= 0 && income <= WeeklyShares[level])
                {
                    Level = level;
                    _lastTick = lastTick;
                    _lastSponsor = lastSponsor;
                    _nextDirect = nextDirect;
                    _nextUpgrade = nextUpgrade;
                    LastWeeklyIncome = income;
                }
            }
            else if (columns[0] == "CREATORDEAL" && columns.Length >= 6)
            {
                int gameId, tier, signedWeek, endWeek, percent;
                if (int.TryParse(columns[1], out gameId) && gameId >= 0 &&
                    int.TryParse(columns[2], out tier) && tier >= 1 && tier <= 3 &&
                    int.TryParse(columns[3], out signedWeek) && signedWeek >= 0 && signedWeek <= int.MaxValue - 58 &&
                    int.TryParse(columns[4], out endWeek) && (endWeek == -1 || (endWeek > signedWeek && endWeek <= signedWeek + 58)) &&
                    int.TryParse(columns[5], out percent) && percent >= -12 && percent <= 26)
                    Deals[gameId] = new Deal { Tier = tier, SignedWeek = signedWeek, EndWeek = endWeek, SalesPercent = percent };
            }
        }
    }
}
