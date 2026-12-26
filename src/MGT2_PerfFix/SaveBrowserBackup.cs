using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace Mgt2PerfFix
{
    internal static class SaveBrowserBackup
    {
        private static FieldInfo itemPath;
        private static MethodInfo notify, scan;
        private static Func<string, string> backupSlot, backupAndDeleteSlot;
        private static ManualLogSource logger;

        internal static void Install(Harmony harmony, ManualLogSource log)
        {
            try
            {
                var browser = AccessTools.TypeByName("MGT2SaveBrowser.SaveBrowserPlugin");
                var files = AccessTools.TypeByName("Mgt2SiliconEraBalance.SlotSaveFiles");
                if (browser == null || files == null) return;
                logger = log;
                var item = AccessTools.Inner(browser, "Item");
                itemPath = AccessTools.Field(item, "Path");
                notify = AccessTools.Method(browser, "Notify", new[] { typeof(string) });
                scan = AccessTools.Method(browser, "Scan", Type.EmptyTypes);
                backupSlot = (Func<string, string>)Delegate.CreateDelegate(typeof(Func<string, string>),
                    AccessTools.Method(files, "BackupSlot", new[] { typeof(string) }));
                backupAndDeleteSlot = (Func<string, string>)Delegate.CreateDelegate(typeof(Func<string, string>),
                    AccessTools.Method(files, "BackupAndDeleteSlot", new[] { typeof(string) }));
                harmony.Patch(AccessTools.Method(browser, "Backup", new[] { item }),
                    prefix: new HarmonyMethod(typeof(SaveBrowserBackup), "Backup"));
                harmony.Patch(AccessTools.Method(browser, "Delete", new[] { item }),
                    transpiler: new HarmonyMethod(typeof(SaveBrowserBackup), "ProtectConfirmedDeletion"));
            }
            catch (Exception ex) { log.LogWarning("Could not install save browser companion backup: " + ex.Message); }
        }

        private static bool Backup(object __instance, object __0)
        {
            try
            {
                string destination = backupSlot((string)itemPath.GetValue(__0));
                if (destination == null) return true;
                notify.Invoke(__instance, new object[] { "已成套备份 → " + Path.GetFileName(destination) });
                scan.Invoke(__instance, null);
            }
            catch (Exception ex)
            {
                notify.Invoke(__instance, new object[] { "备份失败：" + ex.Message });
            }
            return false;
        }

        private static IEnumerable<CodeInstruction> ProtectConfirmedDeletion(IEnumerable<CodeInstruction> instructions)
        {
            var original = AccessTools.Method(typeof(File), "Delete", new[] { typeof(string) });
            var replacement = AccessTools.Method(typeof(SaveBrowserBackup), "BackupAndDelete");
            int changed = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(original))
                {
                    instruction.operand = replacement;
                    changed++;
                }
                yield return instruction;
            }
            if (changed != 1) throw new InvalidOperationException("Unexpected save browser delete layout");
        }

        private static void BackupAndDelete(string path)
        {
            string destination = backupAndDeleteSlot(path);
            if (destination == null) File.Delete(path);
            else logger.LogInfo("删除前已成套备份 → " + Path.GetFileName(destination));
        }
    }
}
