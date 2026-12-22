using System;
using SiliconEra.UI;

namespace Mgt2HardwareSuite
{
    public static class HardwareUiScale
    {
        private static Func<float> _read;
        private static bool _resolved;
        public static float Read()
        {
            if (!_resolved)
            {
                _resolved = true;
                var type = Type.GetType("Mgt2SiliconEraWorld.WorldUiScale, MGT2_SiliconEraWorld", false);
                var property = type == null ? null : type.GetProperty("Value", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                var getter = property == null ? null : property.GetGetMethod(true);
                if (getter != null)
                {
                    var method = new System.Reflection.Emit.DynamicMethod("ReadHardwareScale", typeof(float), Type.EmptyTypes, typeof(HardwareUiScale).Module, true);
                    var il = method.GetILGenerator(); il.Emit(System.Reflection.Emit.OpCodes.Call, getter); il.Emit(System.Reflection.Emit.OpCodes.Ret);
                    _read = (Func<float>)method.CreateDelegate(typeof(Func<float>));
                }
            }
            return _read == null ? 1.10f : _read();
        }
    }
    // Value-only keys keep idle UI polling free of allocations.
    public struct HardwareUiKey
    {
        private ulong _value;
        public ulong Value { get { return _value; } }

        public void Add(int value) { unchecked { _value = (_value ^ (uint)value) * 1099511628211UL; } }
        public void Add(long value) { Add(unchecked((int)value)); Add(unchecked((int)(value >> 32))); }
        public void Add(float value) { Add(value.GetHashCode()); }
        public void Add(bool value) { Add(value ? 1 : 0); }
        public void Add(string value) { Add(value == null ? 0 : value.GetHashCode()); }
        public void Add(int[] values)
        {
            Add(values == null ? -1 : values.Length);
            if (values != null) for (int i = 0; i < values.Length; i++) Add(values[i]);
        }

        public static HardwareUiKey Start(mainScript main, int view)
        {
            var key = new HardwareUiKey { _value = 14695981039346656037UL };
            key.Add(view);
            key.Add(UiPool.LanguageKey);
            if (!main) { key.Add(-1); return key; }
            key.Add(main.officeLoaded); key.Add(main.year); key.Add(main.month); key.Add(main.week);
            var rooms = main.arrayRoomScripts;
            key.Add(rooms == null ? -1 : rooms.Length);
            if (rooms != null) for (int i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                if (!room) { key.Add(0); continue; }
                key.Add(room.myID); key.Add(room.typ); key.Add(room.taskID); key.Add(room.pause);
            }
            var people = main.arrayCharactersScripts;
            key.Add(people == null ? -1 : people.Length);
            if (people != null) for (int i = 0; i < people.Length; i++)
            {
                var person = people[i];
                if (!person) { key.Add(0); continue; }
                key.Add(person.myID); key.Add(person.roomID); key.Add(person.iDoWork); key.Add(person.picked); key.Add(person.krank); key.Add(person.s_technik);
            }
            return key;
        }

        public static HardwareUiKey StructureStart(mainScript main, int view)
        {
            var key = new HardwareUiKey { _value = 14695981039346656037UL };
            key.Add(view); key.Add(UiPool.LanguageKey);
            if (!main) { key.Add(-1); return key; }
            key.Add(main.officeLoaded); key.Add(main.year);
            var rooms = main.arrayRoomScripts;
            key.Add(rooms == null ? -1 : rooms.Length);
            if (rooms != null) for (int i = 0; i < rooms.Length; i++)
            {
                var room = rooms[i];
                if (!room) { key.Add(0); continue; }
                key.Add(room.myID); key.Add(room.typ); key.Add(room.taskID); key.Add(room.pause);
            }
            var people = main.arrayCharactersScripts;
            key.Add(people == null ? -1 : people.Length);
            if (people != null) for (int i = 0; i < people.Length; i++)
            {
                var p = people[i];
                if (!p) { key.Add(0); continue; }
                key.Add(p.roomID); key.Add(p.picked); key.Add(p.krank); key.Add(p.s_technik > 0f);
            }
            return key;
        }

        public void AddGameStructure(mainScript main)
        {
            var games = main && main.games_ != null ? main.games_.arrayGamesScripts : null;
            Add(games == null ? -1 : games.Length);
            if (games == null) return;
            for (int i = 0; i < games.Length; i++)
            {
                var game = games[i];
                if (!game) { Add(0); continue; }
                Add(game.myID); Add(game.developerID); Add(game.inDevelopment); Add(game.weeksOnMarket);
                Add(game.reviewTotal); Add(game.date_year); Add(game.date_month); Add(game.gameTyp); Add(game.gamePlatform);
            }
        }
        public void AddGames(mainScript main)
        {
            var games = main && main.games_ != null ? main.games_.arrayGamesScripts : null;
            Add(games == null ? -1 : games.Length);
            if (games == null) return;
            for (int i = 0; i < games.Length; i++)
            {
                var game = games[i];
                if (game == null) { Add(0); continue; }
                Add(game.myID); Add(game.developerID); Add(game.myName); Add(game.inDevelopment);
                Add(game.weeksOnMarket); Add(game.weeksInDevelopment); Add(game.reviewTotal);
                Add(game.date_year); Add(game.date_month); Add(game.gameTyp); Add(game.gamePlatform);
            }
        }
    }

    internal static class HardwareSuiteUiKeys
    {
        internal static ulong Structure(mainScript main, HardwareSuiteState state, int tab, string rename)
        {
            var key = HardwareUiKey.StructureStart(main, tab);
            key.Add(rename);
            if (state == null) return key.Value;
            for (int i = 0; i < HardwareSuiteState.AllCategories.Length; i++)
            {
                CategoryState cat;
                if (state.categories == null || !state.categories.TryGetValue((int)HardwareSuiteState.AllCategories[i], out cat) || cat == null)
                { key.Add(-1); continue; }
                key.Add((int)cat.category); key.Add(cat.capacityLevel);
                var products = cat.products; key.Add(products == null ? -1 : products.Count);
                if (products == null) continue;
                for (int j = 0; j < products.Count; j++)
                {
                    var p = products[j]; if (p == null) { key.Add(0); continue; }
                    key.Add(p.id); key.Add(p.researchWeeksLeft > 0); key.Add(p.devPointsTotal > p.devPointsDone);
                    key.Add(p.onMarket); key.Add(p.discontinued); key.Add(p.autoProduce);
                    key.Add(p.refreshWeeksLeft > 0); key.Add(p.refreshed); key.Add(p.firmwareOptimized);
                    key.Add(!string.IsNullOrEmpty(p.pauseReason)); key.Add(p.weeklySalesHistory == null ? -1 : p.weeklySalesHistory.Length);
                    if (p.design != null) { key.Add((int)p.design.market); key.Add((int)p.design.archStyle); key.Add(p.design.tier); }
                }
            }
            if (state.laptopLinks != null)
                foreach (var pair in state.laptopLinks)
                { key.Add(pair.Key); key.Add(pair.Value != null && pair.Value.AnyLinked()); }
            return key.Value;
        }
        internal static ulong Get(mainScript main, HardwareSuiteState state, int tab, string notice, string rename)
        {
            var key = HardwareUiKey.Start(main, tab);
            key.Add(notice); key.Add(rename);
            if (state == null) return key.Value;
            var cats = HardwareSuiteState.AllCategories;
            for (int i = 0; i < cats.Length; i++)
            {
                CategoryState cat;
                if (state.categories == null || !state.categories.TryGetValue((int)cats[i], out cat) || cat == null)
                { key.Add(-1); continue; }
                key.Add((int)cats[i]); key.Add(cat.capacityLevel); key.Add(cat.brandReputation);
                key.Add(cat.totalRevenue); key.Add(cat.totalCost); key.Add(cat.lastWeekRevenue);
                key.Add(cat.lastWeekCost); key.Add(cat.lastWeekRmaCost); key.Add(cat.lastWeekChannelCost);
                key.Add(cat.producedThisWeek); key.Add(cat.lifetimeSales);
                var products = cat.products;
                key.Add(products == null ? -1 : products.Count);
                if (products == null) continue;
                for (int j = 0; j < products.Count; j++)
                {
                    var p = products[j];
                    if (p == null) { key.Add(0); continue; }
                    key.Add(p.id); key.Add(p.researchWeeksLeft); key.Add(p.devPointsTotal); key.Add(p.devPointsDone);
                    key.Add(p.roomId); key.Add(p.pauseReason); key.Add(p.stock); key.Add(p.onMarket); key.Add(p.discontinued);
                    key.Add(p.autoProduce); key.Add(p.autoProduceTarget); key.Add(p.unitsSold); key.Add(p.revenue);
                    key.Add(p.productionCost); key.Add(p.lastWeekSales); key.Add(p.installedUnits); key.Add(p.launchWeek);
                    key.Add(p.refreshWeeksLeft); key.Add(p.refreshed); key.Add(p.firmwareOptimized);
                    key.Add(p.weeklySalesHistory); key.Add(p.nativeHardwareId);
                    var d = p.design;
                    if (d == null) { key.Add(0); continue; }
                    key.Add(d.name); key.Add(d.referenceId); key.Add(d.specLabel); key.Add(d.year); key.Add(d.tier);
                    key.Add((int)d.category); key.Add((int)d.market); key.Add((int)d.archStyle);
                    key.Add(d.performance); key.Add(d.efficiency); key.Add(d.ecosystem);
                    key.Add(d.powerWatts); key.Add(d.unitCost); key.Add(d.price);
                }
            }
            if (state.laptopLinks != null)
            {
                key.Add(state.laptopLinks.Count);
                foreach (var pair in state.laptopLinks)
                {
                    key.Add(pair.Key);
                    var l = pair.Value;
                    if (l == null) { key.Add(0); continue; }
                    key.Add(l.laptopName); key.Add(l.cpuProductId); key.Add(l.ramProductId);
                    key.Add(l.storageProductId); key.Add(l.screenProductId); key.Add(l.batteryProductId);
                }
            }
            return key.Value;
        }
    }
}
