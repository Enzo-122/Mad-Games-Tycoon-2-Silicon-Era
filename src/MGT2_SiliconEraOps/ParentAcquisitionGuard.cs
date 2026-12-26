using System;
using System.Reflection;
using HarmonyLib;

namespace Mgt2SiliconEraOps
{
    internal static class ParentAcquisitionGuard
    {
        internal static int Install(Harmony owner)
        {
            var harmony = new Harmony(owner.Id + ".parentacquisition");
            try
            {
                Patch(harmony, AccessTools.Method(typeof(publisherScript), "KaufangebotFree"), "BeforeAvailability");
                Patch(harmony, AccessTools.Method(typeof(Menu_W_FirmaKaufen), "BUTTON_Yes"), "BeforeConfirmation");
                Patch(harmony, AccessTools.Method(typeof(publisherScript), "SetAsTochterfirma", new[] { typeof(int) }), "BeforeOwnership");
                return 3;
            }
            catch (Exception ex)
            {
                harmony.UnpatchSelf();
                SiliconEraOpsPlugin.Log.LogWarning("Could not install the parent acquisition guard: " + ex.Message);
                return 0;
            }
        }

        private static void Patch(Harmony harmony, MethodBase target, string prefix)
        {
            if (target == null) throw new MissingMethodException(prefix);
            harmony.Patch(target, prefix: new HarmonyMethod(typeof(ParentAcquisitionGuard), prefix) { priority = Priority.First });
        }

        private static bool IsCurrentParent(publisherScript company, mainScript main)
        {
            return main != null && !main.multiplayer && company != null && company.mS_ == main &&
                ParentAffiliationEngine.ParentId >= 0 && company.myID == ParentAffiliationEngine.ParentId;
        }

        private static bool BeforeAvailability(publisherScript __instance, ref bool __result)
        {
            if (!IsCurrentParent(__instance, __instance.mS_)) return true;
            __result = false;
            return false;
        }

        private static bool BeforeConfirmation(Menu_W_FirmaKaufen __instance, publisherScript ___pS_, mainScript ___mS_)
        {
            if (!IsCurrentParent(___pS_, ___mS_)) return true;
            __instance.gameObject.SetActive(false);
            if (___mS_.guiMain_ != null)
            {
                bool chinese = ___mS_.settings_ != null && ___mS_.settings_.language == 3;
                ___mS_.guiMain_.CreateTopNewsInfo(chinese ? "请先完成管理层收购并恢复独立，再购买这家公司。"
                    : "Complete a management buyout to regain independence before acquiring this company.");
            }
            return false;
        }

        private static bool BeforeOwnership(publisherScript __instance, int __0)
        {
            var main = __instance.mS_;
            return !IsCurrentParent(__instance, main) || __0 != main.myID;
        }
    }
}
