using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Threading;
using BepInEx.Configuration;
using BepInEx.Logging;
using ES3Internal;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2PerfFix
{
    public static class SaveMemoryGuard
    {
        private const int HeaderLimit = 64 * 1024;
        // A multiplayer player name follows the previous player's map and object arrays.
        private const int MultiplayerHeaderLimit = 8 * 1024 * 1024;
        private const long LargeSaveSize = 64L * 1024 * 1024;
        private const long HighManagedHeap = 320L * 1024 * 1024;
        private const string UnreadableSave = "<Unreadable Save>";
        private static readonly MethodInfo LoadRawString = AccessTools.Method(typeof(ES3), "LoadRawString", new[] { typeof(string) });
        private static readonly MethodInfo CreateFileReader = AccessTools.Method(typeof(ES3Reader), "Create", new[] { typeof(string) });
        private static readonly byte[] EmptyObject = { (byte)'{', (byte)'}' };
        private static readonly Dictionary<string, SaveHeader> HeaderCache =
            new Dictionary<string, SaveHeader>(StringComparer.OrdinalIgnoreCase);

        private delegate ES3Reader StreamReaderFactory(Stream stream, ES3Settings settings);
        private static StreamReaderFactory _createReader;
        private static ManualLogSource _log;
        private static ConfigEntry<bool> _logMenuMetrics;
        private static long _headerProbeCount;
        private static long _headerBytesRead;
        private static long _metadataParseCount;
        private static long _metadataCacheHitCount;
        private static long _metadataBytesRead;
        private static long _slotErrorCount;
        private static long _slotOomCount;
        private static long _largeSaveCollectionCount;
        private static long _lastSaveSize;
        private static long _nextCollection;
        private static string _lastMenuStats;

        [ThreadStatic]
        private static MenuSample _menuSample;
        [ThreadStatic]
        private static bool _slotMetadataUnreadable;

        public static long HeaderProbeCount { get { return Interlocked.Read(ref _headerProbeCount); } }
        public static long HeaderBytesRead { get { return Interlocked.Read(ref _headerBytesRead); } }
        public static long MetadataParseCount { get { return Interlocked.Read(ref _metadataParseCount); } }
        public static long MetadataCacheHitCount { get { return Interlocked.Read(ref _metadataCacheHitCount); } }
        public static long MetadataBytesRead { get { return Interlocked.Read(ref _metadataBytesRead); } }
        public static long SlotErrorCount { get { return Interlocked.Read(ref _slotErrorCount); } }
        public static long SlotOomCount { get { return Interlocked.Read(ref _slotOomCount); } }
        public static long LargeSaveCollectionCount { get { return Interlocked.Read(ref _largeSaveCollectionCount); } }
        public static string LastMenuStats { get { return _lastMenuStats; } }

        private sealed class SaveHeader
        {
            internal long Size;
            internal DateTime Modified;
            internal bool Multiplayer;
            internal int Year;
            internal int Month;
            internal int Week;
            internal int Version;
            internal string Company;
            internal string Title;
            internal string Players;
            internal bool Unreadable;
        }

        private sealed class MenuSample
        {
            internal MenuSample Previous;
            internal long Started;
            internal long ManagedStart;
            internal long ManagedPeak;
            internal long MaxSlot;
            internal int Slots;
            internal readonly StringBuilder OccupiedSlotTimes = new StringBuilder();
        }

        private struct SlotSample
        {
            internal long Started;
            internal long PreviousProbes;
            internal bool PreviousUnreadable;
        }

        internal static void Install(Harmony harmony, ManualLogSource logger, ConfigFile config)
        {
            _log = logger;
            _logMenuMetrics = config.Bind("SaveMemory", "LogMenuMetrics", false,
                "Log sampled managed heap and slot timings when the save and load menus refresh.");
            try
            {
                MethodInfo create = AccessTools.Method(typeof(ES3Reader), "Create", new[] { typeof(Stream), typeof(ES3Settings) });
                _createReader = (StreamReaderFactory)Delegate.CreateDelegate(typeof(StreamReaderFactory), create);
                harmony.Patch(AccessTools.Method(typeof(savegameScript), "LoadSaveGameName", new[] { typeof(int) }),
                    prefix: Patch("TryGetSaveName"));
                harmony.Patch(AccessTools.Method(typeof(savegameScript), "IsSaveGameOutdatet", new[] { typeof(int) }),
                    prefix: Patch("TryGetSaveVersion"));
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not install bounded ES3 metadata reads: " + ex.Message);
            }

            InstallMenu(harmony, typeof(Menu_SaveGame));
            InstallMenu(harmony, typeof(Menu_LoadGame));
            try
            {
                harmony.Patch(AccessTools.Method(typeof(Menu_SaveGame), "BUTTON_SaveGame", new[] { typeof(int) }),
                    transpiler: Patch("ReplaceSaveButtonProbe"));
                harmony.Patch(AccessTools.Method(typeof(Menu_OverwriteSavegame), "BUTTON_Yes", Type.EmptyTypes),
                    transpiler: Patch("KeepPreviousSlot"), finalizer: Patch("CloseConfirmation"));
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not install save overwrite confirmation probe: " + ex.Message);
            }

            try
            {
                HarmonyMethod before = Patch("BeforeSave");
                before.priority = Priority.First;
                before.before = new[] { "mgt2.siliconerabalance" };
                HarmonyMethod after = Patch("AfterSave");
                after.priority = Priority.Last;
                after.after = new[] { "mgt2.siliconerabalance" };
                harmony.Patch(AccessTools.Method(typeof(savegameScript), "Save", new[] { typeof(int) }), prefix: before, postfix: after);
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not install save memory pressure hooks: " + ex.Message);
            }
        }

        private static HarmonyMethod Patch(string name)
        {
            return new HarmonyMethod(typeof(SaveMemoryGuard), name);
        }

        private static void InstallMenu(Harmony harmony, Type menu)
        {
            try
            {
                harmony.Patch(AccessTools.Method(menu, "LoadFile", new[] { typeof(int) }),
                    prefix: Patch("BeforeSlot"), transpiler: Patch("ReplaceRawRead"), finalizer: Patch("AfterSlot"));
                harmony.Patch(AccessTools.Method(menu, "Init", Type.EmptyTypes),
                    prefix: Patch("BeforeMenu"), finalizer: Patch("AfterMenu"));
            }
            catch (Exception ex)
            {
                _log.LogWarning("Could not install save memory hooks for " + menu.Name + ": " + ex.Message);
            }
        }

        private static IEnumerable<CodeInstruction> ReplaceRawRead(
            IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            return ReplaceCall(instructions, original, LoadRawString, "PeekSaveHeaderPrefix");
        }

        private static IEnumerable<CodeInstruction> ReplaceSaveButtonProbe(
            IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            return ReplaceCall(instructions, original, CreateFileReader, "CreateOverwriteProbe");
        }

        private static IEnumerable<CodeInstruction> ReplaceCall(IEnumerable<CodeInstruction> instructions, MethodBase original,
            MethodInfo target, string replacement)
        {
            List<CodeInstruction> code = instructions.ToList();
            List<CodeInstruction> matches = code.FindAll(instruction =>
                instruction.opcode == OpCodes.Call && Equals(instruction.operand, target));
            if (matches.Count != 1)
                throw new InvalidOperationException(original.DeclaringType.Name + "." + original.Name +
                    " has an unexpected number of calls to " + target.Name + ".");
            matches[0].operand = AccessTools.Method(typeof(SaveMemoryGuard), replacement);
            return code;
        }

        // The confirmation handler used to delete the old slot just to make the
        // second BUTTON_SaveGame probe return null. Keep the slot intact until
        // the writer publishes it. Consume once on this thread for this file.
        [ThreadStatic] private static string _confirmedPath;
        private static IEnumerable<CodeInstruction> KeepPreviousSlot(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            return ReplaceCall(instructions, original,
                AccessTools.Method(typeof(ES3), "DeleteFile", new[] { typeof(string) }), "ConfirmFile");
        }

        private static void ConfirmFile(string fileName)
        {
            var settings = new ES3Settings(fileName);
            if (fileName.StartsWith("savegame", StringComparison.OrdinalIgnoreCase) && IsPlainSave(settings))
                _confirmedPath = settings.FullPath;
            else
                ES3.DeleteFile(fileName);
        }

        private static void CloseConfirmation()
        {
            _confirmedPath = null;
        }

        private static ES3Reader CreateOverwriteProbe(string fileName)
        {
            ES3Settings settings = new ES3Settings(fileName);
            if (!IsPlainSave(settings))
                return ES3Reader.Create(settings);

            if (_confirmedPath != null && String.Equals(_confirmedPath, settings.FullPath, StringComparison.OrdinalIgnoreCase))
            {
                _confirmedPath = null;
                return null;
            }

            // The button only tests for null and disposes the reader. Existing files always require confirmation.
            return File.Exists(settings.FullPath) ? ES3Reader.Create(EmptyObject, settings) : null;
        }

        public static string PeekSaveHeaderPrefix(string fileName)
        {
            ES3Settings settings = new ES3Settings(fileName);
            Interlocked.Increment(ref _headerProbeCount);
            byte[] prefix = new byte[16];
            using (Stream stream = IsPlainSave(settings)
                ? new FileStream(settings.FullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 16)
                : ES3Stream.CreateStream(settings, ES3FileMode.Read))
            {
                if (stream == null)
                    return "";
                int count = 0;
                while (count < prefix.Length)
                {
                    int read = stream.Read(prefix, count, prefix.Length - count);
                    if (read == 0)
                        break;
                    count += read;
                }
                Interlocked.Add(ref _headerBytesRead, count);
                int start = count >= 3 && prefix[0] == 0xEF && prefix[1] == 0xBB && prefix[2] == 0xBF ? 3 : 0;
                return count > start && prefix[start] == (byte)'{' ? "{" : "";
            }
        }

        private static bool IsPlainSave(ES3Settings settings)
        {
            return settings.location == ES3.Location.File && settings.format == ES3.Format.JSON &&
                settings.encryptionType == ES3.EncryptionType.None;
        }

        private static ES3Settings GetSlotSettings(mainScript main, int slot)
        {
            return new ES3Settings(main.GetSavegameTitle() + slot + ".sav");
        }

        private static bool TryGetSaveName(savegameScript __instance, int __0, ref string __result)
        {
            mainScript main = __instance.GetComponent<mainScript>();
            textScript text = __instance.GetComponent<textScript>();
            if (!main || !text)
                return true;

            ES3Settings settings = GetSlotSettings(main, __0);
            if (!IsPlainSave(settings))
                return true;

            SaveHeader header = ReadHeader(settings, main.multiplayer);
            if (header == null)
            {
                __result = "<Missing File>";
                _slotMetadataUnreadable = true;
            }
            else if (header.Unreadable)
            {
                __result = UnreadableSave;
                _slotMetadataUnreadable = true;
            }
            else
            {
                string date = text.GetText(102) + header.Year + " " + text.GetText(103) +
                    header.Month + " " + text.GetText(104) + header.Week;
                __result = main.multiplayer
                    ? "<b>" + header.Title + " ▪ " + date + "</b>\n" + header.Players
                    : header.Title + "\n<b>" + date + " ▪ " + header.Company + "</b>";
            }
            return false;
        }

        private static bool TryGetSaveVersion(savegameScript __instance, int __0, ref bool __result)
        {
            mainScript main = __instance.GetComponent<mainScript>();
            if (!main)
                return true;

            ES3Settings settings = GetSlotSettings(main, __0);
            if (!IsPlainSave(settings))
                return true;

            SaveHeader header = ReadHeader(settings, main.multiplayer);
            if (header == null || header.Unreadable)
                _slotMetadataUnreadable = true;
            __result = header != null && (header.Unreadable || header.Version != __instance.saveGameVersion);
            return false;
        }

        private static SaveHeader ReadHeader(ES3Settings settings, bool multiplayer)
        {
            string path = settings.FullPath;
            FileInfo file = new FileInfo(path);
            if (!file.Exists)
                return null;

            SaveHeader cached;
            if (HeaderCache.TryGetValue(path, out cached) && cached.Size == file.Length &&
                cached.Modified == file.LastWriteTimeUtc && cached.Multiplayer == multiplayer)
            {
                Interlocked.Increment(ref _metadataCacheHitCount);
                return cached;
            }

            Interlocked.Increment(ref _metadataParseCount);
            SaveHeader header = new SaveHeader { Size = file.Length, Modified = file.LastWriteTimeUtc, Multiplayer = multiplayer };
            try
            {
                ReadMetadata(path, settings, header);
            }
            catch (Exception ex)
            {
                if (!IsMetadataFailure(ex))
                    throw;
                header.Unreadable = true;
                _log.LogWarning("Could not read save metadata for " + file.Name + ": " + ex.GetType().Name);
            }

            if (HeaderCache.Count >= 128)
                HeaderCache.Clear();
            HeaderCache[path] = header;
            return header;
        }

        private static bool IsMetadataFailure(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException || ex is FormatException ||
                ex is InvalidDataException || ex is InvalidOperationException || ex is KeyNotFoundException ||
                ex is NotSupportedException || ex is ArgumentException;
        }

        private static void ReadMetadata(string path, ES3Settings settings, SaveHeader header)
        {
            using (HeaderFileStream stream = new HeaderFileStream(path))
            {
                using (ES3Reader reader = _createReader(stream, settings))
                {
                    int[] globals = reader.Read<int[]>("globals_int");
                    string[] names = reader.Read<string[]>("globals_string");
                    if (globals == null || globals.Length <= 45 || names == null || names.Length <= 2)
                        throw new InvalidDataException("Save globals are incomplete.");
                    header.Year = globals[3];
                    header.Month = globals[4];
                    header.Week = globals[5];
                    header.Version = globals[45];
                    header.Company = names[0];
                    header.Title = names[2];

                    if (header.Multiplayer)
                    {
                        // Keep the core title and date even if later player metadata is absent.
                        stream.Limit = MultiplayerHeaderLimit;
                        try
                        {
                            header.Players = ReadPlayers(reader);
                        }
                        catch (Exception ex)
                        {
                            if (!IsMetadataFailure(ex))
                                throw;
                            _log.LogWarning("Could not read multiplayer player names for " + Path.GetFileName(path) +
                                ": " + ex.GetType().Name);
                        }
                    }
                }
            }
        }

        private static string ReadPlayers(ES3Reader reader)
        {
            StringBuilder players = new StringBuilder();
            for (int i = 0; i < 4; i++)
            {
                if (reader.Read<int>("MP_playerID" + i) == -1)
                    continue;
                if (i != 0)
                    players.Append(" ▪ ");
                players.Append(reader.Read<string>("MP_playerName" + i));
            }
            return players.ToString();
        }

        private sealed class HeaderFileStream : FileStream
        {
            internal int Limit = HeaderLimit;

            internal HeaderFileStream(string path)
                : base(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1024)
            {
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                long available = Limit - Position;
                if (available <= 0)
                    return 0;
                int read = base.Read(buffer, offset, (int)Math.Min(available, count));
                Interlocked.Add(ref _metadataBytesRead, read);
                return read;
            }
        }

        private static void BeforeMenu(out MenuSample __state)
        {
            __state = null;
            if (_logMenuMetrics == null || !_logMenuMetrics.Value)
                return;
            long heap = GC.GetTotalMemory(false);
            __state = new MenuSample
            {
                Previous = _menuSample,
                Started = Stopwatch.GetTimestamp(),
                ManagedStart = heap,
                ManagedPeak = heap
            };
            _menuSample = __state;
        }

        private static void AfterMenu(MethodBase __originalMethod, MenuSample __state)
        {
            if (__state == null)
                return;
            _menuSample = __state.Previous;
            long heap = GC.GetTotalMemory(false);
            string result = string.Format(CultureInfo.InvariantCulture,
                "menu={0} slots={1} ms={2:F2} maxSlotMs={3:F2} managedStart={4} managedPeak={5} managedEnd={6} occupiedSlotMs=[{7}]",
                __originalMethod.DeclaringType.Name, __state.Slots, Milliseconds(Stopwatch.GetTimestamp() - __state.Started),
                Milliseconds(__state.MaxSlot), __state.ManagedStart, Math.Max(__state.ManagedPeak, heap), heap,
                __state.OccupiedSlotTimes);
            _lastMenuStats = result;
            _log.LogInfo("Save menu metrics " + result);
        }

        private static void BeforeSlot(out SlotSample __state)
        {
            __state = new SlotSample { PreviousUnreadable = _slotMetadataUnreadable };
            _slotMetadataUnreadable = false;
            if (_menuSample == null)
                return;
            __state.Started = Stopwatch.GetTimestamp();
            __state.PreviousProbes = HeaderProbeCount;
        }

        private static Exception AfterSlot(MonoBehaviour __instance, int __0, SlotSample __state, Exception __exception)
        {
            bool unreadable = _slotMetadataUnreadable;
            _slotMetadataUnreadable = __state.PreviousUnreadable;
            MenuSample sample = _menuSample;
            if (sample != null && __state.Started != 0)
            {
                long elapsed = Stopwatch.GetTimestamp() - __state.Started;
                sample.Slots++;
                sample.MaxSlot = Math.Max(sample.MaxSlot, elapsed);
                sample.ManagedPeak = Math.Max(sample.ManagedPeak, GC.GetTotalMemory(false));
                if (__state.PreviousProbes != HeaderProbeCount)
                {
                    if (sample.OccupiedSlotTimes.Length > 0)
                        sample.OccupiedSlotTimes.Append(", ");
                    sample.OccupiedSlotTimes.AppendFormat(CultureInfo.InvariantCulture, "{0}:{1:F2}", __0, Milliseconds(elapsed));
                }
            }

            if (__exception is ThreadAbortException || __exception is StackOverflowException ||
                __exception is AccessViolationException)
                return __exception;
            if (__exception != null)
            {
                Interlocked.Increment(ref _slotErrorCount);
                if (__exception is OutOfMemoryException)
                    Interlocked.Increment(ref _slotOomCount);
                _log.LogWarning("Could not refresh " + __instance.GetType().Name + " slot " + __0 + ": " + __exception.GetType().Name);
            }
            try
            {
                Menu_LoadGame loadMenu = __instance as Menu_LoadGame;
                if (__exception != null)
                    MarkSlotUnreadable(__instance, __0);
                else if (unreadable && loadMenu)
                    loadMenu.uiObjects[0].transform.GetChild(__0).GetChild(0).GetComponent<Button>().interactable = false;
            }
            catch (Exception ex)
            {
                _log.LogDebug("Could not reset failed save slot controls: " + ex.GetType().Name);
            }
            return null;
        }

        private static double Milliseconds(long ticks)
        {
            return ticks * 1000.0 / Stopwatch.Frequency;
        }

        private static void MarkSlotUnreadable(MonoBehaviour menu, int slot)
        {
            Menu_LoadGame loadMenu = menu as Menu_LoadGame;
            GameObject[] controls = loadMenu ? loadMenu.uiObjects : ((Menu_SaveGame)menu).uiObjects;
            Transform row = controls[0].transform.GetChild(slot);
            Transform open = row.GetChild(0);
            if (loadMenu)
                open.GetComponent<Button>().interactable = false;
            open.GetChild(0).GetComponent<Text>().text = UnreadableSave;
            row.GetChild(2).gameObject.SetActive(false);
        }

        private static void BeforeSave(savegameScript __instance, int __0)
        {
            if (IntPtr.Size != 4)
                return;
            TryCollect(Math.Max(_lastSaveSize, GetSaveSize(__instance, __0, false)));
        }

        private static void AfterSave(savegameScript __instance, int __0)
        {
            _lastSaveSize = GetSaveSize(__instance, __0, true);
            if (IntPtr.Size == 4)
                TryCollect(_lastSaveSize);
        }

        private static long GetSaveSize(savegameScript instance, int slot, bool invalidateHeader)
        {
            try
            {
                mainScript main = instance.GetComponent<mainScript>();
                if (!main)
                    return 0;
                ES3Settings settings = GetSlotSettings(main, slot);
                if (!IsPlainSave(settings))
                    return 0;
                string path = settings.FullPath;
                if (invalidateHeader)
                    HeaderCache.Remove(path);
                FileInfo file = new FileInfo(path);
                return file.Exists ? file.Length : 0;
            }
            catch (Exception ex)
            {
                if (!IsMetadataFailure(ex))
                    throw;
                return 0;
            }
        }

        private static void TryCollect(long size)
        {
            long now = Stopwatch.GetTimestamp();
            if (now < _nextCollection || (size < LargeSaveSize && GC.GetTotalMemory(false) < HighManagedHeap))
                return;
            _nextCollection = now + Stopwatch.Frequency * 30L;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, false);
            Interlocked.Increment(ref _largeSaveCollectionCount);
        }
    }
}
