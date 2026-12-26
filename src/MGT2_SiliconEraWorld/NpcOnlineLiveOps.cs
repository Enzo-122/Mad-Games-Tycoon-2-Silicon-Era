using System;
using System.Collections;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace Mgt2SiliconEraWorld
{
    internal static class NpcOnlineLiveOps
    {
        private const string PatchId = "mgt2.siliconeraworld.npconline";
        private const string ExternalPatchId = "mgt2.liveops.npcactive";
        private const BindingFlags StaticMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        private const BindingFlags InstanceMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private static bool _discovered;
        private static PropertyInfo _instance, _state, _main;
        private static FieldInfo _profiles, _active;

        internal static void Install()
        {
            if (_discovered) return;
            _discovered = true;
            Type liveOps = EscapeKeyGuard.FindType("Mgt2LiveOps.LiveOpsPlugin");
            if (liveOps == null) return;

            try
            {
                _instance = liveOps.GetProperty("Instance", StaticMembers);
                _state = liveOps.GetProperty("State", InstanceMembers);
                _main = liveOps.GetProperty("Main", InstanceMembers);
                Type profile = liveOps.Assembly.GetType("Mgt2LiveOps.GameLiveOpsProfile");
                if (_state != null) _profiles = _state.PropertyType.GetField("gameProfiles", InstanceMembers);
                if (profile != null)
                {
                    FieldInfo active = profile.GetField("lastWeekActivePlayers", InstanceMembers);
                    if (active != null && active.FieldType == typeof(long)) _active = active;
                }

                Type cashShop = liveOps.Assembly.GetType("Mgt2LiveOps.CashShopEngine");
                if (cashShop == null) return;
                MethodInfo method = cashShop.GetMethod("GetActivePlayerBase", StaticMembers, null,
                    new[] { typeof(gameScript) }, null);
                if (method == null || method.ReturnType != typeof(long)) return;
                Patches patches = Harmony.GetPatchInfo(method);
                if (Chainloader.PluginInfos.ContainsKey(ExternalPatchId) ||
                    (patches != null && patches.Owners.Contains(ExternalPatchId))) return;

                var hook = new HarmonyMethod(typeof(NpcOnlineLiveOps).GetMethod("PostfixActive", StaticMembers));
                hook.priority = Priority.Last;
                new Harmony(PatchId).Patch(method, postfix: hook);
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("NPC online market LiveOps compatibility: " + ex.Message);
            }
        }

        internal static IDictionary ReadPlayerProfiles(mainScript main)
        {
            if (_instance == null || _state == null || _profiles == null || _active == null) return null;
            try
            {
                var plugin = _instance.GetValue(null, null) as BaseUnityPlugin;
                if (plugin == null || (_main != null && !ReferenceEquals(_main.GetValue(plugin, null), main))) return null;
                object state = _state.GetValue(plugin, null);
                return state != null ? _profiles.GetValue(state) as IDictionary : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        internal static long ReadPlayerActivity(IDictionary profiles, int gameId)
        {
            if (profiles == null) return 0;
            object profile = profiles[gameId];
            return profile != null ? (long)_active.GetValue(profile) : 0;
        }

        private static void PostfixActive(gameScript __0, ref long __result)
        {
            NpcOnlineTitle title;
            if (NpcOnlineMarket.TryGetLiveNpc(__0, out title))
                __result = Math.Max(__result, title.ActivePlayers);
        }
    }
}
