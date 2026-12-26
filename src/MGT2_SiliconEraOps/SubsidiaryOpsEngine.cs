using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mgt2SiliconEraOps
{
    // Active Subsidiary Operations Engine:
    // Turns acquired subsidiaries (publisherScript.IsMyTochterfirma()) from passive accounts into
    // real operational partners that patch legacy titles, cultivate owned IPs, and initiate projects.
    internal static class SubsidiaryOpsEngine
    {
        internal static bool SetMode(mainScript main, publisherScript subsidiary, SubsidiaryMode mode)
        {
            if (!CoDevSupportEngine.Enabled(main) || subsidiary == null || subsidiary.mS_ != main ||
                !subsidiary.IsMyTochterfirma() || subsidiary.tf_geschlossen ||
                !Enum.IsDefined(typeof(SubsidiaryMode), mode) ||
                (mode == SubsidiaryMode.CoDevSupport && LicensedIp.StudioHasProject(subsidiary)))
                return false;
            SubsidiaryPolicy policy = OpsState.GetOrCreatePolicy(subsidiary.myID);
            if (policy.Mode == mode) return true;
            policy.Mode = mode;
            if (mode == SubsidiaryMode.CoDevSupport)
            {
                if (subsidiary.FindGameInDevelopment() != null)
                    policy.CoDevReleaseWeek = SiliconEraOpsPlugin.WeekIndex(main) + Math.Max(1, subsidiary.newGameInWeeks);
                subsidiary.newGameInWeeks = Math.Max(4, subsidiary.newGameInWeeks);
            }
            else
            {
                if (policy.CoDevReleaseWeek >= 0 && subsidiary.FindGameInDevelopment() != null)
                    subsidiary.newGameInWeeks = Math.Max(1, policy.CoDevReleaseWeek - SiliconEraOpsPlugin.WeekIndex(main));
                policy.CoDevReleaseWeek = -1;
            }
            CoDevSupportEngine.InvalidateRoster();
            return true;
        }

        internal static CoDevStatus GetCoDevStatus(mainScript main)
        {
            return CoDevSupportEngine.GetStatus(main);
        }

        internal static List<publisherScript> GetActiveSubsidiaries(mainScript mS)
        {
            var result = new List<publisherScript>();
            if (mS == null) return result;
            var pubs = mS.arrayPublisherScripts;
            if (pubs == null || pubs.Length == 0) return result;
            for (int i = 0; i < pubs.Length; i++)
            {
                var p = pubs[i];
                if (p != null && p.IsMyTochterfirma() && !p.tf_geschlossen)
                    result.Add(p);
            }
            return result;
        }

        internal static void TickWeekly(mainScript mS)
        {
            if (!CoDevSupportEngine.Enabled(mS)) return;
            var subs = GetActiveSubsidiaries(mS);
            if (subs.Count == 0) return;

            var allGames = mS.games_ != null ? mS.games_.arrayGamesScripts : null;
            int stamp = mS.year * 100 + mS.month;

            for (int i = 0; i < subs.Count; i++)
            {
                var sub = subs[i];
                var pol = OpsState.GetOrCreatePolicy(sub.myID);
                if (pol.Mode == SubsidiaryMode.Passive) continue;
                if (pol.Mode == SubsidiaryMode.CoDevSupport)
                {
                    sub.newGameInWeeks = Math.Max(4, sub.newGameInWeeks);
                    continue;
                }

                // 1. Legacy Game Maintenance & Auto-Patching (FullOps or LiveSupportAndIp)
                if (pol.Mode == SubsidiaryMode.FullOps || pol.Mode == SubsidiaryMode.LiveSupportAndIp)
                {
                    pol.PatchCooldown--;
                    if (pol.PatchCooldown <= 0 && allGames != null)
                    {
                        bool patched = RunLegacyGamePatch(mS, sub, pol, allGames);
                        pol.PatchCooldown = pol.Mode == SubsidiaryMode.LiveSupportAndIp
                            ? (patched ? 4 : 2)
                            : (patched ? 6 : 3);
                    }

                    // 2. IP Stewardship & Prestige Growth
                    pol.IpCooldown--;
                    if (pol.IpCooldown <= 0 && allGames != null)
                    {
                        bool cultivated = RunIpStewardship(mS, sub, pol, allGames);
                        pol.IpCooldown = pol.Mode == SubsidiaryMode.LiveSupportAndIp
                            ? (cultivated ? 5 : 3)
                            : (cultivated ? 8 : 4);
                    }
                }

                // 3. Autonomous Studio Project Initiation (FullOps or AutonomousStudio)
                if (pol.Mode == SubsidiaryMode.FullOps || pol.Mode == SubsidiaryMode.AutonomousStudio)
                {
                    TickAutonomousStudio(mS, sub, pol, stamp);
                }
            }
        }

        private static bool RunLegacyGamePatch(mainScript mS, publisherScript sub, SubsidiaryPolicy pol, gameScript[] allGames)
        {
            gameScript best = null;
            float bestPriority = -1f;

            for (int i = 0; i < allGames.Length; i++)
            {
                var g = allGames[i];
                if (g == null || !g.isOnMarket || g.inDevelopment || g.typ_contractGame) continue;
                if (g.ownerID != mS.myID && g.developerID != mS.myID && g.developerID != sub.myID) continue;
                if (g.weeksOnMarket < 4) continue; // let brand-new launches settle first

                float totalBugs = g.points_bugs + g.points_bugsInvis;
                bool needsUpdates = g.amountUpdates < 12;
                if (totalBugs < 1f && !needsUpdates) continue;

                float prio = totalBugs * 5f + (needsUpdates ? (12 - g.amountUpdates) * 2.5f : 0f);
                if (g.maingenre == sub.fanGenre) prio += 15f;
                if (g.hype < 50f) prio += (50f - g.hype) * 0.25f;
                if (prio > bestPriority)
                {
                    bestPriority = prio;
                    best = g;
                }
            }

            if (best == null) return false;

            // Charge small realistic maintenance ops cost if player has cash
            long opsCost = 25000L + (long)Math.Max(0, best.gameSize) * 15000L;
            if (mS.money > opsCost * 4L)
                mS.Pay(opsCost, 12);

            float fixRatio = pol.Mode == SubsidiaryMode.LiveSupportAndIp ? 0.55f : 0.40f;
            int fixedBugs = Mathf.RoundToInt((best.points_bugs + best.points_bugsInvis) * fixRatio);
            best.points_bugs = Mathf.Max(0f, best.points_bugs * (1f - fixRatio));
            best.points_bugsInvis = Mathf.Max(0f, best.points_bugsInvis * (1f - fixRatio));
            best.amountUpdates++;

            float hypeBoost = pol.Mode == SubsidiaryMode.LiveSupportAndIp ? 10f : 6f;
            if (best.maingenre == sub.fanGenre) hypeBoost += 3f;
            best.AddHype(hypeBoost);

            pol.PatchesShipped++;
            pol.BugsFixedTotal += Math.Max(0, fixedBugs);

            string gName = best.GetNameSimple();
            string msg = string.Format("[{0}Y W{1}] {2} 为《{3}》发布维护更新（修复 {4} 项缺陷，热度 +{5:0}）",
                mS.year, mS.week, sub.GetName(), gName, fixedBugs, hypeBoost);
            OpsState.AddLog(msg);

            PostLeftNews(mS, string.Format("<b>子公司维护更新</b>\n{0} 为《{1}》推送了补丁与内容维护（缺陷 -{2}，热度 +{3:0}）。",
                sub.GetName(), gName, fixedBugs, hypeBoost), 33);
            return true;
        }

        // Keep this predicate in step with the World plugin while Ops remains independently loadable.
        private static bool IsRootIpGame(gameScript g)
        {
            if (g == null) return false;
            if (g.script_mainIP != null && g.script_mainIP != g) return false;
            return g.mainIP == -1 || g.mainIP == g.myID;
        }

        private static bool RunIpStewardship(mainScript mS, publisherScript sub, SubsidiaryPolicy pol, gameScript[] allGames)
        {
            gameScript bestIp = null;
            float bestScore = -1f;

            for (int i = 0; i < allGames.Length; i++)
            {
                var g = allGames[i];
                if (!IsRootIpGame(g) || g.inDevelopment || g.typ_contractGame) continue;
                if (g.ownerID != mS.myID && g.ownerID != sub.myID) continue;
                if (g.ipPunkte >= 960f) continue; // already near max prestige

                float score = 500f - Math.Abs(g.ipPunkte - 450f);
                if (g.maingenre == sub.fanGenre) score += 250f;
                if (g.sellsTotal > 0) score += 100f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIp = g;
                }
            }

            if (bestIp == null) return false;

            float gain = pol.Mode == SubsidiaryMode.LiveSupportAndIp ? 36f : 22f;
            if (bestIp.maingenre == sub.fanGenre) gain *= 1.25f;
            bestIp.ipPunkte = Mathf.Clamp(bestIp.ipPunkte + gain, 0f, 1000f);

            int fanGain = Mathf.Clamp(350 + Mathf.RoundToInt(bestIp.ipPunkte * 2.2f), 350, 2600);
            SafeAddFans(mS, fanGain, bestIp.maingenre);

            pol.IpPointsGained += Mathf.RoundToInt(gain);

            string ipTitle = !string.IsNullOrEmpty(bestIp.ipName) ? bestIp.ipName : bestIp.GetNameSimple();
            string msg = string.Format("[{0}Y W{1}] {2} 维护 IP《{3}》（IP 声望 +{4:0}，粉丝 +{5:N0}）",
                mS.year, mS.week, sub.GetName(), ipTitle, gain, fanGain);
            OpsState.AddLog(msg);

            PostLeftNews(mS, string.Format("<b>子公司 IP 培育</b>\n{0} 通过社区活动与衍生企划维护了 IP《{1}》（声望 +{2:0}，粉丝 +{3:N0}）。",
                sub.GetName(), ipTitle, gain, fanGain), 34);
            return true;
        }

        private static void TickAutonomousStudio(mainScript mS, publisherScript sub, SubsidiaryPolicy pol, int stamp)
        {
            var curDev = sub.FindGameInDevelopment();
            if (curDev != null) return; // already developing a game

            // Speed up cooldown until subsidiary initiates its next independent title
            if (sub.newGameInWeeks > 1)
            {
                int dec = pol.Mode == SubsidiaryMode.AutonomousStudio ? 2 : 1;
                sub.newGameInWeeks = Math.Max(1, sub.newGameInWeeks - dec);
            }
            else if (sub.newGameInWeeks <= 1 && (pol.Mode == SubsidiaryMode.AutonomousStudio || (stamp + sub.myID) % 2 == 0))
            {
                string err;
                GreenlightProject(mS, sub, out err, false);
            }
        }

        internal static bool GreenlightProject(mainScript mS, publisherScript sub, out string statusMsg, bool manualOrder)
        {
            statusMsg = "";
            if (!CoDevSupportEngine.Enabled(mS) || sub == null || sub.mS_ != mS || !sub.IsMyTochterfirma() || sub.tf_geschlossen)
            {
                statusMsg = "该子公司当前不可立项。";
                return false;
            }
            if (CoDevSupportEngine.IsAssigned(sub))
            {
                statusMsg = "联合开发期间暂缓子公司独立立项。";
                return false;
            }
            var existing = sub.FindGameInDevelopment();
            if (existing != null)
            {
                statusMsg = "子公司正在开发《" + existing.GetNameSimple() + "》，请等待当前项目完成。";
                return false;
            }

            try
            {
                var created = sub.CreateNewGame2(false, true);
                if (created == null)
                {
                    statusMsg = "当前暂无可立项题材/平台，稍后再试。";
                    return false;
                }

                var pol = OpsState.GetOrCreatePolicy(sub.myID);
                pol.ProjectsGreenlit++;

                // Slight hype & dev momentum boost for actively managed subsidiary projects
                created.AddHype(manualOrder ? 10f : 6f);

                string gName = created.GetNameSimple();
                statusMsg = "已批准立项：《" + gName + "》";
                string log = string.Format("[{0}Y W{1}] {2} {3}自主立项新游戏《{4}》",
                    mS.year, mS.week, sub.GetName(), manualOrder ? "（总监批准）" : "", gName);
                OpsState.AddLog(log);

                PostLeftNews(mS, string.Format("<b>子公司自主立项</b>\n{0} 已独立立项并启动新作《{1}》的研发！",
                    sub.GetName(), gName), 33);
                return true;
            }
            catch (Exception ex)
            {
                statusMsg = "立项失败：" + ex.Message;
                return false;
            }
        }

        internal static void SafeAddFans(mainScript mS, int delta, int genre)
        {
            try
            {
                if (mS == null || mS.genres_ == null || mS.genres_.genres_FANS == null || mS.genres_.genres_FANS.Length == 0) return;
                int g = (genre >= 0 && genre < mS.genres_.genres_FANS.Length) ? genre : -1;
                mS.AddFans(delta, g);
            }
            catch { }
        }

        internal static void PostLeftNews(mainScript mS, string text, int spriteIdx)
        {
            try
            {
                if (mS == null || mS.guiMain_ == null) return;
                Sprite sp = null;
                if (mS.guiMain_.uiSprites != null && spriteIdx >= 0 && spriteIdx < mS.guiMain_.uiSprites.Length)
                    sp = mS.guiMain_.uiSprites[spriteIdx];
                mS.guiMain_.CreateLeftNews(-1, sp, text, sp);
            }
            catch { }
        }
    }
}
