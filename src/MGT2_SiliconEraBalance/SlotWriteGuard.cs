using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Reflection.Emit;
using System.Collections.Generic;
using HarmonyLib;
using SiliconEra.UI;
using UnityEngine;

namespace Mgt2SiliconEraBalance
{
    // ES3's own CommitBackup first deletes its target. Give it a private sibling file,
    // then publish the finished file before the original Save postfixes hash it.
    internal static class SlotWriteGuard
    {
        const int Limit = 64 * 1024 * 1024;
        static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        [ThreadStatic] static Pending current;
        sealed class Pending
        {
            public string Target, Temp;
            public bool Published;
            public int Previous;
            public Pending Parent;
        }

        internal static void Install(Harmony h)
        {
            Type type = typeof(SlotWriteGuard);
            h.Patch(AccessTools.Method(typeof(savegameScript), "Save", new Type[] { typeof(int) }),
                prefix:new HarmonyMethod(type,"StartSave") {priority=Priority.First},
                transpiler:new HarmonyMethod(type,"StageWrites"),
                finalizer:new HarmonyMethod(type,"EndSave"));
            h.Patch(AccessTools.Method(typeof(AtomicFile),"WriteRows"), prefix:new HarmonyMethod(type,"WriteRows"));
            h.Patch(AccessTools.Method(typeof(AtomicFile),"ReadRows"), prefix:new HarmonyMethod(type,"ReadRows"));
            h.Patch(AccessTools.Method(typeof(AtomicFile),"WriteText"), prefix:new HarmonyMethod(type,"CheckText"));
        }

        static void StartSave(out Pending __state)
        {
            __state = new Pending { Parent=current, Previous=PlayerPrefs.GetInt("ResumeGame",-1) };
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
            if(main && !main.multiplayer && !main.mpLobbyOpen && current!=null)
            {
                var settings=new ES3Settings(path);
                if(settings.location==ES3.Location.File)
                {
                    string sibling=path+".se-"+Guid.NewGuid().ToString("N")+".pending";
                    current.Target=settings.FullPath;
                    current.Temp=new ES3Settings(sibling).FullPath;
                    return sibling;
                }
            }
            ES3.DeleteFile(path);
            return path;
        }

        static void Publish()
        {
            Pending p=current;
            if(p==null || p.Temp==null)return;
            using(var stream=new FileStream(p.Temp,FileMode.Open,FileAccess.ReadWrite,FileShare.Read))
            {
                if(stream.Length<2)throw new InvalidDataException("Incomplete ES3 output");
                stream.Flush(true);
            }
            if(File.Exists(p.Target)) File.Replace(p.Temp,p.Target,null);
            else File.Move(p.Temp,p.Target);
            p.Published=true;
        }

        static void EndSave(Pending __state,ES3Writer ___writer)
        {
            if(__state==null)return;
            current=__state.Parent;
            if(__state.Temp==null || __state.Published)return;
            try { if(___writer!=null) ___writer.Dispose(); } catch(Exception) {}
            try
            {
                if(__state.Previous<0) PlayerPrefs.DeleteKey("ResumeGame");
                else PlayerPrefs.SetInt("ResumeGame",__state.Previous);
                File.Delete(__state.Temp);
                File.Delete(__state.Temp+".tmp");
            }
            catch(Exception e){ SiliconEraBalancePlugin.Log.LogWarning("Could not clear interrupted ES3 staging file: "+e.GetType().Name); }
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