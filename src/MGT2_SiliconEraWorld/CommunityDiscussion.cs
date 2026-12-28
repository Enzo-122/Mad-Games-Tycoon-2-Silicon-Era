using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        private static void AddCommunityArticles(Dictionary<string, Article> articles)
        {
            AddCommunityArticle(articles, StudioReputationEngine.DiscussionAction,
                StudioReputationEngine.ThreadTitleLabel, "[Studio Reputation] What do you make of how {0} does business?",
                "玩家翻出工作室的近期实绩和旧账。", "Players compare the studio's recent work and its older decisions.");
            AddCommunityArticle(articles, "license.start", "《{0}》交给 {1} 制作外传", "{1} takes on a spin-off of {0}",
                "原班人马没有接手。老玩家想知道，这个系列换了工作室还会保留哪些招牌设计？",
                "A new studio is taking over. Fans are asking which parts of the original will survive the handover.");
            AddCommunityArticle(articles, "license.hit", "《{0}》外传拿下 {1} 分", "Spin-off {0} earns a score of {1}",
                "新团队交出了一份漂亮的答卷，原作粉丝开始催下一部。", "The new team won fans over. Now they want another entry.");
            AddCommunityArticle(articles, "license.mixed", "《{0}》外传获 {1} 分，粉丝意见不一", "Spin-off {0} divides fans with a score of {1}",
                "新方向吸引了一批玩家，也让部分老粉怀念起原作的节奏。", "Some love the new direction. Others miss the pace of the original.");
            AddCommunityArticle(articles, "license.miss", "《{0}》外传仅得 {1} 分", "Spin-off {0} disappoints with a score of {1}",
                "原作粉丝质疑授权是否太仓促，要求工作室先修好手头的作品。", "Fans question the rushed license and want the studio to fix the game first.");
            AddCommunityArticle(articles, "egg.find", "《{0}》玩家挖出隐藏彩蛋", "Players uncover an Easter egg in {0}",
                "有人在《{0}》里找到了平时很容易错过的线索。考据党正在对照旧作和隐藏结局。", "Players have found a clue in {0} that is easy to miss. They are comparing it with older games and hidden endings.");
            AddCommunityArticle(articles, "classic.ask", "万人请愿 · 希望《{0}》重返货架", "Fan petition to bring back {0}",
                "已有 {1} 人签名，希望官方推出重制、续作或复刻版。", "{1} fans have signed for a remake, sequel or remaster.");
            AddCommunityArticle(articles, "classic.done", "听劝厂商 · 《{0}》兑现重发承诺", "{0} makes good on the fan petition",
                "从给《{1}》签名到真的玩上《{0}》，老玩家开始翻当年的攻略了。", "Fans who signed for {1} are digging out their old guides now that {0} is here.");
            AddCommunityArticle(articles, "classic.missed", "《{0}》的请愿承诺到期了", "The promise to bring back {0} has expired",
                "上次说等三年。我把旧攻略又背了一遍，请问下次该等几个三年？", "They said three years. I memorized the old guide again. How many more three-year waits are we in for?");
            AddCommunityArticle(articles, "revive.start0", "经典回归 · 《{0}》时隔 {1} 年重启", "{0} returns after {1} years",
                "老粉开始补旧作，新玩家正在问从哪一部入坑。", "Longtime fans are revisiting the back catalogue. New players are asking where to start.");
            AddCommunityArticle(articles, "revive.start1", "时代眼泪 · 《{0}》时隔 {1} 年重启", "A landmark returns: {0} after {1} years",
                "老粉开始补旧作，新玩家正在问从哪一部入坑。", "Longtime fans are revisiting the back catalogue. New players are asking where to start.");
            AddCommunityArticle(articles, "revive.start2", "世纪复苏 · 《{0}》时隔 {1} 年重启", "A whole generation later, {0} returns after {1} years",
                "老粉开始补旧作，新玩家正在问从哪一部入坑。", "Longtime fans are revisiting the back catalogue. New players are asking where to start.");
            AddCommunityArticle(articles, "revive.hit", "爷青回 · 《{0}》以 {1} 分回归", "The comeback fans wanted: {0} scores {1}",
                "熟悉的玩法有了新设计，老玩家也愿意带新人一起玩。", "Familiar mechanics got fresh ideas, and returning fans are happy to bring newcomers along.");
            AddCommunityArticle(articles, "revive.fail", "毁童年争议 · 《{0}》仅获 {1} 分", "Fans question the revival as {0} scores {1}",
                "老玩家回头安利前作，要求制作组说清楚重启版到底改了什么。", "Longtime fans are recommending the older game and asking the studio to explain what changed.");
            AddCommunityArticle(articles, "stock.split", "{0} 宣布拆股 · {1}", "{0} announces a stock split · {1}",
                "拆股降低了单股门槛。现在该看看小单能不能更容易成交。", "The split lowers the price per share. Let's see if smaller orders can fill more easily.");
            AddCommunityArticle(articles, "stock.reversesplit", "{0} 宣布合股 · {1}", "{0} announces a reverse stock split · {1}",
                "报价变了，接下来还得看成交量和经营进展。", "The quote has changed. Now watch trading volume and how the business actually does.");
            AddCommunityArticle(articles, "forbes", "{0} 刷新福布斯名次 · {1}", "{0} reaches a Forbes milestone · {1}",
                "账面身家上了一档，大家开始争论老 IP 和新业务谁贡献更大。", "Wealth moved up a tier. Now the argument is whether legacy IP or new business drove it.");
            AddCommunityArticle(articles, "ai.ethics", "{0} 公布 AI 使用方针 · {1}", "{0} announces its AI policy · {1}",
                "玩家在问下一作会有哪些内容采用 AI，以及制作组会怎样注明。", "Players are asking which parts of the next game will use AI and how the studio will disclose it.");
            AddCommunityArticle(articles, "ai.controversy", "{0} 的 AI 用法引发争议 · {1}", "{0} faces scrutiny over its use of AI · {1}",
                "玩家想看署名和训练素材的来源，股民在算可能增加的法务费用。", "Players want credits and sources for training material. Investors are pricing in potential legal costs.");
            AddCommunityArticle(articles, "ai.contract", "{0} 推进企业 AI 合同 · {1}", "{0} advances an enterprise AI contract · {1}",
                "算力订单有了，制作组还得保证游戏研发不会被挤占。", "There's demand for compute. The studio still has to protect time for game development.");
            AddCommunityArticle(articles, "parent.offer", "{0} 的并购要约引发讨论 · {1}", "{0}'s acquisition offer sparks debate · {1}",
                "玩家想知道换了东家以后，手头的项目还会不会照常发售。", "Players wonder if the projects underway will stay on schedule under a new owner.");
            AddCommunityArticle(articles, "parent.join", "工作室加入 {0} · {1}", "The studio joins {0} · {1}",
                "发行渠道多了，玩家开始猜哪些游戏会先得到更多宣传。", "With wider distribution, fans are guessing which games get the bigger campaigns first.");
            AddCommunityArticle(articles, "parent.mbo", "工作室从 {0} 赎身独立 · {1}", "The studio buys back its independence from {0} · {1}",
                "团队重新拿回排期决定权，股民开始算赎身之后还剩多少现金。", "The team controls its schedule again. Investors are looking at the cash left after the buyout.");
            AddCommunityArticle(articles, "parent.pressure", "{0} 加强董事会考核 · {1}", "{0} increases board pressure · {1}",
                "渠道支持可能收紧，玩家在关心项目会不会因此改期。", "Distribution support could tighten. Fans want to know whether projects will slip.");
            AddCommunityArticle(articles, "parent.kpi", "{0} 公布董事会考核结果 · {1}", "{0} reports the board's performance review · {1}",
                "玩家在看考核会怎样影响下一次发售，股吧在等预算消息。", "Players are watching what the review means for the next launch. The forum is waiting for budget news.");
            AddCommunityArticle(articles, "parent.ip", "工作室获准调用 {0} 招牌 IP · {1}", "The studio gains access to a flagship IP from {0} · {1}",
                "粉丝已经在列角色愿望清单，股吧还在等玩法细节。", "Fans are already making character wish lists. The investor forum wants gameplay details.");
            AddCommunityArticle(articles, "parent.credit", "{0} 启用紧急信用额度 · {1}", "{0} activates emergency credit · {1}",
                "现金压力暂缓，股民在等下一份可以覆盖日常开支的回款。", "Cash pressure eases for now. Investors are waiting for receipts that can cover operating costs.");
            AddCommunityArticle(articles, "parent.exit", "工作室与 {0} 终止母公司协议 · {1}", "The studio ends its parent-company agreement with {0} · {1}",
                "大家在追问退出之后哪些发行项目和资金协议还能按原计划走。", "People are asking which distribution projects and funding agreements can still proceed.");
            AddCommunityArticle(articles, "launch.delay", "《{0}》调整发售排期 · {1}", "{0} adjusts its release schedule · {1}",
                "玩家愿意等打磨，股民开始算推迟回款要占用多少现金。", "Fans are willing to wait for polish. Investors are looking at the cash tied up by the delay.");
            AddCommunityArticle(articles, "hardware.demand", "{0} 硬件持续缺货 · {1}", "{0} hardware remains in short supply · {1}",
                "玩家想知道补货时间，股民在盯产量和留不住的订单。", "Players want a restock date. Investors are watching production and missed orders.");
        }

        private static void AddCommunityArticle(Dictionary<string, Article> articles, string action,
            string title, string englishTitle, string body, string englishBody)
        {
            articles.Add(action, new Article { Title = title, EnglishTitle = englishTitle,
                Perspectives = new[] { body, englishBody, body, englishBody } });
        }

        internal const int MaxThreadReplies = 20;

        private static readonly string[] InvestorRoles = { "价值派", "短线客", "套牢老股民", "财务党", "空头", "补仓党" };
        private static readonly string[] PlayerRoles = { "真心认可", "理性批评", "考据党", "观望买家", "云玩家", "情怀党" };
        private static readonly string[] InvestorAuthors = { "ValueLedger", "OpenBell", "StillHolding", "CashFlow", "BearCase", "韭菜本菜" };
        private static readonly string[] PlayerAuthors = { "OldSave", "FirstRun", "FrameByFrame", "DemoFirst", "路人甲", "老玩家阿诚" };
        private static readonly string[] InvestorAuthorsEn = { "ValueLedger", "OpenBell", "StillHolding", "CashFlow", "BearCase", "DipBuyer" };
        private static readonly string[] PlayerAuthorsEn = { "OldSave", "FirstRun", "FrameByFrame", "DemoFirst", "TrailerCritic", "DayOneVet" };
        private static readonly int[] OfflineInvestorSentiments = { -1, -1, 0, -1, 0, 1 };
        private static readonly int[] OfflinePlayerSentiments = { 1, -1, 0, 0, -1, 1 };

        private static readonly string[] LlmPosPlayerRoles = { "真心认可", "情怀党", "考据党", "技术党" };
        private static readonly string[] LlmNegPlayerRoles = { "理性批评", "流量踩", "嘉豪式反调", "水军阴谋论" };
        private static readonly string[] LlmMidPlayerRoles = { "犹豫观望", "云玩家", "技术党", "考据党" };
        private static readonly string[] LlmPosInvestorRoles = { "打板多头", "补仓党", "价值派" };
        private static readonly string[] LlmNegInvestorRoles = { "套牢老股民", "暴躁空头", "割肉大冤种" };
        private static readonly string[] LlmMidInvestorRoles = { "观望散户", "短线客", "财务党" };

        private static bool IsChineseActive()
        {
            string lang = AiReviewEngine.DetectActiveLang();
            return string.IsNullOrEmpty(lang) || lang.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
        }

        internal static string CommunityText(string source) { return NativeOptimizationWindow.TranslateForBridge(source); }

        internal static string CommunityCopy(string chinese, string english, params object[] values)
        {
            return Copy(chinese, english, values);
        }

        internal static string Headline(string action, string name, string detail)
        {
            Article article;
            return Articles.TryGetValue(action, out article) ? Render(article, 0, name, detail) : name;
        }

        internal static void ActionThread(mainScript m, string action, string subject, string detail, int game, int mood, int votes)
        {
            if (!CanWrite(m)) return;
            CommunityPost post = NewPost(m, PostKind.CommunityThread, action, subject, detail, mood, false, null);
            post.ActionGameId = game;
            post.Upvotes = votes;
            WorldState.AddPost(post);
            Touch();
            QueueOpinion(m, post, null, CalendarWeek(m));
        }

        private static string ThreadTag(CommunityPost post)
        {
            string key = post.OpinionAction ?? "";
            if (key == StudioReputationEngine.DiscussionAction) return "公司风评";
            if (key.StartsWith("snipe.", StringComparison.Ordinal)) return "商业狙击";
            if (key.StartsWith("copycat.", StringComparison.Ordinal)) return "鉴抄争议";
            if (key.StartsWith("ea.", StringComparison.Ordinal)) return "抢先体验";
            if (key.StartsWith("egg.", StringComparison.Ordinal)) return "彩蛋考据";
            if (key.StartsWith("classic.", StringComparison.Ordinal)) return "重制请愿";
            if (post.Kind == PostKind.InvestorForum) return "股吧博弈";
            if (key == "revive.hit" || key == "launch.hit" || key == "launch.cult") return "神作封神";
            if (key.StartsWith("revive.", StringComparison.Ordinal) || key == "launch.backlash") return "续作争议";
            return "社区讨论";
        }

        internal static void PopulateReplies(CommunityPost post)
        {
            if (post.Kind != PostKind.InvestorForum && post.Kind != PostKind.CommunityThread) return;
            if (string.IsNullOrEmpty(post.TopicTag)) post.TopicTag = ThreadTag(post);
            if (post.Replies.Count == 0)
                post.Replies.AddRange(BuildSeedReplies(post, IsChineseActive()));
            else
                RefreshLegacySeedReplies(post);
        }

        private static List<CommunityReply> BuildSeedReplies(CommunityPost post, bool isZh)
        {
            bool investor = post.Kind == PostKind.InvestorForum;
            string[] roles = investor ? InvestorRoles : PlayerRoles;
            string[] authors = investor ? (isZh ? InvestorAuthors : InvestorAuthorsEn) : (isZh ? PlayerAuthors : PlayerAuthorsEn);
            string key = post.OpinionAction ?? "";
            int[] sentiments = investor ? OfflineInvestorSentiments : OfflinePlayerSentiments;
            string[] lines;
            int commerce = CommerceIndex(key);
            int studioTopic = StudioTopic(key);
            if (studioTopic >= 0) lines = StudioReplies(studioTopic, investor, isZh, false);
            else if (key == StudioReputationEngine.DiscussionAction)
                lines = StudioReputationEngine.ThreadReplies(post.OpinionDetail, isZh, false);
            else if (commerce >= 0)
                lines = TopicDiscussionLines(post, isZh);
            else if (key.StartsWith("license.", StringComparison.Ordinal))
                lines = LicensedReleaseBridge.Replies(key, investor, isZh, out sentiments);
            else if (investor && key.StartsWith("stock.", StringComparison.Ordinal))
                lines = StockEventLines(key, isZh, out sentiments);
            else if (UsesExistingPlayerCopy(key))
                lines = investor ? StockEventLines(key, isZh, out sentiments) : PlayerThreadLines(key, isZh);
            else
                lines = TopicDiscussionLines(post, isZh);
            var replies = new List<CommunityReply>(lines.Length);
            for (int i = 0; i < lines.Length; i++)
                replies.Add(new CommunityReply
                {
                    Author = authors[i],
                    Role = !investor && commerce >= 0 ? CommercePlayerRole(commerce, i) : roles[i],
                    Body = lines[i],
                    Sentiment = sentiments[i],
                    Likes = 4 + (post.Upvotes + 13 * i) % (29 + 13 * i)
                });
            return replies;
        }

        private static bool UsesExistingPlayerCopy(string key)
        {
            return key.StartsWith("film.", StringComparison.Ordinal);
        }

        private static void RefreshLegacySeedReplies(CommunityPost post)
        {
            if (post.FromLlm || (post.Kind != PostKind.CommunityThread && post.Kind != PostKind.InvestorForum)) return;
            string key = post.OpinionAction ?? "";
            bool investor = post.Kind == PostKind.InvestorForum;
            if (StudioTopic(key) >= 0 || key == StudioReputationEngine.DiscussionAction || CommerceIndex(key) >= 0 || UsesExistingPlayerCopy(key) || key.StartsWith("license.", StringComparison.Ordinal) ||
                (investor && key.StartsWith("stock.", StringComparison.Ordinal))) return;

            string[] zhLines = investor ? InvestorThreadLines(key, true) : PlayerThreadLines(key, true);
            string[] enLines = investor ? InvestorThreadLines(key, false) : PlayerThreadLines(key, false);
            int[] sentiments = investor ? OfflineInvestorSentiments : OfflinePlayerSentiments;
            string[] roles = investor ? InvestorRoles : PlayerRoles;
            string[] zhAuthors = investor ? InvestorAuthors : PlayerAuthors;
            string[] enAuthors = investor ? InvestorAuthorsEn : PlayerAuthorsEn;
            string[] newZh = null, newEn = null;
            for (int floor = 0; floor < post.Replies.Count && floor < roles.Length; floor++)
            {
                CommunityReply reply = post.Replies[floor];
                if (reply == null || reply.Role != roles[floor] || reply.Sentiment != sentiments[floor]) continue;
                if (reply.Author == zhAuthors[floor] && reply.Body == zhLines[floor])
                {
                    if (newZh == null) newZh = TopicDiscussionLines(post, true);
                    reply.Body = newZh[floor];
                }
                else if (reply.Author == enAuthors[floor] && reply.Body == enLines[floor])
                {
                    if (newEn == null) newEn = TopicDiscussionLines(post, false);
                    reply.Body = newEn[floor];
                }
            }
        }

        private static string[] StockEventLines(string key, bool zh, out int[] sentiments)
        {
            switch (key)
            {
                case "stock.up":
                    sentiments = new[] { 1, 1, 1, 0, -1, 1 };
                    return zh ? new[] {
                        "这根阳线总算让我翻红了，先截图，免得明天又看不见。",
                        "开盘那笔大单是真敢买，量放出来之后我才跟上。",
                        "回复 2L：我比你早一周蹲着，终于摸到成本线了。",
                        "先看这周新增订单，放量上涨后也得有业绩接上。",
                        "单周急涨最容易回吐，我先看看前高有没有人卖。",
                        "回复 3L：先喝口水，今天账户终于不用藏起来看了。"
                    } : new[] {
                        "That green candle finally put me in profit. Screenshotting it before tomorrow.",
                        "I only joined the move after that opening buy and the jump in volume.",
                        "Reply #2: I've been waiting a week longer. Finally back to my cost basis.",
                        "I'm checking new orders next. A jump on volume still needs earnings to back it up.",
                        "Sharp one-week rallies can fade. Let's see who sells at the old high.",
                        "Reply #3: For once I can open my portfolio without hiding the screen."
                    };
                case "stock.down":
                case "stock.slide":
                    sentiments = new[] { -1, -1, -1, 0, -1, 0 };
                    return zh ? new[] {
                        "这波卖单砸下来，账户把前几周攒的涨幅全交回去了。",
                        "早盘还说守得住，午后连挂那口价的人都撤了。",
                        "回复 2L：我把成本线画粗了一倍，距离它还是好远。",
                        "先看成交量和下次回款，能不能止跌要等数字说话。",
                        "今天连低位买单都少了，我可不想再猜哪儿是底。",
                        "回复 3L：先关软件吃饭，等下周的成交出来再讨论。"
                    } : new[] {
                        "This selloff wiped out the gains my account had built up over weeks.",
                        "The price looked like it would hold at the open. By lunch the bids were gone.",
                        "Reply #2: I drew my break-even line twice as thick. Still miles away.",
                        "I'm waiting for volume and the next cash receipts before calling a bottom.",
                        "Even the low bids dried up today. I'm tired of guessing where the floor is.",
                        "Reply #3: Close the app and eat. We can talk when next week's trades come in."
                    };
                case "stock.rally":
                    sentiments = new[] { 1, 1, 1, 0, -1, 0 };
                    return zh ? new[] {
                        "连续几周收高，之前那张解套表终于派上用场了。",
                        "每次回踩都有买单接上，这回我开始相信有人真在收。",
                        "回复 2L：我上周刚减，剩下那点居然又把账户推高了。",
                        "把几周的成交额摊开看吧，我想知道追价的人是不是越来越多。",
                        "涨得越久越容易想当然，我最怕开盘一口把这周涨幅吞掉。",
                        "回复 3L：我暂时不动，想看看下周能不能守住这段涨势。"
                    } : new[] {
                        "Weeks of higher closes. That break-even spreadsheet is finally coming in handy.",
                        "Buyers keep showing up on every dip. Looks like someone's building a position.",
                        "Reply #2: I trimmed last week, and the shares I kept still pushed the account higher.",
                        "I'm comparing weekly turnover to see how many buyers are still chasing the price.",
                        "A long winning streak can make people careless. One bad open could erase this week.",
                        "Reply #3: I'm sitting tight to see whether the streak holds next week."
                    };
                case "stock.rebound":
                    sentiments = new[] { 1, 1, 0, 0, -1, 1 };
                    return zh ? new[] {
                        "总算从低位弹起来了，今天打开账户前不用先做心理建设。",
                        "前几周一挂卖单就有人压价，今天终于有人愿意抬价接。",
                        "回复 2L：我那口还套着，不过已经能看见原来的成本线了。",
                        "等反弹站稳再算，之前砸盘留下的卖单还排着呢。",
                        "一个反弹就喊牛市回来了？先看看上周的缺口能不能补。",
                        "回复 3L：至少今天有了盼头，熬到收盘看看能不能守住。"
                    } : new[] {
                        "Finally bounced off the lows. I didn't have to brace myself before opening the app.",
                        "Sellers kept undercutting me for weeks. Today someone finally paid up.",
                        "Reply #2: I'm still underwater, but at least I can see my cost basis again.",
                        "The rebound needs time. Sellers from the last rout are still lined up.",
                        "A bounce and suddenly everyone calls it a bull run. Can it even fill last week's gap?",
                        "Reply #3: At least there's some hope today. Let's see if it holds through the close."
                    };
                case "stock.chop":
                    sentiments = new[] { 0, -1, 0, 0, -1, 1 };
                    return zh ? new[] {
                        "开盘在这儿，收盘还在这儿，这几周就手续费在认真走趋势。",
                        "上午涨一点我就追，下午跌一点我就跑，来回给券商凑业绩。",
                        "回复 2L：我把提醒都设到区间外了，让账户安静一周。",
                        "量能没跟上，先看看往哪一边走出区间再说。",
                        "这横盘天天给人错觉，刚想走出方向就又缩回去了。",
                        "回复 3L：这倒好，几周来账户波动小了，总算能睡个整觉。"
                    } : new[] {
                        "Opens here, closes here. My commissions are the only thing trending.",
                        "I chase every morning uptick and bail on every afternoon dip. My broker loves me.",
                        "Reply #2: I moved my alerts outside the range. Giving my account a week of peace.",
                        "Volume hasn't picked up. I'm waiting to see which side of the range breaks.",
                        "Every breakout tease ends back where it started. Weeks of the same thing.",
                        "Reply #3: The quieter account means I can finally get a full night's sleep."
                    };
                default:
                    sentiments = new[] { -1, -1, 0, -1, 0, 1 };
                    return InvestorThreadLines(key, zh);
            }
        }

        private static string[] InvestorThreadLines(string key, bool isZh)
        {
            if (!isZh)
            {
                if (key == "stock.split" || key == "stock.reversesplit")
                    return new[] {
                        "Same pie, different slice count—yet my finger is already hovering over Buy like it's a discount.",
                        "Wait for opening volume. If the spread widens, I'm out before lunch.",
                        "Reply #2: Easy for you to say, I've been bagholding since the last peak!",
                        "Check adjusted volume and cash flow, not just the shiny share price.",
                        "Every time I sell it moons; every time I buy it craters. Certified double-bagholder.",
                        "Reply #3: Hang in there—closing the app for five minutes before my spouse calls a family meeting."
                    };
                if (key.StartsWith("stock.", StringComparison.Ordinal))
                    return new[] {
                        "Red again?! Swearing up and down I'm selling, yet my thumb is hovering over Buy the Dip. Not a loss if I don't sell!",
                        "Sold yesterday and it bounced today. Slapped my own forehead so hard it sparked.",
                        "Want to chase but scared of buying the top; want to dump but scared of selling the bottom. My nerves are shredded.",
                        "Don't ask—my household standing just hit zero and the couch is already warming up.",
                        "Reply #2: Classic retail curse. Burying myself inside the K-line chart until tomorrow's bell.",
                        "Reply #3: Deep breath, watch the volume first—no volume means pure hopium."
                    };
                if (key.StartsWith("classic.", StringComparison.Ordinal) || key.StartsWith("revive.", StringComparison.Ordinal)
                    || key.StartsWith("launch.", StringComparison.Ordinal))
                    return new[] {
                        "Launch hype looks wild—my mouth says 'don't chase', my mouse already opened the order ticket.",
                        "Wait for quarterly earnings? By then the whole rally is over. Watching live volume first.",
                        "Been stuck at the old high forever—don't tell me 'breakeven soon' on one green candle!",
                        "Factor in marketing burn and refunds before popping champagne. Revenue without margin is air.",
                        "Buy and it dumps, skip and it rockets. Closing the app for five minutes to keep my sanity.",
                        "Reply #2: Agreed, wake me up when week-8 retention actually holds."
                    };
                return new[] {
                    "Told myself 'just one quick glance' and somehow ended up on the Buy screen again.",
                    "Tempted to double down, terrified of catching a falling knife. Stepping away from the desk.",
                    "Buy high, sell low—both cheeks bruised. Literally the market's favorite exit liquidity.",
                    "Household budget meeting incoming if this slips another percent. Couch pillow preheating.",
                    "Ready to uninstall the brokerage app, yet we both know I'll be back at 9:30 tomorrow.",
                    "Reply #1: Same boat—hide the portfolio tab and wait for real earnings."
                };
            }
            if (key == "stock.split" || key == "stock.reversesplit")
                return new[] {
                    "同一块饼切碎或合拢，持股比例没变，但我这手怎么又忍不住点开买入了。",
                    "先盯开盘成交额和买卖价差，没放量我就绝不追高。",
                    "回复 2L：说得轻巧，我从上次高点套到现在，别一动就喊解套！",
                    "看复权后的现金流和毛利，光盯着单股价容易被庄家忽悠成大冤种。",
                    "刚卖就拉、刚买就砸，左右脸打肿，心态裂开得比 K 线还碎。",
                    "回复 3L：兄弟稳住，先关软件冷静五分钟，家庭地位不能再跌了。"
                };
            if (key.StartsWith("stock.", StringComparison.Ordinal))
                return new[] {
                    "卧槽又绿了！嘴上骂着要清仓，手指头倒挺诚实还想再补一点，不卖就不算亏。",
                    "麻了，刚割就反弹，直拍大腿拍出火星子，双倍大冤种说的就是我。",
                    "想追又怕接盘，想跑又怕卖飞，我这心态裂开得比 K 线还碎。",
                    "别问，问就是家庭地位归零、搓衣板预热中，账户再跌下去得开家庭会议。",
                    "离谱到家了，这走势我是真看不懂；先把自己埋进 K 线冷静一下，明天再战。",
                    "回复 3L：兄弟别急，我也在等解套，先关软件冷静五分钟，明天再看量能。"
                };
            if (key.StartsWith("classic.", StringComparison.Ordinal) || key.StartsWith("revive.", StringComparison.Ordinal)
                || key.StartsWith("launch.", StringComparison.Ordinal))
                return new[] {
                    "首周热度看着热闹，我嘴硬说不追，手已经抖着点开买入界面了。",
                    "等季报？等出来黄花菜都凉了，先盯量能，没量我绝不接盘。",
                    "我上次高点套到现在，一涨就跟我说解套在即？服了。",
                    "宣发费、退款率都算进去再说，营收涨利润薄照样白搭，离谱。",
                    "买了怕跌，不买怕飞，心累，先关软件五分钟冷静一下。",
                    "回复 2L：同意，首周冲锋不算数，第八周还能稳住销量才是真利好。"
                };
            return new[] {
                "嘴上说再看一眼，身体已经打开交易界面了，手痒真忍不住。",
                "想加仓但怕接盘，算了先关软件冷静会儿，别冲动。",
                "刚买就跌、刚卖就涨，左右脸都被打肿了，我是双倍大冤种。",
                "家庭会议警告：再亏这个月零花钱归零，搓衣板已经在预热了。",
                "心态炸裂，想原地卸载软件，但明天开盘还得回来，服了。",
                "回复 2L：都别吵了，先看量能和现金流，没真业绩说啥都是画饼。"
            };
        }

        private static string[] PlayerThreadLines(string key, bool isZh)
        {
            if (!isZh)
            {
                if (key == "egg.find")
                    return new[] {
                        "Pulled out my old save and checked three times—that clue is 100% intentional. Veterans know.",
                        "New to the series—is this real or just reused assets? Anyone have a full trigger clip?",
                        "Reply #2: Grab the Chapter 3 key and backtrack—recorded it myself, go verify.",
                        "Don't spoil the ending yet! Drop the exact trigger steps so we can test it.",
                        "Haven't even bought it yet, just watching streamers argue—looks wild though.",
                        "Reply #4: Honestly this thread sold me harder than the trailer. Wishlisted."
                    };
                if (key.StartsWith("classic.", StringComparison.Ordinal))
                    return new[] {
                        "Signed immediately. Still have the original box on my shelf—day-one buy if they don't butcher it!",
                        "Never played the original, but this thread has me curious. Waiting for real gameplay footage.",
                        "Reply #2: Play or read up on the original first, half the callbacks won't land otherwise.",
                        "Wait and see on pricing—if a remaster costs more than a new release I'm out.",
                        "Hot take: everyone begs for remasters until it drops and then complains it changed too much.",
                        "Reply #4: Just modernize the controls and keep the soundtrack untouched, instant wishlist."
                    };
                if (key.StartsWith("revive.", StringComparison.Ordinal))
                    return new[] {
                        "Childhood officially back! Waited years for this revival—straight onto the wishlist.",
                        "Newcomer passing through—which entry should I start with, or can I jump right in?",
                        "Reply #2: Start with the first classic, the story callbacks hit way harder.",
                        "Tempted to buy, terrified of getting burned—waiting for a demo and frame-rate tests.",
                        "Only watched the trailer so far, smells a bit overhyped—proving me wrong is on the devs.",
                        "Reply #4: Reading this thread somehow hyped me up more. Wishlisting now, refunding later if it flops."
                    };
                if (key.StartsWith("ip.adapt.", StringComparison.Ordinal) || key.StartsWith("film.", StringComparison.Ordinal))
                    return new[] {
                        "Honestly better than expected—that classic character cameo gave me goosebumps.",
                        "Never played the game, enjoyed the adaptation enough to go try the original.",
                        "Reply #2: They cut the game's final foreshadowing though, definitely play the source material!",
                        "Waiting for word-of-mouth to settle—game adaptations have burned me too many times.",
                        "Comment section feels suspiciously positive... waiting for real viewer impressions.",
                        "Reply #4: Fair, but at least the devs didn't completely rewrite the lore this time."
                    };
                return new[] {
                    "Higher polish than I expected and fair pricing—wishlisted, let's see it deliver.",
                    "New player asking for the entry order—don't gatekeep me out on day one!",
                    "Reply #2: Catch up on the studio's previous hit first, you'll appreciate all the references.",
                    "Want to buy, scared of a launch mess—waiting for a playable demo and patch notes.",
                    "Only seen screenshots so far and the UI already looks suspiciously cramped—need real footage.",
                    "Reply #4: Fair skepticism, still adding to wishlist—if it's broken at launch I'll come right back here to roast it."
                };
            }
            if (key == "egg.find")
                return new[] {
                    "我翻出旧存档对照三遍，这位置确实藏着东西，老玩家懂的都懂。",
                    "刚入坑的，这彩蛋真的假的？会不会只是复用素材，求个完整触发视频。",
                    "回复 2L：第 3 章拿钥匙后回头触发，我录屏了，不服来对。",
                    "先别剧透结局！把触发条件和截图放一起，我们来复现。",
                    "云玩家路过，虽然还没买，但光看你们考据我都觉得制作组挺有活。",
                    "回复 4L：看完这楼反而更心动了，先加愿望单，真雷了再回来骂。"
                };
            if (key.StartsWith("classic.", StringComparison.Ordinal))
                return new[] {
                    "我签了，老版光盘还留着，真出重制我第一个补票，别让我失望！",
                    "我没玩过前作，但看你们这楼聊得有点心动，等实机看看再入坑。",
                    "回复 2L：先补原版剧情吧，不然重制里一堆彩蛋和名场面看不懂。",
                    "先看定价再说，重制卖得比新作还贵我直接劝退，绝不当大冤种。",
                    "全网吹经典？我先泼盆冷水，别到时候画面翻新了手感反而改烂了。",
                    "回复 4L：只要保留原版配乐和核心玩法、修修操作，我直接无脑冲。"
                };
            if (key.StartsWith("revive.", StringComparison.Ordinal))
                return new[] {
                    "爷青回！等了这么多年终于有续作了，直接加愿望单先冲为敬。",
                    "新玩家路过，请问从哪代开始补？直接玩新作会不会看不懂。",
                    "回复 2L：先玩原版第一部，后面剧情和梗都能接上，别问。",
                    "想买又怕雷，先云一波等 demo 和实机，别又是预告骗。",
                    "只看了宣传片感觉味冲，评论区夸得太齐了吧，我先观望两天。",
                    "回复 4L：看完这楼我反而更想买了，先加愿望单，真翻车再回来喷。"
                };
            if (key.StartsWith("ip.adapt.", StringComparison.Ordinal) || key.StartsWith("film.", StringComparison.Ordinal))
                return new[] {
                    "改编居然还行，老角色出场那下直接爷青回，值回票价。",
                    "没玩过游戏，看完觉得还可以，准备回去把原作补了。",
                    "回复 2L：改编删了结局的伏笔，原作游戏里才回收，强烈建议补原作。",
                    "等口碑稳了再说，游改作品我现在都先观望三天。",
                    "怎么感觉夸的点都一模一样？别又是宣发带节奏，先看真实观众打分。",
                    "回复 4L：至少没把原作核心设定魔改到妈都不认，已经谢天谢地了。"
                };
            return new[] {
                "完成度比预期高，价格也还行，加愿望单先冲为敬。",
                "新人求入坑顺序，别一上来就劝退，给点真实体验。",
                "回复 2L：先把前作补了再看这作，很多梗看不懂别怪制作组。",
                "想买又怕雷，先云着，等 demo、实机和帧数测试再说。",
                "别急着上钩，先等实机再吹，这些年画大饼的雷作还少吗。",
                "回复 4L：看完这楼我反而更想买了，先加愿望单，真雷了再回来骂。"
            };
        }

        internal static void ApplyGeneratedReplies(CommunityPost post, string[] copy, int[] sentiments, string language)
        {
            if (post == null || copy == null || copy.Length < 3) return;
            if (string.IsNullOrEmpty(post.TopicTag)) post.TopicTag = ThreadTag(post);
            RefreshLegacySeedReplies(post);

            // Only discard known offline template replies. Official and hand-continued floors survive.
            var preserved = new List<CommunityReply>();
            var seedZh = BuildSeedReplies(post, true);
            var seedEn = BuildSeedReplies(post, false);
            bool investor = post.Kind == PostKind.InvestorForum;
            string[] legacyZh = investor ? InvestorThreadLines(post.OpinionAction ?? "", true) : null;
            string[] legacyEn = investor ? InvestorThreadLines(post.OpinionAction ?? "", false) : null;
            for (int i = 0; i < post.Replies.Count; i++)
            {
                CommunityReply reply = post.Replies[i];
                if (reply != null && !MatchesSeedAt(reply, i, seedZh, seedEn) && !IsLegacyInvestorSeed(reply, i, legacyZh, legacyEn))
                    preserved.Add(reply);
            }
            post.Replies.Clear();

            bool isZh = string.IsNullOrEmpty(language) || language.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            string[] authors = investor ? (isZh ? InvestorAuthors : InvestorAuthorsEn) : (isZh ? PlayerAuthors : PlayerAuthorsEn);
            int replyCount = Math.Min(MaxThreadReplies - preserved.Count, copy.Length - 2);
            int seed = ((post.Title ?? "").GetHashCode() + post.Upvotes) & 0x7fffffff;
            seed %= 24; // Divisible by each role and author array length.

            for (int i = 0; i < replyCount; i++)
            {
                int sent = (sentiments != null && i < sentiments.Length) ? sentiments[i] : (i == 0 ? 1 : i == 2 ? 0 : -1);
                string[] rolePool;
                if (investor)
                    rolePool = sent > 0 ? LlmPosInvestorRoles : (sent < 0 ? LlmNegInvestorRoles : LlmMidInvestorRoles);
                else
                    rolePool = sent > 0 ? LlmPosPlayerRoles : (sent < 0 ? LlmNegPlayerRoles : LlmMidPlayerRoles);

                post.Replies.Add(new CommunityReply
                {
                    Author = authors[(i + seed) % authors.Length],
                    Role = rolePool[(i + seed) % rolePool.Length],
                    Body = copy[i + 2],
                    Sentiment = sent,
                    Likes = 4 + (post.Upvotes + 13 * i) % (29 + 13 * i)
                });
            }

            post.Replies.AddRange(preserved);
        }

        private static bool MatchesSeedAt(CommunityReply reply, int index, List<CommunityReply> first, List<CommunityReply> second)
        {
            return index < first.Count && index < second.Count &&
                (SameSeedReply(reply, first[index]) || SameSeedReply(reply, second[index]));
        }

        private static bool SameSeedReply(CommunityReply reply, CommunityReply seed)
        {
            return reply.Role == seed.Role && reply.Author == seed.Author &&
                reply.Body == seed.Body && reply.Sentiment == seed.Sentiment;
        }

        private static bool IsLegacyInvestorSeed(CommunityReply reply, int index, string[] chinese, string[] english)
        {
            return chinese != null && index < chinese.Length && reply.Role == InvestorRoles[index] &&
                reply.Sentiment == OfflineInvestorSentiments[index] &&
                ((reply.Author == InvestorAuthors[index] && reply.Body == chinese[index]) ||
                (reply.Author == InvestorAuthorsEn[index] && reply.Body == english[index]));
        }

        internal static IList<CommunityReply> VisibleReplies(CommunityPost post)
        {
            if (post == null) return new List<CommunityReply>();
            if (post.Replies.Count == 0) return post.Replies;
            RefreshLegacySeedReplies(post);
            bool isZh = IsChineseActive();
            var localizedSeeds = BuildSeedReplies(post, isZh);
            var otherSeeds = BuildSeedReplies(post, !isZh);
            List<CommunityReply> original = localizedSeeds;
            int special = StudioTopic(post.OpinionAction);
            if (special >= 0)
            {
                string[] values = StudioReplies(special, post.Kind == PostKind.InvestorForum, isZh, true);
                localizedSeeds = BuildSeedReplies(post, isZh);
                for (int i = 0; i < values.Length; i++) localizedSeeds[i].Body = values[i];
            }
            else if (post.OpinionAction == StudioReputationEngine.DiscussionAction)
            {
                string[] lines = StudioReputationEngine.ThreadReplies(post.OpinionDetail, isZh, true);
                localizedSeeds = BuildSeedReplies(post, isZh);
                for (int i = 0; i < lines.Length; i++) localizedSeeds[i].Body = lines[i];
            }
            string language = AiReviewEngine.DetectActiveLang();
            bool canReadHan = isZh || language.StartsWith("ja", StringComparison.OrdinalIgnoreCase);
            bool mismatch = post.FromLlm && !GeneratedLanguageMatches(post);
            var visible = new List<CommunityReply>();

            if (mismatch && !string.IsNullOrEmpty(post.OpinionAction))
                visible.AddRange(localizedSeeds);

            string[] legacyZh = post.Kind == PostKind.InvestorForum ? InvestorThreadLines(post.OpinionAction ?? "", true) : null;
            string[] legacyEn = post.Kind == PostKind.InvestorForum ? InvestorThreadLines(post.OpinionAction ?? "", false) : null;
            for (int i = 0; i < post.Replies.Count; i++)
            {
                CommunityReply reply = post.Replies[i];
                if (reply == null) continue;
                if (reply.Role == "工作室官方")
                {
                    visible.Add(reply);
                    continue;
                }
                if (mismatch) continue;

                if (!post.FromLlm && (MatchesSeedAt(reply, i, original, otherSeeds) || IsLegacyInvestorSeed(reply, i, legacyZh, legacyEn)))
                {
                    var localized = localizedSeeds[i];
                    localized.Likes = reply.Likes;
                    visible.Add(localized);
                }
                else if (canReadHan || (!HasHan(reply.Body) && !HasHan(reply.Author) && !HasHan(CommunityText(reply.Role))))
                    visible.Add(reply);
            }
            return visible;
        }

        internal static string OpinionMarketContext(mainScript main)
        {
            var sb = new StringBuilder();
            sb.Append("\nRecent player quotes (oldest to newest, up to 12 weekly moves):");
            double previous = 0;
            foreach (double quote in ForumQuotes)
            {
                sb.Append(' ').Append(quote.ToString("0.00", CultureInfo.InvariantCulture));
                if (previous > 0) sb.Append('(').Append((100*(quote / previous - 1)).ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture)).Append("%)");
                previous = quote;
            }
            if (ForumQuotes.Count > 1 && ForumQuotes[0] > 0)
                sb.Append(" | Window return: ").Append((ForumQuotes[ForumQuotes.Count-1]/ForumQuotes[0]-1).ToString("P2", CultureInfo.InvariantCulture))
                  .Append(" | Drawdown: ").Append(ForumDrawdown().ToString("P2", CultureInfo.InvariantCulture));
            var manager = MiyoStockMarket.StockMarketManager.Instance;
            if (manager != null && manager.IsInitialized && manager.Companies != null)
                foreach (var company in manager.Companies)
                    if (company != null && company.IsPlayer && company.IsListed)
                    {
                        sb.Append("\nCurrent listed market cap: ").Append(company.MarketCap.ToString(CultureInfo.InvariantCulture));
                        break;
                    }
            gameScript latest = null;
            if (main.games_ != null && main.games_.arrayGamesScripts != null)
                foreach (gameScript game in main.games_.arrayGamesScripts)
                    if (CommunityLifecycle.OwnEntry(main, game) && !game.inDevelopment && game.releaseDate <= 0 &&
                        game.reviewTotal > 0 && (latest == null || game.date_year > latest.date_year ||
                        (game.date_year == latest.date_year && (game.date_month > latest.date_month ||
                        (game.date_month == latest.date_month && game.myID > latest.myID))))) latest = game;
            if (latest != null)
                sb.Append("\nLatest release: ").Append(latest.GetNameSimple()).Append(", score ")
                  .Append(latest.reviewTotal).Append("/100, lifetime units ").Append(latest.sellsTotal).Append('.');
            int seen = 0;
            foreach (CommunityPost post in WorldState.Feed)
            {
                string action = post.OpinionAction ?? "";
                if (post.Kind != PostKind.InvestorForum || (!action.StartsWith("stock.", StringComparison.Ordinal) &&
                    !action.StartsWith("ai.", StringComparison.Ordinal) && !action.StartsWith("parent.", StringComparison.Ordinal) &&
                    !action.StartsWith("ip.", StringComparison.Ordinal) && !action.StartsWith("event.", StringComparison.Ordinal) &&
                    !action.StartsWith("film.", StringComparison.Ordinal) && !action.StartsWith("invest.", StringComparison.Ordinal) &&
                    !action.StartsWith("launch.", StringComparison.Ordinal) && !action.StartsWith("revive.", StringComparison.Ordinal) &&
                    !action.StartsWith("hardware.", StringComparison.Ordinal))) continue;
                sb.Append("\nRecent event: ").Append(PostTitle(post));
                if (++seen == 7) break;
            }
            return sb.AppendLine().ToString();
        }

        internal static void AddOfficialReply(CommunityPost post)
        {
            if (post == null) return;
            PopulateReplies(post);
            for (int i = 0; i < post.Replies.Count; i++)
                if (post.Replies[i] != null && post.Replies[i].Role == "工作室官方") return;
            var official = new CommunityReply { Author = "", Role = "工作室官方", Sentiment = 1, Likes = post.Upvotes / 3,
                Body = post.OpinionAction == "classic.ask" ? "签名收到了。我们承诺在 144 周内发售本系列的新作、重制或复刻。" :
                "感谢大家考据。触发线索是制作组特意留给细心玩家的，欢迎分享你的发现。" };
            if (post.Replies.Count >= MaxThreadReplies)
                post.Replies[MaxThreadReplies - 1] = official;
            else
                post.Replies.Add(official);
        }

        internal static void WriteThread(StringBuilder sb, CommunityPost p)
        {
            if (p.Replies.Count == 0 && string.IsNullOrEmpty(p.TopicTag) && p.ActionGameId < 0) return;
            sb.Append("V2THREAD\t").Append(Pack(p.TopicTag)).Append('\t').Append(p.ActionGameId).Append('\t').Append(p.ActionTaken ? 1 : 0);
            for (int i = 0; i < Math.Min(MaxThreadReplies, p.Replies.Count); i++)
            {
                var r = p.Replies[i];
                sb.Append('\t').Append(Pack(r.Author)).Append('\t').Append(Pack(r.Role)).Append('\t').Append(Pack(r.Body))
                  .Append('\t').Append(r.Sentiment).Append('\t').Append(r.Likes);
            }
            sb.AppendLine();
        }

        internal static void ReadThread(CommunityPost post, string[] c)
        {
            if (c.Length < 4 || (c.Length - 4) % 5 != 0) return;
            int id;
            post.TopicTag = Unpack(c[1]);
            if (int.TryParse(c[2], out id) && id >= 0) post.ActionGameId = id;
            post.ActionTaken = c[3] == "1";
            post.Replies.Clear();
            for (int i = 4; i + 4 < c.Length && post.Replies.Count < MaxThreadReplies; i += 5)
            {
                int sentiment, likes;
                if (!int.TryParse(c[i + 3], out sentiment) || !int.TryParse(c[i + 4], out likes)) continue;
                string body = Unpack(c[i + 2]);
                if (body.Length == 0 || body.Length > 1250) continue;
                post.Replies.Add(new CommunityReply { Author = Unpack(c[i]), Role = Unpack(c[i + 1]), Body = body,
                    Sentiment = Math.Sign(sentiment), Likes = Math.Max(0, likes) });
            }
            RefreshLegacySeedReplies(post);
        }
    }
}
