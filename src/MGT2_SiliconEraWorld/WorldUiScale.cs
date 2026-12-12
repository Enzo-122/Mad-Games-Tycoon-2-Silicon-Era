using System;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    internal static class WorldUiScale
    {
        private static readonly float[] Presets = new float[] { 1.00f, 1.10f, 1.25f, 1.35f };

        internal static float Value
        {
            get
            {
                ConfigEntry<float> entry = SiliconEraWorldPlugin.CfgUiScale;
                if (entry == null || float.IsNaN(entry.Value) || float.IsInfinity(entry.Value)) return 1.10f;
                return Mathf.Clamp(entry.Value, 0.90f, 1.40f);
            }
        }

        internal static string GetPercentLabel()
        {
            return Mathf.RoundToInt(Value * 100f) + "%";
        }

        internal static void Cycle()
        {
            ConfigEntry<float> entry = SiliconEraWorldPlugin.CfgUiScale;
            if (entry == null) return;
            int next = 0;
            for (int i = 0; i < Presets.Length; i++)
            {
                if (Math.Abs(Value - Presets[i]) < 0.03f)
                {
                    next = (i + 1) % Presets.Length;
                    break;
                }
            }
            entry.Value = Presets[next];
            entry.Value = Mathf.Clamp(entry.Value, 0.90f, 1.40f);
            Apply();
        }

        private static int _width, _height;
        private static float _lastScale;
        internal static void RefreshIfChanged()
        {
            if (_width != Screen.width || _height != Screen.height || !Mathf.Approximately(_lastScale, Value))
                Apply();
        }

        internal static void Apply()
        {
            float scale = Value;
            _lastScale = scale;
            _width = Screen.width;
            _height = Screen.height;
            SiliconEraDockAndHubBridge.ApplyOverlayScale(scale);
            try
            {
                Type type = EscapeKeyGuard.FindType("Mgt2SiliconEraOps.NativeOpsHubWindow");
                if (type != null)
                {
                    MethodInfo method = type.GetMethod("ApplyUiScale", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (method != null) method.Invoke(null, new object[] { scale });
                }
                type = EscapeKeyGuard.FindType("Mgt2Localization.NativeLanguageWindow");
                if (type != null)
                {
                    MethodInfo method = type.GetMethod("ApplyUiScale", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                    if (method != null) method.Invoke(null, new object[] { scale });
                }
            }
            catch (Exception ex)
            {
                if (SiliconEraWorldPlugin.Log != null)
                    SiliconEraWorldPlugin.Log.LogWarning("Could not apply Ops UI scale: " + ex.Message);
            }
        }
    }
}
