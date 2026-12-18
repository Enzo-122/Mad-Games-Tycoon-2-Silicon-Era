using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        private const int QuoteWindow = 13;
        private const int SoftPostInterval = 4;
        private static readonly List<double> ForumQuotes = new List<double>(QuoteWindow);
        private static int _stockStreakWeeks, _lossChatterTier, _rallyChatterTier;
        private static int _lastStockPostWeek = -1;
        private static bool _chopPosted, _reboundPosted;
        private static string _lastStockVoice;

        private static void ResetInvestorQuotes()
        {
            ForumQuotes.Clear();
            _stockStreakWeeks = _lossChatterTier = _rallyChatterTier = 0;
            _lastStockPostWeek = -1;
            _chopPosted = _reboundPosted = false;
            _lastStockVoice = null;
        }

        private static bool ValidQuote(double price)
        {
            return price > 0 && !double.IsInfinity(price) && !double.IsNaN(price);
        }

        private static double ForumDrawdown()
        {
            if (ForumQuotes.Count < 2) return 0;
            double current = ForumQuotes[ForumQuotes.Count - 1], peak = current;
            foreach (double quote in ForumQuotes) peak = Math.Max(peak, quote);
            return 1d - current / peak;
        }

        private static bool FourWeekChange(out double change)
        {
            change = ForumQuotes.Count >= 5 ? ForumQuotes[ForumQuotes.Count - 1] / ForumQuotes[ForumQuotes.Count - 5] - 1 : 0;
            return ForumQuotes.Count >= 5 && !double.IsInfinity(change);
        }

        private static void AppendForumQuote(double price)
        {
            if (ForumQuotes.Count == QuoteWindow) ForumQuotes.RemoveAt(0);
            ForumQuotes.Add(price);
        }

        private static double StreakChange(int weeks)
        {
            int start = Math.Max(0, ForumQuotes.Count - 1 - weeks);
            return ForumQuotes[ForumQuotes.Count - 1] / ForumQuotes[start] - 1;
        }

        private static bool IsChoppy()
        {
            double change;
            if (!FourWeekChange(out change) || Math.Abs(change) > .025d) return false;
            int up = 0, down = 0;
            for (int i = ForumQuotes.Count - 4; i < ForumQuotes.Count; i++)
            {
                double step = ForumQuotes[i] / ForumQuotes[i - 1] - 1;
                if (Math.Abs(step) > .035d) return false;
                if (step > .001d) up++;
                if (step < -.001d) down++;
            }
            return (up != 0 && down != 0) || up + down <= 1;
        }

        private static void OnForumQuote(mainScript m, int week, double previous, double price)
        {
            // A quote carried across a market closure is a comparison price only.
            // A four-week return still requires five consecutive traded weeks.
            bool hasTradingBaseline = ForumQuotes.Count != 0;
            double previousDrawdown = ForumDrawdown();
            int previousStreak = _stockStreakWeeks;
            AppendForumQuote(price);
            int direction = Math.Sign(_stockChange);
            _stockStreakWeeks = direction == 0 ? 0 :
                direction * (direction == Math.Sign(previousStreak) ? Math.Min(Math.Abs(previousStreak) + 1, 48000) : 1);
            double drawdown = hasTradingBaseline ? ForumDrawdown() : Math.Max(0, 1d - price / previous);
            if (drawdown < .025d && _stockStreakWeeks >= 0) _lossChatterTier = 0;
            if (_stockStreakWeeks <= 0) _rallyChatterTier = 0;
            if (_stockStreakWeeks <= -3) _reboundPosted = false;
            bool rebound = !_reboundPosted && _stockChange >= .02d && previousDrawdown >= .075d &&
                (previousStreak <= -3 || (previousStreak <= -1 && previousDrawdown >= .12d));

            int lossTier = 0, rallyTier = 0;
            if (_stockStreakWeeks <= -3 && StreakChange(-_stockStreakWeeks) <= -.05d)
                lossTier = drawdown >= .32d || _stockStreakWeeks <= -12 ? 4 :
                    drawdown >= .22d || _stockStreakWeeks <= -8 ? 3 : drawdown >= .12d || _stockStreakWeeks <= -5 ? 2 : 1;
            if (_stockStreakWeeks >= 3 && StreakChange(_stockStreakWeeks) >= .05d)
                rallyTier = _stockStreakWeeks >= 8 ? 3 : _stockStreakWeeks >= 5 ? 2 : 1;

            bool major = Math.Abs(_stockChange) > .08000001d;
            bool chop = IsChoppy();
            if (!chop) _chopPosted = false;
            string action;
            if (major) action = direction > 0 ? "stock.up" : "stock.down";
            else
            {
                // A reversal is edge-triggered. The previous slide post must not swallow it.
                if (!rebound && _lastStockPostWeek >= 0 && week - _lastStockPostWeek < SoftPostInterval) return;
                if (rebound) action = "stock.rebound";
                else if (lossTier > _lossChatterTier) action = "stock.slide";
                else if (rallyTier > _rallyChatterTier) action = "stock.rally";
                else if (chop && !_chopPosted) action = "stock.chop";
                else return;
            }

            string mood;
            if (rebound)
            {
                mood = "relief";
                _reboundPosted = true;
            }
            else if (action == "stock.chop")
            {
                mood = "chop";
                _chopPosted = true;
            }
            else if (direction > 0) mood = "greed";
            else if (drawdown >= .15d && _stockStreakWeeks <= -2 && IsVoiceMood(_lastStockVoice, "panic"))
                mood = "dip";
            else mood = "panic";

            _lossChatterTier = Math.Max(_lossChatterTier, lossTier);
            _rallyChatterTier = Math.Max(_rallyChatterTier, rallyTier);
            string voice = ChooseStockVoice(mood, week, drawdown);
            _lastStockPostWeek = week;
            _lastStockVoice = voice;
            if (major)
            {
                int delta = Math.Min(25, 7 + (int)Math.Min(18, Math.Abs(_stockChange) * 40));
                ApplyPulse(m, action, m.GetCompanyName(), "", direction > 0 ? 3 : -4, direction * delta, voice);
            }
            else
            {
                var post = NewPost(m, PostKind.InvestorForum, action, m.GetCompanyName(), "", 0, false, voice);
                post.Sentiment = action == "stock.chop" ? 0 : direction;
                WorldState.AddPost(post);
                Touch();
                QueueOpinion(m, null, post, CalendarWeek(m));
            }
        }

        private static void WriteInvestorQuotes(StringBuilder sb)
        {
            if (ForumQuotes.Count == 0) return;
            sb.Append("OPQUOTE\t1\t").Append(_stockStreakWeeks).Append('\t').Append(_lossChatterTier)
              .Append('\t').Append(_rallyChatterTier).Append('\t').Append(_lastStockPostWeek)
              .Append('\t').Append(_chopPosted ? 1 : 0).Append('\t').Append(_reboundPosted ? 1 : 0)
              .Append('\t').Append(_lastStockVoice ?? "");
            foreach (double quote in ForumQuotes) sb.Append('\t').Append(quote.ToString("R", Inv));
            sb.AppendLine();
        }

        private static void ReadInvestorQuotes(string[] c)
        {
            if (c.Length < 10 || c.Length > 9 + QuoteWindow || c[1] != "1") return;
            int streak, loss, rally, lastPost;
            if (!int.TryParse(c[2], out streak) || streak < -48000 || streak > 48000 ||
                !int.TryParse(c[3], out loss) || loss < 0 || loss > 4 ||
                !int.TryParse(c[4], out rally) || rally < 0 || rally > 3 ||
                !int.TryParse(c[5], out lastPost) || lastPost < -1 || lastPost > _stockWeek) return;

            var quotes = new List<double>(QuoteWindow);
            for (int i = 9; i < c.Length; i++)
            {
                double quote;
                if (!double.TryParse(c[i], NumberStyles.Float, Inv, out quote) || !ValidQuote(quote)) return;
                quotes.Add(quote);
            }
            if (quotes[quotes.Count - 1] != _stockPrice) return;

            ForumQuotes.Clear();
            ForumQuotes.AddRange(quotes);
            _stockStreakWeeks = streak;
            _lossChatterTier = loss;
            _rallyChatterTier = rally;
            _lastStockPostWeek = lastPost;
            _chopPosted = c[6] == "1";
            _reboundPosted = c[7] == "1";
            _lastStockVoice = StockVoices.ContainsKey(c[8]) ? c[8] : null;
        }

        private sealed class InvestorVoice
        {
            internal readonly string Name, EnglishName, Title, EnglishTitle, Body, EnglishBody, AuthorKey;

            internal InvestorVoice(string name, string englishName, string title, string englishTitle, string body, string englishBody)
            {
                Name = name;
                EnglishName = englishName;
                Title = title;
                EnglishTitle = englishTitle;
                Body = body;
                EnglishBody = englishBody;
            }

            internal InvestorVoice(string authorKey, string body, string englishBody)
            {
                AuthorKey = authorKey;
                Body = body;
                EnglishBody = englishBody;
            }
        }

        private static readonly Dictionary<string, InvestorVoice> StockVoices = new Dictionary<string, InvestorVoice>(StringComparer.Ordinal)
        {
            { "greed.0", new InvestorVoice("卖飞又追高", "Sold Too Soon", "{0} 涨成这样，谁还等回调？", "Who’s still waiting for a pullback in {0}?", "{0} 这周 {1}！我刚卖完它就蹿，气得差点把鼠标拍扁。嘴上还在喊等回调，手已经把买入价填得比卖价高了。", "{0} did {1} this week! I sold and it took off. Nearly flattened my mouse. I’m typing “wait for a dip” with a buy order open ABOVE my exit.") },
            { "greed.1", new InvestorVoice("翻倍再叫我", "Wake Me at 2x", "{0}，谁把我的止盈键抠了？", "Who stole my sell button on {0}?", "{0} 本周 {1}。昨天还说涨点就跑，今天我把翻倍后的车都选好了。止盈？等我再做五分钟梦！", "{0} this week: {1}. Yesterday I’d have taken lunch money. Today I’ve picked out the car I’ll buy when this doubles. Take profits? Let me dream for FIVE more minutes!") },
            { "greed.2", new InvestorVoice("全仓梭哈王", "All In Again", "{0} 的车门还开着没？", "Is there still room on the {0} rocket?", "{0} 这周 {1}，刚嫌贵我就怕踏空。说好只买一点，怎么账户里就剩买泡面的钱了？", "{0} put up {1} this week. I blinked and went from “too pricey” to full FOMO. I was only buying a little. Why is my cash balance one pack of noodles?") },
            { "chop.0", new InvestorVoice("盯盘等下班", "Paid to Refresh", "{0} 的横盘能算工龄吗？", "Does watching {0} move sideways count as work?", "{0} 这周 {1}。泡个面回来，图上那条线还没我的面弯。隔壁都跑几轮了，我到底割不割？", "{0} this week: {1}. Made noodles, came back, and my lunch has more curves than this chart. Everything else is moving. Do I cut this thing loose or what?") },
            { "chop.1", new InvestorVoice("洗盘洗秃了", "Shaken Out Bald", "{0}，这是洗盘还是洗我？", "Is {0} shaking out the market or just me?", "{0} 这周 {1}。一想换股它就翘头，一坐稳它又趴下。谁在我椅子底下装了开关？", "{0} this week: {1}. The second I look at another stock it perks up. I sit back down and it flops. Who wired the price to my chair?") },
            { "chop.2", new InvestorVoice("退订不了周线", "Can’t Unsubscribe", "{0} 的周线比我还会摸鱼", "The weekly chart for {0} is slacking harder than I am", "{0} 磨了一周就磨出个 {1}。上去一点喊启动，下来一点喊洗盘。群里吵得像决赛，股价连替补席都没离开。", "All that waiting and {0} gives me {1} this week. One tick up, “breakout!” One down, “shakeout!” Chat’s screaming like it’s the finals. The price hasn’t left the bench.") },
            { "panic.0", new InvestorVoice("山顶站岗老哥", "Marooned at the Top", "{0}，山顶岗哨呼叫地面", "{0} bagholder calling ground control", "{0} 本周 {1}，离最近高点已经跌了 {2}。山顶风真大啊，喊我一起上来的那几个呢？说好一起扛，怎么就我还在站岗！", "{0} this week: {1}, down {2} from the recent high. Freezing up here. Where’s everybody who said we’d ride this out together? Why am I the only one still on this mountain?!") },
            { "panic.1", new InvestorVoice("大饼吃撑了", "Stuffed on Promises", "{0}，董事长你倒是发游戏啊！", "Hey, {0} boss, ship a game already!", "{0} 这周 {1}，离近期高点差了 {2}。董事长，饼画得够开十家面包店了！新游戏呢？我现在看发布会都想哭。", "{0} this week: {1}. We’re {2} off the recent high. Boss, you’ve promised enough pie to open ten bakeries. WHERE’S THE GAME? I could cry every time I see another keynote.") },
            { "panic.2", new InvestorVoice("价值投资（已套牢）", "Long Term by Accident", "{0}，我本来只想做个短线", "I only meant to hold {0} for a day", "{0} 本周 {1}。本来想赚个游戏钱，现在连豪华版都赔进去了。刚才还在劝新人别慌，关了群自己偷偷破防。", "{0} this week: {1}. Came for enough to buy a game, lost the deluxe edition too. Just told a newbie “don’t panic,” muted the chat and had a little meltdown.") },
            { "dip.0", new InvestorVoice("地下室找地板", "Basement Inspector", "{0} 这地板下面还有楼层？", "Is there another floor under {0}?", "{0} 这周 {1}，离高点都跌了 {2} 了。上回抄在半山腰，这回我押它弹一下。先问一句，地下室还有几层？", "{0} this week: {1}, off {2} from the high. My last dip buy was halfway down the cliff. I’m betting on a bounce again. Quick question: how many basements does this place have?") },
            { "dip.1", new InvestorVoice("反弹赌一把", "One More Bounce", "{0}，我就赌这一把……再一把", "{0}, one last bet. OK, one more.", "{0} 本周 {1}，比近期高点低了 {2}。再弹一下我就能回本，弹两下我就能吹一年。算盘打得震天响，就是股价没听见。", "{0} this week: {1}, down {2} from the high. One bounce and I’m even. Two and I’ll brag for a year. My calculator’s going wild. Nobody told the stock.") },
            { "dip.2", new InvestorVoice("抄底手欠", "Serial Dip Catcher", "{0}，这次该轮到我猜对了吧", "Surely I get one right on {0}?", "{0} 这周 {1}，现在比近期高点低 {2}。脑子喊我别接飞刀，手已经在试接了。赌对了吃大餐，赌错了我去食堂加班端盘子！", "{0} this week: {1}, off {2} from the high. Brain says “falling knife.” Hands say “catch!” If it bounces I’m eating out. If not I’m working the dinner shift.") },
            { "relief.0", new InvestorVoice("差点割在地板", "Almost Sold the Low", "{0}，还好我昨晚忘了密码", "Thank goodness I forgot my {0} password", "{0} 本周 {1}！昨晚差点割肉，今天抱着屏幕笑出了声。离近期高点还差 {2}，我已经开始嫌自己买少了！", "{0} this week: {1}! Almost bailed last night. Today I’m hugging my monitor. Still {2} below the recent high and I’m already mad I didn’t buy more!") },
            { "relief.1", new InvestorVoice("解套排号中", "In Line to Break Even", "{0}，还真给我等见反弹了", "{0} bounced! I lived to see it!", "{0} 这周 {1}，股吧连潜水的都在发烟花。离近期高位还有 {2}，那篇写了一半的告别帖先存草稿，今晚加菜！", "{0} did {1} this week. Even the lurkers are posting fireworks. Still {2} off the high, so my farewell post stays in drafts. I’m ordering dessert!") },
            { "relief.2", new InvestorVoice("红了先截图", "Screenshot It Quick", "{0}，这根救命线我先存了", "Saving this miracle candle on {0}", "{0} 本周 {1}！昨天还发誓回本就跑，今天刚喘过气就想再翻倍。谁把我昨天的帖子顶上来了，快删掉！", "{0} this week: {1}! Yesterday I swore I’d run if I got my money back. Today I can breathe again and I want a double. Who just bumped my old post? DELETE IT!") },
        };

        private static readonly Dictionary<string, InvestorVoice> FinancialVoices = new Dictionary<string, InvestorVoice>(StringComparer.Ordinal)
        {
            { "dlc.hit", new InvestorVoice("greed.0", "{0} 这波 {1} 联动把两个圈子都拉回来了，我昨晚挂的卖单还能撤吗？", "{0} has two fandoms buzzing over {1}. Can I still cancel last night’s sell order?") },
            { "dlc.flop", new InvestorVoice("panic.0", "{0}，{1} 这种换皮也敢卖？我看着自己的持仓快哭了！", "{0}, you charged for a reskin of {1}? I’m staring at my shares trying not to cry.") },
            { "store.open", new InvestorVoice("greed.2", "{0} 的 {1} 开张了！今晚别问我估值，我在数排队的人。", "{0} just opened {1}! Forget the spreadsheets tonight. I’m counting people in line.") },
            { "store.upgrade", new InvestorVoice("relief.0", "{0} 给 {1} 升级了。广告都看三遍了，等着看分成入账！", "{0} upgraded {1}. I’ve seen the ad three times. Show me those commissions!") },
            { "store.sale", new InvestorVoice("greed.1", "{0} 在 {1} 开大促。我买了六款，算不算亲手把股价往上抬？", "{0} kicked off a sale on {1}. I bought six games. Does that count as propping up the stock?") },
            { "store.gift", new InvestorVoice("chop.0", "{0} 在 {1} 烧钱换用户。游戏我领了，股东的心也在滴血。", "{0} is burning cash for signups on {1}. Claimed my game. My shareholder heart hurts.") },
            { "creator.sponsor", new InvestorVoice("chop.2", "{0} 又给 {1} 买曝光了。这次能不能把围观的人变成买家？", "{0} paid to get eyes on {1}. Any chance those viewers actually buy it?") },
            { "creator.flop", new InvestorVoice("panic.2", "{0} 花钱让全网看 {1} 翻车？董事长，你替我看看账户吧！", "{0} paid to show the world what’s wrong with {1}? Boss, you can check my portfolio for me!") },
            { "creator.viral", new InvestorVoice("greed.0", "{0} 的 {1} 霸屏了！谁昨晚劝我止盈的？出来聊聊！", "{0} is everywhere thanks to {1}! Who told me to take profits last night? Let’s talk.") },
            { "creator.direct", new InvestorVoice("greed.1", "{0} 刚亮出 {1}。我明明来挑毛病，怎么又开始盼开盘了？", "{0} just showed {1}. I came to nitpick. Why am I counting down to the opening bell?") },
            { "creator.invest", new InvestorVoice("chop.1", "{0} 把直播合作升到 {1} 级。会员分成快点到账，我先把计算器拿出来！", "{0} took streaming to level {1}. Bring on that membership money. I’ve got my calculator ready!") },
            { "invest.invite", new InvestorVoice("greed.0", "{0} 拉来 {1} 持股 {2}。牌子是挺响，下一次开销和收入摆到一张表上，我再决定这掌声拍多久。", "{0} brought in {1} for a {2} stake. Big name, sure. Put the next round of costs and income on one page and I’ll know how long to keep clapping.") },
            { "invest.synergy", new InvestorVoice("greed.1", "{1} 的类型经验用在了《{2}》上。{0}，我已经把这游戏记下了，下次贴销量别只挑最顺眼那天。", "{1} put its genre know-how into {2}. I’ve made a note of it, {0}. When the sales figures come out, try showing more than the nicest-looking day.") },
            { "invest.dividend", new InvestorVoice("chop.2", "{0} 给 {1} 付了 {2} 季度分红。人家领钱，我在这儿琢磨下一款游戏还剩多少预算，怎么我比领钱的人还忙？", "{0} paid {1} a {2} quarterly dividend. They collect the money and I sit here wondering what’s left in the next game’s budget. Why am I the busy one?") },
            { "invest.missed", new InvestorVoice("panic.2", "{0} 欠 {1} 的 {2} 季度分红没按期到。你说我急？搁你坐到饭点还没见上菜，你能不问一声吗？", "The {2} quarterly dividend from {0} to {1} missed its due date. Impatient? You’d ask a question too if dinner time passed and nothing came out of the kitchen.") },
            { "invest.loss", new InvestorVoice("panic.1", "{0} 本季净亏 {2}，{1} 也没分红。公告看到这句我就把手从刷新键上拿开了。今天看再多遍，这账也不会自己变好。", "{0} posted a net loss of {2} this quarter, and {1} got no payout. That’s where I took my hand off refresh. The books won’t fix themselves if I reread them.") },
            { "invest.buyback", new InvestorVoice("chop.0", "{0} 花了 {2} 回购 {1} 的股份。以后少一家等分红，行。眼下先让我缓口气，这现钱花出去可是实打实的。", "{0} spent {2} buying out {1}. Fine, one fewer shareholder waiting for a payout. Give me a minute to catch my breath. That cash is already out the door.") },
        };

        private static bool IsVoiceMood(string voice, string mood)
        {
            return voice != null && voice.StartsWith(mood + ".", StringComparison.Ordinal);
        }

        private static string ChooseStockVoice(string mood, int week, double drawdown)
        {
            // A full recovery gets the relief voice that does not imply a remaining gap.
            if (mood == "relief" && drawdown < .0005d) return "relief.2";
            int index = (week + Math.Abs(_stockStreakWeeks)) % 3;
            string voice = mood + "." + index.ToString(Inv);
            return voice == _lastStockVoice ? mood + "." + ((index + 1) % 3).ToString(Inv) : voice;
        }

        private static bool TryGetInvestorVoice(CommunityPost post, out InvestorVoice voice)
        {
            voice = null;
            return post.Kind == PostKind.InvestorForum && !post.OpinionBrief && !string.IsNullOrEmpty(post.OpinionVoice) &&
                (StockVoices.TryGetValue(post.OpinionVoice, out voice) || FinancialVoices.TryGetValue(post.OpinionVoice, out voice));
        }

        private static string InvestorAuthor(InvestorVoice voice)
        {
            if (voice.AuthorKey != null) voice = StockVoices[voice.AuthorKey];
            return Copy(voice.Name, voice.EnglishName);
        }

        private static string InvestorBody(CommunityPost post, InvestorVoice voice)
        {
            if (voice.AuthorKey != null)
                return Copy(voice.Body, voice.EnglishBody, post.OpinionCompany, ResolveName(post.OpinionSubject),
                    ResolveName(post.OpinionDetail));
            return Copy(voice.Body, voice.EnglishBody, post.OpinionCompany, PriceChange(post.OpinionStockChange),
                UnsignedPercent(post.OpinionDrawdown, CultureInfo.CurrentCulture));
        }

        private static string UnsignedPercent(double value, CultureInfo culture)
        {
            return (value * 100d).ToString("0.0", culture) + "%";
        }

        private static string EnglishPercent(double value)
        {
            return (value * 100d).ToString("+0.0;-0.0;0.0", Inv) + "%";
        }

        internal static string InvestorVoicePrompt(CommunityPost post)
        {
            InvestorVoice voice;
            if (!TryGetInvestorVoice(post, out voice)) return "";
            string moodCode = post.OpinionVoice;
            string persona;
            if (voice.AuthorKey != null)
            {
                persona = "A familiar retail investor reacting to the concrete corporate event with dry humor or impatience. Keep the confirmed terms.";
                voice = StockVoices[voice.AuthorKey];
            }
            else if (IsVoiceMood(moodCode, "greed"))
                persona = "Greed and FOMO: a giddy momentum chaser, shamelessly scared of missing another jump.";
            else if (IsVoiceMood(moodCode, "chop"))
                persona = "Impatient chop: a bored chart-watcher rolling their eyes at false starts and sideways weeks.";
            else if (IsVoiceMood(moodCode, "panic"))
                persona = "Panic and rage: a bruised, loud holder venting at the chart or the chair, sounding angry or genuinely dejected.";
            else if (IsVoiceMood(moodCode, "dip"))
                persona = "Reckless dip buyer: a stubborn bottom picker joking about their own gambler's logic.";
            else
                persona = "Relief and euphoria: an exuberant survivor celebrating the bounce after the drop without assuming full recovery.";

            int stockStreakWeeks = post.OpinionUpWeeks - post.OpinionDownWeeks;
            return "Voice code: " + moodCode + "\nHandle: " + voice.EnglishName + "\nPersona: " + persona +
                "\nPlayer company: " + post.OpinionCompany +
                "\nLatest observed weekly move: " + (post.OpinionStockKnown ? EnglishPercent(post.OpinionStockChange) : "n/a") +
                "\nConsecutive weekly moves (positive up, negative down, 0 flat): " +
                    (post.OpinionStockKnown ? stockStreakWeeks.ToString(Inv) : "n/a") +
                "\nFour-week price change (five consecutive quotes required): " +
                    (post.OpinionHas4W ? EnglishPercent(post.OpinionPct4W) : "n/a") +
                "\nDrawdown from recent quote-window high: " +
                    (post.OpinionStockKnown ? UnsignedPercent(post.OpinionDrawdown, Inv) : "n/a") +
                "\nRender as one person's lively post. Keep event and quote facts accurate; avoid invented holdings, personal losses, " +
                "transactions, accusations, threats, slurs, or profanity. The positive streak during a bounce is the current streak.";
        }
    }
}
