using System;
using System.Collections.Generic;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        private static void AddStudioArticles(Dictionary<string, Article> articles)
        {
            string[] titles = { "Demo invitation from a local computer fair",
            "A magazine requests a review copy",
            "Defects in the first production run",
            "Regional distribution talks" };
            string[] choices = { "Rent a booth and demo the game",
            "Hand out free demo copies",
            "Save the money and keep developing",
            "Send a copy and give an interview",
            "Send a standard review copy",
            "Decline this issue’s invitation",
            "Rework the whole batch to protect your reputation",
            "Sort and ship, risking bad reviews",
            "Restock one week later with free stickers and manuals",
            "Offer a bigger cut for more shelf space",
            "Keep direct-sales margins",
            "Pilot sales in a few stores" };
            for (int type = 8; type <= 11; type++)
                for (int option = 0; option < 3; option++)
                {
                    int index = (type - 8) * 3 + option;
                    string choice = IndustryEventsEngine.ChoiceCaption(type, option);
                    articles.Add("event." + type + "." + option, new Article {
                        Title = IndustryEventsEngine.StartupTitles[type-8], EnglishTitle = titles[type-8],
                        Perspectives = new[] { choice, choices[index], choice, choices[index] } });
                }
            articles.Add("compute.embargo", new Article {
                Title = "芯片限供引发反垄断争议", EnglishTitle = "Chip restrictions spark antitrust concerns",
                Perspectives = new[] { "开发者担心买不到算力卡。",
            "Developers worry they won’t get compute cards.",
            "少卖的卡，靠榜单第一能赚回来吗？",
            "Can the top spot pay for all those lost card sales?" } });
        }

        private static int StudioTopic(string key)
        {
            if (key == "compute.embargo") return 4;
            if (string.IsNullOrEmpty(key)) return -1;
            if (key.StartsWith("event.8.", StringComparison.Ordinal)) return 0;
            if (key.StartsWith("event.9.", StringComparison.Ordinal)) return 1;
            if (key.StartsWith("event.10.", StringComparison.Ordinal)) return 2;
            if (key.StartsWith("event.11.", StringComparison.Ordinal)) return 3;
            return -1;
        }

        private static readonly string[] LocalDebate = {
            "上次排队半小时，只玩到了教学关。",
            "能让制作人亲自听听反馈吗？",
            "小展会最容易发现冷门好游戏。",
            "试玩版留个双人关吧。",
            "这届展会的摊位费可不便宜。",
            "现场玩家能一眼挑出操作问题。",
            "编辑玩到最后一关再打分吧。",
            "这本杂志的攻略救过我。",
            "评测版和零售版差多少？",
            "别只登宣传图，想看实际画面。",
            "截稿前别把测试时间挤没了。",
            "我买游戏前习惯先翻杂志。",
            "这批货读到一半会卡住吗？",
            "坏了能直接回店换吗？",
            "包装上标一下批次吧。",
            "宁可多等几天，也要能玩。",
            "返工费和退货费总得付一样。",
            "希望他们公布抽检结果。",
            "小地方的店也能进货吗？",
            "多给渠道分成会涨价吗？",
            "我这边一直买不到现货。",
            "先看看第一批卖得怎么样。",
            "直营的售后有人管吗？",
            "货架位置好，路过就能看到。",
            "小实验室上哪儿买卡？",
            "把芯片都留给自己，谁还敢合作？",
            "我持有股票也怕监管找上门。",
            "对手迟早会自己造芯片。",
            "销量让给别人，值得吗？",
            "等开源替代方案成熟就换。"
        };
        private static readonly string[] EnglishDebate = {
            "Last time I waited half an hour just to play the tutorial.",
            "Can the designer hear our feedback in person?",
            "Small shows are where I find hidden gems.",
            "Give us a two-player level in the demo.",
            "Booth space costs a fortune this year.",
            "You can spot control issues by watching someone play.",
            "I hope the reviewer reaches the final level before scoring it.",
            "That magazine’s guides saved me more than once.",
            "How close is the review build to the retail version?",
            "Print some gameplay shots, not just promo art.",
            "Leave time to test before the print deadline.",
            "I check the magazines before buying games.",
            "Will this batch freeze halfway through loading?",
            "Can I exchange a faulty copy at the shop?",
            "Please put the batch number on the box.",
            "I’ll wait a few days for a copy that works.",
            "It’s either rework costs or return costs.",
            "I hope they publish the inspection results.",
            "Can shops in small towns get copies too?",
            "Will a bigger retailer cut drive up prices?",
            "It’s never in stock where I live.",
            "Let’s see how the first shipment sells.",
            "Who handles support for direct orders?",
            "A good shelf spot gets people’s attention.",
            "Where can a small lab even buy a card?",
            "Who will partner with them if they keep the chips?",
            "I own shares and even I’m worried about regulators.",
            "Rivals will make their own chips eventually.",
            "Is it worth handing sales to someone else?",
            "I’ll switch once the open alternative is ready."
        };

        private static string[] StudioReplies(int topic, bool investor, bool zh, bool display)
        {
            string[] lines = new string[6];
            for (int i = 0; i < 6; i++)
            {
                int j = topic * 6 + (investor ? (i + 4) % 6 : i);
                lines[i] = display ? Copy(LocalDebate[j], EnglishDebate[j]) : zh ? LocalDebate[j] : EnglishDebate[j];
            }
            return lines;
        }
    }
}
