using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mgt2SiliconEraOps
{
    internal static class DigitalStorefront
    {
        internal const string DefaultName = "Silicon Store";
        internal const long StartCost = 600000;
        private const int BuildDuration = 4;
        private const int LaunchDuration = 4;
        private const int OperationsAccount = 11;
        // Serialization sanity checks. Gameplay uses the year and the current tier.
        private const long SaveAudienceLimit = 10000000000L;
        private const int SavePartnerLimit = 1000000;

        private static readonly Dictionary<int, int> ExclusiveLaunches = new Dictionary<int, int>();
        private static int _openingWeek = -1;
        private static int _lastWeek = -1;
        private static int _saleStart = -1;
        private static int _giftStart = -1;
        private static int _receiptWeek = -1;
        private static long _launchUnits;
        private static long _launchRebate;

        internal static string Name { get; private set; }
        internal static int Level { get; private set; }
        internal static int Commission { get; private set; }
        internal static bool Exclusive { get; private set; }
        internal static long Mau { get; private set; }
        internal static int Publishers { get; private set; }
        internal static long LastCommission { get; private set; }
        internal static long LastRebate { get; private set; }
        internal static long LastMaintenance { get; private set; }
        internal static long HardwareUnits { get; private set; }
        internal static bool ReducedService { get; private set; }

        static DigitalStorefront() { Reset(); }

        internal static void Reset()
        {
            Name = DefaultName;
            Level = 0;
            Commission = 20;
            Exclusive = false;
            Mau = 0;
            Publishers = 0;
            LastCommission = 0;
            LastRebate = 0;
            LastMaintenance = 0;
            HardwareUnits = 0;
            ReducedService = false;
            _openingWeek = _lastWeek = _saleStart = _giftStart = _receiptWeek = -1;
            _launchUnits = _launchRebate = 0;
            ExclusiveLaunches.Clear();
        }

        internal static bool IsUnlocked(mainScript main)
        {
            return main != null && (main.year >= 2003 ||
                (main.hardwareFeatures_ != null && ResearchUnlocked(main.hardwareFeatures_.hardFeat_NAME_EN,
                    main.hardwareFeatures_.hardFeat_UNLOCK, "Internet ready", "Wireless Internet [Wi-Fi]")) ||
                (main.gF_ != null && ResearchUnlocked(main.gF_.gameplayFeatures_NAME_EN,
                    main.gF_.gameplayFeatures_UNLOCK, "Online Multiplayer", "Online Leaderboards")));
        }

        private static bool ResearchUnlocked(string[] names, bool[] unlocked, string first, string second)
        {
            if (names == null || unlocked == null) return false;
            for (int i = 0; i < Math.Min(names.Length, unlocked.Length); i++)
            {
                if (unlocked[i] && (string.Equals(names[i], first, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(names[i], second, StringComparison.OrdinalIgnoreCase))) return true;
            }
            return false;
        }

        internal static int BuildWeeks(mainScript main)
        {
            return main == null || Level > 0 || _openingWeek < 0
                ? 0 : Math.Max(1, _openingWeek - PlatformBridge.Week(main));
        }

        internal static int SaleCooldown(mainScript main) { return TimeLeft(main, _saleStart, 16); }
        internal static int GiftCooldown(mainScript main) { return TimeLeft(main, _giftStart, 8); }
        internal static int SaleWeeks(mainScript main) { return TimeLeft(main, _saleStart, 2); }

        private static int TimeLeft(mainScript main, int start, int duration)
        {
            return main == null || start < 0 ? 0 : Math.Max(0, start + duration - PlatformBridge.Week(main));
        }

        internal static long UpgradeCost() { return Level == 1 ? 2500000L : Level == 2 ? 15000000L : 0L; }
        internal static long SaleCost() { return 90000L * Math.Max(1, Level) + Reach(Mau) / 6; }
        internal static long GiftCost() { return 140000L * Math.Max(1, Level) + Reach(Mau) / 4; }

        private static bool Ready(mainScript main, bool online, out string notice)
        {
            if (!SiliconEraOpsPlugin.CanMutate(main) || !main.officeLoaded)
            {
                notice = "数字发行平台仅在单机经营中可操作。";
                return false;
            }
            if (online && Level == 0)
            {
                notice = "数字发行平台尚未上线。";
                return false;
            }
            notice = "";
            return true;
        }

        private static bool Spend(mainScript main, long cost, out string notice)
        {
            if (main.money < cost)
            {
                notice = "数字发行平台预算不足。";
                return false;
            }
            main.Pay(cost, OperationsAccount);
            notice = "";
            return true;
        }

        internal static bool Open(mainScript main, string name, out string notice)
        {
            if (!Ready(main, false, out notice)) return false;
            if (!IsUnlocked(main))
            {
                notice = "数字发行平台于 2003 年解锁，也可通过互联网或在线技术提前开放。";
                return false;
            }
            if (_openingWeek >= 0 || Level > 0)
            {
                notice = "数字发行平台已经立项。";
                return false;
            }
            if (!Spend(main, StartCost, out notice)) return false;
            Name = CleanName(name);
            _openingWeek = PlatformBridge.Week(main) + BuildDuration;
            notice = "数字发行平台开始筹建，预计 4 周上线。";
            return true;
        }

        internal static bool Rename(mainScript main, string name, out string notice)
        {
            if (!Ready(main, false, out notice)) return false;
            if (Level == 0 && _openingWeek < 0)
            {
                notice = "请先创立数字发行平台。";
                return false;
            }
            Name = CleanName(name);
            notice = "数字发行平台名称已更新。";
            return true;
        }

        private static string CleanName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return DefaultName;
            var result = new StringBuilder();
            foreach (string element in TextElements(name.Trim()))
            {
                if (result.Length + element.Length > 32) break;
                char first = element[0];
                if (!char.IsControl(first) && first != '<' && first != '>') result.Append(element);
            }
            string clean = result.ToString().Trim();
            return clean.Length > 0 ? clean : DefaultName;
        }

        private static IEnumerable<string> TextElements(string value)
        {
            var elements = StringInfo.GetTextElementEnumerator(value);
            while (elements.MoveNext()) yield return elements.GetTextElement();
        }

        internal static bool Upgrade(mainScript main, out string notice)
        {
            if (!Ready(main, true, out notice)) return false;
            if (Level >= 3)
            {
                notice = "数字发行平台已达到最高等级。";
                return false;
            }
            if (Mau < (Level == 1 ? 50000L : 350000L))
            {
                notice = Level == 1 ? "开放第三方商城需要 50,000 月活用户。" : "建设全球云游戏生态需要 350,000 月活用户。";
                return false;
            }
            if (!Spend(main, UpgradeCost(), out notice)) return false;
            Level++;
            if (Level == 2) Publishers = 6;
            notice = Level == 2 ? "第三方数字商城已开放。" : "全球云游戏与生态旗舰已上线。";
            PlatformBridge.Pulse(main, "store.upgrade", Name, 5, 6);
            return true;
        }

        internal static bool SetCommission(mainScript main, int value, out string notice)
        {
            if (!Ready(main, true, out notice)) return false;
            if (value != 12 && value != 20 && value != 30)
            {
                notice = "商城抽成可设为 12%、20% 或 30%。";
                return false;
            }
            Commission = value;
            notice = "商城抽成策略已更新。";
            return true;
        }

        internal static bool SetExclusive(mainScript main, bool value, out string notice)
        {
            if (!Ready(main, true, out notice)) return false;
            Exclusive = value;
            notice = value ? "后续符合条件的自家 PC 新游将首发独占 4 周。" : "后续自家 PC 新游恢复普通发行，已发售作品履行原有约定。";
            return true;
        }

        internal static bool StartSale(mainScript main, out string notice)
        {
            if (!Ready(main, true, out notice)) return false;
            if (SaleCooldown(main) > 0)
            {
                notice = "季节性大促尚在冷却。";
                return false;
            }
            if (!Spend(main, SaleCost(), out notice)) return false;
            _saleStart = PlatformBridge.Week(main);
            notice = main.month >= 4 && main.month <= 9 ? "夏季特卖已开启，持续 2 周。" : "冬季特卖已开启，持续 2 周。";
            PlatformBridge.Pulse(main, "store.sale", Name, 7, 3);
            return true;
        }

        internal static bool StartGift(mainScript main, out string notice)
        {
            if (!Ready(main, true, out notice)) return false;
            if (GiftCooldown(main) > 0)
            {
                notice = "每周喜加一尚在冷却。";
                return false;
            }
            if (!Spend(main, GiftCost(), out notice)) return false;
            _giftStart = PlatformBridge.Week(main);
            // Marketing spends acquire users immediately. Weekly operations independently handle retention.
            Mau = Math.Min(Capacity(main.year, Level), Mau + 13000L * Level + Mau / 12);
            notice = "喜加一活动已开始，版权补贴带来一批新用户。";
            PlatformBridge.Pulse(main, "store.gift", Name, 12, -3);
            return true;
        }

        internal static void OnLaunch(gameScript game, bool firstSellingWeek = false)
        {
            if (game == null || Level == 0 || !Exclusive || !IsOwnGame(game) || !game.isOnMarket ||
                !game.digitalVersion || game.gameTyp == 2 || game.freeware || game.typ_addon ||
                game.typ_mmoaddon || game.typ_addonStandalone || game.typ_budget ||
                game.typ_bundle || game.typ_bundleAddon || PcFraction(game) == 0f) return;
            int end = PlatformBridge.Week(game.mS_) + LaunchDuration + (firstSellingWeek ? -1 : Math.Max(0, game.releaseDate));
            if (!ExclusiveLaunches.ContainsKey(game.myID)) ExclusiveLaunches.Add(game.myID, end);
        }

        private static bool IsOwnGame(gameScript game)
        {
            return SiliconEraOpsPlugin.CanMutate(game.mS_) && game.mS_.officeLoaded && game.publisherID == game.mS_.myID && !game.typ_contractGame;
        }

        private static float PcFraction(gameScript game)
        {
            if (game.gamePlatformScript == null) return 0f;
            int count = 0;
            int pc = 0;
            foreach (platformScript platform in game.gamePlatformScript)
            {
                if (platform == null) continue;
                count++;
                if (platform.typ == 0) pc++;
            }
            return count == 0 ? 0f : (float)pc / count;
        }

        private static bool IsExclusiveLaunch(gameScript game, int week)
        {
            int end;
            return game.releaseDate <= 0 && ExclusiveLaunches.TryGetValue(game.myID, out end) && week <= end;
        }

        private static bool SaleActive(int week)
        {
            return _saleStart >= 0 && week > _saleStart && week - _saleStart <= 2;
        }

        internal static float SaleFactor(gameScript game)
        {
            if (game == null || Level == 0 || !game.isOnMarket || !game.digitalVersion || !IsOwnGame(game)) return 1f;
            int week = PlatformBridge.Week(game.mS_);
            if (IsExclusiveLaunch(game, week))
            {
                float share = PcFraction(game);
                float penalty = Math.Max(0f, 0.13f * (1f - (float)Mau / 300000f));
                return 1f - share * penalty;
            }
            return !ReducedService && SaleActive(week) && game.weeksOnMarket >= 4 ? 1.10f + 0.05f * Level : 1f;
        }

        internal static void RecordSales(gameScript game, long onlineBefore)
        {
            if (game == null || Level == 0 || !game.digitalVersion || !IsOwnGame(game) || ReducedService ||
                game.sellsPerWeek == null || game.sellsPerWeek.Length == 0 ||
                game.sellsPerWeekOnline == null || game.sellsPerWeekOnline.Length == 0 ||
                game.verkaufspreis == null || game.verkaufspreis.Length <= 3 ||
                game.verkaufspreis[3] <= 0 || onlineBefore < 0 || game.sellsTotalOnline <= onlineBefore) return;
            int week = PlatformBridge.Week(game.mS_);
            if (week <= _lastWeek || !IsExclusiveLaunch(game, week)) return;

            // Vanilla stores a rounded weekly total and a digital percentage, not absolute digital units.
            double share = game.sellsPerWeekOnline[0] / 100.0;
            if (!(share > 0.0) || double.IsInfinity(share)) return;
            long digitalUnits = Math.Min(game.sellsTotalOnline - onlineBefore,
                (long)Math.Round(Math.Max(0, game.sellsPerWeek[0]) * Math.Min(1.0, share)));
            long pcUnits = (long)(digitalUnits * (double)PcFraction(game));
            if (pcUnits <= 0) return;
            if (_receiptWeek != week)
            {
                _receiptWeek = week;
                _launchUnits = _launchRebate = 0;
            }
            _launchUnits += pcUnits;
            _launchRebate += pcUnits * Math.Min(10000L, game.verkaufspreis[3]) * 30 / 100;
        }

        // Large platforms reach progressively less active users. Only the marginal
        // audience is discounted, so a bigger audience still yields more commission.
        private static long Reach(long audience)
        {
            return (long)(audience / Math.Pow(1.0 + audience / 8000000.0, 0.40));
        }

        internal static long Capacity(int year, int level)
        {
            long global = year <= 2008 ? 25000000L :
                year < 2010 ? 52500000L : year <= 2015 ? 80000000L :
                year <= 2020 ? 80000000L + (year-2015L)*34000000L :
                250000000L + (long)(450000000.0 * (1.0 - Math.Exp(-(year-2020L)/10.0)));
            return level <= 1 ? global/100 : level == 2 ? global/8 : global;
        }

        private static int PartnerCapacity(int year, int level)
        {
            return level <= 1 ? 0 : (level == 2 ? 180 : 640) + (int)(Capacity(year,level)/20000L);
        }

        internal static void Tick(mainScript main, int week)
        {
            if (!SiliconEraOpsPlugin.CanMutate(main) || !main.officeLoaded || week <= _lastWeek || _openingWeek < 0) return;
            _lastWeek = week;
            if (Level == 0)
            {
                if (week < _openingWeek) return;
                Level = 1;
                Mau = 22000;
                PlatformBridge.Pulse(main, "store.open", Name, 6, 4);
            }

            HardwareUnits = StoreHardware.ReadUnits(main);
            long launchUnits = _receiptWeek == week ? _launchUnits : 0;
            LastRebate = _receiptWeek == week ? _launchRebate : 0;
            bool sale = SaleActive(week);
            long upkeep = 1400L * Level + Reach(Mau) / 33 + Publishers * 33L;
            long outreach = 0;
            if (sale) outreach += 6000L * Level + Mau / 18;
            int splitAppeal = Commission == 12 ? 150 : Commission == 20 ? 100 : 65;
            long globalDiscovery = Level == 3 ? (long)(Math.Sqrt((double)Mau) * Math.Min(90.0, Publishers/35.0)) : 0L;
            long arrivals = 1250L * Level + Publishers * 55L + Mau / 86 + globalDiscovery;
            if (Level > 1) arrivals = arrivals * splitAppeal / 100;
            long newUsers = arrivals + outreach + Math.Min(18000L * Level, HardwareUnits / 850) +
                Math.Min(85000L, launchUnits * 5);
            long audience = Math.Min(Capacity(main.year, Level), Math.Max(0, Mau - Mau / 85 + newUsers));
            int recruits = 0;
            if (Level > 1)
            {
                int partnerCap = PartnerCapacity(main.year, Level);
                recruits = Math.Min(Math.Max(0, partnerCap - Publishers), (1 + (int)(audience / 135000)) * splitAppeal / 100 +
                    (Commission == 30 ? (week % 2 == 0 ? 1 : 0) : Commission == 12 ? 2 : 1));
            }

            long commission = WeeklyCommission(audience, Publishers + recruits, sale);
            ReducedService = main.money < upkeep && (decimal)main.money + LastRebate + commission < upkeep;
            if (ReducedService)
            {
                // Keep an affordable core service online and suspend paid outreach and onboarding.
                long reduced = upkeep / 3;
                if ((decimal)main.money + LastRebate + WeeklyCommission(Mau, Publishers, false) / 2 >= reduced)
                {
                    LastMaintenance = reduced;
                    LastCommission = WeeklyCommission(Mau, Publishers, false) / 2;
                    Mau = Math.Max(0, Mau - Mau / 50 + arrivals / 5);
                }
                else
                {
                    LastMaintenance = 0;
                    LastCommission = 0;
                    Mau -= Mau / 30;
                }
            }
            else
            {
                LastMaintenance = upkeep;
                LastCommission = commission;
                Mau = audience;
                Publishers += recruits;
            }

            if (LastRebate > 0) main.Earn(LastRebate, OperationsAccount);
            if (LastCommission > 0) main.Earn(LastCommission, OperationsAccount);
            if (LastMaintenance > 0 && main.money >= LastMaintenance) main.Pay(LastMaintenance, OperationsAccount);
            RemoveExpiredLaunches(week);
        }

        private static long WeeklyCommission(long audience, int partners, bool sale)
        {
            // Each additional partner fills a smaller share of the catalogue gaps.
            // Average weekly third-party spend is below one dollar per effective
            // user. A new store needs partner supply to cover its fixed costs.
            long turnover = Reach(audience) * partners * 68L / ((partners + 90L) * 100L);
            if (sale) turnover = turnover * 5 / 4;
            return turnover * Commission / 100;
        }

        private static void RemoveExpiredLaunches(int week)
        {
            List<int> expired = null;
            foreach (var launch in ExclusiveLaunches)
            {
                if (launch.Value > week) continue;
                if (expired == null) expired = new List<int>();
                expired.Add(launch.Key);
            }
            if (expired == null) return;
            foreach (int id in expired) ExclusiveLaunches.Remove(id);
        }

        internal static void Write(StringBuilder output)
        {
            if (_openingWeek < 0) return;
            output.AppendFormat(CultureInfo.InvariantCulture,
                "STORE\t{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}\t{13}\t{14}",
                Name, Level, Commission, Exclusive ? 1 : 0, Mau, Publishers, _openingWeek, _lastWeek,
                _saleStart, _giftStart, LastCommission, LastRebate, LastMaintenance, HardwareUnits, ReducedService ? 1 : 0)
                .AppendLine();
            foreach (var launch in ExclusiveLaunches)
                output.AppendFormat(CultureInfo.InvariantCulture, "STORELAUNCH\t{0}\t{1}", launch.Key, launch.Value).AppendLine();
        }

        internal static void Read(string[] columns)
        {
            if (columns.Length < 2) return;
            if (columns[0] == "STORELAUNCH" && columns.Length >= 3)
            {
                int id, end;
                if (int.TryParse(columns[1], out id) && id >= 0 &&
                    int.TryParse(columns[2], out end) && end > _lastWeek) ExclusiveLaunches[id] = end;
            }
            if (columns[0] != "STORE" || columns.Length < 16) return;

            int level, commission, publishers, opening, last, sale, gift;
            long mau, earnings, rebate, costs, units;
            if (!int.TryParse(columns[2], out level) || level < 0 || level > 3 ||
                !int.TryParse(columns[3], out commission) || (commission != 12 && commission != 20 && commission != 30) ||
                !long.TryParse(columns[5], out mau) || mau < 0 || mau > SaveAudienceLimit ||
                !int.TryParse(columns[6], out publishers) || publishers < 0 || publishers > SavePartnerLimit ||
                !int.TryParse(columns[7], out opening) || opening < 0 ||
                !int.TryParse(columns[8], out last) || last < -1 ||
                !int.TryParse(columns[9], out sale) || sale < -1 || sale > int.MaxValue - 16 ||
                !int.TryParse(columns[10], out gift) || gift < -1 || gift > int.MaxValue - 8 ||
                !long.TryParse(columns[11], out earnings) || earnings < 0 ||
                !long.TryParse(columns[12], out rebate) || rebate < 0 ||
                !long.TryParse(columns[13], out costs) || costs < 0 ||
                !long.TryParse(columns[14], out units) || units < 0) return;
            Name = CleanName(columns[1]);
            Level = level;
            Commission = commission;
            Exclusive = columns[4] == "1";
            Mau = mau;
            Publishers = level <= 1 ? 0 : publishers;
            _openingWeek = opening;
            _lastWeek = last;
            _saleStart = sale;
            _giftStart = gift;
            LastCommission = earnings;
            LastRebate = rebate;
            LastMaintenance = costs;
            HardwareUnits = units;
            ReducedService = columns[15] == "1";
        }
    }
}
