using System;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2SiliconEraWorld
{
    // Ops is optional. Never attach objects to the vanilla menu, never reserve a team from a preview.
    internal static class TechDragReadout
    {
        private static Func<gameScript, int[]> _read;
        private static bool _resolved;
        private static Menu_Stats_MyGames_Main _owner;
        private static RectTransform _ownerRect, _strip;
        private static Canvas _ownerCanvas;
        private static Text _text;
        private static readonly Vector3[] Corners = new Vector3[4];
        private static float _refreshAfter;

        private static int[] Read(gameScript game)
        {
            if (!_resolved)
            {
                _resolved = true;
                var type = Type.GetType("Mgt2SiliconEraOps.CoDevSupportEngine, MGT2_SiliconEraOps", false);
                var method = type == null ? null : type.GetMethod("GetTechDragStatus", BindingFlags.Public | BindingFlags.Static,
                    null, new[] { typeof(gameScript) }, null);
                if (method != null && method.ReturnType == typeof(int[]))
                    _read = Delegate.CreateDelegate(typeof(Func<gameScript, int[]>), method, false) as Func<gameScript, int[]>;
            }
            if (_read == null || game == null) return null;
            var data = _read(game);
            return data != null && data.Length >= 6 && data[1] > 0 ? data : null;
        }

        private static string Format(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, NativeOptimizationWindow.TranslateForBridge(key), args);
        }

        // Evaluated only on the open project tab's low-frequency refresh timer.
        internal static long ProjectsKey(mainScript main)
        {
            long key = 0;
            unchecked
            {
                foreach (var game in OptimizationEngine.GetInDevelopment(main))
                {
                    int[] data = Read(game);
                    key = key * 31 + game.myID;
                    if (data != null) key = (key * 31 + data[0]) * 31 + data[3];
                }
            }
            return key;
        }

        internal static string ProjectLine(gameScript game)
        {
            int[] data = Read(game);
            return data == null ? "" : Format("前沿黑科技磨合阻力 −{0}% · 超前 {1} 项 · 额外 Bug +{2}% → +{3}%",
                data[1], data[0], data[2], data[3]);
        }

        internal static void Bind(Menu_Stats_MyGames_Main menu)
        {
            _owner = menu;
            _ownerRect = NativeWorldHubWindow.FindPopupWindowFrame(menu.transform) as RectTransform;
            _ownerCanvas = menu.GetComponentInParent<Canvas>();
            _refreshAfter = 0f;
        }

        internal static void Reset()
        {
            if (_strip != null)
            {
                _strip.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_strip.gameObject);
            }
            _strip = null;
            _text = null;
            _refreshAfter = 0f;
            // Start runs once per native panel, also when an existing scene is re-used.
            if (_owner == null)
            {
                _owner = null;
                _ownerCanvas = null;
                _ownerRect = null;
            }
        }

        private static void Hide()
        {
            if (_strip != null && _strip.gameObject.activeSelf) _strip.gameObject.SetActive(false);
        }

        internal static void Tick()
        {
            if (_owner == null || !_owner.isActiveAndEnabled)
            {
                if (_refreshAfter > 0f) { Hide(); _refreshAfter = 0f; }
                return;
            }
            if (NativeOptimizationWindow.IsOpen || NativeWorldHubWindow.IsOpen || FinancialDeskWindow.IsOpen ||
                NextGenResearchWindow.IsOpen || SiliconEraDockAndHubBridge.IsQuickMenuOpen)
            {
                Hide();
                _refreshAfter = 0f;
                return;
            }
            if (Time.unscaledTime < _refreshAfter) return;
            _refreshAfter = Time.unscaledTime + .75f;
            var main = SiliconEraWorldPlugin.GetMainCached();
            if (!SiliconEraDockAndHubBridge.IsInActiveGameplay(main) || main.multiplayer)
            {
                Hide();
                return;
            }

            string summary = "";
            int affected = 0;
            foreach (var game in OptimizationEngine.GetInDevelopment(main))
            {
                int[] data = Read(game);
                if (data == null) continue;
                affected++;
                if (affected > 1) continue;
                string name = string.IsNullOrEmpty(game.myName) ? "#" + game.myID : game.myName.Replace('\n', ' ').Replace('\r', ' ');
                summary += Format("《{0}》 · 前沿黑科技磨合阻力 −{1}% · 额外 Bug +{2}%", name, data[1], data[3]);
            }
            if (affected == 0 || !NativeWorldHubWindow.EnsureThemeReady()) { Hide(); return; }
            if (affected > 1) summary += "\n" + Format("另有 {0} 个受影响项目 · Ctrl+Shift+O 查看详情", affected - 1);

            if (_strip == null)
            {
                var host = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas();
                if (host == null) return;
                var go = new GameObject("MGT2_SiliconEra_TechDrag", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(host, false);
                _strip = (RectTransform)go.transform;
                _strip.anchorMin = _strip.anchorMax = new Vector2(.5f, 0f);
                _strip.pivot = new Vector2(.5f, 0f);
                var bg = go.GetComponent<Image>();
                bg.sprite = NativeWorldHubWindow.RoundedSprite;
                bg.type = Image.Type.Sliced;
                bg.color = new Color32(38, 76, 102, 247);
                bg.raycastTarget = false;
                var label = new GameObject("Project summary", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(go.transform, false);
                var area = (RectTransform)label.transform;
                area.anchorMin = Vector2.zero;
                area.anchorMax = Vector2.one;
                area.offsetMin = new Vector2(14f, 5f);
                area.offsetMax = new Vector2(-14f, -5f);
                _text = label.GetComponent<Text>();
                _text.alignment = TextAnchor.MiddleCenter;
                _text.font = NativeWorldHubWindow.ThemeFont;
                _text.fontStyle = FontStyle.Bold;
                _text.color = Color.white;
                _text.fontSize = 21;
                _text.resizeTextForBestFit = true;
                _text.resizeTextMinSize = 14;
                _text.resizeTextMaxSize = 21;
                _text.supportRichText = false;
                _text.raycastTarget = false;
            }

            Rect rect = ((RectTransform)_strip.parent).rect;
            // Use the frame, not its full-screen parent. Leave the native speed bar uncovered.
            float h = affected > 1 ? 63f : 47f;
            float bar = rect.height * .078f;
            float y = bar + 4f;
            if (_ownerRect != null && _ownerCanvas != null && Screen.height > 0)
            {
                _ownerRect.GetWorldCorners(Corners);
                Camera cam = _ownerCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _ownerCanvas.worldCamera;
                float bottom = RectTransformUtility.WorldToScreenPoint(cam, Corners[0]).y * rect.height / Screen.height;
                float top = RectTransformUtility.WorldToScreenPoint(cam, Corners[1]).y * rect.height / Screen.height;
                if (bottom >= bar + h + 8f) y = bottom - h - 8f;
                else if (top + h + 8f <= rect.height - bar) y = top + 8f;
            }
            _strip.anchoredPosition = new Vector2(0f, y);
            float width = Mathf.Min(1000f, Mathf.Max(1f, rect.width - 32f));
            _strip.sizeDelta = new Vector2(width, h);
            _text.text = summary;
            if (!_strip.gameObject.activeSelf) _strip.gameObject.SetActive(true);
        }
    }
}
