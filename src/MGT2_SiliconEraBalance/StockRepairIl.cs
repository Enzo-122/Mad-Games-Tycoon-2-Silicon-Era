using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MiyoStockMarket;

namespace Mgt2SiliconEraBalance
{
    internal static partial class StockRepair
    {
        private static MethodInfo Hook(string name)
        {
            return AccessTools.Method(typeof(StockRepair), name);
        }

        private static void MoveLabels(CodeInstruction from, CodeInstruction to)
        {
            to.labels.AddRange(from.labels);
            from.labels.Clear();
            to.blocks.AddRange(from.blocks);
            from.blocks.Clear();
        }

        private static void Remove(CodeInstruction instruction)
        {
            instruction.opcode = OpCodes.Nop;
            instruction.operand = null;
        }

        private static bool HasName(CodeInstruction instruction, string name)
        {
            var member = instruction.operand as MemberInfo;
            return member != null && member.Name == name;
        }

        private static void Require(bool condition, string feature)
        {
            if (!condition) throw new InvalidOperationException("Unexpected stock IL for " + feature + ".");
        }

        private static int PatchLimitParsing(List<CodeInstruction> code)
        {
            var parse = AccessTools.Method(typeof(float), "TryParse", new[] { typeof(string), typeof(float).MakeByRefType() });
            int count = 0;
            for (int i = 2; i < code.Count; ++i)
            {
                if (!code[i].Calls(parse) || !code[i - 2].LoadsField(LimitText)) continue;
                code[i].operand = Hook("TryParseLimit");
                count++;
            }
            return count;
        }

        private static void PatchPreset(List<CodeInstruction> code, int fee, bool percentage)
        {
            int begin = fee + (percentage ? 2 : 4);
            int truncate = code.FindIndex(begin, instruction => instruction.opcode == OpCodes.Conv_I8);
            Require(truncate > begin &&
                (percentage ? code[begin].opcode == OpCodes.Conv_R8
                    : code[begin].opcode == OpCodes.Conv_R4 && HasName(code[begin - 1], "money")),
                "quantity shortcut budget");
            int end = truncate + 1;
            if (end + 2 < code.Count && HasName(code[end + 2], "Affordable")) end += 3;
            Require(code[end].opcode == OpCodes.Stloc_S, "quantity shortcut result");

            // The original branches have already supplied the exact amount of company cash.
            // Use the percentage local proven by the original percentage calculation.
            CodeInstruction shareOfCash = new CodeInstruction(OpCodes.Ldc_I4, 100);
            if (percentage)
            {
                Require(code[begin + 1].opcode == OpCodes.Ldloc_S && code[begin + 3].opcode == OpCodes.Mul,
                    "quantity shortcut percentage");
                shareOfCash = new CodeInstruction(code[begin + 1].opcode, code[begin + 1].operand);
            }
            for (int i = begin; i < end; i++) Remove(code[i]);
            MoveLabels(code[begin], shareOfCash);
            code.InsertRange(begin, new[] { shareOfCash, new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Call, Hook("AffordableCash")) });
        }

        private static IEnumerable<CodeInstruction> PatchInput(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            Require(PatchLimitParsing(code) == 3, "input limit parsing");
            int filter = code.FindIndex(instruction => Equals(instruction.operand, "[^0-9\\.]"));
            Require(filter >= 0 && HasName(code[filter + 2], "Replace") && code[filter + 3].StoresField(LimitText),
                "limit text filter");
            for (int i = filter; i <= filter + 2; ++i) Remove(code[i]);

            var fee = AccessTools.Method(typeof(StockMarketUI), "GetFeeRate");
            var feeSites = code.FindAll(instruction => instruction.Calls(fee));
            Require(feeSites.Count == 3, "quantity shortcut fee anchors");
            PatchPreset(code, code.IndexOf(feeSites[1]), true);
            PatchPreset(code, code.IndexOf(feeSites[0]), false);

            var floatFormat = AccessTools.Method(typeof(float), "ToString", Type.EmptyTypes);
            int format = code.FindIndex(instruction => instruction.Calls(floatFormat));
            Require(format >= 6 && code[format + 1].StoresField(AmountText)
                && code[format - 5].opcode == OpCodes.Ldloc_S && code[format - 4].opcode == OpCodes.Conv_R4
                && HasName(code[format - 3], "Max"), "integer quantity formatting");
            var quantity = code[format - 5];
            code[format - 6].opcode = quantity.opcode;
            code[format - 6].operand = quantity.operand;
            for (int i = format - 5; i < format; i++) Remove(code[i]);
            code[format].opcode = OpCodes.Call;
            code[format].operand = Hook("FormatQuantity");

            int confirm = code.FindLastIndex(instruction => instruction.StoresField(IsConfirming));
            int button = code.FindLastIndex(confirm, instruction => HasName(instruction, "Button"));
            Require(confirm > button && button > 0 && (code[button + 1].opcode == OpCodes.Brfalse || code[button + 1].opcode == OpCodes.Brfalse_S), "trade confirmation action");
            code.InsertRange(button + 1, new[] { new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Call, Hook("CanConfirm")) });
            return code;
        }

        private static IEnumerable<CodeInstruction> PatchConfirm(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            Require(PatchLimitParsing(code) == 2, "confirmation limit parsing");
            int total = code.FindIndex(instruction => HasName(instruction, "fee") && instruction.opcode == OpCodes.Stfld);
            Require(total > 13 && HasName(code[total - 10], "execPrice")
                && code[total - 9].opcode == OpCodes.Mul && code[total - 8].opcode == OpCodes.Conv_I8,
                "confirmation gross");
            Remove(code[total - 12]);
            Remove(code[total - 9]);
            code[total - 8].opcode = OpCodes.Call;
            code[total - 8].operand = Hook("GrossForDisplay");
            return code;
        }

        private static IEnumerable<CodeInstruction> PatchTradingWindow(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            int branch = code.FindIndex(instruction => instruction.LoadsField(IsConfirming));
            Require(branch > 0 && code[branch - 1].opcode == OpCodes.Ldarg_0, "trade status row");
            var loadUi = new CodeInstruction(OpCodes.Ldarg_0);
            MoveLabels(code[branch - 1], loadUi);
            code.InsertRange(branch - 1, new[] { loadUi, new CodeInstruction(OpCodes.Call, Hook("DrawNotice")) });
            return code;
        }

        private static IEnumerable<CodeInstruction> PatchWeek(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            int old = code.FindIndex(instruction => instruction.Calls(MatchOrders));
            int end = code.FindLastIndex(instruction => instruction.opcode == OpCodes.Ret);
            Require(old > 0 && end > old && code[old - 1].opcode == OpCodes.Ldarg_0
                && code[end - 1].opcode == OpCodes.Stfld && HasName(code[end - 1], "WasClosedLastWeek"),
                "weekly matching after the published quote");
            Remove(code[old - 1]);
            Remove(code[old]);
            var manager = new CodeInstruction(OpCodes.Ldarg_0);
            MoveLabels(code[end], manager);
            code.InsertRange(end, new[] { manager, new CodeInstruction(OpCodes.Call, Hook("MarkWeek")) });
            return code;
        }

        private static IEnumerable<CodeInstruction> PatchMatcher(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            int matches = 0;
            for (int i = code.Count - 1; i >= 4; --i)
            {
                if (!code[i].Calls(ExecuteCore)) continue;
                Require(HasName(code[i - 2], "Amount") && HasName(code[i - 3], "order"), "order identity");
                var order = new CodeInstruction(code[i - 4].opcode, code[i - 4].operand);
                MoveLabels(code[i], order);
                code[i].opcode = OpCodes.Call;
                code[i].operand = Hook("TryMatch");
                code.InsertRange(i, new[] { order, new CodeInstruction(code[i - 3].opcode, code[i - 3].operand) });
                matches++;
            }
            Require(matches == 2, "buy and sell matching");
            return code;
        }
    }
}
