using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // System 3: Living Rival Studios (distinct personalities, tastes, relations & agendas),
    // Live Player Community & Press Reviews on both Player AND Rival launches,
    // plus optional async OpenAI-compatible / Ollama local LLM integration (BYOK in F1).
    internal static class LivingWorldAndAiEngine
    {
        private static readonly object _llmQueueLock = new object();
        private static readonly Queue<CommunityPost> _pendingLlmPosts = new Queue<CommunityPost>();
        private static int _activeLlmRequests;

        internal static void DrainLlmQueue()
        {
            lock (_llmQueueLock)
            {
                while (_pendingLlmPosts.Count > 0)
                    WorldState.AddPost(_pendingLlmPosts.Dequeue());
            }
        }

        internal static void EnsureRivalsSeeded(mainScript mS)
        {
            if (mS == null || mS.arrayPublisherScripts == null) return;
            var pubs = mS.arrayPublisherScripts;

            // Keep top unlocked non-player, non-subsidiary publishers tracked as living rivals
            int tracked = WorldState.Rivals.Count;
            for (int i = 0; i < pubs.Length && tracked < 20; i++)
            {
                var p = pubs[i];
                if (p == null || !p.isUnlocked || p.isPlayer || p.myID == mS.myID) continue;
                if (p.IsMyTochterfirma() || p.tf_geschlossen) continue;
                if (WorldState.Rivals.ContainsKey(p.myID)) continue;

                // Prioritize iconic majors & console/large publishers first
                bool iconic = p.ownPlatform || p.firmenwert >= 1500000L || p.myID <= 35 || p.myID == 71 || p.myID == 141 || p.myID == 191 || p.myID == 197 || p.myID == 262;
                if (!iconic) continue;

                var arc = ClassifyArchetype(p);
                WorldState.Rivals[p.myID] = new RivalProfile
                {
                    PublisherId = p.myID,
                    Name = p.GetName(),
                    Archetype = arc,
                    Relation = UnityEngine.Random.Range(-10, 16),
                    Agenda = DefaultAgendaFor(arc),
                    LastActionWeek = 0
                };
                tracked++;
            }

            // Refresh localized names on existing profiles
            for (int i = 0; i < pubs.Length; i++)
            {
                var p = pubs[i];
                if (p == null) continue;
                RivalProfile rp;
                if (WorldState.Rivals.TryGetValue(p.myID, out rp))
                {
                    if (p.IsMyTochterfirma() || p.tf_geschlossen)
                    {
                        WorldState.Rivals.Remove(p.myID);
                        continue;
                    }
                    string nm = p.GetName();
                    if (!string.IsNullOrEmpty(nm)) rp.Name = nm;
                }
            }
        }

        private static RivalArchetype ClassifyArchetype(publisherScript p)
        {
            if (p.ownPlatform || p.myID == 16 || p.myID == 18 || p.myID == 25 || p.myID == 191 || p.myID == 197)
                return RivalArchetype.HardwareWarlord;
            if (p.myID == 5 || p.myID == 30 || p.myID == 100)
                return RivalArchetype.PrestigeAuteur;
            if (p.myID == 2 || p.myID == 6 || p.myID == 71)
                return RivalArchetype.LiveServiceMogul;
            int h = Math.Abs(p.myID) % 5;
            return (RivalArchetype)h;
        }

        private static string DefaultAgendaFor(RivalArchetype arc)
        {
            switch (arc)
            {
                case RivalArchetype.PrestigeAuteur: return "追求 90+ 媒体神作，鄙视换皮快餐";
                case RivalArchetype.BlockbusterTitan: return "抢占 3A 畅销榜份额，压制新兴对手";
                case RivalArchetype.HardwareWarlord: return "捍卫平台独占护城河与硬件装机量";
                case RivalArchetype.LiveServiceMogul: return "扩张在线服务与跨媒体商业版图";
                default: return "坚守创意与玩家口碑，警惕大厂垄断";
            }
        }

        internal static string ArchetypeName(RivalArchetype arc)
        {
            switch (arc)
            {
                case RivalArchetype.PrestigeAuteur: return "匠心口碑派";
                case RivalArchetype.BlockbusterTitan: return "3A 商业巨头";
                case RivalArchetype.HardwareWarlord: return "平台霸权派";
                case RivalArchetype.LiveServiceMogul: return "长线运营大亨";
                default: return "独立硬核派";
            }
        }

        internal static RivalProfile PickActiveRival(mainScript mS, bool preferFriendly)
        {
            EnsureRivalsSeeded(mS);
            RivalProfile best = null;
            int idx = 0;
            int skip = UnityEngine.Random.Range(0, Math.Max(1, WorldState.Rivals.Count));
            foreach (var kv in WorldState.Rivals)
            {
                var r = kv.Value;
                if (best == null) best = r;
                if (preferFriendly && r.Relation > best.Relation) best = r;
                else if (!preferFriendly && idx == skip) { best = r; break; }
                idx++;
            }
            return best;
        }

        internal static void ShiftRelation(RivalProfile r, int delta, string newAgenda)
        {
            if (r == null) return;
            r.Relation = Mathf.Clamp(r.Relation + delta, -100, 100);
            if (!string.IsNullOrEmpty(newAgenda))
                r.Agenda = newAgenda;
        }

        internal static void ShiftAllRivals(int delta)
        {
            foreach (var kv in WorldState.Rivals)
                kv.Value.Relation = Mathf.Clamp(kv.Value.Relation + delta, -100, 100);
        }

        internal static void ShiftArchetypeRelation(RivalArchetype arc, int delta)
        {
            foreach (var kv in WorldState.Rivals)
                if (kv.Value.Archetype == arc)
                    kv.Value.Relation = Mathf.Clamp(kv.Value.Relation + delta, -100, 100);
        }

        // Player executive diplomacy actions in Tab 2
        internal static string SendDiplomaticAction(mainScript mS, RivalProfile r, bool friendly)
        {
            if (mS == null || r == null) return "操作无效。";
            int nowWeek = mS.year * 52 + mS.week;
            if (nowWeek - r.LastActionWeek < 6)
                return "外交冷却中（需间隔 6 周）。";
            r.LastActionWeek = nowWeek;

            if (friendly)
            {
                long gift = 150000L * (long)Math.Max(1, (mS.year - 1970) / 8);
                if (mS.money < gift) return "行业峰会交流经费不足（需 " + mS.GetMoney(gift, true) + "）。";
                mS.Pay(gift, 11);
                ShiftRelation(r, +14, "考虑与玩家探索跨厂合作或技术互换");
                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.RivalReaction,
                    Author = r.Name + " 公关部",
                    Title = r.Name + " 积极回应高层互访",
                    Body = "「我们很欣赏贵司近期在行业内的格局，期待未来在 IP 联动或标准共建上展开对话。」（关系 +14）",
                    Sentiment = 1,
                    Upvotes = UnityEngine.Random.Range(450, 1800)
                });
                return "已向 " + r.Name + " 释放友好信号（关系 +14，当前 " + r.Relation + "）。";
            }
            else
            {
                ShiftRelation(r, -18, "视玩家为头号宿敌，筹备针锋相对的反击新作");
                int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
                int hypeFans = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.015f) + 600, 600, 12000);
                mS.AddFans(hypeFans, -1);
                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.RivalReaction,
                    Author = r.Name + " CEO",
                    Title = "火药味十足！玩家工作室公开叫板 " + r.Name,
                    Body = r.Name + " 强硬回击：「既然你们想在正面战场一决高下，那就拿下一款作品的销量和评分说话！」（关系 -18，引发关注粉丝 +" + hypeFans.ToString("N0") + "）",
                    Sentiment = 0,
                    Upvotes = UnityEngine.Random.Range(1500, 6400)
                });
                return "已公开向 " + r.Name + " 发起行业叫板（关系 -18，全网围观粉丝 +" + hypeFans.ToString("N0") + "）！";
            }
        }

        // Weekly living-world pulse: tick active sales blitzes, trigger hostile rival blitzes (or quality counter-crush!), and friendly ally shoutouts!
        internal static void TickWeekly(mainScript mS)
        {
            if (mS == null || !SiliconEraWorldPlugin.CfgEnableLivingWorld.Value) return;
            EnsureRivalsSeeded(mS);
            DrainLlmQueue();
            TickActiveBlitzes(mS);

            // Every ~10 weeks, let an opinionated rival make an autonomous move based on their relation!
            if ((mS.week + mS.year * 7) % 10 != 0) return;

            RivalProfile extreme = null;
            foreach (var kv in WorldState.Rivals)
            {
                var r = kv.Value;
                if (r.Relation <= -30 || r.Relation >= 45)
                {
                    if (extreme == null || Math.Abs(r.Relation) > Math.Abs(extreme.Relation))
                        extreme = r;
                }
            }
            if (extreme == null) return;

            if (extreme.Relation <= -30)
            {
                TriggerRivalBlitz(mS, extreme, null, -1);
            }
            else if (extreme.Relation >= 45)
            {
                // Friendly ally sends industry endorsement
                int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
                int gain = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.015f) + 800, 800, 15000);
                mS.AddFans(gain, -1);
                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.RivalReaction,
                    Author = extreme.Name + "（友好盟友）",
                    Title = extreme.Name + " 制作人公开力荐你的工作室",
                    Body = "在年度开发者访谈中，" + extreme.Name + " 团队点名赞扬贵司的技术实力与诚意，为你带来跨圈层新粉丝 +" + gain.ToString("N0") + "！",
                    Sentiment = 1,
                    Upvotes = UnityEngine.Random.Range(1100, 4800)
                });
                WorldAlertHud.ShowToast(
                    "【盟友力荐】" + extreme.Name + " 公开赞扬你的工作室！",
                    "跨圈层引流新增粉丝 +" + gain.ToString("N0") + " · 点击查看大厂关系",
                    2, 1);
            }
        }

        internal static void TickActiveBlitzes(mainScript mS)
        {
            for (int i = WorldState.ActiveBlitzes.Count - 1; i >= 0; i--)
            {
                var b = WorldState.ActiveBlitzes[i];
                b.WeeksLeft--;
                if (b.WeeksLeft <= 0)
                {
                    WorldState.AddPost(new CommunityPost
                    {
                        Year = mS.year,
                        Week = mS.week,
                        Kind = PostKind.RivalReaction,
                        Author = "市场战报汇总",
                        Title = b.IsCounterCrushed
                            ? ("【狙击反杀落幕】《" + b.GameName + "》圆满收官")
                            : ("【竞品狙击结束】" + b.RivalName + " 撤回对《" + b.GameName + "》的压制投放"),
                        Body = b.IsCounterCrushed
                            ? ("持续 8 周的口碑自来水热潮暂告一段落，《" + b.GameName + "》在这场与 " + b.RivalName + " 的正面交锋中大获全胜。")
                            : (b.RivalName + " 结束了对《" + b.GameName + "》为期 8 周的广告压制，销量走势恢复正常。"),
                        Sentiment = b.IsCounterCrushed ? 1 : 0,
                        Upvotes = UnityEngine.Random.Range(600, 2600)
                    });
                    WorldState.ActiveBlitzes.RemoveAt(i);
                }
            }
        }

        // v1.1.1: Upgraded Rival Sales Blitz with REAL weekly sales multiplier (-22%..-32%),
        // Quality Counter-Crush (+22%..+35% surge if your review score beats rival bar by >= 4!),
        // vanilla LeftNews headline broadcast, AND floating HUD toast!
        internal static ActiveBlitzRecord TriggerRivalBlitz(mainScript mS, RivalProfile rival, gameScript explicitTarget, int forcedRivalBar)
        {
            if (mS == null || rival == null) return null;

            gameScript target = explicitTarget;
            if (target == null && mS.games_ != null && mS.games_.arrayGamesScripts != null)
            {
                var arr = mS.games_.arrayGamesScripts;
                for (int i = 0; i < arr.Length; i++)
                {
                    var g = arr[i];
                    if (g == null || g.developerID != mS.myID || !g.isOnMarket || g.inDevelopment || g.typ_contractGame) continue;
                    if (WorldState.GetActiveBlitzForGame(g.myID) != null) continue;
                    if (target == null || g.sellsPerWeek[0] > target.sellsPerWeek[0])
                        target = g;
                }
            }

            if (target == null)
            {
                // No eligible on-market player game: still post a hostile warning headline
                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.RivalReaction,
                    Author = rival.Name + "（宿敌敌视）",
                    Title = rival.Name + " 放话将在下个档期全面狙击你",
                    Body = "因双方关系恶化（" + rival.Relation + "），" + rival.Name + " 正在紧盯你的下一款在研新作，准备发动重金对冲宣发！",
                    Sentiment = -1,
                    Upvotes = UnityEngine.Random.Range(700, 2900)
                });
                return null;
            }

            string gName = target.GetNameSimple();
            int playerScore = target.reviewTotal;
            int rivalBar = forcedRivalBar > 0 ? forcedRivalBar : ComputeRivalQualityBar(rival);
            bool counterCrush = playerScore >= (rivalBar + 4);

            float mult;
            if (counterCrush)
            {
                mult = Mathf.Clamp(1.22f + (playerScore - rivalBar - 4) * 0.015f, 1.22f, 1.35f);
            }
            else
            {
                int gap = Math.Max(0, rivalBar - playerScore);
                mult = Mathf.Clamp(0.78f - gap * 0.006f, 0.68f, 0.78f);
            }

            var rec = new ActiveBlitzRecord
            {
                Id = WorldState.AllocId(),
                GameId = target.myID,
                GameName = gName,
                RivalId = rival.PublisherId,
                RivalName = rival.Name,
                RivalQualityBar = rivalBar,
                PlayerScore = playerScore,
                WeeksLeft = 8,
                IsCounterCrushed = counterCrush,
                SalesMultiplier = mult
            };
            WorldState.ActiveBlitzes.Insert(0, rec);

            if (counterCrush)
            {
                int pct = Mathf.RoundToInt((mult - 1f) * 100f);
                target.AddHype(15f);
                int totalFans = mS.genres_ != null ? mS.genres_.GetAmountFans() : 0;
                int bonusFans = Mathf.Clamp(Mathf.RoundToInt(totalFans * 0.02f) + 1200, 1200, 18000);
                PatentAndIpEngine.SafeAddFans(mS, bonusFans, target.maingenre);
                ShiftRelation(rival, -6, "狙击《" + gName + "》惨遭口碑反杀，营销部震荡");

                PatentAndIpEngine.PostLeftNews(mS,
                    "<b>【口碑反杀】《" + gName + "》击溃 " + rival.Name + " 的狙击！</b>\n"
                    + rival.Name + " 发动重金狙击（标杆 " + rivalBar + "%），反被你 " + playerScore
                    + "% 的硬核品质引爆全网自来水！未来 8 周周销量 +" + pct + "%，热度 +15，新增粉丝 +" + bonusFans.ToString("N0") + "！", 33);

                WorldAlertHud.ShowToast(
                    "【口碑反杀】《" + gName + "》碾压 " + rival.Name + " 狙击！",
                    "评分 " + playerScore + "% 完胜对手 " + rivalBar + "% · 未来 8 周销量 +" + pct + "%（热度 +15）· 点击查看",
                    2, 1);

                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.RivalReaction,
                    Author = "全网口碑反杀战报",
                    Title = "【反向带货】" + rival.Name + " 狙击《" + gName + "》惨遭打脸！",
                    Body = rival.Name + " 斥巨资同期对冲宣发（标杆 " + rivalBar + "%），但玩家们一对比《" + gName + "》" + playerScore
                        + "% 的过硬品质后彻底倒戈！未来 8 周周销量暴涨 +" + pct + "%，热度 +15，粉丝 +" + bonusFans.ToString("N0") + "！",
                    Sentiment = 1,
                    Upvotes = UnityEngine.Random.Range(4200, 16500)
                });
            }
            else
            {
                int dropPct = Mathf.RoundToInt((1f - mult) * 100f);
                target.AddHype(-12f);

                PatentAndIpEngine.PostLeftNews(mS,
                    "<b>【宿敌狙击】" + rival.Name + " 正在狙击你的《" + gName + "》！</b>\n"
                    + "因双方交恶（" + rival.Relation + "），" + rival.Name + " 发动精准竞品降价与买量压制（标杆 " + rivalBar
                    + "% vs 你的 " + playerScore + "%），未来 8 周周销量将受压 -" + dropPct + "%，热度 -12！", 34);

                WorldAlertHud.ShowToast(
                    "【宿敌狙击】" + rival.Name + " 正在狙击你的《" + gName + "》！",
                    "未来 8 周周销量受压 -" + dropPct + "%（热度 -12）· 品质高于对手 4 分可触发口碑反杀！点击查看",
                    2, 3);

                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.RivalReaction,
                    Author = rival.Name + "（宿敌狙击）",
                    Title = "【宿敌狙击】" + rival.Name + " 正在狙击你的《" + gName + "》！",
                    Body = "因双方关系恶化（" + rival.Relation + "），" + rival.Name + " 联合竞品重金投放压制广告并开启限时骨折（标杆 " + rivalBar
                        + "% vs 你的 " + playerScore + "%），导致《" + gName + "》未来 8 周周销量大幅承压 -" + dropPct + "%，热度 -12！",
                    Sentiment = -1,
                    Upvotes = UnityEngine.Random.Range(1600, 6800)
                });
            }

            return rec;
        }

        private static int ComputeRivalQualityBar(RivalProfile rival)
        {
            switch (rival.Archetype)
            {
                case RivalArchetype.PrestigeAuteur: return UnityEngine.Random.Range(78, 88);
                case RivalArchetype.BlockbusterTitan: return UnityEngine.Random.Range(75, 85);
                case RivalArchetype.HardwareWarlord: return UnityEngine.Random.Range(74, 84);
                default: return UnityEngine.Random.Range(71, 82);
            }
        }

        // Hooked onto gameScript.SetOnMarket() for BOTH Player AND Major Rival launches!
        internal static void OnGameReleased(gameScript g)
        {
            if (g == null || g.mS_ == null || !SiliconEraWorldPlugin.CfgEnableLivingWorld.Value) return;
            var mS = g.mS_;
            EnsureRivalsSeeded(mS);

            bool isPlayer = (g.developerID == mS.myID || g.ownerID == mS.myID);
            if (isPlayer)
            {
                if (g.typ_contractGame) return;
                HandlePlayerLaunch(mS, g);
            }
            else
            {
                HandleRivalLaunch(mS, g);
            }
        }

        private static void HandlePlayerLaunch(mainScript mS, gameScript g)
        {
            string gName = g.GetNameSimple();
            int score = g.reviewTotal;
            float hype = g.hype;

            // 1. Offline Press Verdict (instant, zero latency)
            string pressTitle;
            string pressBody;
            int pressSent;
            if (score >= 90)
            {
                pressTitle = "【殿堂神作 " + score + "/100】《" + gName + "》重新定义行业标杆！";
                pressBody = "权威媒体一致给出超高评价：核心玩法、视听表现与完成度无懈可击，将成为年度最佳游戏的最强争夺者。";
                pressSent = 1;
            }
            else if (score >= 78)
            {
                pressTitle = "【精品力作 " + score + "/100】《" + gName + "》扎实精彩，诚意满满";
                pressBody = "整体水准远超行业平均线，虽在细节打磨上偶有瑕疵，但依然值得核心玩家第一时间入手。";
                pressSent = 1;
            }
            else if (score >= 62)
            {
                pressTitle = "【褒贬不一 " + score + "/100】《" + gName + "》优缺点同样鲜明";
                pressBody = hype >= 70f
                    ? "发售前铺天盖地的宣传拉高了期待值，但成品表现平庸，不少首发玩家表示「名不副实」。"
                    : "属于中规中矩的商业作品，适合粉丝向体验，但距离真正的突破还有明显距离。";
                pressSent = 0;
            }
            else
            {
                pressTitle = "【口碑翻车 " + score + "/100】《" + gName + "》令人失望的半成品";
                pressBody = "糟糕的品质与体验引爆全网差评，玩家社区纷纷呼吁「不要再盲目预购」！";
                pressSent = -1;
            }

            WorldState.AddPost(new CommunityPost
            {
                Year = mS.year,
                Week = mS.week,
                Kind = PostKind.PressReview,
                Author = "硅谷游戏评鉴团 (Press)",
                Title = pressTitle,
                Body = pressBody,
                Sentiment = pressSent,
                Upvotes = UnityEngine.Random.Range(1200, 9500)
            });

            // 2. Rival Studios genuinely judge & react according to their personality!
            int reacted = 0;
            foreach (var kv in WorldState.Rivals)
            {
                var r = kv.Value;
                if (reacted >= 2) break;
                if (UnityEngine.Random.Range(0, 100) > 45 && reacted > 0) continue;

                string quote = "";
                int relDelta = 0;
                int sent = 0;

                switch (r.Archetype)
                {
                    case RivalArchetype.PrestigeAuteur:
                        if (score >= 86)
                        {
                            quote = "「必须承认，《" + gName + "》的 " + score + " 分实至名归。这样的对手逼着我们必须把下一代作品做得更极致。」";
                            relDelta = +6; sent = 1;
                            r.Agenda = "受《" + gName + "》刺激，全力打磨下一部高分神作";
                        }
                        else if (score < 68)
                        {
                            quote = "「靠宣发堆热度的 " + score + " 分作品不会留在游戏史上，我们绝不走这条路。」";
                            relDelta = -6; sent = -1;
                        }
                        else
                        {
                            quote = "「《" + gName + "》完成了基本盘，但缺乏真正让人眼前一亮的作者性。」";
                            relDelta = 0; sent = 0;
                        }
                        break;

                    case RivalArchetype.BlockbusterTitan:
                        if (score >= 82)
                        {
                            quote = "「《" + gName + "》正在分流我们的核心受众——营销部已启动下季度大作对冲方案。」";
                            relDelta = -8; sent = -1;
                            r.Agenda = "针对玩家新作发动 3A 档期对冲";
                        }
                        else
                        {
                            quote = "「竞争对手的档期失手正是我们的机会，本季度畅销榜头名稳了。」";
                            relDelta = +2; sent = 0;
                        }
                        break;

                    case RivalArchetype.HardwareWarlord:
                        quote = score >= 80
                            ? "「《" + gName + "》展现了强大的号召力，平台生态之争才刚刚开始。」"
                            : "「缺乏顶级独占品质支撑的话，很难真正撼动我们的主机用户基本盘。」";
                        relDelta = score >= 85 ? -5 : +2;
                        sent = score >= 80 ? 0 : -1;
                        break;

                    case RivalArchetype.LiveServiceMogul:
                        quote = score >= 75
                            ? "「《" + gName + "》用户热度很猛，但长线留存和生态变现才是决定胜负的关键。」"
                            : "「一次性买断又没做出口碑，这波流量很快就会回流到我们的在线服务矩阵。」";
                        relDelta = score >= 82 ? -4 : +3;
                        sent = 0;
                        break;

                    default: // IndiePurist
                        if (score >= 85 && hype < 90f)
                        {
                            quote = "「终于看到一家大厂还愿意踏踏实实打磨游戏性，给《" + gName + "》点赞！」";
                            relDelta = +10; sent = 1;
                        }
                        else if (score < 70 && hype >= 65f)
                        {
                            quote = "「又一个过度宣传的典型案例！玩家社区的耐心已经被消耗殆尽。」";
                            relDelta = -10; sent = -1;
                        }
                        else
                        {
                            quote = "「商业体量很大，希望你们别忘了当初做游戏的初心。」";
                            relDelta = 0; sent = 0;
                        }
                        break;
                }

                ShiftRelation(r, relDelta, r.Agenda);
                WorldState.AddPost(new CommunityPost
                {
                    Year = mS.year,
                    Week = mS.week,
                    Kind = PostKind.RivalReaction,
                    Author = r.Name + "（" + ArchetypeName(r.Archetype) + "）",
                    Title = r.Name + " 锐评《" + gName + "》（关系 " + (relDelta >= 0 ? "+" : "") + relDelta + "）",
                    Body = quote,
                    Sentiment = sent,
                    Upvotes = UnityEngine.Random.Range(600, 4600)
                });
                reacted++;
            }

            // 3. Live Player Community Thread
            string commTitle = score >= 85
                ? "【热帖】熬夜通宵玩完《" + gName + "》，今年最佳提前锁定！"
                : (score >= 70
                    ? "【讨论】《" + gName + "》值不值得原价入手？实测 10 小时客观评价"
                    : "【吐槽】冲着宣传买了《" + gName + "》，我真的会谢…建议等打折修完再买");
            string commBody = score >= 85
                ? "楼上说得对，手感与内容量都拉满了！隔壁几家大厂估计今晚睡不着觉了。"
                : (score >= 70
                    ? "好玩是好玩，就是中后期稍微有点重复，希望官方赶紧出更新和 DLC 补强。"
                    : "前期画饼那么大，结果评分只有 " + score + " 分，评论区已经吵翻天了。");

            WorldState.AddPost(new CommunityPost
            {
                Year = mS.year,
                Week = mS.week,
                Kind = PostKind.CommunityThread,
                Author = "全球玩家社区热帖",
                Title = commTitle,
                Body = commBody,
                Sentiment = pressSent,
                Upvotes = UnityEngine.Random.Range(850, 12000)
            });

            // 4. Optional Live OpenAI-compatible / Local Ollama LLM Press & Community Generation (Async!)
            if (SiliconEraWorldPlugin.CfgLlmEnabled.Value)
            {
                DispatchAsyncLlmReview(mS.year, mS.week, gName, score, hype);
            }
        }

        private static void HandleRivalLaunch(mainScript mS, gameScript g)
        {
            // World does NOT revolve only around the player! Major rival hits & notable flops make headlines.
            if (g.reviewTotal < 82 && g.reviewTotal > 48) return;
            RivalProfile rp;
            if (!WorldState.Rivals.TryGetValue(g.developerID, out rp) && !WorldState.Rivals.TryGetValue(g.publisherID, out rp))
                return;

            // Rate-limit rival headlines to keep feed readable
            int nowW = mS.year * 52 + mS.week;
            if (nowW - rp.LastActionWeek < 8) return;
            rp.LastActionWeek = nowW;

            string gName = g.GetNameSimple();
            bool isHit = g.reviewTotal >= 82;
            WorldState.AddPost(new CommunityPost
            {
                Year = mS.year,
                Week = mS.week,
                Kind = PostKind.RivalHeadline,
                Author = "全球业界头条",
                Title = isHit
                    ? (rp.Name + " 推出重磅大作《" + gName + "》（媒体评分 " + g.reviewTotal + "%）")
                    : (rp.Name + " 新作《" + gName + "》惨遭滑铁卢（评分仅 " + g.reviewTotal + "%）"),
                Body = isHit
                    ? ("玩家社区热烈追捧 " + rp.Name + " 的最新力作，行业风向与榜单格局正被其强势改写！")
                    : (rp.Name + " 遭遇罕见口碑危机，玩家在社区喊话「不如去买对手的新作」！"),
                Sentiment = isHit ? 1 : -1,
                Upvotes = UnityEngine.Random.Range(1400, 11000)
            });
        }

        // =====================================================================
        // OPTIONAL ASYNC OPENAI-COMPATIBLE / LOCAL OLLAMA LLM INTEGRATION (BYOK)
        // Runs strictly on background ThreadPool — NEVER blocks Unity FPS!
        // =====================================================================
        private static void DispatchAsyncLlmReview(int year, int week, string gameName, int score, float hype)
        {
            string endpoint = SiliconEraWorldPlugin.CfgLlmEndpoint.Value;
            string model = SiliconEraWorldPlugin.CfgLlmModel.Value;
            string apiKey = SiliconEraWorldPlugin.CfgLlmApiKey.Value;
            if (string.IsNullOrEmpty(endpoint) || string.IsNullOrEmpty(model)) return;
            if (Interlocked.Increment(ref _activeLlmRequests) > 2)
            {
                Interlocked.Decrement(ref _activeLlmRequests);
                return;
            }

            string lang = DetectActiveLang();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string prompt = "You are a sharp video game critic and community forum in year " + year
                        + ". The studio just launched \"" + gameName + "\" with review score " + score
                        + "/100 and pre-launch hype " + Mathf.RoundToInt(hype)
                        + ". Write a vivid 2-sentence press + player reaction in language code '" + lang
                        + "'. Keep it under 120 words, plain text only.";

                    string bodyJson = "{\"model\":\"" + JsonEsc(model) + "\",\"temperature\":0.8,\"max_tokens\":180,\"messages\":[{\"role\":\"user\",\"content\":\"" + JsonEsc(prompt) + "\"}]}";
                    byte[] payload = Encoding.UTF8.GetBytes(bodyJson);

                    var req = (HttpWebRequest)WebRequest.Create(endpoint);
                    req.Method = "POST";
                    req.ContentType = "application/json";
                    req.Timeout = 12000;
                    req.ReadWriteTimeout = 12000;
                    if (!string.IsNullOrEmpty(apiKey))
                        req.Headers["Authorization"] = "Bearer " + apiKey.Trim();

                    using (var rs = req.GetRequestStream())
                        rs.Write(payload, 0, payload.Length);

                    string respText;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                        respText = sr.ReadToEnd();

                    string content = ExtractChatContent(respText);
                    if (!string.IsNullOrEmpty(content))
                    {
                        lock (_llmQueueLock)
                        {
                            _pendingLlmPosts.Enqueue(new CommunityPost
                            {
                                Year = year,
                                Week = week,
                                Kind = PostKind.PressReview,
                                Author = "AI 实时特约评委 (LLM)",
                                Title = "[AI Live] 《" + gameName + "》深度快评 (" + score + "/100)",
                                Body = content.Trim(),
                                Sentiment = score >= 80 ? 1 : (score < 65 ? -1 : 0),
                                Upvotes = 2048,
                                FromLlm = true
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (SiliconEraWorldPlugin.Log != null)
                        SiliconEraWorldPlugin.Log.LogInfo("Optional LLM request skipped/fallback: " + ex.Message);
                }
                finally
                {
                    Interlocked.Decrement(ref _activeLlmRequests);
                }
            });
        }

        private static string DetectActiveLang()
        {
            try
            {
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    var t = a.GetType("Mgt2Localization.LocalizationEngine", false);
                    if (t == null) continue;
                    const BindingFlags sbf = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
                    var p = t.GetProperty("ActiveLang", sbf);
                    var f = t.GetField("ActiveLang", sbf);
                    string v = p != null ? p.GetValue(null, null) as string : (f != null ? f.GetValue(null) as string : null);
                    if (!string.IsNullOrEmpty(v)) return v;
                }
            }
            catch { }
            return "en";
        }

        private static string JsonEsc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", " ");
        }

        // Dependency-free extractor for OpenAI-compatible JSON choices[0].message.content
        private static string ExtractChatContent(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            int idx = json.IndexOf("\"content\"", StringComparison.Ordinal);
            if (idx < 0) return null;
            int colon = json.IndexOf(':', idx + 9);
            if (colon < 0) return null;
            int q1 = json.IndexOf('"', colon + 1);
            if (q1 < 0) return null;
            var sb = new StringBuilder();
            bool esc = false;
            for (int i = q1 + 1; i < json.Length; i++)
            {
                char ch = json[i];
                if (esc)
                {
                    if (ch == 'n') sb.Append(' ');
                    else if (ch == 'r' || ch == 't') sb.Append(' ');
                    else if (ch == '"' || ch == '\\' || ch == '/') sb.Append(ch);
                    else if (ch == 'u' && i + 4 < json.Length)
                    {
                        int code;
                        if (int.TryParse(json.Substring(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                    }
                    esc = false;
                }
                else if (ch == '\\') esc = true;
                else if (ch == '"') break;
                else sb.Append(ch);
            }
            return sb.ToString();
        }
    }
}
