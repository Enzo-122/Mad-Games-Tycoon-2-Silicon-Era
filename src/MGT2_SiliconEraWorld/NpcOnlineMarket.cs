using System;
using System.Collections.Generic;

namespace Mgt2SiliconEraWorld
{
    /// <summary>A title's estimated weekly online audience. Game IDs are local to the current save.</summary>
    public sealed class NpcOnlineTitle
    {
        public int GameId { get; private set; }
        public string Name { get; private set; }
        public int BusinessModel { get; private set; }
        public int GenreId { get; private set; }
        public int Review { get; private set; }
        public int WeeksOnMarket { get; private set; }
        public long ActivePlayers { get; private set; }
        public long NativeActivePlayers { get; private set; }
        public double MarketShare { get; private set; }
        public bool IsNpc { get { return true; } }

        internal NpcOnlineTitle(gameScript game, long active, double marketTotal)
        {
            GameId = game.myID;
            Name = game.myName ?? string.Empty;
            BusinessModel = game.gameTyp;
            GenreId = game.maingenre;
            Review = game.reviewTotal;
            WeeksOnMarket = game.weeksOnMarket;
            ActivePlayers = active;
            NativeActivePlayers = NpcOnlineMarket.NativeActivity(game);
            MarketShare = marketTotal > 0 ? active / marketTotal : 0;
        }
    }

    /// <summary>An immutable snapshot of NPC online games, ordered by estimated active players.</summary>
    public sealed class NpcOnlineSnapshot
    {
        private readonly Dictionary<int, NpcOnlineTitle> _byGameId;

        public int Year { get; private set; }
        public int Month { get; private set; }
        public int Week { get; private set; }
        public bool IsAvailable { get; private set; }
        public bool IsMultiplayer { get; private set; }
        public long TotalActivePlayers { get; private set; }
        public IReadOnlyList<NpcOnlineTitle> Titles { get; private set; }

        internal NpcOnlineSnapshot(int year, int month, int week, bool multiplayer)
            : this(year, month, week, multiplayer, null, 0)
        {
        }

        internal NpcOnlineSnapshot(int year, int month, int week, bool multiplayer,
            List<NpcOnlineTitle> titles, double marketTotal)
        {
            Year = year;
            Month = month;
            Week = week;
            IsAvailable = titles != null;
            IsMultiplayer = multiplayer;
            TotalActivePlayers = NpcOnlineMarket.ToActivity(marketTotal);
            Titles = (titles ?? new List<NpcOnlineTitle>(0)).AsReadOnly();
            _byGameId = new Dictionary<int, NpcOnlineTitle>(Titles.Count);
            foreach (NpcOnlineTitle row in Titles) _byGameId.Add(row.GameId, row);
        }

        public bool TryGetNpcActivity(int gameId, out NpcOnlineTitle title)
        {
            return _byGameId.TryGetValue(gameId, out title);
        }
    }

    /// <summary>Read-only weekly online market statistics provided by Silicon Era World.</summary>
    public static class NpcOnlineMarket
    {
        private sealed class Estimate
        {
            internal readonly gameScript Game;
            internal readonly long RecentSales;
            internal long Active;

            internal Estimate(gameScript game, long recentSales)
            {
                Game = game;
                RecentSales = recentSales;
            }
        }

        private static readonly NpcOnlineSnapshot NoSession = new NpcOnlineSnapshot(0, 0, 0, false);
        private static volatile NpcOnlineSnapshot _snapshot = NoSession;
        private static mainScript _main;

        public static NpcOnlineSnapshot GetSnapshot()
        {
            return _snapshot;
        }

        public static bool TryGetNpcActivity(int gameId, out NpcOnlineTitle title)
        {
            return _snapshot.TryGetNpcActivity(gameId, out title);
        }

        internal static void Reset()
        {
            _snapshot = NoSession;
            _main = null;
        }

        internal static void Refresh(mainScript main)
        {
            if (main == null) { Reset(); return; }

            int year, month, week;
            ReadCalendar(main, out year, out month, out week);

            bool multiplayer = main.multiplayer;
            bool canRead = !main.mpLobbyOpen && (main.save_ == null || !main.save_.loadingSavegame)
                && (!multiplayer || (main.mpCalls_ != null && main.mpCalls_.isServer));
            gameScript[] games = canRead && main.games_ != null ? main.games_.arrayGamesScripts : null;
            NpcOnlineSnapshot previous = _snapshot;
            if (_main == main && previous.Year == year && previous.Month == month &&
                previous.Week == week && previous.IsMultiplayer == multiplayer && previous.IsAvailable == (games != null))
                return;

            _main = main;
            _snapshot = new NpcOnlineSnapshot(year, month, week, multiplayer);
            if (games == null) return;

            // Keep the original catalog scan to one pass. Player profiles are read once per weekly refresh.
            var titles = new List<Estimate>();
            var seen = new HashSet<int>();
            var bestByLane = new Dictionary<Tuple<int, int>, long>();
            var bestByModel = new long[3];
            long bestOverall = 0;
            double marketTotal = 0;
            var profiles = multiplayer ? null : NpcOnlineLiveOps.ReadPlayerProfiles(main);
            foreach (gameScript game in games)
            {
                if (!IsEligible(game, main) || !seen.Add(game.myID)) continue;
                long recentSales = RecentSales(game.sellsPerWeek, game.weeksOnMarket);
                if (IsNpcGame(game))
                {
                    titles.Add(new Estimate(game, recentSales));
                    continue;
                }

                long active = NpcOnlineLiveOps.ReadPlayerActivity(profiles, game.myID);
                if (active <= 0) active = NativeActivity(game);
                if (active == 0) active = recentSales;
                if (active == 0) continue;
                marketTotal += active;
                bestOverall = Math.Max(bestOverall, active);
                bestByModel[game.gameTyp] = Math.Max(bestByModel[game.gameTyp], active);
                if (game.maingenre < 0) continue;
                var lane = Tuple.Create(game.gameTyp, game.maingenre);
                long best;
                if (!bestByLane.TryGetValue(lane, out best) || active > best) bestByLane[lane] = active;
            }

            foreach (Estimate title in titles)
            {
                gameScript game = title.Game;
                long anchor;
                if (!bestByLane.TryGetValue(Tuple.Create(game.gameTyp, game.maingenre), out anchor))
                    anchor = bestByModel[game.gameTyp];
                if (anchor == 0) anchor = bestOverall;
                title.Active = EstimateActivity(NativeActivity(game), game.sellsTotal, title.RecentSales,
                    game.reviewTotal, game.weeksOnMarket, game.gameTyp == 2, anchor);
                marketTotal += title.Active;
            }

            var rows = new List<NpcOnlineTitle>(titles.Count);
            foreach (Estimate title in titles) rows.Add(new NpcOnlineTitle(title.Game, title.Active, marketTotal));
            rows.Sort(CompareTitles);
            _snapshot = new NpcOnlineSnapshot(year, month, week, multiplayer, rows, marketTotal);
        }

        internal static bool TryGetLiveNpc(gameScript game, out NpcOnlineTitle title)
        {
            title = null;
            mainScript main = _main;
            NpcOnlineSnapshot current = _snapshot;
            if (!current.IsAvailable || main == null || main.multiplayer || main.mpLobbyOpen ||
                (main.save_ != null && main.save_.loadingSavegame) || !IsEligible(game, main) || !IsNpcGame(game))
                return false;

            int year, month, week;
            ReadCalendar(main, out year, out month, out week);
            return current.Year == year && current.Month == month && current.Week == week &&
                current.TryGetNpcActivity(game.myID, out title);
        }

        private static void ReadCalendar(mainScript main, out int year, out int month, out int week)
        {
            year = main.year;
            month = main.month;
            week = main.week;
            // Vanilla settles week 5 before advancing the calendar to day one of the next month.
            if (week == 5 && month >= 1 && month <= 12)
            {
                week = 1;
                month++;
                if (month > 12) { month = 1; year++; }
            }
        }

        private static int CompareTitles(NpcOnlineTitle a, NpcOnlineTitle b)
        {
            int activity = b.ActivePlayers.CompareTo(a.ActivePlayers);
            return activity != 0 ? activity : a.GameId.CompareTo(b.GameId);
        }

        private static bool IsEligible(gameScript game, mainScript main)
        {
            return game != null && game.mS_ == main && game.myID >= 0 &&
                (game.gameTyp == 1 || game.gameTyp == 2) &&
                game.isOnMarket && !game.inDevelopment && !game.schublade && game.releaseDate <= 0 &&
                (game.weeksOnMarket > 0 || game.sellsTotal > 0 || game.abonnements > 0) &&
                !game.typ_addon && !game.typ_addonStandalone && !game.typ_mmoaddon &&
                !game.typ_bundle && !game.typ_bundleAddon && !game.typ_budget && !game.typ_goty &&
                !game.typ_contractGame && !game.auftragsspiel;
        }

        private static bool IsNpcGame(gameScript game)
        {
            return !game.IsMyGame() && game.DeveloperIsNPC() && game.PublisherIsNPC() && game.OwnerIsNPC();
        }

        internal static long NativeActivity(gameScript game)
        {
            // Vanilla tracks live MMO/F2P accounts in abonnements. A sale this week also
            // provides the baseline consumed by LiveOps while there are no subscriptions.
            if (game.abonnements > 0) return game.abonnements;
            int[] weeks = game.sellsPerWeek;
            return weeks != null && weeks.Length > 0 ? Math.Max(0, weeks[0]) : 0;
        }

        private static long RecentSales(int[] history, int weeks)
        {
            if (history == null || history.Length == 0) return 0;
            int length = Math.Min(Math.Min(4, history.Length), Math.Max(1, weeks));
            long units = 0;
            for (int i = 0; i < length; i++) units += Math.Max(0, history[i]) * (long)(length - i);
            return units / (length * (length + 1) / 2);
        }

        internal static long EstimateActivity(long native, long installs, long recent, int review,
            int weeks, bool freeToPlay, long anchor)
        {
            // Sales represent arrivals, not active accounts. The cumulative audience caps every estimate.
            long audience = Math.Max(native, Math.Max(installs, recent));
            double score = Clamp(review > 0 ? review : 60, 0, 100);
            double age = Math.Max(0, weeks);
            double retention = (0.05 + score * 0.0035) * (freeToPlay ? 1.0 : 0.75);
            double decay = 1.0 / (1.0 + age / 32.0);
            double organic = Math.Max(recent * (1.0 + 4.0 * retention), audience * retention * decay);
            double reference = anchor * Clamp((score - 40.0) / 150.0, 0.05, 0.35)
                * Clamp(1.0 - age / 48.0 * 0.05, 0.4, 1.0);
            return Math.Max(native, Math.Min(audience, ToActivity(Math.Max(organic, reference))));
        }

        private static double Clamp(double value, double minimum, double maximum)
        {
            return Math.Min(maximum, Math.Max(minimum, value));
        }

        internal static long ToActivity(double value)
        {
            return value >= long.MaxValue ? long.MaxValue : (long)value;
        }
    }
}
