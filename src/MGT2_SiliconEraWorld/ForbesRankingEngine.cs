using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using MiyoStockMarket;

namespace Mgt2SiliconEraWorld
{
    internal static class ForbesRankingEngine
    {
        internal const int InterviewEvent = 2001;
        internal sealed class Entry
        {
            internal publisherScript Publisher;
            internal string Name, Executive, Role;
            internal bool IsPlayer;
            internal int CompanyId;
            internal decimal Liquid, Intellectual, Technology, Subsidiaries, Personal;
            internal decimal Total { get { return Liquid + Intellectual + Technology + Subsidiaries; } }
            internal decimal Value(bool executives) { return executives ? Personal : Total; }
        }

        private sealed class Leader
        {
            internal readonly string Company, Name;
            internal readonly int Start, End, StakeBasisPoints;
            internal Leader(string company, string name, int start, int end, int stake)
            { Company = company; Name = name; Start = start; End = end; StakeBasisPoints = stake; }
        }

        // NPC executives are date-bound profiles. Private stakes use editorial estimates (basis points).
        private static readonly Leader[] Leaders = {
            new Leader("Nintendo", "Hiroshi Yamauchi", 1976, 2002, 1000),
            new Leader("Nintendo", "Satoru Iwata", 2002, 2015, 30),
            new Leader("Nintendo", "Tatsumi Kimishima", 2015, 2018, 20),
            new Leader("Nintendo", "Shuntaro Furukawa", 2018, 9999, 20),
            new Leader("Sony", "Akio Morita", 1976, 1994, 500),
            new Leader("Sony", "Nobuyuki Idei", 1995, 2005, 30),
            new Leader("Sony", "Howard Stringer", 2005, 2012, 20),
            new Leader("Sony", "Kazuo Hirai", 2012, 2018, 20),
            new Leader("Sony", "Kenichiro Yoshida", 2018, 2025, 20),
            new Leader("Sony", "Hiroki Totoki", 2025, 9999, 20),
            new Leader("Microsoft", "Bill Gates", 1976, 2000, 1500),
            new Leader("Microsoft", "Steve Ballmer", 2000, 2014, 400),
            new Leader("Microsoft", "Satya Nadella", 2014, 9999, 20),
            new Leader("Nvidia", "Jensen Huang", 1993, 9999, 350),
            new Leader("Electronic Arts", "Trip Hawkins", 1982, 1991, 1200),
            new Leader("Electronic Arts", "Larry Probst", 1991, 2007, 150),
            new Leader("Electronic Arts", "John Riccitiello", 2007, 2013, 35),
            new Leader("Electronic Arts", "Andrew Wilson", 2013, 9999, 35),
            new Leader("Valve", "Gabe Newell", 1996, 9999, 5000),
            new Leader("Ubisoft", "Yves Guillemot", 1986, 9999, 900),
            new Leader("Capcom", "Kenzo Tsujimoto", 1983, 9999, 1200),
            new Leader("Activision", "Bobby Kotick", 1991, 2024, 225),
            new Leader("Activision Blizzard", "Bobby Kotick", 2008, 2024, 225),
            new Leader("Take-Two", "Strauss Zelnick", 2007, 9999, 100),
            new Leader("Take-Two Interactive", "Strauss Zelnick", 2007, 9999, 100),
            new Leader("Bethesda", "Robert Altman", 1999, 2021, 1200),
            new Leader("Paradox Interactive", "Fredrik Wester", 2009, 2018, 3300),
            new Leader("Paradox Interactive", "Ebba Ljungerud", 2018, 2021, 20),
            new Leader("Paradox Interactive", "Fredrik Wester", 2021, 9999, 3300),
            new Leader("Epic Games", "Tim Sweeney", 1991, 9999, 4000),
            new Leader("Square Enix", "Yoichi Wada", 2003, 2013, 30),
            new Leader("Square Enix", "Yosuke Matsuda", 2013, 2023, 20),
            new Leader("Square Enix", "Takashi Kiryu", 2023, 9999, 20)
        };
        private static readonly List<Entry> Companies = new List<Entry>();
        private static readonly List<Entry> Executives = new List<Entry>();
        private static readonly FieldInfo MarketMain = AccessTools.Field(typeof(StockMarketManager), "mS_");
        private static readonly FieldInfo Loading = AccessTools.Field(typeof(StockMarketManager), "loadSessionPending");
        private static Func<publisherScript, long> _companyValue;
        private static Func<gameScript, long> _ipValue;
        private static Func<gameScript, long> _rankedIpValue;
        private static mainScript _main;
        private static int _stamp = -1;
        internal static int BestMilestone { get; private set; }
        internal static int Revision { get; private set; }
        internal static bool MarketLoading { get; private set; }

        internal static void Invalidate() { _stamp = -1; }

        internal static void Reset()
        {
            Invalidate();
            _main = null;
            Companies.Clear();
            Executives.Clear();
            BestMilestone = 0;
            MarketLoading = false;
            Revision++;
        }

        internal static void Write(List<string> lines)
        {
            if (BestMilestone > 0) lines.Add("V2FORBES\t" + BestMilestone.ToString(CultureInfo.InvariantCulture));
        }

        internal static bool Read(string[] p)
        {
            int rank;
            if (p.Length > 1 && int.TryParse(p[1], out rank) && (rank == 1 || rank == 5 || rank == 10 || rank == 20))
                BestMilestone = rank;
            return true;
        }

        internal static IList<Entry> Board(mainScript main, bool executives)
        {
            Refresh(main);
            return executives ? Executives : Companies;
        }

        internal static void TickWeekly(mainScript main)
        {
            Board(main, false);
            if (!OpinionEngine.CanWrite(main) || MarketLoading) return;
            int place = Companies.FindIndex(c => c.IsPlayer) + 1;
            if (place <= 0 || place > 20 || Companies.Count <= 1) return;
            int threshold = place == 1 ? 1 : place <= 5 ? 5 : place <= 10 ? 10 : 20;
            if (BestMilestone != 0 && BestMilestone <= threshold) return;
            BestMilestone = threshold;
            string company = main.GetCompanyName();
            OpinionEngine.Pulse(main, "forbes", company, "#" + place.ToString(CultureInfo.CurrentCulture), 6, 8);
            var ev = new IndustryEventDilemma {
                Id = WorldState.AllocId(), EventTypeId = InterviewEvent, TargetPublisherId = -1,
                Title = SplitLedger.T("福布斯封面专访"),
                Description = SplitLedger.F("{0} 跃升至全球财富榜第 {1} 名，编辑部向你发来封面专访邀请。", company, place),
                ChoiceAText = SplitLedger.T("接受专访：在售作品热度与品牌好感提升"),
                ChoiceBText = SplitLedger.T("谢绝专访：专注研发，提升团队稳定度"),
                WeeksRemaining = 8
            };
            WorldState.AddEvent(ev);
            PatentAndIpEngine.PostLeftNews(main, ev.Title + "\n" + ev.Description, 34);
            WorldAlertHud.ShowToast(ev.Title, ev.Description, 3, 2);
        }

        private static void Refresh(mainScript main)
        {
            if (main == null || !main.officeLoaded || main.arrayPublisherScripts == null) return;
            var market = StockMarketManager.Instance;
            bool marketReady = market != null && market.IsInitialized && market.Companies != null &&
                MarketMain != null && ReferenceEquals(MarketMain.GetValue(market), main) &&
                Loading != null && !(bool)Loading.GetValue(market);
            int stamp = main.year * 48 + (main.month - 1) * 4 + main.week;
            if (ReferenceEquals(main, _main) && stamp == _stamp && MarketLoading == !marketReady) return;
            _main = main;
            _stamp = stamp;
            MarketLoading = !marketReady;
            Revision++;
            Companies.Clear();
            Executives.Clear();

            var quotes = new Dictionary<int, StockCompany>();
            if (marketReady)
                foreach (StockCompany firm in market.Companies)
                    if (firm != null) quotes[firm.ID] = firm;

            var ips = new Dictionary<int, decimal>();
            var roots = new HashSet<int>();
            if (main.games_ != null && main.games_.arrayGamesScripts != null)
                foreach (var game in main.games_.arrayGamesScripts)
                {
                    if (game == null || game.inDevelopment || game.releaseDate > 0 || game.myID < 0 ||
                        (game.mainIP >= 0 && game.mainIP != game.myID) ||
                        (game.script_mainIP != null && game.script_mainIP != game) || !roots.Add(game.myID)) continue;
                    int owner = game.ownerID >= 0 ? game.ownerID : game.developerID;
                    decimal prior;
                    ips.TryGetValue(owner, out prior);
                    ips[owner] = prior + RankedIpValue(game);
                }

            var player = new Entry { Publisher = main.myPubS_, CompanyId = main.myID, IsPlayer = true, Name = main.GetCompanyName(),
                Role = "玩家公司", Executive = string.IsNullOrEmpty(main.playerName) ? "玩家 CEO" : main.playerName, Technology = ForbesTechnology.Value(main) };
            StockCompany playerQuote;
            quotes.TryGetValue(main.myID, out playerQuote);
            player.Liquid = Math.Max((decimal)main.money, Cap(playerQuote));
            ips.TryGetValue(main.myID, out player.Intellectual);
            var seen = new HashSet<int>();
            foreach (publisherScript pub in main.arrayPublisherScripts)
            {
                if (pub == null || pub.isPlayer || pub.myID == main.myID || !seen.Add(pub.myID)) continue;
                StockCompany quote;
                quotes.TryGetValue(pub.myID, out quote);
                AddCompany(main, player, pub, quote, ips);
            }
            foreach (StockCompany quote in quotes.Values)
            {
                if (quote.IsPlayer || quote.ID == main.myID || !seen.Add(quote.ID)) continue;
                AddCompany(main, player, quote.Script, quote, ips);
            }
            player.Liquid = Math.Max(0, player.Liquid);
            player.Personal = player.Total * (DeepEvents.Affiliated(main) ? 0m : playerQuote != null && playerQuote.IsListed ? Stake(playerQuote, main.myID) :
                ForbesTechnology.PrivateFounderFraction()) + (marketReady ? Math.Max(0L, market.PlayerPersonalMoney) : 0L);
            Companies.Add(player);
            Executives.Add(player);
            Companies.Sort((a, b) => Compare(a, b, false));
            Executives.Sort((a, b) => Compare(a, b, true));
        }

        private static void AddCompany(mainScript main, Entry player, publisherScript pub, StockCompany quote,
            Dictionary<int, decimal> ips)
        {
            bool listed = quote != null && quote.IsListed && quote.StockShares > 0;
            bool subsidiary = pub != null && pub.ownerID == main.myID;
            if (!subsidiary && !listed && (pub == null || !pub.isUnlocked)) return;
            if (!subsidiary && (pub != null && (pub.tf_geschlossen ||
                (pub.date_year_end > 0 && (pub.date_year_end < main.year ||
                    pub.date_year_end == main.year && pub.date_month_end <= main.month))))) return;
            if ((pub != null && (pub.date_year > main.year || pub.date_year == main.year && pub.date_month > main.month)) ||
                (pub == null && quote.StartYear > main.year)) return;

            int id = pub == null ? quote.ID : pub.myID;
            decimal corporation = Math.Max(Cap(quote), pub == null ? Math.Max(0L, quote.ComVal) : CompanyValue(main, pub));
            decimal portfolio;
            ips.TryGetValue(id, out portfolio);
            if (subsidiary)
            {
                player.Subsidiaries += corporation + portfolio;
                return;
            }

            if (quote != null) player.Liquid += Stake(quote, main.myID) * Cap(quote);
            string name = pub == null ? quote.Name : pub.GetName();
            string role = pub != null && pub.ownPlatform ? "平台巨头" :
                (pub == null ? quote.IsDeveloper : pub.developer) ? "游戏开发商" : "游戏发行商";
            var entry = new Entry { CompanyId = id, Publisher = pub, Name = name, Liquid = corporation,
                Intellectual = portfolio, Role = role };
            Companies.Add(entry);
            var leader = FindLeader(pub == null ? name : pub.name_EN, name, main.year);
            if (leader == null || Executives.Exists(x => x.Executive == leader.Name)) return;
            entry.Executive = leader.Name;
            entry.Personal = entry.Total * leader.StakeBasisPoints / 10000m;
            Executives.Add(entry);
        }

        private static int Compare(Entry a, Entry b, bool executives)
        {
            int value = b.Value(executives).CompareTo(a.Value(executives));
            if (value != 0) return value;
            // Stable ties rank by publisher ID.
            return a.CompanyId.CompareTo(b.CompanyId);
        }

        private static Leader FindLeader(string source, string display, int year)
        {
            foreach (Leader leader in Leaders)
                if (year >= leader.Start && year < leader.End &&
                    (string.Equals(source, leader.Company, StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(display, leader.Company, StringComparison.OrdinalIgnoreCase))) return leader;
            return null;
        }

        private static decimal Stake(StockCompany company, int id)
        {
            long held;
            return company.StockShares > 0 && company.Shareholders != null && company.Shareholders.TryGetValue(id, out held)
                ? Math.Max(0m, Math.Min(1m, (decimal)held / company.StockShares)) : 0m;
        }

        private static decimal Cap(StockCompany company)
        {
            return company != null && company.IsListed && company.StockShares > 0 &&
                company.CurrentPrice > 0 && !float.IsInfinity(company.CurrentPrice) ? Math.Max(0L, company.MarketCap) : 0m;
        }

        private static long RankedIpValue(gameScript game)
        {
            if (_rankedIpValue == null) _rankedIpValue = BalanceMethod<gameScript>("GetRankedIpWert");
            return _rankedIpValue == null ? IpValue(game) : Math.Max(0L, _rankedIpValue(game));
        }

        internal static long IpValue(gameScript game)
        {
            if (_ipValue == null) _ipValue = BalanceMethod<gameScript>("GetEffectiveIpWert");
            return Math.Max(0, _ipValue == null ? game.GetIpWert() : _ipValue(game));
        }

        private static long CompanyValue(mainScript main, publisherScript publisher)
        {
            if (_companyValue == null) _companyValue = BalanceMethod<publisherScript>("GetEffectiveFirmenwert");
            // The vanilla getter can cap the stored value in place.
            if (main.multiplayer || publisher.firmenwert > 30000000)
                return Math.Max(0L, publisher.firmenwert);
            return Math.Max(0L, _companyValue == null ? publisher.GetFirmenwert() : _companyValue(publisher));
        }

        private static Func<T, long> BalanceMethod<T>(string name)
        {
            var type = AccessTools.TypeByName("Mgt2SiliconEraBalance.SiliconEraBalancePlugin");
            var method = type == null ? null : AccessTools.Method(type, name);
            return method == null ? null : (Func<T, long>)Delegate.CreateDelegate(typeof(Func<T, long>), method);
        }
    }
}




