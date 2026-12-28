using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Mgt2Industry;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    public static partial class AiEcosystemEngine
    {
        private const int TrackCount = 5;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly Dictionary<string, int> Architectures = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static readonly string[] ArchitectureLabels = {
            "多模态全能", "代码与逻辑推理专精", "图像与视频生成专精", "对话与剧情交互专精", "竞技与风控识别专精"
        };
        private static readonly string[] TrackLabels = { "综合总榜", "代码推理榜", "图像视频榜", "对话剧情榜", "竞技风控榜" };
        private static readonly FieldInfo NoticeField = AccessTools.Field(typeof(IndustryPlugin), "Notice");
        [ThreadStatic] private static int requestedArchitecture;

        public static string ArchitectureName(int architecture)
        {
            return T(ArchitectureLabels[Mathf.Clamp(architecture, 0, TrackCount - 1)]);
        }

        public static int ModelArchitecture(string modelName)
        {
            int architecture;
            return modelName != null && Architectures.TryGetValue(modelName, out architecture) ? architecture : 0;
        }

        internal static float TrainingMultiplier(string modelName)
        {
            return ModelArchitecture(modelName) == 0 ? 1f : 1.15f;
        }

        private static long ArchitectureSurcharge(long cost)
        {
            return cost / 4 + (cost % 4 == 0 ? 0 : 1);
        }

        public static long ArchitectureTrainingCost(int tier, int architecture)
        {
            if (architecture < 0 || architecture >= TrackCount) return -1;
            long cost = IndustryNativeApi.TrainingCost(tier);
            return cost < 0 || architecture != 0 ? cost : cost + ArchitectureSurcharge(cost);
        }

        public static string StartArchitectureTraining(string modelName, int tier, int architecture)
        {
            var plugin = IndustryPlugin.Instance;
            if (!OpinionEngine.CanWrite(OwnerMain(plugin))) return T("当前仅可查看。");
            if (architecture < 0 || architecture >= TrackCount) return T("请选择有效的模型架构。");
            int previous = requestedArchitecture;
            requestedArchitecture = architecture;
            try
            {
                return IndustryNativeApi.StartTraining(modelName, tier) ? "" :
                    T(NoticeField.GetValue(plugin) as string ?? "模型训练未能启动。");
            }
            finally { requestedArchitecture = previous; }
        }

        private static bool BeforeTraining(AiState __0, int __2, int __3, ref long __4, AiSynergy __5,
            ref string __6, ref bool __result, out long __state)
        {
            __state = 0;
            var plugin = IndustryPlugin.Instance;
            if (__0 == null || !ReferenceEquals(__0, State(plugin))) return true;
            if (!OpinionEngine.CanWrite(OwnerMain(plugin)))
            {
                __6 = T("当前仅可查看。");
                __result = false;
                return false;
            }
            if (__2 < 1 || __2 > 3 || __3 < 2015 || __3 > 9999) return true;
            long cost = AiBusiness.TrainingCost(__2, __5);
            long surcharge = requestedArchitecture == 0 ? ArchitectureSurcharge(cost) : 0L;
            long total = cost + surcharge;
            var industry = PlayerIndustry(OwnerMain(plugin));
            decimal combinedCost = (decimal)__0.totalCost + industry.gpu.totalCost + industry.seasons.totalCost;
            if (__4 < total || combinedCost + total > long.MaxValue || __0.lastWeekCost > long.MaxValue - total)
            {
                __6 = T(requestedArchitecture == 0 ? "资金不足或账目已达上限，无法支付多模态训练费。" : "资金不足或账目已达上限，无法支付模型训练启动费。");
                __result = false;
                return false;
            }
            __state = surcharge;
            return true;
        }

        private static void AfterTraining(AiState __0, ref long __4, bool __result, long __state)
        {
            if (!__result || !ReferenceEquals(__0, State(IndustryPlugin.Instance))) return;
            AiModel model = __0.models[__0.models.Count - 1];
            __4 -= __state;
            __0.totalCost += __state;
            model.trainingCost += __state;
            AiExpansion.ForgetModel(model.name);
            PruneArchitectures(__0);
            if (requestedArchitecture == 0) Architectures.Remove(model.name);
            else Architectures[model.name] = requestedArchitecture;
            Revision++;
        }

        internal static bool Finished(AiModel model)
        {
            return model != null && !model.retired && model.researchWeeksLeft == 0 &&
                model.sizeTier >= 1 && model.sizeTier <= 3 && !string.IsNullOrEmpty(model.name);
        }

        private static void PruneArchitectures(AiState state)
        {
            if (state.models == null) return;
            var models = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AiModel model in state.models)
                if (model != null && !model.retired && model.name != null) models.Add(model.name);
            foreach (string name in new List<string>(Architectures.Keys))
                if (!models.Contains(name)) Architectures.Remove(name);
        }

        private sealed class Lab
        {
            internal readonly string Name, EarlyModel, LaterModel, CurrentModel;
            internal readonly int Since, Architecture, Strength;
            internal Lab(string name, int since, int architecture, int strength, string early, string later, string current)
            {
                Name = name; Since = since; Architecture = architecture; Strength = strength;
                EarlyModel = early; LaterModel = later; CurrentModel = current;
            }
        }

        private static readonly Lab[] Labs = {
            new Lab("Google DeepMind", 2015, 0, 12, "Inception-v3", "Gemini 1", "Gemini Pro"),
            new Lab("OpenAI", 2015, 0, 13, "GPT-2", "GPT-4", "GPT Omni"),
            new Lab("Microsoft Research", 2015, 1, 8, "ResNet", "CodeBERT", "Phi Reasoner"),
            new Lab("NVIDIA Research", 2015, 2, 7, "Fast Photo Style", "StyleGAN3", "Cosmos"),
            new Lab("Meta AI Research", 2015, 3, 8, "fastText", "Llama 2", "Llama Dialogue"),
            new Lab("IBM Research", 2015, 4, 5, "DeepQA", "Watson Assistant", "Granite Guardian"),
            new Lab("Tencent AI Lab", 2016, 4, 6, "Honor of Kings AI", "Juewu", "Hunyuan Guardian"),
            new Lab("Baidu Research", 2016, 3, 6, "Deep Speech 2", "ERNIE 3.0", "ERNIE Dialogue"),
            new Lab("Alibaba DAMO Academy", 2017, 1, 7, "AliNLP", "Qwen", "Qwen Coder"),
            new Lab("Adobe Research", 2017, 2, 5, "Sensei Imaging", "Firefly 1", "Firefly Video"),
            new Lab("Kakao Brain", 2017, 2, 4, "Kakao Vision", "Karlo", "Karlo Studio"),
            new Lab("NAVER AI Lab", 2019, 3, 4, "Clova NLP", "HyperCLOVA", "HyperCLOVA X"),
            new Lab("Anthropic", 2021, 0, 11, "Claude Research", "Claude 2", "Claude Sonnet"),
            new Lab("Mistral AI", 2023, 1, 8, "Mistral Research", "Mistral 7B", "Codestral")
        };

        internal static int EmbargoLabCount { get { return Labs.Length; } }

        internal static string EmbargoLabName(int index, int year, int ownership)
        {
            if (index < 0 || index >= Labs.Length || year < Labs[index].Since || AiExpansion.Subsidiary(ownership, Labs[index].Name))
                return null;
            return Labs[index].Name;
        }

        internal static string[][] EmbargoTargets(int year, int ownership)
        {
            var rows = new List<string[]>();
            for (int i = 0; i < Labs.Length; i++)
            {
                string name = EmbargoLabName(i, year, ownership);
                if (name != null) rows.Add(new[] { i.ToString(Invariant), name });
            }
            return rows.ToArray();
        }

        private sealed class Entry
        {
            internal string Key, Name, Company;
            internal int Architecture, Score, Compute;
            internal AiModel Model;
            internal bool Subsidiary;
        }

        private sealed class QuarterRanks
        {
            internal readonly Dictionary<string, int>[] Tracks = new Dictionary<string, int>[TrackCount];
            internal int Quarter = -1;
            internal QuarterRanks()
            {
                for (int i = 0; i < Tracks.Length; i++)
                    Tracks[i] = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private static QuarterRanks currentRanks = new QuarterRanks(), previousRanks = new QuarterRanks();
        private static int newsMask;

        private static int ScoreForTrack(int score, int architecture, int track)
        {
            return architecture == 0 ? score : architecture == track ? score + 14 : Math.Max(0, score - 18);
        }

        private static int EstimateModelCompute(AiState state, AiModel model)
        {
            double compute = state.ownedCompute;
            if (double.IsNaN(compute) || double.IsInfinity(compute)) compute = 0;
            return (int)Math.Round(Math.Max(0, Math.Min(15000, compute)) *
                (.4 + .2 * model.sizeTier));
        }

        private static int EstimateLabCompute(int year, int strength, int quarter, int lab)
        {
            double era = Math.Max(0, Math.Min(35, year - 2015));
            return (int)Math.Round(Math.Min(15000, (18 + strength * 3) * Math.Pow(1.27, era) *
                (.92 + .02 * Rand(quarter, lab + 89, 9))));
        }

        private static List<Entry> BuildRanking(mainScript main, AiState state, int quarterIndex, int track)
        {
            var entries = new List<Entry>();
            int year = 1976 + quarterIndex / 4;
            if (year < 2015) return entries;
            int ownership = AiExpansion.Ownership(main);
            for (int i = 0; i < Labs.Length; i++)
            {
                Lab lab = Labs[i];
                if (year < lab.Since) continue;
                int score = 38 + lab.Strength + Math.Min(30, (year - 2015) * 2) + Rand(quarterIndex, i + 71, 7) - 3;
                bool subsidiary = AiExpansion.Subsidiary(ownership, lab.Name);
                int penalty = subsidiary ? 0 : AiExpansion.Suppression(ownership, i);
                entries.Add(new Entry {
                    Subsidiary = subsidiary,
                    Key = "N" + i.ToString(Invariant), Company = lab.Name, Architecture = lab.Architecture,
                    Name = year <= 2019 ? lab.EarlyModel : year <= 2023 ? lab.LaterModel : lab.CurrentModel,
                    Score = Math.Max(0, ScoreForTrack(score, lab.Architecture, track) - penalty),
                    Compute = EstimateLabCompute(year, lab.Strength, quarterIndex, i)
                });
            }
            if (state != null && state.models != null)
            {
                string company = main.GetCompanyName();
                foreach (AiModel model in state.models)
                {
                    if (!Finished(model)) continue;
                    int architecture = ModelArchitecture(model.name);
                    int compute = EstimateModelCompute(state, model);
                    float quality = float.IsNaN(model.quality) ? 0f : Mathf.Clamp01(model.quality);
                    int score = (int)Math.Round(28 + model.sizeTier * 7 + quality * 35 + Math.Min(13, Math.Sqrt(compute) * .38));
                    entries.Add(new Entry {
                        Key = "P" + model.name, Name = model.name, Company = company, Architecture = architecture,
                        Score = ScoreForTrack(score, architecture, track) + AiExpansion.ModelScore(model), Compute = compute, Model = model
                    });
                }
            }
            entries.Sort(delegate(Entry left, Entry right) {
                if (left.Subsidiary != right.Subsidiary) return left.Subsidiary ? 1 : -1;
                int order = right.Score.CompareTo(left.Score);
                if (order == 0) order = right.Compute.CompareTo(left.Compute);
                return order != 0 ? order : StringComparer.OrdinalIgnoreCase.Compare(left.Key, right.Key);
            });
            return entries;
        }

        private static Dictionary<string, int> RankPositions(List<Entry> entries)
        {
            var positions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < entries.Count; i++)
                if (!entries[i].Subsidiary) positions[entries[i].Key] = i + 1;
            return positions;
        }

        public static string[][] Leaderboard(int track)
        {
            var plugin = IndustryPlugin.Instance;
            var main = OwnerMain(plugin);
            if (!main || track < 0 || track >= TrackCount) return new string[0][];
            int now = Week(main) / 12;
            var entries = BuildRanking(main, State(plugin), now, track);
            var previous = previousRanks.Quarter == now - 1 ? previousRanks.Tracks[track] :
                currentRanks.Quarter == now - 1 ? currentRanks.Tracks[track] :
                RankPositions(BuildRanking(main, null, now - 1, track));
            var rows = new List<string[]>();
            for (int i = 0; i < entries.Count; i++)
            {
                Entry entry = entries[i];
                if (i >= 15 && !entry.Subsidiary) continue;
                int old;
                int place = i + 1;
                string change = !previous.TryGetValue(entry.Key, out old) ? T("新上榜") :
                    old > place ? "▲" + (old - place).ToString(Invariant) :
                    old < place ? "▼" + (place - old).ToString(Invariant) : "—";
                rows.Add(new[] {
                    entry.Subsidiary ? "—" : place.ToString(Invariant), entry.Subsidiary ? "—" : change, entry.Name,
                    entry.Subsidiary ? entry.Company + " · " + T("我方子公司实验室") : entry.Company,
                    entry.Subsidiary ? "2" : entry.Model == null ? "0" : "1",
                    ArchitectureName(entry.Architecture), entry.Score.ToString(Invariant), entry.Compute.ToString(Invariant)
                });
            }
            return rows.ToArray();
        }

        private static int LiveRank(mainScript main, AiState state, int quarterIndex)
        {
            if (state == null || state.operationsPaused || Tier(state) == 0) return 0;
            int best = 0;
            for (int track = 0; track < TrackCount; track++)
            {
                var entries = BuildRanking(main, state, quarterIndex, track);
                for (int i = 0; i < entries.Count && (best == 0 || i < best); i++)
                {
                    if (entries[i].Model == null) continue;
                    best = i + 1;
                    break;
                }
                if (best == 1) break;
            }
            return best;
        }

        private static void AwardBenchmarks(mainScript main, AiState state, int week)
        {
            if (main.year < 2015 || week % 48 != 47 || AiExpansion.HasAwards(main.year)) return;
            var winners = new AiExpansion.Winner[TrackCount];
            for (int track = 0; track < TrackCount; track++)
            {
                var board = BuildRanking(main, state, week / 12, track);
                if (board.Count == 0 || board[0].Subsidiary) continue;
                Entry first = board[0];
                winners[track] = new AiExpansion.Winner { Name = first.Name, Company = first.Company, Player = first.Model != null };
            }
            AiExpansion.RecordAwards(main, winners);
        }

        private static void UpdateQuarter(mainScript main, AiState state, int week)
        {
            int now = week / 12;
            if (currentRanks.Quarter != now)
            {
                previousRanks = currentRanks.Quarter == now - 1 ? currentRanks : new QuarterRanks();
                currentRanks = new QuarterRanks { Quarter = now };
                newsMask = 0;
            }
            var firstPlaces = new List<string>();
            for (int track = 0; track < TrackCount; track++)
            {
                var entries = BuildRanking(main, state, now, track);
                currentRanks.Tracks[track] = RankPositions(entries);
                if (state.operationsPaused || (newsMask & (1 << track)) != 0 ||
                    entries.Count == 0 || entries[0].Model == null) continue;
                newsMask |= 1 << track;
                firstPlaces.Add(T(TrackLabels[track]) + " · " + entries[0].Name);
            }
            if (firstPlaces.Count == 0) return;
            const string title = "玩家模型登顶全球 AI 排行榜";
            string body = string.Format(T("{0} 本季度登顶：{1}。"), main.GetCompanyName(), string.Join(" / ", firstPlaces.ToArray()));
            WorldState.AddPost(new CommunityPost { Year = main.year, Week = (main.month - 1) * 4 + main.week,
                Kind = PostKind.NextGenBreakthrough, Author = "科技新闻", Title = title, Body = body, Sentiment = 1 });
            WorldAlertHud.ShowToast(T(title), body, 0, 1);
        }

        private static bool ActiveSpecialist(AiState state, int architecture, int minimumTier)
        {
            if (state == null || state.operationsPaused || state.models == null) return false;
            foreach (AiModel model in state.models)
                if (Finished(model) && model.sizeTier >= minimumTier && ModelArchitecture(model.name) == architecture) return true;
            return false;
        }

        private static AiState PlayerAi(mainScript main)
        {
            var industry = PlayerIndustry(main);
            return industry == null ? null : industry.ai;
        }

        internal static int FilmBuzzBonus(mainScript main)
        {
            return OpinionEngine.CanWrite(main) && ActiveSpecialist(PlayerAi(main), 2, 2) ? 3 : 0;
        }
        private static void ArtBonus(taskGrafikVerbessern __0, ref float __result)
        {
            if (__0) VisualBonus(__0.gS_, ref __result);
        }

        private static void AudioBonus(taskSoundVerbessern __0, ref float __result)
        {
            if (__0) VisualBonus(__0.gS_, ref __result);
        }

        private static void VisualBonus(gameScript game, ref float result)
        {
            if (result > 1f && game && OpinionEngine.CanWrite(game.mS_) &&
                ActiveSpecialist(PlayerAi(game.mS_), 2, 2)) result *= 1.05f;
        }

        private static void BeforeQa(ref float __1, out float __state) { __state = __1; }

        private static void AfterQa(taskBugfixing __0, ref float __1, float __state)
        {
            if (__1 > __state && __0 && __0.gS_ && OpinionEngine.CanWrite(__0.gS_.mS_) &&
                ActiveSpecialist(PlayerAi(__0.gS_.mS_), 4, 1)) __1 *= 1.04f;
        }

        private static void MaintainDialogueSentiment(mainScript main, AiState state, int week)
        {
            if (state.operationsPaused || state.models == null || week % 8 != 0) return;
            foreach (AiModel model in state.models)
                if (Finished(model) && model.lastWeekOperating && (model.api || model.subscription) && ModelArchitecture(model.name) == 3)
                {
                    WorldState.PlayerSentiment = Math.Min(100, WorldState.PlayerSentiment + 1);
                    OpinionEngine.Touch();
                    return;
                }
        }

        private static string EncodeAiName(string name)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(name));
        }

        private static string DecodeAiName(string encoded, int maxLength)
        {
            if (encoded.Length > 512) return null;
            try
            {
                string name = Encoding.UTF8.GetString(Convert.FromBase64String(encoded));
                return name.Length > 0 && name.Length <= maxLength ? name : null;
            }
            catch (FormatException) { return null; }
        }

        private static void WriteBenchmarks(List<string> lines)
        {
            foreach (var architecture in Architectures)
                lines.Add("V2AI\tA\t" + EncodeAiName(architecture.Key) + "\t" + architecture.Value.ToString(Invariant));
            WriteQuarter(lines, currentRanks, "Q", newsMask);
            WriteQuarter(lines, previousRanks, "P", 0);
        }

        private static void WriteQuarter(List<string> lines, QuarterRanks ranks, string tag, int flags)
        {
            if (ranks.Quarter < 0) return;
            for (int track = 0; track < TrackCount; track++)
            {
                var row = new List<string> { "V2AI", tag, ranks.Quarter.ToString(Invariant), track.ToString(Invariant), flags.ToString(Invariant) };
                foreach (var position in ranks.Tracks[track])
                    row.Add(EncodeAiName(position.Key) + ":" + position.Value.ToString(Invariant));
                lines.Add(string.Join("\t", row.ToArray()));
            }
        }

        private static bool ReadBenchmarks(string[] fields)
        {
            if (fields.Length < 2) return false;
            if (fields[1] == "A")
            {
                int architecture;
                string name = fields.Length == 4 ? DecodeAiName(fields[2], 64) : null;
                if (name != null && int.TryParse(fields[3], out architecture) && architecture > 0 &&
                    architecture < TrackCount && Architectures.Count < 24) Architectures[name] = architecture;
                return true;
            }
            if (fields[1] != "Q" && fields[1] != "P") return false;
            int index, track, flags;
            if (fields.Length < 5 || fields.Length > 5 + Labs.Length + 24 ||
                !int.TryParse(fields[2], out index) || index < 0 || index > (9999 - 1976) * 4 + 3 ||
                !int.TryParse(fields[3], out track) || track < 0 || track >= TrackCount ||
                !int.TryParse(fields[4], out flags) || flags < 0 || flags >= 1 << TrackCount) return true;
            QuarterRanks ranks = fields[1] == "Q" ? currentRanks : previousRanks;
            if (ranks.Quarter >= 0 && ranks.Quarter != index) return true;
            ranks.Quarter = index;
            if (fields[1] == "Q") newsMask = flags;
            for (int i = 5; i < fields.Length; i++)
            {
                int split = fields[i].LastIndexOf(':');
                int place;
                if (split < 1 || !int.TryParse(fields[i].Substring(split + 1), out place) ||
                    place < 1 || place > Labs.Length + 24) continue;
                string key = DecodeAiName(fields[i].Substring(0, split), 65);
                if (key != null) ranks.Tracks[track][key] = place;
            }
            return true;
        }
    }
}
