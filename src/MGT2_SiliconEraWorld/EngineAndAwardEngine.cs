using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // v1.1.1 Systems:
    //  1. Proprietary In-House Engine Tradeoffs (Onboarding Curve vs. Mastery Edge)
    //     - Private in-house engines (ownerID == myID && !sellEngine):
    //         Fam 0: -14% dev speed, +28% bugs (new team onboarding cost!)
    //         Fam 1:  -7% dev speed, +14% bugs
    //         Fam 2:   0% speed,      0% bugs, +2% quality ceiling
    //         Fam 3:  +6% dev speed, -15% bugs, +4% quality ceiling
    //         Fam 4: +10% dev speed, -20% bugs, +7% quality ceiling
    //         Fam 5+: +15% dev speed, -22% bugs, +10% quality ceiling
    //     - Third-party engines OR publicly sold engines (sellEngine == true):
    //         ZERO onboarding penalty, ZERO extra bugs, ZERO proprietary mastery bonus!
    //  2. Annual Mad Games Awards Lobbying & Bribery Backlash:
    //     - Pay cash to lobby the jury for an eligible unreleased-to-awards game (+10 reviewTotal, +8 gfx/sound during Menu_Awards.Init)
    //     - If the game's real reviewTotal < 80, high chance (52%-88%, +15% if it actually wins!) of leaked Bribery Scandal:
    //         -8%..-20% fan loss, -40..-100 IP damage, -20 respect from Prestige Auteurs & Indie Purists, red HUD alert + community roast!
    internal static class EngineAndAwardEngine
    {
        internal struct EngineModifier
        {
            public bool IsProprietary;
            public bool IsSoldPublicly;
            public int Familiarity;
            public float SpeedMult;
            public float BugMult;
            public float QualityBonus;
            public string StageLabel;
        }

        internal sealed class AwardBoostSnapshot
        {
            public AwardLobbyRecord Record;
            public gameScript Game;
            public int OrigTotal;
            public int OrigGrafik;
            public int OrigSound;
        }

        // =====================================================================
        // PART 1: IN-HOUSE PROPRIETARY ENGINE ONBOARDING VS. MASTERY
        // =====================================================================
        internal static int GetEngineFamiliarity(mainScript mS, int engineId)
        {
            if (engineId < 0) return 0;
            int fam;
            if (WorldState.EngineFamiliarity.TryGetValue(engineId, out fam))
                return fam;

            // Backfill seamlessly for existing saves by counting already-released player games using this engine
            int count = 0;
            if (mS != null && mS.games_ != null && mS.games_.arrayGamesScripts != null)
            {
                var arr = mS.games_.arrayGamesScripts;
                for (int i = 0; i < arr.Length; i++)
                {
                    var g = arr[i];
                    if (g == null || g.inDevelopment || g.typ_contractGame) continue;
                    if (g.developerID != mS.myID && g.ownerID != mS.myID) continue;
                    if (g.engineID == engineId) count++;
                }
            }
            WorldState.EngineFamiliarity[engineId] = count;
            return count;
        }

        internal static EngineModifier EvaluateEngineObject(mainScript mS, engineScript eng)
        {
            var mod = new EngineModifier
            {
                IsProprietary = false,
                IsSoldPublicly = false,
                Familiarity = 0,
                SpeedMult = 1f,
                BugMult = 1f,
                QualityBonus = 0f,
                StageLabel = "第三方商用引擎（无磨合成本 / 无独家加成）"
            };
            if (mS == null || eng == null) return mod;

            if (eng.ownerID != mS.myID)
                return mod;

            if (eng.sellEngine)
            {
                mod.IsSoldPublicly = true;
                mod.StageLabel = "公开授权引擎（已对外出售 · 无磨合惩罚 / 无私有护城河）";
                return mod;
            }

            int fam = GetEngineFamiliarity(mS, eng.myID);
            mod.IsProprietary = true;
            mod.Familiarity = fam;

            if (fam <= 0)
            {
                mod.SpeedMult = 0.86f;
                mod.BugMult = 1.28f;
                mod.QualityBonus = 0f;
                mod.StageLabel = "私有磨合期 Lv.0（开发速度 -14%，Bug +28%）";
            }
            else if (fam == 1)
            {
                mod.SpeedMult = 0.93f;
                mod.BugMult = 1.14f;
                mod.QualityBonus = 0f;
                mod.StageLabel = "私有成长期 Lv.1（开发速度 -7%，Bug +14%）";
            }
            else if (fam == 2)
            {
                mod.SpeedMult = 1.00f;
                mod.BugMult = 1.00f;
                mod.QualityBonus = 0.02f;
                mod.StageLabel = "私有稳定期 Lv.2（磨合完成，品质上限 +2%）";
            }
            else if (fam == 3)
            {
                mod.SpeedMult = 1.06f;
                mod.BugMult = 0.85f;
                mod.QualityBonus = 0.04f;
                mod.StageLabel = "私有精通期 Lv.3（速度 +6%，Bug -15%，品质 +4%）";
            }
            else if (fam == 4)
            {
                mod.SpeedMult = 1.10f;
                mod.BugMult = 0.80f;
                mod.QualityBonus = 0.07f;
                mod.StageLabel = "私有宗师期 Lv.4（速度 +10%，Bug -20%，品质 +7%）";
            }
            else
            {
                mod.SpeedMult = 1.15f;
                mod.BugMult = 0.78f;
                mod.QualityBonus = 0.10f;
                mod.StageLabel = "私有护城河 Lv.5+（速度 +15%，Bug -22%，品质 +10%）";
            }
            return mod;
        }

        internal static EngineModifier EvaluateGameEngine(gameScript g)
        {
            if (g == null || g.mS_ == null)
                return EvaluateEngineObject(null, null);
            engineScript eng = g.engineS_;
            if (eng == null && g.engineID >= 0)
            {
                try { eng = g.GetEngineScript(); } catch { }
            }
            return EvaluateEngineObject(g.mS_, eng);
        }

        internal static void OnTaskGameWorkPrefix(taskGame task, ref float f, int what)
        {
            if (task == null || task.gS_ == null || !OpinionEngine.CanWrite(task.gS_.mS_)) return;
            var g = task.gS_;
            if (g.developerID != g.mS_.myID) return;
            if (StudioDifficulty.IsHardcore && what == 4 && f > 0f) f *= 1.28f;
            if (g.typ_contractGame) return;
            if (SiliconEraWorldPlugin.CfgEnableEngineTradeoffs != null && !SiliconEraWorldPlugin.CfgEnableEngineTradeoffs.Value) return;
            var mod = EvaluateGameEngine(g);
            if (!mod.IsProprietary) return;

            if (what >= 0 && what <= 3)
                f *= mod.SpeedMult;
            else if (what == 4 && f > 0f)
                f *= mod.BugMult;
        }

        internal static void OnTaskGameWorkPostfix(taskGame task, int what)
        {
            if (task == null || task.gS_ == null || !OpinionEngine.CanWrite(task.gS_.mS_)) return;
            if (SiliconEraWorldPlugin.CfgEnableEngineTradeoffs != null && !SiliconEraWorldPlugin.CfgEnableEngineTradeoffs.Value) return;
            if (what < 0 || what > 3) return;
            var g = task.gS_;
            if (g.developerID != g.mS_.myID || g.typ_contractGame) return;
            if (g.devPoints <= 1.5f) return;

            var mod = EvaluateGameEngine(g);
            if (!mod.IsProprietary) return;

            // Real dev-time curve: SpeedMult < 1 adds a fractional drag to devPoints; SpeedMult > 1 trims devPoints slightly
            float delta = 1f - mod.SpeedMult; // +0.14 at Lv.0 (slower), -0.15 at Lv.5+ (faster)
            if (Mathf.Abs(delta) < 0.005f) return;
            if (g.devPoints + delta > 0.5f && g.devPoints_Gesamt + delta > 0.5f)
            {
                g.devPoints += delta;
                g.devPoints_Gesamt += delta;
            }
        }

        internal static float GetProprietaryQualityBonus(gameScript g)
        {
            if (g == null || g.mS_ == null) return 0f;
            if (SiliconEraWorldPlugin.CfgEnableEngineTradeoffs != null && !SiliconEraWorldPlugin.CfgEnableEngineTradeoffs.Value) return 0f;
            var mod = EvaluateGameEngine(g);
            return mod.IsProprietary ? mod.QualityBonus : 0f;
        }

        internal static void OnPlayerGameReleased(mainScript mS, gameScript g)
        {
            if (mS == null || g == null || g.typ_contractGame) return;
            if (g.developerID != mS.myID && g.ownerID != mS.myID) return;
            if (SiliconEraWorldPlugin.CfgEnableEngineTradeoffs != null && !SiliconEraWorldPlugin.CfgEnableEngineTradeoffs.Value) return;

            engineScript eng = g.engineS_;
            if (eng == null && g.engineID >= 0)
            {
                try { eng = g.GetEngineScript(); } catch { }
            }
            if (eng == null || eng.ownerID != mS.myID || eng.sellEngine) return;

            int cur = GetEngineFamiliarity(mS, eng.myID);
            int next = cur + 1;
            WorldState.EngineFamiliarity[eng.myID] = next;

            string eName = !string.IsNullOrEmpty(eng.myName) ? eng.myName : eng.GetName();
            if (next == 2)
            {
                WorldAlertHud.ShowToast(
                    "【自研引擎磨合完成】" + eName + " 步入稳定期 Lv.2！",
                    "研发速度与 Bug 惩罚已完全消除，并解锁独家品质上限 +2%！",
                    1, 1);
            }
            else if (next == 3 || next == 5)
            {
                var mod = EvaluateEngineObject(mS, eng);
                WorldAlertHud.ShowToast(
                    "【自研引擎精通突破】" + eName + " 晋升至 Lv." + next + "！",
                    mod.StageLabel,
                    1, 1);
                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.IndustryEvent,
                    Author = "技术研发快报",
                    Title = "私有自研引擎《" + eName + "》达成团队精通 Lv." + next,
                    Body = "历经 " + next + " 款正式作品打磨，研发团队已彻底吃透私有架构：" + mod.StageLabel + "！",
                    Sentiment = 1,
                    Upvotes = UnityEngine.Random.Range(800, 3200)
                });
            }
        }

        internal static List<engineScript> GetPlayerEngines(mainScript mS)
        {
            var list = new List<engineScript>();
            if (mS == null || mS.arrayEnginesScripts == null) return list;
            var arr = mS.arrayEnginesScripts;
            for (int i = 0; i < arr.Length; i++)
            {
                var e = arr[i];
                if (e != null && e.ownerID == mS.myID)
                    list.Add(e);
            }
            list.Sort(delegate(engineScript a, engineScript b) { return b.myID.CompareTo(a.myID); });
            return list;
        }

        // =====================================================================
        // PART 2: AWARD LOBBYING & BRIBERY SCANDAL BACKLASH
        // =====================================================================
        internal static long GetAwardLobbyCost(mainScript mS)
        {
            if (mS == null) return 350000L;
            float era = 1f + Mathf.Clamp((mS.year - 1976) / 8f, 0f, 6.5f);
            return (long)(Math.Round((350000.0 * era) / 10000.0) * 10000.0);
        }

        internal static int GetBacklashChancePercent(int reviewTotal)
        {
            if (reviewTotal >= 85) return 0;
            if (reviewTotal >= 80) return 15;
            if (reviewTotal >= 72) return 52;
            if (reviewTotal >= 60) return 72;
            return 88;
        }

        internal static List<gameScript> GetEligibleAwardGames(mainScript mS)
        {
            var list = new List<gameScript>();
            if (mS == null || mS.games_ == null || mS.games_.arrayGamesScripts == null) return list;
            var arr = mS.games_.arrayGamesScripts;
            for (int i = 0; i < arr.Length; i++)
            {
                var g = arr[i];
                if (g == null || g.inDevelopment || g.typ_contractGame || g.warBeiAwards) continue;
                if (g.developerID != mS.myID && g.publisherID != mS.myID) continue;
                if (g.reviewTotal <= 0) continue;
                list.Add(g);
            }
            list.Sort(delegate(gameScript a, gameScript b) { return b.reviewTotal.CompareTo(a.reviewTotal); });
            return list;
        }

        internal static bool StartAwardLobby(mainScript mS, gameScript g, out string message)
        {
            message = "";
            if (mS == null || g == null) { message = "未找到可参评作品。"; return false; }
            if (g.warBeiAwards) { message = "该作品已参与过年度评奖，无法重复公关。"; return false; }
            if (WorldState.GetPendingAwardLobby(g.myID) != null)
            {
                message = "已为《" + g.GetNameSimple() + "》安排本届评奖公关，等待年底颁奖典礼揭晓。";
                return false;
            }

            long cost = GetAwardLobbyCost(mS);
            if (mS.money < cost)
            {
                message = "评奖公关预算不足（需 " + mS.GetMoney(cost, true) + "）。";
                return false;
            }

            mS.Pay(cost, 11);
            string gName = g.GetNameSimple();
            int risk = GetBacklashChancePercent(g.reviewTotal);

            var rec = new AwardLobbyRecord
            {
                Id = WorldState.AllocId(),
                GameId = g.myID,
                GameName = gName,
                CostPaid = cost,
                Year = mS.year,
                OriginalReview = g.reviewTotal,
                Resolved = false,
                BacklashTriggered = false,
                WonAward = false,
                Summary = "等待本届年度游戏大赏揭晓（媒体评分 " + g.reviewTotal + "% · 反噬风险 " + risk + "%）"
            };
            WorldState.AddAwardLobby(rec);
            OpinionEngine.Pulse(mS, "award.lobby", gName, "", -7, -4);

            if (g.reviewTotal < 80)
            {
                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.CommunityThread,
                    Author = "业内匿名爆料",
                    Title = "【传闻】《" + gName + "》被曝重金公关年度评委？",
                    Body = "有媒体编辑匿名爆料称，有人正为评分仅 " + g.reviewTotal + "% 的《" + gName + "》砸钱拉票（风险 " + risk + "%）。一旦坐实恐引爆全网丑闻！",
                    Sentiment = 0,
                    Upvotes = UnityEngine.Random.Range(900, 4200)
                });
            }

            message = "已为《" + gName + "》投入 " + mS.GetMoney(cost, true) + " 评奖公关经费（评奖加权已激活，反噬风险 " + risk + "%）！";
            return true;
        }

        internal static List<AwardBoostSnapshot> OnMenuAwardsInitPrefix()
        {
            var list = new List<AwardBoostSnapshot>();
            if (SiliconEraWorldPlugin.CfgEnableAwardLobbying != null && !SiliconEraWorldPlugin.CfgEnableAwardLobbying.Value)
                return list;

            var mS = SiliconEraWorldPlugin.GetMainCached();
            if (mS == null || mS.games_ == null || mS.games_.arrayGamesScripts == null) return list;

            for (int i = 0; i < WorldState.AwardLobbies.Count; i++)
            {
                var rec = WorldState.AwardLobbies[i];
                if (rec.Resolved) continue;
                gameScript g = FindGameById(mS, rec.GameId);
                if (g == null || g.warBeiAwards) continue;

                var snap = new AwardBoostSnapshot
                {
                    Record = rec,
                    Game = g,
                    OrigTotal = g.reviewTotal,
                    OrigGrafik = g.reviewGrafik,
                    OrigSound = g.reviewSound
                };
                list.Add(snap);

                // Lobbying meaningfully elevates jury perception during annual award selection!
                g.reviewTotal = Mathf.Min(99, g.reviewTotal + 10);
                g.reviewGrafik = Mathf.Min(99, g.reviewGrafik + 8);
                g.reviewSound = Mathf.Min(99, g.reviewSound + 8);
            }
            return list;
        }

        internal static void OnMenuAwardsInitPostfix(Menu_Awards menu, List<AwardBoostSnapshot> snaps)
        {
            if (snaps == null || snaps.Count == 0) return;
            var mS = SiliconEraWorldPlugin.GetMainCached();

            for (int i = 0; i < snaps.Count; i++)
            {
                var s = snaps[i];
                if (s == null || s.Game == null || s.Record == null) continue;

                // Always restore exact original review scores immediately!
                s.Game.reviewTotal = s.OrigTotal;
                s.Game.reviewGrafik = s.OrigGrafik;
                s.Game.reviewSound = s.OrigSound;

                bool won = (menu != null) && (menu.bestGame == s.Game || menu.bestGrafik == s.Game || menu.bestSound == s.Game);
                ResolveAwardLobby(mS, s.Record, s.Game, won, -1);
            }
        }

        // forcedRoll >= 0 lets automated QA verify deterministic scandal / clean paths
        internal static void ResolveAwardLobby(mainScript mS, AwardLobbyRecord rec, gameScript g, bool wonAward, int forcedRoll)
        {
            if (mS == null || rec == null || rec.Resolved) return;
            rec.Resolved = true;
            rec.WonAward = wonAward;

            int score = rec.OriginalReview;
            int chance = GetBacklashChancePercent(score);
            // Winning a trophy with a sub-80% game puts an immediate spotlight on the payoff!
            if (wonAward && score < 80) chance = Mathf.Min(95, chance + 15);

            int roll = forcedRoll >= 0 ? forcedRoll : UnityEngine.Random.Range(0, 100);
            bool scandal = (chance > 0) && (roll < chance);
            rec.BacklashTriggered = scandal;
            OpinionEngine.Pulse(mS, scandal ? "award.scandal" : (wonAward ? "award.win" : "award.clear"),
                rec.GameName, "", scandal ? -28 : (wonAward ? 12 : 5), scandal ? -22 : (wonAward ? 13 : 3));

            string gName = rec.GameName;
            int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;

            if (scandal)
            {
                float fanPct = score < 60 ? 0.20f : (score < 72 ? 0.14f : 0.09f);
                int fanLoss = Mathf.Clamp(Mathf.RoundToInt(totalFans * fanPct) + 1500, 1500, 120000);
                PatentAndIpEngine.SafeAddFans(mS, -fanLoss, -1);

                float ipDmg = score < 60 ? 100f : (score < 72 ? 68f : 42f);
                gameScript rootIp = g != null ? ((g.mainIP != -1 && g.script_mainIP != null) ? g.script_mainIP : g) : null;
                if (rootIp != null)
                    rootIp.ipPunkte = Mathf.Clamp(rootIp.ipPunkte - ipDmg, 0f, 1000f);

                if (g != null) g.AddHype(-25f);

                LivingWorldAndAiEngine.ShiftArchetypeRelation(RivalArchetype.PrestigeAuteur, -20);
                LivingWorldAndAiEngine.ShiftArchetypeRelation(RivalArchetype.IndiePurist, -20);

                rec.Summary = "【丑闻反噬！】评委收钱黑幕被曝光（原作仅 " + score + "%）！粉丝 -" + fanLoss.ToString("N0")
                    + "，IP 声望 -" + Mathf.RoundToInt(ipDmg) + "，口碑派与独立派大厂关系 -20！";

                PatentAndIpEngine.PostLeftNews(mS,
                    "<b>【评奖贿赂丑闻爆发】《" + gName + "》黑箱公关遭实锤曝光！</b>\n"
                    + "媒体揭露你花钱为仅 " + score + "% 的作品买奖！玩家群情激愤：掉粉 -" + fanLoss.ToString("N0")
                    + "，IP 声望 -" + Mathf.RoundToInt(ipDmg) + "，业界口碑大厂关系暴跌 -20！", 34);

                WorldAlertHud.ShowToast(
                    "【评奖贿赂丑闻】《" + gName + "》黑幕遭实锤曝光！",
                    "粉丝暴跌 -" + fanLoss.ToString("N0") + " · IP -" + Mathf.RoundToInt(ipDmg) + " · 口碑派大厂关系 -20！",
                    0, 3);

                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.CommunityThread,
                    Author = "全网炎上头条",
                    Title = "【史诗级翻车】《" + gName + "》(" + score + "%) 贿赂评委邮件泄露！",
                    Body = (wonAward ? "拿着 " + score + "% 的评分硬抢年度大奖，如今实锤买奖邮件曝光，评论区彻底炸锅！" : "连低分作品都想靠花钱买提名，如今黑箱公关实锤曝光，玩家怒斥「把钱省下来做游戏吧！」")
                        + "（掉粉 -" + fanLoss.ToString("N0") + "，IP -" + Mathf.RoundToInt(ipDmg) + "，口碑/独立阵营关系 -20）",
                    Sentiment = -1,
                    Upvotes = UnityEngine.Random.Range(8500, 29000)
                });
            }
            else
            {
                int fanGain = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.02f) + 1000, 1000, 14000);
                PatentAndIpEngine.SafeAddFans(mS, fanGain, g != null ? g.maingenre : -1);
                float ipGain = wonAward ? 25f : 10f;
                gameScript rootIp = g != null ? ((g.mainIP != -1 && g.script_mainIP != null) ? g.script_mainIP : g) : null;
                if (rootIp != null)
                    rootIp.ipPunkte = Mathf.Clamp(rootIp.ipPunkte + ipGain, 0f, 1000f);
                if (g != null) g.AddHype(wonAward ? 20f : 10f);

                rec.Summary = wonAward
                    ? ("【公关大胜】《" + gName + "》斩获年度大赏且全身而退！粉丝 +" + fanGain.ToString("N0") + "，IP +25。")
                    : ("【公关平稳落地】《" + gName + "》收获评审团热议且未遭质疑（粉丝 +" + fanGain.ToString("N0") + "，IP +10）。");

                WorldAlertHud.ShowToast(
                    wonAward ? ("【年度大赏加冕】《" + gName + "》公关助力成功夺奖！") : ("【评奖公关生效】《" + gName + "》顺利造势"),
                    "粉丝 +" + fanGain.ToString("N0") + " · IP +" + Mathf.RoundToInt(ipGain) + "（未触发丑闻反噬）",
                    0, 1);

                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.PressReview,
                    Author = "年度评奖专栏",
                    Title = wonAward ? ("《" + gName + "》闪耀年度游戏大赏！") : ("《" + gName + "》年度评奖公关收获好评"),
                    Body = rec.Summary,
                    Sentiment = 1,
                    Upvotes = UnityEngine.Random.Range(1800, 7600)
                });
            }
        }

        private static gameScript FindGameById(mainScript mS, int gameId)
        {
            if (mS == null || mS.games_ == null || mS.games_.arrayGamesScripts == null) return null;
            var arr = mS.games_.arrayGamesScripts;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] != null && arr[i].myID == gameId) return arr[i];
            return null;
        }
    }
}
