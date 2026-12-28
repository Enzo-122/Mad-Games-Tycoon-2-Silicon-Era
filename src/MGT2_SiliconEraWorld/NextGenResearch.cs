using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    internal enum NextGenRoute
    {
        Gameplay,
        Engine,
        Hardware,
        HardwareFeatures
    }

    internal sealed class NextGenCandidate
    {
        internal NextGenRoute Route;
        internal int Index;
        internal string Name;
        internal int ScheduledYear;
        internal long Cost;
        internal int Weeks;
    }

    internal class NextGenTechnology
    {
        internal NextGenRoute Route;
        internal int Index;
        internal int ScheduledYear;
        internal string EnglishName;
    }

    internal sealed class NextGenProject : NextGenTechnology
    {
        internal int StartYear;
        internal int WeeksLeft;
        internal int TotalWeeks;
        internal int LastWeek;
        internal long CostPaid;
    }

    internal static class NextGenResearch
    {
        private const int ResearchAccount = 2;
        private const int MinimumBasePrice = 25000;
        private const int MaximumSavedLead = 3;
        private static int _cooldownUntil;
        private const string BreakthroughTitle = "【次世代突破】";
        private const string EarlyBreakthrough = "工作室领先行业 {0} 年率先攻克 {1}！";
        private const string Breakthrough = "工作室已攻克 {0}！";

        internal static int MaximumLead { get { return StudioDifficulty.IsHardcore ? 2 : 3; } }

        internal static int RequiredStaff
        {
            get { return StudioDifficulty.IsHardcore ? 3 : StudioDifficulty.Mode == 2 ? 0 : 1; }
        }

        internal static int RecoveryWeeks
        {
            get { return StudioDifficulty.IsHardcore ? 24 : StudioDifficulty.Mode == 2 ? 4 : 12; }
        }

        internal static int CooldownLeft(mainScript main)
        {
            return main == null ? 0 : Math.Max(0, _cooldownUntil - AbsoluteWeek(main));
        }

        internal static void ResetCooldown() { _cooldownUntil = 0; }

        internal static void AppendCooldown(StringBuilder builder)
        {
            if (_cooldownUntil > 0) builder.Append("V2NEXTGEN\t").Append(_cooldownUntil).AppendLine();
        }

        internal static bool ReadCooldown(string[] columns)
        {
            if (columns[0] != "V2NEXTGEN") return false;
            int last;
            if (columns.Length == 2 && int.TryParse(columns[1], out last) && last >= 1900 * 48 && last <= 10000 * 48)
                _cooldownUntil = last;
            return true;
        }

        internal static bool ResearchStaff(mainScript main, out int staff)
        {
            staff = 0;
            if (main == null || main.arrayRoomScripts == null) return false;
            bool hasResearch = false;
            foreach (roomScript room in main.arrayRoomScripts)
            {
                if (room == null || room.typ != 2 || room.myID < 0) continue;
                hasResearch = true;
                if (room.pause || main.arrayCharactersScripts == null) continue;
                foreach (var person in main.arrayCharactersScripts)
                {
                    if (person != null && person.mS_ == main && person.roomID == room.myID &&
                        !person.picked && person.krank <= 0)
                        staff++;
                }
            }
            return hasResearch;
        }

        internal static long QuoteCost(int year, int nativePrice, int lead)
        {
            double floor = MinimumBasePrice * PatentAndIpEngine.EraEconomyMultiplier(year) / .12d;
            double premium = lead == 1 ? 3.5d : lead == 2 ? 8d : 16d;
            double difficulty = StudioDifficulty.IsHardcore ? 1.8d : StudioDifficulty.Mode == 2 ? .85d : 1d;
            return (long)Math.Round(Math.Max(floor, nativePrice) * premium * difficulty, MidpointRounding.AwayFromZero);
        }

        private struct Catalog
        {
            internal int[] Years;
            internal bool[] Unlocked;
            internal int[] Prices;
            internal string[] EnglishNames;
            internal Func<int, string> GetName;

            internal Catalog(int[] years, bool[] unlocked, int[] prices, string[] englishNames, Func<int, string> getName)
            {
                Years = years;
                Unlocked = unlocked;
                Prices = prices;
                EnglishNames = englishNames;
                GetName = getName;
            }

            internal int Count
            {
                get
                {
                    if (Years == null || Unlocked == null || Prices == null || EnglishNames == null) return 0;
                    return Math.Min(Math.Min(Years.Length, Unlocked.Length), Math.Min(Prices.Length, EnglishNames.Length));
                }
            }

            internal bool Matches(NextGenTechnology tech)
            {
                return tech.Index >= 0 && tech.Index < Count && Years[tech.Index] == tech.ScheduledYear
                    && string.Equals(EnglishNames[tech.Index], tech.EnglishName, StringComparison.Ordinal);
            }
        }

        private static Catalog GetCatalog(mainScript main, NextGenRoute route)
        {
            if (main == null) return default(Catalog);
            switch (route)
            {
                case NextGenRoute.Gameplay:
                    gameplayFeatures gameplay = main.gF_;
                    if (gameplay != null)
                        return new Catalog(gameplay.gameplayFeatures_DATE_YEAR, gameplay.gameplayFeatures_UNLOCK,
                            gameplay.gameplayFeatures_PRICE, gameplay.gameplayFeatures_NAME_EN, gameplay.GetName);
                    break;
                case NextGenRoute.Engine:
                    engineFeatures engine = main.eF_;
                    if (engine != null)
                        return new Catalog(engine.engineFeatures_DATE_YEAR, engine.engineFeatures_UNLOCK,
                            engine.engineFeatures_PRICE, engine.engineFeatures_NAME_EN, engine.GetName);
                    break;
                case NextGenRoute.Hardware:
                    hardware components = main.hardware_;
                    if (components != null)
                        return new Catalog(components.hardware_DATE_YEAR, components.hardware_UNLOCK,
                            components.hardware_PRICE, components.hardware_NAME_EN, components.GetName);
                    break;
                case NextGenRoute.HardwareFeatures:
                    hardwareFeatures features = main.hardwareFeatures_;
                    if (features != null)
                        return new Catalog(features.hardFeat_DATE_YEAR, features.hardFeat_UNLOCK,
                            features.hardFeat_PRICE, features.hardFeat_NAME_EN, features.GetName);
                    break;
            }
            return default(Catalog);
        }

        private static bool IsEligible(Catalog catalog, int currentYear, int index)
        {
            if (currentYear < 1900 || index < 0 || index >= catalog.Count || catalog.Unlocked[index]
                || string.IsNullOrEmpty(catalog.EnglishNames[index])) return false;
            int lead = catalog.Years[index] - currentYear;
            return lead >= 1 && lead <= MaximumLead;
        }

        private static string Name(Catalog catalog, int index)
        {
            string name = catalog.GetName(index);
            return string.IsNullOrEmpty(name) ? catalog.EnglishNames[index] : name;
        }

        internal static string Name(mainScript main, NextGenTechnology tech)
        {
            Catalog catalog = GetCatalog(main, tech.Route);
            return catalog.Matches(tech) ? Name(catalog, tech.Index) : tech.EnglishName;
        }

        private static NextGenCandidate Quote(Catalog catalog, int year, NextGenRoute route, int index, bool hasAi)
        {
            int lead = catalog.Years[index] - year;
            double duration = StudioDifficulty.IsHardcore ? 1.35d : StudioDifficulty.Mode == 2 ? .85d : 1d;
            int weeks = (int)Math.Round((4 + 4 * lead) * duration * (hasAi ? .75d : 1d), MidpointRounding.AwayFromZero);
            return new NextGenCandidate
            {
                Route = route,
                Index = index,
                Name = Name(catalog, index),
                ScheduledYear = catalog.Years[index],
                Cost = QuoteCost(year, catalog.Prices[index], lead),
                Weeks = weeks
            };
        }

        internal static List<NextGenCandidate> GetCandidates(mainScript main, NextGenRoute route)
        {
            var result = new List<NextGenCandidate>();
            if (main == null) return result;
            Catalog catalog = GetCatalog(main, route);
            bool hasAi = OptimizationEngine.HasAiCompute(main);
            int count = catalog.Count;
            for (int i = 0; i < count; i++)
                if (IsEligible(catalog, main.year, i))
                    result.Add(Quote(catalog, main.year, route, i, hasAi));
            result.Sort(delegate(NextGenCandidate a, NextGenCandidate b)
            {
                int date = a.ScheduledYear.CompareTo(b.ScheduledYear);
                return date != 0 ? date : a.Index.CompareTo(b.Index);
            });
            return result;
        }

        internal static bool TryStart(mainScript main, NextGenRoute route, int index, out string notice)
        {
            if (main == null || main.finanzenMonat == null || main.finanzenJahr == null
                || main.finanzenMonat.Length <= 3 || main.finanzenJahr.Length <= 3)
                notice = "当前存档尚未就绪。";
            else if (!OpinionEngine.CanWrite(main))
                notice = "联机模式：仅可浏览。";
            else if (WorldState.NextGenProject != null)
                notice = "已有次世代研发项目在进行。";
            else
            {
                int staff;
                int remaining = CooldownLeft(main);
                if (!ResearchStaff(main, out staff))
                {
                    notice = "超前研发需要科研部。";
                    return false;
                }
                if (staff < RequiredStaff)
                {
                    notice = Format("在岗科研人员：{0}/{1}", staff, RequiredStaff);
                    return false;
                }
                if (remaining > 0)
                {
                    notice = Format("技术消化冷却：剩余 {0} 周", remaining);
                    return false;
                }
                Catalog catalog = GetCatalog(main, route);
                if (!IsEligible(catalog, main.year, index))
                    notice = "该技术已不符合超前研发条件。";
                else
                {
                    NextGenCandidate quote = Quote(catalog, main.year, route, index, OptimizationEngine.HasAiCompute(main));
                    if (main.money >= quote.Cost)
                    {
                        var project = new NextGenProject
                        {
                            Route = route,
                            Index = index,
                            EnglishName = catalog.EnglishNames[index],
                            ScheduledYear = quote.ScheduledYear,
                            StartYear = main.year,
                            WeeksLeft = quote.Weeks,
                            TotalWeeks = quote.Weeks,
                            LastWeek = AbsoluteWeek(main),
                            CostPaid = quote.Cost
                        };
                        main.Pay(quote.Cost, ResearchAccount);
                        WorldState.NextGenProject = project;
                        notice = "已启动次世代研发项目。";
                        return true;
                    }
                    notice = Format("资金不足，所需预算为 {0}。", main.GetMoney(quote.Cost, true));
                }
            }
            return false;
        }

        // Four weeks per month. The vanilla transient week five is the next month's week one.
        private static int AbsoluteWeek(mainScript main)
        {
            return main.year * 48 + (main.month - 1) * 4 + main.week - 1;
        }

        internal static void TickWeekly(mainScript main)
        {
            if (!OpinionEngine.CanWrite(main))
            {
                if (main != null) NextGenResearchWindow.UpdateCalendar(main);
                return;
            }
            NextGenProject project = WorldState.NextGenProject;
            if (project == null)
            {
                NextGenResearchWindow.UpdateCalendar(main);
                return;
            }
            int week = AbsoluteWeek(main);
            if (week <= project.LastWeek) return;

            Catalog catalog = GetCatalog(main, project.Route);
            if (catalog.Count == 0) return;
            if (!catalog.Matches(project) || catalog.Unlocked[project.Index])
            {
                main.Pay(-project.CostPaid, ResearchAccount);
                WorldState.NextGenProject = null;
                NextGenResearchWindow.RefreshIfOpen(main, "该技术已由原版开放，超前研发费用已退回。");
                return;
            }

            project.LastWeek = week;
            if (--project.WeeksLeft > 0)
            {
                NextGenResearchWindow.UpdateCalendar(main);
                return;
            }

            catalog.Unlocked[project.Index] = true;
            WorldState.NextGenCompleted.Add(project);
            WorldState.NextGenProject = null;
            _cooldownUntil = week + RecoveryWeeks;
            PublishBreakthrough(main, project);
            NextGenResearchWindow.RefreshIfOpen(main, "");
        }

        internal static void Restore(mainScript main)
        {
            if (!OpinionEngine.CanWrite(main)) return;
            foreach (NextGenTechnology tech in WorldState.NextGenCompleted)
            {
                Catalog catalog = GetCatalog(main, tech.Route);
                if (catalog.Matches(tech)) catalog.Unlocked[tech.Index] = true;
            }
        }

        private static void PublishBreakthrough(mainScript main, NextGenTechnology tech)
        {
            int lead = tech.ScheduledYear - main.year;
            string format = lead > 0 ? EarlyBreakthrough : Breakthrough;
            string name = Name(main, tech);
            object[] current = lead > 0 ? new object[] { lead, name } : new object[] { name };
            object[] canonical = lead > 0 ? new object[] { lead, tech.EnglishName } : new object[] { tech.EnglishName };
            WorldState.AddPost(new CommunityPost
            {
                Year = main.year,
                Week = (main.month - 1) * 4 + main.week,
                Kind = PostKind.NextGenBreakthrough,
                Author = "科技新闻",
                Title = BreakthroughTitle,
                Body = string.Format(CultureInfo.InvariantCulture, format, canonical),
                Sentiment = 1
            });
            WorldAlertHud.ShowToast(Translate(BreakthroughTitle), Format(format, current), 0, 1);
        }

        internal static string Translate(string value)
        {
            return NativeOptimizationWindow.TranslateForBridge(value);
        }

        internal static string Format(string template, params object[] values)
        {
            try { return string.Format(CultureInfo.CurrentCulture, Translate(template), values); }
            catch (FormatException) { return string.Format(CultureInfo.CurrentCulture, template, values); }
        }

        internal static void WriteState(StringBuilder builder)
        {
            NextGenProject project = WorldState.NextGenProject;
            if (project != null)
            {
                WriteTechnology(builder, "NEXTGEN", project)
                    .Append('\t').Append(project.StartYear).Append('\t').Append(project.WeeksLeft)
                    .Append('\t').Append(project.TotalWeeks).Append('\t').Append(project.LastWeek)
                    .Append('\t').Append(project.CostPaid).AppendLine();
            }
            foreach (NextGenTechnology tech in WorldState.NextGenCompleted)
                WriteTechnology(builder, "NEXTGEN_DONE", tech).AppendLine();
        }

        private static StringBuilder WriteTechnology(StringBuilder builder, string type, NextGenTechnology tech)
        {
            return builder.Append(type).Append('\t').Append((int)tech.Route).Append('\t').Append(tech.Index)
                .Append('\t').Append(tech.ScheduledYear).Append('\t')
                .Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(tech.EnglishName)));
        }

        internal static bool ReadStateRow(string[] columns)
        {
            bool active = columns[0] == "NEXTGEN";
            if (!active && columns[0] != "NEXTGEN_DONE") return false;
            if (columns.Length != (active ? 10 : 5)) return true;
            int route, index, year;
            if (!int.TryParse(columns[1], out route) || route < 0 || route > (int)NextGenRoute.HardwareFeatures
                || !int.TryParse(columns[2], out index) || index < 0
                || !int.TryParse(columns[3], out year) || year < 1901 || year > 9999) return true;
            string name;
            try { name = Encoding.UTF8.GetString(Convert.FromBase64String(columns[4])); }
            catch (FormatException) { return true; }
            if (string.IsNullOrEmpty(name)) return true;
            if (active)
            {
                int start, remaining, total, last;
                long cost;
                if (!int.TryParse(columns[5], out start) || start < year - MaximumSavedLead || start >= year
                    || !int.TryParse(columns[6], out remaining) || remaining < 1
                    || !int.TryParse(columns[7], out total) || total < remaining || total > 17
                    || !int.TryParse(columns[8], out last) || last < start * 48
                    || !long.TryParse(columns[9], out cost) || cost < MinimumBasePrice
                    || cost > (long)int.MaxValue * 16) return true;
                WorldState.NextGenProject = new NextGenProject
                {
                    Route = (NextGenRoute)route, Index = index, ScheduledYear = year, EnglishName = name,
                    StartYear = start, WeeksLeft = remaining, TotalWeeks = total, LastWeek = last, CostPaid = cost
                };
            }
            else
            {
                WorldState.NextGenCompleted.Add(new NextGenTechnology
                {
                    Route = (NextGenRoute)route, Index = index, ScheduledYear = year, EnglishName = name
                });
            }
            return true;
        }
    }
}
