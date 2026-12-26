using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Reflection.Emit;
using System.Collections.Generic;
using HarmonyLib;
using MiyoStockMarket;
using SiliconEra.UI;
using UnityEngine;

namespace Mgt2SiliconEraBalance
{
    internal static class SlotWriteGuard
    {
        const int Limit = 64 * 1024 * 1024;
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        static readonly Type GuardType = typeof(SlotWriteGuard);
        static readonly FieldInfo StockRoot = AccessTools.Field(typeof(DataPersistence), "_root");
        static readonly FieldInfo StockLoaded = AccessTools.Field(typeof(DataPersistence), "_loaded");
        static readonly FieldInfo LaptopPending = AccessTools.Field(typeof(SidecarRecoveryGuard), "laptopPending");
        static readonly FieldInfo IndustryPending = AccessTools.Field(typeof(SidecarRecoveryGuard), "industryPending");
        static readonly FieldInfo DamagedFiles = AccessTools.Field(typeof(AtomicFile), "Damaged");
        static Harmony harmony;
        static bool optionalWatchersInstalled;
        static FieldInfo worldSlot, opsSlot;
        static GUI_Main failedGui;
        static int failedFrame = -1;
        [ThreadStatic] static Pending current;
        sealed class Pending
        {
            public int Slot, Previous, PreviousWorld, PreviousOps;
            public mainScript Main;
            public SlotSaveFiles.Transaction Transaction;
            public FileStream FileLock;
            public object PreviousLaptop, PreviousIndustry;
            public StockMarketManager Market;
            public string PreviousMarketSlot;
            public bool Prepared, Published, Captured;
            public object CompleteMessage;
            public Pending Parent;
            public readonly HashSet<int> Expected = new HashSet<int>();
            public readonly HashSet<int> Written = new HashSet<int>();
            public readonly List<string> Damaged = new List<string>();
        }

        internal static void Install(Harmony h)
        {
            harmony = h;
            SlotSaveFiles.RecoverInterruptedSaves();
            Watch(h, typeof(LaptopBiz.LaptopPlugin), "SaveSlot", "ExpectLaptop");
            Watch(h, AccessTools.TypeByName("LaptopBiz.LaptopSave"), "Write", null, "SidecarWritten");
            Watch(h, typeof(Mgt2Industry.IndustryPlugin), "Save", "ExpectIndustry");
            Watch(h, AccessTools.TypeByName("Mgt2Industry.EcosystemSoloPersistence"), "Save", "ExpectEcosystem");
            Watch(h, typeof(Mgt2Industry.AtomicSidecar), "Write", null, "SidecarWritten");
            Watch(h, typeof(AtomicFile), "Write", null, "SidecarWritten");
            Watch(h, typeof(DataPersistence), "Save", "ExpectStock", null, "TrackStockWrite");
            h.Patch(AccessTools.Method(typeof(savegameScript), "Save", new Type[] { typeof(int) }),
                prefix: new HarmonyMethod(GuardType, "StartSave") { priority = Priority.First },
                transpiler: Patch("StageWrites"),
                finalizer: new HarmonyMethod(GuardType, "EndSave") { priority = Priority.Last });
            Watch(h, typeof(GUI_Main), "ShowGameHasSaved", "ShowSuccess");
            Watch(h, typeof(AtomicFile), "WriteRows", "WriteRows");
            Watch(h, typeof(AtomicFile), "ReadRows", "ReadRows");
            Watch(h, typeof(AtomicFile), "WriteText", "CheckText");
        }

        static void InstallOptionalWatchers()
        {
            if (optionalWatchersInstalled) return;
            Type world = AccessTools.TypeByName("Mgt2SiliconEraWorld.WorldState");
            Type ops = AccessTools.TypeByName("Mgt2SiliconEraOps.OpsState");
            worldSlot = world == null ? null : AccessTools.Field(world, "CurrentSlot");
            opsSlot = ops == null ? null : AccessTools.Field(ops, "CurrentSlot");
            Watch(harmony, world, "SaveSlot", "ExpectWorld");
            Watch(harmony, ops, "SaveSlot", "ExpectOps");
            Watch(harmony, AccessTools.TypeByName("Mgt2HardwareSuite.HardwareSuitePlugin"), "SaveRecovery", "ExpectHardware");
            Watch(harmony, AccessTools.TypeByName("Mgt2HistoricalMarket.HistoricalMarketPlugin"), "AfterSave",
                "ExpectHistorical", null, "TrackHistoricalWrite");
            optionalWatchersInstalled = true;
        }

        static HarmonyMethod Patch(string name)
        {
            return name == null ? null : new HarmonyMethod(GuardType, name);
        }

        static void Watch(Harmony h, Type type, string method, string prefix, string postfix = null, string transpiler = null)
        {
            if (type == null) return;
            var target = AccessTools.Method(type, method);
            if (target == null) throw new MissingMethodException(type.FullName, method);
            h.Patch(target, prefix: Patch(prefix), postfix: Patch(postfix), transpiler: Patch(transpiler));
        }

        static void StartSave(int __0, out Pending __state)
        {
            failedFrame = -1;
            failedGui = null;
            __state = new Pending { Parent = current, Slot = __0, Previous = PlayerPrefs.GetInt("ResumeGame", -1) };
            current = __state;
        }

        static IEnumerable<CodeInstruction> StageWrites(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> list = new List<CodeInstruction>(instructions);
            MethodInfo delete = AccessTools.Method(typeof(ES3),"DeleteFile",new Type[]{typeof(string)});
            MethodInfo dispose = AccessTools.Method(typeof(ES3Writer),"Dispose",Type.EmptyTypes);
            int start=list.FindIndex(delegate(CodeInstruction c){ return c.Calls(delete); });
            int stop=list.FindIndex(delegate(CodeInstruction c){ return c.Calls(dispose); });
            if(start<1 || stop<=start || list[start-1].opcode!=OpCodes.Ldloc_0 ||
               list.FindLastIndex(delegate(CodeInstruction c){return c.Calls(delete);})!=start ||
               list.FindLastIndex(delegate(CodeInstruction c){return c.Calls(dispose);})!=stop)
                throw new InvalidOperationException("Unexpected ES3 save layout");
            MethodInfo log = AccessTools.Method(typeof(Debug), "Log", new[] { typeof(object) });
            int complete = list.FindIndex(stop + 1, delegate(CodeInstruction c) { return c.Calls(log); });
            if (complete < 0) throw new InvalidOperationException("Missing native save completion message");
            list[complete].operand = AccessTools.Method(GuardType, "CaptureCompleteMessage");
            list.Insert(stop+1,new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(SlotWriteGuard),"Publish")));
            CodeInstruction old=list[start];
            old.opcode=OpCodes.Ldarg_0;
            old.operand=null;
            list.InsertRange(start+1,new CodeInstruction[]{
                new CodeInstruction(OpCodes.Ldfld,AccessTools.Field(typeof(savegameScript),"mS_")),
                new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(SlotWriteGuard),"Stage")),
                new CodeInstruction(OpCodes.Stloc_0)
            });
            return list;
        }

        static string Stage(string path, mainScript main)
        {
            Pending p = current;
            if (main && !main.multiplayer && !main.mpLobbyOpen && p != null)
            {
                var settings = new ES3Settings(path);
                if (settings.location == ES3.Location.File)
                {
                    p.Main = main;
                    if (p.Parent != null && p.Parent.Transaction != null)
                        throw new IOException("Another save is already in progress");
                    InstallOptionalWatchers();
                    p.FileLock = SlotSaveFiles.AcquireLock();
                    SlotSaveFiles.RecoverAllLocked();
                    p.Transaction = new SlotSaveFiles.Transaction(settings.FullPath, p.Slot);
                    p.PreviousLaptop = LaptopPending.GetValue(null);
                    p.PreviousIndustry = IndustryPending.GetValue(null);
                    p.PreviousWorld = worldSlot == null ? -1 : (int)worldSlot.GetValue(null);
                    p.PreviousOps = opsSlot == null ? -1 : (int)opsSlot.GetValue(null);
                    p.Market = StockMarketManager.Instance;
                    if (p.Market) p.PreviousMarketSlot = p.Market.CurrentSlot;
                    var damaged = (HashSet<string>)DamagedFiles.GetValue(null);
                    foreach (string file in p.Transaction.SidecarPaths)
                        if (damaged.Contains(file)) p.Damaged.Add(file);
                    p.Captured = true;
                    p.Transaction.Prepare();
                    p.Prepared = true;
                    return path + SlotSaveFiles.Transaction.StagedMainSuffix;
                }
            }
            ES3.DeleteFile(path);
            return path;
        }

        static void Publish()
        {
            Pending p = current;
            if (p == null || p.Transaction == null) return;
            p.Transaction.Publish();
            p.Published = true;
        }

        static void CaptureCompleteMessage(object message)
        {
            if (current != null && current.Transaction != null) current.CompleteMessage = message;
            else Debug.Log(message);
        }

        static Exception EndSave(Pending __state, ES3Writer ___writer, Exception __exception)
        {
            if (__state == null) return __exception;
            Pending p = __state;
            current = p.Parent;
            if (p.Transaction == null && !p.Main) return __exception;
            using (p.FileLock) return FinishSave(p, ___writer, __exception);
        }

        static Exception FinishSave(Pending p, ES3Writer writer, Exception exception)
        {
            Exception error = exception;
            if (error == null)
            {
                try
                {
                    if (!p.Published) throw new IOException("Main save was not published");
                    foreach (int expected in p.Expected)
                        if (!p.Written.Contains(expected))
                            throw new IOException("Sidecar did not finish writing: " + p.Transaction.SidecarPaths[expected]);
                    p.Transaction.Commit();
                    if (p.CompleteMessage != null) Debug.Log(p.CompleteMessage);
                    return null;
                }
                catch (Exception ex) { error = ex; }
            }
            if (p.Prepared && !p.Published && writer != null)
                try { writer.Dispose(); } catch (Exception) { }
            bool recovered = true;
            try
            {
                if (p.Transaction != null) p.Transaction.Rollback();
            }
            catch (Exception ex)
            {
                recovered = false;
                SiliconEraBalancePlugin.Log.LogError("Save slot " + p.Slot + " rollback is pending: " + ex.Message);
            }
            try { RestoreState(p); }
            catch (Exception ex) { SiliconEraBalancePlugin.Log.LogWarning("Could not restore save session markers: " + ex.Message); }
            SiliconEraBalancePlugin.Log.LogWarning("SAVE_SLOT_FAILED slot=" + p.Slot + " rolledBack=" + recovered + " " + error.Message);
            ReportFailure(p.Main, p.Slot, recovered);
            return null;
        }

        static void RestoreState(Pending p)
        {
            if (p.Previous < 0) PlayerPrefs.DeleteKey("ResumeGame");
            else PlayerPrefs.SetInt("ResumeGame", p.Previous);
            if (!p.Captured) return;
            if (worldSlot != null) worldSlot.SetValue(null, p.PreviousWorld);
            if (opsSlot != null) opsSlot.SetValue(null, p.PreviousOps);
            LaptopPending.SetValue(null, p.PreviousLaptop);
            IndustryPending.SetValue(null, p.PreviousIndustry);
            if (p.Market) p.Market.CurrentSlot = p.PreviousMarketSlot;
            if (p.Expected.Contains(SlotSaveFiles.Stock))
            {
                StockRoot.SetValue(null, null);
                StockLoaded.SetValue(null, false);
            }
            var damaged = (HashSet<string>)DamagedFiles.GetValue(null);
            foreach (string file in p.Transaction.SidecarPaths) damaged.Remove(file);
            damaged.UnionWith(p.Damaged);
        }

        static bool ShowSuccess(GUI_Main __instance)
        {
            if (failedFrame != Time.frameCount || !ReferenceEquals(failedGui, __instance)) return true;
            failedGui = null;
            return false;
        }

        static void ReportFailure(mainScript main, int slot, bool recovered)
        {
            if (!main || !main.guiMain_) return;
            failedFrame = Time.frameCount;
            failedGui = main.guiMain_;
            int language = main.settings_ == null ? -1 : main.settings_.language;
            string message;
            if (language == 3)
                message = "槽位 " + slot + " 保存失败。" + (recovered ? "原有存档和附档已保留。请关闭占用档案的程序后重试，或另存至其他槽位。" : "原档恢复尚未完成。请解除档案占用并重启游戏。");
            else if (language == 10)
                message = "欄位 " + slot + " 儲存失敗。" + (recovered ? "原有存檔與附檔已保留。請關閉佔用檔案的程式後重試，或另存至其他欄位。" : "原檔復原尚未完成。請解除檔案佔用並重新啟動遊戲。");
            else
                message = "Save failed for slot " + slot + ". " + (recovered ? "The previous save and its companion files were kept. Close any programs using them and retry, or choose another slot." : "The previous save could not be fully restored. Close any programs using these files and restart the game.");
            try { failedGui.CreateTopNewsInfo(message); }
            catch (Exception ex) { SiliconEraBalancePlugin.Log.LogWarning("Could not show save warning: " + ex.Message); }
        }

        static void Expect(int slot, int sidecar)
        {
            if (current != null && current.Published && current.Slot == slot) current.Expected.Add(sidecar);
        }

        static void ExpectWorld(int __0) { Expect(__0, SlotSaveFiles.World); }
        static void ExpectOps(int __0) { Expect(__0, SlotSaveFiles.Ops); }
        static void ExpectHardware(int __1) { Expect(__1, SlotSaveFiles.Hardware); }
        static void ExpectLaptop(int __0) { Expect(__0, SlotSaveFiles.Laptop); }
        static void ExpectIndustry(int __0, bool ___sessionReady)
        {
            if (___sessionReady) Expect(__0, SlotSaveFiles.Industry);
        }
        static void ExpectEcosystem(int __1) { Expect(__1, SlotSaveFiles.Ecosystem); }
        static void ExpectHistorical(object __0)
        {
            if (__0 != null && current != null) Expect(current.Slot, SlotSaveFiles.Historical);
        }
        static void ExpectStock(string __0, StockMarketManager __1)
        {
            int slot;
            if (__1 && __1.IsInitialized && int.TryParse(__0, out slot)) Expect(slot, SlotSaveFiles.Stock);
        }

        static void SidecarWritten(string __0, bool __runOriginal)
        {
            if (!__runOriginal || current == null || !current.Published) return;
            string fullPath = Path.GetFullPath(__0);
            string[] paths = current.Transaction.SidecarPaths;
            for (int i = 0; i < paths.Length; i++)
                if (string.Equals(paths[i], fullPath, StringComparison.OrdinalIgnoreCase)) current.Written.Add(i);
        }

        static IEnumerable<CodeInstruction> TrackHistoricalWrite(IEnumerable<CodeInstruction> instructions)
        {
            return TrackCalls(instructions,
                AccessTools.Method(typeof(File), "Move", new[] { typeof(string), typeof(string) }), "MoveSidecar",
                AccessTools.Method(typeof(File), "Replace", new[] { typeof(string), typeof(string), typeof(string) }), "ReplaceSidecar");
        }

        static IEnumerable<CodeInstruction> TrackStockWrite(IEnumerable<CodeInstruction> instructions)
        {
            return TrackCalls(instructions,
                AccessTools.Method(typeof(File), "WriteAllText", new[] { typeof(string), typeof(string) }), "WriteStockText",
                AccessTools.Method(typeof(File), "Copy", new[] { typeof(string), typeof(string), typeof(bool) }), "CopyStockBackup");
        }

        static IEnumerable<CodeInstruction> TrackCalls(IEnumerable<CodeInstruction> instructions, MethodInfo first,
            string replacement1, MethodInfo second, string replacement2)
        {
            int firstCount = 0, secondCount = 0;
            foreach (var code in instructions)
            {
                if (code.Calls(first)) { code.operand = AccessTools.Method(GuardType, replacement1); firstCount++; }
                else if (code.Calls(second)) { code.operand = AccessTools.Method(GuardType, replacement2); secondCount++; }
                yield return code;
            }
            if (firstCount != 1 || secondCount != 1) throw new InvalidOperationException("Unexpected companion save layout");
        }

        static void MoveSidecar(string source, string path)
        {
            File.Move(source, path);
            SidecarWritten(path, true);
        }

        static void ReplaceSidecar(string source, string path, string backup)
        {
            File.Replace(source, path, backup);
            SidecarWritten(path, true);
        }

        static void WriteStockText(string path, string contents)
        {
            if (current != null && current.Published && current.Expected.Contains(SlotSaveFiles.Stock))
            {
                AtomicFile.Write(path, delegate(Stream output)
                {
                    using (var writer = new StreamWriter(output, Utf8, 4096, true)) writer.Write(contents);
                });
            }
            else File.WriteAllText(path, contents);
        }

        static void CopyStockBackup(string source, string backup, bool overwrite)
        {
            // AtomicFile handles the previous stock file when its replacement is published.
            if (current == null || !current.Published || !current.Expected.Contains(SlotSaveFiles.Stock))
                File.Copy(source, backup, overwrite);
        }

        // World/Ops retain their SE190 checksum over UTF-16 code units, including line
        // endings. Bound both directions before the shared atomic writer replaces a file.
        static void CheckText(string __1)
        {
            if(string.IsNullOrEmpty(__1) || __1.Length>Limit || Utf8.GetByteCount(__1)>Limit)
                throw new InvalidDataException("Invalid hardware sidecar size");
        }

        static bool WriteRows(string __0,StringBuilder __1)
        {
            if(__1.Length<1 || __1.Length>Limit || __1[__1.Length-1]!='\n')
                throw new InvalidDataException("Invalid sidecar rows");
            AtomicFile.Write(__0,delegate(Stream output){
                char[] chunk=new char[4096];
                uint hash=2166136261u;
                // Reserve the fixed-width checksum; seek back only on our unpublished .tmp.
                using(var writer=new StreamWriter(output,Utf8,4096,true))
                {
                    writer.WriteLine("SE190\t00000000");
                    for(int i=0;i<__1.Length;i+=chunk.Length)
                    {
                        int count=Math.Min(chunk.Length,__1.Length-i);
                        __1.CopyTo(i,chunk,0,count);
                        unchecked {for(int j=0;j<count;j++)hash=(hash^chunk[j])*16777619u;}
                        writer.Write(chunk,0,count);
                        if(output.Position>Limit)throw new InvalidDataException("Sidecar exceeds 64 MiB");
                    }
                }
                if(output.Length>Limit)throw new InvalidDataException("Sidecar exceeds 64 MiB");
                output.Position=6;
                byte[] bytes=Encoding.ASCII.GetBytes(hash.ToString("X8"));
                output.Write(bytes,0,bytes.Length);
                output.Position=output.Length;
            });
            return false;
        }

        static bool ReadRows(Stream __0,int __1,int __2,ref string[] __result)
        {
            if(__0.CanSeek && __0.Length>Limit)throw new InvalidDataException("Sidecar exceeds 64 MiB");
            var rows=new List<string>();
            var row=new StringBuilder();
            string expected=null;
            uint hash=2166136261u;
            char[] buf=new char[4096];
            int total=0;
            using(var input=new StreamReader(__0,Utf8,true,4096,true))
            {
                int count;
                while((count=input.Read(buf,0,buf.Length))>0)
                {
                    total+=count;
                    if(total>Limit)throw new InvalidDataException("Sidecar exceeds limit");
                    for(int i=0;i<count;i++)
                    {
                        char ch=buf[i];
                        if(expected!=null)unchecked {hash=(hash^ch)*16777619u;}
                        if(ch!='\n'){row.Append(ch);continue;}
                        string line=row.ToString().TrimEnd('\r');
                        row.Length=0;
                        if(expected==null && rows.Count==0 && line.StartsWith("SE190\t",StringComparison.Ordinal))
                        {
                            if(line.Length!=14)throw new InvalidDataException("Invalid sidecar checksum");
                            expected=line.Substring(6);
                            continue;
                        }
                        if(line.Length==0 && rows.Count!=0)continue;
                        if(line.IndexOf('\t')<=0)throw new InvalidDataException("Invalid sidecar row");
                        if(rows.Count==0)
                        {
                            string[] header=line.Split('\t');
                            int version;
                            if(header.Length<__2 || header[0]!="VER" || !int.TryParse(header[1],out version) ||
                               version<1 || version>__1 || (expected==null && __1==9 && version>=9))
                                throw new InvalidDataException("Invalid sidecar version");
                            for(int k=2;k<__2;k++)int.Parse(header[k],System.Globalization.CultureInfo.InvariantCulture);
                        }
                        rows.Add(line);
                    }
                }
            }
            if(row.Length!=0 || rows.Count==0 || (expected!=null && hash.ToString("X8")!=expected))
                throw new InvalidDataException("Incomplete sidecar");
            __result=rows.ToArray();
            return false;
        }
    }
}
