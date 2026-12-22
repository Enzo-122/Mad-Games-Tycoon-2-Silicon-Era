using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SiliconEra.UI;

namespace Mgt2SiliconEraWorld
{
    // Observe stock menus without changing their hierarchy or sibling order.
    internal static class IpMenuEntries
    {
        private sealed class Entry
        {
            internal MonoBehaviour Menu;
            internal RectTransform Frame, Button;
            internal Canvas Canvas;
            internal Text Caption;
            internal float Next;
            internal bool Manual, Dragging;
            internal Vector2 Position;
        }

        private static readonly Entry[] Items = { new Entry(), new Entry() };
        private static readonly Vector3[] Corners = new Vector3[4];

        internal static void Bind(MonoBehaviour menu, int index)
        {
            if (menu == null) return;
            Entry entry = Items[index];
            entry.Menu = menu;
            entry.Frame = NativeWorldHubWindow.FindPopupWindowFrame(menu.transform) as RectTransform;
            entry.Canvas = menu.GetComponentInParent<Canvas>();
            entry.Next = 0f;
        }

        internal static void Reset()
        {
            for (int i = 0; i < Items.Length; i++)
            {
                Entry entry = Items[i];
                if (entry.Button != null)
                {
                    entry.Button.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(entry.Button.gameObject);
                }
                entry.Button = null;
                entry.Caption = null;
                entry.Manual = entry.Dragging = false;
                entry.Next = 0f;
                if (entry.Menu == null) { entry.Menu = null; entry.Frame = null; entry.Canvas = null; }
            }
        }

        private static void Hide(Entry entry)
        {
            if (entry.Button != null && entry.Button.gameObject.activeSelf) entry.Button.gameObject.SetActive(false);
            entry.Next = 0f;
            entry.Dragging = false;
        }

        internal static void Tick()
        {
            bool blocked = NativeWorldHubWindow.IsOpen || NativeOptimizationWindow.IsOpen ||
                FinancialDeskWindow.IsOpen || NextGenResearchWindow.IsOpen || SiliconEraDockAndHubBridge.IsQuickMenuOpen;
            for (int i = 0; i < Items.Length; i++)
            {
                Entry entry = Items[i];
                bool tradeVisible = Items[1].Menu != null && Items[1].Menu.isActiveAndEnabled &&
                    Items[1].Frame != null && Items[1].Frame.gameObject.activeInHierarchy;
                if ((i == 0 && tradeVisible) || blocked || !SiliconEraWorldPlugin.CfgEnablePatentsAndIp.Value || entry.Menu == null ||
                    !entry.Menu.isActiveAndEnabled || entry.Frame == null || !entry.Frame.gameObject.activeInHierarchy)
                {
                    Hide(entry);
                    continue;
                }
                if (entry.Dragging || Time.unscaledTime < entry.Next) continue;
                entry.Next = Time.unscaledTime + .15f;
                if (!NativeWorldHubWindow.EnsureThemeReady()) continue;
                RectTransform canvas = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas() as RectTransform;
                if (canvas == null) continue;
                if (entry.Button == null) CreateButton(entry, i, canvas);
                Rect safe = WorldWindowDragHandle.SafeBounds(canvas);
                Vector2 size = new Vector2(Mathf.Min(170f, safe.width), Mathf.Min(36f, safe.height));
                if (size.x <= 0f || size.y <= 0f) continue;
                entry.Button.sizeDelta = size;
                Vector2 position = entry.Position;
                if (!entry.Manual)
                {
                    entry.Frame.GetWorldCorners(Corners);
                    Camera camera = entry.Canvas != null && entry.Canvas.renderMode != RenderMode.ScreenSpaceOverlay
                        ? entry.Canvas.worldCamera : null;
                    Vector2 lower, upper;
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,
                        RectTransformUtility.WorldToScreenPoint(camera, Corners[0]), null, out lower);
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas,
                        RectTransformUtility.WorldToScreenPoint(camera, Corners[2]), null, out upper);
                    float x, y;
                    // Prefer a position outside the stock window. Fall back to the nearest
                    // safe edge, where the entry can also be dragged.
                    if (lower.x - safe.xMin >= size.x + 8f)
                    {
                        x = lower.x - 8f - size.x * .5f;
                        y = upper.y - 64f;
                    }
                    else if (safe.xMax - upper.x >= size.x + 8f)
                    {
                        x = upper.x + 8f + size.x * .5f;
                        y = upper.y - 64f;
                    }
                    else if (safe.yMax - upper.y >= size.y + 8f)
                    {
                        x = upper.x - size.x * .5f;
                        y = upper.y + 8f + size.y * .5f;
                    }
                    else if (lower.y - safe.yMin >= size.y + 8f)
                    {
                        x = lower.x + size.x * .5f;
                        y = lower.y - 8f - size.y * .5f;
                    }
                    else
                    {
                        x = safe.xMin + size.x * .5f;
                        y = safe.yMax - size.y * .5f;
                    }
                    position = new Vector2(x, y);
                }
                Place(entry.Button, safe, position);
                if (!entry.Button.gameObject.activeSelf || string.IsNullOrEmpty(entry.Caption.text))
                {
                    entry.Caption.text = NativeOptimizationWindow.TranslateForBridge("专利与 IP 联动");
                    entry.Button.SetAsLastSibling();
                    entry.Button.gameObject.SetActive(true);
                }
            }
        }

        private static void CreateButton(Entry entry, int index, RectTransform canvas)
        {
            var go = new GameObject(index == 0 ? "MGT2_Btn_WorldPatents" : "MGT2_Btn_WorldPatentsTrade",
                typeof(RectTransform), typeof(Image), typeof(Button));
            entry.Button = (RectTransform)go.transform;
            entry.Button.SetParent(canvas, false);
            entry.Button.anchorMin = entry.Button.anchorMax = canvas.pivot;
            entry.Button.pivot = new Vector2(.5f, .5f);
            var image = go.GetComponent<Image>();
            image.sprite = NativeWorldHubWindow.RoundedSprite;
            image.type = Image.Type.Sliced;
            image.color = new Color32(34, 118, 190, 255);
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            VanillaSkinKit.StyleButton(button);
            button.onClick.AddListener(delegate { NativeWorldHubWindow.OpenTab(1); });
            var label = new GameObject("Caption", typeof(RectTransform), typeof(Text));
            var labelRect = (RectTransform)label.transform;
            labelRect.SetParent(entry.Button, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(5f, 2f);
            labelRect.offsetMax = new Vector2(-5f, -2f);
            entry.Caption = label.GetComponent<Text>();
            entry.Caption.font = NativeWorldHubWindow.ThemeFont;
            entry.Caption.fontSize = 15;
            entry.Caption.fontStyle = FontStyle.Bold;
            entry.Caption.alignment = TextAnchor.MiddleCenter;
            entry.Caption.color = Color.white;
            entry.Caption.raycastTarget = false;
            entry.Caption.font = VanillaSkinKit.FontOr(entry.Caption.font);
            VanillaSkinKit.Fit(entry.Caption);
            entry.Caption.resizeTextForBestFit = true;
            entry.Caption.resizeTextMinSize = 10;
            entry.Caption.resizeTextMaxSize = 15;
            go.AddComponent<IpEntryDragHandle>().Initialize(index, entry.Button);
        }

        private static void Place(RectTransform button, Rect safe, Vector2 position)
        {
            Vector2 half = button.sizeDelta * .5f;
            position.x = Mathf.Clamp(position.x, safe.xMin + half.x, safe.xMax - half.x);
            position.y = Mathf.Clamp(position.y, safe.yMin + half.y, safe.yMax - half.y);
            button.localPosition = new Vector3(position.x, position.y, 0f);
        }

        internal static void Drag(int index, bool dragging, Vector2 position)
        {
            Entry entry = Items[index];
            if (entry.Button == null) return;
            entry.Dragging = dragging;
            entry.Manual = true;
            entry.Position = position;
            RectTransform canvas = entry.Button.parent as RectTransform;
            if (canvas != null)
            {
                Place(entry.Button, WorldWindowDragHandle.SafeBounds(canvas), position);
                entry.Position = entry.Button.localPosition;
            }
        }
    }

    internal sealed class IpEntryDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private int _index;
        private RectTransform _button;
        private Vector2 _offset;
        private bool _dragging;

        internal void Initialize(int index, RectTransform button) { _index = index; _button = button; }

        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || _button == null) return;
            Vector2 point;
            RectTransform canvas = _button.parent as RectTransform;
            if (canvas != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, data.position, null, out point))
            {
                _offset = (Vector2)_button.localPosition - point;
                _dragging = true;
                data.eligibleForClick = false;
                IpMenuEntries.Drag(_index, true, (Vector2)_button.localPosition);
            }
        }

        public void OnDrag(PointerEventData data)
        {
            if (!_dragging || _button == null) return;
            RectTransform canvas = _button.parent as RectTransform;
            Vector2 point;
            if (canvas != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, data.position, null, out point))
                IpMenuEntries.Drag(_index, true, point + _offset);
        }

        public void OnEndDrag(PointerEventData data)
        {
            if (_dragging && _button != null) IpMenuEntries.Drag(_index, false, (Vector2)_button.localPosition);
            _dragging = false;
        }

        private void OnDisable() { _dragging = false; }
    }
}
