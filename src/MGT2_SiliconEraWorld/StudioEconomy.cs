using System;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // Public primitive-only bridge for the independent compute market postfix.
    public static class StudioEconomy
    {
        public static float ComputeDemandFactor()
        {
            mainScript m = SiliconEraWorldPlugin.GetMainCached();
            if (!OpinionEngine.CanWrite(m)) return 1f;
            float factor = StudioDifficulty.IsHardcore ? .75f : StudioDifficulty.Mode == 2 ? 1.20f : 1f;
            return factor * AiExpansion.DemandFactor();
        }
    }

    internal static partial class StudioReputationEngine
    {
        internal static void AiConduct(mainScript m, int fairness, int honor, int ethics, int community, string localizedMessage)
        {
            if (!Enabled || !OpinionEngine.CanWrite(m)) return;
            Adjust(ReputationAxis.Fairness, fairness);
            Adjust(ReputationAxis.Honor, honor);
            Adjust(ReputationAxis.Ethics, ethics);
            Adjust(ReputationAxis.Community, community);
            int delta = fairness + honor + ethics + community;
            if (!string.IsNullOrEmpty(localizedMessage))
            {
                string action = fairness < 0 || honor < 0 ? "compute.supply" : ethics > 0 ? "compute.open" : "compute.award";
                Record(m, action, m.GetCompanyName(), delta, honor < 0);
            }
            else OpinionEngine.Touch();
        }

        internal static void EmbargoNews(mainScript m, string localizedMessage)
        {
            if (OpinionEngine.CanWrite(m))
                OpinionEngine.Pulse(m, "compute.embargo", m.GetCompanyName(), localizedMessage, -12, -8);
        }

        internal static void StartupAction(mainScript m, int type, int action)
        {
            if (!Enabled || !OpinionEngine.CanWrite(m)) return;
            string key;
            int delta;
            if (type == 8)
            {
                if (action == 2) return;
                key = "startup.outreach"; delta = action == 0 ? 2 : 3;
                Adjust(ReputationAxis.Community, delta);
            }
            else if (type == 9)
            {
                if (action == 2) return;
                key = "startup.press"; delta = action == 0 ? 3 : 1;
                Adjust(ReputationAxis.Community, delta);
            }
            else if (type == 10)
            {
                key = action == 1 ? "startup.cuts" : "startup.replace";
                delta = action == 0 ? 6 : action == 1 ? -5 : 2;
                Adjust(ReputationAxis.Craft, delta);
                Adjust(ReputationAxis.Fairness, action == 1 ? -3 : 1);
            }
            else if (type == 11)
            {
                key = "startup.retail"; delta = action == 0 ? 3 : action == 1 ? -1 : 1;
                Adjust(ReputationAxis.Fairness, delta);
            }
            else return;
            Record(m, key, m.GetCompanyName(), delta, false);
        }
    }
}