using System;
using System.Collections.Generic;
using System.Globalization;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        private sealed class Article
        {
            internal string Title, EnglishTitle;
            internal string[] Perspectives;
        }

        private static string Copy(string source, string english, params object[] args)
        {
            string localized = NativeOptimizationWindow.TranslateForBridge(source);
            string language = AiReviewEngine.DetectActiveLang();
            bool usesHan = language.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ||
                language.StartsWith("ja", StringComparison.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(localized) || (!usesHan && HasHan(localized))) localized = english;
            // UI callers sometimes select a localized format before supplying values.
            if (args == null || args.Length == 0) return localized;
            try { return string.Format(CultureInfo.CurrentCulture, localized, args); }
            catch (FormatException) { return string.Format(CultureInfo.CurrentCulture, english, args); }
        }

        internal static bool HasHan(string text)
        {
            foreach (char letter in text)
                if (letter >= '\u3400' && letter <= '\u9fff') return true;
            return false;
        }

        private static string Render(Article a, int field, string subject, string detail)
        {
            if (field == 0 || field == 2) return Copy(a.Title, a.EnglishTitle, subject, detail);
            int index = field == 1 ? 0 : 2;
            return Copy(a.Perspectives[index], a.Perspectives[index + 1], subject, detail);
        }

        private static Dictionary<string, Article> BuildArticles()
        {
            var perspectives = new Dictionary<string, string[]>
            {
                { "viral", new[] { "评论区在讨论《{0}》直播热点消退后，还能不能把第一次试玩的人留下来。", "Players are asking whether {0} can keep its new audience after the stream-driven buzz fades.", "股民在等《{0}》的直播曝光转化为销量，也在盯追加推广的成本。", "Investors are watching whether the stream drives more sales of {0} and what any extra promotion costs." } },
                { "poach", new[] { "玩家在追问 {0} 的人才争夺会不会拖慢制作，尤其关心已经公开的项目。", "Players want to know whether the staffing fight involving {0} will delay the projects already announced.", "散户担心 {0} 引发的人员流动推高留才支出，并把下一次发售推迟。", "Shareholders are pricing in higher retention costs and a possible release delay after the staffing dispute involving {0}." } },
                { "anti", new[] { "开发者盯着行业问询，想知道跨平台互通和抽成条款会不会变化。", "Developers are watching the hearing to see if cross-platform access or commission terms will change.", "股吧在算这次监管问询带来的法务开支，也关注平台协议会不会重谈。", "The forum is tracking legal costs from the regulatory inquiry and the chances of platform contracts being renegotiated." } },
                { "leak", new[] { "玩家正在逐帧看泄露内容，想知道哪些设计会在发售时留下。", "Players are combing through the leaked material to see which designs will make the final cut.", "股吧仍在等正式宣发；泄露素材带来关注，也打乱了原先的宣发节奏。", "The investor forum is waiting for a proper reveal. The leak brings attention and disrupts the original marketing schedule." } },
                { "troll", new[] { "玩家盯着开发排期，担心专利争端会让期待的玩法迟迟见不到。", "Players are watching the development schedule, worried the patent fight will delay features they have been waiting for.", "股民关注法务成本、受影响项目的发售日期，以及是否还有后续索赔。", "Investors are tracking legal costs, affected release dates and the possibility of follow-on claims." } },
                { "taunt", new[] { "{0} 的粉丝和工作室的玩家都在翻旧作，等下一款游戏给出实绩。", "Fans on both sides of the row with {0} are revisiting the back catalogue while they wait for the next game to settle it.", "分析帖把与 {0} 的公开交锋视作获客机会，同时也留意发行合作会不会受影响。", "An investor thread sees the public clash with {0} as a chance to attract new customers and is watching for strain on publishing deals." } },
                { "retro", new[] { "老玩家正在分享存档和攻略，也在争论这次怀旧活动值不值得参与。", "Longtime fans are sharing save files and guides and debating whether the anniversary plans are worth their time.", "散户想看经典作品能带来多少额外收入，以及老IP回暖能否维持到下一部。", "Shareholders want to know how much the back catalogue can earn and whether revived interest will last until the next entry." } },
                { "indie", new[] { "关注独立游戏节的玩家正在讨论工作室会给小团队和新作品多少展示机会。", "Showcase regulars are asking how much room the studio will make for small teams and new games.", "股吧关注参展开支，也留意这次活动能否带来新的发行合作。", "The forum is weighing showcase costs against the chance of picking up new publishing partners." } },
                { "patent", new[] { "玩家围绕《{0}》的专利争端激烈争论：熟悉的玩法会不会因此被其他开发者避开？", "Players are arguing over the patent for {0}. Will other developers now steer clear of the familiar mechanic?", "股民正在重估《{0}》的授权价值，同时把后续诉讼计入风险。", "Investors are reassessing the licensing value of {0} and factoring in further litigation risk." } },
                { "cross", new[] { "两边玩家已经在列《{0}》和 {1} 联动的愿望清单，最在意老角色能否保留原本特色。", "Fans of {0} and {1} are already swapping crossover wish lists, with familiar characters and their original traits high on the list.", "散户会盯《{0}》与 {1} 能否互导受众，以及热度过后授权收入能不能持续。", "Investors want to see whether {0} and {1} can share audiences and keep licensing revenue coming after the buzz dies down." } },
                { "adapt", new[] { "《{0}》的老玩家在逐场讨论影视改编，最在意原作情节保留了多少。", "Longtime fans of {0} are picking apart the adaptation scene by scene to see how much of the original story survives.", "股吧在等《{0}》的影视观众回流，关注改编能否带来后续授权和原作销量。", "The forum is watching for viewers of the {0} adaptation to buy the original and draw further licensing deals." } },
                { "brand", new[] { "《{0}》的玩家在问联名硬件值不值得买，也想知道后续会有哪些地区能买到。", "Players of {0} are debating whether the branded hardware is worth buying and asking which regions will get it.", "散户会跟踪《{0}》联名合约的回款速度与每周版税。", "Shareholders are tracking how quickly the {0} co-branding deal pays out and how much weekly royalty income it brings in." } },
                { "award", new[] { "玩家翻出《{0}》的评测和提名名单，在讨论年度评奖是否还值得信任。", "Players pulled up the reviews and nominees for {0} and are asking whether they can still trust the annual awards.", "股吧盯着《{0}》相关评奖争议对口碑、在售收入和后续合作的影响。", "Investors are watching how the awards controversy around {0} affects reputation, current sales and future deals." } },
                { "launch", new[] { "玩家拿《{0}》的 {1}/100 评分与自己的体验对照，评论区在逐项聊玩法和完成度。", "Players are comparing their experience of {0} with its {1}/100 review score and trading examples of where the game delivers or falls short.", "散户把《{0}》的 {1}/100 评分纳入首发预测，并在盯热度能否撑过第一个月。", "Investors are factoring the {1}/100 score for {0} into launch forecasts and watching whether demand holds through the first month." } },
                { "disk", new[] { "有人腾出硬盘才装下《{0}》，开始追问补丁与各平台的安装体积。", "Some players had to clear their drives to install {0}. Now they want details on patches and install sizes across platforms.", "股吧关注《{0}》安装门槛能否压低转化率，以及补救补丁会占多少开发时间。", "Investors are watching whether storage requirements hurt conversion for {0} and how much development time will go into fixes." } },
                { "port", new[] { "等了 {1} 周的新平台玩家开始比对《{0}》移植版和原版，特别在意操作与性能。", "After waiting {1} weeks, players on the new platform are comparing the controls and performance of the {0} port with the original.", "市场关注《{0}》这 {1} 周的移植打磨能换来多少新增销量，以及原版热度是否延续。", "Investors are watching how many extra sales those {1} weeks of porting work bring {0} and whether the original keeps selling." } },
                { "stock", new[] { "{0} 的玩家把股价大幅变动和已公布的项目排期放在一起讨论，想知道接下来哪些计划会落地。", "Players are looking at the sharp move in {0} shares alongside the announced schedule and asking which releases are next.", "股吧在讨论 {0} 的这次单周波动能否持续，重点关注下一轮销量和公司现金流。", "The investor forum is debating whether the weekly move in {0} shares will hold, with attention on the next sales figures and company cash flow." } },
                { "invite", new[] { "玩家期待 {0} 带来的类型经验，开始猜它会参与什么新项目。", "Players are hoping {0} brings its genre expertise to a new game and are guessing which one might get the benefit.", "股吧关注 {0} 获得的 {1} 持股，以及本次融资如何影响未来利润分配。", "Investors are weighing the {1} stake held by {0} against the financing and its effect on future profit sharing." } },
                { "synergy", new[] { "喜欢 {0} 作品的玩家在《{1}》里寻找熟悉类型的拿手设计。", "Fans of {0} are looking for familiar genre strengths in {1}.", "散户会用《{1}》的口碑和销售观察 {0} 的类型经验能带来多少回报。", "Shareholders are using the reception and sales of {1} to assess what the expertise from {0} is worth." } },
                { "dividend", new[] { "玩家在讨论股东分红后，接下来的开发项目还能获得多少资源。", "Players are asking how much money will be available for development after shareholder payouts.", "股吧正在核算向 {0} 支付的 {1} 分红，观察余下现金是否足够支持项目。", "Investors are looking at the {1} dividend paid to {0} and the cash left to fund upcoming projects." } },
                { "missed", new[] { "玩家关心分红失约是否会影响与 {0} 合作的游戏。", "Players want to know whether the missed payout could affect games made with {0}.", "应付 {0} 的 {1} 分红未能按期支付，散户正重新评估现金流和合作前景。", "The {1} dividend owed to {0} went unpaid. Investors are reassessing cash flow and the outlook for the partnership." } },
                { "loss", new[] { "看到本季度亏损，玩家在讨论与 {0} 合作的项目是否会调整排期。", "After a losing quarter, players are asking if the schedule for projects involving {0} could change.", "本季度净亏损 {1}，散户在等下一次业绩更新，{0} 本季未获分红。", "The quarter ended with a net loss of {1}. Investors await the next update and {0} receives no dividend this quarter." } },
                { "buyback", new[] { "玩家在讨论 {0} 退出后，后续作品能否延续双方合作时期的类型特色。", "Players are asking whether future releases can keep the genre strengths they associated with the partnership with {0}.", "工作室为回购 {0} 股权支出 {1}。股吧在权衡当期现金消耗与未来少付的分红。", "The studio spent {1} to buy out {0}. Investors are weighing that use of cash against lower future dividend payments." } },
                { "brief", new[] { "{0} 的社区在等下一项公开进展：新作消息、补丁或更明确的发售排期。", "The {0} community is waiting for its next concrete update, whether that is a new project, a patch or a firmer release date.", "股吧把 {0} 的发售表现、现金流和最新行情放在一起，看下周有哪些数据值得跟进。", "The forum is comparing launch results, cash flow and the latest share prices for {0} to see what to follow next week." } },
                { "reject", new[] { "两边粉丝在讨论《{0}》错过 {1} 联动后，还有哪些合作人选。", "Fans of {0} are debating who could be approached after {1} turned down the crossover.", "股吧关注《{0}》失去与 {1} 的合作机会后，原定授权收入能否从别处补上。", "Investors are asking whether {0} can replace the licensing income it could have earned from a deal with {1}." } },
            };
            var result = new Dictionary<string, Article>(StringComparer.Ordinal);
            result.Add("event.0.0", new Article { Title = "《{0}》直播走红，工作室加码宣传", EnglishTitle = "Studio boosts promotion after {0} goes viral on a stream", Perspectives = perspectives["viral"] });
            result.Add("event.0.1", new Article { Title = "《{0}》直播走红后发放社区福利", EnglishTitle = "Studio offers community perks after {0} goes viral", Perspectives = perspectives["viral"] });
            result.Add("event.0.2", new Article { Title = "《{0}》直播走红，工作室选择自然发酵", EnglishTitle = "Studio lets the buzz around {0} spread organically", Perspectives = perspectives["viral"] });
            result.Add("event.1.0", new Article { Title = "应对 {0} 挖角，工作室以奖金留人", EnglishTitle = "Studio offers retention bonuses after poaching by {0}", Perspectives = perspectives["poach"] });
            result.Add("event.1.1", new Article { Title = "工作室公开反击 {0} 的挖角", EnglishTitle = "Studio publicly pushes back on poaching by {0}", Perspectives = perspectives["poach"] });
            result.Add("event.1.2", new Article { Title = "面对 {0} 挖角，工作室按原计划推进", EnglishTitle = "Studio stays the course after poaching by {0}", Perspectives = perspectives["poach"] });
            result.Add("event.2.0", new Article { Title = "反垄断听证会上，工作室倡议开放互通", EnglishTitle = "Studio pushes for interoperability at the antitrust hearing", Perspectives = perspectives["anti"] });
            result.Add("event.2.1", new Article { Title = "工作室聘请律师应对反垄断听证", EnglishTitle = "Studio hires lawyers to respond to the antitrust hearing", Perspectives = perspectives["anti"] });
            result.Add("event.2.2", new Article { Title = "工作室暂未回应反垄断听证", EnglishTitle = "Studio stays quiet on the antitrust hearing", Perspectives = perspectives["anti"] });
            result.Add("event.3.0", new Article { Title = "内容泄露后，工作室公开开发日志", EnglishTitle = "Studio publishes a developer diary after the leak", Perspectives = perspectives["leak"] });
            result.Add("event.3.1", new Article { Title = "内容泄露后，工作室发出下架通知", EnglishTitle = "Studio issues takedown notices after the leak", Perspectives = perspectives["leak"] });
            result.Add("event.3.2", new Article { Title = "内容泄露后，工作室选择静默开发", EnglishTitle = "Studio continues development quietly after the leak", Perspectives = perspectives["leak"] });
            result.Add("event.4.0", new Article { Title = "工作室联合同行击退专利索赔", EnglishTitle = "Studio joins peers to defeat the patent claim", Perspectives = perspectives["troll"] });
            result.Add("event.4.1", new Article { Title = "工作室选择和解，专利纠纷告一段落", EnglishTitle = "Studio settles the patent dispute", Perspectives = perspectives["troll"] });
            result.Add("event.4.2", new Article { Title = "工作室未和解，专利索赔方撤诉", EnglishTitle = "Patent claimant drops the case against the studio", Perspectives = perspectives["troll"] });
            result.Add("event.4.3", new Article { Title = "工作室未和解，法院发布临时禁令", EnglishTitle = "Court issues a temporary injunction in the patent case", Perspectives = perspectives["troll"] });
            result.Add("event.5.0", new Article { Title = "工作室公开回击 {0} 的挑衅", EnglishTitle = "Studio fires back at {0}", Perspectives = perspectives["taunt"] });
            result.Add("event.5.1", new Article { Title = "工作室向 {0} 示好，双方关系回暖", EnglishTitle = "Studio defuses the spat with {0}", Perspectives = perspectives["taunt"] });
            result.Add("event.5.2", new Article { Title = "面对 {0} 的挑衅，工作室把重心放回旗舰作品", EnglishTitle = "Studio doubles down on its flagship after the taunt from {0}", Perspectives = perspectives["taunt"] });
            result.Add("event.6.0", new Article { Title = "工作室为经典作品举办周年巡展", EnglishTitle = "Studio takes its classic games on an anniversary tour", Perspectives = perspectives["retro"] });
            result.Add("event.6.1", new Article { Title = "经典作品推出免费数字纪念特典", EnglishTitle = "Studio releases free digital extras for its classics", Perspectives = perspectives["retro"] });
            result.Add("event.6.2", new Article { Title = "经典IP推出高价收藏周边", EnglishTitle = "Studio releases premium collectibles for a classic series", Perspectives = perspectives["retro"] });
            result.Add("event.7.0", new Article { Title = "工作室确认赞助独立游戏节", EnglishTitle = "Studio sponsors the indie showcase", Perspectives = perspectives["indie"] });
            result.Add("event.7.1", new Article { Title = "工作室以媒体伙伴身份参与独立游戏节", EnglishTitle = "Studio joins the indie showcase as a media partner", Perspectives = perspectives["indie"] });
            result.Add("event.7.2", new Article { Title = "工作室婉拒游戏节邀约，集中开发自家项目", EnglishTitle = "Studio passes on the showcase to focus on development", Perspectives = perspectives["indie"] });
            result.Add("patent.won", new Article { Title = "《{0}》专利诉讼胜诉，对手为 {1}", EnglishTitle = "Studio wins the {0} patent case against {1}", Perspectives = perspectives["patent"] });
            result.Add("patent.lost", new Article { Title = "法院驳回《{0}》针对 {1} 的专利侵权指控", EnglishTitle = "Court dismisses the {0} patent claim against {1}", Perspectives = perspectives["patent"] });
            result.Add("ip.cross", new Article { Title = "《{0}》与 {1} 签下跨厂联动", EnglishTitle = "{0} signs a crossover deal with {1}", Perspectives = perspectives["cross"] });
            result.Add("ip.reject", new Article { Title = "{1} 拒绝与《{0}》联动", EnglishTitle = "{1} turns down a crossover with {0}", Perspectives = perspectives["reject"] });
            result.Add("ip.adapt.hit", new Article { Title = "《{0}》影视改编迎来好评", EnglishTitle = "The screen adaptation of {0} gets a warm reception", Perspectives = perspectives["adapt"] });
            result.Add("crowdfunding.release.miss", new Article {
                Title = "《{0}》发售未达众筹承诺", EnglishTitle = "{0} falls short of its crowdfunding promise",
                Perspectives = new[] {
                    "支持者等到的是 {1}。下次再说能做成神作，我可要先看试玩了。",
                    "We backed this and got {1}. Next time they promise a masterpiece, I want a demo first.",
                    "《{0}》失约，老玩家还愿意为下一作掏钱吗？",
                    "After {0} missed its target, will fans still pay for the next game?"
                }
            });
            result.Add("ip.adapt.miss", new Article { Title = "《{0}》影视改编引发原作粉丝不满", EnglishTitle = "Fans of {0} push back against the screen adaptation", Perspectives = perspectives["adapt"] });
            result.Add("ip.adapt.release", new Article { Title = "《{0}》影视改编正式上映", EnglishTitle = "The screen adaptation of {0} premieres", Perspectives = perspectives["adapt"] });
            result.Add("ip.brand", new Article { Title = "《{0}》签约推出联名硬件", EnglishTitle = "{0} signs a hardware branding deal", Perspectives = perspectives["brand"] });
            result.Add("award.lobby", new Article { Title = "《{0}》的年度评奖公关引来议论", EnglishTitle = "Awards lobbying for {0} draws attention", Perspectives = perspectives["award"] });
            result.Add("award.scandal", new Article { Title = "《{0}》评奖贿赂曝光", EnglishTitle = "Awards bribery exposed for {0}", Perspectives = perspectives["award"] });
            result.Add("award.win", new Article { Title = "《{0}》在年度游戏大奖中获奖", EnglishTitle = "{0} wins at the annual game awards", Perspectives = perspectives["award"] });
            result.Add("award.clear", new Article { Title = "《{0}》结束年度评奖公关", EnglishTitle = "The awards campaign for {0} concludes", Perspectives = perspectives["award"] });
            result.Add("launch.hit", new Article { Title = "《{0}》高分发售，玩家追捧", EnglishTitle = "{0} launches to acclaim", Perspectives = perspectives["launch"] });
            result.Add("launch.cult", new Article { Title = "《{0}》的大胆剧情赢得玩家喝彩", EnglishTitle = "Bold storytelling makes {0} a fan favorite", Perspectives = perspectives["launch"] });
            result.Add("launch.backlash", new Article { Title = "《{0}》叙事争议在发售后升级", EnglishTitle = "Story backlash grows after {0} launches", Perspectives = perspectives["launch"] });
            result.Add("launch.disk", new Article { Title = "《{0}》被玩家戏称为硬盘杀手", EnglishTitle = "Players dub {0} a drive killer", Perspectives = perspectives["disk"] });
            result.Add("launch.port", new Article { Title = "《{0}》错峰移植后登陆新平台", EnglishTitle = "A staggered port brings {0} to a new platform", Perspectives = perspectives["port"] });
            result.Add("stock.up", new Article { Title = "{0} 股价单周走强", EnglishTitle = "{0} shares jump over the week", Perspectives = perspectives["stock"] });
            result.Add("stock.down", new Article { Title = "{0} 股价单周重挫", EnglishTitle = "{0} shares slide over the week", Perspectives = perspectives["stock"] });
            result.Add("stock.rally", new Article { Title = "{0} 股民盯上这波连涨", EnglishTitle = "{0} investors take notice of the winning streak", Perspectives = perspectives["brief"] });
            result.Add("stock.chop", new Article { Title = "{0} 股吧等行情走出方向", EnglishTitle = "{0} investors wait for the chart to pick a direction", Perspectives = perspectives["brief"] });
            result.Add("stock.slide", new Article { Title = "{0} 股价延续跌势", EnglishTitle = "{0} shares extend their slide", Perspectives = perspectives["brief"] });
            result.Add("stock.rebound", new Article { Title = "{0} 股价自近期低位反弹", EnglishTitle = "{0} shares bounce from recent lows", Perspectives = perspectives["brief"] });
            result.Add("invest.invite", new Article { Title = "{0} 成为战略股东", EnglishTitle = "{0} takes a strategic stake", Perspectives = perspectives["invite"] });
            result.Add("invest.synergy", new Article { Title = "战略股东 {0} 的类型专长助力《{1}》", EnglishTitle = "Strategic shareholder {0} lends its genre expertise to {1}", Perspectives = perspectives["synergy"] });
            result.Add("invest.dividend", new Article { Title = "战略股东 {0} 获得季度分红", EnglishTitle = "Strategic shareholder {0} receives a quarterly dividend", Perspectives = perspectives["dividend"] });
            result.Add("invest.missed", new Article { Title = "应付 {0} 的分红未按期支付", EnglishTitle = "The dividend due to {0} goes unpaid", Perspectives = perspectives["missed"] });
            result.Add("invest.loss", new Article { Title = "{0} 持股的公司本季度亏损", EnglishTitle = "The company backed by {0} posts a quarterly loss", Perspectives = perspectives["loss"] });
            result.Add("invest.buyback", new Article { Title = "工作室回购 {0} 所持股权", EnglishTitle = "Studio buys back its stake held by {0}", Perspectives = perspectives["buyback"] });
            result.Add("brief", new Article { Title = "{0} 社区和股吧近况", EnglishTitle = "What players and investors are watching at {0}", Perspectives = perspectives["brief"] });
            result.Add("dlc.hit", new Article { Title = "{0} 联动 DLC 获评 {1} 分", EnglishTitle = "{0} crossover DLC scores {1}", Perspectives = new[] { "我本来只想看个彩蛋，结果连另一边的本体也装好了。", "I went looking for an Easter egg and ended up installing the other game too.", "{0} 这波 {1} 联动把两个圈子都拉回来了，我昨晚挂的卖单还能撤吗？", "{0} has two fandoms buzzing over {1}. Can I still cancel last night’s sell order?" } });
            result.Add("dlc.flop", new Article { Title = "{0} 联动仅获 {1} 分", EnglishTitle = "Just {1} for the {0} crossover", Perspectives = new[] { "贴个标就叫联动？两边的老玩家都想要个说法。", "A logo swap counts as a crossover now? Both fan bases want answers.", "{0}，{1} 这种换皮也敢卖？我看着自己的持仓快哭了！", "{0}, you charged for a reskin of {1}? I’m staring at my shares trying not to cry." } });
            result.Add("store.open", new Article { Title = "{0} 开门营业", EnglishTitle = "{0} opens for business", Perspectives = new[] { "又一个启动器？先让我看看首发阵容。", "Another launcher? Show me the launch lineup first.", "{0} 的 {1} 开张了！今晚别问我估值，我在数排队的人。", "{0} just opened {1}! Forget the spreadsheets tonight. I’m counting people in line." } });
            result.Add("store.upgrade", new Article { Title = "{0} 完成扩建", EnglishTitle = "{0} expands", Perspectives = new[] { "终于不用在几个商店间来回找游戏了。", "Finally, less store hopping to find a game.", "{0} 给 {1} 升级了。广告都看三遍了，等着看分成入账！", "{0} upgraded {1}. I’ve seen the ad three times. Show me those commissions!" } });
            result.Add("store.sale", new Article { Title = "{0} 季节特卖开启", EnglishTitle = "Seasonal sale at {0}", Perspectives = new[] { "愿望单便宜了一半，购物车却比昨天还贵。", "My wishlist is half price. How is my cart more expensive than yesterday?", "{0} 在 {1} 开大促。我买了六款，算不算亲手把股价往上抬？", "{0} kicked off a sale on {1}. I bought six games. Does that count as propping up the stock?" } });
            result.Add("store.gift", new Article { Title = "{0} 免费送游戏", EnglishTitle = "Free game on {0}", Perspectives = new[] { "为免费游戏注册的，顺手把朋友也拉来了。", "Signed up for the free game and dragged my friends along.", "{0} 在 {1} 烧钱换用户。游戏我领了，股东的心也在滴血。", "{0} is burning cash for signups on {1}. Claimed my game. My shareholder heart hurts." } });
            result.Add("creator.sponsor", new Article { Title = "{0} 签下直播合作", EnglishTitle = "Streaming deal for {0}", Perspectives = new[] { "等主播上手，预告片里可看不出操作手感。", "I’ll wait for the stream. Trailers tell me nothing about the controls.", "{0} 又给 {1} 买曝光了。这次能不能把围观的人变成买家？", "{0} paid to get eyes on {1}. Any chance those viewers actually buy it?" } });
            result.Add("creator.flop", new Article { Title = "{0} 直播试玩翻车", EnglishTitle = "{0} falls apart on stream", Perspectives = new[] { "主播当场退游，那段沉默比任何差评都狠。", "The streamer quit on camera. That silence hit harder than any bad review.", "{0} 花钱让全网看 {1} 翻车？董事长，你替我看看账户吧！", "{0} paid to show the world what’s wrong with {1}? Boss, you can check my portfolio for me!" } });
            result.Add("creator.viral", new Article { Title = "{0} 二创刷屏", EnglishTitle = "Fan clips of {0} take off", Perspectives = new[] { "主播还在通宵，玩家已经剪出了十种玩法。", "The stream is still going and fans have already clipped ten ways to play.", "{0} 的 {1} 霸屏了！谁昨晚劝我止盈的？出来聊聊！", "{0} is everywhere thanks to {1}! Who told me to take profits last night? Let’s talk." } });
            result.Add("creator.direct", new Article { Title = "工作室直面会 · {0}", EnglishTitle = "Studio Direct · {0}", Perspectives = new[] { "发布会看完了，下一步该把试玩版放出来了吧？", "Great reveal. Can we have a playable demo now?", "{0} 刚亮出 {1}。我明明来挑毛病，怎么又开始盼开盘了？", "{0} just showed {1}. I came to nitpick. Why am I counting down to the opening bell?" } });
            result.Add("creator.invest", new Article { Title = "创作者合作升至 {0} 级", EnglishTitle = "Creator partnership reaches level {0}", Perspectives = new[] { "希望小主播也有机会试到新作。", "Hope the smaller channels get early access too.", "{0} 把直播合作升到 {1} 级。会员分成快点到账，我先把计算器拿出来！", "{0} took streaming to level {1}. Bring on that membership money. I’ve got my calculator ready!" } });
            AddCommunityArticles(result);
            AddCommerceArticles(result);
            AddStudioArticles(result);
            return result;
        }

        private static readonly Dictionary<string, Article> Articles = BuildArticles();
    }
}
