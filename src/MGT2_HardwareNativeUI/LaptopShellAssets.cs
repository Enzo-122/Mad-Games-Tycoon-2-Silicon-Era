using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2HardwareNativeUI
{
    // Manages the 6 branded laptop shell sprites, persistence, and vanilla platformScript.SetPic icon injection.
    internal static class LaptopShellAssets
    {
        internal static readonly string[] ShellKeys = { "rog", "apple", "lenovo", "asus", "huawei", "mechrevo" };
        internal static readonly string[] ShellLabels = { "ROG 黑红电竞", "苹果银白铝", "联想碳黑商务", "华硕星河蓝", "华为深空灰", "机械革命冰蓝" };

        private static readonly Sprite[] _sprites = new Sprite[6];
        private static readonly Dictionary<string, int> _assignments = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static bool _loaded;
        private static string _configPath;

        internal static void ResetUi()
        {
            for (int i = 0; i < _sprites.Length; i++)
            {
                var sprite = _sprites[i];
                if (sprite)
                {
                    var texture = sprite.texture;
                    UnityEngine.Object.Destroy(sprite);
                    if (texture) UnityEngine.Object.Destroy(texture);
                }
                _sprites[i] = null;
            }
            _assignments.Clear();
            _loaded = false;
        }

        internal static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                string dllDir = Path.GetDirectoryName(typeof(LaptopShellAssets).Assembly.Location);
                string assetDir = Path.Combine(dllDir, @"MGT2_HardwareAssets\laptops");
                string bepDir = Path.GetFullPath(Path.Combine(dllDir, ".."));
                _configPath = Path.Combine(bepDir, @"config\MGT2_LaptopShells.txt");

                for (int i = 0; i < ShellKeys.Length; i++)
                {
                    string file = Path.Combine(assetDir, "shell_" + ShellKeys[i] + ".png");
                    if (!File.Exists(file)) continue;
                    byte[] data = File.ReadAllBytes(file);
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (ImageConversion.LoadImage(tex, data))
                    {
                        tex.wrapMode = TextureWrapMode.Clamp;
                        tex.filterMode = FilterMode.Bilinear;
                        tex.hideFlags = HideFlags.HideAndDontSave;
                        _sprites[i] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                        _sprites[i].hideFlags = HideFlags.HideAndDontSave;
                    }
                    else UnityEngine.Object.Destroy(tex);
                }
                LoadAssignments();
            }
            catch (Exception ex)
            {
                if (HardwareNativeUiPlugin.Log != null)
                    HardwareNativeUiPlugin.Log.LogWarning("加载笔记本外壳图标失败: " + ex.Message);
            }
        }

        private static void LoadAssignments()
        {
            if (string.IsNullOrEmpty(_configPath) || !File.Exists(_configPath)) return;
            try
            {
                string[] lines = File.ReadAllLines(_configPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    int eq = lines[i].LastIndexOf('=');
                    if (eq <= 0) continue;
                    string k = lines[i].Substring(0, eq).Trim();
                    int idx;
                    if (int.TryParse(lines[i].Substring(eq + 1).Trim(), out idx) && idx >= 0 && idx < _sprites.Length)
                        _assignments[k] = idx;
                }
            }
            catch { }
        }

        private static void SaveAssignments()
        {
            if (string.IsNullOrEmpty(_configPath)) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_configPath));
                var lines = new List<string>();
                foreach (var kv in _assignments) lines.Add(kv.Key + "=" + kv.Value);
                File.WriteAllLines(_configPath, lines.ToArray());
            }
            catch { }
        }

        internal static void Assign(string laptopName, int platformId, int shellIndex)
        {
            EnsureLoaded();
            if (shellIndex < 0 || shellIndex >= _sprites.Length) return;
            if (!string.IsNullOrEmpty(laptopName)) _assignments["n:" + NormalizeName(laptopName)] = shellIndex;
            if (platformId >= 910000 && platformId < 950000) _assignments["p:" + platformId] = shellIndex;
            SaveAssignments();
        }

        internal static Sprite GetSpriteByIndex(int shellIndex)
        {
            EnsureLoaded();
            if (shellIndex >= 0 && shellIndex < _sprites.Length && _sprites[shellIndex] != null)
                return _sprites[shellIndex];
            for (int i = 0; i < _sprites.Length; i++) if (_sprites[i] != null) return _sprites[i];
            return null;
        }

        internal static Sprite GetSpriteForLaptop(int platformId, string name)
        {
            EnsureLoaded();
            int idx;
            if (platformId >= 910000 && platformId < 950000 && _assignments.TryGetValue("p:" + platformId, out idx))
                return GetSpriteByIndex(idx);
            string norm = NormalizeName(name);
            if (!string.IsNullOrEmpty(norm) && _assignments.TryGetValue("n:" + norm, out idx))
                return GetSpriteByIndex(idx);
            // Deterministic fallback based on name/id so every laptop gets a crisp shell
            int seed = !string.IsNullOrEmpty(norm) ? Math.Abs(norm.GetHashCode()) : Math.Abs(platformId);
            return GetSpriteByIndex(seed % ShellKeys.Length);
        }

        private static string NormalizeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            string s = name.Trim();
            int tag = s.IndexOf(" [笔记本]", StringComparison.Ordinal);
            if (tag > 0) s = s.Substring(0, tag).Trim();
            return s;
        }
    }

    // Intercept vanilla platformScript.SetPic BEFORE r84 fallback so all self-developed laptops display their real branded shell!
    [HarmonyPatch(typeof(platformScript), "SetPic")]
    internal static class Patch_LaptopPlatformShellIcon
    {
        [HarmonyPrefix]
        [HarmonyBefore("mgt2.industrybusiness")]
        private static bool Prefix(platformScript __instance, GameObject __0)
        {
            if (!__instance || !__0) return true;
            if (__instance.myID < 910000 || __instance.myID >= 950000) return true;
            var sprite = LaptopShellAssets.GetSpriteForLaptop(__instance.myID, __instance.myName);
            if (!sprite) return true;
            var img = __0.GetComponent<Image>();
            if (!img) return true;
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = Color.white;
            return false;
        }
    }
}
