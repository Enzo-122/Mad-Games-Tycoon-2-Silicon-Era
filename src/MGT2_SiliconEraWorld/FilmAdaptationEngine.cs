using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal sealed class FilmAdaptation
    {
        internal int Id, IpId, Medium, Budget, Route, Genre, StartYear, ProductionLeft, ReleaseYear;
        internal int MediaScore, AudienceScore, GrossWeeks, Fidelity, Harmony, Buzz, Risk, SourceScore;
        internal int PrestigeDelta, FansDelta, SalesPercent, LastTick;
        internal long Contribution, Revenue, WeeklyRevenue;
        internal string IpName = "", SourceName = "", SourceStory = "", AdaptedStory = "";
        internal int[] Tags;
        internal string[] Reviews;
        internal string ReviewLanguage = "";
        internal bool FromLlm;
    }

    internal static class FilmAdaptationEngine
    {
        internal const int MinPrestige = 80;
        private const int MaxActive = 8;
        private const int MaxArchive = 40;
        internal static readonly string[] Media = { "动画剧集", "流媒体真人剧", "院线大电影" };
        internal static readonly string[] Budgets = { "中小成本", "主流大制作", "顶级大片" };
        internal static readonly string[] Routes = { "忠于原著", "现代重塑", "放手魔改" };
        internal static readonly int[] Durations = { 16, 20, 24 };
        private static readonly int[] BaseCosts = { 550000, 825000, 1300000 };
        internal static int Revision;

        internal struct Source
        {
            internal gameScript Game;
            internal GameStoryRecord Story;
            internal int BestScore;
        }

        internal struct Preview
        {
            internal int Fidelity, Harmony, Buzz, Risk;
            internal long Cost;
            internal GameStoryEngine.StoryEvaluation Story;
        }

        internal static string T(string key)
        {
            return NativeOptimizationWindow.TranslateForBridge(key);
        }

        internal static string F(string key, params object[] values)
        {
            try { return string.Format(T(key), values); }
            catch (FormatException) { return string.Format(key, values); }
        }

        private static bool InIp(gameScript game, int id)
        {
            return game != null && (game.myID == id || game.mainIP == id ||
                (game.script_mainIP != null && game.script_mainIP.myID == id));
        }

        internal static Source FindSource(mainScript main, gameScript ip)
        {
            Source source = new Source { Game = ip, BestScore = ip.reviewTotal };
            if (main.games_ == null || main.games_.arrayGamesScripts == null) return source;
            foreach (gameScript game in main.games_.arrayGamesScripts)
            {
                if (!InIp(game, ip.myID) || game.inDevelopment || game.typ_contractGame) continue;
                source.BestScore = Math.Max(source.BestScore, game.reviewTotal);
                GameStoryRecord story;
                if (!WorldState.Stories.TryGetValue(game.myID, out story)) continue;
                if (source.Story == null || game.reviewTotal > source.Game.reviewTotal ||
                    (game.reviewTotal == source.Game.reviewTotal && game.myID > source.Game.myID))
                {
                    source.Game = game;
                    source.Story = story;
                }
            }
            return source;
        }

        internal static int[] Baseline(Source source)
        {
            return source.Story == null ? new int[5] :
                new[] { source.Story.Slot0, source.Story.Slot1, source.Story.Slot2, source.Story.Slot3, source.Story.Slot4 };
        }

        internal static string TagsSummary(int[] tags)
        {
            var parts = new string[5];
            for (int i = 0; i < parts.Length; i++)
            {
                var slot = GameStoryEngine.Slots[i];
                parts[i] = T(slot.Tags[Mathf.Clamp(tags[i], 0, slot.Tags.Length - 1)].Label);
            }
            return string.Join(" · ", parts);
        }

        internal static Preview Evaluate(mainScript main, Source source, int medium, int budget, int route, int[] tags)
        {
            var story = GameStoryEngine.Evaluate(main, source.Game, tags);
            int changed = 0, conflicts = 0;
            if (source.Story != null)
            {
                int[] baseline = Baseline(source);
                for (int i = 0; i < tags.Length; i++)
                {
                    var slot = GameStoryEngine.Slots[i];
                    if (baseline[i] == tags[i]) continue;
                    changed++;
                    if (slot.Tags[Mathf.Clamp(baseline[i], 0, slot.Tags.Length - 1)].ThemeGroup != slot.Tags[tags[i]].ThemeGroup)
                        conflicts++;
                }
            }
            return new Preview {
                Story = story,
                Fidelity = Score((source.Story == null ? 78 : 96) - changed * 4 - conflicts * 7 - route * 9 + (medium == 0 ? 5 : 0)),
                Harmony = Score(45 + story.HarmonyLevel * 21 + Mathf.RoundToInt(story.QualityBonus * 75)),
                Buzz = Score(28 + Mathf.RoundToInt(story.LaunchHypeBonus * 1.1f) + route * 11 + medium * 5 + budget * 4 + AiEcosystemEngine.FilmBuzzBonus(main)),
                Risk = Score(8 + medium * 8 + route * 10 + conflicts * 5 + story.ControversyLevel * 9 +
                    Math.Max(0, story.NarrativeDifficulty + (medium == 2 ? 1 : 0) - (budget + 1)) * 9 - budget * 4),
                Cost = ProductionCost(main.year, medium, budget)
            };
        }

        internal static long ProductionCost(int year, int medium, int budget)
        {
            double era = 1 + Mathf.Clamp((year - 1976) / 12f, 0f, 4f);
            return (long)Math.Round(BaseCosts[medium] * (1 + budget * .8) * era *
                (StudioDifficulty.IsHardcore ? 1.15 : 1) / 5000) * 5000;
        }

        internal static double RevenueMultiplier()
        {
            return StudioDifficulty.IsHardcore ? .80 : (StudioDifficulty.Mode == 2 ? 1.15 : 1);
        }

        internal static bool CanStart(mainScript main, gameScript ip, out string message)
        {
            message = "";
            if (!OpinionEngine.CanWrite(main)) message = "联机模式为只读。";
            else if (!FilmEnabled()) message = "影视制片功能已在配置中关闭。";
            else if (!PatentAndIpEngine.IsOwnedIp(main, ip, MinPrestige)) message = "请选择一个具备声望的自有 IP（IP 声望 ≥ 80）。";
            else
            {
                int active = 0;
                foreach (var film in WorldState.FilmAdaptations)
                {
                    if (film.ReleaseYear != 0 && film.GrossWeeks >= 12) continue;
                    if (film.IpId == ip.myID)
                    {
                        message = "该 IP 已有影视项目处于制片或分账期。";
                        return false;
                    }
                    active++;
                }
                if (active >= MaxActive) message = "已有 8 部作品在制片或分账，请等待项目结束。";
            }
            return message.Length == 0;
        }

        internal static bool Start(mainScript main, gameScript ip, int medium, int budget, int route, int[] tags,
            out FilmAdaptation film, out string message)
        {
            return Start(main, ip, medium, budget, route, tags, false, out film, out message);
        }

        internal static bool Start(mainScript main, gameScript ip, int medium, int budget, int route, int[] tags,
            bool automated, out FilmAdaptation film, out string message)
        {
            film = null;
            if (!CanStart(main, ip, out message)) return false;
            if (medium < 0 || medium >= Media.Length || budget < 0 || budget >= Budgets.Length ||
                route < 0 || route >= Routes.Length || tags == null || tags.Length != 5)
            {
                message = "影视方案无效。";
                return false;
            }
            Source source = FindSource(main, ip);
            int[] baseline = Baseline(source);
            for (int i = 0; i < tags.Length; i++)
            {
                bool ahead;
                if (tags[i] < 0 || tags[i] >= GameStoryEngine.Slots[i].Tags.Length ||
                    (!GameStoryEngine.IsTagUnlocked(main, i, tags[i], out ahead) && tags[i] != baseline[i]))
                {
                    message = "请选择已经解锁的剧情标签。";
                    return false;
                }
            }
            Preview preview = Evaluate(main, source, medium, budget, route, tags);
            if (main.money < preview.Cost)
            {
                message = "资金不足，无法支付制片出资。";
                return false;
            }
            film = new FilmAdaptation {
                Id = WorldState.AllocId(), IpId = ip.myID, IpName = Limit(string.IsNullOrEmpty(ip.ipName) ? ip.GetNameSimple() : ip.ipName, 256),
                SourceName = Limit(source.Game.GetNameSimple(), 256), SourceScore = Score(source.BestScore), Genre = ip.maingenre,
                SourceStory = source.Story == null ? "" : Limit(TagsSummary(baseline) + "\n" + source.Story.Synopsis, 2000),
                AdaptedStory = Limit(GameStoryEngine.BuildSynopsis(main, source.Game, tags), 2000),
                Tags = (int[])tags.Clone(), Medium = medium, Budget = budget, Route = route, StartYear = main.year,
                ProductionLeft = Durations[medium], Contribution = preview.Cost, LastTick = WeekKey(main),
                Fidelity = preview.Fidelity, Harmony = preview.Harmony, Buzz = preview.Buzz, Risk = preview.Risk
            };
            main.Pay(preview.Cost, 12);
            WorldState.FilmAdaptations.Insert(0, film);
            if (automated) BusinessAutoPilot.MarkFilm(film.Id);
            else BusinessAutoPilot.RememberFilm(medium, budget, route);
            Revision++;
            message = "制片合作已立项。";
            return true;
        }

        internal static int WeekKey(mainScript main)
        {
            return (main.year * 13 + main.month) * 6 + main.week;
        }

        internal static void TickWeekly(mainScript main)
        {
            if (!OpinionEngine.CanWrite(main)) return;
            int week = WeekKey(main);
            foreach (FilmAdaptation film in WorldState.FilmAdaptations)
            {
                if (film.LastTick == week || film.GrossWeeks >= 12) continue;
                film.LastTick = week;
                Revision++;
                if (film.ReleaseYear == 0)
                {
                    if (--film.ProductionLeft == 0) Release(main, film);
                    continue;
                }
                int passed = film.GrossWeeks;
                double decay = film.Medium == 1 ? .88 : (film.Medium == 2 ? .69 : .80);
                long earn = (long)Math.Round(film.WeeklyRevenue * Math.Pow(decay, passed));
                main.Earn(earn, 11);
                film.Revenue += earn;
                film.GrossWeeks++;
            }
            Trim();
        }

        internal static void Trim()
        {
            int finished = 0;
            for (int i = 0; i < WorldState.FilmAdaptations.Count; i++)
            {
                if (WorldState.FilmAdaptations[i].GrossWeeks < 12) continue;
                if (++finished <= MaxArchive) continue;
                WorldState.FilmAdaptations.RemoveAt(i--);
            }
        }

        private static gameScript FindIp(mainScript main, int id)
        {
            gameScript first = OptimizationEngine.FindGame(main, id);
            if (!first || first.ownerID == main.myID) return first;
            foreach (gameScript game in main.games_.arrayGamesScripts)
                if (game != null && game.myID == id && game.ownerID == main.myID) return game;
            return null;
        }

        private static void Release(mainScript main, FilmAdaptation film)
        {
            gameScript ip = FindIp(main, film.IpId);
            float prestige = ip == null ? 0f : ip.ipPunkte;
            int shock = UnityEngine.Random.Range(0, 100) < film.Risk ? 9 + film.Risk / 4 : 0;
            float quality = 23f + film.SourceScore * .28f + Mathf.Clamp(prestige / 55f, 0, 14) +
                (film.Harmony - 45) * .24f + film.Budget * 5 + WorldState.PlayerSentiment * .09f - film.Risk * .09f;
            film.MediaScore = Score(Mathf.RoundToInt(quality + film.Fidelity * .13f - shock + UnityEngine.Random.Range(-4, 5)));
            film.AudienceScore = Score(Mathf.RoundToInt(quality + film.Fidelity * .18f + film.Buzz * .06f -
                shock * 1.15f + UnityEngine.Random.Range(-5, 6)));
            int outcome = (film.MediaScore + film.AudienceScore * 2) / 3;
            film.ReleaseYear = main.year;
            film.PrestigeDelta = outcome >= 78 ? 24 + film.Medium * 8 : (outcome >= 61 ? 7 : -12 - shock / 3);
            film.FansDelta = outcome >= 78 ? 1400 + film.Medium * 1200 + film.Buzz * 23 : (outcome >= 61 ? 450 : -550 - shock * 25);
            film.SalesPercent = outcome >= 78 ? 12 + film.Medium * 3 : (outcome >= 61 ? 5 : -3);
            double opening = film.Medium == 2 ? .87 : (film.Medium == 1 ? .43 : .52);
            film.WeeklyRevenue = (long)Math.Round(ProductionBaseCost(film) * RevenueMultiplier() * opening *
                (.24 + outcome * outcome / 7200.0) * (.85 + film.Buzz / 190.0));
            if (ip != null)
            {
                float old = ip.ipPunkte;
                ip.ipPunkte = Mathf.Clamp(old + film.PrestigeDelta, 0, 1000);
                film.PrestigeDelta = Mathf.RoundToInt(ip.ipPunkte - old);
                PatentAndIpEngine.SafeAddFans(main, film.FansDelta, film.Genre);
            }
            else
            {
                film.PrestigeDelta = film.FansDelta = film.SalesPercent = 0;
            }
            if (BusinessAutoPilot.FilmReleased(main, film))
            {
                film.Reviews = AiReviewEngine.BuildOfflineFilmReviews(film);
                film.ReviewLanguage = AiReviewEngine.DetectActiveLang();
            }
            else
            {
                AiReviewEngine.DispatchFilmReview(main, film);
                OpinionEngine.FilmRelease(main, film, outcome);
            }
        }

        // Scale the receipts independently from the higher hardcore production cost.
        private static long ProductionBaseCost(FilmAdaptation film)
        {
            double era = 1 + Mathf.Clamp((film.StartYear - 1976) / 12f, 0f, 4f);
            long cost = (long)Math.Round(BaseCosts[film.Medium] * (1 + film.Budget * .8) * era / 5000) * 5000;
            long hardcoreCost = (long)Math.Round(BaseCosts[film.Medium] * (1 + film.Budget * .8) * era * 1.15 / 5000) * 5000;
            return film.Contribution == hardcoreCost ? cost : film.Contribution;
        }

        internal static float SaleFactor(gameScript game)
        {
            if (WorldState.FilmAdaptations.Count == 0 || game.ownerID != game.mS_.myID || !FilmEnabled()) return 1f;
            foreach (FilmAdaptation film in WorldState.FilmAdaptations)
                if (film.ReleaseYear > 0 && film.GrossWeeks < 8 && InIp(game, film.IpId))
                    return 1f + film.SalesPercent / 100f;
            return 1f;
        }

        private static bool FilmEnabled()
        {
            var setting = SiliconEraWorldPlugin.CfgEnablePatentsAndIp;
            return setting == null || setting.Value;
        }

        private static int Score(int value) { return Mathf.Clamp(value, 0, 100); }
        private static string Limit(string value, int max)
        {
            return string.IsNullOrEmpty(value) || value.Length <= max ? (value ?? "") : value.Substring(0, max);
        }

        private static string Pack(string value) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? "")); }

        private static string Unpack(string value, int max)
        {
            if (value.Length > max * 6) throw new InvalidDataException("Oversized film field");
            string decoded = Encoding.UTF8.GetString(Convert.FromBase64String(value));
            if (decoded.Length > max) throw new InvalidDataException("Oversized film field");
            return decoded;
        }

        internal static void Write(StringBuilder builder)
        {
            Trim();
            foreach (FilmAdaptation f in WorldState.FilmAdaptations)
            {
                long[] numbers = { f.Id, f.IpId, f.Medium, f.Budget, f.Route, f.Genre, f.StartYear, f.ProductionLeft,
                    f.ReleaseYear, f.MediaScore, f.AudienceScore, f.GrossWeeks, f.Fidelity, f.Harmony, f.Buzz, f.Risk,
                    f.SourceScore, f.PrestigeDelta, f.FansDelta, f.SalesPercent, f.LastTick, f.Contribution, f.Revenue,
                    f.WeeklyRevenue, f.FromLlm ? 1 : 0 };
                builder.Append("FILM");
                foreach (long n in numbers) builder.Append('\t').Append(n.ToString(CultureInfo.InvariantCulture));
                foreach (int tag in f.Tags) builder.Append('\t').Append(tag);
                string[] strings = { f.IpName, f.SourceName, f.SourceStory, f.AdaptedStory, f.ReviewLanguage };
                foreach (string field in strings) builder.Append('\t').Append(Pack(field));
                if (f.Reviews != null)
                    foreach (string line in f.Reviews) builder.Append('\t').Append(Pack(line));
                builder.AppendLine();
            }
        }

        private static int Int(string[] row, int index, int min, int max)
        {
            int value = int.Parse(row[index], CultureInfo.InvariantCulture);
            if (value < min || value > max) throw new InvalidDataException("Invalid film field at " + index);
            return value;
        }

        private static long Money(string[] row, int index)
        {
            long value = long.Parse(row[index], CultureInfo.InvariantCulture);
            if (value < 0 || value > 10000000000L) throw new InvalidDataException("Invalid film amount");
            return value;
        }

        internal static void Read(string[] row)
        {
            if (row.Length != 36 && row.Length != 44)
                throw new InvalidDataException("Incomplete film row");
            var f = new FilmAdaptation {
                Id = Int(row, 1, 1, int.MaxValue), IpId = Int(row, 2, 0, int.MaxValue),
                Medium = Int(row, 3, 0, 2), Budget = Int(row, 4, 0, 2), Route = Int(row, 5, 0, 2),
                Genre = Int(row, 6, -1, int.MaxValue), StartYear = Int(row, 7, 1, int.MaxValue),
                ProductionLeft = Int(row, 8, 0, 24), ReleaseYear = Int(row, 9, 0, int.MaxValue),
                MediaScore = Int(row, 10, 0, 100), AudienceScore = Int(row, 11, 0, 100), GrossWeeks = Int(row, 12, 0, 12),
                Fidelity = Int(row, 13, 0, 100), Harmony = Int(row, 14, 0, 100), Buzz = Int(row, 15, 0, 100),
                Risk = Int(row, 16, 0, 100), SourceScore = Int(row, 17, 0, 100), PrestigeDelta = Int(row, 18, -100, 100),
                FansDelta = Int(row, 19, -20000, 20000), SalesPercent = Int(row, 20, -3, 18),
                LastTick = Int(row, 21, 0, int.MaxValue), Contribution = Money(row, 22), Revenue = Money(row, 23),
                WeeklyRevenue = Money(row, 24), FromLlm = Int(row, 25, 0, 1) != 0, Tags = new int[5],
                IpName = Unpack(row[31], 256), SourceName = Unpack(row[32], 256), SourceStory = Unpack(row[33], 2000),
                AdaptedStory = Unpack(row[34], 2000), ReviewLanguage = Unpack(row[35], 64)
            };
            if (f.ReleaseYear == 0 ? (row.Length != 36 || f.ProductionLeft == 0 || f.GrossWeeks != 0) :
                (row.Length != 44 || f.ProductionLeft != 0 || f.ReleaseYear < f.StartYear))
                throw new InvalidDataException("Inconsistent film lifecycle");
            for (int i = 0; i < f.Tags.Length; i++) f.Tags[i] = Int(row, 26 + i, 0, GameStoryEngine.Slots[i].Tags.Length - 1);
            if (row.Length == 44)
            {
                f.Reviews = new string[8];
                for (int i = 0; i < f.Reviews.Length; i++) f.Reviews[i] = Unpack(row[36 + i], 600);
            }
            WorldState.FilmAdaptations.Add(f);
            Revision++;
        }
    }
}
