using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Mgt2PerfFix
{
    internal static class SalesBatchPerformance
    {
        private sealed class Batch
        {
            internal readonly games Owner;
            internal readonly Batch Previous;
            internal Dictionary<int, gameTab[]> Tabs;
            internal bool ChartProbed;
            internal Menu_Statistics_WochenCharts Chart;
            internal Menu_Statistics_WochenCharts PendingChart;
            internal gameScript[] IndexedGames;
            internal Dictionary<int, gameScript> Originals;

            internal Batch(games owner, Batch previous)
            {
                Owner = owner;
                Previous = previous;
            }

            internal void IndexTabs()
            {
                var groups = new Dictionary<int, List<gameTab>>();
                foreach (gameTab tab in Object.FindObjectsOfType<gameTab>())
                {
                    if (!tab) continue;
                    List<gameTab> group;
                    if (!groups.TryGetValue(tab.gameID, out group))
                    {
                        group = new List<gameTab>();
                        groups.Add(tab.gameID, group);
                    }
                    group.Add(tab);
                }

                Tabs = new Dictionary<int, gameTab[]>(groups.Count);
                foreach (var pair in groups) Tabs.Add(pair.Key, pair.Value.ToArray());
            }

            internal void IndexOriginals(gameScript[] source)
            {
                var index = new Dictionary<int, gameScript>(source.Length);
                foreach (gameScript game in source)
                {
                    // The original loop assigns on every match, so the last live match wins.
                    if (game) index[game.myID] = game;
                }
                Originals = index;
                IndexedGames = source;
            }
        }

        [ThreadStatic] private static Batch _batch;
        private static readonly gameTab[] EmptyTabs = new gameTab[0];
        private static Action<Menu_Statistics_WochenCharts> _setChartData;

        internal static void Install(Harmony harmony)
        {
            MethodInfo sellAll = AccessTools.Method(typeof(games), "SellAllGames", Type.EmptyTypes);
            if (sellAll == null) return;

            MethodInfo chartData = AccessTools.Method(typeof(Menu_Statistics_WochenCharts), "SetData", Type.EmptyTypes);
            if (chartData != null)
            {
                _setChartData = (Action<Menu_Statistics_WochenCharts>)Delegate.CreateDelegate(
                    typeof(Action<Menu_Statistics_WochenCharts>), chartData, false);
                if (_setChartData == null) Debug.LogWarning("[PerfFix] Weekly sales chart delegate could not bind.");
            }

            harmony.Patch(sellAll, prefix: Hook("BeginSales", Priority.Last),
                postfix: Hook("FlushChart", Priority.Last), finalizer: Hook("EndSales", Priority.First));

            PatchSalesPostfix(harmony, "MiyoMods.GameSalesPatch");
            PatchSalesPostfix(harmony, "MiyoMods.IndieStudioSalesPatch");
            Type dlc = AccessTools.TypeByName("MGT2_plugin_modification.Mod1");
            if (dlc != null)
            {
                MethodInfo prefix = AccessTools.Method(dlc, "DLCAmountNoSubSale",
                    new[] { typeof(gameScript), typeof(int).MakeByRefType() });
                if (prefix != null) harmony.Patch(prefix, transpiler: Hook("CacheDlcOriginal", Priority.Normal));
            }

            MethodInfo tabInit = AccessTools.Method(typeof(gameTab), "Init", new[] { typeof(int) });
            if (tabInit != null) harmony.Patch(tabInit, postfix: Hook("RememberTab", Priority.Last));
            MethodInfo chartEnable = AccessTools.Method(typeof(Menu_Statistics_WochenCharts), "OnEnable", Type.EmptyTypes);
            if (chartEnable != null) harmony.Patch(chartEnable, postfix: Hook("RememberChart", Priority.Last));
        }

        private static HarmonyMethod Hook(string name, int priority)
        {
            return new HarmonyMethod(typeof(SalesBatchPerformance), name) { priority = priority };
        }

        private static void PatchSalesPostfix(Harmony harmony, string typeName)
        {
            Type type = AccessTools.TypeByName(typeName);
            if (type == null) return;
            Type state = AccessTools.Inner(type, "SalesState");
            MethodInfo target = state == null ? null : AccessTools.Method(type, "Postfix", new[] { typeof(gameScript), state });
            if (target != null) harmony.Patch(target, transpiler: Hook("CacheSalesUi", Priority.Normal));
        }

        private static void BeginSales(games __instance, out Batch __state)
        {
            __state = new Batch(__instance, _batch);
            _batch = __state;
        }

        private static void EndSales(Batch __state)
        {
            if (__state != null && ReferenceEquals(_batch, __state)) _batch = __state.Previous;
        }

        private static gameTab[] FindSalesTabs(gameScript game)
        {
            Batch batch = _batch;
            if (batch == null) return Object.FindObjectsOfType<gameTab>();
            if (batch.Tabs == null) batch.IndexTabs();

            gameTab[] tabs;
            return batch.Tabs.TryGetValue(game.myID, out tabs) ? tabs : EmptyTabs;
        }

        private static void RefreshSalesTab(gameTab tab)
        {
            if (_batch == null || (tab && tab.gameObject.activeInHierarchy)) tab.UpdateData();
        }

        private static void RememberTab(gameTab __instance)
        {
            Batch batch = _batch;
            if (batch == null || batch.Tabs == null || !__instance.gameObject.activeInHierarchy) return;

            gameTab[] group;
            if (!batch.Tabs.TryGetValue(__instance.gameID, out group)) group = EmptyTabs;
            if (Array.IndexOf(group, __instance) >= 0) return;
            var tabs = new gameTab[group.Length + 1];
            Array.Copy(group, tabs, group.Length);
            tabs[group.Length] = __instance;
            Array.Sort(tabs, (left, right) => left.GetInstanceID().CompareTo(right.GetInstanceID()));
            batch.Tabs[__instance.gameID] = tabs;
        }

        private static Menu_Statistics_WochenCharts FindChart()
        {
            Batch batch = _batch;
            if (batch == null) return Object.FindObjectOfType<Menu_Statistics_WochenCharts>();

            if (!batch.ChartProbed || (!ReferenceEquals(batch.Chart, null)
                && (!batch.Chart || !batch.Chart.gameObject.activeInHierarchy)))
            {
                batch.Chart = Object.FindObjectOfType<Menu_Statistics_WochenCharts>();
                batch.ChartProbed = true;
            }
            return batch.Chart;
        }

        private static void RememberChart(Menu_Statistics_WochenCharts __instance)
        {
            Batch batch = _batch;
            if (batch == null || !batch.ChartProbed) return;
            if (!batch.Chart || !batch.Chart.gameObject.activeInHierarchy
                || __instance.GetInstanceID() < batch.Chart.GetInstanceID()) batch.Chart = __instance;
        }

        private static void RefreshChart(Menu_Statistics_WochenCharts chart)
        {
            Batch batch = _batch;
            if (batch == null)
            {
                SetChartData(chart);
                return;
            }
            batch.PendingChart = chart;
        }

        private static void FlushChart(Batch __state)
        {
            if (__state == null || !__state.PendingChart) return;
            Menu_Statistics_WochenCharts chart = __state.PendingChart;
            if (chart.gameObject.activeInHierarchy) SetChartData(chart);
        }

        private static void SetChartData(Menu_Statistics_WochenCharts chart)
        {
            try
            {
                _setChartData(chart);
            }
            catch (Exception error)
            {
                // MiyoMods originally invokes SetData with MethodInfo.Invoke.
                throw new TargetInvocationException(error);
            }
        }

        private static bool TryResolveDlcOriginal(gameScript dlc)
        {
            Batch batch = _batch;
            if (batch == null || !ReferenceEquals(batch.Owner, dlc.games_)) return false;
            gameScript[] source = batch.Owner.arrayGamesScripts;
            if (source == null) return false;
            if (!ReferenceEquals(batch.IndexedGames, source)) batch.IndexOriginals(source);

            gameScript original;
            if (!batch.Originals.TryGetValue(dlc.originalGameID, out original)) return true;
            if (!original || original.myID != dlc.originalGameID)
            {
                batch.IndexOriginals(source);
                if (!batch.Originals.TryGetValue(dlc.originalGameID, out original)) return true;
            }

            dlc.script_vorgaenger = original;
            return true;
        }

        private static IEnumerable<CodeInstruction> CacheSalesUi(IEnumerable<CodeInstruction> input, MethodBase original)
        {
            var code = new List<CodeInstruction>(input);
            int lookup = code.FindIndex(instruction => IsObjectLookup(instruction, "FindObjectsOfType", typeof(gameTab[])));
            MethodInfo update = AccessTools.Method(typeof(gameTab), "UpdateData", Type.EmptyTypes);
            int redraw = code.FindIndex(instruction => instruction.Calls(update));
            if (lookup < 0 || redraw <= lookup)
                return Unmatched(code, original, "game tabs");

            int chart = code.FindIndex(instruction =>
                IsObjectLookup(instruction, "FindObjectOfType", typeof(Menu_Statistics_WochenCharts)));
            if (chart >= 0 && _setChartData != null && !ReplaceChartRefresh(code, chart))
                Unmatched(code, original, "weekly charts");

            var loadGame = new CodeInstruction(OpCodes.Ldarg_0);
            loadGame.labels.AddRange(code[lookup].labels);
            loadGame.blocks.AddRange(code[lookup].blocks);
            code[lookup].labels.Clear();
            code[lookup].blocks.Clear();
            code[lookup].operand = AccessTools.Method(typeof(SalesBatchPerformance), "FindSalesTabs");
            code[redraw].opcode = OpCodes.Call;
            code[redraw].operand = AccessTools.Method(typeof(SalesBatchPerformance), "RefreshSalesTab");
            code.Insert(lookup, loadGame);
            return code;
        }

        private static bool IsObjectLookup(CodeInstruction instruction, string name, Type result)
        {
            var method = instruction.operand as MethodInfo;
            return instruction.opcode == OpCodes.Call && method != null && method.IsGenericMethod
                && method.DeclaringType == typeof(Object) && method.Name == name
                && method.ReturnType == result && method.GetParameters().Length == 0;
        }

        private static bool ReplaceChartRefresh(List<CodeInstruction> code, int chart)
        {
            // Keep MiyoMods' null/active checks. Only the verified reflection tail is replaced.
            MethodInfo invoke = AccessTools.Method(typeof(MethodBase), "Invoke", new[] { typeof(object), typeof(object[]) });
            MethodInfo getMethod = AccessTools.Method(typeof(Type), "GetMethod", new[] { typeof(string), typeof(BindingFlags) });
            int start = code.FindIndex(chart + 1, instruction =>
                instruction.opcode == OpCodes.Ldtoken && Equals(instruction.operand, typeof(Menu_Statistics_WochenCharts)));
            if (start < 0 || start + 15 >= code.Count || code[start + 2].opcode != OpCodes.Ldstr
                || !Equals(code[start + 2].operand, "SetData") || !code[start + 4].Calls(getMethod)
                || code[start + 11].opcode != OpCodes.Ldloc_S || code[start + 12].opcode != OpCodes.Ldnull
                || !code[start + 13].Calls(invoke) || code[start + 14].opcode != OpCodes.Pop
                || code[start + 15].opcode != OpCodes.Ret) return false;

            for (int i = start; i <= start + 14; i++)
                if (code[i].labels.Count != 0 || code[i].blocks.Count != 0) return false;

            code[chart].operand = AccessTools.Method(typeof(SalesBatchPerformance), "FindChart");
            code[start] = new CodeInstruction(code[start + 11].opcode, code[start + 11].operand);
            code[start + 1] = new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SalesBatchPerformance), "RefreshChart"));
            for (int i = start + 2; i <= start + 14; i++) code[i] = new CodeInstruction(OpCodes.Nop);
            return true;
        }

        private static IEnumerable<CodeInstruction> CacheDlcOriginal(IEnumerable<CodeInstruction> input, MethodBase original)
        {
            var code = new List<CodeInstruction>(input);
            FieldInfo predecessor = AccessTools.Field(typeof(gameScript), "script_vorgaenger");
            FieldInfo array = AccessTools.Field(typeof(games), "arrayGamesScripts");
            FieldInfo originalId = AccessTools.Field(typeof(gameScript), "originalGameID");
            int guardField = code.FindIndex(instruction => instruction.opcode == OpCodes.Ldfld && Equals(instruction.operand, predecessor));
            int arrayField = code.FindIndex(instruction => instruction.opcode == OpCodes.Ldfld && Equals(instruction.operand, array));
            if (guardField < 0 || arrayField <= guardField) return Unmatched(code, original, "DLC predecessor loop");
            int guard = code.FindIndex(guardField + 1, arrayField - guardField - 1, instruction =>
                instruction.opcode == OpCodes.Brfalse || instruction.opcode == OpCodes.Brfalse_S);
            if (guard < 0 || !(code[guard].operand is Label)) return Unmatched(code, original, "DLC predecessor guard");
            var target = (Label)code[guard].operand;
            int end = code.FindIndex(instruction => instruction.labels.Contains(target));
            if (end <= arrayField || end + 1 >= code.Count || code[end].opcode != OpCodes.Ldarg_0
                || code[end + 1].opcode != OpCodes.Ldfld || !Equals(code[end + 1].operand, predecessor))
                return Unmatched(code, original, "DLC predecessor loop exit");

            List<CodeInstruction> loop = code.GetRange(guard + 1, end - guard - 1);
            if (loop.FindAll(i => i.opcode == OpCodes.Ldfld && Equals(i.operand, array)).Count != 4
                || loop.FindAll(i => i.opcode == OpCodes.Ldfld && Equals(i.operand, originalId)).Count != 1
                || loop.FindAll(i => i.opcode == OpCodes.Stfld && Equals(i.operand, predecessor)).Count != 1)
                return Unmatched(code, original, "DLC predecessor loop body");

            // A hit or a known missing ID skips only the scan. Config, type, and amountAddons
            // save/restore stay in the original patch. Calls outside the sales batch use the loop.
            code[guard].opcode = OpCodes.Brfalse;
            code.InsertRange(guard + 1, new[]
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SalesBatchPerformance), "TryResolveDlcOriginal")),
                new CodeInstruction(OpCodes.Brtrue, target)
            });
            return code;
        }

        private static IEnumerable<CodeInstruction> Unmatched(List<CodeInstruction> code, MethodBase original, string site)
        {
            Debug.LogWarning("[PerfFix] Could not match " + site + " in " + original.DeclaringType.FullName + "." + original.Name);
            return code;
        }
    }
}
