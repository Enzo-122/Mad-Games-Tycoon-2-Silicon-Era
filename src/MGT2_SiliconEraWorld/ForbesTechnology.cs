using System;
using System.Collections;
using System.Reflection;
using HarmonyLib;

namespace Mgt2SiliconEraWorld
{
    internal static class ForbesTechnology
    {
        // Annualize 48 in-game weeks and discount the next four years at 15%.
        private const decimal DiscountedWeeks = 137m;
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

        internal static decimal PrivateFounderFraction()
        {

            var equity = Find("Mgt2SiliconEraOps.StrategicEquityEngine");
            var method = equity == null ? null : equity.GetMethod("GetTotalPercent", Members);
            int external = method == null ? 0 : (int)method.Invoke(null, null);
            return 1 - Math.Max(0m, Math.Min(100m, external)) / 100m;
        }

        internal static decimal Value(mainScript main)
        {
            decimal value = 0;
            object industry = State(main, "Mgt2Industry.IndustryPlugin", "Main");
            object gpu = Member(industry, "gpu");
            value += Parts(gpu);
            object ai = Member(industry, "ai");
            value += Earnings(ai, "lastWeekRevenue", "lastWeekCost");
            object fleet = Member(ai, "fleetProfile");
            value += Math.Max(0, Number(fleet, "estimatedSalesValue"));
            if (Number(fleet, "estimatedSalesValue") <= 0 && Number(ai, "ownedCompute") > 0)
                value += Number(ai, "ownedCompute") * 800m;
            var models = Member(ai, "models") as IEnumerable;
            if (models != null)
                foreach (object model in models)
                    if (!Flag(model, "retired") && Number(model, "researchWeeksLeft") <= 0)
                        value += Math.Max(0m, Number(model, "trainingCost")) / 4m;
            object suite = State(main, "Mgt2HardwareSuite.HardwareSuitePlugin", "Main");
            var categories = Member(suite, "categories") as IDictionary;
            if (categories != null)
                foreach (object category in categories.Values) value += Parts(category);
            object laptop = State(main, "LaptopBiz.LaptopPlugin", "Ms");
            var laptops = Member(laptop, "products") as IEnumerable;
            if (laptops != null)
                foreach (object product in laptops)
                {
                    if (!Flag(product, "onMarket") || Flag(product, "discontinued")) continue;
                    decimal unit = Number(product, "unitsSold");
                    decimal cost = unit > 0 ? Number(product, "costParts") / unit : Number(product, "price") * .65m;
                    value += Math.Max(0, cost) * Number(product, "stock");
                    value += Math.Max(0, Number(product, "price") - cost) * Number(product, "lastWeekSales") * DiscountedWeeks;
                }
            var store = Find("Mgt2SiliconEraOps.DigitalStorefront");
            if (Number(store, null, "Level") > 0 && Number(store, null, "Mau") > 0)
                value += Math.Max(0m, Number(store, null, "LastCommission") - Number(store, null, "LastMaintenance") -
                    Number(store, null, "LastRebate")) * DiscountedWeeks;
            return Math.Max(0m, value) * (1m + (Flag(ai, "operationsPaused") ? 0m : Math.Max(0m, Math.Min(.1m, (decimal)AiEcosystemEngine.BenchmarkPremium)) + Math.Max(0m, Math.Min(.1m, (decimal)AiExpansion.ForbesPremium))));
        }

        private static decimal Parts(object state)
        {
            decimal value = Earnings(state, "lastWeekRevenue", "lastWeekCost", "lastWeekRmaCost", "lastWeekChannelCost");
            var products = Member(state, "products") as IEnumerable;
            if (products != null)
                foreach (object product in products)
                    if (Flag(product, "onMarket") && !Flag(product, "discontinued"))
                        value += Math.Max(0, Number(Member(product, "design"), "unitCost")) * Number(product, "stock");
            return value;
        }

        private static decimal Earnings(object state, string revenue, params string[] charges)
        {
            decimal income = Number(state, revenue);
            foreach (string charge in charges) income -= Number(state, charge);
            return Math.Max(0, income) * DiscountedWeeks;
        }

        private static object State(mainScript main, string typeName, string owner)
        {
            var type = Find(typeName);
            object instance = Member(type, null, "Instance");
            return ReferenceEquals(Member(instance, owner), main) ? Member(instance, "State") : null;
        }

        private static Type Find(string name) { return AccessTools.TypeByName(name); }
        private static object Member(object instance, string key)
        { return instance == null ? null : Member(instance.GetType(), instance, key); }

        private static object Member(Type type, object instance, string key)
        {
            if (type == null) return null;
            FieldInfo field = type.GetField(key, Members);
            if (field != null && (instance != null || field.IsStatic)) return field.GetValue(instance);
            PropertyInfo property = type.GetProperty(key, Members);
            return property == null ? null : property.GetValue(instance, null);
        }

        private static bool Flag(object instance, string key) { return true.Equals(Member(instance, key)); }
        private static bool Flag(Type type, object instance, string key) { return true.Equals(Member(type, instance, key)); }

        private static decimal Number(object instance, string key) { return Numeric(Member(instance, key)); }
        private static decimal Number(Type type, object instance, string key) { return Numeric(Member(type, instance, key)); }

        private static decimal Numeric(object value)
        {
            if (!(value is IConvertible)) return 0;
            double number = Convert.ToDouble(value);
            if (double.IsNaN(number) || double.IsInfinity(number) || Math.Abs(number) > long.MaxValue) return 0;
            return Convert.ToDecimal(value);
        }
    }
}



