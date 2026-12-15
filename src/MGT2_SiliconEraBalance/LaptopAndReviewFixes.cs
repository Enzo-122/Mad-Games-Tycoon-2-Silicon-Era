using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace Mgt2SiliconEraBalance
{
    // Laptop cooling and platform calibration contributed by NexusMods: wutuwenli.
    internal static class LaptopAndReviewFixes
    {
        private static Func<object, int[], float> _performance;
        private static Func<object, int[], float> _thermal;
        private static bool _techWarningLogged;

        internal static int Install(Harmony harmony, bool cooling, bool tech, bool playerReviews)
        {
            var laptop = SiliconEraBalancePlugin.FindType("LaptopBiz.PlayerLaptop");
            var platformsType = SiliconEraBalancePlugin.FindType("Mgt2Industry.LaptopPlatforms");
            var productAndParts = new[] { typeof(object), typeof(int[]) };
            var thermal = FindMethod(platformsType, "Thermal", typeof(float), true, productAndParts);
            int count = 0;
            if (cooling)
            {
                if (Patch(harmony, FindMethod(laptop, "get_ThermalLimit", typeof(float), false), "UpdateCoolingConstants", true))
                    count++;
                if (Patch(harmony, thermal, "UpdateCoolingConstants", true))
                    count++;
            }

            if (tech && platformsType != null)
            {
                var performance = FindMethod(platformsType, "Performance", typeof(float), true, productAndParts);
                var refresh = FindMethod(platformsType, "RefreshOwner", typeof(void), true,
                    typeof(mainScript), typeof(platforms), typeof(int), typeof(IList));
                if (thermal != null && performance != null && refresh != null)
                {
                    try
                    {
                        _performance = (Func<object, int[], float>)Delegate.CreateDelegate(
                            typeof(Func<object, int[], float>), performance);
                        _thermal = (Func<object, int[], float>)Delegate.CreateDelegate(
                            typeof(Func<object, int[], float>), thermal);
                        if (Patch(harmony, refresh, "UpdatePlatformTech", true))
                            count++;
                    }
                    catch (Exception ex)
                    {
                        SiliconEraBalancePlugin.Log.LogWarning("Could not bind laptop platform performance: " + ex.Message);
                    }
                }
            }

            if (playerReviews)
            {
                foreach (string name in new[] { "MGT2Extras.Patch_Review", "MiyoMods.GameReviewPatch" })
                {
                    var type = SiliconEraBalancePlugin.FindType(name);
                    if (Patch(harmony, FindMethod(type, "Postfix", typeof(void), true, typeof(gameScript)),
                        "OnlyPlayerReview", false))
                        count++;
                }
            }
            return count;
        }

        private static MethodInfo FindMethod(Type type, string name, Type result, bool isStatic, params Type[] parameters)
        {
            if (type == null)
                return null;
            var flags = BindingFlags.Public | BindingFlags.NonPublic
                | (isStatic ? BindingFlags.Static : BindingFlags.Instance);
            var method = type.GetMethod(name, flags, null, parameters, null);
            if (method != null && method.ReturnType == result)
                return method;
            SiliconEraBalancePlugin.Log.LogWarning("Unsupported Balance patch signature: " + type.FullName + "." + name);
            return null;
        }

        private static bool Patch(Harmony harmony, MethodInfo target, string patchName, bool transpile)
        {
            if (target == null)
                return false;
            try
            {
                var patch = new HarmonyMethod(AccessTools.Method(typeof(LaptopAndReviewFixes), patchName));
                harmony.Patch(target, prefix: transpile ? null : patch, transpiler: transpile ? patch : null);
                return true;
            }
            catch (Exception ex)
            {
                SiliconEraBalancePlugin.Log.LogWarning("Could not patch " + target.DeclaringType.FullName + "."
                    + target.Name + ": " + ex.Message);
                return false;
            }
        }

        private static IEnumerable<CodeInstruction> UpdateCoolingConstants(
            IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var code = new List<CodeInstruction>(instructions);
            var intercept = code.FindAll(i => i.opcode == OpCodes.Ldc_R4 && (float)i.operand == 25f);
            var slope = code.FindAll(i => i.opcode == OpCodes.Ldc_R4 && (float)i.operand == 0.85f);
            if (intercept.Count != 1 || slope.Count != 1)
                throw new InvalidOperationException("Unsupported cooling formula in " + __originalMethod.Name);
            intercept[0].operand = 35f;
            slope[0].operand = 2.15f;
            return code;
        }

        private static IEnumerable<CodeInstruction> UpdatePlatformTech(
            IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            var code = new List<CodeInstruction>(instructions);
            var tech = AccessTools.Field(typeof(platformScript), "tech");
            var dateYear = AccessTools.Field(typeof(platformScript), "date_year");
            int techStore = code.FindIndex(i => i.opcode == OpCodes.Stfld && Equals(i.operand, tech));
            int yearStore = code.FindIndex(i => i.opcode == OpCodes.Stfld && Equals(i.operand, dateYear));
            int thermalCall = code.FindIndex(i => i.opcode == OpCodes.Call && i.operand is MethodInfo
                && ((MethodInfo)i.operand).Equals(_thermal.Method));
            var locals = __originalMethod.GetMethodBody().LocalVariables;
            if (techStore < 0 || yearStore <= techStore || thermalCall <= Math.Max(techStore, 1)
                || !IsLocalLoad(code[yearStore - 1], typeof(int), locals)
                || !IsLocalLoad(code[thermalCall - 2], typeof(object), locals)
                || !IsLocalLoad(code[thermalCall - 1], typeof(int[]), locals))
                throw new InvalidOperationException("Unsupported laptop RefreshOwner layout");

            // Feed the corrected value into the existing assignment so the remainder of RefreshOwner
            // uses it immediately for complexity, dev costs, components and performance points.
            var loadYear = new CodeInstruction(code[yearStore - 1].opcode, code[yearStore - 1].operand);
            var loadProduct = new CodeInstruction(code[thermalCall - 2].opcode, code[thermalCall - 2].operand);
            var loadParts = new CodeInstruction(code[thermalCall - 1].opcode, code[thermalCall - 1].operand);
            loadYear.labels.AddRange(code[techStore].labels);
            loadYear.blocks.AddRange(code[techStore].blocks);
            code[techStore].labels.Clear();
            code[techStore].blocks.Clear();
            code.InsertRange(techStore, new[] { loadYear, loadProduct, loadParts,
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LaptopAndReviewFixes), "CalculateTech")) });
            return code;
        }

        private static bool IsLocalLoad(CodeInstruction instruction, Type type, IList<LocalVariableInfo> locals)
        {
            int index;
            if (instruction.opcode == OpCodes.Ldloc_0) index = 0;
            else if (instruction.opcode == OpCodes.Ldloc_1) index = 1;
            else if (instruction.opcode == OpCodes.Ldloc_2) index = 2;
            else if (instruction.opcode == OpCodes.Ldloc_3) index = 3;
            else
            {
                var local = instruction.operand as LocalBuilder;
                return (instruction.opcode == OpCodes.Ldloc || instruction.opcode == OpCodes.Ldloc_S)
                    && local != null && local.LocalType == type;
            }
            return index < locals.Count && locals[index].LocalType == type;
        }

        private static int CalculateTech(int original, int year, object product, int[] parts)
        {
            if (product == null || parts == null || parts.Length != 7)
                return original;

            float effectivePerf;
            try
            {
                effectivePerf = _performance(product, parts) * _thermal(product, parts);
            }
            catch (Exception ex)
            {
                if (!_techWarningLogged)
                {
                    _techWarningLogged = true;
                    SiliconEraBalancePlugin.Log.LogWarning("Laptop Tech kept its original value: " + ex.Message);
                }
                return original;
            }
            if (float.IsNaN(effectivePerf) || float.IsInfinity(effectivePerf) || effectivePerf <= 0f)
                return original;

            // Compare the design's sustainable performance to a period-appropriate reference.
            // Using its design year keeps existing saves and remote laptop platforms deterministic.
            int age = Math.Max(0, Math.Min(50, year - 1976));
            float reference;
            if (age <= 4)
                reference = 2f + 0.2f * age;
            else if (age <= 14)
                reference = 2.8f + 1.3f * (age - 4);
            else if (age <= 34)
                reference = 15.8f + 2.63f * (age - 14);
            else
                reference = 68.4f + 2.05f * (age - 34);

            float ratio = effectivePerf / reference;
            int bonus = ratio >= 1.15f ? 3 : ratio >= 0.82f ? 2 : ratio >= 0.5f ? 1 : 0;
            return Math.Min(10, 1 + age * 7 / 34 + bonus);
        }

        private static bool OnlyPlayerReview(gameScript __0)
        {
            return __0 != null && __0.mS_ != null && __0.developerID == __0.mS_.myID;
        }
    }
}
