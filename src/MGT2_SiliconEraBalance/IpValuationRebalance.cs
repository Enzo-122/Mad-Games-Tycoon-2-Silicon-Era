using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;

namespace Mgt2SiliconEraBalance
{
    public sealed partial class SiliconEraBalancePlugin
    {
        private const long MaxSafeIpValuation = 1000000000000000L;
        private static ConfigEntry<bool> CfgEnableRevenueBasedIpValuation;
        private static ConfigEntry<float> CfgIpRevenueValuationMultiplier;
        private static readonly Dictionary<int, IpFranchise> IpFranchises = new Dictionary<int, IpFranchise>();
        private static mainScript _ipCacheOwner;
        private static gameScript[] _ipCacheGames;
        private static int _ipCacheYear, _ipCacheMonth, _ipCacheWeek;
        private static readonly MethodInfo VanillaIpValue = AccessTools.Method(typeof(gameScript), "GetIpWert");
        private static readonly MethodInfo EffectiveIpValue = AccessTools.Method(typeof(SiliconEraBalancePlugin), "GetEffectiveIpWert");
        private static readonly MethodInfo VanillaRound = AccessTools.Method(typeof(mainScript), "Round",
            new[] { typeof(float), typeof(int) });
        private static readonly MethodInfo FloatToString = AccessTools.Method(typeof(float), "ToString", Type.EmptyTypes);

        private struct IpFranchise
        {
            internal decimal Revenue;
            internal int TitleCount;
            internal long ReviewTotal;
            internal bool OnMarket;
            internal long LatestMonth;
        }

        private void BindIpValuation()
        {
            CfgEnableRevenueBasedIpValuation = Config.Bind("IpValuation", "EnableRevenueBasedIpValuation", true,
                "Value IPs using the earnings, reviews, and activity of their released games.");
            CfgIpRevenueValuationMultiplier = Config.Bind("IpValuation", "IpRevenueValuationMultiplier", 1.0f,
                new ConfigDescription("Multiplier applied to the franchise revenue valuation.",
                    new AcceptableValueRange<float>(0.25f, 3.0f)));
        }

        private static void ResetIpValuationCache()
        {
            _ipCacheOwner = null;
            _ipCacheGames = null;
            IpFranchises.Clear();
        }

        public static long GetEffectiveIpWert(gameScript g)
        {
            if (!g) return 0L;
            // The vanilla resolver requires an initialized game array when mainIP is set.
            if (!g.script_mainIP && g.mainIP != -1 && (!g.games_ || g.games_.arrayGamesScripts == null))
                return 0L;
            long vanillaValue = g.GetIpWert();
            if (CfgEnableRevenueBasedIpValuation != null && !CfgEnableRevenueBasedIpValuation.Value)
                return vanillaValue;

            // GetIpWert resolves script_mainIP through FindMainIpScript when necessary.
            gameScript root = g.script_mainIP ? g.script_mainIP : g;
            mainScript main = g.mS_ ? g.mS_ : root.mS_;
            return ApplyFranchiseIpValue(root, main, vanillaValue);
        }

        private static long ApplyFranchiseIpValue(gameScript root, mainScript main, long vanillaValue)
        {
            if ((CfgEnableRevenueBasedIpValuation != null && !CfgEnableRevenueBasedIpValuation.Value) ||
                !main || !main.games_ || main.games_.arrayGamesScripts == null || root.myID < 0)
                return vanillaValue;

            RefreshIpFranchises(main);
            IpFranchise franchise;
            if (!IpFranchises.TryGetValue(root.myID, out franchise) || franchise.Revenue <= 0)
                return vanillaValue;

            double points = float.IsNaN(root.ipPunkte) ? 0.0 : Math.Max(0.0, Math.Min(1000.0, root.ipPunkte));
            double prestige = 0.55 + 1.10 * points / 1000.0;
            double review = (double)franchise.ReviewTotal / franchise.TitleCount;
            double quality = review <= 75.0
                ? 0.75 + 0.25 * Math.Max(0.0, review - 60.0) / 15.0
                : 1.00 + 0.28 * Math.Min(15.0, review - 75.0) / 15.0;
            long ageMonths = CalendarMonth(main.year, main.month) - franchise.LatestMonth;
            double freshness = franchise.OnMarket || (ageMonths >= 0 && ageMonths <= 8 * 12) ? 1.20
                : franchise.LatestMonth > 0 && ageMonths >= 16 * 12 ? 0.82 : 1.00;
            float scale = CfgIpRevenueValuationMultiplier == null ? 1f : CfgIpRevenueValuationMultiplier.Value;
            if (float.IsNaN(scale)) scale = 1f;

            double revenueValue = (double)franchise.Revenue * 0.28 * prestige * quality * freshness * scale;
            long safeValue = (long)Math.Round(Math.Min(revenueValue, MaxSafeIpValuation));
            return Math.Max(vanillaValue, safeValue);
        }

        private static long CalendarMonth(int year, int month)
        {
            return (long)year * 12 + Math.Max(1, Math.Min(12, month));
        }

        private static void RefreshIpFranchises(mainScript main)
        {
            if (ReferenceEquals(_ipCacheOwner, main) && ReferenceEquals(_ipCacheGames, main.games_.arrayGamesScripts) &&
                _ipCacheYear == main.year &&
                _ipCacheMonth == main.month && _ipCacheWeek == main.week)
                return;

            IpFranchises.Clear();
            foreach (gameScript title in main.games_.arrayGamesScripts)
            {
                if (!title || title.inDevelopment || title.releaseDate > 0) continue;
                AddIpTitle(title.myID, title);
                if (title.mainIP != title.myID) AddIpTitle(title.mainIP, title);
            }
            _ipCacheOwner = main;
            _ipCacheGames = main.games_.arrayGamesScripts;
            _ipCacheYear = main.year;
            _ipCacheMonth = main.month;
            _ipCacheWeek = main.week;
        }

        private static void AddIpTitle(int id, gameScript title)
        {
            if (id < 0) return;
            IpFranchise franchise;
            IpFranchises.TryGetValue(id, out franchise);
            // Vanilla records subscription and in-app earnings in umsatzTotal as well as in their own fields.
            franchise.Revenue += (decimal)title.umsatzTotal + title.merchGesamtGewinn;
            franchise.TitleCount++;
            franchise.ReviewTotal += Math.Max(0, Math.Min(100, title.reviewTotal));
            franchise.OnMarket |= title.isOnMarket;
            if (title.date_year > 0)
                franchise.LatestMonth = Math.Max(franchise.LatestMonth, CalendarMonth(title.date_year, title.date_month));
            IpFranchises[id] = franchise;
        }

        private int PatchIpValuation()
        {
            MethodInfo[] targets =
            {
                AccessTools.Method(typeof(gameScript), "GetTooltipIP"),
                AccessTools.Method(typeof(Item_IpHandel_Buy), "SetData"),
                AccessTools.Method(typeof(Item_IpHandel_Sell), "SetData"),
                AccessTools.Method(typeof(Item_MyGames_MyIPs), "SetData"),
                AccessTools.Method(typeof(Menu_Result_IpVerkauf), "Init"),
                AccessTools.Method(typeof(Menu_W_IpHandel_Buy), "Init"),
                AccessTools.Method(typeof(Menu_Stats_ShowBestIPs), "ShowDaten"),
                AccessTools.Method(typeof(Menu_Stats_ShowMyIPs), "ShowDaten"),
                AccessTools.Method(typeof(Menu_W_IpHandel_Buy), "BUTTON_Yes")
            };
            var transpiler = new HarmonyMethod(typeof(SiliconEraBalancePlugin), "TranspileIpValuation");
            int patched = 0;
            foreach (MethodInfo target in targets)
            {
                if (target == null)
                {
                    Log.LogWarning("IP valuation could not find a vanilla display or trade method.");
                    continue;
                }
                try
                {
                    _harmony.Patch(target, transpiler: transpiler);
                    patched++;
                }
                catch (Exception ex)
                {
                    Log.LogWarning("IP valuation could not patch " + target.DeclaringType.Name + "." + target.Name + ": " + ex);
                }
            }
            Log.LogInfo("IP valuation patched " + patched + "/" + targets.Length + " vanilla call sites.");
            return patched;
        }

        private static IEnumerable<CodeInstruction> TranspileIpValuation(IEnumerable<CodeInstruction> instructions,
            ILGenerator generator, MethodBase original)
        {
            var code = new List<CodeInstruction>(instructions);
            int value = code.FindIndex(instruction => IsCallTo(instruction, VanillaIpValue));
            if (value < 0) throw new InvalidOperationException("GetIpWert call not found.");

            Type owner = original.DeclaringType;
            if (owner == typeof(Menu_W_IpHandel_Buy) && original.Name == "BUTTON_Yes")
                WidenIpPurchase(code, generator, value);
            else if (owner == typeof(Item_MyGames_MyIPs) || owner == typeof(Menu_Stats_ShowBestIPs) ||
                owner == typeof(Menu_Stats_ShowMyIPs))
                FormatIpMillions(code, generator, value, owner == typeof(Item_MyGames_MyIPs));

            SetIpInstruction(code[value], OpCodes.Call, EffectiveIpValue);
            return code;
        }

        private static void WidenIpPurchase(List<CodeInstruction> code, ILGenerator generator, int value)
        {
            MethodInfo pay = AccessTools.Method(typeof(mainScript), "Pay", new[] { typeof(long), typeof(int) });
            MethodInfo server = AccessTools.Method(typeof(mpCalls), "SERVER_Send_Payment",
                new[] { typeof(int), typeof(int), typeof(int), typeof(int), typeof(int) });
            MethodInfo client = AccessTools.Method(typeof(mpCalls), "CLIENT_Send_Payment",
                new[] { typeof(int), typeof(int), typeof(int), typeof(int) });
            int payCall = code.FindIndex(value, instruction => IsCallTo(instruction, pay));
            int serverCall = code.FindIndex(value, instruction => IsCallTo(instruction, server));
            int clientCall = code.FindIndex(value, instruction => IsCallTo(instruction, client));
            if (payCall < value + 7 || serverCall < payCall + 3 || clientCall < serverCall + 3 ||
                code[value + 1].opcode != OpCodes.Conv_I4 || code[value + 2].opcode != OpCodes.Stloc_0 ||
                code[payCall - 3].opcode != OpCodes.Ldloc_0 || code[payCall - 2].opcode != OpCodes.Conv_I8 ||
                code[serverCall - 2].opcode != OpCodes.Ldloc_0 || code[serverCall - 1].opcode != OpCodes.Ldc_I4_0 ||
                code[clientCall - 2].opcode != OpCodes.Ldloc_0 || code[clientCall - 1].opcode != OpCodes.Ldc_I4_0)
                throw new InvalidOperationException("Unexpected IP purchase IL.");

            LocalBuilder cost = generator.DeclareLocal(typeof(long));
            SetIpInstruction(code[value + 1], OpCodes.Nop, null);
            SetIpInstruction(code[value + 2], OpCodes.Stloc, cost);
            SetIpInstruction(code[payCall - 3], OpCodes.Ldloc, cost);
            SetIpInstruction(code[payCall - 2], OpCodes.Nop, null);
            SetIpInstruction(code[clientCall - 2], OpCodes.Ldloc, cost);
            SetIpInstruction(code[serverCall - 2], OpCodes.Ldloc, cost);
            MethodInfo clamp = AccessTools.Method(typeof(SiliconEraBalancePlugin), "ClampIpPaymentForNetwork");
            code.Insert(clientCall - 1, new CodeInstruction(OpCodes.Call, clamp));
            code.Insert(serverCall - 1, new CodeInstruction(OpCodes.Call, clamp));
        }

        private static int ClampIpPaymentForNetwork(long cost)
        {
            return (int)Math.Min(cost, (long)int.MaxValue);
        }

        private static void FormatIpMillions(List<CodeInstruction> code, ILGenerator generator, int value, bool isListItem)
        {
            int round = code.FindIndex(value, instruction => IsCallTo(instruction, VanillaRound));
            int amountStart = round - (isListItem ? 6 : 4);
            if (amountStart <= value + 2 || round + 3 >= code.Count ||
                code[value + 1].opcode != OpCodes.Conv_R4 ||
                code[value + 2].opcode != (isListItem ? OpCodes.Stloc_0 : OpCodes.Stloc_1) ||
                code[amountStart].opcode != OpCodes.Ldarg_0 ||
                code[round - 1].opcode != OpCodes.Ldc_I4_2 || !IsCallTo(code[round + 3], FloatToString))
                throw new InvalidOperationException("Unexpected IP display IL.");

            if (!isListItem)
            {
                if (code[value + 3].opcode != OpCodes.Ldloc_1 || code[value + 4].opcode != OpCodes.Ldc_R4 ||
                    code[value + 5].opcode != OpCodes.Div || code[value + 6].opcode != OpCodes.Stloc_1)
                    throw new InvalidOperationException("Unexpected IP statistics IL.");
                for (int i = value + 3; i <= value + 6; i++)
                    SetIpInstruction(code[i], OpCodes.Nop, null);
            }

            LocalBuilder amount = generator.DeclareLocal(typeof(long));
            SetIpInstruction(code[value + 1], OpCodes.Nop, null);
            SetIpInstruction(code[value + 2], OpCodes.Stloc, amount);
            SetIpInstruction(code[amountStart], OpCodes.Ldloc, amount);
            SetIpInstruction(code[amountStart + 1], OpCodes.Call,
                AccessTools.Method(typeof(SiliconEraBalancePlugin), "FormatIpMillionsValue"));
            for (int i = amountStart + 2; i <= round + 3; i++)
                SetIpInstruction(code[i], OpCodes.Nop, null);
        }

        private static string FormatIpMillionsValue(long amount)
        {
            // Retain the original localized "millions" suffix and format directly from the Int64.
            return Math.Round(amount / 1000000m, 2).ToString("#,0.##");
        }

        private static bool IsCallTo(CodeInstruction instruction, MethodInfo method)
        {
            return method != null && (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt) &&
                Equals(instruction.operand, method);
        }

        private static void SetIpInstruction(CodeInstruction instruction, OpCode opcode, object operand)
        {
            // Keep labels and exception blocks on the original instruction.
            instruction.opcode = opcode;
            instruction.operand = operand;
        }
    }
}
