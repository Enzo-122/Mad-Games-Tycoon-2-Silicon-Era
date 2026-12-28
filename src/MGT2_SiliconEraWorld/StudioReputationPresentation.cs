using System;
using System.Collections.Generic;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    internal static partial class StudioReputationEngine
    {
        internal static readonly string[] AxisLabels = { "作品良心", "商业吃相", "商战手段", "原创诚意", "AI 与技术伦理", "社区诚意" };
        private static readonly string[] AxisEnglish = { "Craft", "Fairness", "Honor", "Originality", "AI and technology ethics", "Community" };

        private static string Text(bool zh, string chinese, string english) { return zh ? chinese : english; }

        private static string Rating(bool zh)
        {
            if (Overall >= 62) return Text(zh, "广受信赖", "Trusted");
            if (Overall >= 55) return Text(zh, "总体好评", "Well regarded");
            if (Overall <= 38) return Text(zh, "信誉低迷", "Poor reputation");
            if (Overall <= 45) return Text(zh, "争议缠身", "Controversial");
            return Text(zh, "评价分化", "Mixed reputation");
        }

        private static void Label(List<string> labels, bool condition, bool zh, string chinese, string english)
        {
            if (condition && labels.Count < 3) labels.Add(Text(zh, chinese, english));
        }

        private static List<string> Nicknames(bool zh)
        {
            var labels = new List<string>(3);
            Label(labels, AiExpansion.Overlord, zh, "算力霸主", "Compute Overlord");
            Label(labels, _eaScar >= 12, zh, "EA 跑路王", "Early Access Runaway");
            Label(labels, Scores[3] <= 36, zh, "裁缝大师", "Patchwork Studio");
            Label(labels, Scores[2] <= 36, zh, "档期刺客", "Launch Day Assassin");
            Label(labels, Scores[4] <= 36, zh, "AI 炼丹厂", "AI Factory");
            Label(labels, Scores[1] <= 36, zh, "赛博鹅厂", "Digital Gatekeeper");
            Label(labels, Overall <= 44, zh, "黑红流量王", "Outrage Magnet");
            Label(labels, Overall >= 62, zh, "业界良心", "Industry Good Citizen");
            Label(labels, Scores[0] >= 68, zh, "慢工出细活", "Polish Perfectionist");
            Label(labels, Scores[4] >= 64 && Memories.Exists(m => m.Action == "launch.artisan"), zh, "纯手作匠人", "Handcrafted Artisan");
            Label(labels, Scores[1] >= 65, zh, "开源圣人", "Open Licensing Champion");
            Label(labels, Scores[5] >= 65 && Scores[3] >= 58, zh, "情怀守护神", "Keeper of the Classics");
            Label(labels, Scores[4] >= 64, zh, "技术极客", "Tech Enthusiast");
            if (labels.Count == 0) labels.Add(Memories.Count == 0
                ? Text(zh, "新锐工作室", "Up-and-coming Studio")
                : Text(zh, "稳健务实派", "Steady Operator"));
            return labels;
        }

        internal static string UiRating() { return OpinionEngine.CommunityText(Rating(true)); }

        internal static string UiBadges()
        {
            var badges = Nicknames(true);
            for (int i = 0; i < badges.Count; i++) badges[i] = OpinionEngine.CommunityText(badges[i]);
            return string.Join("  ·  ", badges.ToArray());
        }

        internal static List<string> UiMemories(int limit)
        {
            var lines = new List<string>();
            for (int i = 0; i < Memories.Count && i < limit; i++)
            {
                var m = Memories[i];
                lines.Add(m.Week / 48 + " · " + m.Subject + " · " + OpinionEngine.CommunityText(MemoryVerb(m.Action, true)));
            }
            return lines;
        }

        private static string MemoryVerb(string key, bool zh)
        {
            switch (key)
            {
                case "ea.graduate.hit": return Text(zh, "诚意更新并推出优质 EA 1.0", "delivered a strong Early Access 1.0 after sustained updates");
                case "ea.graduate": return Text(zh, "兑现 EA 转正承诺", "delivered the promised Early Access 1.0");
                case "ea.graduate.flop": return Text(zh, "EA 转正口碑失利", "received poor Early Access 1.0 reviews");
                case "ea.rugpull": return Text(zh, "抢先体验提桶跑路", "abandoned an Early Access release");
                case "snipe.start": return Text(zh, "商业狙击对手发售档期", "targeted a rival's launch window");
                case "snipe.backfire": return Text(zh, "商战狙击反噬", "saw its launch ambush backfire");
                case "award.scandal": return Text(zh, "卷入买奖丑闻", "was implicated in an awards bribery scandal");
                case "ip.cross":
                case "dlc.hit": return Text(zh, "跨厂联动收获好评", "earned goodwill through a studio crossover");
                case "copycat.borrow": return Text(zh, "以竞品为借鉴立项", "started development based on a competing game");
                case "copycat.expose": return Text(zh, "借鉴争议被玩家曝光", "faced public scrutiny for copying a rival");
                case "copycat.lose": return Text(zh, "版权纠纷败诉赔款", "lost a copyright dispute and paid damages");
                case "copycat.settle": return Text(zh, "就借鉴争议支付和解金", "paid to settle a copying dispute");
                case "revive.hit": return Text(zh, "经典 IP 重启获好评", "revived a classic IP to strong reviews");
                case "classic.done": return Text(zh, "兑现玩家复刻请愿", "fulfilled a fan petition to revive a classic");
                case "classic.respond": return Text(zh, "主动回应社区请愿", "responded to a community request");
                case "classic.missed": return Text(zh, "错过经典作品回归承诺", "missed a promise to bring back a classic");
                case "launch.backlash": return Text(zh, "首发引发玩家炎上", "faced player backlash at launch");
                case "patent.open": return Text(zh, "通过开放专利授权取得版税", "earned royalties through open patent licensing");
                case "patent.won":
                case "patent.lost": return Text(zh, "独家专利维权引发争议", "drew criticism over exclusive patent enforcement");
                case "ai.controversy": return Text(zh, "AI 使用遭创作者和玩家抵制", "faced a player and creator backlash over AI use");
                case "ai.ethics": return Text(zh, "回应 AI 素材与伦理争议", "responded to an AI sourcing and ethics dispute");
                case "ai.transparent": return Text(zh, "采用透明署名并支付创作者分成", "credited creators and paid their share");
                case "store.low": return Text(zh, "持续执行 12% 商店低抽成", "maintained a 12% storefront commission");
                case "store.high": return Text(zh, "持续执行 30% 商店高抽成", "maintained a 30% storefront commission");
                case "launch.streak": return Text(zh, "连续第三部作品获 90 分以上", "released a third consecutive game scoring 90 or above");
                case "launch.quality": return Text(zh, "推出高分作品", "released a highly rated game");
                case "launch.poor": return Text(zh, "首发评价低于 60 分", "released a game that scored below 60");
                case "launch.polished": return Text(zh, "通过制作优化工坊完成发行打磨", "polished the release in the Optimization Workshop");
                case "launch.original": return Text(zh, "剧情工坊原创作获得好评", "earned high reviews with an original Story Workshop project");
                case "launch.artisan": return Text(zh, "作品获得人工匠心认证", "released a game with Artisan Certification");
                case "startup.outreach": return Text(zh, "接触了本地玩家", "met local players");
                case "startup.press": return Text(zh, "回应了杂志邀约", "answered the press");
                case "startup.replace": return Text(zh, "为首批产品返工", "reworked the first batch");
                case "startup.cuts": return Text(zh, "压低了质检成本", "cut quality control costs");
                case "startup.retail": return Text(zh, "调整了零售渠道", "changed retail distribution");
                case "compute.supply": return Text(zh, "收紧了芯片供应", "restricted chip supply");
                case "compute.open": return Text(zh, "开放了模型权重", "released model weights");
                case "compute.award": return Text(zh, "获得年度模型奖", "won a model award");
                default: return null;
            }
        }

        private static string MemoryText(ReputationMemory memory, bool zh)
        {
            return memory.Week / 48 + " · " + memory.Subject + " · " + MemoryVerb(memory.Action, zh);
        }

        private static string Profile(bool zh)
        {
            var sb = new StringBuilder();
            sb.Append(Rating(zh)).Append(" (").Append(Overall).Append("/100) · ");
            sb.Append(string.Join(" / ", Nicknames(zh).ToArray())).Append(". ");
            string[] labels = zh ? AxisLabels : AxisEnglish;
            for (int i = 0; i < labels.Length; i++)
            {
                if (i > 0) sb.Append(" · ");
                sb.Append(labels[i]).Append(' ').Append(Scores[i]);
            }
            return sb.ToString();
        }

        internal static void AppendContext(StringBuilder sb, mainScript main, bool zh)
        {
            if (!Enabled || main == null || main.multiplayer || main.mpLobbyOpen) return;
            sb.Append(Text(zh, "公司风评：", "Studio reputation: ")).AppendLine(Profile(zh));
            for (int i = 0; i < Memories.Count && i < 4; i++)
                sb.Append("  · ").AppendLine(MemoryText(Memories[i], zh));
            if (Overall <= 45)
                sb.AppendLine(Text(zh, "媒体更挑剔，负面争议仍会带来话题热度。", "The press is skeptical, even as controversy draws attention."));
        }

        private static string ThreadSnapshot()
        {
            var values = new List<string>(6);
            ReputationMemory good = Memories.Find(m => m.Change > 0);
            ReputationMemory bad = Memories.Find(m => m.Change < 0);
            foreach (bool zh in new[] { true, false })
            {
                values.Add(Pack(Profile(zh)));
                values.Add(Pack(good == null ? "" : MemoryText(good, zh)));
                values.Add(Pack(bad == null ? "" : MemoryText(bad, zh)));
            }
            var portrait = new List<string> { Rating(true), Overall.ToString(Invariant) };
            foreach (int score in Scores) portrait.Add(score.ToString(Invariant));
            portrait.AddRange(Nicknames(true));
            values.Add(Pack(string.Join("\t", portrait.ToArray())));
            values.Add(Pack(ArchiveMemory(good)));
            values.Add(Pack(ArchiveMemory(bad)));
            return string.Join(".", values.ToArray());
        }

        private static string ArchiveMemory(ReputationMemory memory)
        {
            if (memory == null) return "";
            return (memory.Week / 48).ToString(Invariant) + "\t" + memory.Subject + "\t" + memory.Action;
        }

        private static string LocalizedMemory(string value, string fallback)
        {
            if (value.Length == 0) return "";
            string[] fields = value.Split('\t');
            if (fields.Length != 3) return fallback;
            string verb = MemoryVerb(fields[2], true);
            return verb == null ? fallback : fields[0] + " · " + fields[1] + " · " + OpinionEngine.CommunityText(verb);
        }

        private static string LocalizedPortrait(string value, string fallback)
        {
            string[] fields = value.Split('\t');
            if (fields.Length < 9 || fields.Length > 11) return fallback;
            var sb = new StringBuilder(OpinionEngine.CommunityText(fields[0]));
            sb.Append(" (").Append(fields[1]).Append("/100) · ");
            for (int i = 8; i < fields.Length; i++)
            {
                if (i > 8) sb.Append(" / ");
                sb.Append(OpinionEngine.CommunityText(fields[i]));
            }
            sb.Append(". ");
            for (int i = 0; i < AxisLabels.Length; i++)
            {
                if (i > 0) sb.Append(" · ");
                sb.Append(OpinionEngine.CommunityText(AxisLabels[i])).Append(' ').Append(fields[i + 2]);
            }
            return sb.ToString();
        }

        private static string[] ThreadFacts(string detail, bool zh, bool localized)
        {
            var values = (detail ?? "").Split('.');
            int start = zh ? 0 : 3;
            if (values.Length != 6 && values.Length != 9) return new[] { "", "", "" };
            var facts = new[] { Unpack(values[start]), Unpack(values[start + 1]), Unpack(values[start + 2]) };
            if (localized && values.Length == 9)
            {
                facts[0] = LocalizedPortrait(Unpack(values[6]), facts[0]);
                facts[1] = LocalizedMemory(Unpack(values[7]), facts[1]);
                facts[2] = LocalizedMemory(Unpack(values[8]), facts[2]);
            }
            return facts;
        }

        private static string ThreadText(bool zh, bool localized, string chinese, string english)
        {
            if (!localized) return Text(zh, chinese, english);
            string translated = OpinionEngine.CommunityText(chinese);
            return !zh && translated == chinese ? english : translated;
        }

        internal const string ThreadTitleLabel = "【公司风评】大家怎么评价 {0} 的行事作风？";

        internal static string ThreadTitle(string studio, bool zh)
        {
            return string.Format(ThreadText(zh, true, ThreadTitleLabel,
                "[Studio Reputation] What do you make of how {0} does business?"), studio);
        }

        internal static string ThreadBody(string detail, bool zh, bool localized)
        {
            string[] facts = ThreadFacts(detail, zh, localized);
            var sb = new StringBuilder(ThreadText(zh, localized, "聊聊这家公司的实际做法，欢迎拿旧账和新表现一起对照。", "How does this studio actually do business? Compare its older decisions with its recent work."));
            if (facts[0].Length > 0) sb.Append(' ').Append(facts[0]);
            if (facts[1].Length > 0) sb.Append(" · ").Append(string.Format(ThreadText(zh, localized, "近期高光：{0}", "Recent highlight: {0}"), facts[1]));
            if (facts[2].Length > 0) sb.Append(" · ").Append(string.Format(ThreadText(zh, localized, "近期旧账：{0}", "Recent controversy: {0}"), facts[2]));
            return sb.ToString();
        }

        internal static string[] ThreadReplies(string detail, bool zh, bool localized)
        {
            string[] facts = ThreadFacts(detail, zh, localized);
            bool good = facts[1].Length > 0;
            bool bad = facts[2].Length > 0;
            return new[]
            {
                good ? string.Format(ThreadText(zh, localized, "先贴一条实绩：{0}", "I'll start with something they actually did: {0}"), facts[1]) :
                    ThreadText(zh, localized, "我愿意等等，上架见真章。立项会先别给我发预购券。", "I'll give them time to ship. Keep the preorder coupon until there's a game."),
                bad ? string.Format(ThreadText(zh, localized, "回 1L，旧账也贴全：{0}", "Reply #1: put this on the record too: {0}"), facts[2]) :
                    ThreadText(zh, localized, "回 1L，漂亮话我见多了。开卖之后更不更新才算数。", "Reply #1: heard enough pitch decks. Show me what happens after release."),
                ThreadText(zh, localized, "六项分开看才有意思。好游戏和好老板，打分的根本不是同一拨人。", "Those six scores tell different stories. Enjoying a game and trusting its publisher are separate calls."),
                ThreadText(zh, localized, "回 2L，我先试玩。真要修了，多写点更新日志，比开三场发布会管用。", "Reply #2: demo first for me. If they fix something, patch notes beat three showcases."),
                ThreadText(zh, localized, "刚看完你们吵架，关注倒是给了。转化率别算上我，钱包没动。", "Just watched the whole argument and followed the thread. Leave my wallet out of your conversion numbers."),
                ThreadText(zh, localized, "回 3L，下季度回来翻楼。想让我改口，就把这次承诺兑现。", "Reply #3: see you here next quarter. I'll change my mind when they deliver on this one.")
            };
        }
    }
}
