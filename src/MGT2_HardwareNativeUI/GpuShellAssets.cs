using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Mgt2HardwareNativeUI
{
    internal static class GpuShellAssets
    {
        internal static readonly string[] ShellKeys = { "founders", "rog", "amd", "white", "blower", "compute" };
        internal static readonly string[] ShellLabels = { "公版双风扇", "ROG 黑红三扇", "AMD 信仰三扇", "银白旗舰双扇", "涡轮工作站", "黑金 AI 算力卡" };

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
                string dllDir = Path.GetDirectoryName(typeof(GpuShellAssets).Assembly.Location);
                string assetDir = Path.Combine(dllDir, @"MGT2_HardwareAssets\gpus");
                string bepDir = Path.GetFullPath(Path.Combine(dllDir, ".."));
                _configPath = Path.Combine(bepDir, @"config\MGT2_GpuShells.txt");

                for (int i = 0; i < ShellKeys.Length; i++)
                {
                    string file = Path.Combine(assetDir, "gpu_" + ShellKeys[i] + ".png");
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
            catch { }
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
                    int idx;
                    if (int.TryParse(lines[i].Substring(eq + 1).Trim(), out idx) && idx >= 0 && idx < _sprites.Length)
                        _assignments[lines[i].Substring(0, eq).Trim()] = idx;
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

        internal static void Assign(string gpuName, int shellIndex)
        {
            EnsureLoaded();
            if (string.IsNullOrEmpty(gpuName) || shellIndex < 0 || shellIndex >= _sprites.Length) return;
            _assignments[gpuName.Trim()] = shellIndex;
            SaveAssignments();
        }

        internal static Sprite GetSpriteByIndex(int shellIndex)
        {
            EnsureLoaded();
            if (shellIndex >= 0 && shellIndex < _sprites.Length && _sprites[shellIndex] != null) return _sprites[shellIndex];
            for (int i = 0; i < _sprites.Length; i++) if (_sprites[i] != null) return _sprites[i];
            return null;
        }

        internal static Sprite GetSpriteForGpu(string name, bool isCompute)
        {
            EnsureLoaded();
            int idx;
            if (!string.IsNullOrEmpty(name) && _assignments.TryGetValue(name.Trim(), out idx))
                return GetSpriteByIndex(idx);
            if (isCompute) return GetSpriteByIndex(5);
            int seed = !string.IsNullOrEmpty(name) ? Math.Abs(name.Trim().GetHashCode()) : 0;
            return GetSpriteByIndex(seed % 5);
        }
    }
}
