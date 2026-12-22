using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using LaptopBiz;
using Mgt2Industry;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Mgt2SiliconEraBalance
{
    internal static class SidecarRecoveryGuard
    {
        private const int LaptopLimit = 16 * 1024 * 1024;
        private const int IndustryLimit = 8 * 1024 * 1024;
        private const int RecoveryWeeks = 4;
        private static MethodInfo laptopRead;
        private const string RecoveryBackup = ".pre_recover.bak";

        private static ConfigEntry<bool> enabled;
        private static FieldInfo laptopMain, laptopInstance, laptopSettings, industryMain, industryState, industrySettings;
        private static MethodInfo laptopValidate, laptopHash, industryHash, industryWeek;
        private static Pending laptopPending, industryPending;
        private static readonly List<string> news = new List<string>();

        private static mainScript newsMain;


        private sealed class Pending
        {
            internal mainScript Main;
            internal string Path;
            internal bool Recovered;
        }

        internal static void Bind(ConfigFile config)
        {
            enabled = config.Bind("SaveRecovery", "EnableSidecarHashRecovery", true,
                "Recover valid single-player Laptop and Industry sidecars after a main save hash mismatch.");
        }

        internal static void Install(Harmony harmony)
        {
            var laptop = typeof(LaptopPlugin).Assembly.GetType("LaptopBiz.LaptopSave", true);
            laptopRead = AccessTools.Method(laptop, "Read");
            laptopSettings = AccessTools.Field(laptop, "Settings");
            laptopValidate = AccessTools.Method(laptop, "Validate");
            laptopHash = AccessTools.Method(laptop, "Hash");
            laptopMain = AccessTools.Field(typeof(LaptopPlugin), "Ms");
            laptopInstance = AccessTools.Field(typeof(LaptopPlugin), "Instance");
            var industry = typeof(IndustryPlugin);
            var atomic = industry.Assembly.GetType("Mgt2Industry.AtomicSidecar", true);
            var businessJson = industry.Assembly.GetType("Mgt2Industry.BusinessJson", true);
            industrySettings = AccessTools.Field(businessJson, "Settings");
            industryMain = AccessTools.Field(industry, "Main");
            industryState = AccessTools.Field(industry, "State");
            industryHash = AccessTools.Method(atomic, "Hash");
            industryWeek = AccessTools.Method(industry, "Week");
            harmony.Patch(AccessTools.Method(typeof(LaptopPlugin), "LoadSlot"), transpiler: Patch("UseGuardedReader"));
            harmony.Patch(AccessTools.Method(laptop, "Write"),
                prefix: Patch("BeforeLaptopWrite"), postfix: Patch("AfterLaptopWrite"));
            harmony.Patch(AccessTools.Method(industry, "Load"), transpiler: Patch("AfterIndustryStrictRead"));
            harmony.Patch(AccessTools.Method(industry, "Save"), prefix: Patch("BeforeIndustrySave"));
            harmony.Patch(AccessTools.Method(atomic, "Write"), postfix: Patch("AfterIndustryWrite"));
            SiliconEraBalancePlugin.Log.LogInfo("Installed single-player sidecar hash recovery.");
        }

        private static HarmonyMethod Patch(string name)
        {
            return new HarmonyMethod(typeof(SidecarRecoveryGuard), name);
        }

        private static bool SinglePlayer(mainScript main)
        {
            return enabled.Value && main != null && !main.multiplayer && !main.mpLobbyOpen;
        }

        private static mainScript LaptopMain()
        {
            var plugin = (LaptopPlugin)laptopInstance.GetValue(null);
            return plugin == null ? null : (mainScript)laptopMain.GetValue(plugin);
        }

        internal static void ResetSession()
        {
            laptopPending = null;
            industryPending = null;
            news.Clear();
            newsMain = null;
        }

        // Keep the original reader and its try/catch/leave paths intact on Mono x86.
        // Only redirect the caller. A valid primary or strict backup wins unconditionally.
        private static IEnumerable<CodeInstruction> UseGuardedReader(IEnumerable<CodeInstruction> instructions)
        {
            int changed = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.Calls(laptopRead))
                {
                    instruction.operand = AccessTools.Method(typeof(SidecarRecoveryGuard), "ReadStrictFirst")
                        .MakeGenericMethod(laptopRead.ReturnType);
                    changed++;
                }
                yield return instruction;
            }
            if (changed != 1) throw new InvalidOperationException("Unexpected LaptopPlugin.LoadSlot read path");
        }

        private static class StrictReader<T>
        {
            internal static readonly Func<string, string, int, T> Read =
                (Func<string, string, int, T>)Delegate.CreateDelegate(typeof(Func<string, string, int, T>), laptopRead);
        }

        private static T ReadStrictFirst<T>(string path, string nativePath, int week) where T : class
        {
            var main = LaptopMain();
            if (!SinglePlayer(main) || !IsSinglePlayerPath(path, "laptopbiz_savegame", ".json"))
                return StrictReader<T>.Read(path, nativePath, week);
            laptopPending = null;
            try { return StrictReader<T>.Read(path, nativePath, week); }
            catch (Exception original)
            {
                // The strict reader reports only its last failure. Check each candidate's
                // nonempty SHA independently before allowing a mismatch recovery.
                try
                {
                    if (original is InvalidDataException && File.Exists(nativePath))
                    {
                        string hash = (string)laptopHash.Invoke(null, new object[] { nativePath });
                        var snapshot = RecoverLaptop(typeof(T), path, hash, week);
                        if (snapshot != null)
                        {
                            RecordOutcome(main, path, true, true);
                            return (T)snapshot;
                        }
                    }
                }
                catch (Exception ex) { RecoveryWarning(path, ex); }
                if (HasFiles(path)) RecordOutcome(main, path, true, false);
                throw;
            }
        }

        internal static object RecoverLaptop(Type snapshotType, string path, string hash, int week)
        {
            if (!ValidHash(hash) || week < 0)
                return null;

            foreach (string candidate in Candidates(path))
            {
                try
                {
                    var json = ReadCandidate(candidate, LaptopLimit);
                    if (json == null || !IntegerEquals(json, "schema", 2) || !MismatchedHash(json, hash)
                        || !IntegerEquals(json, "version", 1) || !IntegerField(json, "week")
                        || !IntegerField(json, "lastSettledWeek") || !IntegerField(json, "totalCost")
                        || !IntegerField(json, "totalRevenue") || !(json["products"] is JArray)
                        || !(json["aiModels"] is JArray))
                        continue;

                    var snapshot = json.ToObject(snapshotType, Serializer(laptopSettings));
                    laptopValidate.Invoke(null, new object[] { snapshot, checked(week + RecoveryWeeks) });
                    if (Count(json["products"]) == 0 && (long)json["totalCost"] == 0
                        && (long)json["totalRevenue"] == 0 && (json.Value<int?>("capacityLevel") ?? 0) == 0
                        && (json.Value<int?>("researchWeeksLeft") ?? 0) == 0)
                        continue;

                    PreserveOriginals(path, LaptopLimit);
                    SiliconEraBalancePlugin.Log.LogWarning("Recovered laptop sidecar from " + Path.GetFileName(candidate));
                    return snapshot;
                }
                catch (Exception ex)
                {
                    RecoveryWarning(candidate, ex);
                }
            }

            return null;
        }

        // Keep the original strict primary/.bak loop and feed recovery into its normal
        // BackfillLaunchWeeks and RefreshSynergy path only after that loop has finished.
        private static IEnumerable<CodeInstruction> AfterIndustryStrictRead(IEnumerable<CodeInstruction> instructions)
        {
            var codes = instructions.ToList();
            int hashCall = codes.FindIndex(code => code.Calls(industryHash));
            var notice = AccessTools.Field(typeof(IndustryPlugin), "Notice");
            int noticeStore = codes.FindIndex(code => code.opcode == OpCodes.Stfld && Equals(code.operand, notice));
            if (hashCall < 0 || noticeStore < 6
                || (codes[noticeStore - 4].opcode != OpCodes.Brtrue && codes[noticeStore - 4].opcode != OpCodes.Brtrue_S))
                throw new InvalidOperationException("Unrecognized Industry load flow.");

            var store = codes[hashCall + 1];
            CodeInstruction loadHash;
            if (store.opcode == OpCodes.Stloc_3)
                loadHash = new CodeInstruction(OpCodes.Ldloc_3);
            else if (store.opcode == OpCodes.Stloc || store.opcode == OpCodes.Stloc_S)
                loadHash = new CodeInstruction(OpCodes.Ldloc, store.operand);
            else
                throw new InvalidOperationException("Unrecognized Industry hash local.");

            codes.InsertRange(noticeStore - 4, new[]
            {
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Ldarg_1),
                loadHash,
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SidecarRecoveryGuard), "FinishIndustryRead"))
            });
            return codes;
        }

        private static bool FinishIndustryRead(bool strictlyMatched, IndustryPlugin plugin, int slot, string hash)
        {
            var main = (mainScript)industryMain.GetValue(plugin);
            if (!SinglePlayer(main) || slot < 0)
                return strictlyMatched;

            industryPending = null;
            if (strictlyMatched)
                return true;

            string path = IndustryPath(slot);
            if (!HasFiles(path))
                return false;
            try
            {
                int week = (int)industryWeek.Invoke(null, new object[] { main });
                var state = RecoverIndustry(path, hash, week);
                if (state != null)
                {
                    industryState.SetValue(plugin, state);
                    RecordOutcome(main, path, false, true);
                    return true;
                }
            }
            catch (Exception ex)
            {
                RecoveryWarning(path, ex);
            }

            RecordOutcome(main, path, false, false);
            return false;
        }

        internal static IndustryState RecoverIndustry(string path, string hash, int week)
        {
            if (!ValidHash(hash) || week < 0)
                return null;

            foreach (string candidate in Candidates(path))
            {
                try
                {
                    var json = ReadCandidate(candidate, IndustryLimit);
                    if (json == null || !IntegerEquals(json, "version", 1) || !MismatchedHash(json, hash))
                        continue;

                    var state = json["state"] as JObject;
                    if (state == null || !(state["clock"] is JObject) || !IntegerField(state["clock"], "lastWeek")
                        || !(state["sideBusiness"] is JObject) || !(state["gpu"] is JObject) || !(state["ai"] is JObject)
                        || !(state["launch"] is JObject) || !(state["seasons"] is JObject) || !(state["studios"] is JObject)
                        || !(state["gpu"]["products"] is JArray) || !(state["ai"]["models"] is JArray))
                        continue;

                    var envelope = json.ToObject<IndustryEnvelope>(Serializer(industrySettings));
                    // Pass the sidecar's original hash to the native validator after
                    // separately confirming that it differs from the real main hash.
                    if (!envelope.Matches(envelope.mainSaveHash, checked(week + RecoveryWeeks))
                        || !HasIndustryBusiness(envelope.state))
                        continue;

                    PreserveOriginals(path, IndustryLimit);
                    SiliconEraBalancePlugin.Log.LogWarning("Recovered Industry sidecar from " + Path.GetFileName(candidate));
                    return envelope.state;
                }
                catch (Exception ex)
                {
                    RecoveryWarning(candidate, ex);
                }
            }

            return null;
        }

        private static bool HasIndustryBusiness(IndustryState state)
        {
            return state.gpu.products.Count > 0 || state.gpu.capacityLevel > 0 || state.gpu.totalCost > 0
                || state.gpu.totalRevenue > 0 || state.ai.models.Count > 0 || state.ai.totalCost > 0
                || state.ai.totalRevenue > 0 || state.fleetCompute > 0 || state.launch.plans.Count > 0
                || state.seasons.titles.Count > 0 || state.seasons.totalCost > 0 || state.seasons.totalRevenue > 0
                || state.studios.assignments.Count > 0;
        }

        private static bool BeforeLaptopWrite(string __0, object __2, int __3)
        {
            var main = LaptopMain();
            if (!AllowWrite(laptopPending, main, __0, LaptopLimit)) return false;
            if (IsPending(laptopPending, main, __0))
            {
                // A recovered snapshot may legitimately be a few weeks ahead.
                // Do not publish it as strictly aligned before native validation succeeds.
                try { laptopValidate.Invoke(null, new object[] { __2, __3 }); }
                catch (TargetInvocationException ex)
                {
                    RecoveryWarning(__0, ex);
                    QueueNews(main, Message(main, "笔记本附档未对齐，请核对数据并等游戏时间追上后再保存。",
                        "筆記型電腦附檔未對齊，請核對資料並等遊戲時間追上後再儲存。",
                        "Laptop data has not been realigned. Check your data and save after the game date catches up."));
                    return false;
                }
            }
            return true;
        }

        private static void AfterLaptopWrite(string __0, bool __runOriginal)
        {
            if (__runOriginal)
                CompleteAlignment(ref laptopPending, LaptopMain(), __0, LaptopLimit);
        }

        private static bool BeforeIndustrySave(IndustryPlugin __instance, int __0)
        {
            var main = (mainScript)industryMain.GetValue(__instance);
            if (!SinglePlayer(main) || industryPending == null || __0 < 0)
                return true;

            string path = IndustryPath(__0);
            if (!AllowWrite(industryPending, main, path, IndustryLimit))
                return false;

            if (IsPending(industryPending, main, path))
            {
                const string validationHash = "0000000000000000000000000000000000000000000000000000000000000000";
                var envelope = new IndustryEnvelope
                {
                    mainSaveHash = validationHash,
                    state = (IndustryState)industryState.GetValue(__instance)
                };
                if (!envelope.Matches(validationHash, (int)industryWeek.Invoke(null, new object[] { main })))
                {
                    QueueNews(main, Message(main, "显卡/AI 附档仍领先当前主存档。请等游戏时间追上后再保存。",
                        "顯示卡/AI 附檔仍領先目前的主存檔。請等遊戲時間追上後再儲存。",
                        "The recovered GPU/AI data is ahead of the current game date. Save again after the game catches up."));
                    return false;
                }
            }
            return true;
        }

        private static void AfterIndustryWrite(string __0, bool __runOriginal)
        {
            if (!__runOriginal || industryPending == null || IndustryPlugin.Instance == null)
                return;

            var main = (mainScript)industryMain.GetValue(IndustryPlugin.Instance);
            CompleteAlignment(ref industryPending, main, __0, IndustryLimit);
        }

        private static bool IsPending(Pending item, mainScript main, string path)
        {
            return item != null && SinglePlayer(main) && ReferenceEquals(item.Main, main)
                && string.Equals(item.Path, path, StringComparison.OrdinalIgnoreCase);
        }

        private static bool AllowWrite(Pending item, mainScript main, string path, int limit)
        {
            if (!IsPending(item, main, path))
                return true;
            if (!item.Recovered)
                return false;

            try
            {
                PreserveOriginals(path, limit);
                return true;
            }
            catch (Exception ex)
            {
                RecoveryWarning(path, ex);
                return false;
            }
        }

        private static void CompleteAlignment(ref Pending item, mainScript main, string path, int limit)
        {
            if (!IsPending(item, main, path) || !item.Recovered)
                return;

            try
            {
                Preserve(path + ".bak", limit);
                CopyAtomically(path, path + ".bak", limit, true);
                item = null;
                SiliconEraBalancePlugin.Log.LogInfo("Aligned primary and backup sidecar: " + Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                RecoveryWarning(path, ex);
                QueueNews(main, Message(main, "附档备份未能对齐，请检查后重新保存。", "附檔備份未能對齊，請檢查後重新儲存。",
                    "The sidecar backup could not be aligned. Check the save folder and save again."));
            }
        }

        private static void RecordOutcome(mainScript main, string path, bool laptop, bool recovered)
        {
            var outcome = new Pending { Main = main, Path = path, Recovered = recovered };
            if (laptop)
                laptopPending = outcome;
            else
                industryPending = outcome;

            string label = laptop ? "笔记本" : "显卡/AI";
            string traditionalLabel = laptop ? "筆記型電腦" : "顯示卡/AI";
            string englishLabel = laptop ? "Laptop" : "GPU/AI";
            if (recovered)
            {
                QueueNews(main, Message(main,
                    "主存档与" + label + "附档的哈希不一致，可能是上次保存中断或手动还原所致。已恢复业务数据。请核对后手动保存一次以对齐附档和备份。如果附档时间较新，请等游戏时间追上再保存。",
                    "主存檔與" + traditionalLabel + "附檔的雜湊不一致，可能是上次儲存中斷或手動還原所致。已恢復業務資料。請核對後手動儲存一次以對齊附檔和備份。如果附檔時間較新，請等遊戲時間追上再儲存。",
                    englishLabel + " data recovered after a save hash mismatch. Check your business data and save manually to realign the sidecar and backup. If the sidecar is ahead, save after the game catches up."));
            }
            else
            {
                SiliconEraBalancePlugin.Log.LogWarning("Protected unreadable sidecar from overwrite: " + Path.GetFileName(path));
                QueueNews(main, Message(main,
                    label + "附档未能安全恢复，已阻止覆盖原附档。请核对并还原同一槽位的配对文件。",
                    traditionalLabel + "附檔未能安全恢復，已阻止覆寫原附檔。請核對並還原同一欄位的配對檔案。",
                    englishLabel + " data could not be recovered safely. The original sidecar is protected. Restore the matching files for this slot."));
            }
        }

        private static string Message(mainScript main, string chinese, string traditional, string english)
        {
            int language = main.settings_ == null ? -1 : main.settings_.language;
            if (language == 3)
                return chinese;
            if (language == 10)
                return traditional;
            return english;
        }

        private static void QueueNews(mainScript main, string message)
        {
            if (!ReferenceEquals(newsMain, main))
            {
                news.Clear();
                newsMain = main;
            }
            if (!news.Contains(message))
                news.Add(message);
        }

        internal static void ShowPendingNews()
        {
            if (news.Count == 0)
                return;
            var main = newsMain;
            if (main == null || main.multiplayer || main.mpLobbyOpen)
            {
                news.Clear();
                newsMain = null;
                return;
            }

            var gui = main.guiMain_;
            if (gui == null || !gui.isActiveAndEnabled || gui.uiSprites == null || gui.uiSprites.Length <= 34)
                return;

            try
            {
                // CreateLeftNews silently skips everything when task notifications are muted.
                bool muted = main.settings_ != null && main.settings_.taskComplete;
                foreach (string message in news)
                {
                    if (muted) gui.CreateTopNewsInfo(message);
                    else gui.CreateLeftNews(-1, gui.uiSprites[34], message, gui.uiSprites[34]);
                }
            }
            catch (Exception ex)
            {
                SiliconEraBalancePlugin.Log.LogWarning("Could not display sidecar recovery news: " + ex.Message);
            }
            finally
            {
                news.Clear();
                newsMain = null;
            }
        }

        private static string IndustryPath(int slot)
        {
            return Path.Combine(Application.persistentDataPath, "savegame" + slot.ToString(CultureInfo.InvariantCulture) + ".industry.json");
        }

        private static bool IsSinglePlayerPath(string path, string prefix, string suffix)
        {
            string name = Path.GetFileName(path);
            int slot;
            return name != null && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) && name.Length > prefix.Length + suffix.Length
                && int.TryParse(name.Substring(prefix.Length, name.Length - prefix.Length - suffix.Length),
                    NumberStyles.None, CultureInfo.InvariantCulture, out slot);
        }

        private static bool HasFiles(string path)
        {
            return File.Exists(path) || File.Exists(path + ".bak");
        }

        private static IEnumerable<string> Candidates(string path)
        {
            yield return path;
            yield return path + ".bak";
        }

        private static JsonSerializer Serializer(FieldInfo settings)
        {
            return JsonSerializer.Create((JsonSerializerSettings)settings.GetValue(null));
        }

        private static JObject ReadCandidate(string path, int limit)
        {
            if (!File.Exists(path))
                return null;
            using (var file = OpenBounded(path, limit))
            using (var text = new StreamReader(file, new UTF8Encoding(false, true), true))
            using (var json = new JsonTextReader(text) { MaxDepth = 32, DateParseHandling = DateParseHandling.None })
            {
                var value = JObject.Load(json, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                if (json.Read())
                    throw new InvalidDataException("Unexpected content after the sidecar object.");
                return value;
            }
        }

        private static bool IntegerField(JToken value, string name)
        {
            var token = value[name];
            return token != null && token.Type == JTokenType.Integer;
        }

        private static bool IntegerEquals(JToken value, string name, int expected)
        {
            return IntegerField(value, name) && (long)value[name] == expected;
        }

        private static int Count(JToken value)
        {
            var array = value as JArray;
            return array == null ? 0 : array.Count;
        }

        private static bool MismatchedHash(JObject json, string mainHash)
        {
            var token = json["mainSaveHash"];
            string hash = token == null || token.Type != JTokenType.String ? null : (string)token;
            return ValidHash(hash) && !string.Equals(hash, mainHash, StringComparison.OrdinalIgnoreCase);
        }

        private static bool ValidHash(string hash)
        {
            return hash != null && hash.Length == 64 && hash.All(Uri.IsHexDigit);
        }

        private static void PreserveOriginals(string path, int limit)
        {
            Preserve(path, limit);
            Preserve(path + ".bak", limit);
        }

        private static void Preserve(string path, int limit)
        {
            if (!File.Exists(path))
                return;

            string backup = path + RecoveryBackup;
            if (File.Exists(backup))
            {
                if (FilesEqual(path, backup, limit))
                    return;
                backup = path + "." + Guid.NewGuid().ToString("N") + RecoveryBackup;
            }
            CopyAtomically(path, backup, limit, false);
        }

        private static FileStream OpenBounded(string path, int limit)
        {
            var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.SequentialScan);
            if (file.Length <= limit)
                return file;

            file.Dispose();
            throw new InvalidDataException("Sidecar exceeds its size limit.");
        }

        private static bool FilesEqual(string firstPath, string secondPath, int limit)
        {
            using (var first = OpenBounded(firstPath, limit))
            using (var second = OpenBounded(secondPath, limit))
            {
                if (first.Length != second.Length)
                    return false;
                var left = new byte[4096];
                var right = new byte[4096];
                int count;
                while ((count = first.Read(left, 0, left.Length)) > 0)
                {
                    int read = 0;
                    while (read < count)
                    {
                        int next = second.Read(right, read, count - read);
                        if (next == 0)
                            return false;
                        read += next;
                    }

                    for (int i = 0; i < count; i++)
                        if (left[i] != right[i])
                            return false;
                }
                return true;
            }
        }

        private static void CopyAtomically(string source, string destination, int limit, bool replace)
        {
            string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var input = OpenBounded(source, limit))
                using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    input.CopyTo(output, 8192);
                    output.Flush(true);
                }
                if (replace && File.Exists(destination))
                    File.Replace(temporary, destination, null);
                else
                    File.Move(temporary, destination);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
        }

        private static void RecoveryWarning(string path, Exception ex)
        {
            var cause = ex as TargetInvocationException;
            SiliconEraBalancePlugin.Log.LogWarning("Sidecar recovery " + Path.GetFileName(path) + ": "
                + (cause == null ? ex.Message : cause.InnerException.Message));
        }
    }
}
