using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    public static partial class AiReviewEngine
    {
        // The current Steam build stores the predecessor ID as originalGameID.
        private static readonly FieldInfo PredecessorIdField = typeof(gameScript).GetField("vorgaengerID",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        internal sealed class SeriesLineage
        {
            internal gameScript Predecessor, Latest;
            internal int Gap, ScoreDelta, Count, Best, PriorBest, Root;
            internal double Average;
            internal GameStoryRecord PreviousStory, CurrentStory;
        }

        internal static bool IsSeriesEntry(gameScript game)
        {
            return game != null && game.portID < 0 && !game.typ_contractGame && !game.typ_bundle &&
                !game.typ_bundleAddon && !game.typ_budget && !game.typ_goty && !game.typ_addon && !game.typ_mmoaddon;
        }

        private static bool IsReleasedEntry(gameScript game, int year, int month)
        {
            return IsSeriesEntry(game) && !game.inDevelopment && !game.schublade && !game.pubAngebot &&
                game.reviewTotal > 0 && game.date_year >= 1976 && game.date_month >= 1 && game.date_month <= 12 &&
                (game.date_year < year || (game.date_year == year && game.date_month <= month));
        }

        private static gameScript FindEntry(Dictionary<int, gameScript> games, int id)
        {
            gameScript match;
            return id >= 0 && games.TryGetValue(id, out match) ? match : null;
        }

        internal static gameScript DirectPredecessor(gameScript game, Dictionary<int, gameScript> games)
        {
            if (game.script_vorgaenger != null && game.script_vorgaenger != game) return game.script_vorgaenger;
            var predecessor = PredecessorIdField == null ? null : FindEntry(games, (int)PredecessorIdField.GetValue(game));
            if (predecessor != null && predecessor != game) return predecessor;
            return game.typ_nachfolger || game.typ_remaster || game.typ_spinoff ? FindEntry(games, game.originalGameID) : null;
        }

        internal static int SeriesRoot(gameScript game, Dictionary<int, gameScript> games, HashSet<int> visited)
        {
            visited.Clear();
            while (game != null && visited.Add(game.myID))
            {
                int id = game.script_mainIP != null && game.script_mainIP != game ? game.script_mainIP.myID : game.mainIP;
                if (id >= 0 && id != game.myID)
                {
                    var root = game.script_mainIP != null && game.script_mainIP.myID == id ? game.script_mainIP : FindEntry(games, id);
                    if (root == null) return id;
                    game = root;
                    continue;
                }
                var previous = DirectPredecessor(game, games);
                if (previous == null || previous == game) return game.myID;
                game = previous;
            }
            return -1;
        }

        private static int CompareRelease(gameScript a, gameScript b)
        {
            int order = a.date_year.CompareTo(b.date_year);
            if (order == 0) order = a.date_month.CompareTo(b.date_month);
            if (order == 0) order = a.myID.CompareTo(b.myID);
            return order;
        }

        internal static Dictionary<int, gameScript> SeriesGames(mainScript main, gameScript current)
        {
            var games = new Dictionary<int, gameScript>();
            if (main.games_ != null && main.games_.arrayGamesScripts != null)
                foreach (gameScript game in main.games_.arrayGamesScripts)
                    if (game != null && game.myID >= 0) games[game.myID] = game;

            var direct = DirectPredecessor(current, games);
            if (direct != null && direct != current) games[direct.myID] = direct;
            if (current.script_mainIP != null && current.script_mainIP != current)
                games[current.script_mainIP.myID] = current.script_mainIP;
            return games;
        }

        internal static SeriesLineage BuildSeriesLineage(mainScript main, gameScript current, int year, int month)
        {
            if (main == null || !IsSeriesEntry(current)) return null;
            var games = SeriesGames(main, current);
            var direct = DirectPredecessor(current, games);
            var visited = new HashSet<int>();
            int root = SeriesRoot(current, games, visited);
            int directRoot = direct == null ? root : SeriesRoot(direct, games, visited);
            var result = new SeriesLineage();
            gameScript latest = null;
            long sum = 0;
            foreach (gameScript game in games.Values)
            {
                if (game.myID == current.myID || !IsReleasedEntry(game, year, month)) continue;
                int candidateRoot = SeriesRoot(game, games, visited);
                if (game != direct && (candidateRoot < 0 || (candidateRoot != root && candidateRoot != directRoot))) continue;
                if (latest == null || CompareRelease(game, latest) > 0) latest = game;
                result.Count++;
                result.Best = Math.Max(result.Best, game.reviewTotal);
                sum += game.reviewTotal;
            }
            if (latest == null) return null;
            result.Latest = latest;
            result.Root = root;
            result.PriorBest = result.Best;
            result.Predecessor = direct != null && direct.myID != current.myID && IsReleasedEntry(direct, year, month) ? direct : latest;
            result.Gap = year - latest.date_year - (month < latest.date_month ? 1 : 0);
            result.ScoreDelta = current.reviewTotal - result.Predecessor.reviewTotal;
            if (IsReleasedEntry(current, year, month))
            {
                result.Count++;
                result.Best = Math.Max(result.Best, current.reviewTotal);
                sum += current.reviewTotal;
            }
            result.Average = (double)sum / result.Count;
            WorldState.Stories.TryGetValue(result.Predecessor.myID, out result.PreviousStory);
            WorldState.Stories.TryGetValue(current.myID, out result.CurrentStory);
            return result;
        }

        private static string SeriesText(string chinese, string english, bool isZh, bool localize)
        {
            return localize ? WorkbenchIntegration.Localize(chinese) : (isZh ? chinese : english);
        }

        private static string DescribeSeries(SeriesLineage lineage, int year, int month, bool chinese, bool localize)
        {
            if (lineage == null) return "";
            var prev = lineage.Predecessor;
            int interval = Math.Max(0, year - prev.date_year - (month < prev.date_month ? 1 : 0));
            string verdict = lineage.ScoreDelta > 0 ? SeriesText("进步", "improvement", chinese, localize) :
                (lineage.ScoreDelta == 0 ? SeriesText("持平", "unchanged", chinese, localize) : SeriesText("滑坡", "decline", chinese, localize));
            var text = new StringBuilder();
            text.AppendFormat(CultureInfo.InvariantCulture, SeriesText(
                "前作《{0}》 · {1} 年发售 · 相隔 {2} 年 · 评分 {3}/100 · 累计销量 {4:N0} · 本作 {5:+0;-0;0} 分（{6}）",
                "Predecessor: {0}, released in {1}, {2} years ago, scored {3}/100 and sold {4:N0} units. This title: {5:+0;-0;0} points ({6}).",
                chinese, localize), prev.GetNameSimple(), prev.date_year, interval, prev.reviewTotal, prev.sellsTotal, lineage.ScoreDelta, verdict).AppendLine();
            text.AppendFormat(CultureInfo.InvariantCulture, SeriesText(
                "系列累计发售 {0} 部 · 历史最高 {1}/100 · 历史均分 {2:0.#}/100",
                "Series history: {0} released titles, highest {1}/100, average {2:0.#}/100.", chinese, localize),
                lineage.Count, lineage.Best, lineage.Average).AppendLine();
            if (lineage.Gap >= 8)
                text.AppendFormat(CultureInfo.InvariantCulture, SeriesText("时隔 {0} 年，经典 IP 重启回归。",
                    "The classic series returns after {0} years.", chinese, localize), lineage.Gap).AppendLine();
            if (lineage.PreviousStory != null)
                text.AppendFormat(CultureInfo.InvariantCulture, SeriesText("前作剧情梗概：{0}\n前作剧情标签：{1}",
                    "Predecessor synopsis: {0}\nPredecessor story tags: {1}", chinese, localize),
                    lineage.PreviousStory.Synopsis, lineage.PreviousStory.TagSummary).AppendLine();
            return text.ToString().TrimEnd();
        }

        private static void AppendSeriesPrompt(StringBuilder text, SeriesLineage lineage, gameScript game, int year, int month, bool chinese)
        {
            if (lineage == null) return;
            string kind = game.typ_remaster ? (chinese ? "重制版" : "remaster") :
                game.typ_spinoff ? (chinese ? "衍生外传" : "spin-off") : (chinese ? "续作" : "sequel");
            text.AppendLine(chinese ? "【系列对比 · " + kind + "】" : "[SERIES COMPARISON · " + kind + "]");
            text.AppendLine(DescribeSeries(lineage, year, month, chinese, false));
            text.AppendLine(chinese
                ? "三家媒体和五位玩家都须点名前作，结合分差和已知资料写出具体对比。三家媒体分别侧重玩法的进化与缩水、老粉情怀与新人门槛、剧情承接。五位玩家分别以老粉、新人、玩法老手、剧情玩家和观望买家的身份回应这些角度。重制版关注保留与重做，外传关注世界观连结与独立可读性。剧情资料不足时只评价已知设定，严禁编造衔接事件。"
                : "All three outlets and all five players must name the predecessor and make a specific comparison grounded in the score delta and dossier. Give the three outlets different angles: mechanical improvements and regressions, nostalgia versus the newcomer barrier, and story continuity. Write the five player reactions as a returning fan, a newcomer, a mechanics veteran, a story fan and a cautious buyer. For a remaster, compare what was retained and reworked; for a spin-off, discuss its ties to the original setting and how well it stands alone. When story details are sparse, stick to known premises and never invent connecting events.");
        }

        private static string SeriesPressLine(SeriesLineage lineage, int outlet, gameScript game)
        {
            if (lineage == null) return "";
            if (outlet == 0)
            {
                string comparison = lineage.ScoreDelta > 0 ? "这次完成度比《{0}》更高，系列的招牌体验得到了打磨。" :
                    (lineage.ScoreDelta < 0 ? "这一部的完成度没赶上《{0}》，熟悉系列的玩家会察觉落差。" :
                    "综合表现和《{0}》打平，熟悉系列的玩家仍有自己的取舍。");
                string name = lineage.Predecessor.GetNameSimple();
                string angle = game.typ_remaster ? "重制《{0}》的难题是把体验打磨好，同时保留当年让人记住它的节奏。" :
                    (game.typ_spinoff ? "评价这部外传，要看熟悉《{0}》的玩家能否找到共同的世界观，新玩家能否独立读懂。" : null);
                return string.Format(WorkbenchIntegration.Localize(comparison), name) +
                    (angle == null ? "" : string.Format(WorkbenchIntegration.Localize(angle), name));
            }
            if (outlet == 1)
            {
                var story = lineage.PreviousStory;
                if (story == null || story.IsPureGameplay || string.IsNullOrEmpty(story.TagSummary))
                    return WorkbenchIntegration.Localize("可以从这一部补课，现有剧情档案还看不出前后篇是否直接相连。");
                var current = lineage.CurrentStory;
                string currentTags = current == null ? "" : current.TagSummary;
                if (!string.IsNullOrEmpty(currentTags))
                    return string.Format(WorkbenchIntegration.Localize("前作的「{0}」与本作的「{1}」是对照剧情承接的线索。"), story.TagSummary, currentTags);
                return string.Format(WorkbenchIntegration.Localize("可先回顾前作的「{0}」，再看这一部如何交代旧故事。"), story.TagSummary);
            }
            if (lineage.Gap >= 8)
                return WorkbenchIntegration.Localize(game.myID % 2 == 0
                    ? "等了这么多年又见到这个系列，老粉有旧回忆，新人还得有跟得上的第一章。"
                    : "久违的系列回到货架，老玩家急着重温设定，新玩家更在乎能否跟上。");
            return WorkbenchIntegration.Localize("追过前作的玩家有许多话题，新玩家更关心游戏能否把旧设定说清楚。");
        }

        private static void AppendSeriesPlayers(StringBuilder text, SeriesLineage lineage, gameScript game)
        {
            string name = lineage.Predecessor.GetNameSimple();
            string fan = lineage.Gap >= 8 ? "等了 {0} 年，终于又看到这个系列发新作了。"
                : "《{0}》之后我就一直等下一部，这次总算玩到了。";
            string score = lineage.ScoreDelta > 0 ? "《{0}》我也玩过，这次整体完成度更合我意。" :
                (lineage.ScoreDelta < 0 ? "通关后我还是更喜欢《{0}》，续篇有几次让我想回去重玩。" :
                "玩完和《{0}》的感受差不多，各有值得回去玩的地方。");
            AppendSeriesPlayer(text, string.Format(WorkbenchIntegration.Localize(fan), lineage.Gap >= 8 ? lineage.Gap.ToString() : name), "阿诚（老玩家）");
            AppendSeriesPlayer(text, string.Format(WorkbenchIntegration.Localize("我没玩过《{0}》，希望开场能把之前的事交代清楚。"), name), "阿哲（新玩家）");
            AppendSeriesPlayer(text, string.Format(WorkbenchIntegration.Localize(score), name), "小林（玩法玩家）");
            AppendSeriesPlayer(text, SeriesPressLine(lineage, 1, game), "小舟（剧情玩家）");
            AppendSeriesPlayer(text, string.Format(WorkbenchIntegration.Localize("《{0}》的口碑我还记得，先看看到底有哪些地方改了。"), name), "老K（观望玩家）");
        }

        private static void AppendSeriesPlayer(StringBuilder text, string quote, string persona)
        {
            text.Append('「').Append(quote).Append("」 —— ").AppendLine(WorkbenchIntegration.Localize(persona));
        }
    }
}
