using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal static class CommunityLifecycle
    {
        private sealed class Classic
        {
            internal int Delisted, Signatures, Deadline, Outcome;
        }

        private sealed class Buzz
        {
            internal int Game, Until, Percent;
        }

        private static readonly Dictionary<int, Classic> Classics = new Dictionary<int, Classic>();
        private static readonly HashSet<int> PendingLaunches = new HashSet<int>();
        private static readonly HashSet<int> Eggs = new HashSet<int>();
        private static readonly List<Buzz> Campaigns = new List<Buzz>();
        private static int _lastTick;

        internal static void Reset()
        {
            Classics.Clear();
            Eggs.Clear();
            PendingLaunches.Clear();
            Campaigns.Clear();
            _lastTick = -1;
            IpRevivalEngine.Reset();
        }

        internal static bool OwnEntry(mainScript m, gameScript g)
        {
            return g != null && g.mS_ == m && g.ownerID == m.myID && g.myID >= 0 && AiReviewEngine.IsSeriesEntry(g)
                && !g.auftragsspiel && !g.pubAngebot && !g.schublade;
        }

        internal static int Week(mainScript m) { return CrossoverEngine.Week(m); }

        internal static void TickWeekly(mainScript m)
        {
            if (!OpinionEngine.CanWrite(m) || m.games_ == null || m.games_.arrayGamesScripts == null) return;
            int now = Week(m);
            if (_lastTick == now) return;
            _lastTick = now;
            Campaigns.RemoveAll(delegate(Buzz b) { return b.Until <= now; });
            bool petitionPosted = false;
            foreach (gameScript game in m.games_.arrayGamesScripts)
            {
                if (!OwnEntry(m, game)) continue;
                if (game.inDevelopment)
                {
                    IpRevivalEngine.OnProject(m, game);
                    continue;
                }

                if (PendingLaunches.Contains(game.myID) && game.releaseDate <= 0) OnReleased(game);
                if (game.weeksOnMarket <= 1) StudioReputationEngine.OnReleased(game);

                if (game.isOnMarket && game.releaseDate <= 0 && game.weeksOnMarket >= 2 &&
                    game.weeksOnMarket <= 6 && game.reviewTotal >= 75 && !Eggs.Contains(game.myID))
                {
                    int odds = 12 + (game.typ_nachfolger || game.typ_remaster ? 10 : 0) +
                        (WorldState.Stories.ContainsKey(game.myID) ? 12 : 0) +
                        (CrossoverEngine.SaleFactor(game) > 1f ? 10 : 0);
                    if (Roll(game.myID, now, 100) < odds) Discover(m, game, now);
                }

                Classic entry;
                Classics.TryGetValue(game.myID, out entry);
                if (entry != null && entry.Outcome == 0 && entry.Deadline > 0 && now > entry.Deadline)
                {
                    entry.Outcome = -1;
                    OpinionEngine.Pulse(m, "classic.missed", game.GetNameSimple(), "", -7, 0);
                }

                if (!game.IsRemovedFromMarket() || game.date_year < 1976 || game.reviewTotal <= 0 ||
                    (game.reviewTotal < 78 && game.sellsTotal < 500000)) continue;
                if (entry == null)
                {
                    // Native weeksOnMarket stops advancing when a title is removed.
                    // Month granularity makes this conservative for a first scan of an old save.
                    int first = game.date_year * 48 + (game.date_month - 1) * 4;
                    int end = first + Mathf.Max(0, game.weeksOnMarket) + 3;
                    entry = new Classic { Delisted = game.date_year < 1976 || game.date_month < 1 ||
                        game.date_month > 12 || game.weeksOnMarket <= 0 ? now : Math.Min(now, end) };
                    Classics.Add(game.myID, entry);
                }

                if (petitionPosted || entry.Outcome != 0 || now - entry.Delisted < 144 ||
                    now % 8 != 0 || HasPetitionPost(game.myID)) continue;
                if (entry.Signatures == 0)
                    entry.Signatures = Mathf.Clamp((int)Math.Min(74999L, game.sellsTotal / 30L) +
                        1000 + 240 * Math.Max(0, game.reviewTotal - 72), 1000, 99000);
                OpinionEngine.ActionThread(m, "classic.ask", game.GetNameSimple(),
                    entry.Signatures.ToString("N0", CultureInfo.CurrentCulture), game.myID, 1, entry.Signatures);
                petitionPosted = true;
            }
        }

        private static bool HasPetitionPost(int id)
        {
            foreach (CommunityPost p in WorldState.Feed)
                if (p.ActionGameId == id && p.OpinionAction == "classic.ask") return true;
            return false;
        }

        private static int Roll(int game, int week, int limit)
        {
            unchecked
            {
                uint x = (uint)(game * 73856093 ^ week * 19349663);
                x = (x ^ (x >> 16)) * 0x45d9f3bu;
                return (int)((x ^ (x >> 16)) % (uint)limit);
            }
        }

        private static void Discover(mainScript m, gameScript game, int now)
        {
            Eggs.Add(game.myID);
            int hype = 8 + Roll(game.myID, now, 11);
            int bonus = 8 + Roll(game.myID, now, 8);
            game.AddHype(hype);
            Boost(game, now, 4, bonus);
            OpinionEngine.ActionThread(m, "egg.find", game.GetNameSimple(), "", game.myID, 1, 580 + hype * 61);
        }

        internal static string ActionLabel(mainScript m, CommunityPost post, out bool enabled)
        {
            enabled = false;
            if (post.ActionGameId < 0) return null;
            if (post.OpinionAction == "egg.find")
            {
                enabled = OpinionEngine.CanWrite(m) && !post.ActionTaken;
                return post.ActionTaken ? "官方已发布彩蛋解析" : "官方发布彩蛋解析";
            }
            if (post.OpinionAction != "classic.ask") return null;
            Classic entry;
            if (!Classics.TryGetValue(post.ActionGameId, out entry)) return null;
            if (entry.Outcome > 0) return "请愿已兑现";
            if (entry.Outcome < 0) return "请愿承诺已过期";
            if (entry.Deadline > 0)
                return string.Format(CultureInfo.CurrentCulture, OpinionEngine.CommunityText("请愿已承诺 · 剩余 {0} 周"),
                    Math.Max(0, entry.Deadline - (m == null ? 0 : Week(m))));
            enabled = OpinionEngine.CanWrite(m);
            return "回应请愿（承诺 144 周内发售）";
        }

        internal static bool Respond(mainScript m, CommunityPost post)
        {
            bool allowed;
            ActionLabel(m, post, out allowed);
            if (!allowed || !WorldState.Feed.Contains(post)) return false;
            gameScript game = OptimizationEngine.FindGame(m, post.ActionGameId);
            if (!OwnEntry(m, game)) return false;
            if (post.OpinionAction == "classic.ask")
                Classics[game.myID].Deadline = Week(m) + 144;
            else
            {
                PatentAndIpEngine.SafeAddFans(m, Math.Max(75, game.reviewTotal * 6), game.maingenre);
                WorldState.PlayerSentiment = OpinionEngine.ClampSentiment(WorldState.PlayerSentiment + 5);
            }
            post.ActionTaken = true;
            StudioReputationEngine.Observe(m, "classic.respond", game.GetNameSimple(), 1);
            OpinionEngine.AddOfficialReply(post);
            OpinionEngine.Touch();
            return true;
        }

        internal static void OnReleased(gameScript game)
        {
            mainScript m = game == null ? null : game.mS_;
            if (!OpinionEngine.CanWrite(m) || !OwnEntry(m, game) || !game.isOnMarket ||
                game.inDevelopment || game.typ_spinoff) return;
            if (game.releaseDate > 0 || game.reviewTotal <= 0)
            {
                PendingLaunches.Add(game.myID);
                return;
            }
            PendingLaunches.Remove(game.myID);
            if (!game.typ_nachfolger && !game.typ_remaster && game.mainIP < 0 && game.script_mainIP == null) return;
            IpRevivalEngine.OnReleased(m, game);
            int now = Week(m);
            var games = AiReviewEngine.SeriesGames(m, game);
            var visited = new HashSet<int>();
            int root = AiReviewEngine.SeriesRoot(game, games, visited);
            if (root < 0) return;
            Classic selected = null;
            gameScript requested = null;
            var directlyRelated = AiReviewEngine.DirectPredecessor(game, games);
            foreach (KeyValuePair<int, Classic> pair in Classics)
            {
                Classic entry = pair.Value;
                if (entry.Outcome != 0 || entry.Deadline < now || entry.Deadline <= 0) continue;
                gameScript older;
                if (!games.TryGetValue(pair.Key, out older) || older == game ||
                    (older != directlyRelated && AiReviewEngine.SeriesRoot(older, games, visited) != root)) continue;
                entry.Outcome = 1;
                if (selected == null || (requested != directlyRelated &&
                    (older == directlyRelated || entry.Deadline < selected.Deadline ||
                    (entry.Deadline == selected.Deadline && older.myID < requested.myID))))
                {
                    selected = entry;
                    requested = older;
                }
            }
            if (selected == null) return;
            game.AddHype(25f);
            Boost(game, now, 8, 20 + Math.Min(10, selected.Signatures / 8500));
            PatentAndIpEngine.SafeAddFans(m, 2000 + selected.Signatures / 4, game.maingenre);
            OpinionEngine.Pulse(m, "classic.done", game.GetNameSimple(), requested.GetNameSimple(), 18, 7);
        }

        internal static void Boost(gameScript game, int now, int weeks, int percent)
        {
            Campaigns.Add(new Buzz { Game = game.myID, Until = now + weeks, Percent = percent });
        }

        internal static float SaleFactor(gameScript game)
        {
            if (Campaigns.Count == 0 || game == null || game.mS_ == null || game.releaseDate > 0 ||
                !OwnEntry(game.mS_, game)) return 1f;
            int now = Week(game.mS_);
            float factor = 1f;
            foreach (Buzz b in Campaigns)
                if (b.Game == game.myID && b.Until > now) factor *= 1f + b.Percent / 100f;
            return factor;
        }

        internal static void Write(StringBuilder sb)
        {
            foreach (KeyValuePair<int, Classic> p in Classics)
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "V2CLASSIC\t{0}\t{1}\t{2}\t{3}\t{4}",
                    p.Key, p.Value.Delisted, p.Value.Signatures, p.Value.Deadline, p.Value.Outcome));
            foreach (int id in PendingLaunches) sb.Append("V2PENDING\t").Append(id).AppendLine();
            foreach (int id in Eggs) sb.Append("V2EGG\t").Append(id).AppendLine();
            foreach (Buzz b in Campaigns)
                sb.Append("V2BUZZ\t").Append(b.Game).Append('\t').Append(b.Until).Append('\t').Append(b.Percent).AppendLine();
            IpRevivalEngine.Write(sb);
        }

        internal static bool Read(string[] c)
        {
            int id, a, b, d, e;
            switch (c[0])
            {
                case "V2PENDING":
                    if (int.TryParse(c[1], out id) && id >= 0) PendingLaunches.Add(id);
                    return true;
                case "V2EGG":
                    if (int.TryParse(c[1], out id) && id >= 0) Eggs.Add(id);
                    return true;
                case "V2CLASSIC":
                    if (c.Length == 6 && int.TryParse(c[1], out id) && id >= 0 &&
                        int.TryParse(c[2], out a) && int.TryParse(c[3], out b) &&
                        int.TryParse(c[4], out d) && int.TryParse(c[5], out e) &&
                        a > 0 && b >= 0 && b <= 99000 && d >= 0 && e >= -1 && e <= 1)
                        Classics[id] = new Classic { Delisted = a, Signatures = b, Deadline = d, Outcome = e };
                    return true;
                case "V2BUZZ":
                    if (c.Length == 4 && int.TryParse(c[1], out id) && id >= 0 &&
                        int.TryParse(c[2], out a) && a > 0 && int.TryParse(c[3], out b) && b >= -30 && b <= 40)
                        Campaigns.Add(new Buzz { Game = id, Until = a, Percent = b });
                    return true;
                default:
                    return IpRevivalEngine.Read(c);
            }
        }
    }
}
