using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // System 1: Game Patent Office + IP Licensing & Cross-Studio Crossover Deals.
    // Provides meaningful late-game strategic income, exclusive quality moats, patent disputes,
    // and relationship-gated crossover collaborations with rival studios.
    internal static class PatentAndIpEngine
    {
        private static readonly string[][] PatentCatalog = new string[][]
        {
            // GameplayMechanic
            new string[] { "动态宿敌记忆系统", "无缝无缝开放世界流加载", "物理交互破坏引擎机制", "非线性多结局叙事树", "动作连招取消帧判定系统", "动态生态天气交互机制" },
            // GraphicsRendering
            new string[] { "实时全局光照体素管线", "硬件级路径追踪降噪架构", "微多边形纳米级几何着色", "神经超分辨率帧生成技术", "次世代物理皮肤与毛发渲染", "高精度表情动捕实时映射" },
            // OnlineAiMiddleware
            new string[] { "大规模无缝分片云服务器架构", "智能自适应 NPC 行为树引擎", "低延迟回滚网络同步协议", "行为特征反作弊检测内核", "跨平台云存档与联机中继协议", "动态难度导演 AI 系统" },
            // HardwareControl
            new string[] { "自适应线性扳机力反馈专利", "高精度触觉微震动声学编码", "低功耗掌机可变刷新率调度", "零漂移霍尔磁感应摇杆架构", "空间音频头部追踪定位协议", "主机热管均热板静音风道设计" }
        };

        internal static long GetPatentFilingCost(mainScript mS, PatentCategory cat)
        {
            if (mS == null) return 400000L;
            float era = 1f + Mathf.Clamp((mS.year - 1976) / 8f, 0f, 6.5f);
            long baseCost = 350000L + (long)cat * 150000L;
            long existingCount = CountActivePatents(mS.year);
            double scale = 1.0 + existingCount * 0.22;
            return (long)(Math.Round((baseCost * era * scale) / 10000.0) * 10000.0);
        }

        internal static int CountActivePatents(int year)
        {
            int c = 0;
            for (int i = 0; i < WorldState.Patents.Count; i++)
                if (WorldState.Patents[i].ExpiresYear >= year) c++;
            return c;
        }

        internal static float GetExclusiveQualityBonus(int year)
        {
            int exclusive = 0;
            for (int i = 0; i < WorldState.Patents.Count; i++)
            {
                var p = WorldState.Patents[i];
                if (p.ExpiresYear >= year && !p.OpenLicensing) exclusive++;
            }
            // +3.5% per exclusive patent, capped at +14%
            return Mathf.Min(0.14f, exclusive * 0.035f);
        }

        internal static bool FileNewPatent(mainScript mS, PatentCategory cat, out string message)
        {
            message = "";
            if (mS == null) { message = "游戏未就绪。"; return false; }
            if (CountActivePatents(mS.year) >= 12)
            {
                message = "当前生效专利已达上限（12 项），请待旧专利到期。";
                return false;
            }
            long cost = GetPatentFilingCost(mS, cat);
            if (mS.money < cost)
            {
                message = "研发与专利注册资金不足（需 " + mS.GetMoney(cost, true) + "）。";
                return false;
            }

            mS.Pay(cost, 12);
            var pool = PatentCatalog[(int)cat % PatentCatalog.Length];
            int idx = (WorldState.Patents.Count + mS.year + mS.week) % pool.Length;
            string patName = pool[idx] + " #" + (WorldState.Patents.Count + 1);

            var rec = new PatentRecord
            {
                Id = WorldState.AllocId(),
                Name = patName,
                Category = cat,
                YearFiled = mS.year,
                ExpiresYear = mS.year + 12,
                OpenLicensing = true,
                ActiveLicensees = 2 + UnityEngine.Random.Range(1, 5),
                TotalRoyalties = 0L,
                EnforceCooldownWeeks = 0
            };
            WorldState.Patents.Insert(0, rec);

            WorldState.AddPost(new CommunityPost
            {
                Year = mS.year,
                Week = mS.week,
                Kind = PostKind.IndustryEvent,
                Author = "国际游戏专利局",
                Title = "新专利获批：《" + rec.Name + "》",
                Body = "工作室成功注册原创技术专利（有效期至 " + rec.ExpiresYear + " 年），可选择开放授权收取版税或独家封锁构建品质护城河。",
                Sentiment = 1,
                Upvotes = UnityEngine.Random.Range(420, 1900)
            });

            PostLeftNews(mS, "<b>游戏专利正式获批</b>\n《" + rec.Name + "》已通过审查（有效至 " + rec.ExpiresYear + " 年），可在行业生态中心切换授权或护城河模式！", 33);
            message = "专利注册成功：《" + rec.Name + "》";
            return true;
        }

        internal static bool EnforcePatentDispute(mainScript mS, PatentRecord pat, out string message)
        {
            message = "";
            if (mS == null || pat == null || pat.ExpiresYear < mS.year)
            {
                message = "该专利已过期或不可维权。";
                return false;
            }
            if (pat.OpenLicensing)
            {
                message = "当前为「开放授权」模式，请先切换为「独家封锁」再发起维权诉讼。";
                return false;
            }
            if (pat.EnforceCooldownWeeks > 0)
            {
                message = "专利法务冷却中（剩余 " + pat.EnforceCooldownWeeks + " 周）。";
                return false;
            }

            pat.EnforceCooldownWeeks = 18;
            var rival = LivingWorldAndAiEngine.PickActiveRival(mS, false);
            string rivalName = rival != null ? rival.Name : "竞争厂商";

            float era = 1f + Mathf.Clamp((mS.year - 1976) / 8f, 0f, 6.5f);
            bool won = UnityEngine.Random.Range(0, 100) < 68;
            if (won)
            {
                long settlement = (long)(Math.Round((850000.0 * era * UnityEngine.Random.Range(0.9f, 2.2f)) / 10000.0) * 10000.0);
                mS.Earn(settlement, 11);
                pat.TotalRoyalties += settlement;

                if (rival != null)
                    LivingWorldAndAiEngine.ShiftRelation(rival, -22, "因专利纠纷与玩家结怨");

                // Community dislikes overly aggressive patent litigation (mild fan dip!)
                int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
                int fanHit = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.015f), 200, 18000);
                if (totalFans > 2000) SafeAddFans(mS, -fanHit, -1);

                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.CommunityThread,
                    Author = "玩家论坛热议",
                    Title = "玩家工作室起诉 " + rivalName + " 专利侵权胜诉",
                    Body = "凭借《" + pat.Name + "》获赔 " + mS.GetMoney(settlement, true) + "，但不少玩家质疑「把核心玩法拿去垄断诉讼是否会阻碍行业创新？」（掉粉 -" + fanHit.ToString("N0") + "）。",
                    Sentiment = 0,
                    Upvotes = UnityEngine.Random.Range(1200, 5800)
                });
                message = "专利维权胜诉！获赔 " + mS.GetMoney(settlement, true) + "（与 " + rivalName + " 关系 -22，社区争议掉粉 -" + fanHit.ToString("N0") + "）";
            }
            else
            {
                long legalFee = (long)(220000.0 * era);
                if (mS.money > legalFee) mS.Pay(legalFee, 12);
                if (rival != null)
                    LivingWorldAndAiEngine.ShiftRelation(rival, -15, "专利诉讼驳回引发敌意");
                message = "法院驳回侵权指控，损失诉讼费 " + mS.GetMoney(legalFee, true) + "。";
            }
            OpinionEngine.Pulse(mS, won ? "patent.won" : "patent.lost", pat.Name,
                OpinionEngine.RivalName(rival == null ? -1 : rival.PublisherId, rival == null ? "" : rival.Name),
                won ? -8 : -10, won ? 13 : -14);
            return true;
        }

        internal static bool IsRootIpGame(gameScript g)
        {
            if (g == null) return false;
            if (g.script_mainIP != null && g.script_mainIP != g) return false;
            return g.mainIP == -1 || g.mainIP == g.myID;
        }

        // Recheck the selection on submit too: ownership may change while the panel is open.
        private static bool CanLicense(mainScript mS, gameScript g)
        {
            return mS != null && IsRootIpGame(g) && !g.inDevelopment && !g.typ_contractGame
                && g.ownerID == mS.myID && g.ipPunkte >= 80f;
        }

        internal static List<gameScript> GetLicensableIps(mainScript mS)
        {
            var list = new List<gameScript>();
            if (mS == null || mS.games_ == null || mS.games_.arrayGamesScripts == null) return list;
            var arr = mS.games_.arrayGamesScripts;
            for (int i = 0; i < arr.Length; i++)
            {
                var g = arr[i];
                if (CanLicense(mS, g)) list.Add(g);
            }
            list.Sort(delegate(gameScript a, gameScript b) { return b.ipPunkte.CompareTo(a.ipPunkte); });
            return list;
        }

        // GetMoney may embed a carriage return after the currency symbol.
        // Translate the template before inserting player names or amounts.
        private static string DealNotice(string template, params object[] values)
        {
            string format = NativeOptimizationWindow.TranslateForBridge(template);
            string result;
            try { result = string.Format(format, values); }
            catch (FormatException) { result = string.Format(template, values); }
            return result.Replace("\r", "").Replace("\n", " ");
        }

        internal static bool StartIpDeal(mainScript mS, gameScript ipGame, IpDealType dealType, RivalProfile partner, out string message)
        {
            message = "";
            if (!CanLicense(mS, ipGame)) { message = "请选择一个具备声望的自有 IP（IP 声望 ≥ 80）。"; return false; }

            // Check no duplicate active deal on same IP + same type
            for (int i = 0; i < WorldState.IpDeals.Count; i++)
            {
                var d = WorldState.IpDeals[i];
                if (!d.Completed && d.IpGameId == ipGame.myID && d.DealType == dealType)
                {
                    message = "该 IP 已有同类型合作正在进行中，请等待到期。";
                    return false;
                }
            }

            string ipName = !string.IsNullOrEmpty(ipGame.ipName) ? ipGame.ipName : ipGame.GetNameSimple();
            float era = 1f + Mathf.Clamp((mS.year - 1976) / 8f, 0f, 6.5f);
            float ipFactor = 0.6f + Mathf.Clamp(ipGame.ipPunkte / 250f, 0.2f, 4.0f);

            if (dealType == IpDealType.CrossStudioCrossover)
            {
                if (partner == null) { message = "当前没有可联动的外部大厂。"; return false; }
                // Rivals with real agency reject crossover pitches if they are hostile!
                if (partner.Relation < -20)
                {
                    WorldState.AddPost(new CommunityPost
                    {
                        Year = mS.year,
                        Week = mS.week,
                        Kind = PostKind.RivalReaction,
                        Author = partner.Name + " 商务总监",
                        Title = partner.Name + " 公开拒绝与《" + ipName + "》联动",
                        Body = "「鉴于双方目前的市场竞争关系（当前好感 " + partner.Relation + "），我们无意为竞争对手的 IP 背书。」",
                        Sentiment = -1,
                        Upvotes = UnityEngine.Random.Range(800, 3200)
                    });
                    OpinionEngine.Pulse(mS, "ip.reject", ipName,
                        OpinionEngine.RivalName(partner.PublisherId, partner.Name), -3, -5);
                    message = DealNotice("{0} 拒绝了联动提案（双方关系 {1} < -20，请先缓和关系或选择友好厂商）！", partner.Name, partner.Relation);
                    return false;
                }

                long upfront = (long)(Math.Round((260000.0 * era * ipFactor) / 10000.0) * 10000.0);
                long weekly = (long)(Math.Round((95000.0 * era * ipFactor) / 5000.0) * 5000.0);
                mS.Earn(upfront, 11);

                var deal = new IpDealRecord
                {
                    Id = WorldState.AllocId(),
                    IpGameId = ipGame.myID,
                    IpName = ipName,
                    PartnerId = partner.PublisherId,
                    PartnerName = partner.Name,
                    DealType = dealType,
                    WeeksLeft = 16,
                    WeeklyRoyalty = weekly,
                    TotalEarned = upfront
                };
                WorldState.IpDeals.Insert(0, deal);

                ipGame.ipPunkte = Mathf.Clamp(ipGame.ipPunkte + 28f, 0f, 1000f);
                int crossFans = Mathf.Clamp(Mathf.RoundToInt(1800f * ipFactor), 1200, 12000);
                SafeAddFans(mS, crossFans, ipGame.maingenre);
                LivingWorldAndAiEngine.ShiftRelation(partner, +12, "推进跨厂 IP 联动合作");

                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.CommunityThread,
                    Author = "全球玩家社区",
                    Title = "世纪联动！《" + ipName + "》× " + partner.Name + " 官方联动官宣",
                    Body = "两大厂商破冰联动引爆全网讨论！首付款 " + mS.GetMoney(upfront, true) + "，未来 16 周持续分成，IP 声望 +28、新增跨圈层粉丝 +" + crossFans.ToString("N0") + "！",
                    Sentiment = 1,
                    Upvotes = UnityEngine.Random.Range(3500, 14000)
                });
                PostLeftNews(mS, "<b>跨厂 IP 联动签约成功！</b>\n《" + ipName + "》× " + partner.Name + " 签约首付 " + mS.GetMoney(upfront, true) + "，IP 声望 +28，粉丝 +" + crossFans.ToString("N0") + "！", 33);
                OpinionEngine.Pulse(mS, "ip.cross", ipName,
                    OpinionEngine.RivalName(partner.PublisherId, partner.Name), 15, 13);
                message = DealNotice("跨厂联动签约成功：{0}（首付 {1}）", partner.Name, mS.GetMoney(upfront, true));
                return true;
            }
            else if (dealType == IpDealType.AnimeFilmAdaptation)
            {
                long upfront = (long)(Math.Round((420000.0 * era * ipFactor) / 10000.0) * 10000.0);
                long weekly = (long)(Math.Round((120000.0 * era * ipFactor) / 5000.0) * 5000.0);
                mS.Earn(upfront, 11);

                bool smashHit = UnityEngine.Random.Range(0, 100) < 72;
                float ipDelta = smashHit ? 35f : -12f;
                ipGame.ipPunkte = Mathf.Clamp(ipGame.ipPunkte + ipDelta, 0f, 1000f);
                int fanDelta = smashHit ? Mathf.Clamp(Mathf.RoundToInt(2500f * ipFactor), 1800, 16000) : -600;
                SafeAddFans(mS, fanDelta, ipGame.maingenre);

                var deal = new IpDealRecord
                {
                    Id = WorldState.AllocId(),
                    IpGameId = ipGame.myID,
                    IpName = ipName,
                    PartnerId = -1,
                    PartnerName = "国际影视流媒体集团",
                    DealType = dealType,
                    WeeksLeft = 20,
                    WeeklyRoyalty = smashHit ? weekly : (weekly / 2L),
                    TotalEarned = upfront
                };
                WorldState.IpDeals.Insert(0, deal);

                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.PressReview,
                    Author = "全球娱乐周刊",
                    Title = smashHit ? "《" + ipName + "》影视改编大爆破圈！" : "《" + ipName + "》影视改编口碑遇冷",
                    Body = smashHit
                        ? ("授权改编剧集席卷热榜！版权首付 " + mS.GetMoney(upfront, true) + "，带动原作 IP 声望 +35，粉丝 +" + fanDelta.ToString("N0") + "。")
                        : ("虽然拿下 " + mS.GetMoney(upfront, true) + " 授权金，但魔改剧情遭到核心粉丝吐槽（IP 声望 -12）。"),
                    Sentiment = smashHit ? 1 : -1,
                    Upvotes = UnityEngine.Random.Range(2200, 11000)
                });
                OpinionEngine.Pulse(mS, smashHit ? "ip.adapt.hit" : "ip.adapt.miss", ipName, "",
                    smashHit ? 11 : -9, smashHit ? 14 : -4);
                message = DealNotice(smashHit
                    ? "影视动画授权大爆！首付 {0}，IP +35"
                    : "影视改编签约首付 {0}（改编口碑不及预期，IP -12）", mS.GetMoney(upfront, true));
                return true;
            }
            else
            {
                // Hardware & Global Merch Co-Brand
                long upfront = (long)(Math.Round((200000.0 * era * ipFactor) / 10000.0) * 10000.0);
                long weekly = (long)(Math.Round((110000.0 * era * ipFactor) / 5000.0) * 5000.0);
                mS.Earn(upfront, 11);

                var deal = new IpDealRecord
                {
                    Id = WorldState.AllocId(),
                    IpGameId = ipGame.myID,
                    IpName = ipName,
                    PartnerId = -2,
                    PartnerName = "全球硬件与周边联名商",
                    DealType = dealType,
                    WeeksLeft = 24,
                    WeeklyRoyalty = weekly,
                    TotalEarned = upfront
                };
                WorldState.IpDeals.Insert(0, deal);

                ipGame.ipPunkte = Mathf.Clamp(ipGame.ipPunkte + 12f, 0f, 1000f);
                OpinionEngine.Pulse(mS, "ip.brand", ipName, "", 6, 9);
                message = DealNotice("硬件/全球联名授权已签约：首付 {0} + 24 周稳定版税！", mS.GetMoney(upfront, true));
                return true;
            }
        }

        internal static void TickWeekly(mainScript mS)
        {
            if (mS == null) return;
            float era = 1f + Mathf.Clamp((mS.year - 1976) / 8f, 0f, 6.5f);

            // 1. Patent weekly royalties & cooldowns
            long totalPatRoyalty = 0L;
            for (int i = 0; i < WorldState.Patents.Count; i++)
            {
                var p = WorldState.Patents[i];
                if (p.EnforceCooldownWeeks > 0) p.EnforceCooldownWeeks--;
                if (p.ExpiresYear < mS.year) continue;

                if (p.OpenLicensing)
                {
                    // Licensees organically grow up to 14 as industry adopts your standard
                    if (p.ActiveLicensees < 14 && UnityEngine.Random.Range(0, 100) < 12)
                        p.ActiveLicensees++;
                    long wkPay = (long)(p.ActiveLicensees * 18000.0 * era);
                    p.TotalRoyalties += wkPay;
                    totalPatRoyalty += wkPay;
                }
            }
            if (totalPatRoyalty > 0L)
                mS.Earn(totalPatRoyalty, 11);

            // 2. IP Licensing & Crossover weekly royalties
            long totalDealPay = 0L;
            for (int i = 0; i < WorldState.IpDeals.Count; i++)
            {
                var d = WorldState.IpDeals[i];
                if (d.Completed) continue;
                d.WeeksLeft--;
                d.TotalEarned += d.WeeklyRoyalty;
                totalDealPay += d.WeeklyRoyalty;
                if (d.WeeksLeft <= 0)
                    d.Completed = true;
            }
            if (totalDealPay > 0L)
                mS.Earn(totalDealPay, 11);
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
