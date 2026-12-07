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
        Passive = 3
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
        internal static int CurrentSlot = -1;

        private const int MaxLogEntries = 30;

        internal static void Reset()
        {
            Policies.Clear();
            Campaigns.Clear();
            ActivityLog.Clear();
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

        internal static void SaveSlot(int slot)
        {
            try
            {
                CurrentSlot = slot;
                var sb = new StringBuilder();
                sb.AppendLine("VER\t1");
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
                      .Append(p.ProjectsGreenlit).AppendLine();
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
                      .Append(Esc(c.OutcomeSummary)).AppendLine();
                }
                for (int i = 0; i < ActivityLog.Count; i++)
                {
                    sb.Append("LOG\t").Append(Esc(ActivityLog[i])).AppendLine();
                }
                File.WriteAllText(GetSaveFilePath(slot), sb.ToString(), new UTF8Encoding(false));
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
                if (!File.Exists(path)) return;
                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrEmpty(line)) continue;
                    string[] cols = line.Split('\t');
                    if (cols.Length < 2) continue;

                    if (cols[0] == "SUB" && cols.Length >= 9)
                    {
                        var p = new SubsidiaryPolicy();
                        int.TryParse(cols[1], out p.PublisherId);
                        int m; int.TryParse(cols[2], out m); p.Mode = (SubsidiaryMode)m;
                        int.TryParse(cols[3], out p.PatchCooldown);
                        int.TryParse(cols[4], out p.IpCooldown);
                        int.TryParse(cols[5], out p.PatchesShipped);
                        int.TryParse(cols[6], out p.BugsFixedTotal);
                        int.TryParse(cols[7], out p.IpPointsGained);
                        int.TryParse(cols[8], out p.ProjectsGreenlit);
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
                        Campaigns[c.GameId] = c;
                    }
                    else if (cols[0] == "LOG" && cols.Length >= 2)
                    {
                        ActivityLog.Add(cols[1]);
                    }
                }
            }
            catch (Exception ex)
            {
                if (SiliconEraOpsPlugin.Log != null)
                    SiliconEraOpsPlugin.Log.LogWarning("LoadSlot(" + slot + ") error: " + ex.Message);
            }
        }
    }
}
