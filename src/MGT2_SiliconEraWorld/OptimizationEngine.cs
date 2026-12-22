using System;
using System.Collections.Generic;

namespace Mgt2SiliconEraWorld
{
    internal enum OptimizationDepth { None, Standard, Deep }
    internal enum OptimizationCompression { None, Standard, AggressiveAi }
    internal enum OptimizationActionResult
    {
        Success, ReadOnly, AlreadyResearching, MaxLevel, InsufficientFunds,
        AiUnavailable, InvalidProject, InvalidPlatform, InvalidPlan
    }

    internal sealed class OptimizationResearch
    {
        public int TargetLevel, WeeksRemaining, TotalWeeks;
        public long Cost;
        public bool UsesAi;
    }

    internal sealed class OptimizationPlatformReport
    {
        public int PlatformId, Type = -1;
        public string Name = "";
        public double SizeMb, CapacityMb;
        public OptimizationDepth Depth;
        public OptimizationCompression Compression;
        public long TuningCredit;
        public double Ratio { get { return CapacityMb > 0d ? SizeMb / CapacityMb : 0d; } }
        public bool Oversize { get { return Ratio > 1d; } }
        public bool Severe { get { return Ratio >= 1.25d; } }
    }

    internal sealed class OptimizationReport
    {
        public int GameId, GameSize, FeatureCount, CraftLevel, StaggerWeeks, Year, Month, Week;
        public int OriginalGameId = -1, SourceType = -1, TargetType = -1;
        public string GameName = "";
        public float TechLevel = 1f, QualityModifier, StaggerBonus;
        public bool Severe, Oversize, MultiPlatformRisk, Good;
        public double WorstRatio;
        public bool HasTargets { get { return Platforms.Count > 0; } }
        public bool Risk { get { return Severe || MultiPlatformRisk; } }
        public readonly List<OptimizationPlatformReport> Platforms = new List<OptimizationPlatformReport>();
    }

    internal sealed class OptimizationPortWindow
    {
        public int GameId, SourceType, SourcePlatformCount, ElapsedWeeks, Year, Month, Week;
        public string GameName = "";
    }

    internal sealed class OptimizationPortRecord
    {
        public int GameId, OriginalGameId, SourceType, TargetType, GapWeeks, Year, Month, Week;
        public string GameName = "";
        public float QualityBonus;
    }

    internal sealed class OptimizationProjectPlan
    {
        public OptimizationDepth Depth;
        public OptimizationCompression Compression;
        public long TuningCredit, CompressionCredit;
    }

    internal sealed class OptimizationState
    {
        public int CraftLevel;
        public OptimizationResearch Research;
        internal int LastResearchTick = -1;
        internal readonly Dictionary<int, Dictionary<int, OptimizationProjectPlan>> Projects =
            new Dictionary<int, Dictionary<int, OptimizationProjectPlan>>();
        internal readonly Dictionary<int, int> PendingPorts = new Dictionary<int, int>();
        internal readonly Dictionary<int, OptimizationReport> Releases = new Dictionary<int, OptimizationReport>();
    }

    internal static partial class OptimizationEngine
    {
        internal const int MinStaggerWeeks = 6;
        internal const int MaxStaggerWeeks = 40;
        internal const int GoldStaggerStart = 12;
        internal const int GoldStaggerEnd = 24;
        internal const int StaggerSalesWeeks = 8;
        internal const double SevereRatio = 1.25d;
        private const int MaxCraftLevel = 5;
        internal static readonly OptimizationState State = new OptimizationState();

        private static readonly double[] CraftSize = { 1d, .90d, .80d, .71d, .63d, .55d };
        private static readonly double[] DepthSize = { 1d, .90d, .75d };
        private static readonly double[] CompressionSize = { 1d, .72d, .46d };
        private static readonly double[] SizeTiers = { 1d, 2.8d, 8d, 22d, 51d, 100d };
        private static readonly double[] TypeSize = { 1d, .90d, .67d, .50d, .60d, .83d };
        private static readonly int[] EraYears = { 1976, 1985, 1995, 2000, 2005, 2010, 2015, 2020, 2025, 2035 };
        private static readonly double[] EraBaseMb = { .008d, .04d, 1d, 18d, 90d, 300d, 850d, 1600d, 2400d, 4000d };
        // Relative install/media budgets per generation, in MB.
        private static readonly double[][] EraCapacityMb = {
            new[] { .125d, 1.44d, 60d, 1024d, 6144d, 20480d, 65536d, 184320d, 256000d, 393216d },
            new[] { .032d, .75d, 32d, 720d, 4096d, 12288d, 51200d, 122880d, 163840d, 262144d },
            new[] { .016d, .25d, 4d, 64d, 512d, 2048d, 12288d, 32768d, 65536d, 98304d },
            new[] { .016d, .125d, 2d, 12d, 64d, 400d, 3072d, 12288d, 24576d, 49152d },
            new[] { .064d, .75d, 48d, 384d, 3072d, 8192d, 24576d, 49152d, 81920d, 131072d },
            new[] { .064d, .50d, 20d, 384d, 3072d, 8192d, 24576d, 65536d, 98304d, 163840d }
        };

        internal static void Reset()
        {
            State.CraftLevel = 0;
            State.Research = null;
            State.LastResearchTick = -1;
            State.Projects.Clear();
            State.PendingPorts.Clear();
            State.Releases.Clear();
            IndustryAi.ResetLookup();
        }

        internal static bool CanWrite(mainScript main)
        {
            return main != null && !main.multiplayer && !main.mpLobbyOpen;
        }

        internal static bool IsPlayerProject(mainScript main, gameScript game)
        {
            return main != null && game != null && game.myID >= 0 && game.developerID == main.myID
                && !game.typ_contractGame && !game.typ_bundle && !game.typ_bundleAddon && !game.typ_budget && !game.typ_goty;
        }

        private static bool IsActiveProject(mainScript main, gameScript game)
        {
            return IsPlayerProject(main, game) && game.inDevelopment && !game.isOnMarket && !game.pubAngebot && !game.schublade;
        }

        internal static List<gameScript> GetInDevelopment(mainScript main)
        {
            var result = new List<gameScript>();
            if (main != null && main.games_ != null && main.games_.arrayGamesScripts != null)
                foreach (gameScript game in main.games_.arrayGamesScripts)
                    if (IsActiveProject(main, game)) result.Add(game);
            result.Sort(delegate(gameScript a, gameScript b) { return b.myID.CompareTo(a.myID); });
            return result;
        }

        private static string GetPlatformName(platformScript p)
        {
            return p.GetName() ?? p.myName ?? p.name_EN ?? string.Empty;
        }

        internal static int GetPlatformType(platformScript p)
        {
            if (p == null) return -1;
            if (p.typ >= 0 && p.typ <= 4) return p.typ;
            string n = GetPlatformName(p).Trim().ToLowerInvariant();
            if (n == "pc" || n.StartsWith("pc ", StringComparison.Ordinal) || n == "personal computer"
                || n.Contains("windows") || n.Contains("dos pc")) return 0;
            if (n.Contains("steam deck") || n.Contains("game boy") || n.Contains("gameboy")
                || n.Contains("handheld") || n.Contains("nintendo ds") || n.Contains("switch")
                || n.Contains("psp") || n.Contains("game gear") || n.Contains("vita")) return 2;
            if (n.Contains("iphone") || n.Contains("android") || n.Contains("mobile")
                || n.Contains("smartphone") || n.Contains("ios") || n.Contains("symbian")) return 3;
            if (n.Contains("arcade") || n.Contains("coin-op")) return 4;
            if (n.Contains("playstation") || n.Contains("xbox") || n.Contains("nintendo") || n.Contains("sega")
                || n.Contains("console") || n.Contains("famicom") || n == "nes" || n == "snes" || n.Contains("atari 2600")) return 1;
            return -1;
        }

        private static List<platformScript> GetPlatforms(mainScript main, gameScript game)
        {
            var result = new List<platformScript>();
            var ids = new HashSet<int>();
            if (game.gamePlatformScript != null)
                foreach (platformScript p in game.gamePlatformScript)
                    if (p != null && p.myID >= 0 && ids.Add(p.myID)) result.Add(p);
            if (game.gamePlatform != null && main != null && main.arrayPlatformsScripts != null)
                foreach (int id in game.gamePlatform)
                {
                    if (id < 0 || ids.Contains(id)) continue;
                    foreach (platformScript p in main.arrayPlatformsScripts)
                        if (p != null && p.myID == id)
                        {
                            ids.Add(id);
                            result.Add(p);
                            break;
                        }
                }
            return result;
        }

        private static int GetCraftLevel(mainScript main, gameScript game)
        {
            if (main == null || game.engineID < 0) return 0;
            engineScript engine = game.engineS_;
            if ((engine == null || engine.myID != game.engineID) && main.arrayEnginesScripts != null)
                foreach (engineScript e in main.arrayEnginesScripts)
                    if (e != null && e.myID == game.engineID)
                    {
                        engine = e;
                        break;
                    }
            return engine != null && engine.myID == game.engineID && engine.ownerID == main.myID ? State.CraftLevel : 1;
        }

        private static float EngineTech(mainScript main, gameScript game)
        {
            if (main == null || main.eF_ == null || game.gameEngineFeature == null) return 1f;
            engineFeatures tech = main.eF_;
            if (tech.engineFeatures_UNLOCK == null || tech.engineFeatures_LEVEL == null) return 1f;
            int limit = Math.Min(tech.engineFeatures_UNLOCK.Length, tech.engineFeatures_LEVEL.Length);
            int count = 0, sum = 0;
            foreach (int id in game.gameEngineFeature)
            {
                if (id < 0 || id >= limit || !tech.engineFeatures_UNLOCK[id]) continue;
                // Start-year and sandbox unlocks can bypass the native progress array.
                if (tech.engineFeatures_RES_POINTS_LEFT != null && id < tech.engineFeatures_RES_POINTS_LEFT.Length
                    && tech.engineFeatures_RES_POINTS_LEFT[id] > 0f && tech.engineFeatures_RES_POINTS != null
                    && id < tech.engineFeatures_RES_POINTS.Length
                    && tech.engineFeatures_RES_POINTS_LEFT[id] < tech.engineFeatures_RES_POINTS[id]) continue;
                sum += Clamp(tech.engineFeatures_LEVEL[id], 1, 10);
                count++;
            }
            return count == 0 ? 1f : (float)sum / count;
        }

        internal static OptimizationReport Evaluate(mainScript main, gameScript game)
        {
            if (game == null) return new OptimizationReport();
            OptimizationReport previous;
            return State.Releases.TryGetValue(game.myID, out previous) ? previous : Calculate(main, game);
        }

        private static OptimizationReport Calculate(mainScript main, gameScript game)
        {
            var r = new OptimizationReport {
                GameId = game.myID, GameName = game.myName ?? "", Year = main == null ? 1976 : main.year,
                Month = main == null ? 1 : main.month, Week = main == null ? 1 : main.week,
                GameSize = Clamp(game.gameSize, 0, 5), TechLevel = EngineTech(main, game), CraftLevel = GetCraftLevel(main, game)
            };
            if (game.gameGameplayFeatures != null)
                foreach (bool feature in game.gameGameplayFeatures) if (feature) r.FeatureCount++;
            double date = r.Year + (Clamp(r.Month, 1, 12) - 1) / 12d;
            double raw = Curve(date, EraBaseMb) * SizeTiers[r.GameSize] * (1d + (r.TechLevel - 1d) * (1.4d / 9d))
                * (1d + r.FeatureCount * .01d) * CraftSize[r.CraftLevel];
            int untuned = 0, deep = 0;
            foreach (platformScript p in GetPlatforms(main, game))
            {
                int type = GetPlatformType(p);
                int index = type < 0 ? 5 : type;
                OptimizationProjectPlan plan = GetProjectPlan(game.myID, p.myID);
                OptimizationDepth depth = plan == null ? OptimizationDepth.None : plan.Depth;
                OptimizationCompression compression = plan == null ? OptimizationCompression.None : plan.Compression;
                // Fixed hardware stays constrained after its first plausible generation of use.
                double mediaDate = p.date_year >= 1976 && (type == 1 || type == 2 || type == 4)
                    ? Math.Min(date, p.date_year + 5d) : date;
                var row = new OptimizationPlatformReport {
                    PlatformId = p.myID, Name = GetPlatformName(p), Type = type, Depth = depth, Compression = compression,
                    TuningCredit = plan == null ? 0L : plan.TuningCredit,
                    SizeMb = raw * TypeSize[index] * DepthSize[(int)depth] * CompressionSize[(int)compression],
                    CapacityMb = Curve(mediaDate, EraCapacityMb[index])
                };
                r.Severe |= row.Severe;
                r.Oversize |= row.Oversize;
                r.WorstRatio = Math.Max(r.WorstRatio, row.Ratio);
                if (depth == OptimizationDepth.None) untuned++;
                if (depth == OptimizationDepth.Deep) deep++;
                r.Platforms.Add(row);
            }
            r.MultiPlatformRisk = r.GameSize >= 3 && r.Platforms.Count > 1 && untuned > 0;
            r.Good = r.HasTargets && deep == r.Platforms.Count && r.WorstRatio <= .80d;
            if (r.Risk)
            {
                double sizePenalty = r.Severe ? .03d + Math.Min(.04d, (r.WorstRatio - SevereRatio) * .035d) : 0d;
                double tuningPenalty = r.MultiPlatformRisk
                    ? .03d + .01d * (r.GameSize - 3) + .01d * Math.Min(3, untuned - 1) : 0d;
                r.QualityModifier = -(float)Math.Min(.09d, sizePenalty + tuningPenalty);
            }
            else if (r.Good)
                r.QualityModifier = (float)(.02d + .03d * Clamp((.80d - r.WorstRatio) / .65d, 0d, 1d));
            CalculateStagger(main, game, r);
            r.QualityModifier += r.StaggerBonus;
            return r;
        }

        private static int Clamp(int n, int min, int max) { return Math.Min(max, Math.Max(min, n)); }
        private static double Clamp(double n, double min, double max) { return Math.Min(max, Math.Max(min, n)); }
        private static double Curve(double date, double[] values)
        {
            if (date <= EraYears[0]) return values[0];
            for (int i = 1; i < EraYears.Length; i++)
                if (date <= EraYears[i])
                    return values[i - 1] * Math.Pow(values[i] / values[i - 1], (date - EraYears[i - 1]) / (EraYears[i] - EraYears[i - 1]));
            return values[values.Length - 1];
        }
    }
}
