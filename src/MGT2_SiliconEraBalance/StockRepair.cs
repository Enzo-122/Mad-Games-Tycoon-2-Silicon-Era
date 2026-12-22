using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using MiyoStockMarket;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mgt2SiliconEraBalance
{
    internal static partial class StockRepair
    {
        private const string NotReady = "股市尚未就绪，请稍后重试。";
        private const string Closed = "股市休市，订单将在开市后处理。";
        private const string Listed = "交易需要玩家公司已上市，且该股票仍在交易。";
        private const string Quantity = "请输入大于零的整数股数。";
        private const string LimitPrice = "请输入不低于 0.01 的有效限价。";
        private const string Cash = "可用资金不足以支付成交额与手续费。";
        private const string Float = "可买股份不足，请减少数量。";
        private const string Holdings = "持有股份不足，请减少数量。";
        private const string Slipped = "计入滑点的成交价超出限价，订单仍在等待。";
        private const string Waiting = "限价单已提交，等待达到成交条件。";
        private const string Filled = "订单已成交。";
        private const string Pending = "交易已提交，等待主机确认。";
        private const string Rejected = "订单未成交，请核对交易状态后重试。";
        private const string Blocked = "交易暂未成交，限价单仍在等待。";
        private const string SlipMarket = "滑点 {0:P2} · 约 ${1:N0}";
        private const string SlipLimit = "滑点 {0:P2} · 约 ${1:N0}（按现价估算）";

        private static readonly FieldInfo Selection = AccessTools.Field(typeof(StockMarketUI), "selectedCompany");
        private static readonly FieldInfo IsBuy = AccessTools.Field(typeof(StockMarketUI), "isBuyMode");
        private static readonly FieldInfo IsMarket = AccessTools.Field(typeof(StockMarketUI), "isMarketOrder");
        private static readonly FieldInfo AmountText = AccessTools.Field(typeof(StockMarketUI), "tradeAmountStr");
        private static readonly FieldInfo LimitText = AccessTools.Field(typeof(StockMarketUI), "limitPriceStr");
        private static readonly FieldInfo IsConfirming = AccessTools.Field(typeof(StockMarketUI), "showTradeConfirm");
        private static readonly FieldInfo LabelStyle = AccessTools.Field(typeof(StockMarketUI), "labelStyle");
        private static readonly FieldInfo ManagerMain = AccessTools.Field(typeof(StockMarketManager), "mS_");
        private static readonly MethodInfo MatchOrders = AccessTools.Method(typeof(StockMarketManager), "ExecuteLimitOrders");
        private static readonly MethodInfo ExecuteCore = AccessTools.Method(typeof(StockMarketManager), "ExecuteTradeCore");
        private static FieldInfo _confirmUi;
        private static FieldInfo _confirmPrice;
        private static Func<float, long, long, bool, float> _slippagePrice;
        private static Func<long, long, double> _slippageRate;
        private static Func<string, string> _translate;
        private static FieldInfo _activeLanguage;
        private static GUIStyle _sourceLabelStyle;
        private static GUIStyle _noticeStyle;
        private static bool _installed;
        private static string _receipt;
        private static float _receiptUntil;
        private static GUIStyle _receiptStyle;
        private static readonly Dictionary<int, string> Notices = new Dictionary<int, string>();
        [ThreadStatic] private static LimitOrder _matchingOrder;
        [ThreadStatic] private static StockMarketManager _matchAfterWeek;

        internal static void Install(Harmony harmony)
        {
            if (_installed) return;
            var patches = new Harmony(harmony.Id + ".stockrepair");
            try
            {
                var ui = typeof(StockMarketUI);
                var confirmMethod = AccessTools.Method(ui, "DrawTradeConfirm");
                var confirm = FindSubmitCallback(ui);
                if (confirmMethod == null || confirm == null || MatchOrders == null || ExecuteCore == null)
                    throw new InvalidOperationException("Unsupported stock UI or manager signatures.");
                _confirmUi = AccessTools.Field(confirm.DeclaringType, "<>4__this");
                _confirmPrice = AccessTools.Field(confirm.DeclaringType, "execPrice");
                if (_confirmUi == null || _confirmPrice == null)
                    throw new InvalidOperationException("Unsupported stock confirmation fields.");

                var slip = AccessTools.TypeByName("Mgt2Industry.TradeSlippage");
                if (slip != null)
                {
                    _slippagePrice = (Func<float, long, long, bool, float>)Delegate.CreateDelegate(
                        typeof(Func<float, long, long, bool, float>), AccessTools.Method(slip, "Price"));
                    _slippageRate = (Func<long, long, double>)Delegate.CreateDelegate(
                        typeof(Func<long, long, double>), AccessTools.Method(slip, "Rate"));
                }

                Patch(patches, AccessTools.Method(ui, "DrawTradeInput"), "ShowSubsidiaryTradeForm", null, "PatchInput");
                Patch(patches, confirmMethod, "ShowSubsidiaryTradeForm", null, "PatchConfirm");
                Patch(patches, AccessTools.Method(ui, "DrawTradingWindow"), null, null, "PatchTradingWindow");
                Patch(patches, AccessTools.Method(ui, "DrawEquityWindow"), null, null, "PatchSubsidiaryEquity");
                Patch(patches, ExecuteCore, "BeforeSubsidiaryTrade", null, null);
                Patch(patches, confirm, "BeforeSubmit", "AfterSubmit", null);
                Patch(patches, AccessTools.Method(ui, "OpenTradingWindow"), null, "AfterOpen", null);
                Patch(patches, AccessTools.Method(ui, "DrawWindow"), null, "DrawReceipt", null);
                Patch(patches, AccessTools.Method(ui, "OnMarketReset"), null, "ClearNotices", null);
                var week = AccessTools.Method(typeof(StockMarketManager), "UpdateStocks");
                var afterWeek = Describe("AfterWeek", Priority.Low);
                afterWeek.after = new[] { "mgt2.realstock" };
                patches.Patch(week, postfix: afterWeek, transpiler: Describe("PatchWeek", Priority.Last),
                    finalizer: Describe("ClearWeek", Priority.Last));
                Patch(patches, MatchOrders, null, null, "PatchMatcher");
                var industry = AccessTools.TypeByName("Mgt2Industry.MarketLocalOrders");
                if (industry != null)
                    Patch(patches, AccessTools.Method(industry, "FindExecuting"), "ExactOrder", null, null);
                var slipUi = AccessTools.TypeByName("Mgt2Industry.TradeSlippageUi");
                if (slipUi != null && _slippageRate != null)
                    Patch(patches, AccessTools.Method(slipUi, "Show"), "LocalizeSlippage", null, null);

                SceneManager.sceneLoaded += OnSceneLoaded;
                _installed = true;
                SiliconEraBalancePlugin.Log.LogInfo("[StockRepair] Trade input, execution feedback, weekly limit matching and subsidiary ownership installed.");
            }
            catch (Exception ex)
            {
                patches.UnpatchSelf();
                SiliconEraBalancePlugin.Log.LogWarning("[StockRepair] Stock hooks unavailable: " + ex.Message);
            }
        }

        private static void Patch(Harmony harmony, MethodBase method, string prefix, string postfix, string transpiler)
        {
            if (method == null) throw new InvalidOperationException("Required stock hook target missing.");
            harmony.Patch(method, Describe(prefix, Priority.First), Describe(postfix, Priority.Last), Describe(transpiler, Priority.Last));
        }

        private static HarmonyMethod Describe(string method, int priority)
        {
            return method == null ? null : new HarmonyMethod(typeof(StockRepair), method) { priority = priority };
        }

        private static MethodInfo FindSubmitCallback(Type ui)
        {
            foreach (var nested in ui.GetNestedTypes(BindingFlags.NonPublic))
            foreach (var method in nested.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic))
                if (method.Name == "<DrawTradeConfirm>b__1" && method.GetParameters().Length == 0)
                    return method;
            return null;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ClearNotices();
        }

        private static void ClearNotices()
        {
            Notices.Clear();
            _receipt = null;
            _receiptStyle = null;
            _matchingOrder = null;
            _matchAfterWeek = null;
            _sourceLabelStyle = _noticeStyle = null;
        }

        private static StockCompany Selected(StockMarketUI ui)
        {
            return Selection.GetValue(ui) as StockCompany;
        }

        private static bool TryParseLimit(string value, out float price)
        {
            price = 0f;
            return value != null
                && float.TryParse(value.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out price)
                && ValidLimit(price);
        }

        private static bool ValidLimit(float price)
        {
            return price >= 0.01f && !float.IsInfinity(price);
        }

        // Preserve the native settlement arithmetic. Search the integer share count against
        // the actual cash allocation and the very same slipped quote used by IndustryBusiness.
        private static bool TryTradeAmounts(long shares, float price, float feeRate, out long gross, out long fee)
        {
            gross = fee = 0;
            if (shares < 0 || !(price > 0f) || float.IsInfinity(price)) return false;
            try
            {
                gross = checked((long)(shares * price));
                fee = checked((long)(gross * feeRate));
                return gross >= 0 && fee >= 0 && long.MaxValue - gross >= fee;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        private static long GrossForDisplay(long shares, float price)
        {
            long gross, fee;
            return TryTradeAmounts(shares, price, 0f, out gross, out fee) ? gross : 0L;
        }

        private static float Fill(StockCompany company, long shares, bool buy)
        {
            return _slippagePrice == null ? company.CurrentPrice
                : _slippagePrice(company.CurrentPrice, shares, company.StockShares, buy);
        }

        private static float MarketBuyQuote(StockCompany company, long shares)
        {
            if (_slippagePrice != null) return Fill(company, shares, true);
            // Standalone MiyoStockMarket's confirmation applies its original large-order impact.
            double excess = company.StockShares > 0 ? (double)shares / company.StockShares - 0.05d : 0d;
            float factor = excess > 0d ? 1f + (float)(excess * 100d * 0.1d) : 1f;
            return Mathf.Max(0.01f, company.CurrentPrice * factor);
        }

        private static long SharesOf(StockCompany company, int id)
        {
            long quantity;
            return company.Shareholders != null && company.Shareholders.TryGetValue(id, out quantity) ? quantity : 0L;
        }

        private static long AffordableCash(long cash, int percentage, StockMarketUI ui)
        {
            var manager = StockMarketManager.Instance;
            var company = Selected(ui);
            if (!manager || company == null || cash <= 0 || percentage <= 0 || percentage > 100)
                return 0L;
            bool market = (bool)IsMarket.GetValue(ui);
            float limit = 0f;
            if (!market && !TryParseLimit((string)LimitText.GetValue(ui), out limit))
                return 0L;
            long budget = (cash / 100) * percentage + (cash % 100) * percentage / 100;
            long low = 0L;
            long high = Math.Max(0L, SharesOf(company, -1));
            float feeRate = manager.GetFeeRate();
            while (low < high)
            {
                long distance = high - low;
                long next = low + distance / 2 + distance % 2;
                long gross, fee;
                float quote = market ? MarketBuyQuote(company, next) : limit;
                if (TryTradeAmounts(next, quote, feeRate, out gross, out fee) && gross + fee <= budget)
                    low = next;
                else
                    high = next - 1;
            }
            return low;
        }

        private static string FormatQuantity(long quantity)
        {
            return Math.Max(0L, quantity).ToString(CultureInfo.InvariantCulture);
        }

        private static void AfterOpen(StockMarketUI __instance, StockCompany __0)
        {
            if (__0 == null) return;
            LimitText.SetValue(__instance, __0.CurrentPrice.ToString("F2", CultureInfo.InvariantCulture));
        }

        private static string Translated(string original, string english)
        {
            if (_translate == null)
            {
                var engine = AccessTools.TypeByName("Mgt2Localization.LocalizationEngine");
                var method = engine == null ? null : AccessTools.Method(engine, "Translate", new[] { typeof(string) });
                _activeLanguage = engine == null ? null : AccessTools.Field(engine, "ActiveLang");
                if (method != null)
                    _translate = (Func<string, string>)Delegate.CreateDelegate(typeof(Func<string, string>), method);
            }
            if (_translate != null)
            {
                var value = _translate(original);
                if (!string.IsNullOrEmpty(value) && value != original) return value;
            }
            var profile = CultureInfo.CurrentUICulture.Name;
            var language = _activeLanguage == null ? null : _activeLanguage.GetValue(null) as string;
            if (!string.IsNullOrEmpty(language)) profile = language;
            return profile.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? original : english;
        }

        private static string Explain(string message)
        {
            switch (message)
            {
                case NotReady: return Translated(NotReady, "The stock market is still loading. Try again shortly.");
                case Closed: return Translated(Closed, "Market closed. Pending orders resume when it reopens.");
                case Listed: return Translated(Listed, "Your company must be listed, and the stock must be trading.");
                case Quantity: return Translated(Quantity, "Enter a positive whole number of shares.");
                case LimitPrice: return Translated(LimitPrice, "Enter a valid limit price of at least 0.01.");
                case Cash: return Translated(Cash, "Insufficient cash to cover the trade and fees.");
                case Float: return Translated(Float, "Too few shares are available. Reduce the quantity.");
                case Holdings: return Translated(Holdings, "Too few shares are held. Reduce the quantity.");
                case Slipped: return Translated(Slipped, "The price including slippage is outside your limit. Order pending.");
                case Waiting: return Translated(Waiting, "Limit order placed. Waiting for the fill conditions.");
                case Filled: return Translated(Filled, "Order filled.");
                case Pending: return Translated(Pending, "Trade submitted. Waiting for host confirmation.");
                case Rejected: return Translated(Rejected, "The order did not fill. Check the trading status and try again.");
                case Blocked: return Translated(Blocked, "Trade could not fill. The limit order is still pending.");
                default: return string.Empty;
            }
        }

        private static void Notice(StockCompany company, string message)
        {
            if (company == null) return;
            string previous;
            bool repeated = Notices.TryGetValue(company.ID, out previous) && previous == message;
            Notices[company.ID] = message;
            var ui = StockMarketUI.Instance;
            if (!ui || !ui.IsVisible || !ReferenceEquals(ui.selectedCompany,company) || (repeated && _matchingOrder != null)) return;
            _receipt = company.Name + "    " + Explain(message);
            _receiptUntil = Time.unscaledTime + 4.5f;
        }

        // The native order dialog can close in the same frame as a fill. Keep the
        // receipt visible in F8 without creating a separate window or blocking input.
        private static void DrawReceipt(StockMarketUI __instance, Rect ___windowRect)
        {
            if (string.IsNullOrEmpty(_receipt) || Time.unscaledTime >= _receiptUntil || !__instance.IsVisible
                || __instance.showTradingWindow || __instance.showEventWindow || __instance.showEquityWindow) return;
            if (_receiptStyle == null)
            {
                _receiptStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, alignment = TextAnchor.MiddleCenter };
                _receiptStyle.normal.textColor = Color.white;
            }
            float width = Mathf.Min(680f, ___windowRect.width - 50f);
            var box = new Rect((___windowRect.width-width)*.5f,___windowRect.height-77f,width,52f);
            Color restore = GUI.color;
            GUI.color = new Color32(34,76,110,248);
            GUI.DrawTexture(box,Texture2D.whiteTexture);
            GUI.color = restore;
            GUI.Label(box,_receipt,_receiptStyle);
        }

        internal static string GetStatus(int companyId)
        {
            string value;
            return Notices.TryGetValue(companyId, out value) ? Explain(value) : string.Empty;
        }

        private static void DrawNotice(StockMarketUI ui)
        {
            var company = Selected(ui);
            var style = (GUIStyle)LabelStyle.GetValue(ui);
            if (company == null || style == null) return;
            if (!ReferenceEquals(_sourceLabelStyle, style))
            {
                _sourceLabelStyle = style;
                _noticeStyle = new GUIStyle(style) { wordWrap = true, fontSize = Mathf.Min(style.fontSize, 16) };
            }
            if (IsWhollyOwnedSubsidiary(StockMarketManager.Instance, company))
            {
                GUILayout.Label(SubsidiaryOwnershipText(), _noticeStyle);
                GUILayout.Label(Translated(SubsidiaryPaused, "Share trading and pending orders are paused during full ownership."), _noticeStyle);
                return;
            }
            GUILayout.Label(GetStatus(company.ID), _noticeStyle, GUILayout.Height(36f));
        }

        private static bool LocalizeSlippage(StockMarketUI __0)
        {
            var company = Selected(__0);
            if (company == null) return false;
            long shares;
            long.TryParse((string)AmountText.GetValue(__0), out shares);
            double rate = _slippageRate(shares, company.StockShares);
            bool market = (bool)IsMarket.GetValue(__0);
            string format = market ? Translated(SlipMarket, "Slippage {0:P2} · about ${1:N0}")
                : Translated(SlipLimit, "Slippage {0:P2} · about ${1:N0} at the current quote");
            GUILayout.Label(string.Format(CultureInfo.CurrentCulture, format, rate, Math.Max(0L, shares) * (double)company.CurrentPrice * rate),
                (GUIStyle)LabelStyle.GetValue(__0), GUILayout.Height(30f));
            return false;
        }

        private static mainScript GameMain(StockMarketManager manager)
        {
            return manager ? ManagerMain.GetValue(manager) as mainScript : null;
        }

        private static StockCompany Player(StockMarketManager manager)
        {
            return manager.Companies.Find(company => company != null && company.IsPlayer);
        }

        private static string ExecutionBlocked(StockMarketManager manager, StockCompany company, bool buy, long amount, float fill)
        {
            var main = GameMain(manager);
            if (!main || company == null || !manager.IsInitialized) return NotReady;
            if (MarketCalendar.IsClosed(main)) return Closed;
            var player = Player(manager);
            if (player == null || !company.IsListed) return Listed;
            if (amount <= 0) return Quantity;
            if (SharesOf(company, buy ? -1 : player.ID) < amount) return buy ? Float : Holdings;
            long gross, fee;
            if (!TryTradeAmounts(amount, fill, manager.GetFeeRate(), out gross, out fee) || (buy && gross + fee > main.money))
                return buy ? Cash : Quantity;
            return null;
        }

        private static bool CanConfirm(bool clicked, StockMarketUI ui)
        {
            if (!clicked) return false;
            var company = Selected(ui);
            if (IsWhollyOwnedSubsidiary(StockMarketManager.Instance, company)) return false;
            long amount;
            if (!long.TryParse((string)AmountText.GetValue(ui), out amount) || amount <= 0)
            {
                Notice(company, Quantity);
                return false;
            }
            if (!(bool)IsMarket.GetValue(ui))
            {
                float price;
                if (!TryParseLimit((string)LimitText.GetValue(ui), out price))
                {
                    Notice(company, LimitPrice);
                    return false;
                }
            }
            return true;
        }

        private sealed class SubmitState
        {
            internal StockMarketManager Manager;
            internal StockCompany Company;
            internal StockCompany Player;
            internal bool Market;
            internal bool Buy;
            internal int Count;
            internal long Shares;
        }

        private static bool BeforeSubmit(object __instance, out SubmitState __state)
        {
            __state = null;
            var ui = (StockMarketUI)_confirmUi.GetValue(__instance);
            if (!ui || !(bool)IsConfirming.GetValue(ui)) return false;
            if (!CanConfirm(true, ui)) return false;
            var manager = StockMarketManager.Instance;
            var company = Selected(ui);
            var main = GameMain(manager);
            if (!main || company == null || !manager.IsInitialized)
            {
                Notice(company, NotReady);
                return false;
            }
            if (MarketCalendar.IsClosed(main))
            {
                Notice(company, Closed);
                return false;
            }
            var player = Player(manager);
            if (player == null || !player.IsListed || !company.IsListed)
            {
                Notice(company, Listed);
                return false;
            }
            bool market = (bool)IsMarket.GetValue(ui);
            bool buy = (bool)IsBuy.GetValue(ui);
            long quantity = long.Parse((string)AmountText.GetValue(ui), CultureInfo.CurrentCulture);
            if (market)
            {
                float price = _slippagePrice == null ? (float)_confirmPrice.GetValue(__instance) : Fill(company, quantity, buy);
                string failure = ExecutionBlocked(manager, company, buy, quantity, price);
                if (failure != null)
                {
                    Notice(company, failure);
                    return false;
                }
            }
            else
            {
                float price;
                TryParseLimit((string)LimitText.GetValue(ui), out price);
                _confirmPrice.SetValue(__instance, price);
            }
            __state = new SubmitState
            {
                Manager = manager,
                Company = company,
                Player = player,
                Market = market,
                Buy = buy,
                Count = manager.LimitOrders.Count,
                Shares = SharesOf(company, player.ID)
            };
            return true;
        }

        private static string Success(StockMarketManager manager)
        {
            var main = GameMain(manager);
            if (main && main.multiplayer)
            {
                var sync = AccessTools.TypeByName("Mgt2Industry.MarketMultiplayerSync");
                var host = sync == null ? null : AccessTools.Property(sync, "IsHost");
                if (host != null && !(bool)host.GetValue(null, null)) return Pending;
            }
            return Filled;
        }

        private static void AfterSubmit(SubmitState __state)
        {
            if (__state == null) return;
            var manager = __state.Manager;
            var company = __state.Company;
            if (!__state.Market)
            {
                if (manager.LimitOrders.Count > __state.Count) Notice(company, Waiting);
                return;
            }
            var shares = SharesOf(company, __state.Player.ID);
            bool filled = __state.Buy ? shares > __state.Shares : shares < __state.Shares;
            Notice(company, filled ? Success(manager) : Rejected);
        }

        private static void MarkWeek(StockMarketManager manager)
        {
            _matchAfterWeek = manager;
        }

        // RealStock publishes its authoritative quote in a postfix. IndustryBusiness still
        // runs its client-only matching path when it skips the native weekly simulation.
        private static void AfterWeek(StockMarketManager __instance)
        {
            if (!ReferenceEquals(_matchAfterWeek, __instance)) return;
            _matchAfterWeek = null;
            MatchOrders.Invoke(__instance, null);
        }

        private static void ClearWeek()
        {
            _matchAfterWeek = null;
        }

        private static bool ExactOrder(List<LimitOrder> __0, int __1, bool __2, long __3, ref LimitOrder __result)
        {
            var order = _matchingOrder;
            if (order == null || order.CompanyId != __1 || order.IsBuy != __2 || order.Amount != __3 || !__0.Contains(order))
                return true;
            __result = order;
            return false;
        }

        private static bool TryMatch(StockMarketManager manager, StockCompany company, bool buy, long amount, float nativePrice, LimitOrder order)
        {
            if (IsWhollyOwnedSubsidiary(manager, company)) return false;
            float fill = _slippagePrice == null ? nativePrice : Fill(company, amount, buy);
            if (!ValidLimit(order.LimitPrice) || !(buy ? fill <= order.LimitPrice : fill >= order.LimitPrice))
            {
                Notice(company, Slipped);
                return false;
            }
            var failure = ExecutionBlocked(manager, company, buy, amount, fill);
            if (failure != null)
            {
                Notice(company, failure);
                return false;
            }
            var previous = _matchingOrder;
            _matchingOrder = order;
            try
            {
                bool success = manager.ExecuteTradeCore(company, buy, amount, fill);
                Notice(company, success ? Success(manager) : Blocked);
                return success;
            }
            finally
            {
                _matchingOrder = previous;
            }
        }
    }
}
