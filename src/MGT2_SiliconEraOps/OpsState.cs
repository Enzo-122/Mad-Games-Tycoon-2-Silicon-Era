using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;

namespace Mgt2SiliconEraOps
{
    public enum SubsidiaryMode
    {
        FullOps = 0,
        LiveSupportAndIp = 1,
        AutonomousStudio = 2,
        Passive = 3,
        CoDevSupport = 4
    }

    public sealed class SubsidiaryPolicy
    {
        public int PublisherId;
        public SubsidiaryMode Mode = SubsidiaryMode.FullOps;
        public int PatchCooldown;
        public int IpCooldown;
        public int PatchesShipped;
        public int BugsFixedTotal;
        public int IpPointsGained;
        public int ProjectsGreenlit;
        public int CoDevPaidWeek = -1;
        public int CoDevReleaseWeek = -1;
    }

    public sealed class CrowdfundingCampaign
    {
        public int GameId;
        public string GameName = "";
        public int GenreId;
        public long SafeGoal;
        public long TargetGoal;
        public long RaisedAmount;
        public int WeeksTotal = 4;
        public int WeeksLeft = 4;
        public int RequiredReview;
        public float GoalRatio;
        public float IpClout;
        public string IpTierLabel = "";
        public int InitialSuccessChancePct;
        public bool IsExistingIp;
        public float InitialHype;
        public float CumulativeHypeChange;
        public float FundingRoll = -1f;
        public bool Finished;
        public bool Funded;
        public bool OverpromiseBacklashTriggered;
        public bool LaunchEvaluated;
        public string OutcomeSummary = "";
    }

    internal static class OpsState
    {
        internal static readonly Dictionary<int, SubsidiaryPolicy> Policies = new Dictionary<int, SubsidiaryPolicy>();
        internal static readonly Dictionary<int, CrowdfundingCampaign> Campaigns = new Dictionary<int, CrowdfundingCampaign>();
        internal static readonly List<string> ActivityLog = new List<string>();
        internal static readonly Dictionary<int, StrategicShareholder> Shareholders = new Dictionary<int, StrategicShareholder>();
        internal static readonly HashSet<int> FormerOrCurrentInvestors = new HashSet<int>();
        internal static readonly HashSet<int> StrategicLaunches = new HashSet<int>();
        internal static decimal StrategicCapital;
        internal static int CurrentSlot = -1;

        private const int MaxLogEntries = 30;

        internal static void Reset()
        {
            CrowdfundingEngine.ResetGameIndex();
            LaunchCalendar.Reset();
            LicensedIp.Reset();
            ParentAffiliationEngine.Reset();
            Policies.Clear();
            Campaigns.Clear();
            ActivityLog.Clear();
            Shareholders.Clear();
            FormerOrCurrentInvestors.Clear();
            StrategicLaunches.Clear();
            DigitalStorefront.Reset();
            CreatorEcosystem.Reset();
            StrategicCapital = 0m;
            CurrentSlot = -1;
            CoDevSupportEngine.InvalidateRoster();
        }

        internal static SubsidiaryPolicy GetOrCreatePolicy(int publisherId)
        {
            SubsidiaryPolicy p;
            if (!Policies.TryGetValue(publisherId, out p))
            {
                p = new SubsidiaryPolicy
                {
                    PublisherId = publisherId,
                    Mode = SubsidiaryMode.FullOps,
                    PatchCooldown = 2 + (Math.Abs(publisherId) % 3),
                    IpCooldown = 4 + (Math.Abs(publisherId) % 4)
                };
                Policies[publisherId] = p;
            }
            return p;
        }

        internal static void AddLog(string entry)
        {
            if (string.IsNullOrEmpty(entry)) return;
            ActivityLog.Insert(0, entry);
            if (ActivityLog.Count > MaxLogEntries)
                ActivityLog.RemoveRange(MaxLogEntries, ActivityLog.Count - MaxLogEntries);
        }

        private static string GetSaveFilePath(int slot)
        {
            string dir = Path.Combine(Paths.ConfigPath, "SiliconEraOps_Saves");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "slot_" + slot + ".tsv");
        }

        private static string Esc(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
        }

        private static void BoundHistory()
        {
            if (ActivityLog.Count > MaxLogEntries) ActivityLog.RemoveRange(MaxLogEntries, ActivityLog.Count - MaxLogEntries);
        }

        internal static void SaveSlot(int slot)
        {
            try
            {
                BoundHistory();
                CurrentSlot = slot;
                var sb = new StringBuilder();
                sb.AppendLine("VER\t3");
                DigitalStorefront.Write(sb);
                CreatorEcosystem.Write(sb);
                foreach (var kv in Policies)
                {
                    var p = kv.Value;
                    sb.Append("SUB\t")
                      .Append(p.PublisherId).Append('\t')
                      .Append((int)p.Mode).Append('\t')
                      .Append(p.PatchCooldown).Append('\t')
                      .Append(p.IpCooldown).Append('\t')
                      .Append(p.PatchesShipped).Append('\t')
                      .Append(p.BugsFixedTotal).Append('\t')
                      .Append(p.IpPointsGained).Append('\t')
                      .Append(p.ProjectsGreenlit).Append('\t')
                      .Append(p.CoDevPaidWeek).Append('\t')
                      .Append(p.CoDevReleaseWeek).AppendLine();
                }
                foreach (var kv in Campaigns)
                {
                    var c = kv.Value;
                    sb.Append("CF\t")
                      .Append(c.GameId).Append('\t')
                      .Append(Esc(c.GameName)).Append('\t')
                      .Append(c.GenreId).Append('\t')
                      .Append(c.SafeGoal).Append('\t')
                      .Append(c.TargetGoal).Append('\t')
                      .Append(c.RaisedAmount).Append('\t')
                      .Append(c.WeeksTotal).Append('\t')
                      .Append(c.WeeksLeft).Append('\t')
                      .Append(c.RequiredReview).Append('\t')
                      .Append(c.GoalRatio.ToString("R", CultureInfo.InvariantCulture)).Append('\t')
                      .Append(c.Finished ? 1 : 0).Append('\t')
                      .Append(c.Funded ? 1 : 0).Append('\t')
                      .Append(c.OverpromiseBacklashTriggered ? 1 : 0).Append('\t')
                      .Append(c.LaunchEvaluated ? 1 : 0).Append('\t')
                      .Append(Esc(c.OutcomeSummary)).Append('	')
                      .Append(c.IpClout.ToString("R", CultureInfo.InvariantCulture)).Append('	')
                      .Append(Esc(c.IpTierLabel)).Append('	')
                      .Append(c.InitialSuccessChancePct).Append('	')
                      .Append(c.IsExistingIp ? 1 : 0).Append('	')
                      .Append(c.InitialHype.ToString("R", CultureInfo.InvariantCulture)).Append('	')
                      .Append(c.CumulativeHypeChange.ToString("R", CultureInfo.InvariantCulture)).Append('	')
                      .Append(c.FundingRoll.ToString("R", CultureInfo.InvariantCulture)).AppendLine();
                }
                for (int i = 0; i < ActivityLog.Count; i++)
                {
                    sb.Append("LOG\t").Append(Esc(ActivityLog[i])).AppendLine();
                }
                sb.Append("CAPITAL\t").Append(StrategicCapital.ToString(CultureInfo.InvariantCulture)).AppendLine();
                foreach (var shareholder in Shareholders.Values)
                {
                    sb.Append("EQUITY\t").Append(shareholder.PublisherId).Append('\t')
                      .Append(shareholder.Percent).Append('\t')
                      .Append(shareholder.NextSettlementWeek).Append('\t')
                      .Append(shareholder.BasisYear).Append('\t')
                      .Append(shareholder.CashBasis.ToString(CultureInfo.InvariantCulture)).Append('\t')
                      .Append(shareholder.OperatingBasis.ToString(CultureInfo.InvariantCulture)).AppendLine();
                }
                foreach (int gameId in StrategicLaunches)
                    sb.Append("EQUITYLAUNCH\t").Append(gameId).AppendLine();
                foreach (int publisherId in FormerOrCurrentInvestors)
                    sb.Append("EQUITYHISTORY\t").Append(publisherId).AppendLine();

                LaunchCalendar.Write(sb);
                LicensedIp.Write(sb);
                ParentAffiliationEngine.Write(sb);
                string path = GetSaveFilePath(slot);
                SiliconEra.UI.AtomicFile.WriteRows(path, sb);
            }
            catch (Exception ex)
            {
                if (SiliconEraOpsPlugin.Log != null)
                    SiliconEraOpsPlugin.Log.LogWarning("SaveSlot(" + slot + ") error: " + ex.Message);
            }
        }

        internal static void LoadSlot(int slot)
        {
            Reset();
            CurrentSlot = slot;
            try
            {
                string path = GetSaveFilePath(slot);
                if (!SiliconEra.UI.AtomicFile.TryRead(path, delegate(Stream file)
                {
                    Reset();
                    CurrentSlot = slot;
                    string[] lines = SiliconEra.UI.AtomicFile.ReadRows(file, 3, 2);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        if (string.IsNullOrEmpty(line)) continue;
                        string[] cols = line.Split('\t');
                        if (cols.Length < 2) continue;

                        if (cols[0] == "PENDINGRELEASE") { LaunchCalendar.Read(cols); continue; }
                        if (cols[0] == "LICENSEDIP") { LicensedIp.Read(cols); continue; }
                        if (cols[0] == "PARENT" || cols[0] == "PARENTLAUNCH") ParentAffiliationEngine.Read(cols);
                        else if (cols[0] == "STORE" || cols[0] == "STORELAUNCH") DigitalStorefront.Read(cols);
                        else if (cols[0] == "CREATOR" || cols[0] == "CREATORDEAL") CreatorEcosystem.Read(cols);
                        else if (cols[0] == "SUB" && cols.Length >= 9)
                        {
                            var p = new SubsidiaryPolicy();
                            int.TryParse(cols[1], out p.PublisherId);
                            int m;
                            if (int.TryParse(cols[2], out m) && Enum.IsDefined(typeof(SubsidiaryMode), m)) p.Mode = (SubsidiaryMode)m;
                            int.TryParse(cols[3], out p.PatchCooldown);
                            int.TryParse(cols[4], out p.IpCooldown);
                            int.TryParse(cols[5], out p.PatchesShipped);
                            int.TryParse(cols[6], out p.BugsFixedTotal);
                            int.TryParse(cols[7], out p.IpPointsGained);
                            int.TryParse(cols[8], out p.ProjectsGreenlit);
                            int paidWeek;
                            if (cols.Length > 9 && int.TryParse(cols[9], out paidWeek)) p.CoDevPaidWeek = paidWeek;
                            int releaseWeek;
                            if (cols.Length > 10 && int.TryParse(cols[10], out releaseWeek)) p.CoDevReleaseWeek = releaseWeek;
                            Policies[p.PublisherId] = p;
                        }
                        else if (cols[0] == "CF" && cols.Length >= 16)
                        {
                            var c = new CrowdfundingCampaign();
                            int.TryParse(cols[1], out c.GameId);
                            c.GameName = cols[2];
                            int.TryParse(cols[3], out c.GenreId);
                            long.TryParse(cols[4], out c.SafeGoal);
                            long.TryParse(cols[5], out c.TargetGoal);
                            long.TryParse(cols[6], out c.RaisedAmount);
                            int.TryParse(cols[7], out c.WeeksTotal);
                            int.TryParse(cols[8], out c.WeeksLeft);
                            int.TryParse(cols[9], out c.RequiredReview);
                            float.TryParse(cols[10], NumberStyles.Float, CultureInfo.InvariantCulture, out c.GoalRatio);
                            c.Finished = cols[11] == "1";
                            c.Funded = cols[12] == "1";
                            c.OverpromiseBacklashTriggered = cols[13] == "1";
                            c.LaunchEvaluated = cols[14] == "1";
                            c.OutcomeSummary = cols[15];
                            if (cols.Length >= 23)
                            {
                                float.TryParse(cols[16], NumberStyles.Float, CultureInfo.InvariantCulture, out c.IpClout);
                                c.IpTierLabel = cols[17];
                                int.TryParse(cols[18], out c.InitialSuccessChancePct);
                                c.IsExistingIp = cols[19] == "1";
                                float.TryParse(cols[20], NumberStyles.Float, CultureInfo.InvariantCulture, out c.InitialHype);
                                float.TryParse(cols[21], NumberStyles.Float, CultureInfo.InvariantCulture, out c.CumulativeHypeChange);
                                float roll;
                                if (float.TryParse(cols[22], NumberStyles.Float, CultureInfo.InvariantCulture, out roll)
                                    && roll >= 0f && roll <= 1f) c.FundingRoll = roll;
                            }
                            Campaigns[c.GameId] = c;
                        }
                        else if (cols[0] == "LOG" && cols.Length >= 2)
                        {
                            ActivityLog.Add(cols[1]);
                        }
                        else if (cols[0] == "CAPITAL")
                        {
                            decimal.TryParse(cols[1], NumberStyles.Number, CultureInfo.InvariantCulture, out StrategicCapital);
                        }
                        else if (cols[0] == "EQUITY" && cols.Length >= 7)
                        {
                            ReadShareholder(cols);
                        }
                        else if (cols[0] == "EQUITYLAUNCH")
                        {
                            int gameId;
                            if (int.TryParse(cols[1], out gameId) && gameId >= 0) StrategicLaunches.Add(gameId);
                        }
                        else if (cols[0] == "EQUITYHISTORY")
                        {
                            int publisherId;
                            if (int.TryParse(cols[1], out publisherId) && publisherId >= 0) FormerOrCurrentInvestors.Add(publisherId);
                        }
                    }
                    BoundHistory();
                }, delegate(string message) { if (SiliconEraOpsPlugin.Log != null) SiliconEraOpsPlugin.Log.LogWarning(message); }))
                { Reset(); CurrentSlot = slot; }
            }
            catch (Exception ex)
            {
                if (SiliconEraOpsPlugin.Log != null)
                    SiliconEraOpsPlugin.Log.LogWarning("LoadSlot(" + slot + ") error: " + ex.Message);
            }
        }

        private static void ReadShareholder(string[] cols)
        {
            var investor = new StrategicShareholder();
            if (!int.TryParse(cols[1], out investor.PublisherId) || investor.PublisherId < 0 ||
                !int.TryParse(cols[2], out investor.Percent) ||
                (investor.Percent != 5 && investor.Percent != 10 && investor.Percent != 15) ||
                !int.TryParse(cols[3], out investor.NextSettlementWeek) || investor.NextSettlementWeek < 0 ||
                !int.TryParse(cols[4], out investor.BasisYear) ||
                !decimal.TryParse(cols[5], NumberStyles.Number, CultureInfo.InvariantCulture, out investor.CashBasis) ||
                !decimal.TryParse(cols[6], NumberStyles.Number, CultureInfo.InvariantCulture, out investor.OperatingBasis) ||
                Shareholders.ContainsKey(investor.PublisherId) ||
                StrategicEquityEngine.GetTotalPercent() + investor.Percent > StrategicEquityEngine.MaxExternalPercent)
                return;
            Shareholders.Add(investor.PublisherId, investor);
            FormerOrCurrentInvestors.Add(investor.PublisherId);
        }
    }
}
