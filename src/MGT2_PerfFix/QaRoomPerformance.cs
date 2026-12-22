using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2PerfFix
{
    internal static class QaRoomPerformance
    {
        private sealed class WindowComponents
        {
            internal Text Label;
            internal Image Icon;
            internal roomWindow Window;
        }

        private sealed class BugLabels
        {
            internal string Count;
            internal string Unit;
            internal string Displayed;
        }

        private sealed class BugNumbers
        {
            internal int Language;
            internal CultureInfo Culture;
            internal readonly Dictionary<long, string> Values = new Dictionary<long, string>();
        }

        private static readonly ConditionalWeakTable<roomWindow, BugLabels> BugLabelCache =
            new ConditionalWeakTable<roomWindow, BugLabels>();
        private static readonly ConditionalWeakTable<mainScript, BugNumbers> BugNumberCache =
            new ConditionalWeakTable<mainScript, BugNumbers>();
        private static readonly ConditionalWeakTable<GameObject, WindowComponents> Components =
            new ConditionalWeakTable<GameObject, WindowComponents>();
        private static readonly Dictionary<float, string> Percentages = new Dictionary<float, string>();
        private static CultureInfo _percentageCulture;
        private static ManualLogSource _log;

        internal static void Install(Harmony harmony, ManualLogSource log)
        {
            _log = log;
            Type[] taskTypes = { typeof(taskBugfixing), typeof(taskPolishing), typeof(taskGameplayVerbessern) };
            string[] windows = { "Window_Bugfixing", "Window_Polishing", "Window_GameplayVerbessern" };
            string[] updates = { "UpdateWindowBugfixing", "UpdateWindowPolishing", "UpdateWindowGameplayVerbessern" };
            int patched = 0;
            for (int i = 0; i < taskTypes.Length; i++)
            {
                patched += Patch(harmony, taskTypes[i], "FindMyRoom", Type.EmptyTypes, "ReplaceRoomSearch");
                patched += Patch(harmony, typeof(roomWindow), windows[i], new[] { taskTypes[i] }, "OptimizeWindow");
                patched += Patch(harmony, typeof(roomScript), updates[i], new[] { typeof(bool) }, "CacheRoomWindow");
            }
            patched += Patch(harmony, typeof(roomWindow), "LerpBalken", new[] { typeof(GameObject), typeof(float) }, "CacheProgressImage");
            _log.LogInfo("[QA Performance] Installed " + patched + "/10 room task and UI patches.");
        }

        private static int Patch(Harmony harmony, Type type, string name, Type[] parameters, string transpiler)
        {
            try
            {
                MethodInfo target = AccessTools.Method(type, name, parameters);
                if (target == null) throw new MissingMethodException(type.FullName, name);
                harmony.Patch(target, transpiler: new HarmonyMethod(typeof(QaRoomPerformance), transpiler));
                return 1;
            }
            catch (Exception ex)
            {
                _log.LogWarning("[QA Performance] " + type.Name + "." + name + ": " + ex.Message);
                return 0;
            }
        }

        private static IEnumerable<CodeInstruction> ReplaceRoomSearch(
            IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var code = new List<CodeInstruction>(instructions);
            var find = AccessTools.Method(typeof(GameObject), "FindGameObjectsWithTag", new[] { typeof(string) });
            FieldInfo main = AccessTools.Field(original.DeclaringType, "mS_");
            int search = code.FindIndex(instruction => instruction.Calls(find));
            var roomComponent = typeof(GameObject).GetMethod("GetComponent", Type.EmptyTypes);
            if (roomComponent == null || !roomComponent.IsGenericMethodDefinition)
                throw new InvalidOperationException("Expected Unity's generic component accessor.");
            var getRoom = roomComponent.MakeGenericMethod(typeof(roomScript));
            int roomLookup = code.FindIndex(instruction => instruction.Calls(getRoom));
            if (search < 1 || main == null || main.FieldType != typeof(mainScript) ||
                roomLookup <= search || code[roomLookup - 1].opcode != OpCodes.Ldelem_Ref ||
                code[search - 1].opcode != OpCodes.Ldstr || !Equals(code[search - 1].operand, "Room") ||
                code[search].labels.Count != 0 || code[search].blocks.Count != 0 ||
                code[roomLookup].labels.Count != 0 || code[roomLookup].blocks.Count != 0)
                throw new InvalidOperationException("Expected the vanilla Room tag lookup and component projection.");

            // Preserve the game's task selection and its room order. Project each
            // candidate directly from the parallel roomScript array when it exists.
            code[roomLookup - 1].opcode = OpCodes.Ldarg_0;
            code[roomLookup - 1].operand = null;
            ReplaceCall(code[roomLookup], "GetRoomScriptAt");
            code.Insert(roomLookup, new CodeInstruction(OpCodes.Ldfld, main));
            code[search].operand = AccessTools.Method(typeof(QaRoomPerformance), "GetActiveRooms");
            code.Insert(search, new CodeInstruction(OpCodes.Ldfld, main));
            code.Insert(search, new CodeInstruction(OpCodes.Ldarg_0));
            return code;
        }

        private static GameObject[] GetActiveRooms(string tag, mainScript main)
        {
            // Room Start, demolition and destruction raise the vanilla dirty
            // flag. The task uses the vanilla scan until mainScript refreshes it.
            if (main != null && !main.findRooms && main.arrayRooms != null)
                return main.arrayRooms;
            return GameObject.FindGameObjectsWithTag(tag);
        }

        private static roomScript GetRoomScriptAt(GameObject[] rooms, int index, mainScript main)
        {
            GameObject room = rooms[index];
            if (room == null || !room.activeInHierarchy) return null;
            if (main != null && ReferenceEquals(main.arrayRooms, rooms) &&
                main.arrayRoomScripts != null && index < main.arrayRoomScripts.Length)
                return main.arrayRoomScripts[index];
            return room.GetComponent<roomScript>();
        }

        private static IEnumerable<CodeInstruction> CacheRoomWindow(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                ReplaceGetComponent(instruction, typeof(roomWindow), "GetRoomWindow");
                yield return instruction;
            }
        }

        private static IEnumerable<CodeInstruction> CacheProgressImage(IEnumerable<CodeInstruction> instructions)
        {
            foreach (CodeInstruction instruction in instructions)
            {
                ReplaceGetComponent(instruction, typeof(Image), "GetImage");
                yield return instruction;
            }
        }
        private static IEnumerable<CodeInstruction> OptimizeWindow(
            IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var code = new List<CodeInstruction>(instructions);
            var setText = AccessTools.PropertySetter(typeof(Text), "text");
            var setSprite = AccessTools.PropertySetter(typeof(Image), "sprite");
            var getMoney = AccessTools.Method(typeof(mainScript), "GetMoney", new[] { typeof(long), typeof(bool) });
            var concatThree = AccessTools.Method(typeof(string), "Concat", new[] { typeof(string), typeof(string), typeof(string) });
            var concatTwo = AccessTools.Method(typeof(string), "Concat", new[] { typeof(string), typeof(string) });
            var floatString = AccessTools.Method(typeof(float), "ToString", Type.EmptyTypes);
            bool bugfixing = original.Name == "Window_Bugfixing";
            if (original.Name == "Window_GameplayVerbessern")
                CompactGameplayIcons(code, setSprite);

            for (int i = 0; i < code.Count; i++)
            {
                CodeInstruction instruction = code[i];
                ReplaceGetComponent(instruction, typeof(Text), "GetLabel");
                ReplaceGetComponent(instruction, typeof(Image), "GetImage");
                if (bugfixing && instruction.Calls(getMoney)) ReplaceCall(instruction, "FormatBugNumber");
                if (bugfixing && instruction.Calls(concatThree) && instruction.labels.Count == 0 && instruction.blocks.Count == 0)
                {
                    code.Insert(i++, new CodeInstruction(OpCodes.Ldarg_0));
                    ReplaceCall(instruction, "FormatBugLabel");
                }
                if (instruction.Calls(setText)) ReplaceCall(instruction, "SetLabel");
                if (instruction.Calls(setSprite)) ReplaceCall(instruction, "SetSprite");
                if (i + 2 >= code.Count || !instruction.Calls(floatString) ||
                    code[i + 1].opcode != OpCodes.Ldstr || !Equals(code[i + 1].operand, "%") ||
                    !code[i + 2].Calls(concatTwo) ||
                    code[i + 1].labels.Count != 0 || code[i + 2].labels.Count != 0 ||
                    code[i + 1].blocks.Count != 0 || code[i + 2].blocks.Count != 0) continue;
                ReplaceCall(instruction, "FormatPercentage");
                code.RemoveRange(i + 1, 2);
            }
            return code;
        }

        private static void CompactGameplayIcons(List<CodeInstruction> code, MethodInfo setSprite)
        {
            // Vanilla clears each slot before packing completed upgrades into it.
            // Replace only that verified tail, after the separate main artwork update.
            int firstSprite = code.FindIndex(instruction => instruction.Calls(setSprite));
            int tail = firstSprite + 1;
            if (firstSprite < 0 || code.Count - tail != 55 ||
                code[tail].opcode != OpCodes.Ldc_I4_0 || code[tail + 2].opcode != OpCodes.Ldc_I4_0 ||
                (code[code.Count - 2].opcode != OpCodes.Blt_S && code[code.Count - 2].opcode != OpCodes.Blt) ||
                code[code.Count - 1].opcode != OpCodes.Ret ||
                code.FindAll(instruction => instruction.Calls(setSprite)).Count != 3 ||
                !code.Exists(instruction => Equals(instruction.operand, AccessTools.Field(typeof(taskGameplayVerbessern), "adds"))) ||
                !code.Exists(instruction => Equals(instruction.operand, AccessTools.Field(typeof(games), "gameAdds"))))
                return;
            for (int i = tail; i < code.Count; i++)
                if (code[i].blocks.Count != 0) return;
            if (code[tail].labels.Count != 0 || code[code.Count - 1].labels.Count != 0) return;

            code.RemoveRange(tail, code.Count - tail - 1);
            code.Insert(tail, new CodeInstruction(OpCodes.Ldarg_0));
            code.Insert(tail + 1, new CodeInstruction(OpCodes.Ldarg_1));
            code.Insert(tail + 2, new CodeInstruction(OpCodes.Call,
                AccessTools.Method(typeof(QaRoomPerformance), "SetGameplayIcons")));
        }

        private static void ReplaceGetComponent(CodeInstruction instruction, Type component, string helper)
        {
            var method = instruction.operand as MethodInfo;
            if (instruction.opcode == OpCodes.Callvirt && method != null && method.IsGenericMethod &&
                method.DeclaringType == typeof(GameObject) && method.Name == "GetComponent" &&
                method.ReturnType == component && method.GetParameters().Length == 0)
                ReplaceCall(instruction, helper);
        }

        private static void ReplaceCall(CodeInstruction instruction, string helper)
        {
            instruction.opcode = OpCodes.Call;
            instruction.operand = AccessTools.Method(typeof(QaRoomPerformance), helper);
        }

        private static roomWindow GetRoomWindow(GameObject element)
        {
            WindowComponents components = Components.GetOrCreateValue(element);
            if (components.Window == null) components.Window = element.GetComponent<roomWindow>();
            return components.Window;
        }

        private static Text GetLabel(GameObject element)
        {
            WindowComponents components = Components.GetOrCreateValue(element);
            if (components.Label == null) components.Label = element.GetComponent<Text>();
            return components.Label;
        }

        private static Image GetImage(GameObject element)
        {
            WindowComponents components = Components.GetOrCreateValue(element);
            if (components.Icon == null) components.Icon = element.GetComponent<Image>();
            return components.Icon;
        }

        private static void SetLabel(Text label, string value)
        {
            if (!string.Equals(label.text, value, StringComparison.Ordinal)) label.text = value;
        }

        private static void SetSprite(Image image, Sprite sprite)
        {
            if (image.sprite != sprite) image.sprite = sprite;
        }

        private static void SetGameplayIcons(roomWindow window, taskGameplayVerbessern task)
        {
            int filled = 0;
            for (int i = 0; i < task.adds.Length; i++)
            {
                if (!task.adds[i] || i == task.aktuellerAdd) continue;
                SetSprite(GetImage(window.uiObjects[4 + filled]), window.games_.gameAdds[i]);
                filled++;
            }
            Sprite blank = window.guiMain_.uiSprites[19];
            for (int i = filled; i < task.adds.Length; i++)
                SetSprite(GetImage(window.uiObjects[4 + i]), blank);
        }

        private static string FormatBugNumber(mainScript main, long number, bool symbol)
        {
            if (symbol || main.settings_ == null) return main.GetMoney(number, symbol);
            BugNumbers cache = BugNumberCache.GetOrCreateValue(main);
            CultureInfo culture = CultureInfo.CurrentCulture;
            int language = main.settings_.language;
            if (cache.Language != language || !ReferenceEquals(cache.Culture, culture) || cache.Values.Count >= 256)
            {
                cache.Values.Clear();
                cache.Language = language;
                cache.Culture = culture;
            }

            string formatted;
            if (!cache.Values.TryGetValue(number, out formatted))
            {
                formatted = main.GetMoney(number, false);
                cache.Values.Add(number, formatted);
            }
            return formatted;
        }

        private static string FormatBugLabel(string count, string separator, string unit, roomWindow window)
        {
            BugLabels cache = BugLabelCache.GetOrCreateValue(window);
            if (cache.Displayed == null || cache.Count != count || cache.Unit != unit)
            {
                cache.Count = count;
                cache.Unit = unit;
                cache.Displayed = string.Concat(count, separator, unit);
            }
            return cache.Displayed;
        }
        private static string FormatPercentage(ref float rounded)
        {
            CultureInfo culture = CultureInfo.CurrentCulture;
            if (!ReferenceEquals(culture, _percentageCulture) || Percentages.Count >= 2048)
            {
                Percentages.Clear();
                _percentageCulture = culture;
            }
            string text;
            if (!Percentages.TryGetValue(rounded, out text))
            {
                text = rounded.ToString() + "%";
                Percentages.Add(rounded, text);
            }
            return text;
        }
    }
}
