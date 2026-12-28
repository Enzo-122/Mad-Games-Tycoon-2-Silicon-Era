using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using HarmonyLib;
using MiyoStockMarket;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal static partial class OpinionEngine
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static double _nextBrief;
        private static int _lastAiWeek = -1, _lastFanWeek = -1, _stockWeek = -1;
        private static double _stockPrice, _stockChange;
        private static bool _hasStockChange;
        private static readonly HashSet<int> EvaluatedLaunches = new HashSet<int>();
        internal static int Revision { get; private set; }

        internal static void Touch()
        {
            Revision++;
        }

        internal static bool CanWrite(mainScript m)
        {
            return m != null && !m.multiplayer && !m.mpLobbyOpen &&
                (m.save_ == null || !m.save_.loadingSavegame);
        }

        internal static void Reset()
        {
            _nextBrief = 0;
            _lastAiWeek = _lastFanWeek = _stockWeek = -1;
            _stockPrice = _stockChange = 0;
            _hasStockChange = false;
            ResetInvestorQuotes();
            EvaluatedLaunches.Clear();
            Touch();
        }

        internal static int ClampSentiment(int value)
        {
            return Math.Max(-100, Math.Min(100, value));
        }

        private static int CalendarWeek(mainScript m)
        {
            return AbsoluteWeek(m.year, m.month, m.week);
        }

        private static int AbsoluteWeek(int year, int month, int week)
        {
            // Week 5 is the rollover stamp produced by WochenUpdates. The game
            // immediately moves to week 1 of the next month at the same boundary.
            return year * 48 + (month - 1) * 4 + Math.Max(0, Math.Min(4, week - 1));
        }

        internal static int GetLaunchHypeAdjustment()
        {
            int player = WorldState.PlayerSentiment;
            if (player >= 35) return 6 + (player - 35) * 6 / 65;
            if (player <= -35) return -(6 + (-player - 35) * 4 / 65);
            return 0;
        }

        internal static int GetWeeklyFanGain(mainScript m)
        {
            if (!CanWrite(m) || WorldState.PlayerSentiment < 35 || m.genres_ == null) return 0;
            return Math.Min(600, 12 + m.genres_.GetAmountFans() / 4000);
        }

        internal static void TickWeekly(mainScript m)
        {
            if (!CanWrite(m)) return;
            int week = CalendarWeek(m);
            if (week <= _lastFanWeek) return;
            _lastFanWeek = week;
            int fans = GetWeeklyFanGain(m);
            if (fans > 0) PatentAndIpEngine.SafeAddFans(m, fans, -1);
        }

        internal static void Install(Harmony h)
        {
            var hook = new HarmonyMethod(typeof(OpinionEngine), "AfterStockUpdate");
            hook.priority = Priority.Last;
            hook.after = new[] { "mgt2.realstock", "mgt2.siliconerabalance.stockrepair" };
            var target = AccessTools.Method(typeof(StockMarketManager), "UpdateStocks");
            if (target != null) h.Patch(target, postfix: hook);
            StudioReputationEngine.InstallStoreObserver(h);
        }

        private static void AfterStockUpdate(StockMarketManager __instance, mainScript ___mS_, bool ___loadSessionPending)
        {
            try
            {
                if (!CanWrite(___mS_) || ___loadSessionPending || __instance != StockMarketManager.Instance ||
                    !__instance.IsInitialized || __instance.Companies == null) return;
                int marketWeek = __instance.GetCurrentGameWeek();
                int week = CalendarWeek(___mS_);
                if (week <= _stockWeek) return;
                foreach (var company in __instance.Companies)
                {
                    if (company == null || !company.IsPlayer) continue;
                    if (company.IsListed && company.StockShares > 0 && company.LastProcessedGameWeek == marketWeek)
                    {
                        if (MarketCalendar.IsClosed(___mS_))
                        {
                            // Closed sessions contribute a baseline for the opening bell only.
                            ResetInvestorQuotes();
                            _stockWeek = week;
                            _stockPrice = ValidQuote(company.CurrentPrice) ? company.CurrentPrice : 0;
                            _stockChange = 0;
                            _hasStockChange = false;
                        }
                        else
                            ObservePlayerPrice(___mS_, week, company.CurrentPrice);
                    }
                    else if (!company.IsListed || company.StockShares <= 0)
                    {
                        ResetInvestorQuotes();
                        _stockPrice = 0;
                        _stockChange = 0;
                        _hasStockChange = false;
                    }
                    break;
                }
            }
            catch (Exception ex) { if (SiliconEraWorldPlugin.Log != null) SiliconEraWorldPlugin.Log.LogWarning("Opinion quote: " + ex.Message); }
        }

        internal static void ObservePlayerPrice(mainScript m, int week, double price)
        {
            if (!CanWrite(m) || week <= _stockWeek || !ValidQuote(price)) return;
            double previous = _stockPrice;
            int previousWeek = _stockWeek;
            _stockWeek = week;
            _stockPrice = price;
            _stockChange = ValidQuote(previous) && previousWeek == week - 1 ? price / previous - 1 : double.NaN;
            _hasStockChange = !double.IsNaN(_stockChange) && !double.IsInfinity(_stockChange);
            if (!_hasStockChange)
            {
                _stockChange = 0;
                ResetInvestorQuotes();
                AppendForumQuote(price);
                return;
            }
            OnForumQuote(m, week, previous, price);
        }

        internal static void OnReleased(gameScript g)
        {
            var m = g == null ? null : g.mS_;
            StudioReputationEngine.OnReleased(g);
            if (!CanWrite(m) || !OptimizationEngine.IsPlayerProject(m, g) || !g.isOnMarket ||
                !EvaluatedLaunches.Add(g.myID)) return;
            int hype = GetLaunchHypeAdjustment();
            if (hype != 0) g.AddHype(hype);

            string name = g.GetNameSimple();
            string score = g.reviewTotal.ToString(Inv);
            GameStoryRecord story;
            bool hasStory = WorldState.Stories.TryGetValue(g.myID, out story) && SiliconEraWorldPlugin.CfgEnableGameStory.Value;
            bool cultHit = hasStory && story.ControversyLevel >= 2 &&
                g.reviewTotal >= (story.CultClassicThreshold > 0 ? story.CultClassicThreshold : GameStoryEngine.DefaultCultClassicThreshold);
            bool backlash = hasStory && !story.IsPureGameplay && (story.ControversyLevel >= 2 || story.BacklashThreshold > 0) &&
                g.reviewTotal < (story.BacklashThreshold > 0 ? story.BacklashThreshold : GameStoryEngine.DefaultBacklashThreshold);
            if (cultHit || g.reviewTotal >= 90) Pulse(m, cultHit ? "launch.cult" : "launch.hit", name, score, 18, 12);
            else if (backlash) Pulse(m, "launch.backlash", name, score, -21, -11);

            OptimizationReport report;
            if (!OptimizationEngine.State.Releases.TryGetValue(g.myID, out report)) return;
            if (report.Risk) Pulse(m, "launch.disk", name, score, -14, -8);
            if (report.StaggerBonus > 0f)
                Pulse(m, "launch.port", name, report.StaggerWeeks.ToString(Inv), 12, 9);
        }

        internal static bool GenerateBriefing(mainScript m, out string msg)
        {
            if (!CanWrite(m))
            {
                msg = Copy("当前无法生成舆论速报。", "A public opinion briefing is unavailable in this session.");
                return false;
            }
            if (Time.realtimeSinceStartup < _nextBrief)
            {
                msg = Copy("距上次速报太近，请稍后再试。", "Wait a moment before requesting another briefing.");
                return false;
            }

            _nextBrief = Time.realtimeSinceStartup + 3f;
            CommunityPost latest = WorldState.Feed.Find(p => !string.IsNullOrEmpty(p.OpinionAction) && !p.OpinionBrief &&
                p.OpinionAction != StudioReputationEngine.DiscussionAction);
            AddPair(m, latest == null ? "brief" : latest.OpinionAction,
                latest == null ? m.GetCompanyName() : latest.OpinionSubject,
                latest == null ? "" : latest.OpinionDetail, 0, 0, true, null, true);
            msg = Copy("已更新社区与股吧速报。", "The community and investor briefings are ready.");
            return true;
        }

        internal static void FilmRelease(mainScript main, FilmAdaptation film, int outcome)
        {
            string scores = film.MediaScore + " / " + film.AudienceScore;
            if (outcome >= 78)
                Pulse(main, "ip.adapt.hit", film.IpName, scores, 9, 12);
            else if (outcome >= 61)
                Pulse(main, "ip.adapt.release", film.IpName, scores, 2, 2);
            else
                Pulse(main, "ip.adapt.miss", film.IpName, scores, -8, -9);
        }

        internal static void Pulse(mainScript m, string action, string subject, string detail, int playerDelta, int investorDelta)
        {
            ApplyPulse(m, action, subject, detail, playerDelta, investorDelta,
                action != null && FinancialVoices.ContainsKey(action) ? action : null);
        }

        private static void ApplyPulse(mainScript m, string action, string subject, string detail,
            int playerDelta, int investorDelta, string voice)
        {
            if (!CanWrite(m) || !Articles.ContainsKey(action ?? "")) return;
            playerDelta = ClampSentiment(playerDelta);
            investorDelta = ClampSentiment(investorDelta);
            WorldState.PlayerSentiment = ClampSentiment(WorldState.PlayerSentiment + playerDelta);
            WorldState.InvestorSentiment = ClampSentiment(WorldState.InvestorSentiment + investorDelta);
            StudioReputationEngine.Observe(m, action, subject, playerDelta);
            AddPair(m, action, subject, detail, playerDelta, investorDelta, false, voice);
        }

        private static void AddPair(mainScript m, string action, string subject, string detail,
            int playerDelta, int investorDelta, bool briefing, string voice = null, bool forceLlm = false)
        {
            var community = NewPost(m, PostKind.CommunityThread, action, subject, detail, playerDelta, briefing, null);
            var forum = NewPost(m, PostKind.InvestorForum, action, subject, detail, investorDelta, briefing, voice);
            WorldState.AddPost(forum);
            WorldState.AddPost(community);
            Touch();

            QueueOpinion(m, community, forum, CalendarWeek(m), forceLlm);
        }

        private static void QueueOpinion(mainScript m, CommunityPost community, CommunityPost forum, int week, bool forceLlm = false)
        {
            int cooldown = SiliconEraWorldPlugin.CfgLlmOpinionCooldownWeeks != null
                ? Math.Max(0, SiliconEraWorldPlugin.CfgLlmOpinionCooldownWeeks.Value)
                : 0;
            bool eligible = forceLlm || cooldown <= 0 || _lastAiWeek < 0 || week - _lastAiWeek >= cooldown;
            if (eligible && AiReviewEngine.QueueOpinion(m, community, forum))
                _lastAiWeek = week;
        }

        private static CommunityPost NewPost(mainScript m, PostKind kind, string action, string subject, string detail,
            int delta, bool briefing, string voice)
        {
            int week = CalendarWeek(m);
            var post = new CommunityPost
            {
                Year = week / 48, Week = week % 48 + 1, Kind = kind,
                Sentiment = Math.Sign(delta), Upvotes = 31 + Math.Abs(delta) * 19,
                OpinionAction = action, OpinionSubject = subject ?? "", OpinionDetail = detail ?? "",
                OpinionBrief = briefing, OpinionStockKnown = _hasStockChange, OpinionStockChange = _stockChange,
                OpinionPlayerSentiment = WorldState.PlayerSentiment, OpinionInvestorSentiment = WorldState.InvestorSentiment
            };
            if (kind == PostKind.InvestorForum)
            {
                post.OpinionVoice = voice;
                post.OpinionCompany = m.GetCompanyName();
                post.OpinionUpWeeks = Math.Max(0, _stockStreakWeeks);
                post.OpinionDownWeeks = Math.Max(0, -_stockStreakWeeks);
                post.OpinionDrawdown = ForumQuotes.Count < 2 && _hasStockChange ? Math.Max(0d, -_stockChange) : ForumDrawdown();
                post.OpinionHas4W = FourWeekChange(out post.OpinionPct4W);
            }
            post.Author = PostAuthor(post);
            post.Title = PostTitle(post);
            post.Body = PostBody(post);
            PopulateReplies(post);
            return post;
        }

        internal static string PostAuthor(CommunityPost p)
        {
            if (string.IsNullOrEmpty(p.OpinionAction)) return LegacyPostText.Translate(p.Author);
            InvestorVoice voice;
            if (TryGetInvestorVoice(p, out voice)) return InvestorAuthor(voice);
            if (p.Kind == PostKind.InvestorForum) return Copy("散户股吧", "Retail Investor Forum");
            return Copy("玩家社区讨论", "Player Community");
        }

        internal static string PostTitle(CommunityPost p)
        {
            if (string.IsNullOrEmpty(p.OpinionAction)) return LegacyPostText.Translate(p.Title);
            Article a;
            if (!Articles.TryGetValue(p.OpinionAction, out a)) return p.Title;
            if (p.FromLlm && GeneratedLanguageMatches(p)) return p.Title;
            if (p.OpinionAction == StudioReputationEngine.DiscussionAction)
                return StudioReputationEngine.ThreadTitle(ResolveName(p.OpinionSubject), IsChineseActive());
            InvestorVoice voice;
            if (TryGetInvestorVoice(p, out voice) && voice.Title != null)
                return Copy(voice.Title, voice.EnglishTitle, p.OpinionCompany);
            string title = Render(a, p.Kind == PostKind.InvestorForum ? 2 : 0, ResolveName(p.OpinionSubject), ResolveName(p.OpinionDetail));
            return p.OpinionBrief ? Copy("局势速报 · {0}", "Situation briefing · {0}", title) : title;
        }

        internal static string PostBody(CommunityPost p)
        {
            if (string.IsNullOrEmpty(p.OpinionAction)) return LegacyPostText.Translate(p.Body);
            Article a;
            if (!Articles.TryGetValue(p.OpinionAction, out a)) return p.Body;
            if (p.FromLlm && GeneratedLanguageMatches(p)) return p.Body;
            InvestorVoice voice;
            if (p.OpinionAction == StudioReputationEngine.DiscussionAction)
                return StudioReputationEngine.ThreadBody(p.OpinionDetail, IsChineseActive(), true);
            if (TryGetInvestorVoice(p, out voice)) return InvestorBody(p, voice);
            bool forum = p.Kind == PostKind.InvestorForum;
            string body;
            if (forum && FinancialVoices.TryGetValue(p.OpinionAction, out voice))
                body = Copy(voice.Body, voice.EnglishBody, p.OpinionCompany, ResolveName(p.OpinionSubject), ResolveName(p.OpinionDetail));
            else body = Render(a, forum ? 3 : 1, ResolveName(p.OpinionSubject), ResolveName(p.OpinionDetail));
            if (forum || p.OpinionAction.StartsWith("stock.", StringComparison.Ordinal))
                body += p.OpinionStockKnown ? " " + Copy("最近一周股价变动 {0}。", "Latest weekly share-price move: {0}.", PriceChange(p.OpinionStockChange))
                    : " " + Copy("暂时没有可比较的连续两周行情。", "Two consecutive weekly quotes are not available yet.");
            if (p.OpinionBrief)
                body += " " + Copy("当前玩家口碑 {0}，股民信心 {1}。", "Current player sentiment: {0}. Investor confidence: {1}.",
                    Signed(p.OpinionPlayerSentiment), Signed(p.OpinionInvestorSentiment));
            return body;
        }

        internal static bool GeneratedLanguageMatches(CommunityPost p)
        {
            return string.Equals(p.OpinionLanguage, AiReviewEngine.DetectActiveLang(), StringComparison.OrdinalIgnoreCase);
        }

        private static string Signed(int value) { return value.ToString("+0;-0;0", CultureInfo.CurrentCulture); }

        private static string PriceChange(double value)
        {
            return (value * 100d).ToString("+0.0;-0.0;0.0", CultureInfo.CurrentCulture) + "%";
        }

        internal static string WorldMood(mainScript m)
        {
            if (m == null) return "";
            return Copy("玩家社区口碑 {0}，散户投资者情绪 {1}。", "Player community sentiment {0}; retail investor sentiment {1}.",
                Signed(WorldState.PlayerSentiment), Signed(WorldState.InvestorSentiment)) + " " +
                (_hasStockChange ? Copy("最近一周股价变动 {0}。", "Latest weekly share-price move: {0}.", PriceChange(_stockChange)) :
                    Copy("暂时没有可比较的连续两周行情。", "Two consecutive weekly quotes are not available yet."));
        }

        internal static string ReviewMood()
        {
            var main = SiliconEraWorldPlugin.GetMainCached();
            if (StudioReputationEngine.Enabled && CanWrite(main) && StudioReputationEngine.Overall <= 45)
                return Copy("公司风评拖累了首发信任，媒体更愿意翻出旧账，讨论热度也因此回升。",
                    "The studio's reputation has weakened launch trust. Old disputes are drawing fresh attention from the press.");
            if (WorldState.PlayerSentiment <= -35 || WorldState.InvestorSentiment <= -35)
                return Copy("玩家对工作室的承诺越来越挑剔，媒体也要求它拿出打磨到位的实绩。",
                    "Players are holding the studio to a higher standard, and the press wants to see its promises reflected in a polished release.");
            if (WorldState.PlayerSentiment >= 35)
                return Copy("工作室最近积累了好口碑，玩家愿意给这次发售多一点耐心。",
                    "The studio has earned some goodwill lately, and players are giving this release a little more time to prove itself.");
            return "";
        }

        internal static string FeaturedGame(mainScript m)
        {
            gameScript best = null;
            if (m.games_ != null && m.games_.arrayGamesScripts != null)
                foreach (var g in m.games_.arrayGamesScripts)
                {
                    if (g == null || !OptimizationEngine.IsPlayerProject(m, g) || !g.isOnMarket) continue;
                    if (best == null || g.hype > best.hype) best = g;
                }
            return best != null ? best.GetNameSimple() : "#featured";
        }

        internal static string RivalName(int id, string name)
        {
            return id >= 0 && !string.IsNullOrWhiteSpace(name) ? "#" + id.ToString(Inv) + "#" + name : name;
        }

        private static string ResolveName(string value)
        {
            if (value == "#featured") return Copy("最近走红的作品", "the breakout title");
            if (string.IsNullOrEmpty(value)) return Copy("相关厂商", "the studio involved");
            int end = value[0] == '#' ? value.IndexOf('#', 1) : -1;
            int id;
            if (end < 0 || !int.TryParse(value.Substring(1, end - 1), out id)) return value;
            var m = SiliconEraWorldPlugin.GetMainCached();
            if (m != null && m.arrayPublisherScripts != null)
                foreach (var publisher in m.arrayPublisherScripts)
                    if (publisher != null && publisher.myID == id) return publisher.GetName();
            return end + 1 < value.Length ? value.Substring(end + 1) : Copy("相关厂商", "the studio involved");
        }

        internal static void Strategic(mainScript m, string action, string company, string subject, int playerDelta, int investorDelta)
        {
            if (!CanWrite(m)) return;
            if (m.arrayPublisherScripts != null)
                foreach (var publisher in m.arrayPublisherScripts)
                    if (publisher != null && publisher.GetName() == company)
                    {
                        company = RivalName(publisher.myID, company);
                        break;
                    }
            Pulse(m, "invest." + action, company, subject, playerDelta, investorDelta);
        }

        internal static void WriteState(StringBuilder sb)
        {
            sb.Append("OPINION\t").Append(WorldState.PlayerSentiment).Append('\t').Append(WorldState.InvestorSentiment)
              .Append('\t').Append(_lastAiWeek).Append('\t').Append(_lastFanWeek).Append('\t').Append(_stockWeek)
              .Append('\t').Append(_stockPrice.ToString("R", Inv)).Append('\t').Append(_stockChange.ToString("R", Inv))
              .Append('\t').Append(_hasStockChange ? 1 : 0).AppendLine();
            WriteInvestorQuotes(sb);
            foreach (int id in EvaluatedLaunches) sb.Append("OPLAUNCH\t").Append(id).AppendLine();
        }

        internal static bool ReadState(string[] c)
        {
            if (c[0] == "OPQUOTE")
            {
                ReadInvestorQuotes(c);
                return true;
            }
            if (c.Length >= 2 && c[0] == "OPLAUNCH")
            {
                int id;
                if (int.TryParse(c[1], out id)) EvaluatedLaunches.Add(id);
                return true;
            }
            if (c[0] != "OPINION") return false;
            if (c.Length < 9) return true;
            int player, investor;
            int.TryParse(c[1], out player);
            int.TryParse(c[2], out investor);
            WorldState.PlayerSentiment = ClampSentiment(player);
            WorldState.InvestorSentiment = ClampSentiment(investor);
            if (!int.TryParse(c[3], out _lastAiWeek)) _lastAiWeek = -1;
            if (!int.TryParse(c[4], out _lastFanWeek)) _lastFanWeek = -1;
            if (!int.TryParse(c[5], out _stockWeek)) _stockWeek = -1;
            double.TryParse(c[6], NumberStyles.Float, Inv, out _stockPrice);
            double.TryParse(c[7], NumberStyles.Float, Inv, out _stockChange);
            _hasStockChange = c[8] == "1" && !double.IsNaN(_stockChange) && !double.IsInfinity(_stockChange);
            return true;
        }

        internal static void WritePost(StringBuilder sb, CommunityPost p)
        {
            if (string.IsNullOrEmpty(p.OpinionAction)) return;
            sb.Append('\t').Append(p.OpinionAction).Append('\t').Append(Pack(p.OpinionSubject)).Append('\t').Append(Pack(p.OpinionDetail))
              .Append('\t').Append(p.OpinionBrief ? 1 : 0).Append('\t').Append(p.OpinionStockKnown ? 1 : 0)
              .Append('\t').Append(p.OpinionStockChange.ToString("R", Inv)).Append('\t').Append(p.OpinionPlayerSentiment)
              .Append('\t').Append(p.OpinionInvestorSentiment).Append('\t').Append(Pack(p.OpinionLanguage));
            if (!string.IsNullOrEmpty(p.OpinionCompany) && !p.OpinionBrief)
                sb.Append('\t').Append(p.OpinionVoice).Append('\t').Append(p.OpinionDownWeeks).Append('\t').Append(p.OpinionUpWeeks)
                  .Append('\t').Append(p.OpinionDrawdown.ToString("R", Inv)).Append('\t').Append(Pack(p.OpinionCompany))
                  .Append('\t').Append(p.OpinionHas4W ? 1 : 0).Append('\t').Append(p.OpinionPct4W.ToString("R", Inv));
        }

        internal static void ReadPost(CommunityPost p, string[] c)
        {
            if (c.Length < 19 || !Articles.ContainsKey(c[10])) return;
            p.OpinionAction = c[10];
            p.OpinionSubject = Unpack(c[11]);
            p.OpinionDetail = Unpack(c[12]);
            p.OpinionBrief = c[13] == "1";
            p.OpinionStockKnown = c[14] == "1" && double.TryParse(c[15], NumberStyles.Float, Inv, out p.OpinionStockChange)
                && !double.IsNaN(p.OpinionStockChange) && !double.IsInfinity(p.OpinionStockChange);
            int.TryParse(c[16], out p.OpinionPlayerSentiment);
            int.TryParse(c[17], out p.OpinionInvestorSentiment);
            p.OpinionLanguage = Unpack(c[18]);
            if (c.Length < 26 || p.Kind != PostKind.InvestorForum || p.OpinionBrief) return;
            bool stockVoice = StockVoices.ContainsKey(c[19]) && p.OpinionStockKnown &&
                p.OpinionAction.StartsWith("stock.", StringComparison.Ordinal);
            bool financialVoice = FinancialVoices.ContainsKey(c[19]) && c[19] == p.OpinionAction;
            if (c[19].Length != 0 && !stockVoice && !financialVoice) return;
            string company = Unpack(c[23]);
            int down, up;
            double drawdown, pct4W = 0;
            if (string.IsNullOrEmpty(company) || !int.TryParse(c[20], out down) || !int.TryParse(c[21], out up) ||
                down < 0 || down > 48000 || up < 0 || up > 48000 || (down > 0 && up > 0) ||
                !double.TryParse(c[22], NumberStyles.Float, Inv, out drawdown) ||
                !(drawdown >= 0 && drawdown <= 1)) return;
            p.OpinionVoice = c[19];
            p.OpinionCompany = company;
            p.OpinionDownWeeks = down;
            p.OpinionUpWeeks = up;
            p.OpinionDrawdown = drawdown;
            p.OpinionHas4W = c[24] == "1" && double.TryParse(c[25], NumberStyles.Float, Inv, out pct4W) &&
                pct4W >= -1 && !double.IsInfinity(pct4W);
            if (p.OpinionHas4W) p.OpinionPct4W = pct4W;
        }

        private static string Pack(string text)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text ?? ""));
        }

        private static string Unpack(string text)
        {
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(text)); }
            catch (FormatException) { return ""; }
        }
    }
}
