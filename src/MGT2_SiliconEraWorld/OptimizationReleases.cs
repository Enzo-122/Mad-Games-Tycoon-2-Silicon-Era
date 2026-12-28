using System;
using System.Collections.Generic;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OptimizationEngine
    {
        private static bool IsPlayerPort(mainScript main, gameScript game)
        {
            // Vanilla uses -1 for originals. A non-negative portID is the original game's ID.
            return IsPlayerProject(main, game) && game.portID >= 0 && game.portID != game.myID;
        }

        internal static void RecordPort(mainScript main, gameScript game)
        {
            if (CanWrite(main) && IsPlayerPort(main, game) && !State.Releases.ContainsKey(game.myID))
                State.PendingPorts[game.myID] = game.portID;
        }

        internal static OptimizationReport RecordRelease(mainScript main, gameScript game)
        {
            if (!CanWrite(main) || !IsPlayerProject(main, game) || !game.isOnMarket || State.Releases.ContainsKey(game.myID))
                return null;
            OptimizationReport report = Calculate(main, game);
            if (IsPlayerPort(main, game)) report.OriginalGameId = game.portID;
            State.Releases.Add(game.myID, report);
            State.PendingPorts.Remove(game.myID);
            State.Projects.Remove(game.myID);
            if (report.StaggerBonus > 0f) game.AddHype(GetStaggerHype(report.StaggerWeeks));
            return report;
        }

        private static void CalculateStagger(mainScript main, gameScript game, OptimizationReport report)
        {
            if (!IsPlayerPort(main, game) || report.Platforms.Count == 0) return;
            int target = report.Platforms[0].Type;
            foreach (OptimizationPlatformReport platform in report.Platforms)
                if (platform.Type != target) return;
            ApplyStagger(report, GetSourceWindow(main, game.portID, game.script_portOriginal), target);
        }

        private static void ApplyStagger(OptimizationReport report, OptimizationPortWindow source, int target)
        {
            if (source == null || target < 0 || target > 4 || target == source.SourceType) return;
            report.OriginalGameId = source.GameId;
            report.SourceType = source.SourceType;
            report.TargetType = target;
            report.StaggerWeeks = source.ElapsedWeeks;
            report.StaggerBonus = GetStaggerBonus(source.ElapsedWeeks);
        }

        internal static bool IsGoldenStagger(int weeks)
        {
            return weeks >= GoldStaggerStart && weeks <= GoldStaggerEnd;
        }

        private static float StaggerWindowStrength(int weeks)
        {
            if (weeks < GoldStaggerStart) return (weeks - MinStaggerWeeks) / (float)(GoldStaggerStart - MinStaggerWeeks);
            if (weeks > GoldStaggerEnd) return (MaxStaggerWeeks - weeks) / (float)(MaxStaggerWeeks - GoldStaggerEnd);
            return 1f;
        }

        internal static float GetStaggerBonus(int weeks)
        {
            return weeks < MinStaggerWeeks || weeks > MaxStaggerWeeks ? 0f : .10f + .06f * StaggerWindowStrength(weeks);
        }

        internal static int GetStaggerHype(int weeks)
        {
            return GetStaggerBonus(weeks) <= 0f ? 0 : 22 + (int)Math.Round(12f * StaggerWindowStrength(weeks));
        }

        internal static float GetStaggerSalesBonus(int weeks)
        {
            return GetStaggerBonus(weeks) <= 0f ? 0f : .18f + .14f * StaggerWindowStrength(weeks);
        }

        internal static float StaggerSaleFactor(gameScript game)
        {
            OptimizationReport report;
            if (!State.Releases.TryGetValue(game.myID, out report) || report.StaggerBonus < .10f) return 1f;
            var main = game.mS_;
            int age = AbsoluteWeek(main.year, main.month, main.week) - AbsoluteWeek(report.Year, report.Month, report.Week);
            return age > 0 && age <= StaggerSalesWeeks ? 1f + GetStaggerSalesBonus(report.StaggerWeeks) : 1f;
        }

        internal static OptimizationPortWindow GetSourceWindow(mainScript main, int id, gameScript original)
        {
            if (main == null || id < 0) return null;
            return SourceWindow(main, original != null && original.myID == id ? original : FindGame(main, id), id);
        }

        internal static int GetTargetEcosystem(mainScript main, int[] ids)
        {
            if (ids == null || main.arrayPlatformsScripts == null) return -1;
            int ecosystem = -1;
            foreach (int id in ids)
            {
                if (id < 0) continue;
                int type = -1;
                foreach (platformScript platform in main.arrayPlatformsScripts)
                    if (platform != null && platform.myID == id)
                    {
                        type = GetPlatformType(platform);
                        break;
                    }
                if (type < 0 || (ecosystem >= 0 && type != ecosystem)) return -1;
                ecosystem = type;
            }
            return ecosystem;
        }

        private static OptimizationPortWindow SourceWindow(mainScript main, gameScript original, int id)
        {
            OptimizationReport release;
            int type, count, year, month, week, gap;
            string name;
            int now = AbsoluteWeek(main.year, main.month, main.week);
            if (State.Releases.TryGetValue(id, out release))
            {
                if (release.OriginalGameId >= 0 || release.Platforms.Count == 0) return null;
                type = release.Platforms[0].Type;
                foreach (OptimizationPlatformReport platform in release.Platforms)
                    if (platform.Type != type) return null;
                count = release.Platforms.Count;
                year = release.Year;
                month = release.Month;
                week = release.Week;
                gap = now - AbsoluteWeek(year, month, week);
                name = release.GameName;
            }
            else
            {
                if (!IsPlayerProject(main, original) || original.portID >= 0 || original.inDevelopment
                    || original.reviewTotal <= 0 || original.date_year < 1976 || original.date_month < 1
                    || original.date_month > 12) return null;
                List<platformScript> platforms = GetPlatforms(main, original);
                count = platforms.Count;
                if (count == 0) return null;
                type = GetPlatformType(platforms[0]);
                foreach (platformScript p in platforms)
                    if (GetPlatformType(p) != type) return null;
                year = original.date_year;
                month = original.date_month;
                // Legacy saves did not record a release week. Use native weeks sold only if the date agrees.
                int firstWeek = AbsoluteWeek(year, month, 1);
                int byMarketWeeks = now - original.weeksOnMarket;
                if (byMarketWeeks < firstWeek || byMarketWeeks > firstWeek + 4) return null;
                gap = original.weeksOnMarket;
                week = byMarketWeeks - firstWeek + 1;
                name = original.myName ?? "";
            }
            if (type < 0 || type > 4 || gap < 0) return null;
            return new OptimizationPortWindow {
                GameId = id, GameName = name, SourceType = type, SourcePlatformCount = count,
                ElapsedWeeks = gap, Year = year, Month = month, Week = week
            };
        }

        private static readonly Dictionary<int, gameScript> _gameIndex = new Dictionary<int, gameScript>();
        private static mainScript _gameIndexOwner;
        private static gameScript[] _indexedGameArray;
        private static int _lastIdRetryWeek = -1;

        internal static void ResetGameIndex()
        {
            _gameIndexOwner = null;
            _indexedGameArray = null;
            _lastIdRetryWeek = -1;
            _gameIndex.Clear();
        }

        internal static gameScript FindGame(mainScript main, int id)
        {
            if (!main || !main.games_ || main.games_.arrayGamesScripts == null) return null;
            var titles = main.games_.arrayGamesScripts;
            // The loader can finalize an ID in place after exposing the array.
            // Reject a stale key immediately. Coalesce absent-ID retries for the week.
            int stamp = main.year * 64 + main.month * 5 + main.week;
            gameScript result;
            if (ReferenceEquals(_gameIndexOwner, main) && ReferenceEquals(_indexedGameArray, titles))
            {
                bool known = _gameIndex.TryGetValue(id, out result);
                if (known && result && result.myID == id) return result;
                if (!known && _lastIdRetryWeek == stamp) return null;
                _lastIdRetryWeek = stamp;
            }
            else _lastIdRetryWeek = -1;
            _gameIndex.Clear();
            foreach (gameScript game in titles)
            {
                if (!game) continue;
                if (!_gameIndex.ContainsKey(game.myID)) _gameIndex.Add(game.myID, game);
            }
            _gameIndexOwner = main;
            _indexedGameArray = titles;
            return _gameIndex.TryGetValue(id, out result) && result ? result : null;
        }

        internal static List<OptimizationPortWindow> GetPortWindows(mainScript main)
        {
            var result = new List<OptimizationPortWindow>();
            if (main == null) return result;
            foreach (OptimizationReport release in State.Releases.Values)
            {
                OptimizationPortWindow window = SourceWindow(main, null, release.GameId);
                if (window != null && window.ElapsedWeeks <= MaxStaggerWeeks) result.Add(window);
            }
            if (main.games_ != null && main.games_.arrayGamesScripts != null)
                foreach (gameScript game in main.games_.arrayGamesScripts)
                {
                    if (game == null || State.Releases.ContainsKey(game.myID)) continue;
                    OptimizationPortWindow window = SourceWindow(main, game, game.myID);
                    if (window != null && window.ElapsedWeeks <= MaxStaggerWeeks) result.Add(window);
                }
            result.Sort(delegate(OptimizationPortWindow a, OptimizationPortWindow b) {
                int compare = a.ElapsedWeeks.CompareTo(b.ElapsedWeeks);
                return compare != 0 ? compare : b.GameId.CompareTo(a.GameId);
            });
            return result;
        }

        internal static List<OptimizationPortRecord> GetPortHistory()
        {
            var result = new List<OptimizationPortRecord>();
            foreach (OptimizationReport release in State.Releases.Values)
            {
                if (release.StaggerBonus <= 0f || release.OriginalGameId < 0) continue;
                result.Add(new OptimizationPortRecord {
                    GameId = release.GameId, GameName = release.GameName, OriginalGameId = release.OriginalGameId,
                    SourceType = release.SourceType, TargetType = release.TargetType, GapWeeks = release.StaggerWeeks,
                    QualityBonus = release.StaggerBonus, Year = release.Year, Month = release.Month, Week = release.Week
                });
            }
            result.Sort(delegate(OptimizationPortRecord a, OptimizationPortRecord b) {
                int delta = AbsoluteWeek(b.Year, b.Month, b.Week).CompareTo(AbsoluteWeek(a.Year, a.Month, a.Week));
                return delta != 0 ? delta : b.GameId.CompareTo(a.GameId);
            });
            return result;
        }

        // Week 5 is transient inside the weekly update and equals the following month at week 1.
        private static int AbsoluteWeek(int year, int month, int week)
        {
            return (Clamp(year, 1900, 9999) - 1900) * 48 + (Clamp(month, 1, 12) - 1) * 4 + Clamp(week, 1, 5) - 1;
        }
    }
}
