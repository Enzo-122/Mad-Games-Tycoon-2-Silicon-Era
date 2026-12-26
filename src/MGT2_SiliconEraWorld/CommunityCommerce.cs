using System;
using System.Collections.Generic;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        private static string[,] CommerceEvents { get { return CommerceEventData.Events; } }
        private static class CommerceEventData
        {
        internal static readonly string[,] Events = {
            {"snipe.start", "主动狙击对手", "starts a commercial snipe", "营销投入能否压住对手？", "Will the campaign suppress the rival?"},
            {"snipe.win", "狙击成功并吸引客流", "wins the commercial snipe and draws customers", "高评分带来的分流能持续多久？", "How long will the higher-rated game retain diverted customers?"},
            {"snipe.backfire", "狙击碰瓷翻车", "backfires against the rival", "低分碰瓷反而给对手带去销量。", "The lower-rated challenger has driven sales to its rival instead."},
            {"snipe.end", "档期狙击结案", "concludes its commercial snipe", "营销停止后，两款作品的销量如何变化？", "What happens to both games after the campaign ends?"},
            {"copycat.expose", "陷入鉴抄争议", "faces copying allegations", "玩家正在对照来源作品的设计。", "Players are comparing its design with the source game."},
            {"copycat.surpass", "借鉴作品评分反超原作", "outreviews its source game", "超越原作的评分改变了部分人的看法。", "A higher score than the source has changed some minds."},
            {"copycat.claim", "遭遇版权索赔", "faces a copyright claim", "原厂已提出版权纠纷，结果尚未确定。", "The original developer has raised a copyright dispute; its outcome is undecided."},
            {"copycat.settle", "版权纠纷选择和解", "settles the copyright dispute", "和解成本和后续安排受到关注。", "The cost and terms of settlement are under scrutiny."},
            {"copycat.win", "版权诉讼胜诉", "wins the copyright case", "判决结果已出，双方玩家仍在争论借鉴界限。", "The case is over, but players still debate the limits of imitation."},
            {"copycat.lose", "版权诉讼败诉", "loses the copyright case", "败诉后的支出和影响引发讨论。", "The costs and consequences of the loss are under discussion."},
            {"copycat.apology", "就借鉴争议道歉并止损", "apologizes and cuts losses over the copying dispute", "玩家关注道歉、改名和下架后的安排。", "Players are watching the apology, rename and withdrawal arrangements."},
            {"ea.start", "开启抢先体验", "enters Early Access", "玩家关注当前完成度、定价和更新承诺。", "Players are examining the current state, pricing and update promises."},
            {"ea.stall", "抢先体验更新停滞", "stalls in Early Access", "停更让玩家开始追问开发进度。", "The stalled updates have players asking about progress."},
            {"ea.graduate.hit", "抢先体验成功转正", "graduates successfully from Early Access", "持续更新和正式版表现赢得认可。", "Consistent updates and the finished release have earned praise."},
            {"ea.graduate.flop", "抢先体验转正翻车", "disappoints on its Early Access graduation", "正式版表现引发退款和失约争议。", "The finished release has sparked refund and broken-promise concerns."},
            {"ea.graduate", "抢先体验转为正式版", "graduates from Early Access", "玩家正在比较正式版与早期承诺。", "Players are comparing the finished release with early promises."},
            {"ea.rugpull", "抢先体验停止更新并烂尾", "abandons its Early Access game", "付费玩家要求退款并质疑工作室信用。", "Paying players are asking for refunds and questioning the studio's credibility."}
        };
        }

        private static int CommerceIndex(string key)
        {
            for (int i = 0; i < CommerceEvents.GetLength(0); i++)
                if (CommerceEvents[i, 0] == key) return i;
            return -1;
        }

        private static void AddCommerceArticles(Dictionary<string, Article> articles)
        {
            for (int i = 0; i < CommerceEvents.GetLength(0); i++)
            {
                string zh = CommerceEvents[i, 3];
                string en = CommerceEvents[i, 4];
                articles.Add(CommerceEvents[i, 0], new Article {
                    Title = "《{0}》" + CommerceEvents[i, 1] + " · {1}",
                    EnglishTitle = "{0} " + CommerceEvents[i, 2] + " · {1}",
                    Perspectives = new[] { zh, en, zh, en }
                });
            }
        }

        internal static string CommerceTopicHint(string key, bool zh)
        {
            int i = CommerceIndex(key);
            if (i < 0) return "";
            return zh ? "本帖具体事件：" + CommerceEvents[i, 1] + "。" + CommerceEvents[i, 3] + "只依据首帖信息讨论，不得把尚未发生的事当成事实。"
                : "Specific event: " + CommerceEvents[i, 2] + ". " + CommerceEvents[i, 4] + " Use the opening post as evidence; do not present predictions as facts.";
        }

        private static string CommercePlayerRole(int index, int floor)
        {
            if (floor == 0 && (index == 0 || index == 1 || index == 3 || index == 5 || index == 7 || index == 8 || index == 10 || index == 11 || index == 13 || index == 15)) return "真心认可";
            if (floor == 0) return index % 2 == 0 ? "考据党" : "技术党";
            if (floor == 1) return "理性批评";
            if (floor == 2) return index % 2 == 0 ? "流量踩" : "云玩家";
            if (floor == 3) return "嘉豪式反调";
            if (floor == 4) return "水军阴谋论";
            return index % 2 == 0 ? "犹豫观望" : "情怀党";
        }

        private static readonly string[,] CommerceReplyData = {
            {"snipe.start", "拿作品挑战大厂，我支持！|别只买广告，质量也要跟上。|档期撞上了，销量榜见！|受众重叠多少才是关键。|说评论是买的，证据呢？|先看双方接下来表现。", "Backing this challenge to a major rival!|Advertising needs quality behind it.|The release dates clash. See you on the sales chart!|The audience overlap matters.|Where's the evidence that comments were bought?|I'll watch both games over the coming weeks.", "营销预算多少？先算客流值不值。|对打有话题，我不敢盲追。|仓位没解套，又开始烧钱？|支出和新增收入请分开列。|品质差距大可能反噬。|等周销量再考虑加仓。", "How much is the campaign? Value the audience against the cost.|There's buzz, but I won't chase blindly.|Still underwater and we're spending again?|Report costs separately from incremental receipts.|A quality gap could backfire.|I'll wait for weekly sales before adding."},
            {"snipe.win", "品质赢得对决，值得喝彩！|赢了也要算广告费。|谁说碰瓷？客流过来了！|两作评分和销量都要看。|说好评是买的？拿证据。|希望新玩家能留下。", "Quality won this contest. Bravo!|Even a win has a campaign cost.|Who called it a stunt? The audience came over!|Compare both scores and sales.|Claims that praise was bought need evidence.|I hope the new players stay.", "分流收入扣掉推广费还剩多少？|卖单先撤了！|刚解套又怕回吐。|披露销量和推广支出。|停宣后留存才是考验。|留存稳了再补。", "How much diverted revenue remains after promotion costs?|I'm cancelling my sell order!|Finally above water, but I fear a reversal.|Disclose sales and promotion costs.|Retention after marketing stops is the test.|I'll add if retention holds."},
            {"snipe.backfire", "先把自己的作品做好吧。|砸钱却给对手拉销量，必须复盘。|低分碰高分，广告白送对面！|看看玩家喜欢对手什么。|别没证据就说对方刷评。|我先回去玩对手那款。", "Improve your own game first.|Paying to boost the rival calls for a review.|A low-scoring challenger gave the rival free publicity!|Find out what players prefer in the rival game.|Don't accuse them of fake reviews without evidence.|I'm going back to the rival game.", "经费花了客流却跑了。|追热度追到站岗！|我的仓位被碰瓷整麻了。|公开支出和销量变化。|追加广告未必能补品质差。|先看补救再补仓。", "The budget is spent and the customers went elsewhere.|I chased the buzz and got stranded!|This backfire battered my position.|Publish spending and sales changes.|More advertising may not fix a quality gap.|I'll wait for a response before averaging down."},
            {"snipe.end", "终于结案，希望双方继续做好游戏。|请把投入和结果一起公布。|吵了这么久谁留住玩家了？|结案不意味着对手认输。|别凭空猜测战报造假。|停宣后再看口碑。", "It's over; I hope both teams keep making good games.|Publish the spending alongside the results.|After all that arguing, who kept their players?|Closing the campaign doesn't mean the rival conceded.|Don't invent claims that the report was falsified.|I'll watch reception after marketing stops.", "结案了，把费用和收入结清。|战报快来，我的单还挂着！|总算结束这场过山车。|区分活动内和之后的销量。|短期压制不等于永久优势。|先看留存再动仓。", "The campaign is over; reconcile costs and receipts.|Where's the report? My order is still open!|That roller coaster is finally over.|Separate campaign sales from subsequent sales.|Temporary suppression isn't permanent advantage.|I'll watch retention before changing my position."},
            {"copycat.expose", "原作的设计值得认真对照。|请解释借鉴范围。|像素级致敬是吧！|同类型共性也要考虑。|控评传言没有证据。|原作粉希望双方说清楚。", "The original's design deserves serious comparison.|Explain what was borrowed.|A pixel-perfect tribute, is it!|Consider conventions shared by the genre too.|There's no evidence for the comment manipulation rumor.|Fans of the original want a clear explanation.", "研发节省可能被版权成本抵消。|鉴抄图刷屏，不敢追。|看着对照图和持仓心凉。|披露研发与潜在法务成本。|销量好不等于解决纠纷。|等原厂回应再决定。", "Copyright costs could wipe out development savings.|Those comparisons are everywhere; I'm not chasing.|The images and my position are both worrying.|Disclose development and potential legal costs.|Strong sales don't settle the dispute.|I'll wait for the original developer's response."},
            {"copycat.surpass", "体验超越原作，这次真服气。|评分高也要交代来源。|从缝合怪骂到真香！|高分不能解决版权问题。|媒体被收买？请拿证据。|原作粉也承认进步了。", "It improves on the original. I'm impressed.|A high score still calls for attribution.|From clone accusations to loving it!|A high score doesn't settle copyright.|Reviewers were paid? Show evidence.|Even a fan of the original admits the improvement.", "口碑反转带来机会，也有版权成本。|昨晚想割，今天不敢动！|喘口气，风险还在。|披露增量销售和法务准备。|评分不能保证法律结果。|看热度能持续多久。", "The turnaround offers opportunity, but copyright costs remain.|I wanted out last night; now I can't sell!|I can breathe, though the risk remains.|Disclose incremental sales and legal provisions.|A score cannot guarantee a legal outcome.|I'll watch how long the turnaround lasts."},
            {"copycat.claim", "原厂索赔了，请公开争议点。|截图不能替代法律证据。|鉴抄吵到法务部了！|索赔不等于认定侵权。|付费带节奏只是猜测。|希望双方有清楚结果。", "The original developer has filed a claim. Explain the disputed points.|Screenshots aren't a legal ruling.|The comparison thread reached the legal department!|A claim doesn't establish infringement.|Paid-campaign allegations are speculation.|I hope both sides reach a clear outcome.", "先估律师费和潜在赔偿。|手已经放在卖键上！|怕纠纷拖累后续项目。|披露实际索赔和支出。|尚无裁决，别当必败。|等处理方案再决定。", "Assess legal fees and potential compensation first.|My finger is hovering over sell!|I fear the dispute could delay later projects.|Disclose the actual claim and spending.|There's no ruling yet; defeat isn't certain.|I'll wait for the response before deciding."},
            {"copycat.settle", "和解让争议告一段落。|来源还是要解释。|和解花了多少？|和解不等于法院认定侵权。|内幕数字没有来源别传。|两边玩家都需要后续说明。", "Settlement can end the dispute.|The source still needs explaining.|What did settlement cost?|Settlement isn't a court finding of infringement.|Don't spread unsourced insider figures.|Fans of both games need to know what happens next.", "和解金要和研发节省一起算。|利空落地？先看条款！|终于不用天天盯庭审。|分开列和解费和律师费。|不确定性减少，品牌损失仍在。|等现金流披露再补。", "Weigh settlement cost against development savings.|Bad news priced in? I'll read the terms first!|At least I can stop refreshing court updates.|Separate settlement and legal fees.|Uncertainty falls, but brand damage remains.|I'll wait for cash-flow disclosure before adding."},
            {"copycat.win", "胜诉了，争议终于有了结果。|尊重判决，也允许讨论设计借鉴。|替法院判输的人呢？|裁判范围要看具体案情。|买通谁的传言没有证据。|两边玩家都值得尊重。", "The case is won and the dispute has an outcome.|Respect the ruling while discussing the borrowed design.|Where are the people predicting a certain loss?|The scope depends on the specifics of this case.|Rumors of payoffs have no evidence.|Fans on both sides deserve respect.", "胜诉减轻赔付压力，律师费仍在。|刚想割就看到胜诉！|总算等到判决了。|公开法务支出和后续程序。|胜诉不等于争议立刻消失。|看销售能否改善再加仓。", "The win reduces liability, but legal fees remain.|I was about to sell when the win came through!|The ruling finally arrived.|Disclose legal costs and remaining proceedings.|A win doesn't erase controversy overnight.|I'll watch sales before adding."},
            {"copycat.lose", "败诉了，希望认真处理原厂权益。|赔付和已购版本怎么办？|这次判决都摆出来了！|别编造判决以外的禁令。|网传赔偿数字没有来源。|原作粉和买家都需要说明。", "The case was lost. Respect the original developer's rights.|Explain compensation and existing buyers' access.|There's an actual ruling now!|Don't invent injunctions outside its scope.|Those rumored damages have no source.|Original fans and buyers both need an explanation.", "赔付和法务成本都要算。|我还以为能赢！|套牢又等来败诉。|等判决和实际费用披露。|短期销量挡不住法律支出。|先看现金流再动仓。", "Count damages and legal costs.|I thought they'd win!|Underwater and now a loss in court.|Wait for the judgment and actual costs.|Short-term sales won't erase the legal bill.|I'll check cash flow before changing position."},
            {"copycat.apology", "愿意道歉是开始。|改名下架后买家怎么办？|换了名字，对照图还在。|别猜测未公开的条款。|私下交易传闻没有证据。|老玩家想知道后续安排。", "An apology is a start.|What happens to buyers after the rename and withdrawal?|Changing the name won't erase the comparisons.|Don't invent undisclosed terms.|There's no evidence for rumors of a private deal.|Longtime players want to know what happens next.", "下架止损也影响未来收入。|公告来了，我的卖单没成交！|至少处理方向明确了。|披露改名、下架和退款费用。|止损收不回已花的研发费。|等后续收入明细再决定。", "Withdrawal limits exposure but affects future revenue.|The announcement is out and my sell order hasn't filled!|At least the response is clearer.|Disclose rename, withdrawal and refund costs.|Cutting losses won't recover development spending.|I'll wait for future revenue details before deciding."},
            {"ea.start", "期待参与开发，看游戏逐步完善。|定价和完成度请说清楚。|半成品上架，更新表呢？|关键是承诺是否具体。|说评论是托要有证据。|先观察几次更新。", "I'm excited to see the game improve during development.|Explain the price and current state.|The unfinished game is on sale. Where's the update plan?|Specific promises matter.|Claims of paid comments need evidence.|I'll watch a few updates first.", "提前回款还要覆盖后续开发。|EA 一开就想追，先看定价！|担心后续维护预算不足。|分列收入、开发费和退款。|首周销量不能保证长期需求。|观察更新和现金流再加仓。", "Early receipts still need to fund development.|EA is open; check the price before chasing!|I worry maintenance won't be funded.|Separate revenue, development costs and refunds.|First-week sales don't guarantee lasting demand.|I'll watch updates and cash flow before adding."},
            {"ea.stall", "希望团队诚实说明停滞原因。|付费玩家有权要求时间表。|更新日志呢？等待成玩法了！|别无证据猜测团队解散。|催更的人不一定是水军。|有实际更新再推荐朋友。", "Please explain honestly why progress stalled.|Paying players deserve a schedule.|Where are the patch notes? Waiting is the gameplay now!|Don't claim the team dissolved without evidence.|People asking for updates aren't necessarily paid agitators.|I'll recommend it when there is an actual update.", "长期停工可能引发退款。|催更帖看得我睡不着！|收钱后没进度最吓人。|披露进度、退款和剩余预算。|热度不能代替更新。|看到复工再补仓。", "A prolonged stall risks refunds.|The update complaints are keeping me awake!|Taking money without progress is alarming.|Disclose progress, refunds and remaining budget.|Attention doesn't replace updates.|I'll add only after work resumes."},
            {"ea.graduate.hit", "一路更新到精彩正式版，谢谢兑现承诺！|希望剩余问题也继续修。|陪到 1.0，这次等值了！|更新记录说明怎样走到今天。|好评是买的？先拿证据。|终于能推荐完整版本了。", "The updates led to a great full release. Thanks for delivering!|Please fix the remaining issues too.|From EA to 1.0, this wait paid off!|The update history shows how the team got here.|Claims that praise was bought need evidence.|I can finally recommend the full version.", "成功转正利于长尾，也要算开发成本。|差点昨晚就卖光了！|老股民终于敢笑。|分开公布 EA 和正式版新增销售。|已有玩家未必重复付费。|看后续留存再决定。", "Graduation can support long-tail sales; count development costs too.|I almost sold everything last night!|This old shareholder can finally smile.|Separate EA receipts from new full-release sales.|Existing owners may not pay again.|I'll watch retention before deciding."},
            {"ea.graduate.flop", "陪这么久等来这样的正式版，失望。|请逐项解释未兑现的承诺。|毕业答辩现场翻车！|退款条件要看平台实际规则。|别传播未经证实的退款数字。|先修问题并说明后续吧。", "After following this so long, the full release disappoints.|Explain which promises remain unfulfilled.|It fell apart at the graduation exam!|Actual platform rules govern refunds.|Don't spread unverified refund figures.|Fix the problems and explain what's next.", "退款和违约成本都要核算。|等毕业等来翻车！|早期收入现在面临退款。|分列退款、违约和正式版收入。|EA 用户不能当作必然二次购买。|先看补救和现金流。", "Account for refunds and contractual costs.|I waited for graduation and got a flop!|Early receipts now face refund risk.|Separate refunds, contractual costs and full-release revenue.|Don't assume EA owners will buy again.|I'll watch the response and cash flow first."},
            {"ea.graduate", "终于到 1.0 了，谢谢团队。|请列出正式版与路线图的差距。|毕业啦，先看看存档能不能接上。|转正后仍要看实际内容。|操控评价的说法没有证据。|希望正式版继续维护。", "We reached 1.0. Thanks to the team.|List gaps between release and the roadmap.|Graduation day! I'll check whether my save works.|Judge the released game by its actual content.|Review manipulation claims lack evidence.|I hope support continues after release.", "分清新销量和已有 EA 用户。|1.0 来了，我纠结要不要追！|终于等到转正，还得看后续。|披露 EA 收入、新销量和成本。|完成开发不保证销量大涨。|等几个销售周再动仓。", "Separate new sales from existing EA owners.|1.0 is here; should I chase? |Graduation finally arrived; now for the follow-through.|Disclose EA revenue, new sales and costs.|Completion doesn't guarantee a sales surge.|I'll wait a few sales weeks before moving."},
            {"ea.rugpull", "付费支持的游戏就这么放弃？请说明退款！|停止更新伤害信任，责任要说清楚。|钱收了坑不填，这叫毕业？|退款渠道以实际通知为准。|预谋跑路的传言没有证据。|以后再看到这家的 EA 会格外谨慎。", "We paid to support this and now it's abandoned? Explain refunds!|Abandoning updates damages trust; address remaining obligations.|Took the money and left it unfinished—is that graduation?|Use the actual refund notice for channels.|There's no evidence this was planned from the start.|I'll be cautious about this studio's next EA.", "省下开发费，也要算退款和信用损失。|跑路了，我的仓位怎么救！|前科可能影响下次融资。|披露实际退款和现金余额。|短期省钱不代表未来转化不受影响。|先看退款处理再谈补仓。", "Savings in development must be weighed against refunds and lost trust.|They abandoned it! How do I save this position?|This record could hurt the next funding round.|Disclose actual refunds and cash balance.|Saving money now doesn't protect future conversion.|I'll watch the refund response before adding."},
        };

        private static string[] CommerceReplies(string key, bool investor, bool zh)
        {
            for (int i = 0; i < CommerceReplyData.GetLength(0); i++)
                if (CommerceReplyData[i, 0] == key)
                    return CommerceReplyData[i, investor ? (zh ? 3 : 4) : (zh ? 1 : 2)].Split('|');
            return null;
        }
    }
}
