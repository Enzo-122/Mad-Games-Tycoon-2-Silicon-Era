using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Mgt2SiliconEraOps
{
    internal sealed class CoDevStatus
    {
        internal float Bonus;
        internal long WeeklyCost;
        internal readonly List<string> StudioNames = new List<string>();
        internal bool HasProject;
        internal bool PausedForCash;
    }

    internal static class CoDevSupportEngine
    {
        private const int MaxBonusPoints = 55;
        private static readonly List<publisherScript> Roster = new List<publisherScript>();
        private static mainScript _rosterOwner;
        private static int _rosterWeek = -1;
        private static readonly MethodInfo ReleaseExisting = typeof(publisherScript).GetMethod("ReleaseGameInDevelopment",
            BindingFlags.Instance | BindingFlags.NonPublic);

        internal static void InvalidateRoster()
        {
            _rosterOwner = null;
            Roster.Clear();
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
            return game != null && game.inDevelopment && !game.isOnMarket && game.developerID == main.myID &&
                !game.typ_contractGame && !game.auftragsspiel && game.devPoints > 0f;
        }

        internal static CoDevStatus GetStatus(mainScript main)
        {
            var status = new CoDevStatus();
            if (!Enabled(main) || main.games_ == null || main.games_.arrayGamesScripts == null) return status;
            gameScript project = null;
            foreach (gameScript game in main.games_.arrayGamesScripts)
            {
                if (IsEligibleProject(main, game) && (project == null || game.gameSize > project.gameSize ||
                    (game.gameSize == project.gameSize && game.myID < project.myID)))
                    project = game;
            }
            if (project == null) return status;
            status.HasProject = true;
            status.Bonus = SelectTeams(main, project, status) * 0.01f;
            return status;
        }

        // Share a single representable progress increment across both counters.
        // Rounding the *remaining* work downward would let actual speed exceed 155%.
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit)]
        private struct SingleBits
        {
            [System.Runtime.InteropServices.FieldOffset(0)] internal float Value;
            [System.Runtime.InteropServices.FieldOffset(0)] internal int Bits;
        }

        private static float BoundedProgress(float left, float totalLeft, int percent)
        {
            if (left <= 1f || totalLeft <= 1f || float.IsNaN(totalLeft) ||
                float.IsInfinity(left) || float.IsInfinity(totalLeft)) return 0f;
            float reference = Mathf.Max(left, totalLeft);
            double amount = Math.Min(percent / 100.0, (double)Mathf.Min(left, totalLeft) - 1.0);
            SingleBits remaining = new SingleBits { Value = (float)(reference - amount) };
            if ((double)reference - remaining.Value > amount) remaining.Bits++;
            return reference - remaining.Value;
        }

        internal static void ApplyWork(taskGame task, ref float points, int workType)
        {
            if (task == null || task.gS_ == null || workType < 0 || workType > 3 ||
                points <= 0f || float.IsNaN(points) || float.IsInfinity(points))
                return;
            gameScript game = task.gS_;
            mainScript main = game.mS_;
            if (!Enabled(main) || !IsEligibleProject(main, game)) return;

            int speedPoints = SelectTeams(main, game, null);
            if (speedPoints == 0) return;
            float bonus = speedPoints * 0.01f;
            points *= 1f + bonus;

            // Work subtracts its own base point and handles feature completion. Retain
            // enough progress for that path, even at a fractional feature boundary.
            float extra = BoundedProgress(game.devPoints, game.devPoints_Gesamt, speedPoints);
            game.devPoints -= extra;
            game.devPoints_Gesamt -= extra;
        }

        private static int SelectTeams(mainScript main, gameScript game, CoDevStatus preview)
        {
            int week = SiliconEraOpsPlugin.WeekIndex(main);
            if (_rosterOwner != main || week != _rosterWeek)
            {
                _rosterOwner = main;
                _rosterWeek = week;
                Roster.Clear();
                if (OpsState.Policies.Count > 0 && main.arrayPublisherScripts != null)
                {
                    foreach (publisherScript studio in main.arrayPublisherScripts)
                        if (IsAssigned(studio) && studio.IsMyTochterfirma() && !studio.tf_geschlossen)
                            Roster.Add(studio);
                }
            }

            int total = 0;
            long budget = main.money;
            foreach (publisherScript studio in Roster)
            {
                if (total >= MaxBonusPoints) break;
                if (!IsAssigned(studio) || !studio.IsMyTochterfirma() || studio.tf_geschlossen) continue;

                int strength = Mathf.Clamp(Mathf.RoundToInt(studio.stars * 0.06f) +
                    Mathf.Clamp(studio.developmentSpeed, 0, 4), 0, 10);
                int bonus = 12 + strength;
                if (studio.fanGenre >= 0 && (game.maingenre == studio.fanGenre || game.subgenre == studio.fanGenre))
                    bonus += 5;

                long cost = 12500L + strength * 2500L;
                SubsidiaryPolicy policy = OpsState.Policies[studio.myID];
                if (policy.CoDevPaidWeek != week)
                {
                    if (budget < cost || (main.settings_sandbox && main.sandbox_unlimitedMoney))
                    {
                        if (preview != null) preview.PausedForCash = true;
                        continue;
                    }
                    budget -= cost;
                    if (preview == null)
                    {
                        main.Pay(cost, 12);
                        policy.CoDevPaidWeek = week;
                    }
                }
                total += Math.Min(bonus, MaxBonusPoints - total);
                if (preview != null)
                {
                    preview.WeeklyCost += cost;
                    preview.StudioNames.Add(studio.GetName());
                }
            }
            return total;
        }
    }
}
