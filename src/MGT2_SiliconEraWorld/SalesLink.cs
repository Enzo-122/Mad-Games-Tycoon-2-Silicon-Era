using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

namespace Mgt2SiliconEraWorld
{
    // Apply once, after the native expansion/update clamp, before the retail/digital split.
    // No additional inventory, phantom revenue, or permanent mutation of a game's bonuses.
    internal static class SalesLink
    {
        internal static bool Installed;
        internal static void Install(Harmony h)
        {
            try
            {
                h.Patch(AccessTools.Method(typeof(gameScript), "SellGame"),
                    transpiler: new HarmonyMethod(typeof(SalesLink), "Link"));
            }
            catch (Exception ex)
            {
                Installed = false;
                SiliconEraWorldPlugin.Log.LogWarning("Native sales link fallback: " + ex.Message);
            }
        }
        private static IEnumerable<CodeInstruction> Link(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var quality = AccessTools.Field(typeof(gameScript), "addonQuality");
            Installed = false;
            for (int i=0; i<code.Count; ++i)
            {
                if (code[i].opcode != OpCodes.Ldfld || !Object.Equals(code[i].operand, quality)) continue;
                for (int j=i+1; j<Math.Min(i+24,code.Count-1); ++j)
                {
                    if (code[j].opcode != OpCodes.Mul || code[j+1].opcode != OpCodes.Stloc_1 ||
                        code[j-1].opcode != OpCodes.Add) continue;
                    code.Insert(j+1, new CodeInstruction(OpCodes.Ldarg_0));
                    code.Insert(j+2, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SalesLink),"Scale")));
                    Installed = true;
                    if (!EarlyAccessEngine.InsertSales(code))
                        SiliconEraWorldPlugin.Log.LogWarning("Early Access: no unique final volume anchor. Enrolment disabled.");
                    return code;
                }
            }
            return code;
        }
        internal static float Scale(float units, gameScript game)
        {
            if (game == null || !game.isOnMarket || game.inDevelopment || !OpinionEngine.CanWrite(game.mS_)) return units;
            float factor = CrossoverEngine.SaleFactor(game) * FilmAdaptationEngine.SaleFactor(game) * OptimizationEngine.StaggerSaleFactor(game);
            factor *= CommunityLifecycle.SaleFactor(game);
            if (DeepEvents.ParentSales != null) factor *= DeepEvents.ParentSales(game);
            var campaigns = SiliconEraDockAndHubBridge.CampaignFactor;
            if (campaigns != null) factor *= campaigns(game);
            if (Commerce.CanAct(game.mS_))
                factor *= CommercialSnipe.Scale(game) * CopycatEngine.SalesMultiplier(game);
            return units * factor;
        }
    }
}
