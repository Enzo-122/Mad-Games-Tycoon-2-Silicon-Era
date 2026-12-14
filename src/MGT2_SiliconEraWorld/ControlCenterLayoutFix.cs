using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    // This bridge only touches NativeHub's private IMGUI state. The original
    // window still owns dragging, tab activation, shortcuts and Escape.
    internal static class ControlCenterLayoutFix
    {
        private static int _width, _height;
        private static bool _visible;
        private static GUIStyle _section;
        private static GUIStyle _shortcut;
        private static Vector2 _scroll;
        private static bool _compact;

        internal static GUIStyle Section { get { return _section ?? GUI.skin.label; } }
        internal static GUIStyle Shortcut { get { return _shortcut ?? GUI.skin.button; } }

        internal static void Install(Harmony harmony, Type panel, Type ui)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var gui = panel.GetMethod("OnGUI", flags);
            var styles = ui.GetMethod("EnsureStyles", flags);
            if (gui == null || styles == null) throw new MissingMethodException("NativeHub panel or styles unavailable");
            var resize = new HarmonyMethod(typeof(ControlCenterLayoutFix), "BeforePanel");
            resize.priority = Priority.High;
            resize.after = new string[] { "mgt2.nativehub.r54ui" };
            harmony.Patch(gui, prefix: resize);
            harmony.Patch(styles, postfix: new HarmonyMethod(typeof(ControlCenterLayoutFix), "AfterStyles"));
        }

        internal static void Reset()
        {
            _visible = false;
            _scroll = Vector2.zero;
        }

        // Harmony injects HubPanel._open and HubPanel._rect directly. No
        // reflection or GUI allocations on closed panels or unchanged frames.
        private static void BeforePanel(bool ____open, ref Rect ____rect)
        {
            if (!____open) { _visible = false; return; }
            int width = Screen.width, height = Screen.height;
            float scale = Mathf.Max(1f, height / 1080f); // NativeHub's GUI.matrix
            float w = width / scale, h = height / scale;
            float desiredW = Mathf.Max(1f, Mathf.Min(1140f, w - 60f));
            float desiredH = Mathf.Max(1f, Mathf.Min(780f, h - 80f));
            if (!_visible || width != _width || height != _height ||
                ____rect.width != desiredW || ____rect.height != desiredH)
            {
                ____rect = new Rect(Mathf.Round((w - desiredW) * 0.5f), Mathf.Round((h - desiredH) * 0.5f),
                    desiredW, desiredH);
                _visible = true;
                _width = width;
                _height = height;
                _compact = desiredH < 640f || desiredW < 1024f;
                _scroll = Vector2.zero;
            }
            else
            {
                ____rect.x = Mathf.Clamp(____rect.x, 0f, w - desiredW);
                ____rect.y = Mathf.Clamp(____rect.y, 0f, h - desiredH);
            }
        }

        private static void WrapButton(GUIStyle style)
        {
            style.fixedWidth = style.fixedHeight = 0f;
            style.wordWrap = true;
            style.padding = new RectOffset(6, 6, 2, 2);
        }

        // All these styles and option arrays are private copies made by
        // HubUiR54Plugin. Never change the game's or other plugins' GUI.skin.
        private static void AfterStyles(GUIStyle ___sectionStyle, GUIStyle ___cardTitleStyle,
            GUIStyle ___cardDescStyle, GUIStyle ___statusStyle, GUIStyle ___actionButtonStyle,
            GUIStyle ___ctaButtonStyle, GUIStyle ___cardStyle, GUIStyle ___closeBtnStyle,
            GUILayoutOption[] ___CardButtonSize, GUILayoutOption[] ___ButtonHeight,
            GUILayoutOption[] ___ShortcutHeight, GUILayoutOption[] ___CardTitleHeight)
        {
            if (___sectionStyle == null || ReferenceEquals(_section, ___sectionStyle)) return;
            ___sectionStyle.wordWrap = ___cardTitleStyle.wordWrap = true;
            ___cardDescStyle.wordWrap = ___statusStyle.wordWrap = true;
            // Include descenders and CJK glyphs in the card's measured height.
            ___cardDescStyle.padding = new RectOffset(0, 0, 0, 3);
            WrapButton(___actionButtonStyle);
            WrapButton(___ctaButtonStyle);
            WrapButton(___closeBtnStyle);
            ___cardStyle.padding = new RectOffset(10, 10, 6, 6);
            ___CardButtonSize[0] = GUILayout.Width(164f);
            ___CardButtonSize[1] = GUILayout.MinHeight(34f);
            ___CardTitleHeight[0] = GUILayout.MinHeight(20f);
            ___ButtonHeight[0] = GUILayout.MinHeight(34f);
            ___ShortcutHeight[0] = GUILayout.MinHeight(34f);
            _shortcut = new GUIStyle(___actionButtonStyle);
            _shortcut.wordWrap = true;
            _shortcut.stretchWidth = true;
            _shortcut.alignment = TextAnchor.MiddleCenter;
            _section = ___sectionStyle;
        }

        internal static void BeginBusiness()
        {
            if (_compact) _scroll = GUILayout.BeginScrollView(_scroll, false, true);
        }

        internal static void EndBusiness()
        {
            if (_compact) GUILayout.EndScrollView();
        }
    }
}
