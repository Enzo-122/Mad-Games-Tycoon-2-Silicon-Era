using UnityEngine;
using UnityEngine.EventSystems;

namespace Mgt2SiliconEraOps
{
    internal sealed class OpsWindowDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private RectTransform _window;
        private Vector2 _grabOffset;
        private bool _dragging;

        internal void Initialize(RectTransform window) { _window = window; }

        internal static Rect SafeBounds(RectTransform canvas)
        {
            Rect bounds = canvas.rect;
            Rect safe = Screen.safeArea;
            Vector2 min, max;
            if (safe.width > 0f && safe.height > 0f &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, safe.min, null, out min) &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, safe.max, null, out max))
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
            RectTransform canvas = window.parent as RectTransform;
            if (canvas == null) return;
            Rect bounds = SafeBounds(canvas);
            Rect rect = window.rect;
            if (rect.width <= 0f || rect.height <= 0f || bounds.width <= 0f || bounds.height <= 0f) return;
            float scale = Mathf.Min(1f, Mathf.Min(bounds.width / rect.width, bounds.height / rect.height));
            window.localScale = new Vector3(scale, scale, 1f);
            Vector3 position = window.localPosition;
            float left = rect.width * scale * window.pivot.x;
            float right = rect.width * scale * (1f - window.pivot.x);
            float bottom = rect.height * scale * window.pivot.y;
            float top = rect.height * scale * (1f - window.pivot.y);
            position.x = Mathf.Clamp(position.x, bounds.xMin + left, bounds.xMax - right);
            position.y = Mathf.Clamp(position.y, bounds.yMin + bottom, bounds.yMax - top);
            window.localPosition = position;
        }

        public void OnBeginDrag(PointerEventData data)
        {
            if (_window == null || data.button != PointerEventData.InputButton.Left) return;
            RectTransform canvas = _window.parent as RectTransform;
            Vector2 point;
            if (canvas != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, data.position, null, out point))
            {
                _grabOffset = (Vector2)_window.localPosition - point;
                _dragging = true;
            }
        }

        public void OnDrag(PointerEventData data)
        {
            if (!_dragging || _window == null) return;
            RectTransform canvas = _window.parent as RectTransform;
            Vector2 point;
            if (canvas != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, data.position, null, out point))
            {
                Vector3 pos = _window.localPosition;
                pos.x = point.x + _grabOffset.x;
                pos.y = point.y + _grabOffset.y;
                _window.localPosition = pos;
                FitAndClamp(_window);
            }
        }

        public void OnEndDrag(PointerEventData data) { _dragging = false; }
        private void OnDisable() { _dragging = false; }
    }
}
