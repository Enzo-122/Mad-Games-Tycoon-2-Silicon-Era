using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    public static partial class EarlyAccessEngine
    {
        internal static List<EarlyAccessRecord> RecentRecords()
        {
            var records = new List<EarlyAccessRecord>(WorldState.EarlyAccess.Values);
            records.Sort(delegate(EarlyAccessRecord a, EarlyAccessRecord b)
            {
                int order = CompareRecords(a, b);
                return order != 0 ? order : b.GameId.CompareTo(a.GameId);
            });
            return records;
        }

        private static int CompareRecords(EarlyAccessRecord a, EarlyAccessRecord b)
        {
            if (a.Status == EarlyAccessStatus.Active && b.Status != EarlyAccessStatus.Active) return -1;
            if (b.Status == EarlyAccessStatus.Active && a.Status != EarlyAccessStatus.Active) return 1;
            return Math.Max(b.Started, b.Closed).CompareTo(Math.Max(a.Started, a.Closed));
        }

        internal static void Write(StringBuilder sb)
        {
            if (WorldState.EarlyAccessRugpullUntil > 0)
                sb.AppendLine("V2EA\tC\t" + WorldState.EarlyAccessRugpullUntil.ToString(Invariant));
            foreach (var record in RecentRecords())
            {
                string encodedName = Convert.ToBase64String(Encoding.UTF8.GetBytes(record.Name ?? ""));
                sb.AppendLine(string.Format(Invariant,
                    "V2EA\tP\t{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}\t{13}\t{14}\t{15}\t{16}\t{17}\t{18}\t{19}\t{20}\t{21}",
                    record.GameId, encodedName, (int)record.Price, (int)record.Status, record.Started, record.LastWeek,
                    record.Closed, record.Weeks, record.UpdatedWeeks, record.Stalled, record.PeakStalled, record.UnitPrice,
                    record.ExpectedScore, record.LastUnits, record.Units, record.Revenue, record.Refunds,
                    record.OffsetRemaining, record.LastProgress.ToString("R", Invariant),
                    record.FirstMarketWeek, record.LastMarketWeek, record.BonusPercent));

            }
        }

        internal static bool Read(string[] row)
        {
            if (row == null || row.Length == 0 || row[0] != "V2EA") return false;
            if (row.Length < 3) return true;
            switch (row[1])
            {
                case "C":
                    int until;
                    if (Number(row[2], out until) && until >= 0 && until <= 1000000)
                        WorldState.EarlyAccessRugpullUntil = until;
                    break;
                case "P":
                    EarlyAccessRecord record = ReadProject(row);
                    if (record != null) WorldState.EarlyAccess[record.GameId] = record;
                    break;
            }
            return true;
        }

        private static EarlyAccessRecord ReadProject(string[] row)
        {
            if (row.Length < 24) return null;
            int price, status;
            var record = new EarlyAccessRecord();
            if (!Number(row[2], out record.GameId) || record.GameId < 0 ||
                !Number(row[4], out price) || price < 0 || price >= PricePercent.Length ||
                !Number(row[5], out status) || status < 0 || status > (int)EarlyAccessStatus.Abandoned ||
                !Number(row[6], out record.Started) || record.Started < 0 || record.Started > 1000000 ||
                !Number(row[7], out record.LastWeek) || record.LastWeek < record.Started || record.LastWeek > 1000000 ||
                !Number(row[8], out record.Closed) || record.Closed < 0 || record.Closed > 1000000 ||
                !Number(row[9], out record.Weeks) || record.Weeks < 0 || record.Weeks > 1000000 ||
                !Number(row[10], out record.UpdatedWeeks) || record.UpdatedWeeks < 0 || record.UpdatedWeeks > record.Weeks ||
                !Number(row[11], out record.Stalled) || record.Stalled < 0 || record.Stalled > record.Weeks ||
                !Number(row[12], out record.PeakStalled) || record.PeakStalled < record.Stalled || record.PeakStalled > record.Weeks ||
                !Number(row[13], out record.UnitPrice) || record.UnitPrice < 1 || record.UnitPrice > MaximumUnitPrice ||
                !Number(row[14], out record.ExpectedScore) || record.ExpectedScore < 0 || record.ExpectedScore > 100 ||
                !Number(row[15], out record.LastUnits) || record.LastUnits < 0 || record.LastUnits > MaximumWeeklyUnits ||
                !Number(row[16], out record.Units) || record.Units < 0 || record.Units > MaximumLifetimeUnits ||
                !Number(row[17], out record.Revenue) || record.Revenue != record.Units * record.UnitPrice ||
                !Number(row[18], out record.Refunds) || record.Refunds < 0 || record.Refunds > record.Revenue ||
                !Number(row[19], out record.OffsetRemaining) || record.OffsetRemaining < 0 || record.OffsetRemaining > record.Units ||
                !float.TryParse(row[20], NumberStyles.Float, Invariant, out record.LastProgress) ||
                float.IsNaN(record.LastProgress) || record.LastProgress < 0f || record.LastProgress > 100f ||
                !Number(row[21], out record.FirstMarketWeek) || record.FirstMarketWeek < -1 || record.FirstMarketWeek > 1 ||
                !Number(row[22], out record.LastMarketWeek) || record.LastMarketWeek < record.FirstMarketWeek ||
                !Number(row[23], out record.BonusPercent) || record.BonusPercent < 0 || record.BonusPercent > 18) return null;

            try { record.Name = Encoding.UTF8.GetString(Convert.FromBase64String(row[3])); }
            catch (FormatException) { return null; }
            record.Price = (EarlyAccessPrice)price;
            record.Status = (EarlyAccessStatus)status;
            return record;
        }

        private static bool Number(string value, out int result)
        {
            return int.TryParse(value, NumberStyles.Integer, Invariant, out result);
        }

        private static bool Number(string value, out long result)
        {
            return long.TryParse(value, NumberStyles.Integer, Invariant, out result);
        }
    }
}


