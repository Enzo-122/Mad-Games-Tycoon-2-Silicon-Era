using System;
using UnityEngine;
using UnityEngine.UI;
using SiliconEra.UI;

namespace Mgt2SiliconEraWorld
{
    // v1.1.1: Screen-level Floating HUD Alert Banner + Persistent Pending-Event / Blitz Pill.
    // Ensures players NEVER miss Dynamic Industry Events, Rival Sales Blitzes, Quality Counter-Crushes,
    // or Award Bribery Scandals even without opening Ctrl + Shift + W!
    // Built 100% on Unity UGUI with zero per-frame FindObjectOfType or string churn.
    internal static class WorldAlertHud
    {
        private static GameObject _toastRoot;
        private static Image _toastBg;
        private static Image _toastAccent;
        private static Text _toastTitle;
        private static Text _toastBody;
        private static int _toastTargetTab;
        private static float _toastHideAt;

        private static GameObject _pillRoot;
        private static Image _pillBg;
        private static Text _pillText;
        private static int _pillTargetTab;
        private static float _nextPillCheck;
        private static int _lastPendingCount = -1;
        private static int _lastBlitzCount = -1;
        private static bool _lastBlitzCounterOnly;

        // Distinct executive notification colors
        private static readonly Color ColInfoBg = new Color32(28, 72, 128, 242);
        private static readonly Color ColInfoAccent = new Color32(84, 174, 255, 255);
        private static readonly Color ColGoodBg = new Color32(20, 96, 58, 242);
        private static readonly Color ColGoodAccent = new Color32(86, 224, 146, 255);
        private static readonly Color ColWarnBg = new Color32(158, 86, 12, 244);
        private static readonly Color ColWarnAccent = new Color32(255, 204, 72, 255);
        private static readonly Color ColDangerBg = new Color32(156, 28, 34, 244);
        private static readonly Color ColDangerAccent = new Color32(255, 110, 110, 255);

        internal static bool IsToastVisible
        {
            get { return _toastRoot != null && _toastRoot.activeSelf; }
        }

        internal static bool IsPillVisible
        {
            get { return _pillRoot != null && _pillRoot.activeSelf; }
        }

        // severity: 0=Info (blue), 1=Success/Counter-Crush (green), 2=Warning/Event (amber), 3=Danger/Blitz/Scandal (crimson)
        internal static void ShowToast(string title, string subtitle, int targetTab, int severity)
        {
            if (SiliconEraWorldPlugin.CfgEnableHudAlerts != null && !SiliconEraWorldPlugin.CfgEnableHudAlerts.Value)
                return;
            var mS = SiliconEraWorldPlugin.GetMainCached();
            if (!SiliconEraDockAndHubBridge.IsInActiveGameplay(mS)) return;
            if (!NativeWorldHubWindow.EnsureThemeReady()) return;
            EnsureBuilt();
            if (_toastRoot == null) return;

            _toastTargetTab = targetTab;
            _toastTitle.text = title ?? "";
            _toastBody.text = subtitle ?? "";

            Color bg = ColInfoBg;
            Color ac = ColInfoAccent;
            if (severity == 1) { bg = ColGoodBg; ac = ColGoodAccent; }
            else if (severity == 2) { bg = ColWarnBg; ac = ColWarnAccent; }
            else if (severity >= 3) { bg = ColDangerBg; ac = ColDangerAccent; }

            _toastBg.color = bg;
            _toastAccent.color = ac;
            _toastHideAt = Time.unscaledTime + 12.0f;

            _toastRoot.SetActive(true);
            _toastRoot.transform.SetAsLastSibling();
            if (_pillRoot != null) _pillRoot.SetActive(false);
        }

        internal static void HideToast()
        {
            if (_toastRoot != null) _toastRoot.SetActive(false);
            _toastHideAt = 0f;
            _lastPendingCount = -1; // refresh pill on next tick
        }

        internal static void HideAll()
        {
            if (_toastRoot != null) _toastRoot.SetActive(false);
            if (_pillRoot != null) _pillRoot.SetActive(false);
            _toastHideAt = 0f;
            _lastPendingCount = -1;
            _lastBlitzCount = -1;
        }

        internal static void Tick()
        {
            if (SiliconEraWorldPlugin.CfgEnableHudAlerts != null && !SiliconEraWorldPlugin.CfgEnableHudAlerts.Value)
            {
                if (IsToastVisible || IsPillVisible) HideAll();
                return;
            }

            // Auto-expire toast after 12s
            if (_toastRoot != null && _toastRoot.activeSelf && _toastHideAt > 0f && Time.unscaledTime >= _toastHideAt)
            {
                HideToast();
            }

            if (Time.unscaledTime < _nextPillCheck) return;
            _nextPillCheck = Time.unscaledTime + 0.5f;

            // Only show toast/pill during active gameplay (NEVER on Title / NewGame / Map Selection!)
            var mS = SiliconEraWorldPlugin.GetMainCached();
            if (!SiliconEraDockAndHubBridge.IsInActiveGameplay(mS))
            {
                if (IsToastVisible || IsPillVisible) HideAll();
                return;
            }
            if (mS.guiMain_ != null && mS.guiMain_.menuOpen)
            {
                if (IsToastVisible || IsPillVisible) HideAll();
                return;
            }

            if (NativeWorldHubWindow.IsOpen || IsToastVisible)
            {
                if (_pillRoot != null && _pillRoot.activeSelf) _pillRoot.SetActive(false);
                return;
            }

            int pendingEvents = WorldState.CountPendingEvents() + CopycatUi.UnansweredCount;
            int activeBlitzes = WorldState.CountActiveBlitzes();
            if (pendingEvents <= 0 && activeBlitzes <= 0)
            {
                if (_pillRoot != null && _pillRoot.activeSelf) _pillRoot.SetActive(false);
                _lastPendingCount = 0;
                _lastBlitzCount = 0;
                return;
            }

            bool allCounterCrush = activeBlitzes > 0;
            for (int i = 0; i < WorldState.ActiveBlitzes.Count; i++)
            {
                var b = WorldState.ActiveBlitzes[i];
                if (b.WeeksLeft > 0 && !b.IsCounterCrushed) { allCounterCrush = false; break; }
            }

            if (!NativeWorldHubWindow.EnsureThemeReady()) return;
            EnsureBuilt();
            if (_pillRoot == null) return;

            if (pendingEvents != _lastPendingCount || activeBlitzes != _lastBlitzCount || allCounterCrush != _lastBlitzCounterOnly || !_pillRoot.activeSelf)
            {
                _lastPendingCount = pendingEvents;
                _lastBlitzCount = activeBlitzes;
                _lastBlitzCounterOnly = allCounterCrush;

                if (pendingEvents > 0 && activeBlitzes > 0)
                {
                    _pillTargetTab = 3;
                    _pillBg.color = ColWarnBg;
                    _pillText.text = "待处理行业事件 (" + pendingEvents + ") · 宿敌狙击战 (" + activeBlitzes + ") — 点击决策";
                }
                else if (pendingEvents > 0)
                {
                    _pillTargetTab = 3;
                    _pillBg.color = ColWarnBg;
                    _pillText.text = "待处理行业事件 (" + pendingEvents + ") — 点击打开动态事件中心 [Ctrl+Shift+W]";
                }
                else if (allCounterCrush)
                {
                    _pillTargetTab = 2;
                    _pillBg.color = ColGoodBg;
                    _pillText.text = "口碑反杀热卖中 (" + activeBlitzes + ") — 点击查看战报";
                }
                else
                {
                    _pillTargetTab = 2;
                    _pillBg.color = ColDangerBg;
                    _pillText.text = "宿敌销量狙击中 (" + activeBlitzes + ") — 点击查看战况";
                }

                _pillRoot.SetActive(true);
                _pillRoot.transform.SetAsLastSibling();
            }
        }

        private static void EnsureBuilt()
        {
            var canvas = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas();
            var font = NativeWorldHubWindow.ThemeFont;
            var sprite = NativeWorldHubWindow.RoundedSprite;
            if (canvas == null || font == null) return;

            if (_toastRoot == null)
            {
                _toastRoot = new GameObject("MGT2_SiliconEraWorldToast", typeof(RectTransform), typeof(Image), typeof(Button));
                _toastRoot.transform.SetParent(canvas, false);
                var rt = _toastRoot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -66f);
                rt.sizeDelta = new Vector2(580f, 66f);

                _toastBg = _toastRoot.GetComponent<Image>();
                _toastBg.sprite = sprite;
                _toastBg.type = Image.Type.Sliced;
                _toastBg.color = ColWarnBg;
                VanillaSkinKit.Surface(_toastBg, "header");

                var ol = _toastRoot.AddComponent<Outline>();
                ol.effectColor = new Color32(18, 24, 34, 220);
                ol.effectDistance = new Vector2(2f, -2f);

                var btn = _toastRoot.GetComponent<Button>();
                btn.targetGraphic = _toastBg;
                VanillaSkinKit.StyleButton(btn, "button");
                btn.onClick.AddListener(delegate
                {
                    int tab = _toastTargetTab;
                    HideToast();
                    NativeWorldHubWindow.OpenTab(tab);
                });

                // Left accent stripe
                var accGo = new GameObject("Accent", typeof(RectTransform), typeof(Image));
                accGo.transform.SetParent(_toastRoot.transform, false);
                var art = accGo.GetComponent<RectTransform>();
                art.anchorMin = new Vector2(0f, 0f);
                art.anchorMax = new Vector2(0f, 1f);
                art.offsetMin = new Vector2(0f, 0f);
                art.offsetMax = new Vector2(7f, 0f);
                _toastAccent = accGo.GetComponent<Image>();
                _toastAccent.color = ColWarnAccent;

                _toastTitle = MakeText(_toastRoot.transform, font, 14, FontStyle.Bold, Color.white, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(18f, -30f), new Vector2(-42f, -6f));
                _toastBody = MakeText(_toastRoot.transform, font, 12, FontStyle.Normal, new Color32(240, 245, 250, 255), TextAnchor.LowerLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(18f, 6f), new Vector2(-42f, -30f));

                // Dismiss [X] button
                var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                closeGo.transform.SetParent(_toastRoot.transform, false);
                var crt = closeGo.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(1f, 1f);
                crt.anchorMax = new Vector2(1f, 1f);
                crt.pivot = new Vector2(1f, 1f);
                crt.anchoredPosition = new Vector2(-8f, -8f);
                crt.sizeDelta = new Vector2(24f, 24f);
                var cimg = closeGo.GetComponent<Image>();
                cimg.sprite = sprite;
                cimg.type = Image.Type.Sliced;
                cimg.color = new Color32(0, 0, 0, 90);
                var cbtn = closeGo.GetComponent<Button>();
                cbtn.targetGraphic = cimg;
                VanillaSkinKit.StyleButton(cbtn, "close");
                cbtn.onClick.AddListener(delegate { HideToast(); });
                MakeText(closeGo.transform, font, 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).text = "";

                _toastRoot.SetActive(false);
            }

            if (_pillRoot == null)
            {
                _pillRoot = new GameObject("MGT2_SiliconEraWorldPill", typeof(RectTransform), typeof(Image), typeof(Button));
                _pillRoot.transform.SetParent(canvas, false);
                var prt = _pillRoot.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0.5f, 1f);
                prt.anchorMax = new Vector2(0.5f, 1f);
                prt.pivot = new Vector2(0.5f, 1f);
                prt.anchoredPosition = new Vector2(0f, -66f);
                prt.sizeDelta = new Vector2(440f, 30f);

                _pillBg = _pillRoot.GetComponent<Image>();
                _pillBg.sprite = sprite;
                _pillBg.type = Image.Type.Sliced;
                _pillBg.color = ColWarnBg;

                var ol = _pillRoot.AddComponent<Outline>();
                ol.effectColor = new Color32(18, 24, 34, 210);
                ol.effectDistance = new Vector2(1.5f, -1.5f);

                var pbtn = _pillRoot.GetComponent<Button>();
                pbtn.targetGraphic = _pillBg;
                VanillaSkinKit.StyleButton(pbtn);
                pbtn.onClick.AddListener(delegate
                {
                    NativeWorldHubWindow.OpenTab(_pillTargetTab);
                });

                _pillText = MakeText(_pillRoot.transform, font, 12, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));

                _pillRoot.SetActive(false);
            }
        }

        private static Text MakeText(Transform parent, Font font, int size, FontStyle style, Color col, TextAnchor align,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject("Txt", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = Mathf.Max(size, 13);
            t.fontStyle = style;
            t.color = col;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.font = VanillaSkinKit.FontOr(font);
            t.raycastTarget = false;
            VanillaSkinKit.Fit(t);
            return t;
        }
    }
}
