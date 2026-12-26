namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        private static void ApplyTopicDecision(string key, string[] lines, bool zh)
        {
            switch (key)
            {
                case "revive.hit": lines[0] = zh ? "等了这么多年，这次回归的评分真争气！" : "After all these years, what a comeback score!"; break;
                case "ip.adapt.hit": lines[0] = zh ? "看到改编收获好评，原作粉这才松了口气。" : "The adaptation is getting great reviews. As a fan of the game I'm relieved."; break;
                case "event.0.0": lines[0] = zh ? "主播已经把人带来了，接下来的宣传片能不能讲讲直播没拍到的玩法？" : "The stream brought everyone here. Can the ads show what we missed on stream?"; break;
                case "event.0.1": lines[0] = zh ? "直播福利怎么领？不在直播间蹲点的人也想参加。" : "How do we claim the stream rewards? Some of us missed the live show."; break;
                case "event.0.2": lines[0] = zh ? "这次没追加推广，我倒想看看玩家剪的片段能传多远。" : "No extra ads this time. Let's see how far fan clips travel."; break;
                case "event.1.0": lines[0] = zh ? "留人奖金至少拿出了真金白银，接下来也看看团队的工时吧。" : "Retention bonuses are real money. Now let's talk about working hours."; break;
                case "event.1.1": lines[0] = zh ? "公开回击挖角挺解气，可别把员工也拖到台前。" : "Calling out poaching is satisfying. Leave the staff out of the public spat."; break;
                case "event.1.2": lines[0] = zh ? "团队还按原计划走，下一次进度更新我会留意主创名单。" : "They're sticking to the plan. I'll check the credits in the next update."; break;
                case "event.3.0": lines[0] = zh ? "开发日志发得及时，终于能把泄露画面跟实际进度对上了。" : "The dev log helps put those leaked shots in context."; break;
                case "event.3.1": lines[0] = zh ? "下架通知发了，转发截图的能不能也加个剧透警告？" : "Takedown notices are out. Could people reposting shots add spoiler warnings?"; break;
                case "event.3.2": lines[0] = zh ? "工作室没开口，先别拿流出的片段当最终版本。" : "The studio hasn't commented. Don't treat leaked footage as a final build."; break;
                case "event.4.0": lines[0] = zh ? "同行这次一起扛住了索赔，希望能分享应诉经验。" : "They beat the claim together. I hope the studios share what worked."; break;
                case "event.4.1": lines[0] = zh ? "和解能省下时间，协议有没有限制后续更新？" : "A settlement saves time. Does it restrict future updates?"; break;
                case "event.4.2": lines[0] = zh ? "对方撤诉了，这下能腾出手来做开发了吧？" : "The claimant backed out. Can the team get back to building now?"; break;
                case "event.5.0": lines[0] = zh ? "回击够直接。我还想知道两家究竟在哪件事上过不去。" : "Quite a comeback. What exactly started this feud?"; break;
                case "event.5.1": lines[0] = zh ? "两边总算愿意好好聊了，粉丝也先收收火气吧。" : "The studios are making peace. Can the fans call a truce too?"; break;
                case "event.5.2": lines[0] = zh ? "挑衅放一边，旗舰项目下次展示更能说明问题。" : "Let the next flagship preview answer the taunt."; break;
                case "event.6.0": lines[0] = zh ? "周年巡展到哪几座城市？真想看看当年的设计手稿。" : "Which cities are on the anniversary tour? I'd love to see the original design notes."; break;
                case "event.6.1": lines[0] = zh ? "纪念特典免费领，错过活动后还能重新下载吗？" : "Free anniversary extras! Can we download them again after the event?"; break;
                case "event.6.2": lines[0] = zh ? "收藏周边这个价位，先让我看看材质和实物细节。" : "At those collectible prices I want close-ups and a materials list."; break;
                case "event.7.0": lines[0] = zh ? "拿到赞助后，独立团队的展位费能少一点吗？" : "Could the sponsorship bring booth fees down for indie developers?"; break;
                case "event.7.1": lines[0] = zh ? "既然是媒体伙伴，希望多采访几个没什么曝光的小团队。" : "As a media partner, give some airtime to teams nobody knows yet."; break;
                case "event.7.2": lines[0] = zh ? "谢绝邀约去赶自家项目也能理解，独立展我照样会看。" : "I understand skipping the festival to focus on development. I'll still watch the indie showcase."; break;
                case "patent.won": lines[0] = zh ? "胜诉了，判决具体保护了哪项做法？" : "They won. What exactly did the ruling protect?"; break;
                case "patent.lost": lines[0] = zh ? "侵权指控被驳回了，想看看法院怎么解释这条专利。" : "The claim was dismissed. I'd like to read the court's interpretation of the patent."; break;
                case "award.win": lines[0] = zh ? "恭喜拿奖！我想看看评委最喜欢哪一段。" : "Congrats on the win! Which part impressed the judges most?"; break;
                case "award.lobby": lines[0] = zh ? "评奖公关的边界在哪？希望主办方公布接触规则。" : "Where does awards lobbying cross the line? Publish the rules for contacting judges."; break;
                case "award.clear": lines[0] = zh ? "公关活动结束了，接下来等评审方正式公布结果。" : "The campaign is over. I'll wait for the jury's announcement."; break;
                case "award.scandal": lines[0] = zh ? "贿赂曝光这事得查到底，评委回避制度到底怎么执行的？" : "The bribery revelations need a proper inquiry. How are conflicted judges screened out?"; break;
                case "launch.cult": lines[0] = zh ? "就喜欢这种敢把故事写得出人意料的作品，等我二周目再来聊。" : "I love a story that takes a risk like that. I'll be back after a second run."; break;
                case "launch.backlash": lines[0] = zh ? "看完结局才明白大家为什么吵起来，先开个带剧透标记的楼吧。" : "Now I get the argument about the ending. Can we start a spoiler thread?"; break;
                case "launch.hit": lines[0] = zh ? "这次高分最让我好奇的是，玩到后半段还能不能这么精彩。" : "With those reviews, I'm curious whether the second half holds up."; break;
                case "dlc.flop": lines[0] = zh ? "联动评分这么低，玩过的来说说问题出在内容还是和本体的衔接？" : "That crossover scored poorly. Was it the content or the way it fits the base game?"; break;
                case "store.open": lines[0] = zh ? "新商店开张了，先去看看我常玩的那几个系列上架没。" : "The store just opened. Time to check if my favorite series made it in."; break;
                case "store.upgrade": lines[0] = zh ? "扩建之后，下载高峰期的排队情况有变化吗？" : "Has the expansion helped with peak download queues?"; break;
                case "store.sale": lines[0] = zh ? "特卖开始了，想跟上一季的价格对照一下。" : "The seasonal sale is live. I want to compare prices with the last one."; break;
                case "store.gift": lines[0] = zh ? "这次送的游戏领完能一直留在库里吗？" : "Do we get to keep this giveaway in our libraries for good?"; break;
                case "creator.sponsor": lines[0] = zh ? "直播合作签了，想看主播自己挑玩法，别全程照稿念。" : "The stream deal is signed. Let the creator pick what to play."; break;
                case "creator.flop": lines[0] = zh ? "试玩翻车那段我回看了两遍，等当事人说说当时怎么回事。" : "I watched that rough demo twice. I'd like to hear what happened from the people there."; break;
                case "creator.viral": lines[0] = zh ? "二创刷屏了，谁有最早那条的原作者链接？" : "Fan edits are everywhere. Does anyone have a link to the original creator?"; break;
                case "creator.direct": lines[0] = zh ? "直面会能不能补一个带时间轴的完整回放？" : "Can we get a full showcase replay with timestamps?"; break;
                case "creator.invest": lines[0] = zh ? "合作升级了，希望新创作者也有名额。" : "The creator program just expanded. I hope newcomers get a slot."; break;
                case "forbes": lines[0] = zh ? "富豪榜排名变了，账面身家和能拿来做游戏的资金得分开看。" : "New rich-list ranking. Personal wealth and the studio budget are two different things."; break;
                case "ai.ethics": lines[0] = zh ? "使用方针发出来是好事，哪些环节需要创作者同意？" : "Good to see a policy. Which uses need the artist's consent?"; break;
                case "ai.controversy": lines[0] = zh ? "这次争议先查清授权和署名，别拿一句用了 AI 就下结论。" : "Check consent and credits before jumping to conclusions about the AI controversy."; break;
                case "invest.invite": lines[0] = zh ? "新股东入场了，会给哪类项目带来帮助？" : "A new shareholder is on board. Which projects could benefit?"; break;
                case "invest.synergy": lines[0] = zh ? "股东的类型经验用在哪一段了？想听开发组讲讲。" : "Where did the investor's genre experience help? I'd love a developer breakdown."; break;
                case "invest.dividend": lines[0] = zh ? "这季分红发出去了，后续项目的预算还有多少？" : "Quarterly dividends paid. How much is left for future projects?"; break;
                case "invest.missed": lines[0] = zh ? "分红没按时到账，先给股东一个补付安排吧。" : "The dividend is late. Can shareholders get a payment schedule?"; break;
                case "invest.loss": lines[0] = zh ? "这季亏损里有多少是集中投入研发的费用？" : "How much of this quarter's loss came from development spending?"; break;
                case "invest.buyback": lines[0] = zh ? "回购完这部分股份，工作室手里的现金还够用吗？" : "After that buyback, how much cash does the studio have left?"; break;
                case "parent.offer": lines[0] = zh ? "要约还在谈，别先把并购当成已经敲定的事。" : "It's an offer. Let's not treat the deal as closed."; break;
                case "parent.join": lines[0] = zh ? "加入集团后，第一件想问的就是原来的团队能不能留下。" : "Now that they've joined the group, will the original team stay together?"; break;
                case "parent.mbo": lines[0] = zh ? "终于独立了，这次工作室可以自己拍板哪些事？" : "Independent again! Which decisions can the studio make on its own now?"; break;
                case "parent.pressure": lines[0] = zh ? "董事会考核加码，别把还得打磨的项目硬往前赶。" : "Tougher board targets shouldn't force unfinished projects out the door."; break;
                case "parent.kpi": lines[0] = zh ? "考核结果出来了，我关心它会不会改变项目排期。" : "With the board review out, will it change the project schedule?"; break;
                case "parent.ip": lines[0] = zh ? "招牌 IP 能用了，原作团队会参与把关吗？" : "With the flagship IP available, will the original creators have a say?"; break;
                case "parent.credit": lines[0] = zh ? "紧急额度启用了，想知道哪些项目需要这笔周转金。" : "The credit line is active. Which projects need the extra runway?"; break;
                case "parent.exit": lines[0] = zh ? "协议终止后，旧作的发行和维护由谁接手？" : "Who handles distribution and support for older titles after the agreement ends?"; break;
                case "stock.up": lines[0] = zh ? "这周股价涨了，玩家更希望多留点预算打磨更新。" : "Shares are up this week. I'd like to see more funding for polish."; break;
                case "stock.down": lines[0] = zh ? "单周跌得挺急，别把短期股价直接当成作品评分。" : "That's a steep weekly drop. A chart can't review a game."; break;
                case "stock.chop": lines[0] = zh ? "股价横着走，我倒想听听最近开发组在忙什么。" : "The stock is going sideways. What's the development team working on?"; break;
                case "stock.slide": lines[0] = zh ? "连跌这段时间，维护团队的预算会不会受影响？" : "After that losing streak, is the support budget safe?"; break;
                case "stock.rally": lines[0] = zh ? "连涨带来不少关注，希望别给项目加一堆临时目标。" : "The rally brought attention. Let's not pile last-minute targets onto the team."; break;
                case "stock.rebound": lines[0] = zh ? "股价反弹了，接下来看看项目进度能不能给大家信心。" : "Shares bounced. Can the next project update keep that confidence up?"; break;
                case "stock.split": lines[0] = zh ? "拆股以后持股数量变了，工作室能用的钱也变了吗？" : "The split changes the share count. Does it change the studio budget?"; break;
                case "stock.reversesplit": lines[0] = zh ? "合股后每股价格看起来高了，得把股数也一起看。" : "A reverse split raises the price per share. Check the new share count too."; break;
                case "ip.reject":
                    lines[1] = zh ? "一方拒绝就到这里吧，别给粉丝许下没有的档期。" : "One side declined. Don't promise fans a date.";
                    lines[2] = zh ? "想知道双方有没有公开谈到这次没谈妥的原因。" : "Has either side explained why the talks fell through?";
                    break;
                case "ip.brand":
                    lines[0] = zh ? "联名硬件签约了，能不能保留系列经典的配色？" : "The hardware license is signed. Can we get the series colors?";
                    lines[1] = zh ? "印个标志就溢价可不行，希望能看看设计稿。" : "A logo alone won't justify a premium. Can we see the concept?";
                    lines[2] = zh ? "是外观联名还是有专属功能？等两家一起公布细节。" : "Cosmetic changes or special features? I'll wait for the joint announcement.";
                    lines[4] = zh ? "先签约再出样机很正常，别急着传价格。" : "There's a deal, but let's hold off on guessing prices.";
                    lines[5] = zh ? "回复 3L：希望设计和实际用途都有系列特色。" : "Reply #3: I hope it feels like the series in both design and use.";
                    break;

            }
        }
    }
}
