using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using LaptopBiz;
using Mgt2HardwareSuite;
using Mgt2Industry;
using MGT2Esports;
using MGT2Subscription;

namespace Mgt2HardwareNativeUI
{
    internal static class NativeHardwareKeys
    {
        private static Func<T> StaticField<T>(Type owner, string name)
        {
            var f = owner.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null) return null;
            var m = new DynamicMethod("ReadHardwareStatic", typeof(T), Type.EmptyTypes, owner.Module, true);
            var il = m.GetILGenerator(); il.Emit(OpCodes.Ldsfld, f); il.Emit(OpCodes.Ret);
            return (Func<T>)m.CreateDelegate(typeof(Func<T>));
        }

        private static Func<T, V> Field<T, V>(string name)
        {
            var f = typeof(T).GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null) return null;
            var m = new DynamicMethod("ReadHardwareField", typeof(V), new[] { typeof(T) }, typeof(T).Module, true);
            var il = m.GetILGenerator(); il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, f); il.Emit(OpCodes.Ret);
            return (Func<T, V>)m.CreateDelegate(typeof(Func<T, V>));
        }

        private static readonly Func<IndustryPlugin, IndustryState> Industry = Field<IndustryPlugin, IndustryState>("State");
        private static readonly Func<IndustryPlugin, string> IndustryNotice = Field<IndustryPlugin, string>("Notice");
        private static readonly Func<LaptopPlugin> LaptopInstance = StaticField<LaptopPlugin>(typeof(LaptopPlugin), "Instance");
        private static readonly Func<LaptopPlugin, LaptopState> Laptop = Field<LaptopPlugin, LaptopState>("State");
        private static readonly Func<SubscriptionPlugin> SubscriptionInstance = StaticField<SubscriptionPlugin>(typeof(SubscriptionPlugin), "Instance");
        private static readonly Func<EsportsPlugin> EsportsInstance = StaticField<EsportsPlugin>(typeof(EsportsPlugin), "Instance");
        private static readonly Func<SubscriptionPlugin, Dictionary<int, int>> Enrolled = Field<SubscriptionPlugin, Dictionary<int, int>>("_enrolled");
        private static readonly Func<SubscriptionPlugin, Dictionary<int, int>> DayOne = Field<SubscriptionPlugin, Dictionary<int, int>>("_dayOne");
        private static readonly Func<SubscriptionPlugin, Dictionary<int, int>> Reservations = Field<SubscriptionPlugin, Dictionary<int, int>>("_reservations");
        private static readonly Func<EsportsPlugin, Dictionary<int, int>> Levels = Field<EsportsPlugin, Dictionary<int, int>>("_sponsorshipLevels");
        private static readonly Func<EsportsPlugin, Dictionary<int, int>> PaidLevels = Field<EsportsPlugin, Dictionary<int, int>>("_sponsorshipPaidLevels");

        private static void AddMap(ref HardwareUiKey key, Dictionary<int, int> values)
        {
            key.Add(values == null ? -1 : values.Count);
            if (values == null) return;
            foreach (var pair in values) { key.Add(pair.Key); key.Add(pair.Value); }
        }

        internal static bool InputFocused()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            var selected = events == null ? null : events.currentSelectedGameObject;
            var input = selected == null ? null : selected.GetComponent<UnityEngine.UI.InputField>();
            return input != null && input.isFocused;
        }

        internal static HardwareUiKey Structure(int view)
        {
            var main = NativeThemeKit.Main;
            var key = HardwareUiKey.StructureStart(main, view);
            if (view == 1 || view >= 3) key.AddGameStructure(main);
            if (view == 0 || view == 2 || view == 3 || view == 6)
            {
                var plugin = IndustryPlugin.Instance;
                var state = plugin && Industry != null ? Industry(plugin) : null;
                key.Add(state != null);
                if (state != null)
                {
                    var gpu = state.gpu;
                    var products = gpu == null ? null : gpu.products;
                    key.Add(products == null ? -1 : products.Count);
                    if (products != null) for (int i = 0; i < products.Count; i++)
                    {
                        var p = products[i]; if (p == null) { key.Add(0); continue; }
                        key.Add(p.design == null ? null : p.design.name); key.Add(p.roomId);
                        key.Add(p.devPointsTotal > p.devPointsDone); key.Add(p.researchWeeksLeft > 0);
                        key.Add(p.onMarket); key.Add(p.discontinued); key.Add(p.stock > 0);
                        key.Add(p.superRefreshWeeksLeft > 0); key.Add(p.superRefreshed); key.Add(p.driverOptimized);
                        key.Add(!string.IsNullOrEmpty(p.pauseReason));
                        key.Add(p.weeklySalesHistory == null ? -1 : p.weeklySalesHistory.Length);
                        if (p.design != null) key.Add((int)p.design.market);
                    }
                    var models = view != 2 || state.ai == null ? null : state.ai.models;
                    key.Add(models == null ? -1 : models.Count);
                    if (models != null) for (int i = 0; i < models.Count; i++)
                    {
                        var m = models[i]; if (m == null) { key.Add(0); continue; }
                        key.Add(m.name); key.Add(m.researchWeeksLeft > 0); key.Add(m.retired);
                        key.Add(m.api); key.Add(m.subscription); key.Add(m.enterprise);
                    }
                    var plans = view != 3 || state.launch == null ? null : state.launch.plans;
                    key.Add(plans == null ? -1 : plans.Count);
                    if (plans != null) for (int i = 0; i < plans.Count; i++)
                    {
                        var p = plans[i]; if (p == null) { key.Add(0); continue; }
                        key.Add(p.gameId); key.Add(p.developerId); key.Add(p.backlashTriggered); key.Add(p.crisisPrUsed);
                    }
                    var titles = view != 3 || state.seasons == null ? null : state.seasons.titles;
                    key.Add(titles == null ? -1 : titles.Count);
                    if (titles != null) for (int i = 0; i < titles.Count; i++)
                    {
                        var t = titles[i]; if (t == null) { key.Add(0); continue; }
                        key.Add(t.gameId); key.Add(t.number); key.Add(t.status);
                    }
                    var assignments = view != 3 || state.studios == null ? null : state.studios.assignments;
                    key.Add(assignments == null ? -1 : assignments.Count);
                    if (assignments != null) for (int i = 0; i < assignments.Count; i++)
                    {
                        var a = assignments[i]; if (a == null) { key.Add(0); continue; }
                        key.Add(a.studioId); key.Add(a.developmentId); key.Add(a.enabled);
                    }
                }
            }
            if (view == 1 || view == 6)
            {
                var plugin = LaptopInstance == null ? null : LaptopInstance();
                var state = plugin && Laptop != null ? Laptop(plugin) : null;
                key.Add(state != null);
                if (state != null)
                {
                    key.Add(state.researchTier > 0); key.Add(state.unlockedTier);
                    var products = state.products; key.Add(products == null ? -1 : products.Count);
                    if (products != null) for (int i = 0; i < products.Count; i++)
                    {
                        var p = products[i]; if (p == null) { key.Add(0); continue; }
                        key.Add(p.laptopId); key.Add(p.platformId); key.Add(p.developmentPending); key.Add(p.developmentCancelled);
                        key.Add(p.onMarket); key.Add(p.discontinued); key.Add(p.clearanceMode);
                        key.Add(p.optimizations < 3); key.Add(!string.IsNullOrEmpty(p.pauseReason));
                        key.Add(p.linkedGpuName); key.Add(p.lastWeekGpuShortage > 0);
                        key.Add(p.weeklySalesHistory == null ? -1 : p.weeklySalesHistory.Length);
                    }
                }
            }
            if (view == 4 && SubscriptionInstance != null && SubscriptionInstance())
            {
                var p = SubscriptionInstance();
                if (Enrolled != null) AddMap(ref key, Enrolled(p));
                if (DayOne != null) AddMap(ref key, DayOne(p));
                if (Reservations != null) AddMap(ref key, Reservations(p));
            }
            if (view == 5 && EsportsInstance != null && EsportsInstance())
            {
                var p = EsportsInstance();
                if (Levels != null) AddMap(ref key, Levels(p));
                if (PaidLevels != null) AddMap(ref key, PaidLevels(p));
            }
            return key;
        }

        internal static HardwareUiKey Start(int view)
        {
            var main = NativeThemeKit.Main;
            var key = HardwareUiKey.Start(main, view);
            if (view == 1 || view >= 3) key.AddGames(main);
            if (view <= 3 || view == 6)
            {
                var plugin = IndustryPlugin.Instance;
                var state = plugin && Industry != null ? Industry(plugin) : null;
                key.Add(state != null);
                if (state != null)
                {
                    if (IndustryNotice != null) key.Add(IndustryNotice(plugin));
                    key.Add(state.fleetCompute); key.Add(state.fleetOnline);
                    var g = state.gpu;
                    if (g != null)
                    {
                        key.Add(g.capacityLevel); key.Add(g.producedThisWeek); key.Add(g.brandReputation);
                        key.Add(g.lastWeekRevenue); key.Add(g.lastWeekCost); key.Add(g.lastWeekRmaCost);
                        var products = g.products; key.Add(products == null ? -1 : products.Count);
                        if (products != null) for (int i = 0; i < products.Count; i++)
                        {
                            var p = products[i]; if (p == null) { key.Add(0); continue; }
                            key.Add(p.roomId); key.Add(p.researchWeeksLeft); key.Add(p.devPointsTotal); key.Add(p.devPointsDone);
                            key.Add(p.pauseReason); key.Add(p.stock); key.Add(p.onMarket); key.Add(p.discontinued);
                            key.Add(p.unitsSold); key.Add(p.revenue); key.Add(p.productionCost); key.Add(p.lastWeekSales);
                            key.Add(p.installedUnits); key.Add(p.launchWeek); key.Add(p.superRefreshWeeksLeft);
                            key.Add(p.superRefreshed); key.Add(p.driverOptimized); key.Add(p.weeklySalesHistory);
                            var d = p.design;
                            if (d == null) { key.Add(0); continue; }
                            key.Add(d.name); key.Add(d.vendor); key.Add(d.referenceId); key.Add(d.year); key.Add(d.tier);
                            key.Add((int)d.market); key.Add(d.vramGb); key.Add(d.performance); key.Add(d.bandwidth);
                            key.Add(d.efficiency); key.Add(d.ecosystem); key.Add(d.powerWatts); key.Add(d.unitCost); key.Add(d.price);
                        }
                    }
                    var ai = view == 2 ? state.ai : null;
                    if (ai != null)
                    {
                        key.Add(ai.ownedCompute); key.Add(ai.lastWeekRevenue); key.Add(ai.lastWeekCost);
                        key.Add(ai.lastWeekUsedCompute); key.Add(ai.lastWeekRentedCompute);
                        key.Add(ai.assistQa); key.Add(ai.assistArtAudio); key.Add(ai.assistCoreDev);
                        var models = ai.models; key.Add(models == null ? -1 : models.Count);
                        if (models != null) for (int i = 0; i < models.Count; i++)
                        {
                            var m = models[i]; if (m == null) { key.Add(0); continue; }
                            key.Add(m.name); key.Add(m.sizeTier); key.Add(m.researchWeeksLeft); key.Add(m.quality);
                            key.Add(m.api); key.Add(m.subscription); key.Add(m.enterprise); key.Add(m.retired);
                            key.Add(m.totalRevenue); key.Add(m.lastWeekRevenue); key.Add(m.lastWeekCost);
                            key.Add(m.apiPrice); key.Add(m.subscriptionPrice); key.Add(m.enterprisePrice);
                        }
                    }
                    var launch = view != 3 || state.launch == null ? null : state.launch.plans;
                    key.Add(launch == null ? -1 : launch.Count);
                    if (launch != null) for (int i = 0; i < launch.Count; i++)
                    {
                        var p = launch[i]; if (p == null) { key.Add(0); continue; }
                        key.Add(p.gameId); key.Add(p.developerId); key.Add(p.startYear); key.Add(p.startMonth);
                        key.Add(p.title); key.Add(p.baseDemand); key.Add(p.extraDemand); key.Add(p.backlashTriggered);
                        key.Add(p.crisisPrUsed); key.Add(p.crisisPrCost); key.Add(p.closedWeek);
                        if (p.campaigns != null) for (int j = 0; j < p.campaigns.Count; j++)
                        { var c = p.campaigns[j]; if (c != null) { key.Add(c.channel); key.Add(c.tier); key.Add(c.cost); } }
                        if (p.results != null) for (int j = 0; j < p.results.Length; j++)
                        { var r = p.results[j]; if (r != null) { key.Add(r.units); key.Add(r.revenue); } }
                    }
                    var seasons = view == 3 ? state.seasons : null;
                    if (seasons != null)
                    {
                        key.Add(seasons.totalRevenue); key.Add(seasons.totalCost);
                        var titles = seasons.titles; key.Add(titles == null ? -1 : titles.Count);
                        if (titles != null) for (int i = 0; i < titles.Count; i++)
                        {
                            var t = titles[i]; if (t == null) { key.Add(0); continue; }
                            key.Add(t.gameId); key.Add(t.number); key.Add(t.status); key.Add(t.completedWeeks);
                            key.Add(t.duration); key.Add(t.trust); key.Add(t.fatigueLevel); key.Add(t.consecutiveHighPrice);
                            key.Add(t.revenue); key.Add(t.cost);
                        }
                    }
                    var assignments = view != 3 || state.studios == null ? null : state.studios.assignments;
                    key.Add(assignments == null ? -1 : assignments.Count);
                    if (assignments != null) for (int i = 0; i < assignments.Count; i++)
                    {
                        var a = assignments[i]; if (a == null) { key.Add(0); continue; }
                        key.Add(a.studioId); key.Add(a.developmentId); key.Add(a.enabled); key.Add(a.weeklyBudget);
                    }
                }
            }
            if (view == 1 || view == 6)
            {
                var plugin = LaptopInstance == null ? null : LaptopInstance();
                var state = plugin && Laptop != null ? Laptop(plugin) : null;
                key.Add(state != null);
                if (state != null)
                {
                    key.Add(state.brandReputation); key.Add(state.lastWeekRmaCost); key.Add(state.capacityLevel);
                    key.Add(state.unlockedTier); key.Add(state.researchTier); key.Add(state.researchWeeksLeft);
                    var products = state.products; key.Add(products == null ? -1 : products.Count);
                    if (products != null) for (int i = 0; i < products.Count; i++)
                    {
                        var p = products[i]; if (p == null) { key.Add(0); continue; }
                        key.Add(p.laptopId); key.Add(p.platformId); key.Add(p.name); key.Add(p.roomId);
                        key.Add(p.devPointsTotal); key.Add(p.devPointsDone); key.Add(p.pauseReason);
                        key.Add(p.developmentPending); key.Add(p.developmentCancelled); key.Add(p.developmentCost);
                        key.Add(p.price); key.Add(p.stock); key.Add(p.onMarket); key.Add(p.discontinued);
                        key.Add(p.unitsSold); key.Add(p.revenue); key.Add(p.lastWeekSales); key.Add(p.totalProfit);
                        key.Add(p.optimizations); key.Add(p.clearanceMode); key.Add(p.linkedGpuName);
                        key.Add(p.linkedGpuPerf); key.Add(p.linkedGpuPower); key.Add(p.weeklySalesHistory); key.Add(p.parts);
                    }
                }
            }
            if (view == 4 && SubscriptionInstance != null && SubscriptionInstance())
            {
                var p = SubscriptionInstance();
                if (Enrolled != null) AddMap(ref key, Enrolled(p));
                if (DayOne != null) AddMap(ref key, DayOne(p));
                if (Reservations != null) AddMap(ref key, Reservations(p));
            }
            if (view == 5 && EsportsInstance != null && EsportsInstance())
            {
                var p = EsportsInstance();
                if (Levels != null) AddMap(ref key, Levels(p));
                if (PaidLevels != null) AddMap(ref key, PaidLevels(p));
            }
            return key;
        }
    }
}
