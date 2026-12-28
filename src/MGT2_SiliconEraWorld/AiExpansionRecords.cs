using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    public static partial class AiExpansion
    {
        private const int AwardTracks = 5;
        private static readonly string[] AwardLabels = {
            "年度旗舰大模型", "年度最佳代码推理", "年度最佳图像视频", "年度最佳对话剧情", "年度最佳竞技风控"
        };
        internal sealed class Winner
        {
            internal string Name, Company;
            internal bool Player;
        }
        private static readonly SortedList<int, Winner[]> Awards = new SortedList<int, Winner[]>();

        public static float ForbesPremium
        {
            get
            {
                var m = Main;
                if (!m) return 0f;
                int victories = 0;
                foreach (var edition in Awards)
                    if (edition.Key > m.year - 5 && edition.Key <= m.year)
                        foreach (var winner in edition.Value)
                            if (winner != null && winner.Player) victories++;
                return Math.Min(.10f, victories * .01f);
            }
        }

        internal static void RecordAwards(mainScript m, Winner[] winners)
        {
            if (Awards.ContainsKey(m.year)) return;
            Awards.Add(m.year, winners);
            LimitAwards();
            var names = new List<string>();
            for (int i = 0; i < winners.Length; i++)
                if (winners[i] != null && winners[i].Player)
                    names.Add(T(AwardLabels[i]) + " · " + winners[i].Name);
            revision++;
            if (names.Count == 0) return;
            string title = T("年度 AI 大模型评奖");
            string body = string.Format(T("{0} 荣获年度 AI 奖项：{1}。"), m.GetCompanyName(), string.Join(" / ", names.ToArray()));
            WorldState.AddPost(new CommunityPost { Year = m.year, Week = 48, Kind = PostKind.NextGenBreakthrough,
                Author = "科技新闻", Title = title, Body = body, Sentiment = 2 });
            WorldAlertHud.ShowToast(title, body, 0, 1);
            StudioReputationEngine.AiConduct(m, 0, names.Count * 2, 0, names.Count, title);
        }

        internal static bool HasAwards(int year) { return Awards.ContainsKey(year); }

        private static void LimitAwards()
        {
            if (Awards.Count > 15) Awards.RemoveAt(0);
        }

        public static string[][] AwardWall()
        {
            var rows = new List<string[]>();
            for (int a = Awards.Count - 1; a >= 0; a--)
            {
                var row = new string[AwardTracks + 1];
                row[0] = Awards.Keys[a].ToString(Inv);
                var winners = Awards.Values[a];
                for (int i = 0; i < AwardTracks; i++)
                {
                    var winner = winners[i];
                    row[i + 1] = winner == null ? "" : T(AwardLabels[i]) + " · " +
                        (winner.Player ? "★ " : "") + winner.Name + " · " + winner.Company;
                }
                rows.Add(row);
            }
            return rows.ToArray();
        }

        private static string Encode(string value) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(value)); }

        private static string Decode(string value)
        {
            if (value.Length > 1024) return null;
            try
            {
                string result = Encoding.UTF8.GetString(Convert.FromBase64String(value));
                return result.Length > 0 && result.Length <= 128 ? result : null;
            }
            catch (FormatException) { return null; }
        }

        public static void Append(StringBuilder b)
        {
            b.Append("V2EMBARGO\t").Append(strategy).Append('\t').Append(target).Append('\t').Append(strain).Append('\t')
                .Append(embargoWeeks).Append('\t').Append(marketWeek).Append('\t').Append(overlord ? 1 : 0).Append('\n');
            b.Append("V2AIEXP\tS\t").Append(trainingWeek).Append('\n');
            foreach (var item in Models)
            {
                var p = item.Value;
                b.Append("V2AIEXP\tM\t").Append(Encode(item.Key)).Append('\t').Append(p.Level).Append('\t').Append(p.Changed)
                    .Append('\t').Append(p.Open ? 1 : 0).Append('\t').Append(p.Started).Append('\t')
                    .Append(p.Remaining.ToString("R", Inv)).Append('\n');
            }
            foreach (var edition in Awards)
                for (int i = 0; i < AwardTracks; i++)
                {
                    var w = edition.Value[i];
                    if (w == null) continue;
                    b.Append("V2AIEXP\tW\t").Append(edition.Key).Append('\t').Append(i).Append('\t').Append(w.Player ? 1 : 0)
                        .Append('\t').Append(Encode(w.Name)).Append('\t').Append(Encode(w.Company)).Append('\n');
                }
        }

        private static bool Number(string s, int min, int max, out int n)
        {
            return int.TryParse(s, NumberStyles.Integer, Inv, out n) && n >= min && n <= max;
        }

        public static bool Read(string[] c)
        {
            if (c.Length < 2) return false;
            int a, b, d, e, f, g;
            if (c[0] == "V2EMBARGO")
            {
                if (c.Length == 7 && Number(c[1], 0, 2, out a) && Number(c[2], -1, AiEcosystemEngine.EmbargoLabCount - 1, out b) &&
                    Number(c[3], 0, PeakAdaptation, out d) && Number(c[4], 0, OverlordWeeks, out e) &&
                    Number(c[5], -1, 500000, out f) && Number(c[6], 0, 1, out g))
                {
                    strategy = a; target = a == 2 ? b : -1; strain = d; embargoWeeks = a == 2 ? e : 0;
                    marketWeek = f; overlord = g == 1;
                }
                revision++;
                return true;
            }
            if (c[0] != "V2AIEXP") return false;
            if (c[1] == "S" && c.Length == 3 && Number(c[2], -1, 500000, out a)) trainingWeek = a;
            if (c[1] == "M" && c.Length == 8 && Models.Count < MaxModels)
            {
                string name = Decode(c[2]);
                float remaining;
                if (name != null && Number(c[3], 0, 3, out a) && Number(c[4], -1, 500000, out b) &&
                    Number(c[5], 0, 1, out d) && Number(c[6], -1, 500000, out e) &&
                    float.TryParse(c[7], NumberStyles.Float, Inv, out remaining) && remaining >= 0f && remaining <= 5f &&
                    (remaining == 0f || (e >= 0 && a < 3)))
                    Models[name] = new Progress { Level = a, Changed = b, Open = d == 1, Started = e, Remaining = remaining };
            }
            if (c[1] == "W" && c.Length == 7 && Number(c[2], 2015, 9999, out a) &&
                Number(c[3], 0, AwardTracks - 1, out b) && Number(c[4], 0, 1, out d))
            {
                string name = Decode(c[5]), company = Decode(c[6]);
                if (name != null && company != null)
                {
                    Winner[] winners;
                    if (!Awards.TryGetValue(a, out winners)) Awards.Add(a, winners = new Winner[AwardTracks]);
                    winners[b] = new Winner { Player = d == 1, Name = name, Company = company };
                    LimitAwards();
                }
            }
            revision++;
            return true;
        }
    }
}
