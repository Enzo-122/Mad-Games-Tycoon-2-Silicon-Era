using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Threading;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mgt2PerfFix
{
    [BepInPlugin("mgt2.perffix", "MGT2 Silicon Era Performance Fix", "2.3.2")]
    public sealed class PerfFixPlugin : BaseUnityPlugin
    {
        private static ManualLogSource _log;
        private Harmony _harmony;
        private int _patchedDebugOverloads;
        private static ConfigEntry<bool> _suppressVerboseModDebugLogs;
        private static long _suppressedDebugLogCount;
        private static long _skippedStockAiLogBuilds;
        private static long _sceneSearchCount;
        private static int _stockAiLogSites;
        private static readonly string[] PlatformLogPrefixes =
        {
            "P_PC:", "P_CONSOLE:", "P_HANDHELD:", "P_PHONE:", "P_ARCADE:"
        };

        private static readonly MethodInfo DebugLog = typeof(Debug).GetMethod("Log", new[] { typeof(object) });
        private static readonly MethodInfo ConcatStringArray = typeof(string).GetMethod("Concat", new[] { typeof(string[]) });

        private static mainScript _cachedMain;
        private static GUI_Main _cachedGuiMain;
        private static Menu_Bank _cachedMenuBank;
        private static float _nextMainScan;
        private static float _nextGuiScan;
        private static float _nextBankScan;

        public static long SuppressedDebugLogCount
        {
            get { return Interlocked.Read(ref _suppressedDebugLogCount); }
        }

        public static long SkippedStockAiLogBuilds
        {
            get { return Interlocked.Read(ref _skippedStockAiLogBuilds); }
        }

        public static long SceneSearchCount
        {
            get { return Interlocked.Read(ref _sceneSearchCount); }
        }

        private void Awake()
        {
            _log = Logger;
            _harmony = new Harmony("mgt2.perffix");
            _suppressVerboseModDebugLogs = Config.Bind("Logging", "SuppressVerboseModDebugLogs", true,
                "Suppress recurring stock AI trade and platform share messages sent to Unity Debug.Log. Warnings, errors and startup messages remain enabled.");
            _patchedDebugOverloads = PatchDebugLog(new[] { typeof(object) });
            _patchedDebugOverloads += PatchDebugLog(new[] { typeof(object), typeof(UnityEngine.Object) });
            _harmony.Patch(AccessTools.Method(typeof(mainScript), "LoadPNG",new[]{typeof(string)}),
                prefix:new HarmonyMethod(typeof(PerfFixPlugin),"CachedIcon"),
                postfix:new HarmonyMethod(typeof(PerfFixPlugin),"RememberIcon"));
            SaveMemoryGuard.Install(_harmony, _log, Config);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // LoadPNG allocates both a runtime Sprite and Texture2D on every menu load.
        // Only static icon directories share assets. Never reuse save or player artwork.
        private static readonly Dictionary<string,Sprite> InstalledIcons =
            new Dictionary<string,Sprite>(StringComparer.OrdinalIgnoreCase);
        private static bool CachedIcon(string __0,ref Sprite __result,out string __state)
        {
            __state=null;
            if (string.IsNullOrEmpty(__0)) return true;
            string file=__0.Replace((char)92,'/');
            if (file.IndexOf("/CompanyLogos/",StringComparison.OrdinalIgnoreCase)<0 &&
                file.IndexOf("/Icons_Genres/",StringComparison.OrdinalIgnoreCase)<0 &&
                file.IndexOf("/Icons_GameplayFeatures/",StringComparison.OrdinalIgnoreCase)<0) return true;
            Sprite sprite;
            if(InstalledIcons.TryGetValue(file,out sprite) && sprite && sprite.texture)
            {
                __result=sprite; return false;
            }
            if(InstalledIcons.Count<4096 || InstalledIcons.ContainsKey(file)) __state=file;
            return true;
        }
        private static void RememberIcon(string __state,Sprite __result)
        {
            if(__state!=null && __result && __result.texture) InstalledIcons[__state]=__result;
        }

        private void Start()
        {
            // Keep the original mod methods and other Harmony patches in place.
            // Replace only the verified Unity object lookups in their bodies.
            int patched = 0;
            if (PatchModMethod("MiyoStockMarket.PlayerFinancialUI", "Update", "ReplaceSceneLookups", Type.EmptyTypes)) patched++;
            if (PatchModMethod("MGT2ChartEnhance.ChartPlugin", "Update", "ReplaceSceneLookups", Type.EmptyTypes)) patched++;
            if (PatchModMethod("MiyoStockMarket.StockMarketManager", "Update", "ReplaceSceneLookups", Type.EmptyTypes)) patched++;
            if (PatchModMethod("MiyoStockMarket.StockMarketManager", "UpdateStocks", "ReplaceSceneLookups", Type.EmptyTypes)) patched++;
            if (PatchModMethod("MiyoStockMarket.StockMarketUI", "OnGUI", "ReplaceSceneLookups", Type.EmptyTypes)) patched++;
            PatchModMethod("MiyoStockMarket.StockMarketManager", "SimulateAiTrading", "GuardStockAiLogFormatting",
                new[] { typeof(bool) });
            SaveBrowserBackup.Install(_harmony, _log);
            QaRoomPerformance.Install(_harmony, _log);
            StockWeekPerformance.Install(_harmony);
            SalesBatchPerformance.Install(_harmony);
            PublisherWeekPerformance.Install(_harmony, Config);
            GameTabPerformance.Install(_harmony);
            _log.LogInfo("[PerfFix] publisher batches, relationship safeguards, sales and valuation support ready. gameTab sites=" + GameTabPerformance.BoundSites);
            _log.LogInfo("MGT2 Performance Fix 2.3.2 active (cached scene lookups in " + patched + " methods, "
                + _stockAiLogSites + " guarded stock AI log sites, and " + _patchedDebugOverloads
                + " filtered Debug.Log overloads).");
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_harmony != null) _harmony.UnpatchSelf();
            ResetSceneCaches();
            _suppressVerboseModDebugLogs = null;
            _stockAiLogSites = 0;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ResetSceneCaches();
        }

        private static void ResetSceneCaches()
        {
            PublisherWeekPerformance.Reset();
            GameTabPerformance.Clear();
            _cachedMain = null;
            _cachedGuiMain = null;
            _cachedMenuBank = null;
            _nextMainScan = 0f;
            _nextGuiScan = 0f;
            _nextBankScan = 0f;
        }

        private int PatchDebugLog(Type[] parameters)
        {
            try
            {
                var original = typeof(Debug).GetMethod("Log", parameters);
                if (original == null) return 0;
                _harmony.Patch(original, prefix: new HarmonyMethod(typeof(PerfFixPlugin), "Prefix_DebugLog"));
                return 1;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Skip Unity Debug.Log patch with " + parameters.Length + " argument(s): " + ex.Message);
                return 0;
            }
        }

        private static bool Prefix_DebugLog(object __0)
        {
            var message = __0 as string;
            if (string.IsNullOrEmpty(message) || (message[0] != '[' && message[0] != 'P') ||
                !SuppressVerboseLogs()) return true;
            if (message[0] == '[')
            {
                if (message.StartsWith("[StockAI]", StringComparison.Ordinal) ||
                    message.StartsWith("[MiyoStockMarket] Updating Weekly Stocks", StringComparison.Ordinal))
                    return SuppressLog();
                return true;
            }
            for (int i = 0; i < PlatformLogPrefixes.Length; i++)
            {
                if (message.StartsWith(PlatformLogPrefixes[i], StringComparison.Ordinal))
                    return SuppressLog();
            }
            return true;
        }

        private static bool SuppressVerboseLogs()
        {
            ConfigEntry<bool> setting = _suppressVerboseModDebugLogs;
            return setting != null && setting.Value;
        }

        private static bool SuppressLog()
        {
            Interlocked.Increment(ref _suppressedDebugLogCount);
            return false;
        }

        private static bool ShouldBuildStockAiLog()
        {
            if (!SuppressVerboseLogs()) return true;
            Interlocked.Increment(ref _skippedStockAiLogBuilds);
            return SuppressLog();
        }

        private static Type FindType(string fullName)
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                var type = assemblies[i].GetType(fullName, false);
                if (type != null) return type;
            }
            return null;
        }

        private bool PatchModMethod(string typeName, string methodName, string transpilerName, Type[] parameters)
        {
            try
            {
                Type type = FindType(typeName);
                if (type == null) return false;
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                MethodInfo method = type.GetMethod(methodName, flags, null, parameters, null);
                if (method == null) return false;
                _harmony.Patch(method, transpiler: new HarmonyMethod(typeof(PerfFixPlugin), transpilerName));
                return true;
            }
            catch (Exception ex)
            {
                _log.LogWarning("Skip " + typeName + "." + methodName + " performance patch: " + ex.Message);
                return false;
            }
        }

        private static IEnumerable<CodeInstruction> ReplaceSceneLookups(
            IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            int replacements = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                var method = instruction.operand as MethodInfo;
                if (instruction.opcode == OpCodes.Call && method != null && method.IsGenericMethod &&
                    method.DeclaringType == typeof(UnityEngine.Object) && method.Name == "FindObjectOfType" &&
                    method.GetParameters().Length == 0)
                {
                    string replacement = null;
                    Type result = method.ReturnType;
                    if (result == typeof(mainScript)) replacement = "GetMainCached";
                    else if (result == typeof(GUI_Main)) replacement = "GetGuiCached";
                    else if (result == typeof(Menu_Bank)) replacement = "GetBankCached";
                    if (replacement != null)
                    {
                        instruction.operand = typeof(PerfFixPlugin).GetMethod(replacement,
                            BindingFlags.Static | BindingFlags.NonPublic);
                        replacements++;
                    }
                }
                yield return instruction;
            }
            if (replacements == 0)
                _log.LogWarning("No scene lookups matched in " + original.DeclaringType.FullName + "." + original.Name);
        }

        private static mainScript GetMainCached()
        {
            return FindActiveCached(ref _cachedMain, ref _nextMainScan);
        }

        private static GUI_Main GetGuiCached()
        {
            return FindActiveCached(ref _cachedGuiMain, ref _nextGuiScan);
        }

        private static T FindActiveCached<T>(ref T cached, ref float nextScan) where T : Component
        {
            if (cached != null && cached.gameObject.activeInHierarchy) return cached;
            float now = Time.unscaledTime;
            if (now < nextScan) return null;
            nextScan = now + 0.5f;
            Interlocked.Increment(ref _sceneSearchCount);
            cached = UnityEngine.Object.FindObjectOfType<T>();
            return cached;
        }

        private static Menu_Bank GetBankCached()
        {
            if (_cachedMenuBank != null) return _cachedMenuBank;
            float now = Time.unscaledTime;
            if (now < _nextBankScan) return null;
            _nextBankScan = now + 0.5f;
            GUI_Main gui = GetGuiCached();
            if (gui != null)
            {
                _cachedMenuBank = gui.GetComponentInChildren<Menu_Bank>(true);
                if (_cachedMenuBank == null && gui.menuOpen)
                {
                    Interlocked.Increment(ref _sceneSearchCount);
                    _cachedMenuBank = UnityEngine.Object.FindObjectOfType<Menu_Bank>();
                }
            }
            return _cachedMenuBank;
        }

        private static IEnumerable<CodeInstruction> GuardStockAiLogFormatting(
            IEnumerable<CodeInstruction> instructions, ILGenerator generator, MethodBase original)
        {
            var code = new List<CodeInstruction>(instructions);
            var sites = new List<KeyValuePair<int, int>>();
            for (int i = 0; i + 4 < code.Count; i++)
            {
                // The installed stock mod has two ten-part messages, one per
                // side of a trade. Verify the formatting-only block before branching.
                if (code[i].opcode != OpCodes.Ldc_I4_S || Convert.ToInt32(code[i].operand) != 10 ||
                    code[i + 1].opcode != OpCodes.Newarr || !Equals(code[i + 1].operand, typeof(string)) ||
                    code[i + 2].opcode != OpCodes.Dup || code[i + 3].opcode != OpCodes.Ldc_I4_0 ||
                    code[i + 4].opcode != OpCodes.Ldstr || !Equals(code[i + 4].operand, "[StockAI] ")) continue;
                int after = FindEndOfStockLog(code, i, original.DeclaringType);
                if (after >= 0) sites.Add(new KeyValuePair<int, int>(i, after));
            }
            if (sites.Count != 2)
            {
                _stockAiLogSites = 0;
                _log.LogWarning("Stock AI log formatting is unchanged because its two expected call sites did not match.");
                return code;
            }

            var guard = typeof(PerfFixPlugin).GetMethod("ShouldBuildStockAiLog",
                BindingFlags.Static | BindingFlags.NonPublic);
            for (int i = sites.Count - 1; i >= 0; i--)
            {
                int start = sites[i].Key;
                int next = sites[i].Value;
                Label skip = generator.DefineLabel();
                code[next].labels.Add(skip);
                var condition = new CodeInstruction(OpCodes.Call, guard);
                condition.labels.AddRange(code[start].labels);
                code[start].labels.Clear();
                code.Insert(start, condition);
                code.Insert(start + 1, new CodeInstruction(OpCodes.Brfalse, skip));
            }
            _stockAiLogSites = sites.Count;
            return code;
        }

        private static int FindEndOfStockLog(List<CodeInstruction> code, int start, Type stockType)
        {
            if (code[start].blocks.Count != 0) return -1;
            for (int i = start + 1; i + 2 < code.Count; i++)
            {
                CodeInstruction instruction = code[i];
                if (instruction.labels.Count != 0 || instruction.blocks.Count != 0) return -1;
                MethodInfo call = instruction.operand as MethodInfo;
                if (instruction.opcode == OpCodes.Call && Equals(call, ConcatStringArray))
                {
                    CodeInstruction log = code[i + 1];
                    return log.opcode == OpCodes.Call && Equals(log.operand, DebugLog) &&
                        log.labels.Count == 0 && log.blocks.Count == 0 && code[i + 2].blocks.Count == 0
                         ? i + 2 : -1;
                }
                if (!IsStockFormatInstruction(instruction, call, stockType)) return -1;
            }
            return -1;
        }

        private static bool IsStockFormatInstruction(CodeInstruction instruction, MethodInfo call, Type stockType)
        {
            OpCode op = instruction.opcode;
            if (op == OpCodes.Call)
            {
                if (call == null) return false;
                return (call.DeclaringType == stockType && call.Name == "StrategyName") ||
                    (call.Name == "ToString" && (call.DeclaringType == typeof(long) || call.DeclaringType == typeof(float)));
            }
            return op == OpCodes.Newarr || op == OpCodes.Dup || op == OpCodes.Stelem_Ref ||
                op == OpCodes.Ldloc_1 || op == OpCodes.Ldloca_S || op == OpCodes.Ldfld || op == OpCodes.Ldflda ||
                op == OpCodes.Ldstr || op == OpCodes.Ldc_I4_S ||
                (op.Value >= OpCodes.Ldc_I4_0.Value && op.Value <= OpCodes.Ldc_I4_8.Value);
        }
    }
}
