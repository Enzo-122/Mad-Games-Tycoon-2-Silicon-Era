using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mgt2SiliconEraOps
{
    public struct CrowdfundingRiskPreview
    {
        public long SafeGoal;
        public long TargetGoal;
        public float GoalRatio;
        public int SuccessChancePct;
        public int ImmediateBacklashRiskPct;
        public int RequiredReviewBar;
        public long CampaignSetupCost;
        public string RiskLabel;
    }

    // Custom Crowdfunding Campaigns & Public Backlash System ("Crowdfunding Rebound"):
    // Players choose their own fundraising goal. Staying near studio trust baseline is safe;
    // pushing aggressive/greedy goals yields more upfront funding BUT dramatically increases:
    //  1) Immediate over-promise backlash risk (fan loss, hype drop, IP penalty), and
    //  2) Post-launch delivery accountability (launching below the promised review bar triggers
    //     severe fan backlash & IP reputation damage). Delivering a hit earns a Legend trust bonus!
    internal static class CrowdfundingEngine
    {
        internal static List<gameScript> GetEligibleGames(mainScript mS)
        {
            var list = new List<gameScript>();
            if (mS == null || mS.games_ == null || mS.games_.arrayGamesScripts == null) return list;
            var arr = mS.games_.arrayGamesScripts;
            for (int i = 0; i < arr.Length; i++)
            {
                var g = arr[i];
                if (g == null || !g.inDevelopment || g.typ_contractGame) continue;
                if (g.developerID != mS.myID) continue;
                if (OpsState.Campaigns.ContainsKey(g.myID)) continue;
                list.Add(g);
            }
            return list;
        }

        internal static long ComputeSafeGoal(mainScript mS, gameScript g)
        {
            if (mS == null || g == null) return 100000L;
            int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
            int genreFans = 0;
            if (mS.genres_ != null && mS.genres_.genres_FANS != null
                && g.maingenre >= 0 && g.maingenre < mS.genres_.genres_FANS.Length)
            {
                genreFans = mS.genres_.genres_FANS[g.maingenre];
            }

            float ipPts = GetIpPoints(g);
            // Era inflation factor (1976 = 1x -> 2020 = ~6x)
            float eraMult = 1f + Mathf.Clamp((mS.year - 1976) / 10f, 0f, 5.5f);
            // Size factor (B- to AAA+)
            float sizeMult = 1f + Mathf.Clamp(g.gameSize, 0, 5) * 0.45f;
            // Hype factor
            float hypeMult = 0.75f + Mathf.Clamp(g.hype / 100f, 0f, 1.5f) * 0.65f;

            double fanBase = 45000.0 + (double)totalFans * 1.45 + (double)genreFans * 3.20;
            double ipBase = (double)ipPts * 2800.0;
            double raw = (fanBase + ipBase) * (double)eraMult * (double)sizeMult * (double)hypeMult;

            // Round to clean $10,000 steps and clamp to realistic bounds
            long safe = (long)(Math.Round(raw / 10000.0) * 10000.0);
            if (safe < 50000L) safe = 50000L;
            if (safe > 50000000L) safe = 50000000L;
            return safe;
        }

        internal static CrowdfundingRiskPreview EvaluateRisk(mainScript mS, gameScript g, long customTargetGoal)
        {
            long safe = ComputeSafeGoal(mS, g);
            long target = Math.Max(20000L, Math.Min(safe * 6L, customTargetGoal));
            float ratio = (float)((double)target / (double)Math.Max(1L, safe));

            // Success chance decreases smoothly as goal exceeds fair trust baseline
            int successPct;
            if (ratio <= 0.75f) successPct = 95;
            else if (ratio <= 1.05f) successPct = 86;
            else if (ratio <= 1.50f) successPct = Mathf.RoundToInt(86f - (ratio - 1.05f) * 55f);
            else if (ratio <= 2.50f) successPct = Mathf.RoundToInt(61f - (ratio - 1.50f) * 26f);
            else successPct = Mathf.Clamp(Mathf.RoundToInt(35f - (ratio - 2.50f) * 10f), 10, 35);

            // Immediate over-promise scrutiny backlash risk
            int backlashPct;
            if (ratio <= 1.15f) backlashPct = 0;
            else if (ratio <= 1.50f) backlashPct = Mathf.RoundToInt((ratio - 1.15f) * 55f); // 0..19%
            else if (ratio <= 2.50f) backlashPct = Mathf.RoundToInt(20f + (ratio - 1.50f) * 50f); // 20..70%
            else backlashPct = Mathf.Clamp(Mathf.RoundToInt(70f + (ratio - 2.50f) * 18f), 70, 96);

            // Launch review score required to avoid post-launch crowdfunding backlash
            int reqReview;
            if (ratio <= 0.75f) reqReview = 60;
            else if (ratio <= 1.10f) reqReview = 70;
            else if (ratio <= 1.60f) reqReview = Mathf.RoundToInt(70f + (ratio - 1.10f) * 18f); // 70..79
            else if (ratio <= 2.50f) reqReview = Mathf.RoundToInt(79f + (ratio - 1.60f) * 10f); // 79..88
            else reqReview = Mathf.Clamp(Mathf.RoundToInt(88f + (ratio - 2.50f) * 4f), 88, 94);

            string label;
            if (ratio <= 1.10f) label = "稳健可控";
            else if (ratio <= 1.60f) label = "中高风险";
            else if (ratio <= 2.40f) label = "高反噬风险";
            else label = "极高舆论反噬风险";

            long setupCost = Math.Max(10000L, (long)(target * 0.04));

            return new CrowdfundingRiskPreview
            {
                SafeGoal = safe,
                TargetGoal = target,
                GoalRatio = ratio,
                SuccessChancePct = successPct,
                ImmediateBacklashRiskPct = backlashPct,
                RequiredReviewBar = reqReview,
                CampaignSetupCost = setupCost,
                RiskLabel = label
            };
        }

        internal static bool StartCampaign(mainScript mS, gameScript g, long customTargetGoal, out string message)
        {
            message = "";
            if (mS == null || g == null || !g.inDevelopment)
            {
                message = "请选择一款正在开发中的自研游戏。";
                return false;
            }
            if (OpsState.Campaigns.ContainsKey(g.myID))
            {
                message = "该游戏已经发起过众筹，每款作品仅限一次。";
                return false;
            }

            var preview = EvaluateRisk(mS, g, customTargetGoal);
            if (mS.money < preview.CampaignSetupCost)
            {
                message = "启动宣传费用不足（需 " + mS.GetMoney(preview.CampaignSetupCost, true) + "）。";
                return false;
            }

            mS.Pay(preview.CampaignSetupCost, 11);

            var camp = new CrowdfundingCampaign
            {
                GameId = g.myID,
                GameName = g.GetNameSimple(),
                GenreId = g.maingenre,
                SafeGoal = preview.SafeGoal,
                TargetGoal = preview.TargetGoal,
                RaisedAmount = 0L,
                WeeksTotal = 4,
                WeeksLeft = 4,
                RequiredReview = preview.RequiredReviewBar,
                GoalRatio = preview.GoalRatio,
                Finished = false,
                Funded = false,
                OverpromiseBacklashTriggered = false,
                LaunchEvaluated = false,
                OutcomeSummary = "众筹进行中"
            };
            OpsState.Campaigns[g.myID] = camp;

            string log = string.Format("[{0}Y W{1}] 《{2}》开启自定义众筹：目标 {3}（安全基准 {4:0.0}x，发售达标线 {5}%）",
                mS.year, mS.week, camp.GameName, mS.GetMoney(camp.TargetGoal, true), camp.GoalRatio, camp.RequiredReview);
            OpsState.AddLog(log);

            SubsidiaryOpsEngine.PostLeftNews(mS, string.Format(
                "<b>众筹正式上线</b>\n《{0}》开启 4 周众筹，目标 {1}（达标评分要求 ≥{2}%，当前风险：{3}）。",
                camp.GameName, mS.GetMoney(camp.TargetGoal, true), camp.RequiredReview, preview.RiskLabel), 33);

            message = "众筹已启动！目标：" + mS.GetMoney(camp.TargetGoal, true);
            return true;
        }

        internal static void TickWeekly(mainScript mS)
        {
            if (mS == null || !SiliconEraOpsPlugin.CfgEnableCrowdfunding.Value) return;
            if (OpsState.Campaigns.Count == 0) return;

            var activeIds = new List<int>();
            foreach (var kv in OpsState.Campaigns)
            {
                if (!kv.Value.Finished) activeIds.Add(kv.Key);
            }
            if (activeIds.Count == 0) return;

            for (int i = 0; i < activeIds.Count; i++)
            {
                var camp = OpsState.Campaigns[activeIds[i]];
                var g = FindGameById(mS, camp.GameId);
                if (g == null)
                {
                    camp.Finished = true;
                    camp.OutcomeSummary = "项目已取消";
                    continue;
                }

                // Weekly pledge inflow based on safeGoal + hype + mild variance
                float hypeBoost = 0.85f + Mathf.Clamp(g.hype / 100f, 0f, 1.5f) * 0.35f;
                float ambitionPull = 1f + Mathf.Min(camp.GoalRatio - 1f, 1.8f) * 0.32f;
                if (ambitionPull < 0.65f) ambitionPull = 0.65f;
                float roll = UnityEngine.Random.Range(0.76f, 1.24f);

                double weeklyPledge = ((double)camp.SafeGoal / (double)camp.WeeksTotal) * hypeBoost * ambitionPull * roll;
                camp.RaisedAmount += Math.Max(5000L, (long)Math.Round(weeklyPledge));
                camp.WeeksLeft--;

                // If game already released early or 4 weeks elapsed, finalize!
                if (camp.WeeksLeft <= 0 || !g.inDevelopment)
                {
                    FinalizeCampaign(mS, g, camp);
                }
            }
        }

        private static void FinalizeCampaign(mainScript mS, gameScript g, CrowdfundingCampaign camp)
        {
            camp.Finished = true;
            camp.WeeksLeft = 0;

            var preview = EvaluateRisk(mS, g, camp.TargetGoal);
            bool reachedGoal = camp.RaisedAmount >= camp.TargetGoal;
            // Small chance a close campaign (90%-99%) gets a final-day surge if success chance was high
            if (!reachedGoal && camp.RaisedAmount >= (long)(camp.TargetGoal * 0.90) && UnityEngine.Random.Range(0, 100) < preview.SuccessChancePct)
            {
                camp.RaisedAmount = (long)(camp.TargetGoal * UnityEngine.Random.Range(1.01f, 1.08f));
                reachedGoal = true;
            }

            if (reachedGoal)
            {
                camp.Funded = true;
                // Cap windfall at 1.45x target goal so it stays balanced
                long maxCap = (long)(camp.TargetGoal * 1.45);
                if (camp.RaisedAmount > maxCap) camp.RaisedAmount = maxCap;

                long netFunds = (long)Math.Round(camp.RaisedAmount * 0.92); // 8% platform + backer fulfillment fee
                mS.Earn(netFunds, 11);

                float hypeGain = Mathf.Clamp(6f + camp.GoalRatio * 4f, 6f, 16f);
                g.AddHype(hypeGain);

                camp.OutcomeSummary = "众筹成功 +" + mS.GetMoney(netFunds, true) + "（发售需 ≥" + camp.RequiredReview + "%）";

                string log = string.Format("[{0}Y W{1}] 《{2}》众筹成功！净入账 {3}（目标 {4}，发售达标线 {5}%）",
                    mS.year, mS.week, camp.GameName, mS.GetMoney(netFunds, true), mS.GetMoney(camp.TargetGoal, true), camp.RequiredReview);
                OpsState.AddLog(log);

                SubsidiaryOpsEngine.PostLeftNews(mS, string.Format(
                    "<b>众筹成功！</b>\n《{0}》筹得 {1}（净入账 {2}），热度 +{3:0}。注意：发售评分须达 {4}% 以上，否则将触发舆论反噬！",
                    camp.GameName, mS.GetMoney(camp.RaisedAmount, true), mS.GetMoney(netFunds, true), hypeGain, camp.RequiredReview), 33);

                // Immediate Over-Promise Backlash Roll when goal ratio exceeds safe threshold!
                if (preview.ImmediateBacklashRiskPct > 0 && UnityEngine.Random.Range(0, 100) < preview.ImmediateBacklashRiskPct)
                {
                    TriggerOverpromiseBacklash(mS, g, camp);
                }
            }
            else
            {
                camp.Funded = false;
                g.AddHype(-8f);
                camp.OutcomeSummary = "众筹未达标（已全额退还支持者）";

                int fanHit = 0;
                if (camp.GoalRatio > 1.6f)
                {
                    int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
                    fanHit = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.03f * (camp.GoalRatio - 1.4f)), 500, 35000);
                    SubsidiaryOpsEngine.SafeAddFans(mS, -fanHit, camp.GenreId);
                }

                string log = string.Format("[{0}Y W{1}] 《{2}》众筹失败（仅筹得 {3}/{4}），热度 -8{5}",
                    mS.year, mS.week, camp.GameName, mS.GetMoney(camp.RaisedAmount, true), mS.GetMoney(camp.TargetGoal, true),
                    fanHit > 0 ? "，信任受损掉粉 -" + fanHit.ToString("N0") : "");
                OpsState.AddLog(log);

                SubsidiaryOpsEngine.PostLeftNews(mS, string.Format(
                    "<b>众筹未达标</b>\n《{0}》仅筹得 {1}（目标 {2}），资金已退回支持者，游戏热度下降。",
                    camp.GameName, mS.GetMoney(camp.RaisedAmount, true), mS.GetMoney(camp.TargetGoal, true)), 34);
            }
        }

        private static void TriggerOverpromiseBacklash(mainScript mS, gameScript g, CrowdfundingCampaign camp)
        {
            camp.OverpromiseBacklashTriggered = true;
            float excess = Mathf.Clamp(camp.GoalRatio - 1.15f, 0.1f, 3.0f);

            int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
            int fanLoss = Mathf.Clamp(Mathf.RoundToInt(totalFans * (0.035f + excess * 0.03f)), 800, 120000);
            SubsidiaryOpsEngine.SafeAddFans(mS, -fanLoss, camp.GenreId);

            float hypeDrop = Mathf.Clamp(10f + excess * 6f, 10f, 26f);
            g.AddHype(-hypeDrop);

            float ipDamage = Mathf.Clamp(15f + excess * 14f, 15f, 55f);
            ApplyIpDelta(g, -ipDamage);

            camp.OutcomeSummary += " | 过度画饼反噬！";

            string log = string.Format("[{0}Y W{1}] 众筹反噬：《{2}》目标过高引发玩家声讨（掉粉 -{3:N0}，IP -{4:0}，热度 -{5:0}）",
                mS.year, mS.week, camp.GameName, fanLoss, ipDamage, hypeDrop);
            OpsState.AddLog(log);

            SubsidiaryOpsEngine.PostLeftNews(mS, string.Format(
                "<b>众筹舆论反噬！</b>\n《{0}》筹款目标严重超出预期引发社区质疑：粉丝 -{1:N0}，IP 声望 -{2:0}，热度 -{3:0}！",
                camp.GameName, fanLoss, ipDamage, hypeDrop), 34);
        }

        // Called on gameScript.SetOnMarket() Postfix to judge whether the crowdfunded game delivered!
        internal static void EvaluateOnLaunch(gameScript g)
        {
            if (g == null || g.mS_ == null || !SiliconEraOpsPlugin.CfgEnableCrowdfunding.Value) return;
            CrowdfundingCampaign camp;
            if (!OpsState.Campaigns.TryGetValue(g.myID, out camp)) return;
            if (camp.LaunchEvaluated) return;

            // If still running when released, finalize first
            if (!camp.Finished)
                FinalizeCampaign(g.mS_, g, camp);

            camp.LaunchEvaluated = true;
            if (!camp.Funded) return;

            var mS = g.mS_;
            int score = g.reviewTotal;
            int bar = camp.RequiredReview;
            int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;

            if (score < bar)
            {
                // PUBLIC BACKLASH: Failed to live up to crowdfunding promises!
                int deficit = bar - score;
                float severity = Mathf.Clamp((deficit / 25f) * Mathf.Max(0.8f, camp.GoalRatio), 0.25f, 2.5f);

                int fanLoss = Mathf.Clamp(Mathf.RoundToInt(totalFans * (0.04f + severity * 0.08f)), 1500, 350000);
                SubsidiaryOpsEngine.SafeAddFans(mS, -fanLoss, camp.GenreId);

                float ipDamage = Mathf.Clamp(25f + deficit * 3.5f * Mathf.Max(1f, camp.GoalRatio * 0.7f), 25f, 150f);
                ApplyIpDelta(g, -ipDamage);

                float hypeCrash = Mathf.Clamp(12f + deficit * 1.1f, 12f, 40f);
                g.AddHype(-hypeCrash);

                camp.OutcomeSummary = string.Format("发售翻车反噬（评 {0}% < {1}%）：掉粉 -{2:N0}，IP -{3:0}",
                    score, bar, fanLoss, ipDamage);

                string log = string.Format("[{0}Y W{1}] 众筹发售反噬：《{2}》评分 {3}% 未达承诺 {4}%！（掉粉 -{5:N0}，IP -{6:0}）",
                    mS.year, mS.week, camp.GameName, score, bar, fanLoss, ipDamage);
                OpsState.AddLog(log);

                SubsidiaryOpsEngine.PostLeftNews(mS, string.Format(
                    "<b>众筹口碑崩盘！</b>\n《{0}》发售评分 {1}% 低于众筹承诺线（{2}%），支持者集体差评：掉粉 -{3:N0}，IP 声望 -{4:0}！",
                    camp.GameName, score, bar, fanLoss, ipDamage), 34);
            }
            else if (score >= bar + 6)
            {
                // CROWDFUNDING LEGEND: Delivered an unforgettable hit!
                int fanBonus = Mathf.Clamp(Mathf.RoundToInt(totalFans * (0.025f + Mathf.Min(camp.GoalRatio, 2.5f) * 0.02f)), 1200, 180000);
                SubsidiaryOpsEngine.SafeAddFans(mS, fanBonus, camp.GenreId);

                float ipGain = Mathf.Clamp(25f + (score - bar) * 2.5f, 25f, 80f);
                ApplyIpDelta(g, ipGain);
                g.AddHype(10f);

                camp.OutcomeSummary = string.Format("众筹口碑封神（评 {0}% ≥ {1}%）：粉丝 +{2:N0}，IP +{3:0}",
                    score, bar, fanBonus, ipGain);

                string log = string.Format("[{0}Y W{1}] 众筹封神：《{2}》评分 {3}% 超额兑现承诺！（粉丝 +{4:N0}，IP +{5:0}）",
                    mS.year, mS.week, camp.GameName, score, fanBonus, ipGain);
                OpsState.AddLog(log);

                SubsidiaryOpsEngine.PostLeftNews(mS, string.Format(
                    "<b>众筹传奇口碑！</b>\n《{0}》以 {1}% 高分超额兑现众筹承诺，赢得玩家盛赞：粉丝 +{2:N0}，IP 声望 +{3:0}！",
                    camp.GameName, score, fanBonus, ipGain), 33);
            }
            else
            {
                camp.OutcomeSummary = string.Format("平稳兑现承诺（评 {0}% / 线 {1}%）", score, bar);
                OpsState.AddLog(string.Format("[{0}Y W{1}] 《{2}》平稳兑现众筹承诺（评分 {3}% ≥ {4}%）",
                    mS.year, mS.week, camp.GameName, score, bar));
            }
        }

        private static gameScript GetIpRoot(gameScript g)
        {
            if (g == null) return null;
            return g.script_mainIP != null ? g.script_mainIP : g;
        }

        private static float GetIpPoints(gameScript g)
        {
            var root = GetIpRoot(g);
            return root != null ? root.ipPunkte : 0f;
        }

        private static void ApplyIpDelta(gameScript g, float delta)
        {
            var root = GetIpRoot(g);
            if (root == null) return;
            root.ipPunkte = Mathf.Clamp(root.ipPunkte + delta, 0f, 1000f);
        }

        private static gameScript FindGameById(mainScript mS, int gameId)
        {
            if (mS == null || mS.games_ == null || mS.games_.arrayGamesScripts == null) return null;
            var arr = mS.games_.arrayGamesScripts;
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i] != null && arr[i].myID == gameId) return arr[i];
            }
            return null;
        }
    }
}
