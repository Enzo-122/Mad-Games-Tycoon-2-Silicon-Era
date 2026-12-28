using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MiyoStockMarket;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Mgt2PerfFix
{
    internal static class StockWeekPerformance
    {
        private sealed class Software
        {
            internal long DeveloperSales;
            internal long PublisherSales;
            internal long PublisherOnlySales;
            internal long Revenue;
            internal int ActiveGames;
        }

        private sealed class Hardware
        {
            internal long WeeklySales;
            internal long Units;
            internal float MarketShare;
        }

        private sealed class Snapshot
        {
            internal readonly gameScript[] Games;
            internal readonly platformScript[] Platforms;
            internal readonly Dictionary<int, Software> SoftwareByCompany = new Dictionary<int, Software>();
            internal readonly Dictionary<int, Hardware> HardwareByCompany = new Dictionary<int, Hardware>();

            internal Snapshot(mainScript main)
            {
                Games = main.games_ ? main.games_.arrayGamesScripts : null;
                Platforms = main.arrayPlatformsScripts;

                if (Games != null)
                {
                    foreach (gameScript game in Games)
                    {
                        if (!game || !game.isOnMarket) continue;
                        long sales = game.sellsPerWeek != null && game.sellsPerWeek.Length != 0
                            ? game.sellsPerWeek[0] : 0L;
                        int price = game.verkaufspreis != null && game.verkaufspreis.Length != 0
                            ? game.verkaufspreis[0] : 0;
                        Software publisher = GetSoftware(game.publisherID);
                        publisher.PublisherSales += sales;
                        publisher.Revenue += sales * price;
                        publisher.ActiveGames++;

                        // A company with both roles counts its own published games only once.
                        if (game.publisherID != game.developerID)
                        {
                            publisher.PublisherOnlySales += sales;
                            GetSoftware(game.developerID).DeveloperSales += sales;
                        }
                        else
                        {
                            publisher.DeveloperSales += sales;
                        }
                    }
                }

                if (Platforms == null) return;
                foreach (platformScript platform in Platforms)
                {
                    if (!platform || platform.typ < 0 || platform.typ > 2 || !platform.IsVerfuegbar()) continue;
                    Hardware totals;
                    if (!HardwareByCompany.TryGetValue(platform.ownerID, out totals))
                    {
                        totals = new Hardware();
                        HardwareByCompany.Add(platform.ownerID, totals);
                    }
                    if (platform.sellsPerWeek != null && platform.sellsPerWeek.Length != 0)
                        totals.WeeklySales += platform.sellsPerWeek[0];
                    totals.Units += Math.Max(0, platform.units);
                    // Preserve the source order and single-precision accumulation for each owner.
                    totals.MarketShare += Math.Max(0f, platform.GetMarktanteil());
                }
            }

            private Software GetSoftware(int id)
            {
                Software totals;
                if (!SoftwareByCompany.TryGetValue(id, out totals))
                {
                    totals = new Software();
                    SoftwareByCompany.Add(id, totals);
                }
                return totals;
            }

            internal bool Matches(mainScript main)
            {
                return ReferenceEquals(Games, main.games_ ? main.games_.arrayGamesScripts : null)
                    && ReferenceEquals(Platforms, main.arrayPlatformsScripts);
            }
        }

        private sealed class WeekScope
        {
            internal WeekScope Previous;
            internal StockMarketManager Manager;
            internal mainScript Main;
            internal Snapshot Data;
        }

        [ThreadStatic] private static WeekScope _week;

        // ProcessPublisher used List.Exists for every candidate, even when all
        // 4,000 firms were already listed. Only bypass known no-op calls. New
        // listings still run the original body, prices, RNG and shareholder setup.
        private sealed class Discovery
        {
            internal Discovery Previous;
            internal StockMarketManager Manager;
            internal List<StockCompany> Companies;
            internal readonly HashSet<int> Listed = new HashSet<int>();
        }
        [ThreadStatic] private static Discovery _discovery;

        private static void BeginDiscovery(StockMarketManager __instance, out Discovery __state)
        {
            __state = null;
            var companies = __instance.Companies;
            if (!__instance.IsInitialized || companies == null || companies.Count < 32) return;
            var scope = new Discovery { Previous = _discovery, Manager = __instance, Companies = companies };
            foreach (StockCompany c in companies)
            {
                if (c == null) return;
                scope.Listed.Add(c.ID);
            }
            _discovery = __state = scope;
        }

        private static void EndDiscovery(Discovery __state)
        {
            if (__state != null) _discovery = __state.Previous;
        }

        private static bool NeedsListing(StockMarketManager __instance, publisherScript __0)
        {
            Discovery scope = _discovery;
            return scope == null || !ReferenceEquals(scope.Manager, __instance) ||
                !ReferenceEquals(scope.Companies, __instance.Companies) || !__0 || !scope.Listed.Contains(__0.myID);
        }

        private static GameObject _room;
        private static int _roomScene;
        private static float _nextRoomProbe;

        internal static void Install(Harmony harmony)
        {
            Type manager = AccessTools.TypeByName("MiyoStockMarket.StockMarketManager");
            if (manager == null) return;
            MethodInfo weekly = AccessTools.Method(manager, "UpdateStocks", Type.EmptyTypes);
            Type company = AccessTools.TypeByName("MiyoStockMarket.StockCompany");
            MethodInfo stats = company == null ? null
                : AccessTools.Method(manager, "UpdateWeeklySalesStats", new[] { company });

            if (weekly != null && stats != null
                && AccessTools.Field(manager, "mS_") != null
                && AccessTools.Field(manager, "allowInitialization") != null
                && AccessTools.Field(manager, "loadSessionPending") != null)
            {
                // Industry Business's host authority and processed-week gates run first.
                harmony.Patch(weekly, prefix: Hook("BeginWeek", Priority.Last), finalizer: Hook("EndWeek", Priority.First));
                harmony.Patch(stats, prefix: Hook("ApplyWeeklyStats", Priority.Last));
            }
            else
            {
                Debug.LogWarning("[PerfFix] Stock weekly stats signatures did not match.");
            }

            MethodInfo check = AccessTools.Method(manager, "CheckForNewCompanies", Type.EmptyTypes);
            MethodInfo process = AccessTools.Method(manager, "ProcessPublisher", new[] { typeof(publisherScript) });
            if (check != null && process != null)
            {
                harmony.Patch(check, prefix: Hook("BeginDiscovery", Priority.Last), finalizer: Hook("EndDiscovery", Priority.First));
                harmony.Patch(process, prefix: Hook("NeedsListing", Priority.Last));
            }

            PatchRoomProbe(harmony, manager, "Update", Type.EmptyTypes);
            PatchRoomProbe(harmony, manager, "Init", new[] { typeof(mainScript) });
            Type bootstrap = AccessTools.TypeByName("MGT2MiyoFix.StockBootstrap");
            if (bootstrap != null) PatchRoomProbe(harmony, bootstrap, "Update", Type.EmptyTypes);
        }

        private static HarmonyMethod Hook(string name, int priority)
        {
            return new HarmonyMethod(typeof(StockWeekPerformance), name) { priority = priority };
        }

        private static void BeginWeek(StockMarketManager __instance, mainScript ___mS_,
            bool ___allowInitialization, bool ___loadSessionPending, out WeekScope __state)
        {
            __state = null;
            if (!___allowInitialization || ___loadSessionPending) return;
            // A cold manager may initialize inside UpdateStocks. Leave that call to its native path.
            Snapshot data = __instance.IsInitialized && ___mS_ ? new Snapshot(___mS_) : null;
            __state = new WeekScope { Previous = _week, Manager = __instance, Main = ___mS_, Data = data };
            _week = __state;
        }

        private static void EndWeek(WeekScope __state)
        {
            if (__state != null) _week = __state.Previous;
        }

        private static bool ApplyWeeklyStats(StockMarketManager __instance, mainScript ___mS_, StockCompany __0)
        {
            WeekScope week = _week;
            if (week == null || !ReferenceEquals(week.Manager, __instance) || week.Data == null
                || !___mS_ || !ReferenceEquals(week.Main, ___mS_) || __0 == null) return true;
            if (!week.Data.Matches(___mS_)) week.Data = new Snapshot(___mS_);

            StockCompany company = __0;
            Snapshot data = week.Data;
            company.PreviousWeeklySales = company.CurrentWeeklySales;
            company.PreviousWeeklyHardwareSales = company.CurrentWeeklyHardwareSales;
            company.PreviousWeeklyRevenue = company.CurrentWeeklyRevenue;
            company.PreviousActiveGames = company.CurrentActiveGames;
            company.PreviousStockShares = company.StockShares;

            Software software;
            data.SoftwareByCompany.TryGetValue(company.ID, out software);
            Hardware hardware;
            data.HardwareByCompany.TryGetValue(company.ID, out hardware);

            long sales = 0L;
            if (software != null)
            {
                if (company.IsDeveloper)
                {
                    sales = software.DeveloperSales;
                    if (company.IsPublisher) sales += software.PublisherOnlySales;
                }
                else if (company.IsPublisher)
                {
                    sales = software.PublisherSales;
                }
            }

            company.CurrentWeeklySales = sales;
            company.CurrentWeeklyHardwareSales = company.IsPlayer && hardware != null ? hardware.WeeklySales : 0L;
            company.CurrentHardwareUnits = hardware != null ? hardware.Units : 0L;
            company.CurrentHardwareMarketShare = hardware != null ? hardware.MarketShare : 0f;
            company.CurrentWeeklyRevenue = company.IsPublisher && software != null ? software.Revenue : 0L;
            company.CurrentActiveGames = company.IsPublisher && software != null ? software.ActiveGames : 0;
            return false;
        }

        private static void PatchRoomProbe(Harmony harmony, Type type, string name, Type[] parameters)
        {
            MethodInfo target = AccessTools.Method(type, name, parameters);
            if (target != null)
                harmony.Patch(target, transpiler: Hook("ReplaceRoomArray", Priority.Normal));
        }

        private static IEnumerable<CodeInstruction> ReplaceRoomArray(IEnumerable<CodeInstruction> input, MethodBase original)
        {
            var code = new List<CodeInstruction>(input);
            MethodInfo search = AccessTools.Method(typeof(GameObject), "FindGameObjectsWithTag", new[] { typeof(string) });
            int site = -1;
            for (int i = 1; i + 1 < code.Count; i++)
            {
                if (code[i - 1].opcode != OpCodes.Ldstr || !Equals(code[i - 1].operand, "Room")
                    || !code[i].Calls(search) || code[i + 1].opcode != OpCodes.Ldlen
                    || code[i + 1].labels.Count != 0 || code[i + 1].blocks.Count != 0) continue;
                if (site != -1) return code;
                site = i;
            }
            if (site < 0)
            {
                Debug.LogWarning("[PerfFix] Stock room probe did not match " + original.DeclaringType.FullName + "." + original.Name);
                return code;
            }

            bool poll = original.DeclaringType.FullName == "MiyoStockMarket.StockMarketManager" && original.Name == "Update";
            code[site].operand = AccessTools.Method(typeof(StockWeekPerformance), poll ? "PollRooms" : "CheckRooms");
            code[site + 1].opcode = OpCodes.Nop;
            return code;
        }

        private static int PollRooms(string tag)
        {
            return HasRoom(tag, true) ? 1 : 0;
        }

        private static int CheckRooms(string tag)
        {
            // Explicit initialization and the separate MiyoFix bootstrap must see newly created
            // rooms immediately, including the bootstrap's temporary tagged object.
            return HasRoom(tag, false) ? 1 : 0;
        }

        private static bool HasRoom(string tag, bool throttleMissingRoom)
        {
            int scene = SceneManager.GetActiveScene().handle;
            if (_roomScene != scene)
            {
                _room = null;
                _roomScene = scene;
                _nextRoomProbe = 0f;
            }
            if (_room && _room.activeInHierarchy && _room.CompareTag(tag)) return true;
            float now = Time.unscaledTime;
            if (throttleMissingRoom && now < _nextRoomProbe && ReferenceEquals(_room, null)) return false;
            _room = GameObject.FindWithTag(tag);
            _nextRoomProbe = now + 0.25f;
            return _room;
        }
    }
}
