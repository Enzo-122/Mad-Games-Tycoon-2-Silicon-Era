// Compatibility backport for MonoMod.Utils 22.1.29.1. See MonoMod/MonoMod#329, #330.
// This type is embedded in MonoMod.Utils at build time. No companion DLL required.
using System;
using System.Reflection;

namespace MonoMod.Utils
{
    internal static class SiliconEraX86Layout
    {
        private static volatile int verifiedOffset;

        // Called only by SetMonoCorlibInternal, before calculating the address.
        // The old version already accounts for all layouts except the x86
        // Framework MonoAssemblyName with arch + three omission flags.
        internal static int Resolve(int legacy)
        {
            if (legacy != 79 || IntPtr.Size != 4) return legacy;
            int known = verifiedOffset;
            if (known != 0) return known;
            string core = typeof(object).Assembly.GetName().Name;
            const string missing = "SiliconEra.LayoutProbe.UnspecifiedVersion";
            try
            {
                Type.GetType(missing + ", " + core, true);
            }
            catch (TypeLoadException e)
            {
                // Mono's native name formatter began omitting missing version,
                // culture and token when it added the three flags to the ABI.
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                FieldInfo f = typeof(TypeLoadException).GetField("AssemblyName", flags)
                           ?? typeof(TypeLoadException).GetField("assemblyName", flags);
                if (e.TypeName == missing && f != null)
                {
                    string formatted = f.GetValue(e) as string;
                    if (formatted == core) known = legacy + 4; // 0x53 in 2022.3.2f1
                    else if (formatted == core + ", Version=0.0.0.0, Culture=neutral, PublicKeyToken=null")
                        known = legacy;
                    if (known != 0)
                    {
                        verifiedOffset = known;
                        return known;
                    }
                }
            }
            // Never write through an unrecognized layout.
            throw new InvalidOperationException("Unsupported x86 MonoAssemblyName layout (Silicon Era 2.0.1)");
        }
    }
}