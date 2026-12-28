using System;
using System.Collections.Generic;
using HarmonyLib;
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

    internal struct CrowdfundingIpProfile
    {
        internal long FranchiseRevenue;
        internal long FranchiseSales;
        internal int PastTitleCount;
        internal float AvgPastReview;
        internal int BestPastReview;
        internal float IpPoints;
        internal float IpClout;
        internal string IpTierLabel;
        internal bool IsExistingIp;
        internal float MaxGoalMultiplier;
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

        // The largest goal is six times the safe goal and a campaign can overfund.
        private const long MaxSafeGoal = long.MaxValue / 10L;

        internal static CrowdfundingIpProfile GetIpProfile(mainScript mS, gameScript g)
        {
            var root = GetIpRoot(mS, g);
            var profile = new CrowdfundingIpProfile();
            if (root != null)
            {
                profile.IpPoints = Mathf.Clamp(root.ipPunkte, 0f, 1000f);
                var games = mS != null && mS.games_ != null ? mS.games_.arrayGamesScripts : null;
                long reviewTotal = 0L;
                if (games != null)
                {
                    for (int i = 0; i < games.Length; i++)
                    {
                        var title = games[i];
                        if (title == null || title.inDevelopment
                            || (!title.isOnMarket && title.weeksOnMarket <= 0
                                && title.sellsTotal <= 0 && title.umsatzTotal <= 0))
                            continue;
                        if (title.myID != root.myID && title.mainIP != root.myID)
                            continue;
                        profile.PastTitleCount++;
                        int review = Mathf.Clamp(title.reviewTotal, 0, 100);
                        reviewTotal += review;
                        profile.BestPastReview = Math.Max(profile.BestPastReview, review);
                        // Vanilla umsatzTotal already includes subscriptions and in-app purchases.
                        profile.FranchiseRevenue = AddPositive(profile.FranchiseRevenue, title.umsatzTotal);
                        profile.FranchiseRevenue = AddPositive(profile.FranchiseRevenue, title.merchGesamtGewinn);
                        profile.FranchiseSales = AddPositive(profile.FranchiseSales, title.sellsTotal);
                    }
                }

                if (profile.PastTitleCount > 0)
                    profile.AvgPastReview = (float)((double)reviewTotal / profile.PastTitleCount);
                profile.IsExistingIp = profile.PastTitleCount > 0 || profile.IpPoints >= 20f;
                if (profile.IsExistingIp)
                {
                    float revenue = Mathf.Clamp01((float)(Math.Log10(1.0 + profile.FranchiseRevenue / 1000000.0) / Math.Log10(2001.0)));
                    float sales = Mathf.Clamp01((float)(Math.Log10(1.0 + profile.FranchiseSales / 10000.0) / Math.Log10(2001.0)));
                    float quality = Mathf.InverseLerp(45f, 95f, profile.AvgPastReview);
                    float peak = Mathf.InverseLerp(50f, 95f, profile.BestPastReview);
                    profile.IpClout = Mathf.Clamp01(0.43f * profile.IpPoints / 1000f + 0.28f * revenue
                        + 0.11f * quality + 0.075f * peak + 0.065f * sales
                        + 0.04f * Mathf.Clamp01(profile.PastTitleCount / 4f));
                }
            }

            float clout = profile.IpClout;
            if (clout < 0.12f) { profile.IpTierLabel = "全新原创 IP"; profile.MaxGoalMultiplier = 3f; }
            else if (clout < 0.35f) { profile.IpTierLabel = "成长型 IP"; profile.MaxGoalMultiplier = 3.5f; }
            else if (clout < 0.62f) { profile.IpTierLabel = "热门招牌 IP"; profile.MaxGoalMultiplier = 4f; }
            else if (clout < 0.85f) { profile.IpTierLabel = "顶级旗舰 IP"; profile.MaxGoalMultiplier = 5f; }
            else { profile.IpTierLabel = "殿堂级传奇 IP"; profile.MaxGoalMultiplier = 6f; }
            return profile;
        }

        private static long AddPositive(long total, long value)
        {
            return total + Math.Min(long.MaxValue - total, Math.Max(0L, value));
        }

        internal static long ComputeSafeGoal(mainScript mS, gameScript g)
        {
            return ComputeSafeGoalWithProfile(mS, g, GetIpProfile(mS, g));
        }

        internal static long ComputeSafeGoalWithProfile(mainScript mS, gameScript g, CrowdfundingIpProfile profile)
        {
            if (mS == null || g == null) return 100000L;
            int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
            int genreFans = 0;
            if (mS.genres_ != null && mS.genres_.genres_FANS != null
                && g.maingenre >= 0 && g.maingenre < mS.genres_.genres_FANS.Length)
            {
                genreFans = mS.genres_.genres_FANS[g.maingenre];
            }

            double era = 1f + Mathf.Clamp((mS.year - 1976) / 10f, 0f, 5.5f);
            double size = 1f + Mathf.Clamp(g.gameSize, 0, 5) * 0.45f;
            double hype = 0.75f + NormalizedHype(g) * 0.0065f;
            double studio = (45000.0 + Math.Max(0, totalFans) * 1.45 + Math.Max(0, genreFans) * 3.20) * era * size * hype;

            double raw;
            if (!profile.IsExistingIp)
            {
                // Studio fans are less willing to commit to an unproven series.
                raw = studio * 0.60 / Math.Sqrt(1.0 + studio / 15000000.0);
            }
            else
            {
                double prestige = Math.Pow(profile.IpPoints / 1000.0, 1.65) * 18000000.0;
                double revenue = profile.FranchiseRevenue * (0.03 + 0.03 * profile.IpClout);
                raw = studio + (prestige + revenue) * (0.85 + NormalizedHype(g) * 0.003);
            }

            return (long)Math.Max(50000.0, Math.Min(MaxSafeGoal, Math.Round(raw / 10000.0) * 10000.0));
        }

        internal static CrowdfundingRiskPreview EvaluateRisk(mainScript mS, gameScript g, long customTargetGoal)
        {
            var profile = GetIpProfile(mS, g);
            return PreviewRisk(g, ComputeSafeGoalWithProfile(mS, g, profile), customTargetGoal, profile.IpClout);
        }

        internal static CrowdfundingRiskPreview PreviewRisk(gameScript g, long safe, long customTargetGoal, float clout)
        {
            long target = Math.Max(20000L, Math.Min(safe * 6L, customTargetGoal));
            float ratio = (float)((double)target / safe);
            float newIpChance;
            float legendChance;
            if (ratio <= 1f)
            {
                newIpChance = Mathf.Lerp(97f, 83f, Mathf.InverseLerp(0.4f, 1f, ratio));
                legendChance = Mathf.Lerp(99f, 96f, Mathf.InverseLerp(0.4f, 1f, ratio));
            }
            else if (ratio <= 2.5f)
            {
                newIpChance = Mathf.Lerp(83f, 20f, Mathf.InverseLerp(1f, 2.5f, ratio));
                legendChance = Mathf.Lerp(96f, 70f, Mathf.InverseLerp(1f, 2.5f, ratio));
            }
            else
            {
                newIpChance = Mathf.Max(2f, 20f - (ratio - 2.5f) * 11f);
                legendChance = Mathf.Max(12f, 70f - (ratio - 2.5f) * 18f);
            }

            float hypeBonus = (NormalizedHype(g) - 50f) * 0.10f;
            int successPct = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(newIpChance, legendChance, clout) + hypeBonus), 2, 99);
            // The campaign stores this once at launch. Existing pledges and saved odds stay intact.
            if (g && PlatformBridge.FundingConversion(g.mS_) < 1d) successPct = Math.Max(1, successPct / 2);
            float review = 64f + Mathf.Max(0f, ratio - 0.7f) * 7f + clout * (3f + Mathf.Max(0f, ratio - 0.8f) * 2f);
            int reqReview = Mathf.Clamp(Mathf.RoundToInt(review), 64, 94);

            string label;
            if (ratio <= 1.10f) label = "稳健可控";
            else if (ratio <= 1.60f) label = "中高风险";
            else if (ratio <= 2.40f) label = "高反噬风险";
            else label = "极高舆论反噬风险";

            return new CrowdfundingRiskPreview
            {
                SafeGoal = safe,
                TargetGoal = target,
                GoalRatio = ratio,
                SuccessChancePct = successPct,
                ImmediateBacklashRiskPct = BacklashChance(ratio, clout),
                RequiredReviewBar = reqReview,
                CampaignSetupCost = Math.Max(10000L, target / 25L),
                RiskLabel = label
            };
        }

        private static float NormalizedHype(gameScript g)
        {
            return g == null ? 0f : Mathf.Clamp(g.hype, 0f, 100f);
        }

        private static int BacklashChance(float ratio, float clout)
        {
            float trustedRatio = 1.08f + clout * 0.62f;
            float backlash = Mathf.Max(0f, ratio - trustedRatio) * 38f + Mathf.Max(0f, ratio - 2.5f) * 10f;
            return Mathf.Clamp(Mathf.RoundToInt(backlash), 0, 96);
        }

        internal static bool StartCampaign(mainScript mS, gameScript g, long customTargetGoal, out string message)
        {
            message = "";
            if (!SiliconEraOpsPlugin.CanMutate(mS) || !SiliconEraOpsPlugin.CfgEnableCrowdfunding.Value)
            {
                message = NativeOpsHubWindow.T("当前无法启动众筹。");
                return false;
            }
            if (g == null || !g.inDevelopment || g.typ_contractGame || g.developerID != mS.myID)
            {
                message = "请选择一款正在开发中的自研游戏。";
                return false;
            }
            if (OpsState.Campaigns.ContainsKey(g.myID))
            {
                message = "该游戏已经发起过众筹，每款作品仅限一次。";
                return false;
            }

            var profile = GetIpProfile(mS, g);
            long safe = ComputeSafeGoalWithProfile(mS, g, profile);
            long maxGoal = (long)(safe * (double)profile.MaxGoalMultiplier);
            // A stale selection must never commit a different goal at the player's expense.
            if (customTargetGoal > maxGoal)
            {
                message = NativeOpsHubWindow.T("当前无法启动众筹。");
                return false;
            }
            var preview = PreviewRisk(g, safe, customTargetGoal, profile.IpClout);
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
                IpClout = profile.IpClout,
                IpTierLabel = profile.IpTierLabel,
                IsExistingIp = profile.IsExistingIp,
                InitialSuccessChancePct = preview.SuccessChancePct,
                InitialHype = NormalizedHype(g),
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
            if (!SiliconEraOpsPlugin.CanMutate(mS) || !SiliconEraOpsPlugin.CfgEnableCrowdfunding.Value) return;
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

                if (g.inDevelopment && camp.WeeksLeft > 0)
                    AdvanceFundingWeek(mS, g, camp);
                if (camp.WeeksLeft <= 0 || !g.inDevelopment)
                    FinalizeCampaign(mS, g, camp);
            }
        }

        internal static void AdvanceFundingWeek(mainScript mS, gameScript g, CrowdfundingCampaign camp)
        {
            if (camp.Finished || camp.WeeksLeft <= 0 || camp.TargetGoal <= 0L) return;
            if (camp.InitialSuccessChancePct <= 0)
            {
                // Existing four-week campaigns retain their original goal, review bar and pledges.
                var profile = GetIpProfile(mS, g);
                camp.IpClout = profile.IpClout;
                camp.IpTierLabel = profile.IpTierLabel;
                camp.IsExistingIp = profile.IsExistingIp;
                camp.InitialHype = NormalizedHype(g);
                camp.InitialSuccessChancePct = PreviewRisk(g, Math.Max(1L, camp.SafeGoal), camp.TargetGoal, camp.IpClout).SuccessChancePct;
            }

            // A campaign draws one hidden percentile, saved with its pledges. With unchanged hype
            // the four-week success frequency matches the preview exactly.
            if (camp.FundingRoll < 0f)
                camp.FundingRoll = UnityEngine.Random.value;

            camp.CumulativeHypeChange += NormalizedHype(g) - camp.InitialHype;
            camp.WeeksLeft--;
            int weeksTotal = Math.Max(1, camp.WeeksTotal);
            double chance = Mathf.Clamp((camp.InitialSuccessChancePct + camp.CumulativeHypeChange * 0.20f / weeksTotal) / 100f, 0.01f, 0.99f);

            bool reachesGoal = camp.FundingRoll < chance;
            double pledgeRatio = reachesGoal
                ? 1.0 + (0.10 + 0.38 * camp.IpClout) * (chance - camp.FundingRoll) / chance
                : 1.0 - 0.60 * (camp.FundingRoll - chance) / (1.0 - chance);
            bool finalWeek = camp.WeeksLeft == 0;
            if (!finalWeek)
            {
                float progress = 1f - camp.WeeksLeft / (float)weeksTotal;
                pledgeRatio *= Mathf.Clamp01(progress * 0.95f + UnityEngine.Random.Range(-0.035f, 0.035f));
            }

            double estimatedPledges = Math.Round(camp.TargetGoal * pledgeRatio);
            long pledges = estimatedPledges >= long.MaxValue ? long.MaxValue : (long)estimatedPledges;
            if (!finalWeek || !reachesGoal)
                pledges = Math.Min(camp.TargetGoal - 1L, pledges);
            else
                pledges = Math.Max(camp.TargetGoal, pledges);

            camp.RaisedAmount = Math.Max(camp.RaisedAmount, pledges);
        }

        private static void FinalizeCampaign(mainScript mS, gameScript g, CrowdfundingCampaign camp)
        {
            camp.Finished = true;
            camp.WeeksLeft = 0;
            bool reachedGoal = camp.TargetGoal > 0L && camp.RaisedAmount >= camp.TargetGoal;
            if (reachedGoal)
            {
                camp.Funded = true;
                long netFunds = (long)Math.Round(camp.RaisedAmount * 0.92); // 8% platform + backer fulfillment fee
                // Avoid wrapping vanilla cash or its monthly/yearly other-income ledgers.
                netFunds = Math.Min(netFunds, long.MaxValue - Math.Max(0L, mS.money));
                netFunds = Math.Min(netFunds, long.MaxValue - Math.Max(0L, mS.finanzenMonat[60]));
                netFunds = Math.Min(netFunds, long.MaxValue - Math.Max(0L, mS.finanzenJahr[60]));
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
                if (UnityEngine.Random.Range(0, 100) < BacklashChance(camp.GoalRatio, camp.IpClout))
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

            float ipDamage = Mathf.Clamp((15f + excess * 14f) * (1f + camp.IpClout * 0.5f), 15f, 85f);
            ApplyIpDelta(mS, g, -ipDamage);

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
            if (g == null || !SiliconEraOpsPlugin.CanMutate(g.mS_) || !SiliconEraOpsPlugin.CfgEnableCrowdfunding.Value) return;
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
                float responsibility = Mathf.Max(0.8f, camp.GoalRatio) * (1f + camp.IpClout * 0.9f);
                float severity = Mathf.Clamp((deficit / 25f) * responsibility, 0.25f, 5f);

                int fanLoss = Mathf.Clamp(Mathf.RoundToInt(totalFans * (0.04f + severity * 0.08f)), 1500, 350000);
                SubsidiaryOpsEngine.SafeAddFans(mS, -fanLoss, camp.GenreId);

                float ipDamage = Mathf.Clamp(25f + deficit * 3.5f * Mathf.Max(1f, responsibility * 0.7f), 25f, 300f);
                ApplyIpDelta(mS, g, -ipDamage);

                float hypeCrash = Mathf.Clamp(12f + deficit * 1.1f, 12f, 40f);
                g.AddHype(-hypeCrash);
                ReportLaunchBacklash(mS, camp, score, severity);

                camp.OutcomeSummary = string.Format("发售翻车反噬（评 {0}% < {1}%）：掉粉 -{2:N0}，IP -{3:0}",
                    score, bar, fanLoss, ipDamage);

                string log = string.Format("[{0}Y W{1}] 众筹发售反噬：《{2}》评分 {3}% 未达承诺 {4}%！（掉粉 -{5:N0}，IP -{6:0}）",
                    mS.year, mS.week, camp.GameName, score, bar, fanLoss, ipDamage);
                OpsState.AddLog(log);

                SubsidiaryOpsEngine.PostLeftNews(mS, string.Format(
                    "<b>众筹口碑崩盘！</b>\n《{0}》发售评分 {1}% 低于众筹承诺线（{2}%），支持者集体差评：掉粉 -{3:N0}，IP 声望 -{4:0}！",
                    camp.GameName, score, bar, fanLoss, ipDamage), 34);
            }
            else if (score >= Math.Max(84, bar + 6))
            {
                // CROWDFUNDING LEGEND: Delivered an unforgettable hit!
                int fanBonus = Mathf.Clamp(Mathf.RoundToInt(totalFans * (0.025f + Mathf.Min(camp.GoalRatio, 4f) * 0.02f + camp.IpClout * 0.035f)), 1200, 180000);
                SubsidiaryOpsEngine.SafeAddFans(mS, fanBonus, camp.GenreId);

                float ipGain = Mathf.Clamp(25f + (score - bar) * 2.5f + camp.IpClout * 25f, 25f, 105f);
                ApplyIpDelta(mS, g, ipGain);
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

        private static void ReportLaunchBacklash(mainScript mS, CrowdfundingCampaign camp, int score, float severity)
        {
            try
            {
                var opinion = AccessTools.TypeByName("Mgt2SiliconEraWorld.OpinionEngine");
                if (opinion == null) return;
                var pulse = AccessTools.Method(opinion, "Pulse", new[] { typeof(mainScript), typeof(string), typeof(string),
                    typeof(string), typeof(int), typeof(int) });
                if (pulse == null) return;
                pulse.Invoke(null, new object[] { mS, "crowdfunding.release.miss", camp.GameName,
                    score + " / " + camp.RequiredReview, -Mathf.RoundToInt(4f + severity * 6f),
                    -Mathf.RoundToInt(2f + severity * 4f) });
            }
            catch (Exception ex)
            {
                SiliconEraOpsPlugin.Log.LogWarning("Crowdfunding opinion: " + ex.Message);
            }
        }

        private static gameScript GetIpRoot(mainScript mS, gameScript g)
        {
            if (g == null) return null;
            if (g.script_mainIP != null) return g.script_mainIP;
            int mainId = g.mainIP;
            if (mainId == -1) return g;
            if (g.games_ != null && g.games_.arrayGamesScripts != null)
            {
                var root = g.FindMainIpScript();
                if (root != null) return root;
                // Vanilla clears mainIP on a miss. The active session array can still contain the root.
                g.mainIP = mainId;
            }
            if (mainId > 0)
            {
                var root = FindGameById(mS, mainId);
                if (root != null) return root;
            }
            return g;
        }

        private static void ApplyIpDelta(mainScript mS, gameScript g, float delta)
        {
            var root = GetIpRoot(mS, g);
            if (root == null) return;
            root.ipPunkte = Mathf.Clamp(root.ipPunkte + delta, 0f, 1000f);
        }

        private static readonly Dictionary<int, gameScript> GameIndex = new Dictionary<int, gameScript>();
        private static mainScript _gameIndexOwner;
        private static gameScript[] _indexedGames;
        private static int _lastIdRetryWeek = -1;

        internal static void ResetGameIndex()
        {
            _gameIndexOwner = null;
            _indexedGames = null;
            _lastIdRetryWeek = -1;
            GameIndex.Clear();
        }

        internal static gameScript FindGameById(mainScript mS, int gameId)
        {
            if (!mS || !mS.games_ || mS.games_.arrayGamesScripts == null) return null;
            var titles = mS.games_.arrayGamesScripts;
            // The loader can finalize an ID in place after exposing the array.
            // Reject a stale key immediately. Coalesce absent-ID retries for the week.
            int stamp = mS.year * 64 + mS.month * 5 + mS.week;
            gameScript result;
            if (ReferenceEquals(_gameIndexOwner, mS) && ReferenceEquals(_indexedGames, titles))
            {
                bool known = GameIndex.TryGetValue(gameId, out result);
                if (known && result && result.myID == gameId) return result;
                if (!known && _lastIdRetryWeek == stamp) return null;
                _lastIdRetryWeek = stamp;
            }
            else _lastIdRetryWeek = -1;
            GameIndex.Clear();
            foreach (gameScript game in titles)
                if (game && !GameIndex.ContainsKey(game.myID)) GameIndex.Add(game.myID, game);
            _gameIndexOwner = mS;
            _indexedGames = titles;
            return GameIndex.TryGetValue(gameId, out result) && result ? result : null;
        }
    }
}
