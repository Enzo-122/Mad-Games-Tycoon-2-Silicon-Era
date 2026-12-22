using UnityEngine;
using UnityEngine.EventSystems;

namespace Mgt2HardwareNativeUI
{
    // Keeps the window inside its overlay while the title is dragged or the screen changes.
    internal sealed class HardwareWindowDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform _window;
        private Vector2 _grabOffset;
        private Vector2 _lastSize;
        private bool _dragging;

        internal void Initialize(RectTransform window)
        {
            _window = window;
            _lastSize = Vector2.zero;
        }

        private static Rect SafeBounds(RectTransform parent)
        {
            Rect bounds = parent.rect;
            Rect safe = Screen.safeArea;
            Vector2 min, max;
            if (safe.width > 0f && safe.height > 0f
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.min, null, out min)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, null, out max))
            {
                Rect intersection = Rect.MinMaxRect(Mathf.Max(bounds.xMin, min.x), Mathf.Max(bounds.yMin, min.y),
                    Mathf.Min(bounds.xMax, max.x), Mathf.Min(bounds.yMax, max.y));
                if (intersection.width > 0f && intersection.height > 0f) bounds = intersection;
            }
            float x = Mathf.Min(8f, bounds.width * .05f);
            float y = Mathf.Min(8f, bounds.height * .05f);
            return Rect.MinMaxRect(bounds.xMin + x, bounds.yMin + y, bounds.xMax - x, bounds.yMax - y);
        }

        internal static void FitAndClamp(RectTransform window)
        {
            if (window == null) return;
            var parent = window.parent as RectTransform;
            if (parent == null) return;
            Rect bounds = SafeBounds(parent);
            Rect rect = window.rect;
            if (rect.width <= 0f || rect.height <= 0f || bounds.width <= 0f || bounds.height <= 0f) return;
            float scale = Mathf.Min(1f, Mathf.Min(bounds.width / rect.width, bounds.height / rect.height));
            window.localScale = new Vector3(scale, scale, 1f);
            Vector3 pos = window.localPosition;
            pos.x = Mathf.Clamp(pos.x, bounds.xMin + rect.width * scale * window.pivot.x,
                bounds.xMax - rect.width * scale * (1f - window.pivot.x));
            pos.y = Mathf.Clamp(pos.y, bounds.yMin + rect.height * scale * window.pivot.y,
                bounds.yMax - rect.height * scale * (1f - window.pivot.y));
            window.localPosition = pos;
        }

        private void LateUpdate()
        {
            if (_window == null || _window.parent == null) return;
            var parent = _window.parent as RectTransform;
            if (parent == null) return;
            Vector2 size = parent.rect.size;
            if (size == _lastSize) return;
            _lastSize = size;
            FitAndClamp(_window);
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (_window == null || data.button != PointerEventData.InputButton.Left) return;
            var parent = _window.parent as RectTransform;
            Vector2 point;
            if (parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, data.position, null, out point))
            {
                _grabOffset = (Vector2)_window.localPosition - point;
                _dragging = true;
            }
        }

        public void OnDrag(PointerEventData data)
        {
            if (!_dragging || _window == null) return;
            var parent = _window.parent as RectTransform;
            Vector2 point;
            if (parent == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, data.position, null, out point)) return;
            Vector3 pos = _window.localPosition;
            pos.x = point.x + _grabOffset.x;
            pos.y = point.y + _grabOffset.y;
            _window.localPosition = pos;
            FitAndClamp(_window);
        }

        public void OnEndDrag(PointerEventData data) { _dragging = false; }
        private void OnDisable() { _dragging = false; }
    }
}
