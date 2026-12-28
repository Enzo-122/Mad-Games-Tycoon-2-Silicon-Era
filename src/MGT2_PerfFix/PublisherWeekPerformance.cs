using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Mgt2PerfFix
{
    internal static class PublisherWeekPerformance
    {
        private static readonly Dictionary<int, publisherScript> Publishers = new Dictionary<int, publisherScript>();
        private static publisherScript[] source;
        private static mainScript owner;

        // The stock API exposes exact-length arrays. Keep that contract even for
        // readers that run between two consecutive NPC creations.
        private sealed class Batch
        {
            internal Batch Parent;
            internal mainScript Main;
            internal games Games;
            internal bool Inside;
            internal bool Dirty;
            internal bool Added;
            internal gameScript Latest;
            internal gameScript[] PreviousScripts;
            internal GameObject[] PreviousObjects;
            internal List<gameScript> PreviousIps;
        }
        [ThreadStatic] private static Batch batch;
        internal static int Appends, Removals, NativeRefreshes;
        private static HarmonyMethod Hook(string method)
        {
            return new HarmonyMethod(typeof(PublisherWeekPerformance), method);
        }

        internal static void Install(Harmony harmony, ConfigFile config)
        {
            harmony.Patch(AccessTools.Method(typeof(mainScript), "FindPublishers"), postfix: Hook("Refresh"));
            Type g = typeof(gameScript);
            harmony.Patch(AccessTools.Method(g, "FindMyPublisher"), prefix: Hook("Publisher"));
            harmony.Patch(AccessTools.Method(g, "FindMyDeveloper"), prefix: Hook("Developer"));
            harmony.Patch(AccessTools.Method(g, "FindMyOwner"), prefix: Hook("Owner"));
            harmony.Patch(AccessTools.Method(typeof(games), "CreateNewGame", new[] {typeof(bool), typeof(bool)}),
                transpiler: Hook("PatchCreation"));
            DormantStudios.Install(harmony, config);
            harmony.Patch(AccessTools.Method(typeof(publisherScript), "CreateNewGame2", new[] {typeof(bool), typeof(bool)}),
                transpiler: Hook("PatchRejection"));
            harmony.Patch(AccessTools.Method(typeof(mainScript), "WochenUpdates"),
                prefix: Hook("Begin"), transpiler: Hook("PatchLoop"), finalizer: Hook("End"));
        }

        internal static void Reset()
        {
            source = null;
            owner = null;
            Publishers.Clear();
            batch = null;
            DormantStudios.Reset();
        }

        private static void Refresh(mainScript __instance)
        {
            owner = __instance;
            source = __instance.arrayPublisherScripts;
            Publishers.Clear();
            if (source == null) return;
            foreach (publisherScript p in source)
                if (p && !Publishers.ContainsKey(p.myID)) Publishers.Add(p.myID, p);
        }

        private static publisherScript Lookup(mainScript m, int id)
        {
            if (!m || id == -1 || m.arrayPublisherScripts == null) return null;
            if (!ReferenceEquals(m, owner) || !ReferenceEquals(m.arrayPublisherScripts, source)) Refresh(m);
            publisherScript p;
            if (Publishers.TryGetValue(id, out p) && p && p.myID == id) return p;
            // A publisher may still be receiving its ID during native loading.
            // A miss leaves the previous reference intact, as in the original.
            return null;
        }

        private static bool Publisher(gameScript __instance)
        {
            if (__instance.publisherID == -1) return false;
            publisherScript p = Lookup(__instance.mS_, __instance.publisherID);
            if (ReferenceEquals(p, null)) return true;
            __instance.pS_ = p; return false;
        }
        private static bool Developer(gameScript __instance)
        {
            if (__instance.developerID == -1) return false;
            publisherScript p = Lookup(__instance.mS_, __instance.developerID);
            if (ReferenceEquals(p, null)) return true;
            __instance.devS_ = p; return false;
        }
        private static bool Owner(gameScript __instance)
        {
            if (__instance.ownerID == -1) return false;
            publisherScript p = Lookup(__instance.mS_, __instance.ownerID);
            if (ReferenceEquals(p, null)) return true;
            __instance.ownerS_ = p; return false;
        }
        private static void Begin(mainScript __instance, out Batch __state)
        {
            __state = new Batch { Parent = batch, Main = __instance };
            batch = __state;
            Appends = Removals = NativeRefreshes = 0;
        }

        private static void End(Batch __state)
        {
            if (__state == null) return;
            try { Flush(__state); }
            finally { batch = __state.Parent; }
        }

        private static void Flush(Batch b)
        {
            if (b == null || !b.Dirty) return;
            b.Dirty = false;
            if (b.Games) { b.Games.FindGames(); NativeRefreshes++; }
        }

        private static gameScript WeeklyCreate(publisherScript p, bool a, bool c)
        {
            Batch b = batch;
            if (b == null || p.mS_ != b.Main) return p.CreateNewGame2(a,c);
            if (b.Games == null) b.Games = b.Main.games_;
            b.Inside = true;
            try { return p.CreateNewGame2(a,c); }
            finally { b.Inside = false; }
        }

        private static void EndPublisherLoop(unlockScript script, bool announce)
        {
            Flush(batch);
            script.CheckUnlock(announce);
        }

        private static IEnumerable<CodeInstruction> PatchLoop(IEnumerable<CodeInstruction> instructions)
        {
            var create = AccessTools.Method(typeof(publisherScript), "CreateNewGame2", new[] { typeof(bool), typeof(bool) });
            var unlock = AccessTools.Method(typeof(unlockScript), "CheckUnlock", new[] { typeof(bool) });
            int a=0, c=0;
            foreach (var i in instructions)
            {
                if (i.Calls(create)) { i.opcode=OpCodes.Call; i.operand=AccessTools.Method(typeof(PublisherWeekPerformance),"WeeklyCreate"); a++; }
                else if (i.Calls(unlock) && a==1) { i.opcode=OpCodes.Call; i.operand=AccessTools.Method(typeof(PublisherWeekPerformance),"EndPublisherLoop"); c++; }
                yield return i;
            }
            if (a != 1 || c != 1) throw new InvalidOperationException("Unsupported weekly publisher loop.");
        }
        private static IEnumerable<CodeInstruction> PatchCreation(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            return Redirect(instructions, original, 0, "Append");
        }
        private static IEnumerable<CodeInstruction> PatchRejection(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            return Redirect(instructions, original, 1, "Reject");
        }
        private static IEnumerable<CodeInstruction> Redirect(IEnumerable<CodeInstruction> sourceCode, MethodBase original, int index, string action)
        {
            var locals = original.GetMethodBody().LocalVariables;
            if (locals.Count <= index || locals[index].LocalType != typeof(gameScript))
                throw new InvalidOperationException("Unsupported game local in " + original.Name);
            var lookup = AccessTools.Method(typeof(games), "FindGames");
            int n=0;
            foreach (var i in sourceCode)
            {
                if (i.Calls(lookup))
                {
                    var arg=new CodeInstruction(index==0 ? OpCodes.Ldloc_0 : OpCodes.Ldloc_1);
                    arg.labels.AddRange(i.labels); i.labels.Clear();
                    yield return arg;
                    i.opcode=OpCodes.Call;
                    i.operand=AccessTools.Method(typeof(PublisherWeekPerformance),action); n++;
                }
                yield return i;
            }
            if (n!=1) throw new InvalidOperationException("FindGames changed in " + original.Name);
        }

        private static bool Active(Batch b, games list)
        {
            return b != null && b.Inside && ReferenceEquals(list,b.Games);
        }

        private static void Append(games list, gameScript item)
        {
            Batch b = batch;
            if (!Active(b,list)) { list.FindGames(); return; }
            b.Dirty = true;
            if (!b.Added || !item || !item.gameObject.activeInHierarchy || !item.CompareTag("Game") ||
                list.arrayGames == null || list.arrayGamesScripts == null || list.arrayMyIpScripts == null ||
                list.arrayGames.Length != list.arrayGamesScripts.Length)
            {
                list.FindGames(); NativeRefreshes++;
                b.Added = true;
                b.Latest = item;
                b.PreviousScripts = null; b.PreviousObjects = null;
                return;
            }
            // The previously returned game receives its owner/IP only after creation.
            if (b.Latest && b.Latest.ownerID == b.Main.myID && b.Latest.myID == b.Latest.mainIP &&
                !list.arrayMyIpScripts.Contains(b.Latest)) list.arrayMyIpScripts.Add(b.Latest);
            int count=list.arrayGamesScripts.Length;
            b.PreviousObjects=list.arrayGames; b.PreviousScripts=list.arrayGamesScripts;
            b.PreviousIps=list.arrayMyIpScripts;
            var objects=new GameObject[count+1];
            var scripts=new gameScript[count+1];
            Array.Copy(list.arrayGames,objects,count);
            Array.Copy(list.arrayGamesScripts,scripts,count);
            objects[count]=item.gameObject; scripts[count]=item;
            list.arrayGames=objects;list.arrayGamesScripts=scripts;
            if (item.ownerID == b.Main.myID && item.myID == item.mainIP) list.arrayMyIpScripts.Add(item);
            b.Latest=item;
            Appends++;
        }

        private static void Reject(games list, gameScript item)
        {
            Batch b = batch;
            if (Active(b,list) && ReferenceEquals(item, b.Latest) && b.PreviousScripts != null &&
                list.arrayGamesScripts.Length == b.PreviousScripts.Length+1 &&
                ReferenceEquals(list.arrayGamesScripts[b.PreviousScripts.Length], item) &&
                ReferenceEquals(b.PreviousIps, list.arrayMyIpScripts))
            {
                list.arrayGamesScripts = b.PreviousScripts; list.arrayGames = b.PreviousObjects;
                list.arrayMyIpScripts.Remove(item);
                b.Latest=null;b.PreviousScripts=null;b.PreviousObjects=null;
                Removals++;
                return;
            }
            list.FindGames();
            if (Active(b,list)) { b.Latest=null;b.PreviousScripts=null;NativeRefreshes++; }
        }
    }
}