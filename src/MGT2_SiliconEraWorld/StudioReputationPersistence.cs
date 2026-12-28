using System;
using System.Globalization;
using System.Text;

namespace Mgt2SiliconEraWorld
{
    internal static partial class StudioReputationEngine
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        internal static void Write(StringBuilder buffer)
        {
            buffer.Append("V23REP");
            foreach (int value in Scores) Number(buffer, value);
            Number(buffer, _lastTick);
            Number(buffer, _nextThread);
            Number(buffer, _lastThread);
            Number(buffer, _highStreak);
            Number(buffer, _eaScar);
            Number(buffer, _lastRoyalty);
            Number(buffer, _storeWeek);
            Number(buffer, _storeRate);
            Number(buffer, _storeStreak);
            Number(buffer, _pendingThread ? 1 : 0);
            Number(buffer, _lastOpenLicense);
            buffer.AppendLine();
            foreach (ReputationMemory memory in Memories)
            {
                buffer.Append("V23REPM");
                Number(buffer, memory.Week);
                Number(buffer, memory.Change);
                buffer.Append('\t').Append(memory.Action).Append('\t').Append(Pack(memory.Subject)).AppendLine();
            }
            foreach (var pair in Launches)
            {
                buffer.Append("V23REPL");
                Number(buffer, pair.Key);
                Number(buffer, pair.Value.Week);
                Number(buffer, pair.Value.Conversion);
                buffer.AppendLine();
            }
        }

        private static void Number(StringBuilder buffer, int value)
        {
            buffer.Append('\t').Append(value.ToString(Invariant));
        }

        internal static bool Read(string[] row)
        {
            if (row == null || row.Length == 0) return false;
            switch (row[0])
            {
                case "V23REP":
                    int[] fields = new int[16];
                    if (row.Length < fields.Length + 1) return true;
                    for (int i = 0; i < fields.Length; i++)
                        if (!int.TryParse(row[i + 1], NumberStyles.Integer, Invariant, out fields[i])) return true;
                    for (int i = 0; i < Scores.Length; i++) Scores[i] = Clamp(fields[i], 0, 100);
                    _lastTick = Clamp(fields[6], -1, int.MaxValue);
                    _nextThread = Clamp(fields[7], -1, int.MaxValue);
                    _lastThread = Clamp(fields[8], -1, int.MaxValue);
                    _highStreak = Clamp(fields[9], 0, 2);
                    _eaScar = Clamp(fields[10], 0, 25);
                    _lastRoyalty = Clamp(fields[11], -1, int.MaxValue);
                    _storeWeek = Clamp(fields[12], -1, int.MaxValue);
                    _storeRate = Clamp(fields[13], 0, 30);
                    _storeStreak = Clamp(fields[14], 0, 1000000);
                    _pendingThread = fields[15] == 1;
                    int lastLicense;
                    if (row.Length > 17 && ReadNumber(row[17], out lastLicense))
                        _lastOpenLicense = Math.Max(-1, lastLicense);
                    return true;
                case "V23REPM":
                    int week, change;
                    if (row.Length >= 5 && Memories.Count < MemoryLimit && ReadNumber(row[1], out week) && week >= 0 &&
                        ReadNumber(row[2], out change) && change >= -1 && change <= 1 && MemoryVerb(row[3], false) != null)
                    {
                        Memories.Add(new ReputationMemory { Week = week, Change = change, Action = row[3], Subject = LimitSubject(Unpack(row[4])) });
                    }
                    return true;
                case "V23REPL":
                    int gameId, releaseWeek, conversion;
                    if (row.Length >= 4 && ReadNumber(row[1], out gameId) && gameId >= 0 &&
                        ReadNumber(row[2], out releaseWeek) && releaseWeek >= 0 &&
                        ReadNumber(row[3], out conversion) && conversion >= -8 && conversion <= 6)
                        Launches[gameId] = new Launch { Week = releaseWeek, Conversion = conversion };
                    return true;
                default:
                    return false;
            }
        }

        private static int Clamp(int value, int minimum, int maximum)
        {
            return Math.Max(minimum, Math.Min(maximum, value));
        }

        private static bool ReadNumber(string value, out int number)
        {
            return int.TryParse(value, NumberStyles.Integer, Invariant, out number);
        }

        private static string Pack(string text)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text ?? ""));
        }

        private static string Unpack(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(text)); }
            catch (FormatException) { return ""; }
        }
    }
}
