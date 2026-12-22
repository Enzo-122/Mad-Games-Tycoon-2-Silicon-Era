using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SiliconEra.UI
{
    // Keep the last known good generation. A bad primary must not replace a valid .bak on the next save.
    public static class AtomicFile
    {
        private static readonly HashSet<string> Damaged = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        public static void Write(string path, Action<Stream> writer)
        {
            path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            try
            {
                using(var f = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    writer(f);
                    if (f.Length == 0) throw new InvalidDataException("Empty sidecar");
                    f.Flush(true);
                }
                if (!File.Exists(path)) File.Move(temp, path);
                else File.Replace(temp, path, Damaged.Contains(path) ? null : path + ".bak");
                Damaged.Remove(path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        public static bool TryRead(string path, Action<Stream> reader, Action<string> warn)
        {
            path = Path.GetFullPath(path);
            for(int i=0;i<2;i++)
            {
                string file = i==0 ? path : path+".bak";
                if (!File.Exists(file)) continue;
                try
                {
                    using (var f=File.OpenRead(file))
                    {
                        if (f.Length==0 || f.Length>64L*1024*1024) throw new InvalidDataException("Invalid sidecar size");
                        reader(f);
                    }
                    if (i==1) { Damaged.Add(path); if(warn!=null)warn("Recovered from "+Path.GetFileName(file)); }
                    else Damaged.Remove(path);
                    return true;
                }
                catch(Exception e)
                {
                    Damaged.Add(path);
                    if(warn!=null)warn("Cannot load "+Path.GetFileName(file)+": "+e.GetType().Name);
                }
            }
            return false;
        }
        public static string ReadText(Stream stream)
        {
            using(var reader=new StreamReader(stream,Utf8,true,4096,true))return reader.ReadToEnd();
        }
        public static void WriteText(string path,string text)
        {
            Write(path,delegate(Stream stream) { using(var sw=new StreamWriter(stream,Utf8,4096,true))sw.Write(text); });
        }
        // Read older line-based sidecars unchanged. A terminal check detects a torn final row or missing tail.
        private static uint Check(string text)
        {
            uint value=2166136261u;
            unchecked {for(int i=0;i<text.Length;i++)value=(value^text[i])*16777619u;}
            return value;
        }
        public static void WriteRows(string path,StringBuilder rows)
        {
            string text=rows.ToString();
            Write(path, delegate(Stream stream) {
                using(var sw=new StreamWriter(stream,Utf8,4096,true))
                {
                    sw.Write("SE190\t");sw.WriteLine(Check(text).ToString("X8"));
                    sw.Write(text);
                }
            });
        }
        public static string[] ReadRows(Stream stream, int maxVersion, int headerColumns)
        {
            string text=ReadText(stream);
            bool wrapped=text.StartsWith("SE190\t",StringComparison.Ordinal);
            if(wrapped)
            {
                int end=text.IndexOf('\n');
                if(end<14)throw new InvalidDataException("Missing version header");
                string sum=text.Substring(6,end-6).TrimEnd('\r');
                text=text.Substring(end+1);
                if(Check(text).ToString("X8")!=sum)throw new InvalidDataException("Incomplete sidecar");
            }
            if(!text.StartsWith("VER\t",StringComparison.Ordinal) || !text.EndsWith("\n",StringComparison.Ordinal))
                throw new InvalidDataException("Invalid or truncated sidecar");
            string[] head=text.Substring(0,text.IndexOf('\n')).TrimEnd('\r').Split('\t');
            int version;
            if(head.Length<headerColumns||!int.TryParse(head[1],out version)||version<1||version>maxVersion)
                throw new InvalidDataException("Unknown sidecar version");
            for(int i=2;i<headerColumns;i++) int.Parse(head[i],System.Globalization.CultureInfo.InvariantCulture);
            if(!wrapped && maxVersion==9 && version>=9)throw new InvalidDataException("Missing integrity header");
            var lines=text.Split(new[]{"\r\n","\n"},StringSplitOptions.RemoveEmptyEntries);
            foreach(string line in lines)if(line.IndexOf('\t')<=0)throw new InvalidDataException("Invalid row");
            return lines;
        }
    }
}