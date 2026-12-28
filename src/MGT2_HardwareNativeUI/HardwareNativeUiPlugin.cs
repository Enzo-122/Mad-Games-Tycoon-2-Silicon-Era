using System;
using System.Reflection;
using SiliconEra.UI;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using LaptopBiz;
using Mgt2Industry;
using MGT2Esports;
using MGT2Subscription;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Mgt2HardwareNativeUI
{
    [BepInPlugin("mgt2.hardware.nativeui", "MGT2 Hardware Native UI", "2.3.1")]
    [BepInDependency("mgt2.laptopbiz", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency("mgt2.industrybusiness", BepInDependency.DependencyFlags.HardDependency)]
    [BepInDependency("mgt2.subscription", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("mgt2.esports", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class HardwareNativeUiPlugin : BaseUnityPlugin
    {
        internal static HardwareNativeUiPlugin Instance;
        internal static ManualLogSource Log;
        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Log = Logger;

            LaptopPlugin.OnOpenNativeLaptopUi = HandleOpenLaptop;
            IndustryPlugin.OnOpenNativeGpuUi = HandleOpenGpu;
            IndustryPlugin.OnOpenNativeAiUi = HandleOpenAi;
            IndustryPlugin.OnOpenNativeOperationsUi = HandleOpenOperations;
            SubscriptionPlugin.OnOpenNativeDayOneUi = HandleOpenDayOne;
            EsportsPlugin.OnOpenNativeSponsorshipUi = HandleOpenEsports;

            _harmony = new Harmony("mgt2.hardware.nativeui");
            // A save may be opened without a Single scene transition.
            var reset = new HarmonyMethod(typeof(HardwareNativeUiPlugin), "ResetHardwareUi");
            _harmony.Patch(AccessTools.Method(typeof(mainScript), "InitNewGame"), postfix: reset);
            _harmony.Patch(AccessTools.Method(typeof(savegameScript), "Load", new Type[] { typeof(int) }), postfix: reset);
            _harmony.PatchAll(typeof(Patch_KonsoleMainPolish));
            _harmony.PatchAll(typeof(Patch_SuppressLegacyHud));
            _harmony.PatchAll(typeof(Patch_LaptopPlatformShellIcon));
            LaptopShellAssets.EnsureLoaded();
            GpuShellAssets.EnsureLoaded();
            Logger.LogInfo("MGT2 Hardware Native UI 已加载：全模组 100% 原生 UGUI（笔记本/显卡/AI/运营/订阅首发/电竞赞助 + 12 款硬件外壳）已接管");
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) ResetHardwareUi();
        }

        private static void ResetHardwareUi()
        {
            CloseAllModals();
            NativeLaptopWindow.ResetUi(); NativeGpuWindow.ResetUi(); NativeAiWindow.ResetUi();
            NativeOperationsWindow.ResetUi(); NativeDayOneWindow.ResetUi(); NativeEsportsWindow.ResetUi();
            NativeHardwareTabs.ResetUi(); NativeThemeKit.ResetUi();
            GpuShellAssets.ResetUi(); LaptopShellAssets.ResetUi();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            ResetHardwareUi();
            if (LaptopPlugin.OnOpenNativeLaptopUi == HandleOpenLaptop) LaptopPlugin.OnOpenNativeLaptopUi = null;
            if (IndustryPlugin.OnOpenNativeGpuUi == HandleOpenGpu) IndustryPlugin.OnOpenNativeGpuUi = null;
            if (IndustryPlugin.OnOpenNativeAiUi == HandleOpenAi) IndustryPlugin.OnOpenNativeAiUi = null;
            if (IndustryPlugin.OnOpenNativeOperationsUi == HandleOpenOperations) IndustryPlugin.OnOpenNativeOperationsUi = null;
            if (SubscriptionPlugin.OnOpenNativeDayOneUi == HandleOpenDayOne) SubscriptionPlugin.OnOpenNativeDayOneUi = null;
            if (EsportsPlugin.OnOpenNativeSponsorshipUi == HandleOpenEsports) EsportsPlugin.OnOpenNativeSponsorshipUi = null;
            if (_harmony != null) _harmony.UnpatchSelf();
        }

        internal static bool AnyModalOpen
        {
            get
            {
                return NativeLaptopWindow.IsOpen || NativeGpuWindow.IsOpen || NativeAiWindow.IsOpen
                    || NativeOperationsWindow.IsOpen || NativeDayOneWindow.IsOpen || NativeEsportsWindow.IsOpen;
            }
        }

        private static void CloseAllModals()
        {
            if (NativeLaptopWindow.IsOpen) NativeLaptopWindow.Close();
            if (NativeGpuWindow.IsOpen) NativeGpuWindow.Close();
            if (NativeAiWindow.IsOpen) NativeAiWindow.Close();
            if (NativeOperationsWindow.IsOpen) NativeOperationsWindow.Close();
            if (NativeDayOneWindow.IsOpen) NativeDayOneWindow.Close();
            if (NativeEsportsWindow.IsOpen) NativeEsportsWindow.Close();
        }

        private void Update()
        {
            NativeThemeKit.RefreshScaleIfChanged();
            if (Input.GetKeyDown(KeyCode.Escape) && AnyModalOpen)
            {
                NativeThemeKit.MarkEscape();
                NativeThemeKit.PlayClick();
                CloseAllModals();
                return;
            }
            if ((Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && Input.GetKeyDown(KeyCode.Y))
            {
                NativeThemeKit.PlayClick();
                HandleOpenDayOne();
                return;
            }
            NativeHardwareTabs.Tick();
            NativeLaptopWindow.Tick();
            NativeGpuWindow.Tick();
            NativeAiWindow.Tick();
            NativeOperationsWindow.Tick();
            NativeDayOneWindow.Tick();
            NativeEsportsWindow.Tick();
        }

        private static void HandleOpenLaptop(int roomId)
        {
            bool wasOpen = NativeLaptopWindow.IsOpen;
            CloseAllModals();
            if (!wasOpen || roomId >= 0) NativeLaptopWindow.Open(roomId, 0);
        }

        private static void HandleOpenGpu(int roomId)
        {
            bool wasOpen = NativeGpuWindow.IsOpen;
            CloseAllModals();
            if (!wasOpen || roomId >= 0) NativeGpuWindow.Open(roomId, 0);
        }

        private static void HandleOpenAi(int tab)
        {
            CloseAllModals();
            NativeAiWindow.Open(tab);
        }

        private static void HandleOpenOperations(int tab)
        {
            CloseAllModals();
            NativeOperationsWindow.Open(tab);
        }

        private static void HandleOpenDayOne()
        {
            bool wasOpen = NativeDayOneWindow.IsOpen;
            CloseAllModals();
            if (!wasOpen) NativeDayOneWindow.Open();
        }

        private static void HandleOpenEsports()
        {
            bool wasOpen = NativeEsportsWindow.IsOpen;
            CloseAllModals();
            if (!wasOpen) NativeEsportsWindow.Open();
        }

        internal static void OpenLaptopProducts() { CloseAllModals(); NativeLaptopWindow.Open(-1, 1); }
        internal static void OpenGpuProducts() { CloseAllModals(); NativeGpuWindow.Open(-1, 1); }
        internal static void OpenOperationsTab(int tab) { CloseAllModals(); NativeOperationsWindow.Open(tab); }
        internal static void OpenDayOne() { CloseAllModals(); NativeDayOneWindow.Open(); }
        internal static void OpenEsports() { CloseAllModals(); NativeEsportsWindow.Open(); }
        internal static void OpenFullIndustryTerminal() { CloseAllModals(); NativeAiWindow.Open(0); }
    }

    // Polish Menu_Dev_KonsoleMain after LaptopBiz injects the 2 buttons: expand height & diversify icons.
    [HarmonyPatch(typeof(Menu_Dev_KonsoleMain), "Init")]
    internal static class Patch_KonsoleMainPolish
    {
        private static bool _resized;

        [HarmonyPostfix]
        [HarmonyAfter("mgt2.laptopbiz")]
        private static void Postfix(Menu_Dev_KonsoleMain __instance)
        {
            if (!__instance) return;
            try
            {
                NativeThemeKit.HarvestFrom(__instance);
                var panel = __instance.transform.Find("WindowMain") as RectTransform;
                if (panel == null)
                {
                    foreach (Transform ch in __instance.transform)
                    {
                        var rt = ch as RectTransform;
                        if (rt != null && rt.sizeDelta.y > 200f && rt.sizeDelta.x > 300f) { panel = rt; break; }
                    }
                }
                if (panel != null && !_resized)
                {
                    panel.sizeDelta = new Vector2(panel.sizeDelta.x, panel.sizeDelta.y + 88f);
                    _resized = true;
                }

                // Swap cloned console icon on GPU button to the chip/hardware icon if available
                var gpuBtn = FindChildByName(__instance.transform, "LaptopBiz_GpuEntryButton");
                StyleEntry(gpuBtn);
                if (gpuBtn != null && NativeThemeKit.ChipIconSprite != null)
                {
                    ReplaceLeftIcon(gpuBtn, NativeThemeKit.ChipIconSprite);
                }
                var lapBtn = FindChildByName(__instance.transform, "LaptopBiz_EntryButton");
                StyleEntry(lapBtn);
                if (lapBtn != null && NativeThemeKit.PcIconSprite != null)
                {
                    ReplaceLeftIcon(lapBtn, NativeThemeKit.PcIconSprite);
                }
            }
            catch (Exception ex)
            {
                if (HardwareNativeUiPlugin.Log != null)
                    HardwareNativeUiPlugin.Log.LogWarning("优化硬件部菜单失败: " + ex.Message);
            }
        }

        private static void StyleEntry(Transform entry)
        {
            if (entry != null) VanillaSkinKit.StyleButton(entry.GetComponent<Button>());
        }

        private static Transform FindChildByName(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildByName(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static void ReplaceLeftIcon(Transform btn, Sprite sprite)
        {
            var imgs = btn.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                if (imgs[i].transform == btn) continue;
                var rt = imgs[i].rectTransform;
                if (rt.rect.width <= 64f && rt.rect.height <= 64f)
                {
                    imgs[i].sprite = sprite;
                    return;
                }
            }
        }
    }

    // Suppress the legacy IMGUI HardwareSalesHud now that NativeHardwareTabs renders inside Unity UGUI.
    [HarmonyPatch]
    internal static class Patch_SuppressLegacyHud
    {
        private static MethodBase TargetMethod()
        {
            var t = typeof(IndustryPlugin).Assembly.GetType("Mgt2Industry.HardwareSalesHud", false);
            return t == null ? null : t.GetMethod("Draw", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        }

        private static bool Prefix() { return false; }
    }
}
