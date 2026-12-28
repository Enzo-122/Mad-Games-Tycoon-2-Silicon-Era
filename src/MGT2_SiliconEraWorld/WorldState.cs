using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;

namespace Mgt2SiliconEraWorld
{
    public enum PatentCategory
    {
        GameplayMechanic = 0,
        GraphicsRendering = 1,
        OnlineAiMiddleware = 2,
        HardwareControl = 3
    }

    public sealed class PatentRecord
    {
        public int Id;
        public string Name = "";
        public PatentCategory Category;
        public int YearFiled;
        public int ExpiresYear;
        public bool OpenLicensing = true; // true = earn weekly royalties + goodwill; false = exclusive quality edge + enforcement
        public int ActiveLicensees;
        public long TotalRoyalties;
        public int EnforceCooldownWeeks;
    }

    public enum IpDealType
    {
        CrossStudioCrossover = 0,
        AnimeFilmAdaptation = 1,
        HardwareCoBrand = 2
    }

    public sealed class IpDealRecord
    {
        public int Id;
        public int IpGameId;
        public string IpName = "";
        public int PartnerId;
        public string PartnerName = "";
        public IpDealType DealType;
        public int WeeksLeft;
        public long WeeklyRoyalty;
        public long TotalEarned;
        public bool Completed;
    }

    public enum RivalArchetype
    {
        PrestigeAuteur = 0,
        BlockbusterTitan = 1,
        HardwareWarlord = 2,
        LiveServiceMogul = 3,
        IndiePurist = 4
    }

    public sealed class RivalProfile
    {
        public int PublisherId;
        public string Name = "";
        public RivalArchetype Archetype;
        public int Relation; // -100 .. +100
        public string Agenda = "";
        public int LastActionWeek;
    }

    public enum PostKind
    {
        PressReview = 0,
        RivalReaction = 1,
        CommunityThread = 2,
        RivalHeadline = 3,
        IndustryEvent = 4,
        ProductionOptimization = 5,
        NextGenBreakthrough = 6,
        InvestorForum = 7
    }

    public sealed class CommunityReply
    {
        public string Author = "";
        public string Role = "";
        public string Body = "";
        public int Sentiment;
        public int Likes;
    }

    public sealed class CommunityPost
    {
        public int Year;
        public int Week;
        public PostKind Kind;
        public string Author = "";
        public string Title = "";
        public string Body = "";
        public int Sentiment; // -1 Negative/Backlash, 0 Neutral/Mixed, +1 Positive
        public int Upvotes;
        public bool FromLlm;
        public readonly List<CommunityReply> Replies = new List<CommunityReply>();
        public string TopicTag = "";
        public int ActionGameId = -1;
        public bool ActionTaken;
        internal string OpinionAction, OpinionSubject, OpinionDetail, OpinionLanguage;
        internal bool OpinionBrief, OpinionStockKnown;
        internal double OpinionStockChange;
        internal int OpinionPlayerSentiment, OpinionInvestorSentiment;
        // Freeze market context with the post, including for asynchronous replies and save reloads.
        internal string OpinionVoice, OpinionCompany;
        internal int OpinionDownWeeks, OpinionUpWeeks;
        internal double OpinionDrawdown, OpinionPct4W;
        internal bool OpinionHas4W;
    }

    public sealed class IndustryEventDilemma
    {
        public int Id;
        public int EventTypeId;
        internal int QuotePreset, DeliveryWeek = -1;
        public string Title = "";
        public string Description = "";
        public string ChoiceAText = "";
        public string ChoiceBText = "";
        public string ChoiceCText = "";
        public int TargetPublisherId;
        public string TargetName = "";
        public long ScaleAmount;
        public int WeeksRemaining = 8;
        public bool Resolved;
        public string ResolutionText = "";
    }

    // v1.1.1: Real multi-week Rival Sales Blitz & Quality Counter-Crush record
    public sealed class ActiveBlitzRecord
    {
        public int Id;
        public int GameId;
        public string GameName = "";
        public int RivalId;
        public string RivalName = "";
        public int RivalQualityBar;
        public int PlayerScore;
        public int WeeksLeft = 8;
        public bool IsCounterCrushed;
        public float SalesMultiplier = 1f; // ~0.68..0.78 when suppressed, ~1.22..1.35 when counter-crushed
    }

    // v1.1.1: Annual Mad Games Awards Lobbying / Bribery Backlash record
    public sealed class AwardLobbyRecord
    {
        public int Id;
        public int GameId;
        public string GameName = "";
        public long CostPaid;
        public int Year;
        public int OriginalReview;
        public bool Resolved;
        public bool BacklashTriggered;
        public bool WonAward;
        public string Summary = "";
    }

    // v1.2.0: Era-Locked, World-Context-Aware Deep Press & Player Review Dossier
    public sealed class AiReviewDossier
    {
        public int Id;
        public int GameId;
        public string GameName = "";
        public int Year;
        public int Week;
        public int Score;
        public bool FromLlm;
        public string FullText = "";
        public string TrailblazerVerdict = "";
    }

    // v1.3.0: Custom Game Story & Narrative Mechanics record (persisted per save slot!)
    public sealed class GameStoryRecord
    {
        public int GameId;
        public string GameName = "";
        public int YearCreated;
        public int ReleaseYear;
        public int ReleaseScore;
        public int Slot0;
        public int Slot1;
        public int Slot2;
        public int Slot3;
        public int Slot4;
        public string TagSummary = "";
        public string Synopsis = "";
        public string VerdictTitle = "";
        public float QualityBonus;
        public float LaunchHypeBonus;
        public float SalesBuzzMult = 1f;
        public int ControversyLevel;
        public int HarmonyLevel;
        public int TechAheadCount;
        public bool IsPureGameplay;
        public int IpPreLaunchEstimate;
        // Optional trailing fields on VER 6 STORY rows. Zero means the original release rules.
        public int CultClassicThreshold;
        public int BacklashThreshold;
        public bool LaunchEvaluated;
        public string LaunchOutcome = "";
    }

    // v1.3.0: 4-week post-launch viral controversy/buzz sales multiplier
    public sealed class StoryBuzzRecord
    {
        public int GameId;
        public string GameName = "";
        public int WeeksLeft = 4;
        public float SalesMultiplier = 1f;
    }

    internal static class WorldState
    {
        internal static readonly List<PatentRecord> Patents = new List<PatentRecord>();
        internal static readonly List<FilmAdaptation> FilmAdaptations = new List<FilmAdaptation>();
        internal static readonly List<IpDealRecord> IpDeals = new List<IpDealRecord>();
        internal static readonly Dictionary<int, RivalProfile> Rivals = new Dictionary<int, RivalProfile>();
        internal static readonly List<CommunityPost> Feed = new List<CommunityPost>();
        internal static readonly List<IndustryEventDilemma> Events = new List<IndustryEventDilemma>();

        // v1.1.1 & v1.2.0 state collections
        internal static readonly List<ActiveBlitzRecord> ActiveBlitzes = new List<ActiveBlitzRecord>();
        internal static readonly Dictionary<int, int> EngineFamiliarity = new Dictionary<int, int>();
        internal static readonly List<AwardLobbyRecord> AwardLobbies = new List<AwardLobbyRecord>();
        internal static readonly List<AiReviewDossier> AiReviews = new List<AiReviewDossier>();
        internal static readonly Dictionary<int, GameStoryRecord> Stories = new Dictionary<int, GameStoryRecord>();
        internal static readonly List<StoryBuzzRecord> StoryBuzzes = new List<StoryBuzzRecord>();
        internal static readonly List<NextGenTechnology> NextGenCompleted = new List<NextGenTechnology>();
        internal static NextGenProject NextGenProject;

        internal static readonly Dictionary<int, CopycatRecord> Copycats = new Dictionary<int, CopycatRecord>();
        internal static readonly Dictionary<int, EarlyAccessRecord> EarlyAccess = new Dictionary<int, EarlyAccessRecord>();
        internal static int EarlyAccessRugpullUntil;
        internal static int NextId = 100;
        internal static int WeeksUntilNextEvent = 6;
        internal static int CurrentSlot = -1;
        internal static int SessionGeneration = 1;
        internal static int PlayerSentiment;
        internal static int InvestorSentiment;

        internal static void BumpSession()
        {
            System.Threading.Interlocked.Increment(ref SessionGeneration);
            AiReviewEngine.ClearPendingQueues();
            WorldContextBridge.ResetSnapshot();
            NpcOnlineMarket.Reset();
        }

        private const int MaxFeed = 45;
        private const int MaxEvents = 12;
        private const int MaxAwardHistory = 14;
        private const int MaxAiReviews = 15;

        private static readonly Dictionary<int, publisherScript> PublishersById = new Dictionary<int, publisherScript>();
        private static mainScript publisherWorld;
        private static publisherScript[] publisherArray;

        internal static publisherScript FindPublisher(mainScript main, int id)
        {
            if (!main || main.arrayPublisherScripts == null) return null;
            if (!ReferenceEquals(publisherWorld, main) || !ReferenceEquals(publisherArray, main.arrayPublisherScripts))
            {
                PublishersById.Clear();
                foreach (publisherScript publisher in main.arrayPublisherScripts)
                    if (publisher && !PublishersById.ContainsKey(publisher.myID))
                        PublishersById.Add(publisher.myID, publisher);
                publisherWorld = main;
                publisherArray = main.arrayPublisherScripts;
            }

            publisherScript found;
            return PublishersById.TryGetValue(id, out found) && found ? found : null;
        }

        internal static void Reset()
        {
            PublishersById.Clear();
            publisherWorld = null;
            publisherArray = null;
            OptimizationEngine.ResetGameIndex();
            BumpSession();
            Patents.Clear();
            IpDeals.Clear();
            FilmAdaptations.Clear();
            FilmAdaptationEngine.Revision++;
            Rivals.Clear();
            Feed.Clear();
            Events.Clear();
            ActiveBlitzes.Clear();
            CommercialSnipe.Reset();
            CopycatEngine.Reset();
            EarlyAccessEngine.Reset();
            AiTrainingLabEngine.Reset();
            StudioDifficulty.Reset();
            BusinessAutoPilot.Reset();
            AiExpansion.Reset();
            StudioReputationEngine.Reset();
            EngineFamiliarity.Clear();
            AwardLobbies.Clear();
            AiReviews.Clear();
            Stories.Clear();
            StoryBuzzes.Clear();
            NextGenCompleted.Clear();
            NextGenProject = null;
            OptimizationEngine.Reset();
            FinancialResearchDesk.Reset();
            PlayerSentiment = InvestorSentiment = 0;
            OpinionEngine.Reset();
            CommunityLifecycle.Reset();
            ForbesRankingEngine.Reset();
            AiEcosystemEngine.Reset();
            BusinessSignals.Reset();
            SplitLedger.Reset();
            CrossoverEngine.Reset();
            NextId = 100;
            WeeksUntilNextEvent = 6;
        }

        internal static int AllocId()
        {
            return ++NextId;
        }

        internal static void AddPost(CommunityPost post)
        {
            if (post == null) return;
            Feed.Insert(0, post);
            if (Feed.Count > MaxFeed)
                Feed.RemoveRange(MaxFeed, Feed.Count - MaxFeed);
        }

        internal static void AddEvent(IndustryEventDilemma ev)
        {
            if (ev == null) return;
            Events.Insert(0, ev);
            if (Events.Count > MaxEvents)
                Events.RemoveRange(MaxEvents, Events.Count - MaxEvents);
        }

        internal static void AddAwardLobby(AwardLobbyRecord rec)
        {
            if (rec == null) return;
            AwardLobbies.Insert(0, rec);
            if (AwardLobbies.Count > MaxAwardHistory)
                AwardLobbies.RemoveRange(MaxAwardHistory, AwardLobbies.Count - MaxAwardHistory);
        }

        internal static void AddAiReview(AiReviewDossier d)
        {
            if (d == null) return;
            // Replace previous offline/LLM review for the same game if already present
            for (int i = AiReviews.Count - 1; i >= 0; i--)
                if (AiReviews[i].GameId == d.GameId && d.GameId > 0)
                    AiReviews.RemoveAt(i);
            AiReviews.Insert(0, d);
            if (AiReviews.Count > MaxAiReviews)
                AiReviews.RemoveRange(MaxAiReviews, AiReviews.Count - MaxAiReviews);
        }

        internal static int CountPendingEvents()
        {
            int c = 0;
            for (int i = 0; i < Events.Count; i++)
                if (!Events[i].Resolved) c++;
            return c;
        }

        internal static int CountActiveBlitzes()
        {
            int c = 0;
            for (int i = 0; i < ActiveBlitzes.Count; i++)
                if (ActiveBlitzes[i].WeeksLeft > 0) c++;
            return c;
        }

        internal static ActiveBlitzRecord GetActiveBlitzForGame(int gameId)
        {
            for (int i = 0; i < ActiveBlitzes.Count; i++)
            {
                var b = ActiveBlitzes[i];
                if (b.GameId == gameId && b.WeeksLeft > 0) return b;
            }
            return null;
        }

        internal static AwardLobbyRecord GetPendingAwardLobby(int gameId)
        {
            for (int i = 0; i < AwardLobbies.Count; i++)
            {
                var a = AwardLobbies[i];
                if (!a.Resolved && a.GameId == gameId) return a;
            }
            return null;
        }

        private static string GetSavePath(int slot)
        {
            string dir = Path.Combine(Paths.ConfigPath, "SiliconEraWorld_Saves");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "slot_" + slot + ".tsv");
        }

        private static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\t", " ").Replace("\r", " ").Replace("\n", " | ");
        }

        private static string EscMultiline(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\t", " ").Replace("\r", "").Replace("\n", "\\n");
        }

        private static string UnescMultiline(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char nx = s[i + 1];
                    if (nx == 'n') { sb.Append('\n'); i++; continue; }
                    if (nx == '\\') { sb.Append('\\'); i++; continue; }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        private static void BoundHistory()
        {
            if (Feed.Count > MaxFeed) Feed.RemoveRange(MaxFeed, Feed.Count - MaxFeed);
            if (AiReviews.Count > MaxAiReviews) AiReviews.RemoveRange(MaxAiReviews, AiReviews.Count - MaxAiReviews);
            if (AwardLobbies.Count > MaxAwardHistory) AwardLobbies.RemoveRange(MaxAwardHistory, AwardLobbies.Count - MaxAwardHistory);
            if (Events.Count > MaxEvents) Events.RemoveRange(MaxEvents, Events.Count - MaxEvents);
        }

        internal static void SaveSlot(int slot)
        {
            try
            {
                BoundHistory();
                CurrentSlot = slot;
                var sb = new StringBuilder();
                sb.AppendLine("VER\t9\t" + NextId + "\t" + WeeksUntilNextEvent);
                OpinionEngine.WriteState(sb);
                CommunityLifecycle.Write(sb);
                CommercialSnipe.Write(sb);
                CopycatEngine.Write(sb);
                EarlyAccessEngine.Write(sb);
                AiTrainingLabEngine.Write(sb);
                StudioDifficulty.Append(sb);
                BusinessAutoPilot.Append(sb);
                AiExpansion.Append(sb);
                StudioReputationEngine.Write(sb);
                var featureRows = new List<string>();
                ForbesRankingEngine.Write(featureRows);
                AiEcosystemEngine.Write(featureRows);
                BusinessSignals.Write(featureRows);
                SplitLedger.Write(featureRows);
                foreach (string row in featureRows) sb.AppendLine(row);
                CrossoverEngine.Write(sb);
                FilmAdaptationEngine.Write(sb);

                for (int i = 0; i < Patents.Count; i++)
                {
                    var p = Patents[i];
                    sb.Append("PAT\t").Append(p.Id).Append('\t').Append(Esc(p.Name)).Append('\t')
                      .Append((int)p.Category).Append('\t').Append(p.YearFiled).Append('\t')
                      .Append(p.ExpiresYear).Append('\t').Append(p.OpenLicensing ? 1 : 0).Append('\t')
                      .Append(p.ActiveLicensees).Append('\t').Append(p.TotalRoyalties).Append('\t')
                      .Append(p.EnforceCooldownWeeks).AppendLine();
                }

                for (int i = 0; i < IpDeals.Count; i++)
                {
                    var d = IpDeals[i];
                    sb.Append("DEAL\t").Append(d.Id).Append('\t').Append(d.IpGameId).Append('\t')
                      .Append(Esc(d.IpName)).Append('\t').Append(d.PartnerId).Append('\t')
                      .Append(Esc(d.PartnerName)).Append('\t').Append((int)d.DealType).Append('\t')
                      .Append(d.WeeksLeft).Append('\t').Append(d.WeeklyRoyalty).Append('\t')
                      .Append(d.TotalEarned).Append('\t').Append(d.Completed ? 1 : 0).AppendLine();
                }

                foreach (var kv in Rivals)
                {
                    var r = kv.Value;
                    sb.Append("RIV\t").Append(r.PublisherId).Append('\t').Append(Esc(r.Name)).Append('\t')
                      .Append((int)r.Archetype).Append('\t').Append(r.Relation).Append('\t')
                      .Append(Esc(r.Agenda)).Append('\t').Append(r.LastActionWeek).AppendLine();
                }

                for (int i = 0; i < Feed.Count; i++)
                {
                    var f = Feed[i];
                    sb.Append("POST\t").Append(f.Year).Append('\t').Append(f.Week).Append('\t')
                      .Append((int)f.Kind).Append('\t').Append(Esc(f.Author)).Append('\t')
                      .Append(Esc(f.Title)).Append('\t').Append(Esc(f.Body)).Append('\t')
                      .Append(f.Sentiment).Append('\t').Append(f.Upvotes).Append('\t')
                      .Append(f.FromLlm ? 1 : 0);
                    OpinionEngine.WritePost(sb, f);
                    sb.AppendLine();
                    OpinionEngine.WriteThread(sb, f);
                }

                for (int i = 0; i < Events.Count; i++)
                {
                    var e = Events[i];
                    sb.Append("EVT\t").Append(e.Id).Append('\t').Append(e.EventTypeId).Append('\t')
                      .Append(Esc(e.Title)).Append('\t').Append(Esc(e.Description)).Append('\t')
                      .Append(Esc(e.ChoiceAText)).Append('\t').Append(Esc(e.ChoiceBText)).Append('\t')
                      .Append(Esc(e.ChoiceCText)).Append('\t').Append(e.TargetPublisherId).Append('\t')
                      .Append(Esc(e.TargetName)).Append('\t').Append(e.ScaleAmount).Append('\t')
                      .Append(e.WeeksRemaining).Append('\t').Append(e.Resolved ? 1 : 0).Append('\t')
                      .Append(Esc(e.ResolutionText)).AppendLine();
                    IndustryEventsEngine.SaveQuote(sb, e);
                }

                for (int i = 0; i < ActiveBlitzes.Count; i++)
                {
                    var b = ActiveBlitzes[i];
                    if (b.WeeksLeft <= 0) continue;
                    sb.Append("BLITZ\t").Append(b.Id).Append('\t').Append(b.GameId).Append('\t')
                      .Append(Esc(b.GameName)).Append('\t').Append(b.RivalId).Append('\t')
                      .Append(Esc(b.RivalName)).Append('\t').Append(b.RivalQualityBar).Append('\t')
                      .Append(b.PlayerScore).Append('\t').Append(b.WeeksLeft).Append('\t')
                      .Append(b.IsCounterCrushed ? 1 : 0).Append('\t')
                      .Append(b.SalesMultiplier.ToString("0.000", CultureInfo.InvariantCulture)).AppendLine();
                }

                foreach (var kv in EngineFamiliarity)
                {
                    sb.Append("ENG\t").Append(kv.Key).Append('\t').Append(kv.Value).AppendLine();
                }

                for (int i = 0; i < AwardLobbies.Count; i++)
                {
                    var a = AwardLobbies[i];
                    sb.Append("AWARD\t").Append(a.Id).Append('\t').Append(a.GameId).Append('\t')
                      .Append(Esc(a.GameName)).Append('\t').Append(a.CostPaid).Append('\t')
                      .Append(a.Year).Append('\t').Append(a.OriginalReview).Append('\t')
                      .Append(a.Resolved ? 1 : 0).Append('\t').Append(a.BacklashTriggered ? 1 : 0).Append('\t')
                      .Append(a.WonAward ? 1 : 0).Append('\t').Append(Esc(a.Summary)).AppendLine();
                }

                for (int i = 0; i < AiReviews.Count; i++)
                {
                    var r = AiReviews[i];
                    sb.Append("AIREV\t").Append(r.Id).Append('\t').Append(r.GameId).Append('\t')
                      .Append(Esc(r.GameName)).Append('\t').Append(r.Year).Append('\t')
                      .Append(r.Week).Append('\t').Append(r.Score).Append('\t')
                      .Append(r.FromLlm ? 1 : 0).Append('\t').Append(Esc(r.TrailblazerVerdict)).Append('\t')
                      .Append(EscMultiline(r.FullText)).AppendLine();
                }

                foreach (var kv in Stories)
                {
                    var st = kv.Value;
                    sb.Append("STORY\t").Append(st.GameId).Append('\t').Append(Esc(st.GameName)).Append('\t')
                      .Append(st.YearCreated).Append('\t').Append(st.ReleaseYear).Append('\t').Append(st.ReleaseScore).Append('\t')
                      .Append(st.Slot0).Append('\t').Append(st.Slot1).Append('\t').Append(st.Slot2).Append('\t')
                      .Append(st.Slot3).Append('\t').Append(st.Slot4).Append('\t')
                      .Append(Esc(st.TagSummary)).Append('\t').Append(EscMultiline(st.Synopsis)).Append('\t')
                      .Append(Esc(st.VerdictTitle)).Append('\t')
                      .Append(st.QualityBonus.ToString("R", CultureInfo.InvariantCulture)).Append('\t')
                      .Append(st.LaunchHypeBonus.ToString("0.0", CultureInfo.InvariantCulture)).Append('\t')
                      .Append(st.SalesBuzzMult.ToString("0.000", CultureInfo.InvariantCulture)).Append('\t')
                      .Append(st.ControversyLevel).Append('\t').Append(st.HarmonyLevel).Append('\t')
                      .Append(st.TechAheadCount).Append('\t').Append(st.IsPureGameplay ? 1 : 0).Append('\t')
                      .Append(st.IpPreLaunchEstimate).Append('\t').Append(st.LaunchEvaluated ? 1 : 0).Append('\t')
                      .Append(Esc(st.LaunchOutcome)).Append('\t').Append(st.CultClassicThreshold)
                        .Append('\t').Append(st.BacklashThreshold).AppendLine();
                }

                for (int i = 0; i < StoryBuzzes.Count; i++)
                {
                    var bz = StoryBuzzes[i];
                    if (bz.WeeksLeft <= 0) continue;
                    sb.Append("SBUZZ\t").Append(bz.GameId).Append('\t').Append(Esc(bz.GameName)).Append('\t')
                      .Append(bz.WeeksLeft).Append('\t')
                      .Append(bz.SalesMultiplier.ToString("0.000", CultureInfo.InvariantCulture)).AppendLine();
                }

                OptimizationEngine.WriteState(sb);
                NextGenResearch.WriteState(sb);
                FinancialResearchDesk.WriteState(sb);
                SiliconEra.UI.AtomicFile.WriteRows(GetSavePath(slot), sb);
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("WorldState SaveSlot error: " + ex.Message);
            }
        }

        internal static void LoadSlot(int slot)
        {
            Reset();
            CurrentSlot = slot;
            try
            {
                string path = GetSavePath(slot);
                if (!SiliconEra.UI.AtomicFile.TryRead(path, delegate(Stream file)
                {
                    Reset();
                    CurrentSlot = slot;
                    string[] lines = SiliconEra.UI.AtomicFile.ReadRows(file, 9, 4);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (string.IsNullOrEmpty(lines[i])) continue;
                        string[] c = lines[i].Split('\t');
                        if (c.Length < 2) continue;

                        if (OptimizationEngine.ReadStateRow(c)) continue;
                        if (NextGenResearch.ReadStateRow(c)) continue;
                        if (FinancialResearchDesk.ReadStateRow(c)) continue;
                        if (OpinionEngine.ReadState(c) || CommunityLifecycle.Read(c)) continue;
                        if (c[0] == "V2SNIPE") { CommercialSnipe.Read(c); continue; }
                        if (c[0] == "V2COPYCAT") { CopycatEngine.Read(c); continue; }
                        if (AiTrainingLabEngine.Read(c) || StudioReputationEngine.Read(c)) continue;
                        if (StudioDifficulty.Read(c) || BusinessAutoPilot.Read(c) || AiExpansion.Read(c) || IndustryEventsEngine.Read(c)) continue;
                        if (c[0] == "V2EA") { EarlyAccessEngine.Read(c); continue; }
                        if (c[0] == "V2FORBES") { ForbesRankingEngine.Read(c); continue; }
                        if (c[0] == "V2SIGNAL") { BusinessSignals.Read(c); continue; }
                        if (c[0] == "V2AI") { AiEcosystemEngine.Read(c); continue; }
                        if (c[0] == "V2SPLIT") { SplitLedger.Read(c); continue; }
                        if (c[0] == "V2THREAD")
                        {
                            if (Feed.Count != 0) OpinionEngine.ReadThread(Feed[Feed.Count - 1], c);
                            continue;
                        }
                        if (c[0] == "FILM") { FilmAdaptationEngine.Read(c); continue; }
                        if (c[0] == "XDL") { CrossoverEngine.Read(c); continue; }
                        if (c[0] == "VER" && c.Length >= 4)
                        {
                            int.TryParse(c[2], out NextId);
                            int.TryParse(c[3], out WeeksUntilNextEvent);
                        }
                        else if (c[0] == "PAT" && c.Length >= 10)
                        {
                            var p = new PatentRecord();
                            int.TryParse(c[1], out p.Id);
                            p.Name = c[2];
                            int cat; int.TryParse(c[3], out cat); p.Category = (PatentCategory)cat;
                            int.TryParse(c[4], out p.YearFiled);
                            int.TryParse(c[5], out p.ExpiresYear);
                            p.OpenLicensing = c[6] == "1";
                            int.TryParse(c[7], out p.ActiveLicensees);
                            long.TryParse(c[8], out p.TotalRoyalties);
                            int.TryParse(c[9], out p.EnforceCooldownWeeks);
                            Patents.Add(p);
                        }
                        else if (c[0] == "DEAL" && c.Length >= 11)
                        {
                            var d = new IpDealRecord();
                            int.TryParse(c[1], out d.Id);
                            int.TryParse(c[2], out d.IpGameId);
                            d.IpName = c[3];
                            int.TryParse(c[4], out d.PartnerId);
                            d.PartnerName = c[5];
                            int dt; int.TryParse(c[6], out dt); d.DealType = (IpDealType)dt;
                            int.TryParse(c[7], out d.WeeksLeft);
                            long.TryParse(c[8], out d.WeeklyRoyalty);
                            long.TryParse(c[9], out d.TotalEarned);
                            d.Completed = c[10] == "1";
                            IpDeals.Add(d);
                        }
                        else if (c[0] == "RIV" && c.Length >= 7)
                        {
                            var r = new RivalProfile();
                            int.TryParse(c[1], out r.PublisherId);
                            r.Name = c[2];
                            int arc; int.TryParse(c[3], out arc); r.Archetype = (RivalArchetype)arc;
                            int.TryParse(c[4], out r.Relation);
                            r.Agenda = c[5];
                            int.TryParse(c[6], out r.LastActionWeek);
                            Rivals[r.PublisherId] = r;
                        }
                        else if (c[0] == "POST" && c.Length >= 10)
                        {
                            var f = new CommunityPost();
                            int.TryParse(c[1], out f.Year);
                            int.TryParse(c[2], out f.Week);
                            int k; int.TryParse(c[3], out k); f.Kind = (PostKind)k;
                            f.Author = c[4];
                            f.Title = c[5];
                            f.Body = c[6];
                            int.TryParse(c[7], out f.Sentiment);
                            int.TryParse(c[8], out f.Upvotes);
                            f.FromLlm = c[9] == "1";
                            OpinionEngine.ReadPost(f, c);
                            Feed.Add(f);
                        }
                        else if (c[0] == "EVT" && c.Length >= 14)
                        {
                            var e = new IndustryEventDilemma();
                            int.TryParse(c[1], out e.Id);
                            int.TryParse(c[2], out e.EventTypeId);
                            e.Title = c[3];
                            e.Description = c[4];
                            e.ChoiceAText = c[5];
                            e.ChoiceBText = c[6];
                            e.ChoiceCText = c[7];
                            int.TryParse(c[8], out e.TargetPublisherId);
                            e.TargetName = c[9];
                            long.TryParse(c[10], out e.ScaleAmount);
                            int.TryParse(c[11], out e.WeeksRemaining);
                            e.Resolved = c[12] == "1";
                            e.ResolutionText = c[13];
                            Events.Add(e);
                        }
                        else if (c[0] == "BLITZ" && c.Length >= 11)
                        {
                            var b = new ActiveBlitzRecord();
                            int.TryParse(c[1], out b.Id);
                            int.TryParse(c[2], out b.GameId);
                            b.GameName = c[3];
                            int.TryParse(c[4], out b.RivalId);
                            b.RivalName = c[5];
                            int.TryParse(c[6], out b.RivalQualityBar);
                            int.TryParse(c[7], out b.PlayerScore);
                            int.TryParse(c[8], out b.WeeksLeft);
                            b.IsCounterCrushed = c[9] == "1";
                            float mult;
                            if (!float.TryParse(c[10], NumberStyles.Float, CultureInfo.InvariantCulture, out mult))
                                mult = 1f;
                            b.SalesMultiplier = mult;
                            if (b.WeeksLeft > 0) ActiveBlitzes.Add(b);
                        }
                        else if (c[0] == "ENG" && c.Length >= 3)
                        {
                            int engId, fam;
                            if (int.TryParse(c[1], out engId) && int.TryParse(c[2], out fam))
                                EngineFamiliarity[engId] = fam;
                        }
                        else if (c[0] == "AWARD" && c.Length >= 11)
                        {
                            var a = new AwardLobbyRecord();
                            int.TryParse(c[1], out a.Id);
                            int.TryParse(c[2], out a.GameId);
                            a.GameName = c[3];
                            long.TryParse(c[4], out a.CostPaid);
                            int.TryParse(c[5], out a.Year);
                            int.TryParse(c[6], out a.OriginalReview);
                            a.Resolved = c[7] == "1";
                            a.BacklashTriggered = c[8] == "1";
                            a.WonAward = c[9] == "1";
                            a.Summary = c[10];
                            AwardLobbies.Add(a);
                        }
                        else if (c[0] == "AIREV" && c.Length >= 10)
                        {
                            var r = new AiReviewDossier();
                            int.TryParse(c[1], out r.Id);
                            int.TryParse(c[2], out r.GameId);
                            r.GameName = c[3];
                            int.TryParse(c[4], out r.Year);
                            int.TryParse(c[5], out r.Week);
                            int.TryParse(c[6], out r.Score);
                            r.FromLlm = c[7] == "1";
                            r.TrailblazerVerdict = c[8];
                            r.FullText = UnescMultiline(c[9]);
                            AiReviews.Add(r);
                        }
                        else if (c[0] == "STORY" && c.Length >= 24)
                        {
                            var st = new GameStoryRecord();
                            int.TryParse(c[1], out st.GameId);
                            st.GameName = c[2];
                            int.TryParse(c[3], out st.YearCreated);
                            int.TryParse(c[4], out st.ReleaseYear);
                            int.TryParse(c[5], out st.ReleaseScore);
                            int.TryParse(c[6], out st.Slot0);
                            int.TryParse(c[7], out st.Slot1);
                            int.TryParse(c[8], out st.Slot2);
                            int.TryParse(c[9], out st.Slot3);
                            int.TryParse(c[10], out st.Slot4);
                            st.TagSummary = c[11];
                            st.Synopsis = UnescMultiline(c[12]);
                            st.VerdictTitle = c[13];
                            float.TryParse(c[14], NumberStyles.Float, CultureInfo.InvariantCulture, out st.QualityBonus);
                            float.TryParse(c[15], NumberStyles.Float, CultureInfo.InvariantCulture, out st.LaunchHypeBonus);
                            if (!float.TryParse(c[16], NumberStyles.Float, CultureInfo.InvariantCulture, out st.SalesBuzzMult) || st.SalesBuzzMult < 0.5f)
                                st.SalesBuzzMult = 1f;
                            int.TryParse(c[17], out st.ControversyLevel);
                            int.TryParse(c[18], out st.HarmonyLevel);
                            int.TryParse(c[19], out st.TechAheadCount);
                            st.IsPureGameplay = c[20] == "1";
                            int.TryParse(c[21], out st.IpPreLaunchEstimate);
                            st.LaunchEvaluated = c[22] == "1";
                            st.LaunchOutcome = c[23];
                            int cult, backlash;
                            if (c.Length >= 26 && int.TryParse(c[24], out cult) && int.TryParse(c[25], out backlash)
                                && backlash >= 0 && cult > 0 && cult >= backlash && cult <= 100)
                            {
                                st.CultClassicThreshold = cult;
                                st.BacklashThreshold = backlash;
                            }
                            if (st.GameId > 0) Stories[st.GameId] = st;
                        }
                        else if (c[0] == "SBUZZ" && c.Length >= 5)
                        {
                            var bz = new StoryBuzzRecord();
                            int.TryParse(c[1], out bz.GameId);
                            bz.GameName = c[2];
                            int.TryParse(c[3], out bz.WeeksLeft);
                            if (!float.TryParse(c[4], NumberStyles.Float, CultureInfo.InvariantCulture, out bz.SalesMultiplier) || bz.SalesMultiplier < 0.5f)
                                bz.SalesMultiplier = 1f;
                            if (bz.WeeksLeft > 0) StoryBuzzes.Add(bz);
                        }
                    }
                    BoundHistory();
                }, delegate(string message) { if (SiliconEraWorldPlugin.Log != null) SiliconEraWorldPlugin.Log.LogWarning(message); }))
                { Reset(); CurrentSlot = slot; }
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("WorldState LoadSlot error: " + ex.Message);
            }
        }
    }
}
