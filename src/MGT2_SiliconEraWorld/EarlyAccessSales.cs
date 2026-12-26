using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    public static partial class EarlyAccessEngine
    {
        internal static bool SalesInstalled { get; private set; }

        internal static bool InsertSales(List<CodeInstruction> code)
        {
            SalesInstalled = false;
            var round = AccessTools.Method(typeof(Mathf), "RoundToInt", new[] { typeof(float) });
            var addFans = AccessTools.Method(typeof(gameScript), "AddFans", new[] { typeof(int) });
            int insertion = -1;
            for (int i = 0; i + 8 < code.Count; i++)
            {
                if (code[i].opcode != OpCodes.Ldloc_1 || code[i + 1].opcode != OpCodes.Call ||
                    !Equals(code[i + 1].operand, round) || !StoreLocal(code[i + 2]) ||
                    !LoadLocal(code[i + 3]) || LocalIndex(code[i + 2]) != LocalIndex(code[i + 3]) ||
                    code[i + 4].opcode != OpCodes.Ldc_I4_0 ||
                    (code[i + 5].opcode != OpCodes.Bge && code[i + 5].opcode != OpCodes.Bge_S) ||
                    code[i + 6].opcode != OpCodes.Ldc_I4_0 || !StoreLocal(code[i + 7]) ||
                    LocalIndex(code[i + 2]) != LocalIndex(code[i + 7])) continue;
                int nearby = Math.Min(i + 50, code.Count);
                for (int j = i + 8; j < nearby; j++)
                {
                    if (code[j].opcode != OpCodes.Call || !Equals(code[j].operand, addFans)) continue;
                    if (insertion >= 0) return false;
                    insertion = i + 1;
                    break;
                }
            }
            if (insertion < 0) return false;

            // The native value is now past platform reach and Game Pass, before channel splits.
            var game = new CodeInstruction(OpCodes.Ldarg_0);
            game.labels.AddRange(code[insertion].labels);
            code[insertion].labels.Clear();
            code.Insert(insertion, game);
            code.Insert(insertion + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EarlyAccessEngine), "Scale")));
            SalesInstalled = true;
            return true;
        }

        private static bool StoreLocal(CodeInstruction instruction)
        {
            return instruction.opcode == OpCodes.Stloc || instruction.opcode == OpCodes.Stloc_S;
        }

        private static bool LoadLocal(CodeInstruction instruction)
        {
            return instruction.opcode == OpCodes.Ldloc || instruction.opcode == OpCodes.Ldloc_S;
        }

        private static int LocalIndex(CodeInstruction instruction)
        {
            var local = instruction.operand as LocalBuilder;
            if (local != null) return local.LocalIndex;
            if (instruction.operand is int || instruction.operand is byte || instruction.operand is short)
                return Convert.ToInt32(instruction.operand, Invariant);
            return -1;
        }

        internal static float Scale(float units, gameScript game)
        {
            if (game == null || !game.isOnMarket || game.inDevelopment || game.releaseDate > 0 ||
                !Commerce.CanAct(game.mS_) || float.IsNaN(units) || float.IsInfinity(units)) return units;
            EarlyAccessRecord record;
            if (!WorldState.EarlyAccess.TryGetValue(game.myID, out record) || !IsSupportedProject(game.mS_, game)) return units;
            try
            {
                if (record.Status == EarlyAccessStatus.Active && game.weeksOnMarket <= 1) OnReleased(game);
                if (record.Status == EarlyAccessStatus.Active || record.Status == EarlyAccessStatus.Abandoned) return units;
                float result = ReconcileSale(units, record, game.weeksOnMarket);
                if (result != units) _revision++;
                return result;
            }
            catch (Exception ex)
            {
                Log("sales reconciliation", ex);
                return units;
            }
        }

        internal static float ReconcileSale(float units, EarlyAccessRecord record, int marketWeek)
        {
            if (marketWeek < 0 || marketWeek > 6 || marketWeek <= record.LastMarketWeek ||
                float.IsNaN(units) || float.IsInfinity(units)) return units;
            if (record.FirstMarketWeek < 0) record.FirstMarketWeek = Math.Min(1, marketWeek);
            int age = marketWeek - record.FirstMarketWeek;
            if (age < 0 || age > 5) return units;

            record.LastMarketWeek = marketWeek;
            if (units <= 0f) return units;
            float demand = units * (1f + record.BonusPercent / 100f);
            if (age >= WeeklyOffsetPercent.Length || record.OffsetRemaining <= 0 || demand >= int.MaxValue) return demand;

            int expected = Mathf.RoundToInt(demand);
            long smoothBudget = (record.OffsetRemaining + WeeklyOffsetPercent.Length - age - 1) /
                (WeeklyOffsetPercent.Length - age);
            long discount = Math.Min(smoothBudget, (long)expected * WeeklyOffsetPercent[age] / 100);
            record.OffsetRemaining -= discount;
            return expected - discount;
        }
    }
}

