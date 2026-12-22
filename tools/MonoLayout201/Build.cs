using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;

internal static class Backport201
{
    private const string Expected = "9D1495F147AC93C4F81F84538C1A326E8F8A6AEFC78D6289D798F3CE1162C5E9";
    private static void Require(bool ok, string context)
    {
        if (!ok) throw new InvalidDataException(context);
    }

    public static int Main(string[] args)
    {
        try { Run(args); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e.GetType().Name + " " + e.Message); return 1; }
    }
    private static void Run(string[] args)
    {
        if (args.Length != 3) throw new ArgumentException("Original DLL, compiled Layout.dll, new output DLL");
        byte[] input = File.ReadAllBytes(args[0]);
        using (SHA256 sha = SHA256.Create())
            Require(BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "") == Expected, "Unsupported MonoMod input");
        Require(!File.Exists(args[2]), "Output must be a new file");
        using (ModuleDefinition mod = ModuleDefinition.ReadModule(new MemoryStream(input)))
        using (ModuleDefinition helper = ModuleDefinition.ReadModule(args[1], new ReaderParameters { ReadingMode = ReadingMode.Immediate }))
        {
            Require(!mod.Assembly.Name.HasPublicKey, "Unexpected signed input");
            var refs = mod.AssemblyReferences.Select(x => x.FullName).ToArray();
            var original = mod.GetType("MonoMod.Utils.Extensions").Methods.Single(m => m.Name == "SetMonoCorlibInternal");
            var at = original.Body.Instructions.Single(i => i.Offset == 0x1d1);
            Require(at.OpCode == OpCodes.Stloc_S && ((VariableDefinition)at.Operand).Index == 4 &&
                    at.Previous.OpCode == OpCodes.Add && at.Next.OpCode == OpCodes.Ldloc_3 &&
                    original.Body.Instructions.Count(i => i.OpCode == OpCodes.Stind_I1) == 1,
                    "Unexpected offset calculation");
            var layout = helper.GetType("MonoMod.Utils.SiliconEraX86Layout");
            var resolve = layout.Methods.Single(m => m.Name == "Resolve");
            Require(resolve.Body.Instructions.Count > 20 && resolve.Body.ExceptionHandlers.Count == 1, "Helper not loaded");
            helper.Types.Remove(layout);
            mod.Types.Add(layout);
            // All external symbols of the helper live in mscorlib.
            foreach (var ar in helper.AssemblyReferences)
                Require(ar.Name == "mscorlib", ar.Name);
            var corlib = mod.AssemblyReferences.Single(x => x.Name == "mscorlib");
            foreach (var tr in helper.GetTypeReferences()) tr.Scope = corlib;
            layout.BaseType = mod.ImportReference(layout.BaseType);
            foreach (var f in layout.Fields) f.FieldType = mod.ImportReference(f.FieldType);
            resolve.ReturnType = mod.TypeSystem.Int32;
            resolve.Parameters[0].ParameterType = mod.TypeSystem.Int32;
            foreach (var l in resolve.Body.Variables) l.VariableType = mod.ImportReference(l.VariableType);
            foreach (var h in resolve.Body.ExceptionHandlers)
                if (h.CatchType != null) h.CatchType = mod.ImportReference(h.CatchType);
            foreach (var ins in resolve.Body.Instructions)
            {
                if (ins.Operand is MethodReference)
                    ins.Operand = mod.ImportReference((MethodReference)ins.Operand);
                if (ins.Operand is TypeReference)
                    ins.Operand = mod.ImportReference((TypeReference)ins.Operand);
            }
            var il = original.Body.GetILProcessor();
            il.InsertBefore(at, il.Create(OpCodes.Call, resolve));
            mod.Mvid = new Guid("58b8748a-0c93-4cb7-9bf7-c8f2ecb07201");
            mod.Write(args[2]);
            using (var check = ModuleDefinition.ReadModule(args[2]))
            {
                Require(refs.SequenceEqual(check.AssemblyReferences.Select(x => x.FullName)), "Dependency change");
                Require(check.GetType(layout.FullName).Methods.Single().Body.ExceptionHandlers.Count == 1, "Probe missing");
                Require(check.GetType("MonoMod.Utils.Extensions").Methods.Single(m => m.Name == original.Name)
                    .Body.Instructions.Count(i => i.OpCode == OpCodes.Call && ((MethodReference)i.Operand).FullName == resolve.FullName) == 1, "Call missing");
                Console.WriteLine("Verified {0} | {1} | {2} references", check.Assembly.Name, check.Mvid, refs.Length);
            }
        }
    }
}