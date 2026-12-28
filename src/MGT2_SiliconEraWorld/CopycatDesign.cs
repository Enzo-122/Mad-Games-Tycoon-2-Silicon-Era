using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal static partial class CopycatEngine
    {
        internal sealed class Design
        {
            internal bool[] Selected, Research;
            internal int Locked, Incompatible, Inherited;
            internal long Fee;
        }

        private sealed class Draft
        {
            internal Menu_DevGame Menu;
            internal mainScript Main;
            internal CopycatRecord Record;
            internal bool[] Research;
            internal gameScript Created;
            internal int PreviousTask;
        }

        private static readonly FieldInfo MenuMain = AccessTools.Field(typeof(Menu_DevGame), "mS_");
        private static readonly FieldInfo MenuRoom = AccessTools.Field(typeof(Menu_DevGame), "rS_");
        private static readonly FieldInfo MenuGenres = AccessTools.Field(typeof(Menu_DevGame), "genres_");
        private static readonly FieldInfo MenuThemes = AccessTools.Field(typeof(Menu_DevGame), "themes_");
        private static readonly FieldInfo MenuResearch = AccessTools.Field(typeof(Menu_DevGame), "forschungSonstiges_");
        private static readonly int[] ScopeResearch = { -1, 0, 1, 2, 3, 40 };
        private static readonly MethodInfo DevCosts = AccessTools.Method(typeof(Menu_DevGame), "CalcDevCosts");
        private static readonly MethodInfo FeatureTotal = AccessTools.Method(typeof(Menu_DevGame), "UpdateGesamtGameplayFeatures");
        private static readonly MethodInfo InitFeatures = AccessTools.Method(typeof(Menu_DevGame), "Init_GameplayFeatures");
        private static Draft _draft, _starting;

        internal static void Install(Harmony harmony)
        {
            Patch(harmony, typeof(Menu_DevGame), "BUTTON_Start", "BeforeStart", "AfterStart", "FinishStart");
            Patch(harmony, typeof(games), "CreateNewGame", null, "CaptureNewGame");
            Patch(harmony, typeof(taskGame), "Abbrechen", "BeforeCancel", "AfterCancel");
            Patch(harmony, typeof(gameScript), "SetOnMarket", "KeepWithdrawn", null);
            harmony.Patch(AccessTools.Method(typeof(Menu_DevGame), "Init_GameplayFeatures"),
                transpiler: new HarmonyMethod(typeof(CopycatEngine), "TemporaryResearch"));
        }

        private static void Patch(Harmony h, Type type, string method, string before, string after, string finalizer = null)
        {
            h.Patch(AccessTools.Method(type, method), before == null ? null : new HarmonyMethod(typeof(CopycatEngine), before),
                after == null ? null : new HarmonyMethod(typeof(CopycatEngine), after),
                finalizer: finalizer == null ? null : new HarmonyMethod(typeof(CopycatEngine), finalizer));
        }

        internal static mainScript DesignMain(Menu_DevGame menu) { return menu ? (mainScript)MenuMain.GetValue(menu) : null; }

        private static roomScript Room(Menu_DevGame menu) { return (roomScript)MenuRoom.GetValue(menu); }

        private static gameplayFeatures MenuFeatures(Menu_DevGame menu)
        {
            mainScript main = DesignMain(menu);
            return main ? main.gF_ : null;
        }

        internal static bool IsNewDesign(Menu_DevGame menu)
        {
            return menu && menu.typ_standard && menu.g_portIP < 0 && !menu.typ_contractGame &&
                !menu.typ_addon && !menu.typ_mmoaddon && !menu.typ_addonStandalone &&
                !menu.typ_bundle && !menu.typ_budget && !menu.typ_remaster;
        }

        internal static void ResetDesign()
        {
            _draft = _starting = null;
        }

        internal static bool HasDraft(Menu_DevGame menu) { return _draft != null && _draft.Menu == menu; }

        internal static string DraftName(Menu_DevGame menu)
        {
            return HasDraft(menu) ? _draft.Record.SourceName : "";
        }

        internal static void ClearDraft(Menu_DevGame menu, bool removeTemporary)
        {
            if (!HasDraft(menu)) return;
            Draft draft = _draft;
            _draft = null;
            if (!removeTemporary || !CanAct(draft.Main)) return;
            bool[] selected = menu.g_GameGameplayFeatures;
            for (int i = 0; i < Count(selected, draft.Research); i++)
                if (draft.Research[i] && selected[i] && !MenuFeatures(menu).IsErforscht(i)) selected[i] = false;
            RefreshFeatures(menu);
        }

        private static int Count(bool[] first, bool[] second)
        {
            return first == null || second == null ? 0 : Math.Min(first.Length, second.Length);
        }

        private static bool Fits(Menu_DevGame menu, gameScript source)
        {
            genres g = (genres)MenuGenres.GetValue(menu);
            themes t = (themes)MenuThemes.GetValue(menu);
            return g && g.genres_LEVEL != null && t && t.themes_LEVEL != null &&
                source.maingenre >= 0 && source.maingenre < g.genres_LEVEL.Length &&
                source.subgenre >= -1 && source.subgenre < g.genres_LEVEL.Length &&
                source.gameMainTheme >= 0 && source.gameMainTheme < t.themes_LEVEL.Length &&
                source.gameSubTheme >= -1 && source.gameSubTheme < t.themes_LEVEL.Length &&
                source.Designschwerpunkt != null && menu.g_Designschwerpunkt != null &&
                source.Designausrichtung != null && menu.g_Designausrichtung != null &&
                source.Designschwerpunkt.Length >= menu.g_Designschwerpunkt.Length &&
                source.Designausrichtung.Length >= menu.g_Designausrichtung.Length && menu.g_GameGameplayFeatures != null &&
                SlidersFit(source.Designschwerpunkt, menu.g_Designschwerpunkt.Length, 40) &&
                SlidersFit(source.Designausrichtung, menu.g_Designausrichtung.Length, -1);
        }

        private static bool SlidersFit(int[] values, int slots, int requiredTotal)
        {
            int total = 0;
            for (int i = 0; i < slots; i++)
            {
                if (values[i] < 0 || values[i] > 10) return false;
                total += values[i];
            }
            return requiredTotal < 0 || total == requiredTotal;
        }

        internal static Design Plan(Menu_DevGame menu, gameScript target, bool buyResearch)
        {
            var result = new Design();
            bool[] current = menu.g_GameGameplayFeatures;
            int length = current == null ? 0 : current.Length;
            result.Selected = new bool[length];
            result.Research = new bool[length];
            if (!target || !MenuFeatures(menu)) return result;

            gameplayFeatures database = MenuFeatures(menu);
            int copiedMax = Count(current, target.gameGameplayFeatures);
            int[] dependencies = database.gameplayFeatures_NEED_GAMEPLAY_FEATURE;
            var platformLocks = database.gameplayFeatures_LOCKPLATFORM;
            var dropdown = menu.uiObjects.Length > 146 ? menu.uiObjects[146].GetComponent<UnityEngine.UI.Dropdown>() : null;
            int platform = dropdown && dropdown.value == 4 ? 4 : dropdown && dropdown.value == 5 ? 3 : -1;
            for (int i = 0; i < copiedMax; i++)
            {
                if (!target.gameGameplayFeatures[i]) continue;
                if (platform >= 0 && platformLocks != null && platform < platformLocks.GetLength(1) &&
                    i < platformLocks.GetLength(0) && platformLocks[i, platform])
                {
                    result.Incompatible++;
                    continue;
                }
                bool researched = database.IsErforscht(i);
                if (!researched) result.Locked++;
                if (!researched && (!buyResearch || database.gameplayFeatures_LEVEL == null ||
                    i >= database.gameplayFeatures_LEVEL.Length)) continue;
                result.Selected[i] = true;
                result.Research[i] = !researched;
            }

            bool removed;
            do
            {
                removed = false;
                for (int i = 0; i < copiedMax; i++)
                {
                    if (!result.Selected[i] || dependencies == null || i >= dependencies.Length) continue;
                    int requires = dependencies[i];
                    if (requires < 0 || (requires < result.Selected.Length && result.Selected[requires])) continue;
                    result.Selected[i] = result.Research[i] = false;
                    result.Incompatible++;
                    removed = true;
                }
            }
            while (removed);

            for (int i = 0; i < copiedMax; i++)
            {
                if (result.Selected[i]) result.Inherited++;
                if (result.Research[i]) result.Fee += FeatureFee(database, i);
            }
            return result;
        }

        private static long FeatureFee(gameplayFeatures database, int id)
        {
            return 1250L + 350L * Mathf.Clamp(database.gameplayFeatures_LEVEL[id], 0, 20);
        }

        private static void RefreshFeatures(Menu_DevGame menu)
        {
            DevCosts.Invoke(menu, null);
            menu.GetGesamtDevPoints();
            FeatureTotal.Invoke(menu, null);
            InitFeatures.Invoke(menu, null);
        }

        private static bool RefreshPriorities(Menu_DevGame menu, gameScript source)
        {
            int[] priorities = { source.gameAP_Gameplay, source.gameAP_Grafik, source.gameAP_Sound, source.gameAP_Technik };
            // These sliders store five-percent units. Use the native balanced defaults for invalid NPC data.
            bool inherited = SlidersFit(priorities, priorities.Length, 20);
            for (int i = 0; i < priorities.Length; i++)
                menu.uiObjects[97 + i].GetComponent<UnityEngine.UI.Slider>().value = inherited ? priorities[i] : 5;
            menu.SetAP_Gameplay();
            menu.SetAP_Grafik();
            menu.SetAP_Sound();
            menu.SetAP_Technik();
            return inherited;
        }

        private static int NewSize(Menu_DevGame menu, int inherited)
        {
            int[] limits = menu.maxFeatures_gameSize;
            if (limits == null || menu.g_GameSize < 0 || menu.g_GameSize >= limits.Length) return -1;
            if (limits[menu.g_GameSize] >= inherited) return menu.g_GameSize;
            var research = (forschungSonstiges)MenuResearch.GetValue(menu);
            int max = Math.Min(limits.Length, ScopeResearch.Length);
            for (int size = menu.g_GameSize + 1; size < max; size++)
                if (limits[size] >= inherited && research && research.IsErforscht(ScopeResearch[size])) return size;
            return -1;
        }

        internal static bool Apply(Menu_DevGame menu, gameScript source, CopycatMode mode, bool research, out string notice)
        {
            notice = Text("当前立项不能使用借鉴方案。", "Reverse engineering is unavailable for this project.");
            mainScript main = DesignMain(menu);
            if (!CanAct(main) || !IsNewDesign(menu) || !IsTarget(main, source, 0, 0, 0) || !Fits(menu, source)) return false;
            Design plan = Plan(menu, source, research);
            if (plan.Fee > 0 && main.money < plan.Fee)
            {
                notice = Text("现金不足以研究所选玩法特性。", "Insufficient cash to research the selected gameplay features.");
                return false;
            }
            int size = NewSize(menu, plan.Inherited);
            if (size < 0)
            {
                notice = Text("当前已解锁的项目规模容不下这些特性。可关闭临时研究或选择另一款原作。",
                    "The unlocked project sizes cannot fit these features. Turn off temporary research or choose another source.");
                return false;
            }

            publisherScript studio = Studio(main, source.developerID);
            _draft = new Draft {
                Menu = menu, Main = main, Research = plan.Research,
                Record = new CopycatRecord {
                    Mode = mode, SourceId = source.myID, SourceName = source.GetNameSimple(), SourceScore = source.reviewTotal,
                    StudioId = source.developerID, StudioName = studio.GetName()
                }
            };
            int previousSize = menu.g_GameSize;
            menu.SetMainGenre(source.maingenre);
            menu.SetSubGenre(source.subgenre);
            menu.SetMainTheme(source.gameMainTheme);
            menu.SetSubTheme(source.gameSubTheme);
            menu.CopyDesignSettings(source);
            // Native slider callbacks can round values while populating the display.
            Array.Copy(source.Designschwerpunkt, menu.g_Designschwerpunkt, menu.g_Designschwerpunkt.Length);
            Array.Copy(source.Designausrichtung, menu.g_Designausrichtung, menu.g_Designausrichtung.Length);
            menu.UpdateDesignSettings();
            bool inheritedPriorities = RefreshPriorities(menu, source);
            Array.Copy(plan.Selected, menu.g_GameGameplayFeatures, plan.Selected.Length);
            if (size > previousSize) menu.SetGameSize(size);
            RefreshFeatures(menu);
            notice = string.Format(Text("已套用《{0}》的设计。开始开发后生效。继承 {1} 项，跳过 {2} 项。",
                "Design applied from {0}. It takes effect when development starts. {1} inherited, {2} skipped."),
                _draft.Record.SourceName, plan.Inherited, TotalOn(source.gameGameplayFeatures) - plan.Inherited);
            if (plan.Fee > 0)
                notice += " " + string.Format(Text("立项时支付至多 {0} 研究费。", "The project will pay up to {0} for temporary research."), main.GetMoney(plan.Fee, true));
            if (size > previousSize)
                notice += " " + Text("已提高项目规模以容纳这些特性。", "Project scope increased to fit these features.");
            if (!inheritedPriorities)
                notice += " " + Text("原作工作重点数据无效，已使用原版均衡配比。", "The source's work priorities were invalid. Native balanced priorities were used.");
            return true;
        }

        internal static int TotalOn(bool[] features)
        {
            if (features == null) return 0;
            int total = 0;
            foreach (bool enabled in features) if (enabled) total++;
            return total;
        }

        private static long SelectedFee(Draft draft, bool[] features)
        {
            gameplayFeatures database = MenuFeatures(draft.Menu);
            long fee = 0;
            for (int i = 0; i < Count(features, draft.Research); i++)
                if (features[i] && draft.Research[i] && !database.IsErforscht(i))
                    fee += FeatureFee(database, i);
            return fee;
        }

        private static bool BeforeStart(Menu_DevGame __instance, out Draft __state)
        {
            __state = null;
            if (!HasDraft(__instance)) return true;
            Draft draft = _draft;
            if (!CanAct(draft.Main) || !IsNewDesign(__instance))
            {
                MenuMessage(draft.Main, Text("当前模式已关闭逆向研究。请重新打开立项菜单。", "Reverse engineering is disabled here. Reopen the development menu."));
                return false;
            }
            if (!Room(__instance)) return false;
            long fee = SelectedFee(draft, __instance.g_GameGameplayFeatures);
            if (fee > 0 && Math.Max(0, (int)DevCosts.Invoke(__instance, null)) + fee > draft.Main.money)
            {
                MenuMessage(draft.Main, Text("现金不足以同时支付开发与逆向研究费。", "Insufficient cash to cover both development and temporary research."));
                return false;
            }
            draft.Created = null;
            draft.PreviousTask = Room(__instance).taskID;
            _starting = __state = draft;
            return true;
        }

        private static void MenuMessage(mainScript main, string message)
        {
            if (main.guiMain_) main.guiMain_.MessageBox(message, false);
        }

        private static void CaptureNewGame(gameScript __result)
        {
            if (_starting != null && __result && _starting.Created == null) _starting.Created = __result;
        }

        private static void AfterStart(Menu_DevGame __instance, Draft __state)
        {
            if (__state == null || !__state.Created || !CanAct(__state.Main) || !Room(__instance) ||
                Room(__instance).taskID == __state.PreviousTask) return;
            gameScript game = __state.Created;
            if (!game.inDevelopment || game.developerID != __state.Main.myID) return;
            long fee = SelectedFee(__state, game.gameGameplayFeatures);
            if (fee > 0)
            {
                __state.Main.Pay(fee, 12);
                game.costs_entwicklung += fee;
            }
            CopycatRecord record = __state.Record;
            record.GameId = game.myID;
            record.GameName = game.GetNameSimple();
            record.Started = Commerce.Week(__state.Main);
            WorldState.Copycats[record.GameId] = record;
            StudioReputationEngine.Observe(__state.Main, "copycat.borrow", record.GameName, -1);
            _draft = null;
        }

        private static Exception FinishStart(Draft __state, Exception __exception)
        {
            if (__state != null && _starting == __state) _starting = null;
            return __exception;
        }

        private static void BeforeCancel(taskGame __instance, out CopycatRecord __state)
        {
            __state = null;
            if (!__instance) return;
            gameScript game = __instance.gS_;
            if (!game) game = Find(SiliconEraWorldPlugin.GetMainCached(), __instance.gameID);
            if (game && OpinionEngine.CanWrite(game.mS_)) WorldState.Copycats.TryGetValue(game.myID, out __state);
        }

        private static void AfterCancel(CopycatRecord __state)
        {
            if (__state != null && __state.Released < 0) WorldState.Copycats.Remove(__state.GameId);
        }

        private static bool KeepWithdrawn(gameScript __instance)
        {
            if (!__instance || !Commerce.CanAct(__instance.mS_)) return true;
            CopycatRecord record;
            return !WorldState.Copycats.TryGetValue(__instance.myID, out record) || record.Case != CopycatCase.Withdrawn;
        }

        private static IEnumerable<CodeInstruction> TemporaryResearch(IEnumerable<CodeInstruction> code)
        {
            var original = AccessTools.Method(typeof(gameplayFeatures), "IsErforscht");
            var replacement = AccessTools.Method(typeof(CopycatEngine), "ResearchedForProject");
            foreach (CodeInstruction part in code)
            {
                if (!part.Calls(original)) { yield return part; continue; }
                var menu = new CodeInstruction(OpCodes.Ldarg_0);
                menu.labels.AddRange(part.labels);
                menu.blocks.AddRange(part.blocks);
                yield return menu;
                yield return new CodeInstruction(OpCodes.Call, replacement);
            }
        }

        private static bool ResearchedForProject(gameplayFeatures database, int feature, Menu_DevGame menu)
        {
            return database.IsErforscht(feature) || (HasDraft(menu) && CanAct(_draft.Main) &&
                feature >= 0 && feature < _draft.Research.Length && _draft.Research[feature]);
        }
    }
}
