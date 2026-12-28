using System;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // System 2: Choice-Driven Dynamic Industry Random Events & Rival Autonomous Actions.
    // Gives late-game runs genuine unpredictability and strategic executive decisions.
    internal static partial class IndustryEventsEngine
    {
        private static readonly int[,] PlayerOpinion =
        {
            { 8, 13, 3 }, { 9, 3, -10 }, { 14, -11, -6 }, { 16, -13, -3 },
            { 14, -3, 10 }, { 6, 10, 4 }, { 12, 10, -12 }, { 12, 6, -3 },
            { 6, 8, 0 }, { 8, 4, 0 }, { 9, -8, 4 }, { 5, -1, 2 }
        };
        private static readonly int[,] InvestorOpinion =
        {
            { 9, 6, 5 }, { 4, -5, -11 }, { 9, 4, -7 }, { 9, -6, -3 },
            { 11, -9, 9 }, { -4, 8, 2 }, { 10, 5, 11 }, { 7, 3, 2 },
            { 3, 2, 0 }, { 5, 2, 0 }, { -2, -6, 2 }, { 7, 2, 4 }
        };
        internal static void TickWeekly(mainScript mS)
        {
            if (!OpinionEngine.CanWrite(mS)) return;
            Deliver(mS);
            bool randomEvents = SiliconEraWorldPlugin.CfgEnableRandomEvents.Value;

            // Tick pending event timers
            for (int i = 0; i < WorldState.Events.Count; i++)
            {
                var ev = WorldState.Events[i];
                if (ev.Resolved || (!randomEvents && ev.EventTypeId < ForbesRankingEngine.InterviewEvent)) continue;
                ev.WeeksRemaining--;
                if (ev.WeeksRemaining <= 0)
                {
                    ev.Resolved = true;
                    ev.ResolutionText = "因长期未表态，事件自然平息（错失战略窗口）。";
                }
            }

            // Don't flood player with more than 2 unresolved dilemmas at once
            if (!randomEvents || WorldState.CountPendingEvents() >= 2) return;

            WorldState.WeeksUntilNextEvent--;
            if (WorldState.WeeksUntilNextEvent > 0) return;

            WorldState.WeeksUntilNextEvent = UnityEngine.Random.Range(9, 15);
            SpawnRandomDilemma(mS);
        }

        internal static IndustryEventDilemma SpawnRandomDilemma(mainScript mS)
        {
            if (!OpinionEngine.CanWrite(mS)) return null;
            int type = Pick(mS);
            if (type < 0)
            {
                WorldState.WeeksUntilNextEvent = UnityEngine.Random.Range(4, 7);
                return null;
            }
            LivingWorldAndAiEngine.EnsureRivalsSeeded(mS);

            long basis = EventBase(mS.year);
            int mode = StudioDifficulty.Mode;
            long scale = Quote(basis, mode, false);
            var rival = LivingWorldAndAiEngine.PickActiveRival(mS, false);
            string rName = rival != null ? rival.Name : "头部竞争大厂";
            int rId = rival != null ? rival.PublisherId : -1;

            var ev = new IndustryEventDilemma
            {
                Id = WorldState.AllocId(),
                EventTypeId = type,
                TargetPublisherId = rId,
                TargetName = rName,
                ScaleAmount = basis,
                QuotePreset = mode,
                WeeksRemaining = 8
            };

            switch (type)
            {
                case 0:
                    ev.Title = "头部主播自来水爆红事件";
                    ev.Description = "全球顶流游戏主播在直播中疯狂安利你的代表作，全网切片播放量暴涨！公关部门请示下一步动作：";
                    ev.ChoiceAText = "顺势重金买量（-" + mS.GetMoney(scale, true) + "，全线在售热度 +18，大量增粉）";
                    ev.ChoiceBText = "发放玩家社区福利与限时折扣（小额花费，口碑与粉丝稳健上涨）" + "  −" + mS.GetMoney(ChoiceCost(ev, 1), true);
                    ev.ChoiceCText = "保持高冷不干预（零花费，自然热度小幅上升）";
                    break;
                case 1:
                    ev.Title = rName + " 发起高薪挖角突袭";
                    ev.Description = rName + " 正在重金接触你的核心制作人与架构师，试图挖走关键技术团队！";
                    ev.ChoiceAText = "发放留才期权奖金（-" + mS.GetMoney(scale, true) + "，稳住士气并提升粉丝好感）";
                    ev.ChoiceBText = "公开谴责恶意挖角并反挖对方（关系 -18，引发媒体热议）";
                    ev.ChoiceCText = "放任市场竞争（零支出，部分项目热度与口碑轻微受挫）";
                    break;
                case 2:
                    ev.Title = "反垄断与行业标准听证会";
                    ev.Description = "随着你的企业版图不断扩张，监管机构与行业协会要求你对平台抽成与跨平台互通表态：";
                    ev.ChoiceAText = "主动让利支持开放互通（-" + mS.GetMoney(scale, true) + "，全体巨头好感 +10，社区暴赞）";
                    ev.ChoiceBText = "聘请顶级游说律师硬刚到底（-" + mS.GetMoney(scale * 2L, true) + "，守住利润但掉粉）";
                    ev.ChoiceCText = "冷处理拖延听证（免费，媒体批评热度略降）";
                    break;
                case 3:
                    ev.Title = "开发版实机演示意外泄露";
                    ev.Description = "你正在研发的重点项目早期测试画面在社区疯传，玩家们围绕画质与玩法激烈争论！";
                    ev.ChoiceAText = "大方承认并借势发布开发者日志（开发中游戏热度 +20，圈粉）";
                    ev.ChoiceBText = "全网法务下架视频（-" + mS.GetMoney(scale / 2L, true) + "，压下泄露但引发玩家反感）";
                    ev.ChoiceCText = "冷处理专注打磨成品（零成本，小幅波动）";
                    break;
                case 4:
                    ev.Title = "专利流氓机构勒索诉讼";
                    ev.Description = "一家臭名昭著的空壳专利公司声称你的联机/渲染机制侵犯其陈旧专利，索要巨额和解金！";
                    ev.ChoiceAText = "联合行业大厂反诉击碎专利流氓（-" + mS.GetMoney(scale, true) + "，大厂关系 +14，粉丝盛赞）";
                    ev.ChoiceBText = "花钱消灾私下和解（-" + mS.GetMoney(scale * 2L, true) + "，立刻平息无风险）";
                    ev.ChoiceCText = "公开曝光对方敲诈行径（博弈：70% 赢得口碑大胜，30% 赔付高额罚金）";
                    break;
                case 5:
                    ev.Title = rName + " 高管在发布会上公开阴阳";
                    ev.Description = rName + " CEO 在年度峰会采访中暗示你的作品「缺乏真正突破」，引发全球玩家论坛刷屏！";
                    ev.ChoiceAText = "霸气回怼约战年度最佳（与 " + rName + " 关系 -15，全线作品热度大涨 +15）";
                    ev.ChoiceBText = "大度祝福对方新作（与 " + rName + " 关系 +12，赢得温和派玩家好评）";
                    ev.ChoiceCText = "用作品说话保持沉默（零风险，IP 声望小幅沉淀）";
                    break;
                case 6:
                    ev.Title = "全球经典怀旧复刻热潮";
                    ev.Description = "玩家社区掀起复古情怀浪潮，各大媒体纷纷盘点历代神作，你的老 IP 迎来破圈契机！";
                    ev.ChoiceAText = "举办官方周年纪念巡展（-" + mS.GetMoney(scale, true) + "，旗下旗舰 IP 声望 +40，大幅涨粉）";
                    ev.ChoiceBText = "发布免费高清壁纸与原声辑（免费，小幅提升粉丝与 IP 声望）";
                    ev.ChoiceCText = "顺势推出高价情怀周边（+" + mS.GetMoney(Quote(basis, mode, true), true) + "，但遭到硬核玩家吐槽掉粉）";
                    break;
                case 7:
                    ev.Title = "独立游戏联盟邀请联合主办展会";
                    ev.Description = "多家独立工作室希望你出资冠名「硅谷独立游戏节」，以此对抗传统大厂垄断声量：";
                    ev.ChoiceAText = "慷慨赞助冠名展会（-" + mS.GetMoney(scale, true) + "，独立阵营好感 +18，大量增粉）";
                    ev.ChoiceBText = "仅以媒体合作伙伴名义出席（低成本，小幅增粉）" + "  −" + mS.GetMoney(ChoiceCost(ev, 1), true);
                    ev.ChoiceCText = "拒绝邀请专注自家大作（无花销，独立派好感 -8）";
                    break;
                default:
                    FillEarly(mS, ev);
                    break;
            }

            WorldState.AddEvent(ev);
            WorldState.AddPost(new CommunityPost
            {
                Year = mS.year,
                Week = mS.week,
                Kind = PostKind.IndustryEvent,
                Author = "行业突发快讯",
                Title = "【待决策】" + ev.Title,
                Body = ev.Description + "（按 Ctrl+Shift+W 前往「动态事件中心」做出战略抉择）",
                Sentiment = 0,
                Upvotes = UnityEngine.Random.Range(900, 4200)
            });
            PatentAndIpEngine.PostLeftNews(mS, "<b>行业突发事件（待决策）</b>\n" + ev.Title + "\n按 Ctrl+Shift+W 打开「行业生态中心」选择应对方案！", 34);
            WorldAlertHud.ShowToast(
                "【行业突发事件】" + ev.Title,
                "点击此处立即进入「动态事件中心」做出战略抉择（剩余 " + ev.WeeksRemaining + " 周）",
                3, 2);
            return ev;
        }

        internal static string ResolveDilemma(mainScript mS, IndustryEventDilemma ev, int choiceIdx)
        {
            if (!OpinionEngine.CanWrite(mS)) return SplitLedger.T("当前仅可查看。");
            if (ev != null && ev.EventTypeId >= 2002) return DeepEvents.Resolve(mS, ev, choiceIdx);
            if (ev != null && ev.EventTypeId == ForbesRankingEngine.InterviewEvent)
                return ForbesInterview(mS, ev, choiceIdx);
            if (mS == null || ev == null || ev.Resolved) return "该事件已处理。";
            if (ev.EventTypeId < 0 || ev.EventTypeId > 11 || choiceIdx < 0 || choiceIdx > 2) return "";
            long cost = ChoiceCost(ev, choiceIdx);
            if (cost > 0 && mS.money < cost) return SplitLedger.T("现金不足，请选择其他方案。");
            if (cost > 0) mS.Pay(cost, ev.EventTypeId == 0 || ev.EventTypeId >= 6 ? 11 : 12);
            ev.Resolved = true;
            bool injunction = false;

            long s = Quote(ev.ScaleAmount, ev.QuotePreset, false);
            int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
            int bigFans = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.04f) + 1800, 1800, 45000);
            int smallFans = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.015f) + 600, 600, 14000);

            RivalProfile target = null;
            if (ev.TargetPublisherId >= 0) WorldState.Rivals.TryGetValue(ev.TargetPublisherId, out target);

            string summary = "";
            switch (ev.EventTypeId)
            {
                case 0: // Viral streamer
                    if (choiceIdx == 0)
                    {
                        BoostPlayerGamesHype(mS, 18f, false);
                        PatentAndIpEngine.SafeAddFans(mS, bigFans, -1);
                        summary = "重金顺势推广引爆全网！在售作品热度 +18，新增粉丝 +" + bigFans.ToString("N0") + "。";
                    }
                    else if (choiceIdx == 1)
                    {
                        BoostPlayerGamesHype(mS, 9f, false);
                        PatentAndIpEngine.SafeAddFans(mS, smallFans, -1);
                        summary = "社区福利收获一致好评！热度 +9，新增粉丝 +" + smallFans.ToString("N0") + "。";
                    }
                    else
                    {
                        BoostPlayerGamesHype(mS, 4f, false);
                        summary = "零成本坐享自然流量，在售作品热度 +4。";
                    }
                    break;

                case 1: // Poaching raid
                    if (choiceIdx == 0)
                    {
                        PatentAndIpEngine.SafeAddFans(mS, smallFans, -1);
                        summary = "留才奖金稳住全员军心，业内盛赞工作室待遇（粉丝 +" + smallFans.ToString("N0") + "）。";
                    }
                    else if (choiceIdx == 1)
                    {
                        if (target != null) LivingWorldAndAiEngine.ShiftRelation(target, -18, "人才挖角战全面升级");
                        BoostPlayerGamesHype(mS, 8f, true);
                        summary = "高调反击 " + ev.TargetName + " 登上热搜，双方关系 -18，在研新作热度 +8！";
                    }
                    else
                    {
                        PatentAndIpEngine.SafeAddFans(mS, -smallFans / 2, -1);
                        summary = "核心骨干流失风波引发担忧，粉丝轻微流失 -" + (smallFans / 2).ToString("N0") + "。";
                    }
                    break;

                case 2: // Antitrust
                    if (choiceIdx == 0)
                    {
                        LivingWorldAndAiEngine.ShiftAllRivals(+10);
                        PatentAndIpEngine.SafeAddFans(mS, bigFans, -1);
                        summary = "主动倡导开放生态赢得监管与玩家一致赞誉（全体大厂关系 +10，粉丝 +" + bigFans.ToString("N0") + "）！";
                    }
                    else if (choiceIdx == 1)
                    {
                        PatentAndIpEngine.SafeAddFans(mS, -smallFans, -1);
                        summary = "律所成功驳回限制条款，但强硬姿态引发玩家争议（掉粉 -" + smallFans.ToString("N0") + "）。";
                    }
                    else
                    {
                        BoostPlayerGamesHype(mS, -5f, false);
                        summary = "冷处理引发媒体质疑，在售作品热度小幅回落 -5。";
                    }
                    break;

                case 3: // Leak
                    if (choiceIdx == 0)
                    {
                        BoostPlayerGamesHype(mS, 20f, true);
                        PatentAndIpEngine.SafeAddFans(mS, smallFans, -1);
                        summary = "坦诚公布开发日志化危为机！开发中项目热度 +20，粉丝 +" + smallFans.ToString("N0") + "！";
                    }
                    else if (choiceIdx == 1)
                    {
                        PatentAndIpEngine.SafeAddFans(mS, -smallFans, -1);
                        summary = "全网法务下架引发社区逆反情绪，掉粉 -" + smallFans.ToString("N0") + "。";
                    }
                    else
                    {
                        BoostPlayerGamesHype(mS, 4f, true);
                        summary = "保持沉默专注开发，泄露反而带来些许讨论度（热度 +4）。";
                    }
                    break;

                case 4: // Patent troll
                    if (choiceIdx == 0)
                    {
                        LivingWorldAndAiEngine.ShiftAllRivals(+14);
                        PatentAndIpEngine.SafeAddFans(mS, bigFans, -1);
                        summary = "联手各大厂彻底击溃专利流氓！全行业关系 +14，粉丝 +" + bigFans.ToString("N0") + "！";
                    }
                    else if (choiceIdx == 1)
                    {
                        summary = "破财消灾迅速结案，开发节奏未受干扰。";
                    }
                    else
                    {
                        if (UnityEngine.Random.Range(0, 100) < 70)
                        {
                            PatentAndIpEngine.SafeAddFans(mS, bigFans, -1);
                            summary = "舆论声浪迫使专利流氓主动撤诉！零成本大获全胜，粉丝 +" + bigFans.ToString("N0") + "！";
                        }
                        else
                        {
                            injunction = true;
                            long fine = s * 3L;
                            mS.Pay(fine, 12);
                            summary = "法院判处临时禁令并赔偿 " + mS.GetMoney(fine, true) + "，舆论博弈失利。";
                        }
                    }
                    break;

                case 5: // Rival CEO taunt
                    if (choiceIdx == 0)
                    {
                        if (target != null) LivingWorldAndAiEngine.ShiftRelation(target, -15, "与玩家隔空宣战");
                        BoostPlayerGamesHype(mS, 15f, true);
                        BoostPlayerGamesHype(mS, 12f, false);
                        summary = "霸气回怼引爆主机/厂商大战热搜！与 " + ev.TargetName + " 关系 -15，全线作品热度飙升！";
                    }
                    else if (choiceIdx == 1)
                    {
                        if (target != null) LivingWorldAndAiEngine.ShiftRelation(target, +12, "认可玩家的行业格局");
                        PatentAndIpEngine.SafeAddFans(mS, smallFans, -1);
                        summary = "高情商回应赢得业界尊重，与 " + ev.TargetName + " 关系 +12，粉丝 +" + smallFans.ToString("N0") + "。";
                    }
                    else
                    {
                        BoostTopPlayerIp(mS, 15f);
                        summary = "用作品实力说话，旗舰 IP 声望稳步提升 +15。";
                    }
                    break;

                case 6: // Retro boom
                    if (choiceIdx == 0)
                    {
                        BoostClassicIp(mS, 40f);
                        PatentAndIpEngine.SafeAddFans(mS, bigFans, -1);
                        summary = "周年纪念巡展大获成功！旗舰 IP 声望 +40，粉丝 +" + bigFans.ToString("N0") + "！";
                    }
                    else if (choiceIdx == 1)
                    {
                        BoostClassicIp(mS, 14f);
                        PatentAndIpEngine.SafeAddFans(mS, smallFans / 2, -1);
                        summary = "免费纪念数字特典暖心圈粉，IP 声望 +14，粉丝 +" + (smallFans / 2).ToString("N0") + "。";
                    }
                    else
                    {
                        s = Quote(ev.ScaleAmount, ev.QuotePreset, true);
                        mS.Earn(s, 11);
                        PatentAndIpEngine.SafeAddFans(mS, -smallFans, -1);
                        summary = "高价情怀周边大赚 " + mS.GetMoney(s, true) + "，但遭到硬核玩家吐槽（掉粉 -" + smallFans.ToString("N0") + "）。";
                    }
                    break;

                case 7: // Indie showcase
                    if (choiceIdx == 0)
                    {
                        LivingWorldAndAiEngine.ShiftArchetypeRelation(RivalArchetype.IndiePurist, +18);
                        PatentAndIpEngine.SafeAddFans(mS, bigFans, -1);
                        summary = "赞助独立游戏节收获极佳行业口碑！独立阵营关系 +18，粉丝 +" + bigFans.ToString("N0") + "！";
                    }
                    else if (choiceIdx == 1)
                    {
                        PatentAndIpEngine.SafeAddFans(mS, smallFans, -1);
                        summary = "作为媒体伙伴低调亮相，稳健收获粉丝 +" + smallFans.ToString("N0") + "。";
                    }
                    else
                    {
                        LivingWorldAndAiEngine.ShiftArchetypeRelation(RivalArchetype.IndiePurist, -8);
                        summary = "婉拒展会专注自家研发（独立阵营好感 -8）。";
                    }
                    break;
                default:
                    summary = ResolveStartup(mS, ev, choiceIdx);
                    break;
            }

            ev.ResolutionText = summary;
            int type = ev.EventTypeId;
            string subject = type >= 8 ? mS.GetCompanyName() : type == 0 ? OpinionEngine.FeaturedGame(mS) :
                OpinionEngine.RivalName(ev.TargetPublisherId, ev.TargetPublisherId >= 0 ? ev.TargetName : "");
            OpinionEngine.Pulse(mS, "event." + type + "." + (injunction ? 3 : choiceIdx), subject, "",
                injunction ? -15 : PlayerOpinion[type, choiceIdx], injunction ? -19 : InvestorOpinion[type, choiceIdx]);
            WorldState.AddPost(new CommunityPost
            {
                Year = mS.year,
                Week = mS.week,
                Kind = PostKind.IndustryEvent,
                Author = "决策结果快报",
                Title = "【已执行】" + ev.Title,
                Body = summary,
                Sentiment = injunction ? -1 : Math.Sign(PlayerOpinion[type, choiceIdx]),
                Upvotes = UnityEngine.Random.Range(600, 3500)
            });
            return summary;
        }

        private static string ForbesInterview(mainScript main, IndustryEventDilemma ev, int option)
        {
            if (!OpinionEngine.CanWrite(main) || ev.Resolved || option < 0 || option > 1) return ev.ResolutionText;
            ev.Resolved = true;
            if (option == 0)
            {
                BoostPlayerGamesHype(main, 10f, false);
                PatentAndIpEngine.SafeAddFans(main, 3000, -1);
                ev.ResolutionText = SplitLedger.T("封面专访带来 +10 在售热度和 3,000 名新粉丝。");
            }
            else
            {
                if (main.arrayCharacters != null)
                    foreach (GameObject obj in main.arrayCharacters)
                    {
                        if (!obj) continue;
                        var employee = obj.GetComponent<characterScript>();
                        if (employee != null) employee.AddMotivation(12f);
                    }
                ev.ResolutionText = SplitLedger.T("研发团队获得 +12 士气。");
            }
            PatentAndIpEngine.PostLeftNews(main, ev.ResolutionText, 34);
            return ev.ResolutionText;
        }

        private static void BoostPlayerGamesHype(mainScript mS, float delta, bool inDev)
        {
            if (mS == null || mS.games_ == null || mS.games_.arrayGamesScripts == null) return;
            var arr = mS.games_.arrayGamesScripts;
            for (int i = 0; i < arr.Length; i++)
            {
                var g = arr[i];
                if (g == null || g.developerID != mS.myID || g.typ_contractGame) continue;
                if (inDev && g.inDevelopment) g.AddHype(delta);
                else if (!inDev && g.isOnMarket) g.AddHype(delta);
            }
        }

        private static void BoostClassicIp(mainScript main, float delta)
        {
            if (main.games_ == null || main.games_.arrayGamesScripts == null) return;
            gameScript best = null;
            foreach (gameScript game in main.games_.arrayGamesScripts)
            {
                if (!PatentAndIpEngine.IsRootIpGame(game) || game.ownerID != main.myID || game.inDevelopment || game.schublade ||
                    game.typ_contractGame || game.auftragsspiel || game.ipPunkte < 80 || game.date_year < 1976 ||
                    main.year - game.date_year < 5 || (!game.isOnMarket && game.weeksOnMarket <= 0)) continue;
                if (best == null || game.ipPunkte > best.ipPunkte) best = game;
            }
            if (best != null) best.ipPunkte = Mathf.Clamp(best.ipPunkte + delta, 0f, 1000f);
        }

        private static void BoostTopPlayerIp(mainScript mS, float delta)
        {
            if (mS == null || mS.games_ == null || mS.games_.arrayGamesScripts == null) return;
            gameScript best = null;
            var arr = mS.games_.arrayGamesScripts;
            for (int i = 0; i < arr.Length; i++)
            {
                var g = arr[i];
                if (!PatentAndIpEngine.IsRootIpGame(g) || g.ownerID != mS.myID || g.inDevelopment) continue;
                if (best == null || g.ipPunkte > best.ipPunkte) best = g;
            }
            if (best != null)
                best.ipPunkte = Mathf.Clamp(best.ipPunkte + delta, 0f, 1000f);
        }
    }
}


