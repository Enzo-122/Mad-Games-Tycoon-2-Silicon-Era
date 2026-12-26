using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraOps
{
    // The release dialog calls SetOnMarket before assigning releaseDate. Only mark
    // newly scheduled titles; pre-update saves already received their launch effects.
    internal static class LaunchCalendar
    {
        private static readonly HashSet<int> Pending = new HashSet<int>();
        [ThreadStatic] private static gameScript selected;
        private static Action<gameScript, bool> world;

        internal static void Install(Harmony harmony)
        {
            var type = typeof(LaunchCalendar);
            harmony.Patch(AccessTools.Method(typeof(gameScript), "SellGame", Type.EmptyTypes),
                transpiler: new HarmonyMethod(type, "AfterCountdown"));
            harmony.Patch(AccessTools.Method(typeof(Menu_ReleaseDate), "BUTTON_Ok"),
                prefix: new HarmonyMethod(type, "Enter"),
                finalizer: new HarmonyMethod(type, "Leave"));
            var plugin = AccessTools.TypeByName("Mgt2SiliconEraWorld.SiliconEraWorldPlugin");
            if (plugin == null) return;
            var field = AccessTools.Field(plugin, "_scheduledRelease");
            var callback = AccessTools.Method(plugin, "PublishRelease");
            if (field == null || callback == null) return;
            world = (Action<gameScript, bool>)Delegate.CreateDelegate(typeof(Action<gameScript, bool>), callback);
            field.SetValue(null, new Func<gameScript, bool>(Waiting));
        }

        private static void Enter(gameScript ___gS_, GameObject[] ___uiObjects, out gameScript __state)
        {
            __state = selected;
            selected = null;
            if (!___gS_ || !SiliconEraOpsPlugin.CanMutate(___gS_.mS_) || ___gS_.isOnMarket ||
                ___uiObjects == null || ___uiObjects.Length < 3 || !___uiObjects[2]) return;
            Slider weeks = ___uiObjects[2].GetComponent<Slider>();
            if (weeks && Mathf.RoundToInt(weeks.value) > 0) selected = ___gS_;
        }

        private static void Leave(gameScript __state) { selected = __state; }

        internal static bool Waiting(gameScript game)
        {
            return game && game.myID >= 0 && SiliconEraOpsPlugin.CanMutate(game.mS_) &&
                game.developerID == game.mS_.myID && !game.auftragsspiel &&
                (ReferenceEquals(selected, game) || Pending.Contains(game.myID));
        }

        internal static void Remember(gameScript game) { Pending.Add(game.myID); }
        internal static void Reset() { selected = null; Pending.Clear(); }

        internal static void Write(StringBuilder rows)
        {
            foreach (int id in Pending) rows.Append("PENDINGRELEASE\t").Append(id).AppendLine();
        }

        internal static void Read(string[] row)
        {
            int id;
            if (row.Length == 2 && int.TryParse(row[1], out id) && id >= 0) Pending.Add(id);
        }

        // Vanilla starts counting sales in the call that decrements 1 to 0.
        // Leave the game's original date, review and sales calculations untouched.
        private static IEnumerable<CodeInstruction> AfterCountdown(IEnumerable<CodeInstruction> code)
        {
            FieldInfo date = AccessTools.Field(typeof(gameScript), "releaseDate");
            int stores = 0;
            foreach (var instruction in code)
            {
                yield return instruction;
                if (instruction.opcode != OpCodes.Stfld || !date.Equals(instruction.operand)) continue;
                stores++;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(LaunchCalendar), "FirstSale"));
            }
            if (stores != 1) throw new InvalidOperationException("Unexpected SellGame release countdown");
        }

        internal static void FirstSale(gameScript game)
        {
            if (Pending.Count == 0 || !game || game.releaseDate > 0 || !game.isOnMarket ||
                game.inDevelopment || !Waiting(game) || !Pending.Remove(game.myID)) return;
            SiliconEraOpsPlugin.DispatchRelease(game, true, true);
            if (world != null) world(game, true);
        }
    }
}