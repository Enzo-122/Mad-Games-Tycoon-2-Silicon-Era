using System.Globalization;
using HarmonyLib;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    internal static class PortMenuIntegration
    {
        internal static void Install(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(Menu_Dev_PortChoosePlatform), "Init"),
                postfix: new HarmonyMethod(typeof(PortMenuIntegration), "ShowCrossEcosystemChoice"));
            harmony.Patch(AccessTools.Method(typeof(Menu_DevGame), "BUTTON_Start"),
                prefix: new HarmonyMethod(typeof(PortMenuIntegration), "ValidateDesktopPort"));
            harmony.Patch(AccessTools.Method(typeof(Menu_Dev_PortHype), "Init"),
                postfix: new HarmonyMethod(typeof(PortMenuIntegration), "ShowConfirmation"));
        }

        private static bool IsDesktop(int type)
        {
            return type >= 0 && type <= 2;
        }

        private static bool IsNewDesktopRoute(gameScript original)
        {
            return original != null && !original.handy && !original.arcade &&
                original.portExist != null && original.portExist.Length != 0 && !original.portExist[0];
        }

        private static void ShowCrossEcosystemChoice(Menu_Dev_PortChoosePlatform __instance, gameScript __1)
        {
            if (__1 == null || !OptimizationEngine.CanWrite(__1.mS_) || !IsNewDesktopRoute(__1)) return;
            var source = OptimizationEngine.GetSourceWindow(__1.mS_, __1.myID, __1);
            if (source == null || !IsDesktop(source.SourceType) || __1.mS_.arrayPlatformsScripts == null) return;
            foreach (platformScript target in __1.mS_.arrayPlatformsScripts)
            {
                if (target == null || target.vomMarktGenommen || target.weeksOnMarket < 0) continue;
                int type = OptimizationEngine.GetPlatformType(target);
                if (!IsDesktop(type) || type == source.SourceType) continue;
                if (target.date_year > __1.mS_.year ||
                    (target.date_year == __1.mS_.year && target.date_month > __1.mS_.month)) continue;
                __instance.uiObjects[2].GetComponent<Button>().interactable = true;
                __instance.uiObjects[8].SetActive(false);
                return;
            }
        }

        private static bool ValidateDesktopPort(Menu_DevGame __instance)
        {
            var main = SiliconEraWorldPlugin.GetMainCached();
            if (__instance.g_portIP < 0 || !OptimizationEngine.CanWrite(main) ||
                __instance.uiObjects[146].GetComponent<Dropdown>().value >= 4) return true;
            var original = OptimizationEngine.FindGame(main, __instance.g_portIP);
            // Vanilla already permits desktop targets for mobile and arcade originals.
            if (!IsNewDesktopRoute(original)) return true;
            var source = OptimizationEngine.GetSourceWindow(main, __instance.g_portIP, original);
            if (source == null || !IsDesktop(source.SourceType) || (__instance.g_GamePlatform == null || __instance.g_GamePlatform.Length == 0)) return true;
            int first = __instance.g_GamePlatform[0];
            if (first < 0) return true; // Retain the native validation for an empty platform list.
            int target = OptimizationEngine.GetTargetEcosystem(main, __instance.g_GamePlatform);
            if (IsDesktop(target) && target != source.SourceType) return true;
            main.guiMain_.MessageBox(WorkbenchIntegration.Localize("请选择与首发生态不同、且同属一个生态的移植平台。"), false);
            return false;
        }

        private static void ShowConfirmation(Menu_Dev_PortHype __instance, gameScript __0)
        {
            if (__0 == null || !OptimizationEngine.CanWrite(__0.mS_)) return;
            var report = OptimizationEngine.Evaluate(__0.mS_, __0);
            if (report.StaggerBonus <= 0f) return;
            var text = __instance.uiObjects[1].GetComponent<Text>();
            text.text += "\n" + Forecast(report.StaggerWeeks);
        }

        internal static string Forecast(int weeks)
        {
            float quality = OptimizationEngine.GetStaggerBonus(weeks);
            if (quality <= 0f)
                return WorkbenchIntegration.Localize("距错峰窗口还有 {0} 周。").Replace("{0}",
                    (OptimizationEngine.MinStaggerWeeks - weeks).ToString(CultureInfo.CurrentCulture));
            return string.Format(CultureInfo.CurrentCulture,
                WorkbenchIntegration.Localize(OptimizationEngine.IsGoldenStagger(weeks)
                    ? "黄金错峰窗口 · 预计品质 +{0:0.#}% / 8 周销量 +{1:0.#}%"
                    : "错峰窗口 · 预计品质 +{0:0.#}% / 8 周销量 +{1:0.#}%"),
                quality * 100f, OptimizationEngine.GetStaggerSalesBonus(weeks) * 100f);
        }
    }
}
