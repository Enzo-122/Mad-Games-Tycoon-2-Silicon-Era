using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using MiyoStockMarket;
using UnityEngine;

namespace Mgt2SiliconEraBalance
{
    internal static partial class StockRepair
    {
        private const string SubsidiaryOwnership = "已全资控股 100% · 全资子公司";
        private const string SubsidiaryPaused = "全资控股期间暂停股票交易和待成交订单。";

        private static bool IsWhollyOwnedSubsidiary(StockMarketManager manager, StockCompany company)
        {
            if (company == null || company.IsPlayer || !company.IsListed || !company.Script) return false;
            var main = GameMain(manager);
            // Publisher ownership is saved by the base game. Keep security balances and cost basis intact.
            return main && !main.multiplayer && main.myID >= 0 && company.Script.mS_ == main &&
                company.Script.IsMyTochterfirma();
        }

        private static string SubsidiaryOwnershipText()
        {
            return Translated(SubsidiaryOwnership, "100% owned · Wholly owned subsidiary");
        }

        private static bool ShowSubsidiaryTradeForm(StockMarketUI __instance)
        {
            return !IsWhollyOwnedSubsidiary(StockMarketManager.Instance, Selected(__instance));
        }

        private static bool BeforeSubsidiaryTrade(StockMarketManager __instance, StockCompany __0, ref bool __result)
        {
            if (!IsWhollyOwnedSubsidiary(__instance, __0)) return true;
            __result = false;
            return false;
        }

        private static void DrawSubsidiaryEquity(StockMarketUI ui)
        {
            if (IsWhollyOwnedSubsidiary(StockMarketManager.Instance, Selected(ui)))
                GUILayout.Label(SubsidiaryOwnershipText(), (GUIStyle)LabelStyle.GetValue(ui));
        }

        private static IEnumerable<CodeInstruction> PatchSubsidiaryEquity(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var beginArea = AccessTools.Method(typeof(GUILayout), "BeginArea", new[] { typeof(Rect) });
            var beginVertical = AccessTools.Method(typeof(GUILayout), "BeginVertical", new[] { typeof(GUILayoutOption[]) });
            int area = code.FindIndex(instruction => instruction.Calls(beginArea));
            int content = area + 3;
            Require(area >= 0 && content < code.Count && code[content - 1].Calls(beginVertical), "subsidiary ownership label");
            var loadUi = new CodeInstruction(OpCodes.Ldarg_0);
            MoveLabels(code[content], loadUi);
            code.InsertRange(content, new[] { loadUi, new CodeInstruction(OpCodes.Call, Hook("DrawSubsidiaryEquity")) });
            return code;
        }
    }
}
