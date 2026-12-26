using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using SiliconEra.UI;

namespace Mgt2SiliconEraWorld
{
    // The stock menu is observed only. Every interactive object belongs to our overlay.
    internal static class WorldMenuOverlay
    {
        private sealed class Entry
        {
            internal Transform Menu, Frame;
            internal Canvas Canvas;
            internal RectTransform Button;
            internal Text Caption;
            internal RankingEntryDrag Drag;
            internal string Name, Label;
            internal UnityAction Action;
        }

        private static readonly List<Entry> Entries = new List<Entry>();
        private static readonly Vector3[] Corners = new Vector3[4];
        private static float _next;

        internal static void Bind(Transform menu, string name, string label, UnityAction action)
        {
            if (menu == null) return;
            Entry entry = null;
            for (int i = 0; i < Entries.Count; i++)
                if (Entries[i].Menu == menu && Entries[i].Name == name) { entry = Entries[i]; break; }
            if (entry == null) { entry = new Entry(); Entries.Add(entry); }
            entry.Menu = menu;
            entry.Frame = NativeWorldHubWindow.FindPopupWindowFrame(menu);
            entry.Canvas = menu.GetComponentInParent<Canvas>();
            entry.Name = name;
            entry.Label = label;
            entry.Action = action;
            _next = 0f;
        }

        private static int Row(string name)
        {
            if (name == "SE_NextGenResearch" || name == "SE_Copycat") return 2;
            if (name == "SE_StoryChronicle" || name == "SE_Forbes") return 1;
            if (name == "SE_Optimization" || name == "SE_DevOptimization") return 1;
            return 0;
        }

        internal static void Tick()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + .15f;
            bool blocked = CopycatUi.IsOpen || NativeWorldHubWindow.IsOpen || NativeOptimizationWindow.IsOpen || ForbesRankingWindow.IsOpen || FinancialDeskWindow.IsOpen || NextGenResearchWindow.IsOpen || SiliconEraDockAndHubBridge.IsQuickMenuOpen;
            for (int i = Entries.Count - 1; i >= 0; i--)
            {
                Entry entry = Entries[i];
                if (entry.Menu == null)
                {
                    if (entry.Button != null) UnityEngine.Object.Destroy(entry.Button.gameObject);
                    Entries.RemoveAt(i);
                    continue;
                }
                if (blocked || !entry.Menu.gameObject.activeInHierarchy || entry.Frame == null ||
                    !entry.Frame.gameObject.activeInHierarchy)
                {
                    if (entry.Button != null) entry.Button.gameObject.SetActive(false);
                    continue;
                }
                if (!NativeWorldHubWindow.EnsureThemeReady()) continue;
                RectTransform canvas = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas() as RectTransform;
                if (canvas == null) continue;
                if (entry.Button == null)
                {
                    GameObject go = new GameObject(entry.Name, typeof(RectTransform), typeof(Image), typeof(Button));
                    entry.Button = (RectTransform)go.transform;
                    entry.Button.SetParent(canvas, false);
                    if(entry.Name=="SE_Forbes") entry.Drag=go.AddComponent<RankingEntryDrag>();
                    entry.Button.anchorMin = entry.Button.anchorMax = canvas.pivot;
                    entry.Button.pivot = new Vector2(.5f, .5f);
                    Image image = go.GetComponent<Image>();
                    image.color = new Color32(34, 118, 190, 255);
                    Button button = go.GetComponent<Button>();
                    button.targetGraphic = image;
                    VanillaSkinKit.StyleButton(button);
                    Entry captured = entry;
                    button.onClick.AddListener(delegate { if (captured.Action != null) captured.Action(); });
                    GameObject label = new GameObject("Caption", typeof(RectTransform), typeof(Text));
                    RectTransform rect = (RectTransform)label.transform;
                    rect.SetParent(entry.Button, false);
                    rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                    rect.offsetMin = new Vector2(5f, 2f); rect.offsetMax = new Vector2(-5f, -2f);
                    entry.Caption = label.GetComponent<Text>();
                    entry.Caption.font = VanillaSkinKit.FontOr(NativeWorldHubWindow.ThemeFont);
                    entry.Caption.fontSize = 15; entry.Caption.fontStyle = FontStyle.Bold;
                    entry.Caption.color = Color.white; entry.Caption.alignment = TextAnchor.MiddleCenter;
                    entry.Caption.raycastTarget = false;
                    VanillaSkinKit.Fit(entry.Caption);
                }
                entry.Caption.text = NativeOptimizationWindow.TranslateForBridge(entry.Label);
                RectTransform frame = entry.Frame as RectTransform;
                if (frame == null) { entry.Button.gameObject.SetActive(false); continue; }
                frame.GetWorldCorners(Corners);
                Camera camera = entry.Canvas != null && entry.Canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    ? entry.Canvas.worldCamera : null;
                Vector2 lo, hi;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, RectTransformUtility.WorldToScreenPoint(camera, Corners[0]), null, out lo);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, RectTransformUtility.WorldToScreenPoint(camera, Corners[2]), null, out hi);
                Rect bounds = canvas.rect;
                float width = Mathf.Min(174f, bounds.width - 16f), height = 36f;
                if (width <= 0f || bounds.height < height + 16f) { entry.Button.gameObject.SetActive(false); continue; }
                // Clamp the group origin once so tall native menus never stack all rows on one point.
                float top = Mathf.Clamp(hi.y - 86f, bounds.yMin + 112f, bounds.yMax - 105f);
                float x, y = top - Row(entry.Name) * 43f;
                if (lo.x - bounds.xMin >= width + 8f) x = lo.x - 8f - width * .5f;
                else if (bounds.xMax - hi.x >= width + 8f) x = hi.x + 8f + width * .5f;
                else x = bounds.xMax - width * .5f - 8f;
                if(entry.Drag && entry.Drag.Moved){x=entry.Button.localPosition.x;y=entry.Button.localPosition.y;}
                entry.Button.sizeDelta = new Vector2(width, height);
                entry.Button.localPosition = new Vector3(
                    Mathf.Clamp(x, bounds.xMin + width * .5f + 8f, bounds.xMax - width * .5f - 8f),
                    Mathf.Clamp(y, bounds.yMin + height * .5f + 8f, bounds.yMax - height * .5f - 8f), 0f);
                if (!entry.Button.gameObject.activeSelf)
                {
                    entry.Button.gameObject.SetActive(true);
                    entry.Button.SetAsLastSibling();
                }
            }
        }
    }

    internal sealed class RankingEntryDrag : MonoBehaviour, UnityEngine.EventSystems.IBeginDragHandler, UnityEngine.EventSystems.IDragHandler
    {
        internal bool Moved;
        public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData ev)
        {
            ev.eligibleForClick=false;Moved=true;
        }
        public void OnDrag(UnityEngine.EventSystems.PointerEventData ev)
        {
            var panel=transform.parent as RectTransform;
            if(!panel)return;
            Vector2 mouse;
            if(RectTransformUtility.ScreenPointToLocalPointInRectangle(panel,ev.position,ev.pressEventCamera,out mouse))
            {
                var bounds=panel.rect;
                transform.localPosition=new Vector3(Mathf.Clamp(mouse.x,bounds.xMin+90,bounds.xMax-90),Mathf.Clamp(mouse.y,bounds.yMin+20,bounds.yMax-20),0);
            }
        }
    }
}
