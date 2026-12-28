using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mgt2Industry;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    public static partial class AiExpansion
    {
        private const int Nvidia = 1, Amd = 2, PeakAdaptation = 72, AdaptationDelay = 16, OverlordWeeks = 24;
        private static readonly string[] SupplyLabels = { "开放供货", "限额配给", "全面断供" };
        private static readonly int[] ThrottlePenalty = { 0, 9, 5, 14 }, EmbargoPenalty = { 0, 16, 9, 24 };
        private static readonly float[] ThrottleDemand = { 1f, .86f, .90f, .82f }, EmbargoDemand = { 1f, .65f, .75f, .55f };
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static int strategy, target = -1, strain, embargoWeeks, marketWeek = -1, trainingWeek = -1;
        private static bool overlord;
        private static mainScript vendorWorld;
        private static publisherScript[] vendorRoster;
        private static readonly List<publisherScript> Vendors = new List<publisherScript>();
        private static int revision;
        private static mainScript Main { get { return SiliconEraWorldPlugin.GetMainCached(); } }
        private static string T(string key) { return NativeOptimizationWindow.TranslateForBridge(key); }
        private static int Week(mainScript m) { return (m.year - 1976) * 48 + (m.month - 1) * 4 + Math.Max(0, m.week - 1); }
        public static bool Overlord { get { return overlord; } }

        internal static void Reset()
        {
            strategy = strain = embargoWeeks = 0;
            target = marketWeek = trainingWeek = -1;
            overlord = false;
            vendorWorld = null;
            vendorRoster = null;
            Vendors.Clear();
            Models.Clear();
            Awards.Clear();
            revision++;
        }

        // Use the same active-subsidiary checks as the protected industry plugin.
        internal static int Ownership(mainScript m)
        {
            if (!m || m.arrayPublisherScripts == null) return 0;
            if (!ReferenceEquals(vendorWorld, m) || !ReferenceEquals(vendorRoster, m.arrayPublisherScripts))
            {
                Vendors.Clear();
                foreach (publisherScript p in m.arrayPublisherScripts)
                    if (p && Vendor(p) != 0) Vendors.Add(p);
                vendorWorld = m;
                vendorRoster = m.arrayPublisherScripts;
            }

            int mask = 0;
            foreach (publisherScript p in Vendors)
            {
                if (!p || p.mS_ != m || !p.isUnlocked || p.isPlayer || p.tf_geschlossen || !p.IsMyTochterfirma()) continue;
                mask |= Vendor(p);
                if (mask == (Nvidia | Amd)) break;
            }
            return mask;
        }

        private static int Vendor(publisherScript p)
        {
            return string.Equals(p.name_EN, "Nvidia", StringComparison.OrdinalIgnoreCase) ? Nvidia :
                string.Equals(p.name_EN, "AMD", StringComparison.OrdinalIgnoreCase) ? Amd : 0;
        }

        internal static bool Subsidiary(int ownership, string lab)
        {
            return (ownership & Nvidia) != 0 && lab == "NVIDIA Research";
        }

        internal static int Suppression(int ownership, int lab)
        {
            if (ownership == 0 || strategy == 0) return 0;
            int penalty = (strategy == 1 ? ThrottlePenalty : EmbargoPenalty)[ownership];
            if (strategy == 2 && target == lab) penalty += 6;
            return Mathf.RoundToInt(penalty * (1f - Adaptation()));
        }

        private static float Adaptation()
        {
            return .38f * Mathf.Clamp01((strain - AdaptationDelay) / (float)(PeakAdaptation - AdaptationDelay));
        }

        private static float SupplyFactor(int ownership)
        {
            return strategy == 0 ? 1f : (strategy == 1 ? ThrottleDemand : EmbargoDemand)[ownership];
        }

        public static float DemandFactor()
        {
            var m = Main;
            if (!OpinionEngine.CanWrite(m)) return 1f;
            var industry = AiEcosystemEngine.PlayerIndustry(m);
            return industry == null ? 1f : (strategy == 0 ? 1f : SupplyFactor(Ownership(m))) * (1f + OpenBoost(industry.ai));
        }

        public static int UiRevision()
        {
            var m = Main;
            return unchecked((revision * 31 + Ownership(m)) * 31 + (OpinionEngine.CanWrite(m) ? 1 : 0));
        }

        public static string Context(mainScript m)
        {
            int ownership = Ownership(m);
            if (ownership == 0 || strategy == 0) return "";
            string result = string.Format(T("算力政策：{0}。替代芯片已抵消 {1:P0} 的压制。"), T(SupplyLabels[strategy]), Adaptation());
            if (strategy == 2 && target >= 0)
            {
                string name = AiEcosystemEngine.EmbargoLabName(target, m.year, ownership);
                if (name != null) result += " " + string.Format(T("定向重点断供：{0}。"), name);
            }
            return result;
        }

        public static string[] SupplyStatus()
        {
            var m = Main;
            int ownership = Ownership(m);
            if (ownership == 0) return new[] { T("收购并控股 Nvidia 或 AMD 后，即可调整全球算力供货。") };
            return new[] {
                strategy.ToString(Inv), OpinionEngine.CanWrite(m) ? "1" : "0", target.ToString(Inv),
                string.Format(T("竞争实验室 −{0} 分 · 外销需求 {1:P0} · 替代芯片抵消 {2:P0}"), Suppression(ownership, -2), SupplyFactor(ownership), Adaptation()),
                Context(m)
            };
        }

        public static string[][] SupplyTargets()
        {
            var m = Main;
            return !m ? new string[0][] : AiEcosystemEngine.EmbargoTargets(m.year, Ownership(m));
        }

        public static string SetSupply(int next, int lab)
        {
            var m = Main;
            if (!OpinionEngine.CanWrite(m)) return T("当前仅可查看。");
            int ownership = Ownership(m);
            if (ownership == 0) return T("收购并控股 Nvidia 或 AMD 后，即可调整全球算力供货。");
            if (next < 0 || next >= SupplyLabels.Length || lab < -1 ||
                (lab >= 0 && (next != 2 || AiEcosystemEngine.EmbargoLabName(lab, m.year, ownership) == null)))
                return T("请选择有效的供货策略和竞争实验室。");
            if (strategy == next && target == lab) return "";
            strategy = next;
            target = lab;
            if (next != 2) embargoWeeks = 0;
            revision++;
            return T("算力供货策略已更新。");
        }

        internal static void AfterMarket(mainScript m, int week)
        {
            if (!OpinionEngine.CanWrite(m) || week <= marketWeek) return;
            marketWeek = week;
            int ownership = Ownership(m);
            if (ownership == 0)
            {
                strategy = 0;
                target = -1;
                embargoWeeks = 0;
            }
            if (strategy == 0)
            {
                if (week % 2 == 0 && strain > 0) strain--;
            }
            else
            {
                strain = Math.Min(PeakAdaptation, strain + 1);
                if (strategy == 1 && week % 4 == 0)
                    StudioReputationEngine.AiConduct(m, -1, 0, 0, 0, T("算力卡限额配给引发客户不满。"));
                if (strategy == 2)
                {
                    embargoWeeks = Math.Min(OverlordWeeks, embargoWeeks + 1);
                    if (embargoWeeks == 1 || week % 8 == 0)
                    {
                        string message = T("全球算力断供引来反垄断审视。");
                        StudioReputationEngine.AiConduct(m, -3, -2, 0, 0, message);
                        StudioReputationEngine.EmbargoNews(m, message);
                    }
                    if (embargoWeeks == OverlordWeeks) overlord = true;
                }
            }
            revision++;
        }
    }
}
