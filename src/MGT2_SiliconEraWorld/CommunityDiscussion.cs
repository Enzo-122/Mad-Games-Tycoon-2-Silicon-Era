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

        private static readonly string[] InvestorRoles = { "价值派", "短线客", "套牢老股民", "财务党", "空头" };
        private static readonly string[] PlayerRoles = { "系列老粉", "新玩家", "考据党", "观望买家" };
        private static readonly string[] InvestorAuthors = { "ValueLedger", "OpenBell", "StillHolding", "CashFlow", "BearCase" };
        private static readonly string[] PlayerAuthors = { "OldSave", "FirstRun", "FrameByFrame", "DemoFirst" };

        internal static string CommunityText(string source) { return NativeOptimizationWindow.TranslateForBridge(source); }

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
        }

        private static string ThreadTag(CommunityPost post)
        {
            string key = post.OpinionAction ?? "";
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
            if (post.Replies.Count != 0) return;
            bool investor = post.Kind == PostKind.InvestorForum;
            string[] roles = investor ? InvestorRoles : PlayerRoles, authors = investor ? InvestorAuthors : PlayerAuthors;
            string key = post.OpinionAction ?? "";
            string[] lines = investor ? InvestorThreadLines(key) : PlayerThreadLines(key);
            for (int i = 0; i < lines.Length; i++)
                post.Replies.Add(new CommunityReply { Author = authors[i], Role = roles[i], Body = lines[i],
                    Sentiment = i == 0 ? 1 : i == 1 ? -1 : i == 2 ? 0 : i == 3 ? 1 : -1,
                    Likes = 4 + (post.Upvotes + 13 * i) % (29 + 13 * i) });
        }

        private static string[] InvestorThreadLines(string key)
        {
            string first = "先把短线情绪放下，我只看这事能不能变成经常性收入。";
            string second = "等季报出来就晚了。我先盯开盘的量，没放量就不追。";
            string third = "我从上次的高点拿到现在，别一涨就对我们说解套在即。";
            string fourth = "看现金流和毛利一起走。只有营收涨，利润薄了也白搭。";
            string fifth = "你们把最好的一种结果都算进去了，我等一次预期落空。";
            if (key == "stock.split" || key == "stock.reversesplit")
            {
                first = "同一块饼切得更碎或更大，先算持股比例有没有变。";
                fourth = "看调整后的成交额与买卖价差，单看股数会误判。";
            }
            else if (key == "stock.chop" || key == "stock.slide" || key == "stock.rebound" || key == "stock.down")
            {
                second = "我只准备小仓试一次反弹，破前低就走。";
                fifth = "低点反弹得再快，也得看看离前高还有多远。";
            }
            else if (key == "stock.up" || key == "stock.rally" || key == "forbes")
            {
                third = "前面几轮高点都有人接盘，这回我先把套住的仓位减一点。";
                fourth = "市值要靠未来利润兑现，把手里的 IP 和现金一起估一遍。";
            }
            else if (key.StartsWith("launch.", StringComparison.Ordinal) || key.StartsWith("revive.", StringComparison.Ordinal)
                || key.StartsWith("classic.", StringComparison.Ordinal))
            {
                first = "首周热度只能看开局，我更想知道第八周还卖多少。";
                fourth = "把宣发和退款算进去，再看本作有多少利可以兑现。";
            }
            else if (key.StartsWith("parent.", StringComparison.Ordinal) || key.StartsWith("invest.", StringComparison.Ordinal))
                fourth = "渠道和注资是好事，先把要交出去的长期分成算清楚。";
            else if (key.StartsWith("ai.", StringComparison.Ordinal) || key.StartsWith("hardware.", StringComparison.Ordinal))
                fourth = "只看订单会高估利润，把算力、电费和交付排期都写进模型。";
            return new[] { first, second, third, fourth, fifth };
        }

        private static string[] PlayerThreadLines(string key)
        {
            if (key == "egg.find") return new[] { "我翻出前作存档对了三遍，这个位置确实藏着线索。", "会不会只是复用素材？有人能录下完整触发过程吗？",
                "先别贴结局。把触发条件和对照截图放一起，我们来复现。", "我还没买，看完这串讨论反倒想亲自找一次。" };
            if (key.StartsWith("classic.", StringComparison.Ordinal)) return new[] { "我签了。原来的攻略还留着，真能再玩就值了。",
                "翻新画面可以，原来的操作和配乐可别一起改掉。", "做复刻也行，先让新人有合法渠道买到这款。", "希望先给可玩的版本，等过几次空头承诺了。" };
            if (key.StartsWith("revive.", StringComparison.Ordinal)) return new[] { "当年的攻略本还在抽屉里，我就想看招牌玩法留下了多少。",
                "我没玩过前作，希望开场能把旧设定交代清楚。", "先对照玩法和关卡，再决定这次回归值不值。", "续作要有新东西，反复翻出旧梗我可不会买单。" };
            return new[] { "我会为了工作室之前的作品多给一次机会。", "我先等实机演示，排期和预告都当不了试玩。",
                "把公告和旧消息放一起看，有实质变化再下结论。", "有人只看热度，我更关心几周后还剩什么值得玩。" };
        }

        internal static void ApplyGeneratedReplies(CommunityPost post, string[] copy)
        {
            PopulateReplies(post);
            int[] sentiments = { 1, -1, 0, -1 };
            for (int i = 0; i < 4; i++)
            {
                post.Replies[i].Body = copy[i + 2];
                post.Replies[i].Sentiment = sentiments[i];
            }
            if (post.Replies.Count == 5 && post.Kind == PostKind.InvestorForum)
                post.Replies.RemoveAt(4);
        }

        internal static IList<CommunityReply> VisibleReplies(CommunityPost post)
        {
            if (!post.FromLlm || GeneratedLanguageMatches(post) || string.IsNullOrEmpty(post.OpinionAction))
                return post.Replies;
            var copy = new CommunityPost { Kind = post.Kind, OpinionAction = post.OpinionAction, Upvotes = post.Upvotes };
            PopulateReplies(copy);
            foreach (CommunityReply reply in post.Replies)
                if (reply.Role == "工作室官方") copy.Replies.Add(reply);
            return copy.Replies;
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
            PopulateReplies(post);
            if (post.Replies.Count >= 6) return;
            post.Replies.Add(new CommunityReply { Author = "", Role = "工作室官方", Sentiment = 1, Likes = post.Upvotes / 3,
                Body = post.OpinionAction == "classic.ask" ? "签名收到了。我们承诺在 144 周内发售本系列的新作、重制或复刻。" :
                "感谢大家考据。触发线索是制作组特意留给细心玩家的，欢迎分享你的发现。" });
        }

        internal static void WriteThread(StringBuilder sb, CommunityPost p)
        {
            if (p.Replies.Count == 0 && string.IsNullOrEmpty(p.TopicTag) && p.ActionGameId < 0) return;
            sb.Append("V2THREAD\t").Append(Pack(p.TopicTag)).Append('\t').Append(p.ActionGameId).Append('\t').Append(p.ActionTaken ? 1 : 0);
            for (int i = 0; i < Math.Min(6, p.Replies.Count); i++)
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
            for (int i = 4; i + 4 < c.Length && post.Replies.Count < 6; i += 5)
            {
                int sentiment, likes;
                if (!int.TryParse(c[i + 3], out sentiment) || !int.TryParse(c[i + 4], out likes)) continue;
                string body = Unpack(c[i + 2]);
                if (body.Length == 0 || body.Length > 1250) continue;
                post.Replies.Add(new CommunityReply { Author = Unpack(c[i]), Role = Unpack(c[i + 1]), Body = body,
                    Sentiment = Math.Sign(sentiment), Likes = Math.Max(0, likes) });
            }
        }
    }
}
