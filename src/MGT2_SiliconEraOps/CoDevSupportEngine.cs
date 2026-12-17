using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Mgt2SiliconEraOps
{
    internal sealed class CoDevStatus
    {
        internal float Bonus;
        internal string ProjectName;
        internal int AheadFeatureCount;
        internal int DragPercent;
        internal int ExtraBugs;
        internal int RemainingExtraBugs;
        internal int ProgressBasisPoints;
        internal long WeeklyCost;
        internal readonly List<string> StudioNames = new List<string>();
        internal bool HasProject;
        internal bool PausedForCash;
    }

    public static class CoDevSupportEngine
    {
        private const int MaxBonusPoints = 70;
        private const int BugMitigationPerStudio = 2;
        private static readonly List<publisherScript> Roster = new List<publisherScript>();
        private static readonly HashSet<int> RosterIds = new HashSet<int>();
        private static readonly Dictionary<int, ProjectTech> Projects = new Dictionary<int, ProjectTech>();
        private static mainScript _rosterOwner;
        private static mainScript _techOwner;
        private static int _techYear;
        private static int _rosterWeek = -1;
        private static readonly MethodInfo ReleaseExisting = typeof(publisherScript).GetMethod("ReleaseGameInDevelopment",
            BindingFlags.Instance | BindingFlags.NonPublic);

        internal static void InvalidateRoster()
        {
            _rosterOwner = null;
            _techOwner = null;
            Roster.Clear();
            RosterIds.Clear();
            Projects.Clear();
        }

        internal static bool Enabled(mainScript main)
        {
            return SiliconEraOpsPlugin.CanMutate(main) &&
                (SiliconEraOpsPlugin.CfgEnableSubsidiaryOps == null || SiliconEraOpsPlugin.CfgEnableSubsidiaryOps.Value);
        }

        internal static bool IsAssigned(publisherScript studio)
        {
            SubsidiaryPolicy policy;
            return studio != null && OpsState.Policies.TryGetValue(studio.myID, out policy) &&
                policy.Mode == SubsidiaryMode.CoDevSupport;
        }

        internal static void HoldIndependentProjects(publisherScript studio, bool forceContractGame, bool retry)
        {
            studio.newGameInWeeks = Math.Max(4, studio.newGameInWeeks);
            SubsidiaryPolicy policy = OpsState.Policies[studio.myID];
            if (forceContractGame || retry || policy.CoDevReleaseWeek < 0 || ReleaseExisting == null) return;
            mainScript main = studio.mS_;
            int nextWeek = SiliconEraOpsPlugin.WeekIndex(main) + (main.week > 4 ? 1 : 0);
            if (nextWeek < policy.CoDevReleaseWeek) return;
            gameScript existing = studio.FindGameInDevelopment();
            if (existing == null)
            {
                policy.CoDevReleaseWeek = -1;
                return;
            }
            if (existing.HasUnreleasedPlattform()) return;
            if (studio.guiMain_ != null && studio.guiMain_.uiObjects[397].activeSelf) return;
            policy.CoDevReleaseWeek = nextWeek + 4;
            ReleaseExisting.Invoke(studio, null);
        }

        private static bool IsEligibleProject(mainScript main, gameScript game)
        {
            return main != null && game != null && game.mS_ == main && game.inDevelopment && !game.isOnMarket &&
                game.developerID == main.myID && !game.typ_contractGame && !game.auftragsspiel &&
                game.devPoints > 0f && game.devPoints_Gesamt > 0f &&
                !float.IsInfinity(game.devPoints) && !float.IsInfinity(game.devPoints_Gesamt);
        }

        private static bool TechDragEnabled(mainScript main)
        {
            return SiliconEraOpsPlugin.CanMutate(main) &&
                (SiliconEraOpsPlugin.CfgEnableBleedingEdgeTechDrag == null ||
                 SiliconEraOpsPlugin.CfgEnableBleedingEdgeTechDrag.Value);
        }

        private struct ProjectTech
        {
            internal gameScript Game;
            internal int[] EngineSelection;
            internal bool[] GameplaySelection;
            internal int[] EngineYears;
            internal int[] EngineTypes;
            internal int[] GameplayYears;
            internal int Count;

            internal int DragPercent
            {
                get
                {
                    if (Count == 0) return 0;
                    return Count <= 2 ? 6 : 10 + 2 * Math.Min(8, Count - 3);
                }
            }

            internal int ExtraBugs
            {
                get { return Count == 0 ? 0 : 8 + Math.Min(8, Count - 1); }
            }
        }

        private struct SupportPlan
        {
            internal int Bonus;
            internal int TeamCount;

            internal int RemainingBugs(ProjectTech tech)
            {
                return Math.Max(0, tech.ExtraBugs - TeamCount * BugMitigationPerStudio);
            }

            internal int ProgressBasisPoints(ProjectTech tech)
            {
                return (100 - tech.DragPercent) * (100 + Bonus);
            }
        }

        private static ProjectTech ReadProjectTech(int year, gameScript game, int[] engineYears, int[] engineTypes, int[] gameplayYears)
        {
            var tech = new ProjectTech
            {
                Game = game,
                EngineSelection = game.gameEngineFeature,
                GameplaySelection = game.gameGameplayFeatures,
                EngineYears = engineYears,
                EngineTypes = engineTypes,
                GameplayYears = gameplayYears
            };
            if (engineYears != null && engineTypes != null && tech.EngineSelection != null)
            {
                int count = Math.Min(engineYears.Length, engineTypes.Length);
                for (int i = 0; i < tech.EngineSelection.Length; i++)
                {
                    int id = tech.EngineSelection[i];
                    // An unassigned slot can contain zero, the real graphics feature ID.
                    if (id >= 0 && id < count && engineTypes[id] == i && engineYears[id] > year)
                        tech.Count++;
                }
            }
            if (gameplayYears != null && tech.GameplaySelection != null)
            {
                int count = Math.Min(gameplayYears.Length, tech.GameplaySelection.Length);
                for (int i = 0; i < count; i++)
                    if (tech.GameplaySelection[i] && gameplayYears[i] > year) tech.Count++;
            }
            return tech;
        }

        private static ProjectTech GetProjectTech(mainScript main, gameScript game)
        {
            if (!TechDragEnabled(main) || main.year <= 0) return default(ProjectTech);
            if (_techOwner != main || _techYear != main.year)
            {
                _techOwner = main;
                _techYear = main.year;
                Projects.Clear();
            }
            int[] engineYears = main.eF_ != null ? main.eF_.engineFeatures_DATE_YEAR : null;
            int[] engineTypes = main.eF_ != null ? main.eF_.engineFeatures_TYP : null;
            int[] gameplayYears = main.gF_ != null ? main.gF_.gameplayFeatures_DATE_YEAR : null;
            ProjectTech tech;
            // The native gameplay feature editor replaces the selection array when it applies changes.
            if (Projects.TryGetValue(game.myID, out tech) && tech.Game == game &&
                tech.EngineSelection == game.gameEngineFeature && tech.GameplaySelection == game.gameGameplayFeatures &&
                tech.EngineYears == engineYears && tech.EngineTypes == engineTypes && tech.GameplayYears == gameplayYears)
                return tech;
            tech = ReadProjectTech(main.year, game, engineYears, engineTypes, gameplayYears);
            Projects[game.myID] = tech;
            return tech;
        }

        // Public read-only entry point for optional World integration.
        // Order: ahead feature count, drag %, initial extra bugs %, remaining extra bugs %, support %, studio count.
        public static int[] GetTechDragStatus(gameScript game)
        {
            mainScript main = game != null ? game.mS_ : null;
            if (!SiliconEraOpsPlugin.CanMutate(main) || !IsEligibleProject(main, game)) return new int[6];
            ProjectTech tech = GetProjectTech(main, game);
            SupportPlan support = Enabled(main) ? SelectTeams(main, game, null, false) : default(SupportPlan);
            return new[] { tech.Count, tech.DragPercent, tech.ExtraBugs, support.RemainingBugs(tech), support.Bonus, support.TeamCount };
        }

        internal static CoDevStatus GetStatus(mainScript main)
        {
            var status = new CoDevStatus();
            bool supportEnabled = Enabled(main);
            if (!supportEnabled && !TechDragEnabled(main)) return status;
            gameScript project = FindPreviewProject(main);
            if (project == null) return status;
            ProjectTech tech = GetProjectTech(main, project);
            if (!supportEnabled && tech.Count == 0) return status;
            SupportPlan support = supportEnabled ? SelectTeams(main, project, status, false) : default(SupportPlan);
            status.HasProject = true;
            status.ProjectName = project.GetNameSimple();
            status.Bonus = support.Bonus * 0.01f;
            status.AheadFeatureCount = tech.Count;
            status.DragPercent = tech.DragPercent;
            status.ExtraBugs = tech.ExtraBugs;
            status.RemainingExtraBugs = support.RemainingBugs(tech);
            status.ProgressBasisPoints = support.ProgressBasisPoints(tech);
            return status;
        }

        internal static long GetDisplayKey(mainScript main)
        {
            bool support = Enabled(main);
            bool tech = TechDragEnabled(main);
            if (!support && !tech) return 0;
            gameScript project = FindPreviewProject(main);
            if (project == null) return support ? 1 : 2;
            unchecked
            {
                long key = ((long)project.myID << 32) | (uint)GetProjectTech(main, project).Count;
                return key * 2 + (support ? 1 : 0);
            }
        }

        private static gameScript FindPreviewProject(mainScript main)
        {
            if (main.games_ == null || main.games_.arrayGamesScripts == null) return null;
            gameScript project = null;
            foreach (gameScript game in main.games_.arrayGamesScripts)
            {
                if (IsEligibleProject(main, game) && (project == null || game.gameSize > project.gameSize ||
                    (game.gameSize == project.gameSize && game.myID < project.myID)))
                    project = game;
            }
            return project;
        }

        // Share a single representable progress adjustment across both counters.
        // Round towards zero so binary floating-point cannot exceed the pace cap.
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
        private struct SingleBits
        {
            [System.Runtime.InteropServices.FieldOffset(0)] internal float Value;
            [System.Runtime.InteropServices.FieldOffset(0)] internal int Bits;
        }

        private static float BoundedProgress(float left, float totalLeft, int basisPoints)
        {
            if (basisPoints == 10000) return 0f;
            float reference = Mathf.Max(left, totalLeft);
            double amount = (basisPoints - 10000) / 10000.0;
            if (amount > 0.0)
            {
                amount = Math.Min(amount, (double)Mathf.Min(left, totalLeft) - 1.0);
                if (amount <= 0.0) return 0f;
            }
            SingleBits remaining = new SingleBits { Value = (float)(reference - amount) };
            if ((double)reference - remaining.Value > amount) remaining.Bits++;
            else if (amount < 0.0 && (double)reference - remaining.Value < amount) remaining.Bits--;
            return reference - remaining.Value;
        }

        internal static void ApplyWork(taskGame task, ref float points, int workType)
        {
            if (task == null || task.gS_ == null || workType < 0 || workType > 5 ||
                points <= 0f || float.IsNaN(points) || float.IsInfinity(points))
                return;
            gameScript game = task.gS_;
            mainScript main = game.mS_;
            if (!SiliconEraOpsPlugin.CanMutate(main) || !IsEligibleProject(main, game)) return;

            ProjectTech tech = GetProjectTech(main, game);
            SupportPlan support = Enabled(main) ? SelectTeams(main, game, null, true) : default(SupportPlan);
            if (support.Bonus == 0 && tech.Count == 0) return;
            int basisPoints = support.ProgressBasisPoints(tech);

            // Work subtracts its own base point and handles feature completion. Retain
            // enough progress for that path, even at a fractional feature boundary.
            float extra = BoundedProgress(game.devPoints, game.devPoints_Gesamt, basisPoints);
            if (workType <= 3)
            {
                if (tech.Count == 0)
                    points *= basisPoints / 10000f;
                else
                {
                    float baseProgress = Mathf.Min(1f, game.devPoints);
                    float actualProgress = Mathf.Min(1f + extra, game.devPoints);
                    points *= actualProgress / baseProgress;
                }
            }
            else if (workType == 4)
                points *= 1f + support.RemainingBugs(tech) * 0.01f;
            game.devPoints -= extra;
            game.devPoints_Gesamt -= extra;
        }

        private static SupportPlan SelectTeams(mainScript main, gameScript game, CoDevStatus preview, bool charge)
        {
            int week = SiliconEraOpsPlugin.WeekIndex(main);
            if (_rosterOwner != main || week != _rosterWeek)
            {
                _rosterOwner = main;
                _rosterWeek = week;
                Roster.Clear();
                RosterIds.Clear();
                if (OpsState.Policies.Count > 0 && main.arrayPublisherScripts != null)
                {
                    foreach (publisherScript studio in main.arrayPublisherScripts)
                        if (IsAssigned(studio) && studio.IsMyTochterfirma() && !studio.tf_geschlossen && RosterIds.Add(studio.myID))
                            Roster.Add(studio);
                }
            }

            SupportPlan plan = default(SupportPlan);
            long budget = main.money;
            // Pay debits cash first and then writes to the expense arrays.
            bool canPay = main.finanzenMonat != null && main.finanzenMonat.Length > 5 &&
                main.finanzenJahr != null && main.finanzenJahr.Length > 5 &&
                (!main.settings_sandbox || !main.sandbox_unlimitedMoney);
            foreach (publisherScript studio in Roster)
            {
                if (plan.Bonus >= MaxBonusPoints) break;
                if (!IsAssigned(studio) || !studio.IsMyTochterfirma() || studio.tf_geschlossen) continue;

                int strength = Mathf.Clamp(Mathf.RoundToInt(studio.stars * 0.06f) +
                    Mathf.Clamp(studio.developmentSpeed, 0, 4), 0, 10);
                int bonus = 15 + strength;
                if (studio.fanGenre >= 0 && (game.maingenre == studio.fanGenre || game.subgenre == studio.fanGenre))
                    bonus += 6;

                long cost = 12500L + strength * 2500L;
                SubsidiaryPolicy policy = OpsState.Policies[studio.myID];
                if (policy.CoDevPaidWeek != week)
                {
                    if (!canPay || budget < cost)
                    {
                        if (preview != null) preview.PausedForCash = true;
                        continue;
                    }
                    budget -= cost;
                    if (charge)
                    {
                        main.Pay(cost, 12);
                        policy.CoDevPaidWeek = week;
                    }
                }
                plan.Bonus += Math.Min(bonus, MaxBonusPoints - plan.Bonus);
                plan.TeamCount++;
                if (preview != null)
                {
                    preview.WeeklyCost += cost;
                    preview.StudioNames.Add(studio.GetName());
                }
            }
            return plan;
        }
    }
}
