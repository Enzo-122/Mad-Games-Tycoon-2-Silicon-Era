using System;
using System.Reflection;
using HarmonyLib;
using MiyoStockMarket;

namespace Mgt2SiliconEraBalance
{
    internal static partial class StockRepair
    {
        private static FieldInfo _syncMain, _pendingSettlement, _pendingTrade;
        private static MethodInfo _journalClient;
        private static FieldInfo _recordDecision, _recordTrade, _tradeCompany, _tradePlayer, _tradeIpo, _decisionAccepted;

        private static void InstallClientReceipts(Harmony owner)
        {
            var sync = AccessTools.TypeByName("Mgt2Industry.MarketMultiplayerSync");
            if (sync == null) return;
            var harmony = new Harmony(owner.Id + ".stockreceipts");
            try
            {
                var journal = AccessTools.TypeByName("Mgt2Industry.MarketRecoveryJournal");
                _syncMain = AccessTools.Field(sync, "main");
                _pendingSettlement = AccessTools.Field(sync, "pending");
                _pendingTrade = AccessTools.Field(_pendingSettlement.FieldType, "Trade");
                _journalClient = AccessTools.Method(journal, "Client", new[] { typeof(long) });
                _recordDecision = AccessTools.Field(_journalClient.ReturnType, "decision");
                _recordTrade = AccessTools.Field(_journalClient.ReturnType, "trade");
                _tradeCompany = AccessTools.Field(_recordTrade.FieldType, "companyId");
                _tradePlayer = AccessTools.Field(_recordTrade.FieldType, "playerId");
                _tradeIpo = AccessTools.Field(_recordTrade.FieldType, "ipo");
                _decisionAccepted = AccessTools.Field(_recordDecision.FieldType, "accepted");
                Patch(harmony, AccessTools.Method(journal, "CompleteClientSettlementInSession", new[] { typeof(long) }),
                    null, "AfterClientSettlement", null);
                Patch(harmony, AccessTools.Method(sync, "ResetTransport"), null, "ClearNotices", null);
            }
            catch (Exception ex)
            {
                harmony.UnpatchSelf();
                _pendingTrade = null;
                SiliconEraBalancePlugin.Log.LogWarning("[StockRepair] Client receipt hooks unavailable: " + ex.Message);
            }
        }

        private static string Success(StockMarketManager manager, StockCompany company)
        {
            var main = GameMain(manager);
            if (main && main.multiplayer && _pendingTrade != null && ReferenceEquals(_syncMain.GetValue(null), main))
            {
                var pending = _pendingSettlement.GetValue(null);
                var trade = pending == null ? null : _pendingTrade.GetValue(pending);
                if (trade != null && (int)_tradeCompany.GetValue(trade) == company.ID &&
                    (int)_tradePlayer.GetValue(trade) == main.myID && !(bool)_tradeIpo.GetValue(trade))
                    return Pending;
            }
            return Filled;
        }

        // The journal completes after the decision and any rollback have been applied.
        private static void AfterClientSettlement(object __instance, long __0)
        {
            try
            {
                var manager = StockMarketManager.Instance;
                var main = GameMain(manager);
                if (!main || !main.multiplayer || !ReferenceEquals(_syncMain.GetValue(null), main) || manager.Companies == null)
                    return;
                var record = _journalClient.Invoke(__instance, new object[] { __0 });
                var decision = _recordDecision.GetValue(record);
                var trade = _recordTrade.GetValue(record);
                if (decision == null || trade == null || (bool)_tradeIpo.GetValue(trade) ||
                    (int)_tradePlayer.GetValue(trade) != main.myID) return;
                int companyId = (int)_tradeCompany.GetValue(trade);
                Notice(manager.Companies.Find(company => company != null && company.ID == companyId),
                    (bool)_decisionAccepted.GetValue(decision) ? Filled : Rejected);
            }
            catch (Exception ex)
            {
                SiliconEraBalancePlugin.Log.LogWarning("[StockRepair] Could not display the completed trade receipt: " + ex.Message);
            }
        }
    }
}
