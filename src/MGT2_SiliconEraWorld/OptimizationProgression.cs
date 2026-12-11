using System;
using System.Collections.Generic;
using System.Reflection;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OptimizationEngine
    {
        private const int ResearchAccount = 2; // Native engine-feature research.
        private const int DevelopmentAccount = 10; // Native Menu_DevGame development.
        private static readonly long[] ResearchCosts = { 0L, 25000L, 120000L, 480000L, 1600000L, 5200000L };
        private static readonly int[] ResearchWeeks = { 0, 5, 9, 14, 20, 28 };
        private static readonly double[] CraftCost = { 1d, .95d, .88d, .80d, .72d, .65d };
        private static readonly double[] TierCosts = { 1d, 2d, 4d, 9d, 20d, 38d };
        private static readonly double[] TypeCost = { 1.35d, 1d, 1.25d, 1.45d, 1.15d, 1.15d };

        internal static OptimizationResearch QuoteResearch(mainScript main, bool useAi)
        {
            if (main == null || State.CraftLevel >= MaxCraftLevel) return null;
            int target = State.CraftLevel + 1;
            int scale = 0;
            if (main.games_ != null && main.games_.arrayGamesScripts != null)
                foreach (gameScript game in main.games_.arrayGamesScripts)
                    if (IsPlayerProject(main, game) && (game.inDevelopment || game.isOnMarket))
                        scale = Math.Max(scale, Clamp(game.gameSize, 0, 5));
            double era = 1d + Clamp((main.year - 1976d) / 75d, 0d, .85d);
            double factor = useAi ? IndustryAi.ReadMultiplier(main) : 1d;
            int weeks = (int)Math.Ceiling((ResearchWeeks[target] + scale / 2) * factor);
            return new OptimizationResearch {
                TargetLevel = target, WeeksRemaining = weeks, TotalWeeks = weeks,
                Cost = RoundMoney(ResearchCosts[target] * era * (1d + .055d * scale) * factor), UsesAi = factor < 1d
            };
        }

        internal static bool HasAiCompute(mainScript main) { return IndustryAi.ReadMultiplier(main) < 1d; }

        internal static OptimizationActionResult TryStartResearch(mainScript main, bool useAi)
        {
            if (!CanWrite(main)) return OptimizationActionResult.ReadOnly;
            if (State.Research != null) return OptimizationActionResult.AlreadyResearching;
            OptimizationResearch quote = QuoteResearch(main, useAi);
            if (quote == null) return OptimizationActionResult.MaxLevel;
            if (useAi && !quote.UsesAi) return OptimizationActionResult.AiUnavailable;
            if (main.money < quote.Cost) return OptimizationActionResult.InsufficientFunds;
            main.Pay(quote.Cost, ResearchAccount);
            State.LastResearchTick = AbsoluteWeek(main.year, main.month, main.week);
            State.Research = quote;
            return OptimizationActionResult.Success;
        }

        internal static bool TickWeek(mainScript main)
        {
            if (!CanWrite(main) || State.Research == null) return false;
            int tick = AbsoluteWeek(main.year, main.month, main.week);
            if (tick <= State.LastResearchTick) return false;
            State.LastResearchTick = tick;
            if (--State.Research.WeeksRemaining > 0) return false;
            State.CraftLevel = State.Research.TargetLevel;
            State.Research = null;
            return true;
        }

        private static OptimizationProjectPlan GetProjectPlan(int gameId, int platformId)
        {
            Dictionary<int, OptimizationProjectPlan> project;
            OptimizationProjectPlan plan;
            return State.Projects.TryGetValue(gameId, out project) && project.TryGetValue(platformId, out plan) ? plan : null;
        }

        private static bool ValidPlan(OptimizationDepth depth, OptimizationCompression compression)
        {
            return (int)depth >= 0 && (int)depth < DepthSize.Length
                && (int)compression >= 0 && (int)compression < CompressionSize.Length;
        }

        private static platformScript FindTarget(mainScript main, gameScript game, int id)
        {
            foreach (platformScript p in GetPlatforms(main, game)) if (p.myID == id) return p;
            return null;
        }

        private static void QuoteProjectPlan(mainScript main, gameScript game, platformScript platform,
            OptimizationDepth depth, OptimizationCompression compression, out long tuning, out long encoding)
        {
            int type = GetPlatformType(platform);
            double era = 1d + Clamp((main.year - 1976d) / 65d, 0d, 1d);
            double baseline = 800d * era * TierCosts[Clamp(game.gameSize, 0, 5)]
                * TypeCost[type < 0 ? 5 : type] * CraftCost[GetCraftLevel(main, game)];
            tuning = depth == OptimizationDepth.None ? 0L : RoundMoney(baseline * (depth == OptimizationDepth.Deep ? 3.6d : 1d));
            encoding = compression == OptimizationCompression.None ? 0L
                : RoundMoney(baseline * (compression == OptimizationCompression.AggressiveAi ? 1.45d : .40d));
        }

        internal static long GetProjectPlanCost(mainScript main, gameScript game, int platformId,
            OptimizationDepth depth, OptimizationCompression compression)
        {
            if (!IsPlayerProject(main, game) || !ValidPlan(depth, compression)) return 0L;
            platformScript platform = FindTarget(main, game, platformId);
            if (platform == null) return 0L;
            long tuning, encoding;
            QuoteProjectPlan(main, game, platform, depth, compression, out tuning, out encoding);
            return AdditionalCost(GetProjectPlan(game.myID, platformId), depth, compression, tuning, encoding);
        }

        private static long AdditionalCost(OptimizationProjectPlan plan, OptimizationDepth depth,
            OptimizationCompression compression, long tuning, long encoding)
        {
            if (plan == null) return tuning + encoding;
            return (depth == plan.Depth ? 0L : Math.Max(0L, tuning - plan.TuningCredit))
                + (compression == plan.Compression ? 0L : Math.Max(0L, encoding - plan.CompressionCredit));
        }

        internal static OptimizationActionResult TrySetProjectPlan(mainScript main, gameScript game, int platformId,
            OptimizationDepth depth, OptimizationCompression compression)
        {
            if (!CanWrite(main)) return OptimizationActionResult.ReadOnly;
            if (!IsActiveProject(main, game) || State.Releases.ContainsKey(game.myID))
                return OptimizationActionResult.InvalidProject;
            if (!ValidPlan(depth, compression)) return OptimizationActionResult.InvalidPlan;
            platformScript platform = FindTarget(main, game, platformId);
            if (platform == null) return OptimizationActionResult.InvalidPlatform;
            OptimizationProjectPlan plan = GetProjectPlan(game.myID, platformId);
            if (compression == OptimizationCompression.AggressiveAi
                && (plan == null || plan.Compression != compression) && !HasAiCompute(main))
                return OptimizationActionResult.AiUnavailable;
            long tuning, encoding;
            QuoteProjectPlan(main, game, platform, depth, compression, out tuning, out encoding);
            long cost = AdditionalCost(plan, depth, compression, tuning, encoding);
            if (cost > 0L && main.money < cost) return OptimizationActionResult.InsufficientFunds;
            if (cost > 0L) main.Pay(cost, DevelopmentAccount);
            if (plan == null)
            {
                if (depth == OptimizationDepth.None && compression == OptimizationCompression.None)
                    return OptimizationActionResult.Success;
                Dictionary<int, OptimizationProjectPlan> project;
                if (!State.Projects.TryGetValue(game.myID, out project))
                {
                    project = new Dictionary<int, OptimizationProjectPlan>();
                    State.Projects.Add(game.myID, project);
                }
                plan = new OptimizationProjectPlan();
                project[platformId] = plan;
            }
            if (depth != plan.Depth) plan.TuningCredit = Math.Max(plan.TuningCredit, tuning);
            if (compression != plan.Compression) plan.CompressionCredit = Math.Max(plan.CompressionCredit, encoding);
            plan.Depth = depth;
            plan.Compression = compression;
            return OptimizationActionResult.Success;
        }

        private static long RoundMoney(double value)
        {
            return (long)Math.Max(100d, Math.Round(value / 100d, MidpointRounding.AwayFromZero) * 100d);
        }

        private static class IndustryAi
        {
            private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            private static FieldInfo instance, main, world, ai, ownedCompute, fleetOnline, operationsPaused, models;
            private static FieldInfo retired, modelWeeks, modelQuality;
            private static PropertyInfo enabled;
            private static DateTime nextLookup;

            internal static void ResetLookup() { nextLookup = DateTime.MinValue; }

            private static bool Bind()
            {
                if (instance != null) return true;
                if (DateTime.UtcNow < nextLookup) return false;
                nextLookup = DateTime.UtcNow.AddSeconds(5d);
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type type = assembly.GetType("Mgt2Industry.IndustryPlugin", false);
                    if (type == null) continue;
                    FieldInfo candidate = type.GetField("Instance", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    main = type.GetField("Main", Members);
                    enabled = type.GetProperty("OperationsEnabled", Members);
                    world = type.GetField("State", Members);
                    if (candidate == null || main == null || world == null || enabled == null) continue;
                    ai = world.FieldType.GetField("ai", Members);
                    fleetOnline = world.FieldType.GetField("fleetOnline", Members);
                    if (ai == null) continue;
                    ownedCompute = ai.FieldType.GetField("ownedCompute", Members);
                    operationsPaused = ai.FieldType.GetField("operationsPaused", Members);
                    models = ai.FieldType.GetField("models", Members);
                    if (ownedCompute == null) continue;
                    if (models != null && models.FieldType.IsGenericType)
                    {
                        Type[] types = models.FieldType.GetGenericArguments();
                        if (types.Length == 1)
                        {
                            retired = types[0].GetField("retired", Members);
                            modelWeeks = types[0].GetField("researchWeeksLeft", Members);
                            modelQuality = types[0].GetField("quality", Members);
                        }
                    }
                    instance = candidate;
                    return true;
                }
                return false;
            }

            internal static double ReadMultiplier(mainScript gameMain)
            {
                if (!CanWrite(gameMain)) return 1d;
                try
                {
                    if (!Bind()) return 1d;
                    object plugin = instance.GetValue(null);
                    if ((plugin as UnityEngine.Object) == null || !ReferenceEquals(main.GetValue(plugin), gameMain)
                        || !(bool)enabled.GetValue(plugin, null)) return 1d;
                    object state = world.GetValue(plugin);
                    if (state == null || (fleetOnline != null && !(bool)fleetOnline.GetValue(state))) return 1d;
                    object aiState = ai.GetValue(state);
                    if (aiState == null || (operationsPaused != null && (bool)operationsPaused.GetValue(aiState))) return 1d;
                    double compute = Convert.ToDouble(ownedCompute.GetValue(aiState), Invariant);
                    if (double.IsNaN(compute) || double.IsInfinity(compute) || compute <= 0d) return 1d;
                    bool trainedModel = false;
                    if (models != null && retired != null && modelWeeks != null && modelQuality != null)
                    {
                        var list = models.GetValue(aiState) as System.Collections.IEnumerable;
                        if (list != null)
                            foreach (object model in list)
                                if (model != null && !(bool)retired.GetValue(model) && (int)modelWeeks.GetValue(model) <= 0
                                    && Convert.ToDouble(modelQuality.GetValue(model), Invariant) > 0d)
                                {
                                    trainedModel = true;
                                    break;
                                }
                    }
                    // Capacity is borrowed in the cost model. Leave the optional plugin's ledger untouched.
                    return .65d - .10d * Clamp(compute / 36d, 0d, 1d) - (trainedModel ? .05d : 0d);
                }
                catch (Exception) { return 1d; }
            }
        }
    }
}
