using System;
using System.Reflection;
using HarmonyLib;

namespace Mgt2SiliconEraWorld
{
    internal static partial class StudioReputationEngine
    {
        internal static bool OwnsStore { get { return _storeLevel != null && _storeLevel() > 0; } }
        private static FieldInfo _storeLastWeek;
        private static Func<int> _storeLevel, _storeCommission;
        private static Func<bool> _storeReduced;
        private static Func<string> _storeName;

        internal static void InstallStoreObserver(Harmony harmony)
        {
            try
            {
                var store = Type.GetType("Mgt2SiliconEraOps.DigitalStorefront, MGT2_SiliconEraOps", false);
                if (store == null) return;
                var tick = AccessTools.Method(store, "Tick", new[] { typeof(mainScript), typeof(int) });
                _storeLastWeek = AccessTools.Field(store, "_lastWeek");
                _storeLevel = StoreGetter<Func<int>>(store, "Level");
                _storeCommission = StoreGetter<Func<int>>(store, "Commission");
                _storeReduced = StoreGetter<Func<bool>>(store, "ReducedService");
                _storeName = StoreGetter<Func<string>>(store, "Name");
                if (tick != null && tick.IsStatic && tick.ReturnType == typeof(void) &&
                    _storeLastWeek != null && _storeLevel != null && _storeCommission != null &&
                    _storeReduced != null && _storeName != null)
                    harmony.Patch(tick, postfix: new HarmonyMethod(typeof(StudioReputationEngine), "AfterStoreTick"));
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("Studio reputation storefront observer: " + ex.Message);
            }
        }

        private static T StoreGetter<T>(Type store, string name) where T : class
        {
            var getter = AccessTools.PropertyGetter(store, name);
            return getter == null ? null : Delegate.CreateDelegate(typeof(T), getter, false) as T;
        }

        private static void AfterStoreTick(mainScript __0, int __1)
        {
            if (!Enabled || !OpinionEngine.CanWrite(__0) || __1 != Commerce.Week(__0) ||
                __1 <= _storeWeek || (int)_storeLastWeek.GetValue(null) != __1 || _storeLevel() == 0 || _storeReduced()) return;
            ObserveStoreCommission(__0, _storeName(), _storeCommission());
        }
    }
}
