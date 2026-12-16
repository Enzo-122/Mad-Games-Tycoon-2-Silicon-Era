using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        private static class LegacyPostText
        {
            private static readonly Regex Parameter = new Regex(@"\{([0-9]+)\}");
            private static readonly Dictionary<string, string> Exact = new Dictionary<string, string>(StringComparer.Ordinal);
            private static readonly List<Template> Patterns = new List<Template>();

            private sealed class Template
            {
                internal string Source, English, Required;
                internal Regex Matcher;
                internal int ArgumentCount, LiteralLength;
            }

            static LegacyPostText()
            {
                Register();
                Patterns.Sort(delegate(Template a, Template b)
                {
                    int result = b.LiteralLength.CompareTo(a.LiteralLength);
                    return result != 0 ? result : string.CompareOrdinal(a.Source, b.Source);
                });
            }

            internal static string Translate(string source)
            {
                if (string.IsNullOrEmpty(source) || !HasHan(source) ||
                    string.Equals(AiReviewEngine.DetectActiveLang(), "zh-CN", StringComparison.OrdinalIgnoreCase))
                    return source;
                return Render(source, 0);
            }

            private static string Render(string source, int depth)
            {
                string english;
                if (Exact.TryGetValue(source, out english)) return Copy(source, english);
                if (depth < 4)
                {
                    foreach (var template in Patterns)
                    {
                        if (source.IndexOf(template.Required, StringComparison.Ordinal) < 0) continue;
                        Match match;
                        try { match = template.Matcher.Match(source); }
                        catch (RegexMatchTimeoutException) { continue; }
                        if (!match.Success) continue;
                        var args = new object[template.ArgumentCount];
                        for (int i = 0; i < args.Length; i++)
                        {
                            string value = match.Groups["p" + i.ToString(CultureInfo.InvariantCulture)].Value;
                            args[i] = HasHan(value) ? Render(value, depth + 1) : value;
                        }
                        return Copy(template.Source, template.English, args);
                    }
                }
                return NativeOptimizationWindow.TranslateForBridge(source);
            }

            private static void Add(string source, string english)
            {
                var parameters = Parameter.Matches(source);
                if (parameters.Count == 0)
                {
                    Exact.Add(source, english);
                    return;
                }

                var seen = new HashSet<string>(StringComparer.Ordinal);
                var regex = new StringBuilder(@"\A");
                int cursor = 0, count = 0, literalLength = 0;
                string required = "";
                foreach (Match parameter in parameters)
                {
                    string literal = source.Substring(cursor, parameter.Index - cursor);
                    regex.Append(Regex.Escape(literal));
                    literalLength += literal.Length;
                    if (literal.Length > required.Length) required = literal;
                    string index = parameter.Groups[1].Value;
                    count = Math.Max(count, int.Parse(index, CultureInfo.InvariantCulture) + 1);
                    regex.Append(seen.Add(index) ? "(?<p" + index + ">.*?)" : @"\k<p" + index + ">");
                    cursor = parameter.Index + parameter.Length;
                }
                string ending = source.Substring(cursor);
                if (ending.Length > required.Length) required = ending;
                regex.Append(Regex.Escape(ending)).Append(@"\z");
                Patterns.Add(new Template
                {
                    Source = source, English = english, Required = required, ArgumentCount = count,
                    LiteralLength = literalLength + ending.Length,
                    Matcher = new Regex(regex.ToString(), RegexOptions.CultureInvariant | RegexOptions.Singleline, TimeSpan.FromMilliseconds(20))
                });
            }

            private static void Register()
            {
                Add("硅谷游戏评鉴团 (Press)", "Silicon Era Press Critics");
                Add("全球玩家社区热帖", "Global Player Forum");
                Add("全球业界头条", "Global Industry Wire");
                Add("行业突发快讯", "Breaking Industry Alert");
                Add("决策结果快报", "Decision Outcome");
                Add("市场战报汇总", "Market Campaign Roundup");
                Add("全网口碑反杀战报", "Community Sales Blitz Report");
                Add("{0} 公关部", "{0} PR Department");
                Add("{0}（友好盟友）", "{0} (Ally)");
                Add("{0}（宿敌敌视）", "{0} (Hostile Rival)");
                Add("{0}（宿敌狙击）", "{0} (Rival Sales Blitz)");
                Add("{0}（匠心口碑派）", "{0} (Prestige Auteur)");
                Add("{0}（3A 商业巨头）", "{0} (Blockbuster Titan)");
                Add("{0}（平台霸权派）", "{0} (Hardware Warlord)");
                Add("{0}（长线运营大亨）", "{0} (Live-Service Mogul)");
                Add("{0}（独立硬核派）", "{0} (Indie Purist)");
                Add("{0} 积极回应高层互访", "{0} responds positively to the executive visit");
                Add("「我们很欣赏贵司近期在行业内的格局，期待未来在 IP 联动或标准共建上展开对话。」（关系 +14）", "“We admire your recent leadership and hope to discuss a crossover or shared industry standards.” (Relations +14)");
                Add("火药味十足！玩家工作室公开叫板 {0}", "Tensions rise as the studio calls out {0}");
                Add("{0} 强硬回击：「既然你们想在正面战场一决高下，那就拿下一款作品的销量和评分说话！」（关系 -18，引发关注粉丝 +{1}）", "{0} fires back: “Let the next game's sales and scores settle it.” (Relations -18, fans +{1})");
                Add("{0} 制作人公开力荐你的工作室", "{0}'s producer publicly recommends your studio");
                Add("在年度开发者访谈中，{0} 团队点名赞扬贵司的技术实力与诚意，为你带来跨圈层新粉丝 +{1}！", "In its annual developer interview, the {0} team praises your studio's skill and care, drawing {1} new fans from outside your usual audience.");
                Add("【狙击反杀落幕】《{0}》圆满收官", "[Blitz ends] “{0}” comes out on top");
                Add("【竞品狙击结束】{0} 撤回对《{1}》的压制投放", "[Blitz ends] {0} pulls its campaign against “{1}”");
                Add("持续 8 周的口碑自来水热潮暂告一段落，《{0}》在这场与 {1} 的正面交锋中大获全胜。", "The eight-week wave of word of mouth has subsided. “{0}” won its head-to-head contest with {1}.");
                Add("{0} 结束了对《{1}》为期 8 周的广告压制，销量走势恢复正常。", "{0} ends its eight-week ad campaign against “{1},” and sales return to normal.");
                Add("{0} 放话将在下个档期全面狙击你", "{0} vows to challenge your next launch");
                Add("因双方关系恶化（{0}），{1} 正在紧盯你的下一款在研新作，准备发动重金对冲宣发！", "With relations down to {0}, {1} is watching your next game and preparing a big competing ad campaign.");
                Add("【反向带货】{0} 狙击《{1}》惨遭打脸！", "[Campaign backfires] {0}'s blitz against “{1}” sends players to your game");
                Add("{0} 斥巨资同期对冲宣发（标杆 {1}%），但玩家们一对比《{2}》{3}% 的过硬品质后彻底倒戈！未来 8 周周销量暴涨 +{4}%，热度 +15，粉丝 +{5}！", "{0} mounted a costly campaign with a {1}% benchmark, but players backed “{2}” after seeing its {3}% score. Weekly sales +{4}% for eight weeks, hype +15, fans +{5}.");
                Add("【宿敌狙击】{0} 正在狙击你的《{1}》！", "[Rival blitz] {0} targets your release of “{1}”");
                Add("因双方关系恶化（{0}），{1} 联合竞品重金投放压制广告并开启限时骨折（标杆 {2}% vs 你的 {3}%），导致《{4}》未来 8 周周销量大幅承压 -{5}%，热度 -12！", "With relations down to {0}, {1} promotes competing titles with heavy ad spending and steep discounts (benchmark {2}% against your {3}%). “{4}” loses {5}% of weekly sales for eight weeks and 12 hype.");
                Add("【殿堂神作 {0}/100】《{1}》重新定义行业标杆！", "[Masterpiece {0}/100] “{1}” redefines the industry benchmark");
                Add("【精品力作 {0}/100】《{1}》扎实精彩，诚意满满", "[Standout {0}/100] “{1}” is solid, exciting, and full of heart");
                Add("【褒贬不一 {0}/100】《{1}》优缺点同样鲜明", "[Mixed reviews {0}/100] “{1}” has clear strengths and weaknesses");
                Add("【口碑翻车 {0}/100】《{1}》令人失望的半成品", "[Disappointment {0}/100] “{1}” feels unfinished");
                Add("权威媒体一致给出超高评价：核心玩法、视听表现与完成度无懈可击，将成为年度最佳游戏的最强争夺者。", "Critics agree: the gameplay, presentation, and polish are outstanding, making it a strong contender for Game of the Year.");
                Add("整体水准远超行业平均线，虽在细节打磨上偶有瑕疵，但依然值得核心玩家第一时间入手。", "Well above the industry average. Minor rough edges remain, but dedicated players should pick it up at launch.");
                Add("发售前铺天盖地的宣传拉高了期待值，但成品表现平庸，不少首发玩家表示「名不副实」。", "The big pre-release campaign raised expectations. Many launch players say the finished game falls short of the hype.");
                Add("属于中规中矩的商业作品，适合粉丝向体验，但距离真正的突破还有明显距离。", "A competent commercial release for fans, though it falls well short of a real breakthrough.");
                Add("糟糕的品质与体验引爆全网差评，玩家社区纷纷呼吁「不要再盲目预购」！", "Poor quality and a rough experience spark a wave of bad reviews, with players urging others to stop preordering blindly.");
                Add("{0} 锐评《{1}》（关系 {2}）", "{0} weighs in on “{1}” (Relations {2})");
                Add("「必须承认，《{0}》的 {1} 分实至名归。这样的对手逼着我们必须把下一代作品做得更极致。」", "“We admit it: ‘{0}’ earned that score of {1}. A rival like that forces us to push our next game further.”");
                Add("「靠宣发堆热度的 {0} 分作品不会留在游戏史上，我们绝不走这条路。」", "“A game that scores {0} on the back of a marketing push won't be remembered. We won't follow that path.”");
                Add("「《{0}》完成了基本盘，但缺乏真正让人眼前一亮的作者性。」", "“‘{0}’ gets the basics right, though it lacks a distinctive creative voice.”");
                Add("「《{0}》正在分流我们的核心受众——营销部已启动下季度大作对冲方案。」", "“‘{0}’ is drawing away our core audience. Marketing has already prepared a counter-campaign for next quarter's flagship.”");
                Add("「竞争对手的档期失手正是我们的机会，本季度畅销榜头名稳了。」", "“Our rival's launch stumble is our opening. The top sales spot is ours this quarter.”");
                Add("「《{0}》展现了强大的号召力，平台生态之争才刚刚开始。」", "“‘{0}’ has shown how much of a draw it can be. The battle between platforms is just getting started.”");
                Add("「缺乏顶级独占品质支撑的话，很难真正撼动我们的主机用户基本盘。」", "“Without a first-rate exclusive, they'll have a hard time drawing away our console players.”");
                Add("「《{0}》用户热度很猛，但长线留存和生态变现才是决定胜负的关键。」", "“Players are excited about ‘{0}.’ What counts is whether they stay and how much revenue the ecosystem brings in.”");
                Add("「一次性买断又没做出口碑，这波流量很快就会回流到我们的在线服务矩阵。」", "“It's a one-time purchase with weak word of mouth. Those players will come back to our online services soon.”");
                Add("「终于看到一家大厂还愿意踏踏实实打磨游戏性，给《{0}》点赞！」", "“Finally, a big studio that still takes the time to polish its gameplay. Hats off to ‘{0}’!”");
                Add("「又一个过度宣传的典型案例！玩家社区的耐心已经被消耗殆尽。」", "“Another textbook case of overhyping a game. Players have run out of patience.”");
                Add("「商业体量很大，希望你们别忘了当初做游戏的初心。」", "“This is a big commercial release. I hope you remember what made you want to make games in the first place.”");
                Add("【热帖】熬夜通宵玩完《{0}》，今年最佳提前锁定！", "[Trending] Stayed up all night to finish “{0}.” My Game of the Year pick is settled!");
                Add("【讨论】《{0}》值不值得原价入手？实测 10 小时客观评价", "[Discussion] Is “{0}” worth full price? An honest review after ten hours");
                Add("【吐槽】冲着宣传买了《{0}》，我真的会谢…建议等打折修完再买", "[Rant] I bought “{0}” on the hype and regret it. Wait for patches and a sale");
                Add("楼上说得对，手感与内容量都拉满了！隔壁几家大厂估计今晚睡不着觉了。", "The post above nails it. The controls feel great and there's loads to play. I doubt the big publishers are sleeping tonight.");
                Add("好玩是好玩，就是中后期稍微有点重复，希望官方赶紧出更新和 DLC 补强。", "It is fun, but gets a little repetitive later on. Hope the devs add updates and DLC soon.");
                Add("前期画饼那么大，结果评分只有 {0} 分，评论区已经吵翻天了。", "So many promises before launch, and it only scored {0}. The comments are already on fire.");
                Add("{0} 推出重磅大作《{1}》（媒体评分 {2}%）", "{0} launches the acclaimed “{1}” (Review score {2}%)");
                Add("{0} 新作《{1}》惨遭滑铁卢（评分仅 {2}%）", "{0}'s new release “{1}” flops (Review score {2}%)");
                Add("玩家社区热烈追捧 {0} 的最新力作，行业风向与榜单格局正被其强势改写！", "Players are flocking to {0}'s latest hit, reshaping industry trends and the charts!");
                Add("{0} 遭遇罕见口碑危机，玩家在社区喊话「不如去买对手的新作」！", "{0} faces a rare reputation crisis, with players saying “you might as well buy the rival's new game”!");
                Add("【待决策】{0}", "[Decision required] {0}");
                Add("【已执行】{0}", "[Resolved] {0}");
                Add("{0}（按 Ctrl+Shift+W 前往「动态事件中心」做出战略抉择）", "{0} (Press Ctrl+Shift+W to make a decision in Industry Events.)");
                Add("头部主播自来水爆红事件", "Top Streamer Goes Viral for Your Game");
                Add("{0} 发起高薪挖角突袭", "{0} makes a high-paying bid for your team");
                Add("反垄断与行业标准听证会", "Antitrust and Industry Standards Hearing");
                Add("开发版实机演示意外泄露", "Development Gameplay Demo Leaked");
                Add("专利流氓机构勒索诉讼", "Patent Troll Lawsuit Threat");
                Add("{0} 高管在发布会上公开阴阳", "{0} executive takes a public swipe at your studio");
                Add("全球经典怀旧复刻热潮", "Classic Game Revival Craze");
                Add("独立游戏联盟邀请联合主办展会", "Indie Alliance Invites You to Co-Host a Showcase");
                Add("全球顶流游戏主播在直播中疯狂安利你的代表作，全网切片播放量暴涨！公关部门请示下一步动作：", "A top game streamer recommended your flagship live, and clips are racking up views. PR wants to know how to respond.");
                Add("{0} 正在重金接触你的核心制作人与架构师，试图挖走关键技术团队！", "{0} is making expensive offers to your lead producers and architects to poach the technical team.");
                Add("随着你的企业版图不断扩张，监管机构与行业协会要求你对平台抽成与跨平台互通表态：", "With your company expanding, regulators and trade groups want your position on platform commissions and interoperability.");
                Add("你正在研发的重点项目早期测试画面在社区疯传，玩家们围绕画质与玩法激烈争论！", "Early test footage from your flagship project is spreading through the community. Players are arguing over its visuals and gameplay.");
                Add("一家臭名昭著的空壳专利公司声称你的联机/渲染机制侵犯其陈旧专利，索要巨额和解金！", "A notorious patent shell company claims your networking or rendering infringes an old patent and is demanding a substantial settlement.");
                Add("{0} CEO 在年度峰会采访中暗示你的作品「缺乏真正突破」，引发全球玩家论坛刷屏！", "In an annual summit interview, {0}'s CEO suggested your games lack genuine breakthroughs. Player forums lit up.");
                Add("玩家社区掀起复古情怀浪潮，各大媒体纷纷盘点历代神作，你的老 IP 迎来破圈契机！", "A wave of nostalgia is sweeping player forums. Major outlets are revisiting classic games, giving your old series a chance to reach new audiences.");
                Add("多家独立工作室希望你出资冠名「硅谷独立游戏节」，以此对抗传统大厂垄断声量：", "Independent studios want your sponsorship for the Silicon Valley Indie Game Festival to give their projects a chance to be heard alongside the majors.");
                Add("重金顺势推广引爆全网！在售作品热度 +18，新增粉丝 +{0}。", "The big promotional spend paid off. Hype for games on sale +18, fans +{0}.");
                Add("社区福利收获一致好评！热度 +9，新增粉丝 +{0}。", "The community loved the perks. Hype +9, fans +{0}.");
                Add("零成本坐享自然流量，在售作品热度 +4。", "Organic interest grew without spending. Hype for games on sale +4.");
                Add("留才奖金稳住全员军心，业内盛赞工作室待遇（粉丝 +{0}）。", "Retention bonuses steadied morale and the industry praised the studio's treatment of staff. Fans +{0}.");
                Add("高调反击 {0} 登上热搜，双方关系 -18，在研新作热度 +8！", "The public response to {0} went viral. Relations -18, hype for games in development +8.");
                Add("核心骨干流失风波引发担忧，粉丝轻微流失 -{0}。", "The loss of key employees raised concerns. Fans -{0}.");
                Add("主动倡导开放生态赢得监管与玩家一致赞誉（全体大厂关系 +10，粉丝 +{0}）！", "Regulators and players welcomed the push for an open ecosystem. Relations with all major companies +10, fans +{0}.");
                Add("律所成功驳回限制条款，但强硬姿态引发玩家争议（掉粉 -{0}）。", "Your lawyers defeated the restrictions, but the hard line drew backlash. Fans -{0}.");
                Add("冷处理引发媒体质疑，在售作品热度小幅回落 -5。", "The press questioned the delay. Hype for games on sale -5.");
                Add("坦诚公布开发日志化危为机！开发中项目热度 +20，粉丝 +{0}！", "The candid developer diary made the most of the leak. Hype for games in development +20, fans +{0}.");
                Add("全网法务下架引发社区逆反情绪，掉粉 -{0}。", "The widespread legal takedowns upset the community. Fans -{0}.");
                Add("保持沉默专注开发，泄露反而带来些许讨论度（热度 +4）。", "The studio stayed quiet and kept building. The leak sparked some discussion. Hype +4.");
                Add("联手各大厂彻底击溃专利流氓！全行业关系 +14，粉丝 +{0}！", "An alliance with major studios defeated the patent troll. Industry relations +14, fans +{0}.");
                Add("破财消灾迅速结案，开发节奏未受干扰。", "The paid settlement quickly closed the case, keeping development on schedule.");
                Add("舆论声浪迫使专利流氓主动撤诉！零成本大获全胜，粉丝 +{0}！", "Public pressure forced the patent troll to drop the case. No costs, fans +{0}.");
                Add("法院判处临时禁令并赔偿 {0}，舆论博弈失利。", "The court issued a temporary injunction and awarded {0} in damages. Your public campaign failed.");
                Add("霸气回怼引爆主机/厂商大战热搜！与 {0} 关系 -15，全线作品热度飙升！", "The comeback set off a heated studio and platform rivalry. Relations with {0} -15, hype surged across your lineup.");
                Add("高情商回应赢得业界尊重，与 {0} 关系 +12，粉丝 +{1}。", "The gracious response earned the industry's respect. Relations with {0} +12, fans +{1}.");
                Add("用作品实力说话，旗舰 IP 声望稳步提升 +15。", "The studio let its games speak for themselves. Flagship IP prestige +15.");
                Add("周年纪念巡展大获成功！旗舰 IP 声望 +40，粉丝 +{0}！", "The anniversary tour was a hit. Flagship IP prestige +40, fans +{0}.");
                Add("免费纪念数字特典暖心圈粉，IP 声望 +14，粉丝 +{0}。", "Fans loved the free digital anniversary extras. IP prestige +14, fans +{0}.");
                Add("高价情怀周边大赚 {0}，但遭到硬核玩家吐槽（掉粉 -{1}）。", "Premium nostalgia merchandise earned {0}, but dedicated players complained. Fans -{1}.");
                Add("赞助独立游戏节收获极佳行业口碑！独立阵营关系 +18，粉丝 +{0}！", "Sponsoring the indie showcase earned industry goodwill. Relations with indie studios +18, fans +{0}.");
                Add("作为媒体伙伴低调亮相，稳健收获粉丝 +{0}。", "A low-key appearance as a media partner brought steady growth. Fans +{0}.");
                Add("婉拒展会专注自家研发（独立阵营好感 -8）。", "The studio declined the showcase to focus on development. Relations with indie studios -8.");
                Add("头部竞争大厂", "Leading Competitor");
                Add("竞争厂商", "Competitor");
                Add("国际游戏专利局", "International Game Patent Office");
                Add("新专利获批：《{0}》", "New patent approved: “{0}”");
                Add("工作室成功注册原创技术专利（有效期至 {0} 年），可选择开放授权收取版税或独家封锁构建品质护城河。", "The studio registered its original technology patent, valid through {0}. Open licensing earns royalties, while exclusive rights protect its technical advantage.");
                Add("玩家论坛热议", "Player Forum Discussion");
                Add("玩家工作室起诉 {0} 专利侵权胜诉", "The player studio wins its patent infringement case against {0}");
                Add("凭借《{0}》获赔 {1}，但不少玩家质疑「把核心玩法拿去垄断诉讼是否会阻碍行业创新？」（掉粉 -{2}）。", "The “{0}” patent secured {1} in damages. Many players ask whether suing to restrict core gameplay will hold back industry innovation. Fans -{2}.");
                Add("{0} 商务总监", "{0} Business Director");
                Add("{0} 公开拒绝与《{1}》联动", "{0} publicly declines a crossover with “{1}”");
                Add("「鉴于双方目前的市场竞争关系（当前好感 {0}），我们无意为竞争对手的 IP 背书。」", "“Given our market rivalry (relations {0}), we have no interest in endorsing a competitor's IP.”");
                Add("全球玩家社区", "Global Player Community");
                Add("世纪联动！《{0}》× {1} 官方联动官宣", "It's official: “{0}” and {1} announce a crossover");
                Add("两大厂商破冰联动引爆全网讨论！首付款 {0}，未来 16 周持续分成，IP 声望 +28、新增跨圈层粉丝 +{1}！", "The two companies' crossover has players talking. Upfront payment {0}, royalties for 16 weeks, IP prestige +28, fans from new audiences +{1}.");
                Add("全球娱乐周刊", "Global Entertainment Weekly");
                Add("《{0}》影视改编大爆破圈！", "The screen adaptation of “{0}” finds a broad new audience");
                Add("《{0}》影视改编口碑遇冷", "The screen adaptation of “{0}” draws a cold reception");
                Add("授权改编剧集席卷热榜！版权首付 {0}，带动原作 IP 声望 +35，粉丝 +{1}。", "The licensed adaptation tops the charts. Upfront rights payment {0}, original IP prestige +35, fans +{1}.");
                Add("虽然拿下 {0} 授权金，但魔改剧情遭到核心粉丝吐槽（IP 声望 -12）。", "The license brought in {0}, but longtime fans criticized the extensive plot changes. IP prestige -12.");
                Add("技术研发快报", "Technology Development Bulletin");
                Add("私有自研引擎《{0}》达成团队精通 Lv.{1}", "Team mastery of the in-house engine “{0}” reaches level {1}");
                Add("历经 {0} 款正式作品打磨，研发团队已彻底吃透私有架构：{1}！", "After using the proprietary architecture on {0} shipped games, the development team has mastered it: {1}.");
                Add("业内匿名爆料", "Anonymous Industry Tip");
                Add("【传闻】《{0}》被曝重金公关年度评委？", "[Rumor] Did “{0}” pay to lobby the annual awards jury?");
                Add("有媒体编辑匿名爆料称，有人正为评分仅 {0}% 的《{1}》砸钱拉票（风险 {2}%）。一旦坐实恐引爆全网丑闻！", "An anonymous editor claims someone is spending heavily to lobby for “{1},” which scored {0}% (risk {2}%). Confirmation could trigger a major scandal.");
                Add("全网炎上头条", "Community Scandal Watch");
                Add("【史诗级翻车】《{0}》({1}%) 贿赂评委邮件泄露！", "[Major scandal] Leaked emails expose awards bribery for “{0}” ({1}%)");
                Add("拿着 {0}% 的评分硬抢年度大奖，如今实锤买奖邮件曝光，评论区彻底炸锅！（掉粉 -{1}，IP -{2}，口碑/独立阵营关系 -20）", "The {0}% game went for the annual prize, and leaked emails confirm the award was bought. Players are furious. Fans -{1}, IP prestige -{2}, relations with prestige-focused and indie studios -20.");
                Add("连低分作品都想靠花钱买提名，如今黑箱公关实锤曝光，玩家怒斥「把钱省下来做游戏吧！」（掉粉 -{0}，IP -{1}，口碑/独立阵营关系 -20）", "The studio tried to buy a nomination for a low-scoring game. With the backroom deal exposed, players say “Spend the money on making the game!” Fans -{0}, IP prestige -{1}, relations with prestige-focused and indie studios -20.");
                Add("年度评奖专栏", "Annual Awards Column");
                Add("《{0}》闪耀年度游戏大赏！", "“{0}” wins at the annual game awards");
                Add("《{0}》年度评奖公关收获好评", "“{0}” draws positive buzz at the annual awards");
                Add("【公关大胜】《{0}》斩获年度大赏且全身而退！粉丝 +{1}，IP +25。", "[Awards campaign succeeds] “{0}” took home the annual award without a scandal. Fans +{1}, IP prestige +25.");
                Add("【公关平稳落地】《{0}》收获评审团热议且未遭质疑（粉丝 +{1}，IP +10）。", "[Awards campaign concludes] “{0}” had the judges talking and avoided controversy. Fans +{1}, IP prestige +10.");
                Add("AI 时代评鉴团 [{0}]", "AI Era Review Panel [{0}]");
                Add("[AI 深度特刊 {0}/100] 《{1}》三家媒体与玩家口碑综述 · {2}", "[AI Feature {0}/100] Three outlets and players discuss “{1}” · {2}");
                Add("[AI 深度特刊 {0}/100] 《{1}》三家媒体与玩家口碑综述", "[AI Feature {0}/100] Three outlets and players discuss “{1}”");
                Add("剧情考据党热议", "Story Analysts Debate");
                Add("玩家论坛吵翻天", "Forums in an Uproar");
                Add("核心玩家讨论区", "Core Player Forum");
                Add("前沿叙事专栏", "Storytelling Frontier Column");
                Add("玩家热评精选", "Top Player Reactions");
                Add("【神作封神】《{0}》大胆剧情引发全网通宵解析！", "[Instant classic] Players stay up dissecting the bold story in “{0}”");
                Add("{0} 发售评分高达 {1}%，原本充满风险的「{2}」被玩家盛赞为年度最具记忆点的神级叙事（IP +{3}，首月话题销量 +{4}%）！", "{0} The game launched to a {1}% score and players call its risky “{2}” one of the year's most memorable stories. IP prestige +{3}, first-month sales from buzz +{4}%.");
                Add("【剧情争议】《{0}》剧情设定引发社区激烈争吵！", "[Story controversy] Players argue over the premise of “{0}”");
                Add("标签「{0}」虽然靠极高话题度推高了首月销量（+{1}%），但仅 {2}% 的完成度未能撑起野心，大量玩家在论坛吐槽「设定割裂 / 强行反转」（IP -16，掉粉 -{3}）。", "The “{0}” premise drove first-month sales up {1}% through sheer buzz. With a {2}% score, players complain about an inconsistent setting and forced twists. IP prestige -16, fans -{3}.");
                Add("《{0}》剧情口碑两极分化，热度居高不下", "“{0}” divides players over its story and keeps them talking");
                Add("{0} 综合评分 {1}%，喜欢的玩家直呼过瘾，反对派则认为收尾过于激进，但话题讨论量已拉动首月销量明显上涨！", "{0} Overall score: {1}%. Some players loved it, others called the ending too extreme, and discussion boosted first-month sales.");
                Add("【领先时代叙事】《{0}》凭超前技术拓宽游戏表达边界！", "[Storytelling ahead of its time] “{0}” uses advanced technology to expand what games can express");
                Add("《{0}》剧情与设定广受好评（{1}%）", "Players praise the story and setting of “{0}” ({1}%)");
                Add("{0} 玩家盛赞本作「{1}」辨识度极强，IP 声望提升 +{2}！", "{0} Players praised the standout “{1}.” IP prestige +{2}.");
                Add("硬盘杀手？玩家质疑首发优化 · {0}", "A storage hog? Players question launch optimization for {0}");
                Add("迟到但真香的诚意移植版 · {0}", "A late but welcome, carefully optimized port of {0}");
                Add("优化神作：小体积也有好表现 · {0}", "{0} shows that compact games can perform well");
                Add("科技新闻", "Technology News");
                Add("【次世代突破】", "Next-Gen Breakthrough");
                Add("工作室领先行业 {0} 年率先攻克 {1}！", "The studio achieved {1} {0} years ahead of the industry.");
                Add("工作室已攻克 {0}！", "The studio achieved {0}.");
            }
        }
    }
}
