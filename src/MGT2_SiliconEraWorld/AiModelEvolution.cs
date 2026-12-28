using System;
using System.Collections.Generic;
using Mgt2Industry;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    public static partial class AiExpansion
    {
        private const int MaxModels = 24, LicenseCooldown = 8;
        private sealed class Progress
        {
            internal int Level, Changed = -1, Started = -1;
            internal bool Open;
            internal float Remaining;
        }
        private static readonly Dictionary<string, Progress> Models = new Dictionary<string, Progress>(StringComparer.OrdinalIgnoreCase);

        private static Progress Get(string model)
        {
            Progress p;
            return !string.IsNullOrEmpty(model) && Models.TryGetValue(model, out p) ? p : null;
        }

        private static bool Open(AiModel model)
        {
            var p = model == null ? null : Get(model.name);
            return p != null && p.Open;
        }

        private static float OpenBoost(AiState state)
        {
            if (state == null || state.models == null || state.operationsPaused) return 0f;
            int points = 0;
            foreach (var model in state.models)
                if (AiEcosystemEngine.Finished(model) && Open(model)) points += model.sizeTier + 3;
            return Math.Min(.10f, points * .01f);
        }

        internal static int ModelScore(AiModel model)
        {
            var p = Get(model.name);
            return p == null ? 0 : p.Level * 3 + (p.Open ? 4 : 0);
        }

        internal static float LicensePremium(AiModel model)
        {
            return model == null ? 0f : Open(model) ? -.08f : .06f;
        }

        internal static void AdjustEnterpriseQuote(AiModel __0, AiModelWeek __result)
        {
            var m = Main;
            var state = AiEcosystemEngine.PlayerIndustry(m);
            if (!OpinionEngine.CanWrite(m) || state == null || state.ai == null || state.ai.models == null ||
                __0 == null || __result == null || __result.enterprise == null || !state.ai.models.Contains(__0)) return;
            // Apply the realized premium before the protected ledger settles revenue.
            long revenue = __result.enterprise.revenue;
            if (revenue > 0) __result.enterprise.revenue =
                (long)Math.Min(long.MaxValue, Math.Round(revenue * (Open(__0) ? .92m : 1.06m)));
        }

        private static AiModel Find(mainScript m, string name)
        {
            var industry = AiEcosystemEngine.PlayerIndustry(m);
            if (industry == null || industry.ai == null || industry.ai.models == null || string.IsNullOrEmpty(name)) return null;
            foreach (var model in industry.ai.models)
                if (AiEcosystemEngine.Finished(model) && string.Equals(model.name, name, StringComparison.OrdinalIgnoreCase)) return model;
            return null;
        }

        private static Progress Ensure(string name)
        {
            var p = Get(name);
            if (p != null) return p;
            p = new Progress();
            Models.Add(name, p);
            return p;
        }

        private static int Duration(AiModel model) { return model.sizeTier + 2; }
        private static long RevisionCost(AiModel model, int level)
        {
            long baseCost = AiEcosystemEngine.ArchitectureTrainingCost(model.sizeTier, AiEcosystemEngine.ModelArchitecture(model.name));
            return baseCost <= 0 ? 0 : (long)Math.Ceiling(baseCost * (.12m + level * .03m));
        }

        public static string Revise(string name)
        {
            var m = Main;
            if (!OpinionEngine.CanWrite(m) || m.year < 2015) return T("当前仅可查看。");
            var model = Find(m, name);
            if (model == null) return T("请先完成模型训练。");
            var industry = AiEcosystemEngine.PlayerIndustry(m);
            if (industry.ai.operationsPaused) return T("训练暂停");
            var p = Get(name);
            int level = p == null ? 0 : p.Level;
            if (level >= 3 || (p != null && p.Remaining > 0)) return T("该模型已在微调中或已达到最高版本。");
            long cost = RevisionCost(model, level);
            decimal spent = (decimal)industry.ai.totalCost + (industry.gpu == null ? 0L : industry.gpu.totalCost) +
                (industry.seasons == null ? 0L : industry.seasons.totalCost);
            if (cost <= 0 || cost > m.money || spent + cost > long.MaxValue) return T("资金不足");
            m.Pay(cost, 11);
            industry.ai.totalCost += cost;
            p = Ensure(name);
            p.Started = Week(m);
            p.Remaining = Duration(model);
            revision++;
            return T("迭代微调已启动，模型继续提供服务。");
        }

        public static string License(string name, bool open)
        {
            var m = Main;
            if (!OpinionEngine.CanWrite(m) || m.year < 2015) return T("当前仅可查看。");
            var model = Find(m, name);
            if (model == null) return T("请先完成模型训练。");
            var p = Get(name);
            if (Open(model) == open) return "";
            int now = Week(m);
            if (p != null && p.Changed >= 0 && now - p.Changed < LicenseCooldown)
                return T("发布策略每八周可切换一次。");
            p = Ensure(name);
            p.Changed = now;
            p.Open = open;
            revision++;
            return T("模型发布策略已更新。");
        }

        public static string[] ModelStatus(string name)
        {
            var m = Main;
            var model = Find(m, name);
            if (model == null) return null;
            var p = Get(name);
            int level = p == null ? 0 : p.Level;
            int wait = p == null || p.Changed < 0 ? 0 : Math.Max(0, LicenseCooldown - (Week(m) - p.Changed));
            bool enabled = OpinionEngine.CanWrite(m) && m.year >= 2015;
            bool paused = AiEcosystemEngine.PlayerIndustry(m).ai.operationsPaused;
            string progress = p != null && p.Remaining > 0
                ? string.Format(T("微调剩余基础进度 {0:0.0} 周"), p.Remaining)
                : level == 3 ? T("模型已完成三次迭代。") : string.Format(T("迭代微调 · ${0:N0} · {1} 周"), RevisionCost(model, level), Duration(model));
            return new[] {
                string.Format(Inv, "v{0:0.0}", 1f + level * .5f), progress,
                enabled && !paused && level < 3 && (p == null || p.Remaining == 0f) ? "1" : "0",
                Open(model) ? "1" : "0", enabled && wait == 0 ? "1" : "0",
                wait == 0 ? "" : string.Format(T("策略冷却还剩 {0} 周"), wait)
            };
        }

        internal static bool Tuning(AiModel model, int week)
        {
            if (!AiEcosystemEngine.Finished(model)) return false;
            var p = Get(model.name);
            return p != null && p.Remaining > 0f && p.Started < week;
        }

        internal static void AdvanceTraining(mainScript m, AiState state, int week, float share, float boost)
        {
            if (!OpinionEngine.CanWrite(m) || state.operationsPaused || week <= trainingWeek) return;
            trainingWeek = week;
            foreach (var model in state.models)
            {
                if (!Tuning(model, week)) continue;
                var p = Get(model.name);
                p.Remaining = Math.Max(0f, p.Remaining - Math.Min(3.3f, (1f + share + boost) * AiEcosystemEngine.TrainingMultiplier(model.name)));
                if (p.Remaining > 0f) continue;
                p.Level++;
                p.Started = -1;
                float quality = float.IsNaN(model.quality) ? 0f : model.quality;
                if (quality < .98f) model.quality = Mathf.Min(.98f, quality + .03f + model.sizeTier * .01f);
                WorldAlertHud.ShowToast(T("迭代微调完成"),
                    model.name + " · " + string.Format(Inv, "v{0:0.0}", 1f + p.Level * .5f), 0, 0);
            }
            revision++;
        }

        internal static void MaintainModels(mainScript m, AiState state, int week)
        {
            var valid = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (state.models != null)
                foreach (var model in state.models)
                    if (AiEcosystemEngine.Finished(model)) valid.Add(model.name);
            foreach (string name in new List<string>(Models.Keys))
                if (!valid.Contains(name)) Models.Remove(name);
            if (week % 4 == 0 && OpenBoost(state) > 0f)
                StudioReputationEngine.AiConduct(m, 0, 0, 1, 1, T("开放模型权重获得开发者社区认可。"));
        }

        internal static void ForgetModel(string name)
        {
            Models.Remove(name);
            revision++;
        }
    }
}
