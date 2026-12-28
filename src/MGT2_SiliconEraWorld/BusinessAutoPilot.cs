using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    internal static class BusinessAutoPilot
    {
        private struct Entry
        {
            internal int Kind, Week;
            internal string Name;
        }

        private static readonly Dictionary<int, int> Cooldowns = new Dictionary<int, int>();
        private static readonly HashSet<int> AutomaticFilms = new HashSet<int>();
        private static readonly List<Entry> Recent = new List<Entry>();
        private static readonly List<int> Expired = new List<int>();
        private static readonly string[] Summaries = {
            "自动登记专利 · {0}", "自动签订跨厂联动 · {0}", "自动签订硬件与周边联名 · {0}",
            "自动立项影视改编 · {0}", "托管影视已上映 · {0}"
        };

        private static int enabled, lastTick, nextPatent, nextIp, category, nextDeal;
        internal static int Medium { get; private set; }
        internal static int Budget { get; private set; }
        internal static int Route { get; private set; }
        internal static bool PatentCashPaused { get; private set; }
        internal static bool FilmCashPaused { get; private set; }
        internal static int Revision { get; private set; }

        static BusinessAutoPilot() { Reset(); }

        internal static void Reset()
        {
            enabled = nextPatent = nextIp = category = nextDeal = Medium = Route = 0;
            lastTick = -1;
            Budget = 1;
            PatentCashPaused = FilmCashPaused = false;
            Cooldowns.Clear();
            AutomaticFilms.Clear();
            Recent.Clear();
            Expired.Clear();
            Revision++;
        }

        internal static bool IsEnabled(int job) { return (enabled & (1 << job)) != 0; }

        internal static void Toggle(mainScript main, int job)
        {
            if (!OpinionEngine.CanWrite(main) || !PatentAndIpEngine.Enabled || job < 0 || job > 2) return;
            enabled ^= 1 << job;
            if (job == 0) PatentCashPaused = false;
            if (job == 2) FilmCashPaused = false;
            Revision++;
        }

        internal static void RememberFilm(int medium, int budget, int route)
        {
            Medium = medium;
            Budget = budget;
            Route = route;
            Revision++;
        }

        internal static void MarkFilm(int id) { AutomaticFilms.Add(id); }

        internal static bool FilmReleased(mainScript main, FilmAdaptation film)
        {
            if (!AutomaticFilms.Remove(film.Id)) return false;
            Record(main, 4, film.IpName);
            return true;
        }

        internal static int CooldownRemaining(mainScript main, int ip)
        {
            int end;
            return Cooldowns.TryGetValue(ip, out end) ? Math.Max(0, end - CrossoverEngine.Week(main)) : 0;
        }

        internal static void ImposeCooldown(mainScript main, int ip, int weeks)
        {
            int end = CrossoverEngine.Week(main) + weeks;
            int previous;
            if (Cooldowns.TryGetValue(ip, out previous) && previous >= end) return;
            Cooldowns[ip] = end;
            Revision++;
        }

        internal static IEnumerable<string> SummariesForDisplay()
        {
            foreach (var entry in Recent)
            {
                string name = entry.Kind == 0 ? PatentAndIpEngine.DisplayPatentName(entry.Name) : entry.Name;
                yield return (entry.Week / 48) + "/" + (entry.Week % 48 + 1) + " · " +
                    FilmAdaptationEngine.F(Summaries[entry.Kind], name);
            }
        }

        private static void Record(mainScript main, int kind, string name)
        {
            name = (name ?? "").Replace("\r", "").Replace("\n", " ");
            if (name.Length > 256) name = name.Substring(0, 256);
            Recent.Insert(0, new Entry { Kind = kind, Week = CrossoverEngine.Week(main), Name = name });
            if (Recent.Count > 6) Recent.RemoveAt(6);
            Revision++;
        }

        internal static void Tick(mainScript main)
        {
            if (!OpinionEngine.CanWrite(main) || !main.officeLoaded) return;
            int week = CrossoverEngine.Week(main);
            if (week <= lastTick) return;
            lastTick = week;
            foreach (var entry in Cooldowns)
                if (entry.Value <= week) Expired.Add(entry.Key);
            foreach (var key in Expired) Cooldowns.Remove(key);
            if (Expired.Count > 0) Revision++;
            Expired.Clear();

            bool patentPaused = PatentCashPaused, filmPaused = FilmCashPaused;
            PatentCashPaused = FilmCashPaused = false;
            if (PatentAndIpEngine.Enabled)
            {
                if (IsEnabled(0)) MaintainPatents(main, week);
                if (IsEnabled(1) && week >= nextIp) SignIpDeal(main, week);
                if (IsEnabled(2)) ScheduleFilm(main);
            }
            if (patentPaused != PatentCashPaused || filmPaused != FilmCashPaused) Revision++;
        }

        private static void MaintainPatents(mainScript main, int week)
        {
            string reason;
            if (!PatentAndIpEngine.CanFile(main, out reason)) return;
            var selected = (PatentCategory)category;
            PatentCashPaused = main.money < PatentAndIpEngine.GetPatentFilingCost(main, selected) * 3;
            if (PatentCashPaused || week < nextPatent || !PatentAndIpEngine.FileNewPatent(main, selected, true, out reason))
                return;
            nextPatent = week + 4;
            category = (category + 1) % 4;
            Record(main, 0, WorldState.Patents[0].Name);
        }

        private static void SignIpDeal(mainScript main, int week)
        {
            var ips = PatentAndIpEngine.GetLicensableIps(main);
            if (ips.Count == 0) return;
            LivingWorldAndAiEngine.EnsureRivalsSeeded(main);
            RivalProfile partner = null;
            foreach (var rival in WorldState.Rivals.Values)
            {
                if (rival.Relation < 0) continue;
                if (partner == null || rival.Relation > partner.Relation ||
                    (rival.Relation == partner.Relation && rival.PublisherId < partner.PublisherId))
                    partner = rival;
            }

            foreach (var game in ips)
            {
                if (CooldownRemaining(main, game.myID) > 0 ||
                    PatentAndIpEngine.HasActiveIpDeal(game.myID, IpDealType.CrossStudioCrossover) ||
                    PatentAndIpEngine.HasActiveIpDeal(game.myID, IpDealType.HardwareCoBrand)) continue;
                bool cross = nextDeal == 0 && partner != null;
                var type = cross ? IpDealType.CrossStudioCrossover : IpDealType.HardwareCoBrand;
                string reason;
                if (!PatentAndIpEngine.StartIpDeal(main, game, type, partner, true, out reason)) continue;
                nextIp = week + 2;
                nextDeal = cross ? 1 : 0;
                var deal = WorldState.IpDeals[0];
                Record(main, cross ? 1 : 2, cross ? deal.IpName + " × " + deal.PartnerName : deal.IpName);
                return;
            }
        }

        private static void ScheduleFilm(mainScript main)
        {
            foreach (var film in WorldState.FilmAdaptations)
                if (film.ReleaseYear == 0) return;
            foreach (var ip in PatentAndIpEngine.GetIps(main, FilmAdaptationEngine.MinPrestige))
            {
                string reason;
                if (!FilmAdaptationEngine.CanStart(main, ip, out reason)) continue;
                long cost = FilmAdaptationEngine.ProductionCost(main.year, Medium, Budget);
                FilmCashPaused = main.money < cost * 3;
                if (FilmCashPaused) return;
                var source = FilmAdaptationEngine.FindSource(main, ip);
                FilmAdaptation film;
                if (FilmAdaptationEngine.Start(main, ip, Medium, Budget, Route, FilmAdaptationEngine.Baseline(source),
                    true, out film, out reason))
                    Record(main, 3, film.IpName);
                return;
            }
        }

        internal static void Append(StringBuilder builder)
        {
            Write(builder, "S", enabled, lastTick, nextPatent, nextIp, category, nextDeal, Medium, Budget, Route).AppendLine();
            foreach (var entry in Cooldowns) Write(builder, "C", entry.Key, entry.Value).AppendLine();
            foreach (var id in AutomaticFilms) Write(builder, "F", id).AppendLine();
            foreach (var entry in Recent)
                Write(builder, "L", entry.Kind, entry.Week).Append('\t')
                    .AppendLine(Convert.ToBase64String(Encoding.UTF8.GetBytes(entry.Name)));
        }

        private static StringBuilder Write(StringBuilder builder, string type, params int[] values)
        {
            builder.Append("V2AUTO\t").Append(type);
            foreach (var value in values) builder.Append('\t').Append(value.ToString(CultureInfo.InvariantCulture));
            return builder;
        }

        private static bool Between(int value, int minimum, int maximum) { return value >= minimum && value <= maximum; }

        internal static bool Read(string[] row)
        {
            if (row.Length == 0 || row[0] != "V2AUTO") return false;
            if (row.Length < 3) return true;
            int count = row[1] == "L" ? row.Length - 3 : row.Length - 2;
            if (count < 1 || count > 9) return true;
            var data = new int[count];
            for (int i = 0; i < data.Length; i++)
                if (!int.TryParse(row[i + 2], NumberStyles.Integer, CultureInfo.InvariantCulture, out data[i])) return true;

            switch (row[1])
            {
                case "S":
                    if (count != 9 || !Between(data[0], 0, 7) || data[1] < -1 || data[2] < 0 || data[3] < 0 ||
                        !Between(data[4], 0, 3) || !Between(data[5], 0, 1) || !Between(data[6], 0, 2) ||
                        !Between(data[7], 0, 2) || !Between(data[8], 0, 2)) break;
                    enabled = data[0]; lastTick = data[1]; nextPatent = data[2]; nextIp = data[3];
                    category = data[4]; nextDeal = data[5];
                    RememberFilm(data[6], data[7], data[8]);
                    break;
                case "C":
                    if (count == 2 && data[0] >= 0 && data[1] > 0) Cooldowns[data[0]] = data[1];
                    break;
                case "F":
                    if (count == 1 && data[0] > 0) AutomaticFilms.Add(data[0]);
                    break;
                case "L":
                    if (count != 2 || !Between(data[0], 0, Summaries.Length - 1) || data[1] < 0 ||
                        Recent.Count >= 6 || row[4].Length > 1400) break;
                    try
                    {
                        string name = Encoding.UTF8.GetString(Convert.FromBase64String(row[4]));
                        if (name.Length <= 256) Recent.Add(new Entry { Kind = data[0], Week = data[1], Name = name });
                    }
                    catch (FormatException) { }
                    break;
            }
            Revision++;
            return true;
        }
    }
}
