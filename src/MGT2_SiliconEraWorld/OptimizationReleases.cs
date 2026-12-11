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
            if (report.StaggerBonus > 0f) game.AddHype(12f);
            return report;
        }

        private static void CalculateStagger(mainScript main, gameScript game, OptimizationReport report)
        {
            if (!IsPlayerPort(main, game) || report.Platforms.Count != 1) return;
            int target = report.Platforms[0].Type;
            if (target != 0 && target != 2 && target != 3) return;
            int id;
            if (!State.PendingPorts.TryGetValue(game.myID, out id) || id != game.portID) id = game.portID;
            if (game.script_portOriginal != null && game.script_portOriginal.myID == id)
            {
                ApplyStagger(report, SourceWindow(main, game.script_portOriginal, id), target);
                return;
            }
            ApplyStagger(report, SourceWindow(main, FindGame(main, id), id), target);
        }

        private static void ApplyStagger(OptimizationReport report, OptimizationPortWindow source, int target)
        {
            if (source == null || target == source.SourceType) return;
            report.OriginalGameId = source.GameId;
            report.SourceType = source.SourceType;
            report.TargetType = target;
            report.StaggerWeeks = source.ElapsedWeeks;
            report.StaggerBonus = GetStaggerBonus(source.ElapsedWeeks);
        }

        internal static float GetStaggerBonus(int elapsedWeeks)
        {
            if (elapsedWeeks < MinStaggerWeeks || elapsedWeeks > MaxStaggerWeeks) return 0f;
            const int bestWeek = 16;
            double window = elapsedWeeks <= bestWeek
                ? (elapsedWeeks - MinStaggerWeeks) / (double)(bestWeek - MinStaggerWeeks)
                : (MaxStaggerWeeks - elapsedWeeks) / (double)(MaxStaggerWeeks - bestWeek);
            return (float)(.04d + .03d * window);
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
                    || !original.isOnMarket || original.date_year < 1976 || original.date_month < 1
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
            if (type < 0 || (count != 1 && type != 1) || gap < 0) return null;
            return new OptimizationPortWindow {
                GameId = id, GameName = name, SourceType = type, SourcePlatformCount = count,
                ElapsedWeeks = gap, Year = year, Month = month, Week = week
            };
        }

        private static gameScript FindGame(mainScript main, int id)
        {
            if (main.games_ == null || main.games_.arrayGamesScripts == null) return null;
            foreach (gameScript game in main.games_.arrayGamesScripts)
                if (game != null && game.myID == id) return game;
            return null;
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
