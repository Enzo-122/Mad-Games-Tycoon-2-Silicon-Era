using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OptimizationEngine
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        internal static void WriteState(StringBuilder builder)
        {
            OptimizationResearch research = State.Research;
            Row(builder, "OPT", N(State.CraftLevel), N(State.LastResearchTick), N(research == null ? 0 : research.TargetLevel),
                N(research == null ? 0 : research.WeeksRemaining), N(research == null ? 0 : research.TotalWeeks),
                N(research == null ? 0 : research.Cost), N(research != null && research.UsesAi ? 1 : 0));
            foreach (var project in State.Projects)
                foreach (var entry in project.Value)
                {
                    OptimizationProjectPlan plan = entry.Value;
                    Row(builder, "OPTP", N(project.Key), N(entry.Key), N((int)plan.Depth), N((int)plan.Compression),
                        N(plan.TuningCredit), N(plan.CompressionCredit));
                }
            foreach (var entry in State.PendingPorts) Row(builder, "OPTS", N(entry.Key), N(entry.Value));
            foreach (OptimizationReport r in State.Releases.Values)
            {
                int flags = (r.Severe ? 1 : 0) | (r.Oversize ? 2 : 0) | (r.MultiPlatformRisk ? 4 : 0) | (r.Good ? 8 : 0);
                Row(builder, "OPTR", N(r.GameId), T(r.GameName), N(r.GameSize), D(r.TechLevel), N(r.FeatureCount), N(r.CraftLevel),
                    D(r.QualityModifier), D(r.StaggerBonus), N(r.StaggerWeeks), N(r.OriginalGameId), N(r.SourceType),
                    N(r.TargetType), N(r.Year), N(r.Month), N(r.Week), N(flags), D(r.WorstRatio));
                foreach (OptimizationPlatformReport p in r.Platforms)
                    Row(builder, "OPTV", N(r.GameId), N(p.PlatformId), T(p.Name), N(p.Type), D(p.SizeMb), D(p.CapacityMb),
                        N((int)p.Depth), N((int)p.Compression), N(p.TuningCredit));
            }
        }

        internal static bool ReadStateRow(string[] c)
        {
            if (c == null || c.Length == 0) return false;
            switch (c[0])
            {
                case "OPT":
                    if (c.Length < 8) return true;
                    State.CraftLevel = Clamp(I(c[1]), 0, MaxCraftLevel);
                    State.LastResearchTick = Clamp(I(c[2]), -1, 400000);
                    int target = I(c[3]), remaining = I(c[4]), total = I(c[5]);
                    long cost = L(c[6]);
                    State.Research = target == State.CraftLevel + 1 && target <= MaxCraftLevel
                        && remaining > 0 && remaining <= total && total <= 60 && cost >= 0
                        ? new OptimizationResearch { TargetLevel = target, WeeksRemaining = remaining, TotalWeeks = total,
                            Cost = cost, UsesAi = I(c[7]) == 1 } : null;
                    break;
                case "OPTP":
                    if (c.Length < 7) return true;
                    int gameId = I(c[1]), platformId = I(c[2]);
                    var depth = (OptimizationDepth)I(c[3]);
                    var compression = (OptimizationCompression)I(c[4]);
                    if (gameId < 0 || platformId < 0 || !ValidPlan(depth, compression)) return true;
                    Dictionary<int, OptimizationProjectPlan> project;
                    if (!State.Projects.TryGetValue(gameId, out project))
                    {
                        project = new Dictionary<int, OptimizationProjectPlan>();
                        State.Projects.Add(gameId, project);
                    }
                    project[platformId] = new OptimizationProjectPlan { Depth = depth, Compression = compression,
                        TuningCredit = Math.Max(0L, L(c[5])), CompressionCredit = Math.Max(0L, L(c[6])) };
                    break;
                case "OPTS":
                    if (c.Length >= 3 && I(c[1]) >= 0 && I(c[2]) >= 0 && I(c[1]) != I(c[2]))
                        State.PendingPorts[I(c[1])] = I(c[2]);
                    break;
                case "OPTR":
                    if (c.Length < 18) return true;
                    int id = I(c[1]), flags = Math.Max(0, I(c[16]));
                    if (id < 0) return true;
                    State.Releases[id] = new OptimizationReport {
                        GameId = id, GameName = U(c[2]), GameSize = Clamp(I(c[3]), 0, 5),
                        TechLevel = (float)Clamp(F(c[4]), 1d, 10d), FeatureCount = Math.Max(0, I(c[5])),
                        CraftLevel = Clamp(I(c[6]), 0, MaxCraftLevel), QualityModifier = (float)Clamp(F(c[7]), -.09d, .12d),
                        StaggerBonus = (float)Clamp(F(c[8]), 0d, .07d), StaggerWeeks = Math.Max(0, I(c[9])),
                        OriginalGameId = I(c[10]), SourceType = Clamp(I(c[11]), -1, 4), TargetType = Clamp(I(c[12]), -1, 4),
                        Year = Clamp(I(c[13]), 1976, 9999), Month = Clamp(I(c[14]), 1, 12), Week = Clamp(I(c[15]), 1, 5),
                        Severe = (flags & 1) != 0, Oversize = (flags & 2) != 0, MultiPlatformRisk = (flags & 4) != 0,
                        Good = (flags & 8) != 0, WorstRatio = Math.Max(0d, F(c[17]))
                    };
                    break;
                case "OPTV":
                    if (c.Length < 10) return true;
                    OptimizationReport release;
                    if (!State.Releases.TryGetValue(I(c[1]), out release)) return true;
                    var pDepth = (OptimizationDepth)I(c[7]);
                    var pCompression = (OptimizationCompression)I(c[8]);
                    if (I(c[2]) < 0 || !ValidPlan(pDepth, pCompression)) return true;
                    release.Platforms.Add(new OptimizationPlatformReport {
                        PlatformId = I(c[2]), Name = U(c[3]), Type = Clamp(I(c[4]), -1, 4), SizeMb = Math.Max(0d, F(c[5])),
                        CapacityMb = Math.Max(.001d, F(c[6])), Depth = pDepth, Compression = pCompression,
                        TuningCredit = Math.Max(0L, L(c[9]))
                    });
                    break;
                default:
                    return false;
            }
            return true;
        }

        private static void Row(StringBuilder builder, params string[] columns) { builder.AppendLine(string.Join("\t", columns)); }
        private static string N(long value) { return value.ToString(Invariant); }
        private static string D(double value) { return value.ToString("R", Invariant); }
        private static string T(string value) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? "")); }
        private static string U(string value)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(value)); }
            catch (FormatException) { return ""; }
        }
        private static int I(string value)
        {
            int result;
            return int.TryParse(value, NumberStyles.Integer, Invariant, out result) ? result : -1;
        }
        private static long L(string value)
        {
            long result;
            return long.TryParse(value, NumberStyles.Integer, Invariant, out result) ? result : -1;
        }
        private static double F(string value)
        {
            double result;
            return double.TryParse(value, NumberStyles.Float, Invariant, out result)
                && !double.IsNaN(result) && !double.IsInfinity(result) ? result : 0d;
        }
    }
}
