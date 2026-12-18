using System;
using System.Collections;
using System.Reflection;

namespace Mgt2SiliconEraOps
{
    internal static class StoreHardware
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static;

        private static readonly Type Laptops = Type.GetType("LaptopBiz.LaptopPlugin, MGT2_LaptopBiz",false);
        private static readonly Type Industry = Type.GetType("Mgt2Industry.IndustryPlugin, MGT2_IndustryBusiness",false);
        private static readonly Type Hardware = Type.GetType("Mgt2HardwareSuite.HardwareSuitePlugin, MGT2_HardwareSuite",false);
        internal static long ReadUnits(mainScript main)
        {
            long laptops = ReadSource(main, Laptops, "Ms", null);
            long graphicsCards = ReadSource(main, Industry, "Main", "gpu");
            long components = ReadSource(main, Hardware, "Main", "categories");
            return Sum(Sum(laptops, graphicsCards), components);
        }

        private static long ReadSource(mainScript main, Type pluginType, string mainMember, string productGroup)
        {
            try
            {
                if (pluginType == null) return 0;
                object plugin = GetMember(pluginType, null, "Instance");
                if (plugin == null || !ReferenceEquals(main, GetMember(pluginType, plugin, mainMember))) return 0;
                object state = GetMember(pluginType, plugin, "State");
                if (productGroup != null && state != null) state = GetMember(state.GetType(), state, productGroup);
                if (state == null) return 0;
                var categories = state as IDictionary;
                if (categories != null)
                {
                    long installed = 0;
                    foreach (object category in categories.Values)
                    {
                        if (category == null) continue;
                        object lifetime = GetMember(category.GetType(), category, "lifetimeSales");
                        if (lifetime is long) installed = Sum(installed, Math.Max(0, (long)lifetime));
                    }
                    return installed;
                }

                var products = GetMember(state.GetType(), state, "products") as IEnumerable;
                if (products == null) return 0;
                long units = 0;
                foreach (object product in products)
                {
                    if (product == null) continue;
                    object count = GetMember(product.GetType(), product, "unitsSold");
                    if (count is long) units = Sum(units, Math.Max(0, (long)count));
                }
                return units;
            }
            catch (Exception)
            {
                // Optional integrations never affect the base store simulation.
                return 0;
            }
        }

        private static object GetMember(Type type, object target, string name)
        {
            FieldInfo field = type.GetField(name, Members);
            if (field != null) return field.GetValue(target);
            PropertyInfo property = type.GetProperty(name, Members);
            return property == null ? null : property.GetValue(target, null);
        }

        private static long Sum(long first, long second)
        {
            return second > long.MaxValue - first ? long.MaxValue : first + second;
        }
    }
}
