using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal static class IpRevivalEngine
    {
        private sealed class Revival
        {
            internal int Gap, Root, PriorScore;
            internal bool Resolved;
        }

        private static readonly Dictionary<int, Revival> Projects = new Dictionary<int, Revival>();

        internal static void Reset() { Projects.Clear(); }

        private static int Tier(int gap) { return gap >= 18 ? 2 : gap >= 12 ? 1 : 0; }

        internal static void OnProject(mainScript m, gameScript game)
        {
            if (!OpinionEngine.CanWrite(m) || !CommunityLifecycle.OwnEntry(m, game) || game.typ_spinoff ||
                (!game.typ_nachfolger && !game.typ_remaster && game.mainIP < 0 && game.script_mainIP == null) ||
                Projects.ContainsKey(game.myID)) return;
            AiReviewEngine.SeriesLineage lineage = AiReviewEngine.BuildSeriesLineage(m, game, m.year, m.month);
            if (lineage == null || lineage.Gap < 8) return;
            gameScript ip = OptimizationEngine.FindGame(m, lineage.Root);
            if (ip == null) ip = lineage.Latest;
            if (lineage.PriorBest < 72 && ip.ipPunkte < 150f) return;
            var revival = new Revival { Gap = lineage.Gap, Root = ip.myID, PriorScore = lineage.Latest.reviewTotal };
            Projects.Add(game.myID, revival);
            game.AddHype(Tier(revival.Gap) == 2 ? 35f : Tier(revival.Gap) == 1 ? 27f : 18f);
            Announce(m, "revive.start" + Tier(revival.Gap), game, revival.Gap, 8, 5);
        }

        internal static void OnReleased(mainScript m, gameScript game)
        {
            OnProject(m, game);
            Revival revival;
            if (!Projects.TryGetValue(game.myID, out revival) || revival.Resolved) return;
            revival.Resolved = true;
            int tier = Tier(revival.Gap);
            int now = CommunityLifecycle.Week(m);
            bool backlash = game.reviewTotal < 68 || game.reviewTotal - revival.PriorScore <= -15;
            bool success = !backlash && game.reviewTotal >= 80;
            if (!success && !backlash) return;
            gameScript root = OptimizationEngine.FindGame(m, revival.Root);
            if (root != null && root.ownerID == m.myID)
                root.ipPunkte = Mathf.Clamp(root.ipPunkte + (success ? 25f + 15f * tier : -24f - 12f * tier), 0f, 1000f);
            int fans = m.genres_ == null ? 0 : m.genres_.GetAmountFans();
            int delta = success ? Mathf.Clamp(2000 + fans / 33, 2000, 30000) :
                -Mathf.Clamp(900 + fans / 38, 900, 26000);
            PatentAndIpEngine.SafeAddFans(m, delta, game.maingenre);
            CommunityLifecycle.Boost(game, now, success ? 10 : 6, success ? 22 + 9 * tier : -12 - 4 * tier);
            Announce(m, success ? "revive.hit" : "revive.fail", game, game.reviewTotal, success ? 20 : -23, success ? 13 : -16);
        }

        private static void Announce(mainScript m, string action, gameScript game, int detail, int player, int investor)
        {
            string name = game.GetNameSimple(), value = detail.ToString(CultureInfo.InvariantCulture);
            OpinionEngine.Pulse(m, action, name, value, player, investor);
            PatentAndIpEngine.PostLeftNews(m, OpinionEngine.Headline(action, name, value), 33);
        }

        internal static void Write(StringBuilder sb)
        {
            foreach (KeyValuePair<int, Revival> p in Projects)
                sb.Append("V2REVIVE\t").Append(p.Key).Append('\t').Append(p.Value.Gap).Append('\t')
                    .Append(p.Value.Root).Append('\t').Append(p.Value.PriorScore).Append('\t')
                    .Append(p.Value.Resolved ? 1 : 0).AppendLine();
        }

        internal static bool Read(string[] c)
        {
            if (c[0] != "V2REVIVE") return false;
            int id, gap, root, score;
            if (c.Length == 6 && int.TryParse(c[1], out id) && int.TryParse(c[2], out gap) &&
                int.TryParse(c[3], out root) && int.TryParse(c[4], out score) &&
                id >= 0 && gap >= 8 && root >= 0 && score >= 1 && score <= 100)
                Projects[id] = new Revival { Gap = gap, Root = root, PriorScore = score, Resolved = c[5] == "1" };
            return true;
        }
    }
}
