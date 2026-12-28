using System;
using System.Collections.Generic;
using System.Reflection;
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
            if (code == null || code.Count < 10) return false;
            var round = AccessTools.Method(typeof(Mathf), "RoundToInt", new[] { typeof(float) });
            var addFans = AccessTools.Method(typeof(gameScript), "AddFans", new[] { typeof(int) });
            var isMyGame = AccessTools.Method(typeof(gameScript), "IsMyGame", Type.EmptyTypes);
            var gamePassLastWeek = AccessTools.Field(typeof(gamepassScript), "gamePass_AbosLetzteWoche");

            int primaryInsertion = -1;
            int primaryMatches = 0;
            for (int r = 1; r + 6 < code.Count; r++)
            {
                if (!IsCall(code[r], round)) continue;
                int clampedLocal = StoreLocalIndex(code[r + 1]);
                if (clampedLocal < 0 ||
                    LoadLocalIndex(code[r + 2]) != clampedLocal ||
                    code[r + 3].opcode != OpCodes.Ldc_I4_0 ||
                    !IsNonNegativeBranch(code[r + 4].opcode) ||
                    code[r + 5].opcode != OpCodes.Ldc_I4_0 ||
                    StoreLocalIndex(code[r + 6]) != clampedLocal) continue;

                bool loadsVolume = false;
                int backStart = Math.Max(0, r - 6);
                for (int b = r - 1; b >= backStart; b--)
                {
                    if (LoadLocalIndex(code[b]) == 1) { loadsVolume = true; break; }
                    if (StoreLocalIndex(code[b]) >= 0) break;
                }
                if (!loadsVolume) continue;

                bool confirmed = false;
                int nearby = Math.Min(r + 120, code.Count);
                for (int j = r + 7; j < nearby; j++)
                {
                    if (IsCall(code[j], addFans) || IsCall(code[j], isMyGame))
                    {
                        confirmed = true;
                        break;
                    }
                }
                if (!confirmed) continue;

                primaryMatches++;
                primaryInsertion = r;
            }

            int insertion = primaryMatches == 1 ? primaryInsertion : -1;
            bool usedSecondary = false;
            int secondaryMatches = 0;

            // Secondary anchor: unique gamepassScript.gamePass_AbosLetzteWoche store immediately preceding final RoundToInt.
            if (insertion < 0 && gamePassLastWeek != null)
            {
                int secondaryInsertion = -1;
                for (int i = 0; i + 3 < code.Count; i++)
                {
                    if (code[i].opcode != OpCodes.Stfld || !Equals(code[i].operand, gamePassLastWeek)) continue;
                    int limit = Math.Min(i + 24, code.Count - 1);
                    for (int r = i + 1; r < limit; r++)
                    {
                        if (!IsCall(code[r], round)) continue;
                        if (StoreLocalIndex(code[r + 1]) < 0) continue;
                        secondaryMatches++;
                        secondaryInsertion = r;
                        break;
                    }
                }
                if (secondaryMatches == 1)
                {
                    insertion = secondaryInsertion;
                    usedSecondary = true;
                }
            }

            if (insertion < 0)
            {
                if (SiliconEraWorldPlugin.Log != null)
                {
                    SiliconEraWorldPlugin.Log.LogWarning(
                        "Early Access: no unique final volume anchor (primary=" + primaryMatches +
                        ", secondary=" + secondaryMatches + ").");
                }
                return false;
            }

            // The native value is now past platform reach and Game Pass, before channel splits.
            var game = new CodeInstruction(OpCodes.Ldarg_0);
            game.labels.AddRange(code[insertion].labels);
            code[insertion].labels.Clear();
            code.Insert(insertion, game);
            code.Insert(insertion + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(EarlyAccessEngine), "Scale")));
            SalesInstalled = true;
            if (usedSecondary && SiliconEraWorldPlugin.Log != null)
                SiliconEraWorldPlugin.Log.LogInfo("Early Access: bound final volume via secondary GamePass anchor.");
            return true;
        }

        private static bool IsCall(CodeInstruction instruction, MethodInfo method)
        {
            return instruction != null && method != null &&
                (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) &&
                Equals(instruction.operand, method);
        }

        private static bool IsNonNegativeBranch(OpCode op)
        {
            return op == OpCodes.Bge || op == OpCodes.Bge_S ||
                op == OpCodes.Bge_Un || op == OpCodes.Bge_Un_S ||
                op == OpCodes.Blt || op == OpCodes.Blt_S ||
                op == OpCodes.Blt_Un || op == OpCodes.Blt_Un_S;
        }

        internal static int StoreLocalIndex(CodeInstruction instruction)
        {
            if (instruction == null) return -1;
            if (instruction.opcode == OpCodes.Stloc_0) return 0;
            if (instruction.opcode == OpCodes.Stloc_1) return 1;
            if (instruction.opcode == OpCodes.Stloc_2) return 2;
            if (instruction.opcode == OpCodes.Stloc_3) return 3;
            if (instruction.opcode == OpCodes.Stloc || instruction.opcode == OpCodes.Stloc_S)
                return LocalIndex(instruction);
            return -1;
        }

        internal static int LoadLocalIndex(CodeInstruction instruction)
        {
            if (instruction == null) return -1;
            if (instruction.opcode == OpCodes.Ldloc_0) return 0;
            if (instruction.opcode == OpCodes.Ldloc_1) return 1;
            if (instruction.opcode == OpCodes.Ldloc_2) return 2;
            if (instruction.opcode == OpCodes.Ldloc_3) return 3;
            if (instruction.opcode == OpCodes.Ldloc || instruction.opcode == OpCodes.Ldloc_S)
                return LocalIndex(instruction);
            return -1;
        }

        private static int LocalIndex(CodeInstruction instruction)
        {
            if (instruction == null || instruction.operand == null) return -1;
            var local = instruction.operand as LocalVariableInfo;
            if (local != null) return local.LocalIndex;
            if (instruction.operand is int || instruction.operand is byte || instruction.operand is sbyte ||
                instruction.operand is short || instruction.operand is ushort)
                return Convert.ToInt32(instruction.operand, Invariant);
            try
            {
                var prop = instruction.operand.GetType().GetProperty("Index");
                if (prop != null && prop.PropertyType == typeof(int))
                    return (int)prop.GetValue(instruction.operand, null);
            }
            catch { }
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

