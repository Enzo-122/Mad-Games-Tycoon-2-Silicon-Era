using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraBalance
{
    public sealed partial class SiliconEraBalancePlugin
    {
        private const int QuadrupleAGameSize = 5;
        private const float FullPriceFeaturePoints = 160f;

        private int InstallDevelopmentSmoothing()
        {
            int count = 0;
            if (PatchMethod(AccessTools.Method(typeof(gameScript), "GetGesamtDevPoints"), null,
                "Postfix_SmoothProjectEstimate")) count++;
            if (PatchMethod(AccessTools.Method(typeof(Menu_DevGame), "GetGesamtDevPoints"), null,
                "Postfix_SmoothDesignEstimate")) count++;
            if (PatchMethod(AccessTools.Method(typeof(gameScript), "FindNextFeatureForDevelopment"), null,
                "Postfix_SmoothNextFeature")) count++;
            if (PatchMethod(AccessTools.Method(typeof(Menu_Dev_ChangeGameplayFeatures), "BUTTON_Ok"),
                "Prefix_SmoothFeatureChanges", "Postfix_SmoothFeatureChanges")) count++;
            if (PatchMethod(AccessTools.Method(typeof(taskGame), "Work", new[] { typeof(float), typeof(int) }),
                "Prefix_DampenDevelopmentBugs", null)) count++;
            return count;
        }

        private static bool IsLocalDevelopment(gameScript game)
        {
            return game != null && game.mS_ != null && !game.mS_.multiplayer &&
                game.inDevelopment && !game.isOnMarket && !game.typ_contractGame &&
                game.developerID == game.mS_.myID;
        }

        private static bool IsQuadrupleADevelopment(gameScript game)
        {
            return IsLocalDevelopment(game) && game.gameSize == QuadrupleAGameSize &&
                !game.typ_addon && !game.typ_mmoaddon && !game.typ_addonStandalone;
        }

        private static int SmoothFeaturePoints(float raw)
        {
            float excess = raw - FullPriceFeaturePoints;
            // The marginal cost joins at 100% and gradually approaches 35%.
            float points = excess <= 0f ? raw : FullPriceFeaturePoints +
                excess * (0.35f + 0.65f * FullPriceFeaturePoints / (FullPriceFeaturePoints + excess));
            // Native development advances each feature in indivisible one-point work actions.
            return Mathf.CeilToInt(points);
        }

        private static int EstimateFeaturePoints(mainScript main, int[] engine, bool[] gameplay,
            float multiplier, bool[] completedEngine, bool[] completedGameplay)
        {
            int total = 0;
            for (int i = 0; i < engine.Length; i++)
            {
                if (completedEngine == null || !completedEngine[i])
                    total += SmoothFeaturePoints(main.eF_.GetDevPointsForGame(engine[i]) * multiplier);
            }
            for (int i = 0; i < gameplay.Length; i++)
            {
                if (gameplay[i] && (completedGameplay == null || !completedGameplay[i]))
                    total += SmoothFeaturePoints(main.gF_.GetDevPoints(i) * multiplier);
            }
            return total;
        }

        private static void Postfix_SmoothProjectEstimate(gameScript __instance, ref int __result)
        {
            if (!IsQuadrupleADevelopment(__instance)) return;
            __result = EstimateFeaturePoints(__instance.mS_, __instance.gameEngineFeature,
                __instance.gameGameplayFeatures, __instance.CalcPlatformComplex(1f), null, null);
        }

        private static void Postfix_SmoothDesignEstimate(Menu_DevGame __instance, mainScript ___mS_, ref int __result)
        {
            if (___mS_ == null || ___mS_.multiplayer || __instance.typ_contractGame ||
                __instance.g_GameSize != QuadrupleAGameSize) return;

            float multiplier = 1f;
            foreach (int id in __instance.g_GamePlatform)
            {
                if (id == -1) continue;
                GameObject platformObject = GameObject.Find("PLATFORM_" + id);
                if (platformObject == null) continue;
                platformScript platform = platformObject.GetComponent<platformScript>();
                if (platform == null) continue;
                switch (platform.complex)
                {
                    case 0: multiplier += 0.1f; break;
                    case 1: multiplier += 0.3f; break;
                    case 2: multiplier += 0.6f; break;
                }
            }

            __result = EstimateFeaturePoints(___mS_, __instance.g_GameEngineFeature,
                __instance.g_GameGameplayFeatures, multiplier, null, null);
            __instance.uiObjects[148].GetComponent<Text>().text = ___mS_.GetMoney(__result, false);
        }

        private static void Postfix_SmoothNextFeature(gameScript __instance)
        {
            if (!IsQuadrupleADevelopment(__instance)) return;
            float completed = Mathf.Max(0f, __instance.devPointsStart_Gesamt - __instance.devPoints_Gesamt);
            __instance.devPointsStart = SmoothFeaturePoints(__instance.devPointsStart);
            __instance.devPoints = __instance.devPointsStart;
            RefreshRemainingDevelopment(__instance, completed);
        }

        private static void RefreshRemainingDevelopment(gameScript game, float completed)
        {
            // The active feature is marked done when it is selected and needs its own remaining budget.
            float remaining = game.devPoints + EstimateFeaturePoints(game.mS_, game.gameEngineFeature,
                game.gameGameplayFeatures, game.CalcPlatformComplex(1f), game.engineFeature_DevDone,
                game.gameplayFeatures_DevDone);
            game.devPoints_Gesamt = remaining;
            game.devPointsStart_Gesamt = completed + remaining;
        }

        private struct FeatureChange
        {
            internal bool[] Selection;
            internal float Completed;
        }

        private static void Prefix_SmoothFeatureChanges(gameScript ___gS_, out FeatureChange __state)
        {
            __state = new FeatureChange();
            if (!IsQuadrupleADevelopment(___gS_)) return;
            __state.Selection = ___gS_.gameGameplayFeatures;
            __state.Completed = Mathf.Max(0f, ___gS_.devPointsStart_Gesamt - ___gS_.devPoints_Gesamt);
        }

        private static void Postfix_SmoothFeatureChanges(gameScript ___gS_, FeatureChange __state)
        {
            if (__state.Selection == null || ReferenceEquals(__state.Selection, ___gS_.gameGameplayFeatures))
                return;
            RefreshRemainingDevelopment(___gS_, __state.Completed);
        }

        [HarmonyPriority(Priority.Last)]
        private static void Prefix_DampenDevelopmentBugs(taskGame __instance, ref float f, int what)
        {
            gameScript game = __instance.gS_;
            if (what != 4 || f <= 0f || !IsLocalDevelopment(game) || game.devPoints <= 0f) return;

            int features = 0;
            foreach (bool selected in game.gameGameplayFeatures)
                if (selected) features++;
            const int onset = 16;
            const int fullEffect = 64;
            float load = Mathf.Clamp01((float)(features - onset) / (fullEffect - onset));
            f *= 1f - 0.45f * load * load * (3f - 2f * load);
        }
    }
}
