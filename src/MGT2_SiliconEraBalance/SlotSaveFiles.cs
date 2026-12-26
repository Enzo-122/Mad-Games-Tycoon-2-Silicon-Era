using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using UnityEngine;

namespace Mgt2SiliconEraBalance
{
    internal static class SlotSaveFiles
    {
        internal const int World = 0, Ops = 1, Hardware = 2, Laptop = 3;
        internal const int Industry = 4, Ecosystem = 5, Historical = 6, Stock = 7;
        private const string JournalSuffix = ".se-transaction";
        private static readonly string[] ConfigFolders = { "SiliconEraWorld_Saves", "SiliconEraOps_Saves", "HardwareSuite_Saves" };

        internal static bool TrySlot(string path, out int slot)
        {
            string name = Path.GetFileName(path);
            slot = -1;
            return name.Length > 12 && name.StartsWith("savegame", StringComparison.OrdinalIgnoreCase)
                && name.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(name.Substring(8, name.Length - 12), NumberStyles.None, CultureInfo.InvariantCulture, out slot)
                && Path.GetFileNameWithoutExtension(name).Equals("savegame" + SlotNumber(slot), StringComparison.OrdinalIgnoreCase);
        }

        private static string SlotNumber(int slot)
        {
            return slot.ToString(CultureInfo.InvariantCulture);
        }

        internal static string[] Sidecars(string target, int slot)
        {
            string dir = Path.GetDirectoryName(target);
            string stem = Path.GetFileNameWithoutExtension(target);
            string slotStem = "slot_" + SlotNumber(slot);
            string[] paths = new[]
            {
                Path.Combine(Paths.ConfigPath, ConfigFolders[0], slotStem + ".tsv"),
                Path.Combine(Paths.ConfigPath, ConfigFolders[1], slotStem + ".tsv"),
                Path.Combine(Paths.ConfigPath, ConfigFolders[2], slotStem + ".json"),
                Path.Combine(dir, "laptopbiz_" + stem + ".json"),
                Path.Combine(dir, stem + ".industry.json"),
                Path.Combine(dir, stem + ".ecosystem.json"),
                target + ".historical-market",
                Path.GetFullPath(Path.Combine(Application.dataPath, "../BepInEx/config/MiyoStockMarket_Data.json"))
            };
            for (int i = 0; i < paths.Length; i++) paths[i] = Path.GetFullPath(paths[i]);
            return paths;
        }

        private static IEnumerable<string> WithPreviousVersions(string[] sidecars)
        {
            foreach (string file in sidecars)
            {
                yield return file;
                yield return file + ".bak";
                yield return file + ".tmp";
            }
        }

        // Late-bound by PerfFix so SaveBrowser's original assembly remains untouched.
        internal static string BackupSlot(string target)
        {
            target = Path.GetFullPath(target);
            int slot;
            if (!TrySlot(target, out slot)) return null;
            using (AcquireLock()) return CopyBackup(target, slot);
        }

        internal static string BackupAndDeleteSlot(string target)
        {
            target = Path.GetFullPath(target);
            int slot;
            if (!TrySlot(target, out slot)) return null;
            using (AcquireLock())
            {
                string backup = CopyBackup(target, slot);
                File.Delete(target);
                return backup;
            }
        }

        private static string CopyBackup(string target, int slot)
        {
            RecoverAllLocked();
            string[] sidecars = Sidecars(target, slot);
            string destination = target + ".bak_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
            if (Directory.Exists(destination) || File.Exists(destination)) destination += "_" + Guid.NewGuid().ToString("N");
            string stage = destination + ".pending";
            try
            {
                CopyFile(target, Path.Combine(stage, "profile", Path.GetFileName(target)));
                if (File.Exists(target + ".bak"))
                    CopyFile(target + ".bak", Path.Combine(stage, "profile", Path.GetFileName(target) + ".bak"));
                for (int i = 0; i < sidecars.Length; i++)
                {
                    string source = sidecars[i];
                    string subfolder = i < ConfigFolders.Length ? Path.Combine("config", ConfigFolders[i]) : "profile";
                    if (i == Stock) subfolder = "config";
                    foreach (string suffix in new[] { "", ".bak" })
                    {
                        if (File.Exists(source + suffix))
                            CopyFile(source + suffix, Path.Combine(stage, subfolder, Path.GetFileName(source) + suffix));
                    }
                    string sourceFolder = Path.GetDirectoryName(source);
                    if (Directory.Exists(sourceFolder))
                        foreach (string evidence in Directory.EnumerateFiles(sourceFolder, Path.GetFileName(source) + ".*.pre_recover.bak"))
                            CopyFile(evidence, Path.Combine(stage, subfolder, Path.GetFileName(evidence)));
                    if (File.Exists(source + ".pre_recover.bak"))
                        CopyFile(source + ".pre_recover.bak", Path.Combine(stage, subfolder, Path.GetFileName(source) + ".pre_recover.bak"));
                }
                File.WriteAllText(Path.Combine(stage, "README.txt"),
                    "profile → Application.persistentDataPath / LocalLow 游戏存档目录\r\n"
                    + "config → BepInEx/config\r\n\r\n"
                    + "MiyoStockMarket_Data.json contains multiple slots. Restore only the matching slot when keeping other stock saves.\r\n"
                    + "MiyoStockMarket_Data.json 包含多个槽位的股市记录；如需保留其他槽位，请只恢复对应的槽位记录。\r\n",
                    new UTF8Encoding(false));
                Directory.Move(stage, destination);
                return destination;
            }
            finally { TryClean(stage); }
        }

        internal static void RecoverInterruptedSaves()
        {
            try
            {
                using (AcquireLock()) RecoverAllLocked();
            }
            catch (Exception ex)
            {
                SiliconEraBalancePlugin.Log.LogError("Could not recover interrupted save: " + ex.Message);
            }
        }

        internal static void RecoverAllLocked()
        {
            string profile = Application.persistentDataPath;
            if (!Directory.Exists(profile)) return;
            foreach (string directory in Directory.EnumerateDirectories(profile, "savegame*.sav" + JournalSuffix))
            {
                string target = directory.Substring(0, directory.Length - JournalSuffix.Length);
                int slot;
                if (TrySlot(target, out slot)) new Transaction(target, slot).Recover();
            }
        }

        internal static FileStream AcquireLock()
        {
            // The stock checkpoint is shared across slots. Serialize journals and explicit backups across game instances.
            Directory.CreateDirectory(Paths.ConfigPath);
            return new FileStream(Path.Combine(Paths.ConfigPath, ".silicon-era-save.lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        private static void CopyFile(string source, string destination)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                input.CopyTo(output, 64 * 1024);
                output.Flush(true);
            }
        }

        private static bool SameContents(string left, string right)
        {
            if (!File.Exists(right)) return false;
            using (var expected = new FileStream(left, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var actual = new FileStream(right, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (expected.Length != actual.Length) return false;
                var a = new byte[4096];
                var b = new byte[4096];
                int count;
                while ((count = expected.Read(a, 0, a.Length)) != 0)
                {
                    for (int read = 0; read < count;)
                    {
                        int more = actual.Read(b, read, count - read);
                        if (more == 0) return false;
                        read += more;
                    }
                    for (int i = 0; i < count; i++) if (a[i] != b[i]) return false;
                }
                return true;
            }
        }

        private static void TryClean(string path)
        {
            if (!Directory.Exists(path)) return;
            try { Directory.Delete(path, true); }
            catch (Exception ex) { SiliconEraBalancePlugin.Log.LogWarning("Could not clear save staging folder: " + ex.Message); }
        }

        internal sealed class Transaction
        {
            private readonly string target, journal, marker, previousMain;
            private readonly string[] files;
            private bool started;

            internal Transaction(string target, int slot)
            {
                target = Path.GetFullPath(target);
                this.target = target;
                journal = target + JournalSuffix;
                marker = Path.Combine(journal, "ready");
                previousMain = Path.Combine(journal, "main.sav");
                SidecarPaths = Sidecars(target, slot);
                files = new List<string>(WithPreviousVersions(SidecarPaths)).ToArray();
            }

            internal string[] SidecarPaths { get; private set; }
            internal string StagedMain { get { return Path.Combine(journal, "new.sav"); } }
            internal const string StagedMainSuffix = JournalSuffix + "/new.sav";

            private string Snapshot(int index)
            {
                return Path.Combine(journal, SlotNumber(index));
            }

            private static void CheckWriteAccess(string path)
            {
                if (!File.Exists(path)) return;
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete)) { }
            }

            internal void Prepare()
            {
                Recover();
                CheckWriteAccess(target);
                foreach (string file in files) CheckWriteAccess(file);
                Directory.CreateDirectory(journal);
                try
                {
                    for (int i = 0; i < files.Length; i++)
                        if (File.Exists(files[i])) CopyFile(files[i], Snapshot(i));
                    string draft = marker + ".tmp";
                    using (var output = new FileStream(draft, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        output.WriteByte(File.Exists(target) ? (byte)1 : (byte)0);
                        output.Flush(true);
                    }
                    File.Move(draft, marker);
                    started = true;
                }
                catch { TryClean(journal); throw; }
            }

            internal void Publish()
            {
                using (var stream = new FileStream(StagedMain, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
                {
                    if (stream.Length < 2) throw new InvalidDataException("Incomplete ES3 output");
                    stream.Flush(true);
                }
                if (File.Exists(target)) File.Replace(StagedMain, target, previousMain);
                else File.Move(StagedMain, target);
            }

            internal void Commit()
            {
                string completed = journal + ".done-" + Guid.NewGuid().ToString("N");
                Directory.Move(journal, completed);
                started = false;
                TryClean(completed);
            }

            internal void Rollback()
            {
                if (started || File.Exists(marker)) Recover();
            }

            internal void Recover()
            {
                if (!Directory.Exists(journal)) return;
                if (!File.Exists(marker)) { TryClean(journal); return; }
                int oldMain;
                using (var input = File.OpenRead(marker)) oldMain = input.ReadByte();
                if (oldMain != 0 && oldMain != 1) throw new InvalidDataException("Invalid save transaction marker");

                // Restore all files we can. Keep the journal until every restore completes.
                Exception error = null;
                for (int i = 0; i < files.Length; i++)
                {
                    try { RestoreSidecar(Snapshot(i), files[i]); }
                    catch (Exception ex) { if (error == null) error = ex; }
                }
                try
                {
                    if (oldMain == 0) File.Delete(target);
                    else if (File.Exists(previousMain))
                    {
                        if (File.Exists(target)) File.Replace(previousMain, target, null);
                        else File.Move(previousMain, target);
                    }
                    else if (!File.Exists(target)) throw new IOException("Original main save is unavailable");
                }
                catch (Exception ex) { if (error == null) error = ex; }
                if (error != null) throw error;
                Commit();
            }

            private static void RestoreSidecar(string source, string destination)
            {
                if (!File.Exists(source))
                {
                    if (File.Exists(destination)) File.Delete(destination);
                    return;
                }
                if (SameContents(source, destination)) return;
                string temporary = destination + ".rollback-" + Guid.NewGuid().ToString("N");
                try
                {
                    CopyFile(source, temporary);
                    if (File.Exists(destination)) File.Replace(temporary, destination, null);
                    else File.Move(temporary, destination);
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }
        }
    }
}
