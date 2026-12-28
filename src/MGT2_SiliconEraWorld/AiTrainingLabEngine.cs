using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mgt2Industry;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // The room reference is a loan of idle staff, never a native task or a room type.
    public static class AiTrainingLabEngine
    {
        private sealed class Progress
        {
            internal float Carry, Contribution;
            internal int Weeks;
            internal bool Continuous;
        }
        private struct Team
        {
            internal int Staff;
            internal float Rate;
            internal string Status;
        }
        private struct Quote
        {
            internal int Units, Owned;
            internal long Energy, Rent;
            internal long Total { get { return Energy + Rent; } }
        }
        private static readonly Dictionary<string, Progress> Models =
            new Dictionary<string, Progress>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<string> Stale = new List<string>();
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static int roomId = -1, mode, settled = -1, revision;
        private static long lastCost;
        private static int lastUnits;
        private static bool downgraded;
        private static string T(string key) { return NativeOptimizationWindow.TranslateForBridge(key); }
        public static string Translate(string key) { return T(key); }
        private static mainScript Main { get { return SiliconEraWorldPlugin.GetMainCached(); } }

        internal static void Reset()
        {
            roomId = settled = -1;
            mode = lastUnits = 0;
            lastCost = 0;
            downgraded = false;
            Models.Clear();
            Stale.Clear();
            revision++;
        }
        private static bool Candidate(roomScript room)
        {
            return room && room.myID >= 0 && (room.typ == 2 || room.typ == 8);
        }
        private static roomScript Find(mainScript m, int id)
        {
            if (!m || id < 0 || m.arrayRoomScripts == null) return null;
            foreach (var room in m.arrayRoomScripts)
                if (Candidate(room) && room.myID == id) return room;
            return null;
        }
        private static float Scale(float staff)
        {
            if (staff <= 6f) return staff;
            float extra = staff - 6f;
            return 6f + .55f * (1f - Mathf.Exp(-extra)) + 1.8f * (Mathf.Sqrt(1f + extra / 2f) - 1f);
        }
        private static float Skill(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? 0f : Mathf.Clamp01(value * .01f);
        }
        private static float Rate(int staff, float expertise)
        {
            return Mathf.Min(.85f, (.45f * Scale(staff) + .95f * Scale(expertise)) / 10f);
        }
        private static Team Evaluate(mainScript m, roomScript room)
        {
            var team = new Team();
            if (!room) { team.Status = roomId < 0 ? "不指派房间" : "房间已拆除"; return team; }
            float expertise = 0f;
            if (m.arrayCharactersScripts != null)
                foreach (var person in m.arrayCharactersScripts)
                {
                    if (!person || person.mS_ != m || person.roomID != room.myID ||
                        person.picked || person.krank > 0) continue;
                    team.Staff++;
                    expertise += .5f * (Skill(person.s_programmieren) + Skill(person.s_technik));
                }
            // The suite extends IsReserved with HardwareBusiness.IsRoomUsedBySuite via its own postfix.
            if (room.pause) team.Status = "房间已暂停";
            else if (room.taskID != -1) team.Status = "原版任务进行中";
            else if (room.typ == 8 && HardwareDepartment.IsReserved(m, room.myID)) team.Status = "硬件研发占用中";
            else if (team.Staff == 0) team.Status = "无在岗员工";
            else { team.Status = "空闲可用"; team.Rate = Rate(team.Staff, expertise); }
            return team;
        }
        private static int Duration(int tier) { return tier == 3 ? 20 : tier == 2 ? 12 : 6; }
        private static int Units(int tier, int speed)
        {
            if (speed == 0) return 0;
            return speed == 1 ? (tier == 3 ? 36 : tier == 2 ? 16 : 6) : (tier == 3 ? 80 : tier == 2 ? 36 : 14);
        }
        private static float Extra(string name, float share, int speed)
        {
            float boost = Boost(speed);
            return Mathf.Min(2.3f, (1f + share + boost) * AiEcosystemEngine.TrainingMultiplier(name) - 1f);
        }
        private static float Boost(int speed) { return speed == 2 ? 1.35f : speed == 1 ? .65f : 0f; }
        private static bool Training(AiModel model)
        {
            return model != null && !model.retired && !string.IsNullOrEmpty(model.name) && model.researchWeeksLeft > 0;
        }
        private static int ActiveNextWeek(AiState a, int week)
        {
            int n = 0;
            foreach (var model in a.models)
                if (Training(model) || AiExpansion.Tuning(model, week + 1)) n++;
            return n;
        }
        // Round down spare capacity. No fractional unit can be billed twice to a contract.
        private static Quote Price(IndustryState state, int week, int speed, bool paidOnly, int previewTier)
        {
            AiState a = state.ai;
            var bill = new Quote();
            if (speed == 0 || a.operationsPaused) return bill;
            foreach (var model in a.models)
                if ((Training(model) && (!paidOnly || model.lastWeekTraining)) ||
                    AiExpansion.Tuning(model, paidOnly ? week : week + 1))
                    bill.Units += Units(model.sizeTier, speed);
            if (bill.Units == 0 && previewTier > 0) bill.Units = Units(previewTier, speed);
            float spare = a.ownedCompute - Mathf.Max(0f, a.lastWeekUsedCompute - a.lastWeekRentedCompute);
            bill.Owned = Math.Min(bill.Units, (int)Mathf.Clamp(spare, 0f, 15000f));
            float rent = state.cycle == null ? 1f : IndustryCycle.RentMultiplier(state.cycle, week);
            bill.Rent = AiBusiness.FullRentalCost(bill.Units - bill.Owned, rent);
            bill.Energy = bill.Owned * 210L + (speed == 2 ? bill.Units * 140L : 0L);
            if (StudioDifficulty.IsHardcore && speed == 2)
            {
                bill.Rent = (bill.Rent * 13L + 5L) / 10L;
                bill.Energy = (bill.Energy * 13L + 5L) / 10L;
            }
            return bill;
        }
        private static bool CanPay(mainScript m, IndustryState state, Quote q)
        {
            if (q.Units == 0) return true;
            AiState a = state.ai;
            var ledger = a.lastWeek;
            decimal spent = (decimal)a.totalCost + (state.gpu == null ? 0L : state.gpu.totalCost)
                + (state.seasons == null ? 0L : state.seasons.totalCost);
            return ledger != null && q.Total > 0 && m.money >= q.Total && spent + q.Total <= long.MaxValue &&
                ledger.trainingCompute + q.Units <= 2880f && a.lastWeekUsedCompute + q.Units <= 15058f &&
                ledger.ownedUsed + q.Owned <= ledger.onlineCapacity + .001f &&
                a.lastWeekCost <= long.MaxValue - q.Total && ledger.rent <= 100000000000L - q.Rent &&
                ledger.energy <= 100000000000L - q.Energy;
        }
        private static void Pay(mainScript main, AiState a, Quote q)
        {
            if (q.Units == 0) return;
            main.Pay(q.Total, 11);
            // Book the extra cluster on the shared ledger, never overwrite the native per-model receipt.
            a.lastWeekCost += q.Total;
            a.totalCost += q.Total;
            a.lastWeekUsedCompute += q.Units;
            a.lastWeekRentedCompute += q.Units - q.Owned;
            a.lastWeek.ownedUsed += q.Owned;
            a.lastWeek.trainingCompute += q.Units;
            a.lastWeek.energy += q.Energy;
            a.lastWeek.rent += q.Rent;
        }
        internal static void AfterLedger(mainScript m, IndustryState state, int week)
        {
            if (!OpinionEngine.CanWrite(m) || m.year < 2015 || week <= settled || state == null ||
                state != AiEcosystemEngine.PlayerIndustry(m)) return;
            AiState a = state.ai;
            if (a == null || !a.hasTicked || a.lastTickWeek != week || a.models == null) return;
            settled = week;
            lastCost = lastUnits = 0;
            revision++;
            if (a.operationsPaused || a.lastWeek == null) return;
            int n = 0;
            foreach (var model in a.models)
                if ((model != null && !model.retired && model.lastWeekTraining && !string.IsNullOrEmpty(model.name)) ||
                    AiExpansion.Tuning(model, week)) n++;
            Team team = Evaluate(m, Find(m, roomId));
            float share = team.Rate / Math.Max(1, n);
            Quote bill = Price(state, week, mode, true, 0);
            int requested = mode;
            while (mode > 0 && !CanPay(m, state, bill))
                bill = Price(state, week, --mode, true, 0);
            Pay(m, a, bill);
            lastUnits = bill.Units;
            lastCost = bill.Total;
            if (requested != mode)
            {
                downgraded = true;
                WorldAlertHud.ShowToast(T("AI 算法训练室"), T("资金或容量不足，集群已自动降档。"), 0, 1);
            }
            Stale.Clear();
            foreach (string id in Models.Keys) Stale.Add(id);
            foreach (var model in a.models)
            {
                if (model == null || model.retired || string.IsNullOrEmpty(model.name)) continue;
                if (Training(model)) Stale.Remove(model.name);
                if (!model.lastWeekTraining) continue; // Original training did not settle. No free progress.
                Progress p;
                if (!Models.TryGetValue(model.name, out p))
                {
                    p = new Progress();
                    p.Continuous = model.researchWeeksLeft == Duration(model.sizeTier) - 1;
                    Models[model.name] = p;
                }
                p.Weeks++;
                p.Continuous &= share > 0f;
                p.Contribution += share;
                if (model.researchWeeksLeft > 0)
                {
                    p.Carry += Extra(model.name, share, mode);
                    int additional = (int)Math.Floor(p.Carry + .000001f);
                    p.Carry = Math.Max(0f, p.Carry - additional);
                    model.researchWeeksLeft = Math.Max(0, model.researchWeeksLeft - additional);
                }
                if (model.researchWeeksLeft > 0) continue;
                Models.Remove(model.name);
                float old = model.quality;
                if (p.Continuous && p.Weeks > 0 && old < .98f)
                    model.quality = Mathf.Min(.98f, old + .02f + .04f * Mathf.Clamp01(p.Contribution / p.Weeks / .85f));
                WorldAlertHud.ShowToast(T("模型训练完成"),
                    string.Format(T("{0} · 团队调优 +{1:0.00}"), model.name, model.quality - old), 0, 0);
            }
            foreach (string id in Stale) Models.Remove(id);
            Stale.Clear();
            AiExpansion.AdvanceTraining(m, a, week, share, Boost(mode));
        }

        // Slot-local rows. Old saves default to an unassigned room and normal clock.
        internal static void Write(StringBuilder b)
        {
            b.Append("V23LAB\tS\t").Append(roomId).Append('\t').Append(mode).Append('\t').Append(settled)
                .Append('\t').Append(lastUnits).Append('\t').Append(lastCost).Append('\t').Append(downgraded ? 1 : 0).Append('\n');
            foreach (var pair in Models)
            {
                var p = pair.Value;
                b.Append("V23LAB\tP\t").Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(pair.Key)))
                    .Append('\t').Append(p.Carry.ToString("R", Inv)).Append('\t').Append(p.Contribution.ToString("R", Inv))
                    .Append('\t').Append(p.Weeks).Append('\t').Append(p.Continuous ? 1 : 0).Append('\n');
            }
        }
        internal static bool Read(string[] c)
        {
            if (c.Length < 2 || c[0] != "V23LAB") return false;
            int id, level, week, units, weeks;
            long cost;
            float carry, contribution;
            if (c[1] == "S" && c.Length == 8 && int.TryParse(c[2], out id) && id >= -1 &&
                int.TryParse(c[3], out level) && level >= 0 && level <= 2 && int.TryParse(c[4], out week) &&
                week >= -1 && week < 500000 && int.TryParse(c[5], out units) && units >= 0 && units <= 2880 &&
                long.TryParse(c[6], out cost) && cost >= 0)
            {
                roomId = id; mode = level; settled = week;
                lastUnits = units; lastCost = cost; downgraded = c[7] == "1";
            }
            if (c[1] == "P" && c.Length == 7 && c[2].Length <= 1024 && Models.Count < 64 &&
                float.TryParse(c[3], NumberStyles.Float, Inv, out carry) && carry >= 0 && carry < 1 &&
                float.TryParse(c[4], NumberStyles.Float, Inv, out contribution) && contribution >= 0 &&
                int.TryParse(c[5], out weeks) && weeks > 0 && weeks <= 20 && contribution <= weeks)
            {
                try
                {
                    string name = Encoding.UTF8.GetString(Convert.FromBase64String(c[2]));
                    if (!string.IsNullOrEmpty(name)) Models[name] = new Progress { Carry = carry, Contribution = contribution,
                        Weeks = weeks, Continuous = c[6] == "1" };
                }
                catch (FormatException) { /* Ignore just the malformed optional progress record. */ }
            }
            revision++;
            return true;
        }
        public static int UiRevision()
        {
            var m = Main;
            int key = revision;
            if (!m || m.arrayRoomScripts == null) return key;
            unchecked
            {
                foreach (var room in m.arrayRoomScripts)
                {
                    if (!Candidate(room)) continue;
                    Team t = Evaluate(m, room);
                    key = key * 31 + room.myID * 13 + room.typ;
                    key = key * 31 + t.Staff * 23 + t.Status.GetHashCode();
                    key = key * 31 + (int)(t.Rate * 10000);
                }
                return key * 31 + (OpinionEngine.CanWrite(m) ? 1 : 0);
            }
        }
        public static string Configure(int id, int speed)
        {
            var m = Main;
            if (!OpinionEngine.CanWrite(m) || m.year < 2015 || AiEcosystemEngine.PlayerIndustry(m) == null)
                return T("当前仅可查看。");
            if (speed < 0 || speed > 2 || id < -1 || (id != roomId && id >= 0 && !Find(m, id)))
                return T("房间已拆除");
            roomId = id;
            mode = speed;
            downgraded = false;
            revision++;
            return T("训练设置已保存，下次周结算生效。");
        }
        public static string[][] Rooms()
        {
            var rows = new List<string[]>();
            rows.Add(new[] { "-1", T("不指派房间") });
            var m = Main;
            if (m && m.arrayRoomScripts != null)
                foreach (var room in m.arrayRoomScripts)
                {
                    if (!Candidate(room)) continue;
                    Team team = Evaluate(m, room);
                    rows.Add(new[] { room.myID.ToString(Inv), string.Format(T("{0} #{1} · {2} 人 · {3}"),
                        T(room.typ == 8 ? "硬件工程部" : "科研部"), room.myID, team.Staff, T(team.Status)) });
                }
            return rows.ToArray();
        }
        public static string[] LabOverview(int tier, int architecture)
        {
            var m = Main;
            var state = AiEcosystemEngine.PlayerIndustry(m);
            if (state == null || state.ai == null || state.ai.models == null) return null;
            var a = state.ai;
            int week = (m.year - 1976) * 48 + (m.month - 1) * 4 + Math.Max(0, m.week - 1);
            int n = ActiveNextWeek(a, week);
            var team = Evaluate(m, Find(m, roomId));
            var bill = Price(state, week, mode, false, n == 0 ? tier : 0);
            float speed = 1f + team.Rate / Math.Max(1, n) + (mode == 2 ? 1.35f : mode == 1 ? .65f : 0f);
            bool allSpecialist = n == 0 ? architecture != 0 : true;
            bool hasSpecialist = false;
            foreach (var model in a.models)
                if (Training(model) || AiExpansion.Tuning(model, week + 1))
                {
                    if (AiEcosystemEngine.ModelArchitecture(model.name) > 0) hasSpecialist = true;
                    else allSpecialist = false;
                }
            string rate = a.operationsPaused ? T("训练暂停") :
                (Math.Min(3.3f, speed * (allSpecialist ? 1.15f : 1f))).ToString("0.00") + "×";
            if (!a.operationsPaused && !allSpecialist && hasSpecialist)
                rate += "–" + Math.Min(3.3f, speed * 1.15f).ToString("0.00") + "×";
            return new[] { roomId.ToString(Inv), mode.ToString(Inv), OpinionEngine.CanWrite(m) ? "1" : "0",
                string.Format(T("{0} · {1} · 倍率 {2} · 额外算力 {3}（自有 {4}） · 约 ${5:N0}/周"),
                    T(n == 0 ? "立项预估" : "在训合计"), T(team.Status), rate, bill.Units, bill.Owned, bill.Total),
                string.Format(T("上周加速 · 算力 {0} · 支出 ${1:N0}"), lastUnits, lastCost),
                downgraded ? T("资金或容量不足，集群已自动降档。") : "" };
        }
        public static float[] ModelProgress(string name)
        {
            var m = Main;
            var state = AiEcosystemEngine.PlayerIndustry(m);
            if (state == null || state.ai == null || string.IsNullOrEmpty(name)) return null;
            var a = state.ai;
            foreach (var model in a.models)
            {
                if (!Training(model) || model.name != name) continue;
                Progress p;
                float carry = Models.TryGetValue(name, out p) ? p.Carry : 0f;
                int week = (m.year - 1976) * 48 + (m.month - 1) * 4 + Math.Max(0, m.week - 1);
                float speed = 1f + Extra(name, Evaluate(m, Find(m, roomId)).Rate / Math.Max(1, ActiveNextWeek(a, week)), mode);
                float remaining = model.researchWeeksLeft - carry;
                return new[] { Mathf.Clamp01(1f - remaining / Duration(model.sizeTier)), a.operationsPaused ? 0f : speed,
                    a.operationsPaused ? 0 : Mathf.Max(1, Mathf.CeilToInt(remaining / speed - .000001f)) };
            }
            return null;
        }
    }
}