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
        private static readonly string[][][] PatentCatalog =
        {
            new[]
            {
                new[] { "低内存精灵多层卷轴机制", "卡带图块数据压缩算法" },
                new[] { "伪3D透视缩放渲染管线", "合成器多声道芯片混音协议" },
                new[] { "磁带与软盘快速校验读盘协议", "微机串口对战数据协议" },
                new[] { "街机摇杆防抖微动编码", "卡带存档电池保护电路" }
            },
            new[]
            {
                new[] { "非线性多结局叙事树", "光盘流式关卡预读取机制" },
                new[] { "多边形贴图透视校正管线", "动态光影贴图烘焙架构" },
                new[] { "局域网帧同步低延迟协议", "拨号多人房间握手协议" },
                new[] { "双摇杆震动马达反馈架构", "光盘驱动缓存队列控制" }
            },
            new[]
            {
                new[] { "无缝开放世界流加载", "物理交互破坏引擎机制" },
                new[] { "屏幕空间环境光遮蔽管线", "高动态范围光照合成" },
                new[] { "大规模分片云服务器架构", "智能自适应 NPC 行为树", "行为特征反作弊检测内核", "跨平台云存档与联机中继协议" },
                new[] { "体感控制器姿态校准", "立体声耳机虚拟环绕定位" }
            },
            new[]
            {
                new[] { "自适应叙事节奏调度", "动态物理材质破坏映射" },
                new[] { "硬件级路径追踪降噪架构", "神经超分辨率帧生成技术", "微多边形纳米级几何着色" },
                new[] { "分布式 NPC 行为推理", "语义化对话状态压缩协议" },
                new[] { "自适应线性扳机力反馈", "空间音频头部追踪定位协议" }
            }
        };
        private static readonly int[] EraYears = { 1976, 1982, 1990, 1998, 2006, 2014, 2022, 2030 };
        private static readonly double[] EraFactors = { .12, .22, .50, 1.10, 2.40, 5.00, 9.50, 15.00 };

        internal static double EraEconomyMultiplier(int year)
        {
            if (year <= EraYears[0]) return EraFactors[0];
            for (int i = 1; i < EraYears.Length; i++)
            {
                if (year > EraYears[i]) continue;
                double t = (year - EraYears[i - 1]) / (double)(EraYears[i] - EraYears[i - 1]);
                t = t * t * (3 - 2 * t);
                return EraFactors[i - 1] + (EraFactors[i] - EraFactors[i - 1]) * t;
            }
            return EraFactors[EraFactors.Length - 1];
        }

        internal static string PatentTitle(int year, PatentCategory cat, int variation)
        {
            int era = year < 1990 ? 0 : (year < 2005 ? 1 : (year < 2018 ? 2 : 3));
            string[] pool = PatentCatalog[era][(int)cat];
            return pool[variation % pool.Length];
        }

        internal static string DisplayPatentName(string name)
        {
            int suffix = name.LastIndexOf(" #", StringComparison.Ordinal);
            return suffix < 0 ? FilmAdaptationEngine.T(name) :
                FilmAdaptationEngine.T(name.Substring(0, suffix)) + name.Substring(suffix);
        }

        internal static int PatentLimit { get { return StudioDifficulty.IsHardcore ? 6 : (StudioDifficulty.Mode == 2 ? 12 : 10); } }
        internal static int IpMinimum { get { return StudioDifficulty.IsHardcore ? 140 : (StudioDifficulty.Mode == 2 ? 80 : 100); } }
        internal static int IpCooldown { get { return StudioDifficulty.IsHardcore ? 40 : (StudioDifficulty.Mode == 2 ? 12 : 24); } }
        internal static int PatentWinChance { get { return StudioDifficulty.IsHardcore ? 55 : (StudioDifficulty.Mode == 2 ? 72 : 65); } }
        internal static bool Enabled
        {
            get { return SiliconEraWorldPlugin.CfgEnablePatentsAndIp == null || SiliconEraWorldPlugin.CfgEnablePatentsAndIp.Value; }
        }

        internal static long GetPatentFilingCost(mainScript mS, PatentCategory cat)
        {
            return (long)Math.Round(EraEconomyMultiplier(mS == null ? 1976 : mS.year) * (680000L + (long)cat * 190000L)
                * (StudioDifficulty.IsHardcore ? 1.40 : (StudioDifficulty.Mode == 2 ? .85 : 1)) / 1000) * 1000;
        }

        internal static long WeeklyPatentRoyalty(int year, PatentCategory cat, int licensees)
        {
            return (long)Math.Round(EraEconomyMultiplier(year) * (680000L + (long)cat * 190000L)
                * Mathf.Clamp(licensees, 0, 5) / 120 * (StudioDifficulty.IsHardcore ? .55 : (StudioDifficulty.Mode == 2 ? 1.35 : 1)));
        }

        internal static bool CanFile(mainScript main, out string reason)
        {
            if (!OpinionEngine.CanWrite(main)) reason = "当前仅可查看。";
            else if (!Enabled) reason = "专利与 IP 商务已在配置中关闭。";
            else if (main.arrayRoomScripts == null || !Array.Exists(main.arrayRoomScripts, room => room && room.typ == 2 && room.myID >= 0))
                reason = "申报专利需要至少一间科研部。";
            else if (StudioDifficulty.IsHardcore && !HasReleasedGame(main))
                reason = "硅谷硬核需要先发售至少一款自研游戏。";
            else if (CountActivePatents(main.year) >= PatentLimit)
                reason = FilmAdaptationEngine.F("有效专利已达上限（{0} 项）。", PatentLimit);
            else reason = "";
            return reason.Length == 0;
        }

        private static bool HasReleasedGame(mainScript main)
        {
            if (main.games_ == null || main.games_.arrayGamesScripts == null) return false;
            return Array.Exists(main.games_.arrayGamesScripts, game => game && game.developerID == main.myID &&
                !game.inDevelopment && !game.typ_contractGame && !game.schublade && (game.isOnMarket || game.weeksOnMarket > 0));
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
            return FileNewPatent(mS, cat, false, out message);
        }

        internal static bool FileNewPatent(mainScript mS, PatentCategory cat, bool automated, out string message)
        {
            if (!CanFile(mS, out message)) return false;
            long cost = GetPatentFilingCost(mS, cat);
            if (mS.money < cost)
            {
                message = "研发与专利注册资金不足（需 " + mS.GetMoney(cost, true) + "）。";
                return false;
            }

            mS.Pay(cost, 12);
            string patName = PatentTitle(mS.year, cat, WorldState.Patents.Count + mS.year + mS.week) +
                " #" + (WorldState.Patents.Count + 1);
            string displayName = DisplayPatentName(patName);

            var rec = new PatentRecord
            {
                Id = WorldState.AllocId(),
                Name = patName,
                Category = cat,
                YearFiled = mS.year,
                ExpiresYear = mS.year + 12,
                OpenLicensing = true,
                ActiveLicensees = 3,
                TotalRoyalties = 0L,
                EnforceCooldownWeeks = 0
            };
            WorldState.Patents.Insert(0, rec);
            message = FilmAdaptationEngine.F("专利注册成功：《{0}》", displayName);
            if (automated) return true;

            WorldState.AddPost(new CommunityPost
            {
                Year = mS.year,
                Week = mS.week,
                Kind = PostKind.IndustryEvent,
                Author = "国际游戏专利局",
                Title = "新专利获批：《" + displayName + "》",
                Body = "工作室成功注册原创技术专利（有效期至 " + rec.ExpiresYear + " 年），可选择开放授权收取版税或独家封锁构建品质护城河。",
                Sentiment = 1,
                Upvotes = UnityEngine.Random.Range(420, 1900)
            });

            PostLeftNews(mS, "<b>游戏专利正式获批</b>\n《" + displayName + "》已通过审查（有效至 " + rec.ExpiresYear + " 年），可在行业生态中心切换授权或护城河模式！", 33);
            return true;
        }

        internal static bool EnforcePatentDispute(mainScript mS, PatentRecord pat, out string message)
        {
            message = "";
            if (!OpinionEngine.CanWrite(mS)) { message = "当前仅可查看。"; return false; }
            if (pat == null || pat.ExpiresYear < mS.year)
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

            double era = EraEconomyMultiplier(mS.year);
            bool won = UnityEngine.Random.Range(0, 100) < PatentWinChance;
            if (won)
            {
                double compensation = StudioDifficulty.IsHardcore ? .60 : (StudioDifficulty.Mode == 2 ? 1.25 : 1);
                long settlement = Math.Min(25000000L, (long)Math.Round(720000 * era * compensation * UnityEngine.Random.Range(.90f, 1.80f) / 1000) * 1000);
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
                    Body = "凭借《" + DisplayPatentName(pat.Name) + "》获赔 " + mS.GetMoney(settlement, true) + "，但不少玩家质疑「把核心玩法拿去垄断诉讼是否会阻碍行业创新？」（掉粉 -" + fanHit.ToString("N0") + "）。",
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
            OpinionEngine.Pulse(mS, won ? "patent.won" : "patent.lost", DisplayPatentName(pat.Name),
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

        internal static bool IsOwnedIp(mainScript main, gameScript game, int minimum)
        {
            return main != null && IsRootIpGame(game) && game.myID >= 0 && !game.inDevelopment &&
                !game.typ_contractGame && !game.auftragsspiel && !game.schublade &&
                game.ownerID == main.myID && game.ipPunkte >= minimum;
        }

        internal static bool CanLicense(mainScript main, gameScript game)
        {
            return IsOwnedIp(main, game, IpMinimum);
        }

        internal static List<gameScript> GetLicensableIps(mainScript main)
        {
            return GetIps(main, IpMinimum);
        }

        internal static List<gameScript> GetIps(mainScript main, int minimum)
        {
            var list = new List<gameScript>();
            if (main == null || main.games_ == null || main.games_.arrayGamesScripts == null) return list;
            foreach (var game in main.games_.arrayGamesScripts)
                if (IsOwnedIp(main, game, minimum)) list.Add(game);
            list.Sort(delegate(gameScript a, gameScript b) { int score = b.ipPunkte.CompareTo(a.ipPunkte); return score != 0 ? score : a.myID.CompareTo(b.myID); });
            return list;
        }

        internal static bool HasActiveIpDeal(int id, IpDealType type)
        {
            foreach (var deal in WorldState.IpDeals)
                if (!deal.Completed && deal.IpGameId == id && deal.DealType == type) return true;
            return false;
        }

        internal static bool CanSignIpDeal(mainScript main, gameScript game, IpDealType type, out string message)
        {
            message = "";
            if (!OpinionEngine.CanWrite(main)) message = "联机模式为只读。";
            else if (!Enabled) message = "专利与 IP 商务已在配置中关闭。";
            else if (!CanLicense(main, game)) message = FilmAdaptationEngine.F("商务合作需要自有 IP 声望 ≥ {0}。", IpMinimum);
            else if (type != IpDealType.CrossStudioCrossover && type != IpDealType.HardwareCoBrand)
                message = "请在影视改编工坊选择制片方案。";
            else if (HasActiveIpDeal(game.myID, type)) message = "该 IP 已有同类型合作正在进行中，请等待到期。";
            else
            {
                int remaining = BusinessAutoPilot.CooldownRemaining(main, game.myID);
                if (remaining > 0) message = FilmAdaptationEngine.F("此 IP 的商务合作冷却还剩 {0} 周。", remaining);
            }
            return message.Length == 0;
        }

        internal static long IpDealPay(int year, float prestige, IpDealType type, bool upfront)
        {
            double factor = .6 + Mathf.Clamp(prestige / 250f, .2f, 4f);
            bool cross = type == IpDealType.CrossStudioCrossover;
            int basePay = upfront ? (cross ? 260000 : 200000) : (cross ? 95000 : 110000);
            return (long)Math.Round(basePay * EraEconomyMultiplier(year) * factor *
                (StudioDifficulty.IsHardcore ? .55 : (StudioDifficulty.Mode == 2 ? 1.35 : 1)) / 1000) * 1000;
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
            return StartIpDeal(mS, ipGame, dealType, partner, false, out message);
        }

        internal static bool StartIpDeal(mainScript mS, gameScript ipGame, IpDealType dealType, RivalProfile partner, bool automated, out string message)
        {
            if (!CanSignIpDeal(mS, ipGame, dealType, out message)) return false;
            string ipName = !string.IsNullOrEmpty(ipGame.ipName) ? ipGame.ipName : ipGame.GetNameSimple();
            float ipFactor = 0.6f + Mathf.Clamp(ipGame.ipPunkte / 250f, 0.2f, 4.0f);

            if (dealType == IpDealType.CrossStudioCrossover)
            {
                if (partner == null) { message = "当前没有可联动的外部大厂。"; return false; }
                // Rivals with real agency reject crossover pitches if they are hostile!
                if (automated && partner.Relation < 0) return false;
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

                long upfront = IpDealPay(mS.year, ipGame.ipPunkte, dealType, true);
                long weekly = IpDealPay(mS.year, ipGame.ipPunkte, dealType, false);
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

                message = DealNotice("跨厂联动签约成功：{0}（首付 {1}）", partner.Name, mS.GetMoney(upfront, true));
                if (automated) return true;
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
                return true;
            }
            else
            {
                // Hardware & Global Merch Co-Brand
                long upfront = IpDealPay(mS.year, ipGame.ipPunkte, dealType, true);
                long weekly = IpDealPay(mS.year, ipGame.ipPunkte, dealType, false);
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
                if (!automated) OpinionEngine.Pulse(mS, "ip.brand", ipName, "", 6, 9);
                message = DealNotice("硬件/全球联名授权已签约：首付 {0} + 24 周稳定版税！", mS.GetMoney(upfront, true));
                return true;
            }
        }

        internal static void TickWeekly(mainScript mS)
        {
            if (!OpinionEngine.CanWrite(mS)) return;

            // 1. Patent weekly royalties & cooldowns
            long totalPatRoyalty = 0L;
            string openPatent = null;
            for (int i = 0; i < WorldState.Patents.Count; i++)
            {
                var p = WorldState.Patents[i];
                if (p.EnforceCooldownWeeks > 0) p.EnforceCooldownWeeks--;
                if (p.ExpiresYear < mS.year) continue;

                if (p.OpenLicensing)
                {
                    if (mS.year - p.YearFiled >= 2 && p.ActiveLicensees < 5 && UnityEngine.Random.Range(0, 100) < 4)
                        p.ActiveLicensees++;
                    long wkPay = WeeklyPatentRoyalty(mS.year, p.Category, p.ActiveLicensees);
                    p.TotalRoyalties += wkPay;
                    totalPatRoyalty += wkPay;
                    if (openPatent == null && wkPay > 0) openPatent = DisplayPatentName(p.Name);
                }
            }
            if (totalPatRoyalty > 0L)
            {
                mS.Earn(totalPatRoyalty, 11);
                StudioReputationEngine.Observe(mS, "patent.open", openPatent, 1);
            }

            FilmAdaptationEngine.TickWeekly(mS);

            // 2. IP Licensing & Crossover weekly royalties
            long totalDealPay = 0L;
            for (int i = 0; i < WorldState.IpDeals.Count; i++)
            {
                var d = WorldState.IpDeals[i];
                if (d.Completed) continue;
                d.WeeksLeft--;
                d.TotalEarned += d.WeeklyRoyalty;
                totalDealPay += d.WeeklyRoyalty;
                if (d.WeeksLeft > 0) continue;
                d.Completed = true;
                if (d.DealType != IpDealType.AnimeFilmAdaptation)
                    BusinessAutoPilot.ImposeCooldown(mS, d.IpGameId, IpCooldown);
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
