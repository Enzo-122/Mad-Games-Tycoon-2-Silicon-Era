using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FilmEngine = Mgt2SiliconEraWorld.FilmAdaptationEngine;

namespace Mgt2SiliconEraWorld
{
    internal static partial class NativeWorldHubWindow
    {
        private static Rect _lastWindowCanvas, _lastWindowSafe;

        private static void RefreshWindowBounds()
        {
            if (_root == null) return;
            RectTransform window = (RectTransform)_root.transform;
            RectTransform canvas = window.parent as RectTransform;
            if (canvas == null) return;
            Rect bounds = canvas.rect;
            Rect safe = Screen.safeArea;
            if (bounds.Equals(_lastWindowCanvas) && safe.Equals(_lastWindowSafe)) return;
            _lastWindowCanvas = bounds;
            _lastWindowSafe = safe;
            WorldWindowDragHandle.FitAndClamp(window);
        }
        private const int IpPageSize = 4;

        // The page is derived from the selected ID, so sorting or refreshing never
        // leaves the selection on a different page from its button.
        private static void BuildIpLicensing(mainScript main)
        {
            _filmSubmit = null;
            _filmInsufficientFunds = null;
            AddSectionTitle(FilmEngine.F("IP 商务合作 · 声望 ≥ {0} · 合作结束后冷却 {1} 周",
                PatentAndIpEngine.IpMinimum, PatentAndIpEngine.IpCooldown));
            List<gameScript> ips = PatentAndIpEngine.GetIps(main, FilmEngine.MinPrestige);
            int selected = ips.FindIndex(delegate(gameScript g) { return g.myID == _selectedIpGameId; });
            if (selected < 0 && ips.Count > 0)
            {
                selected = 0;
                _selectedIpGameId = ips[0].myID;
            }
            if (selected < 0)
            {
                _selectedIpGameId = -1;
                FilmTextCard(FilmEngine.F("累计自有 IP 声望至 {0} 可进入影视工坊。", FilmEngine.MinPrestige), ColWarnBg, ColWarnText);
                return;
            }

            int page = selected / IpPageSize;
            int pages = (ips.Count + IpPageSize - 1) / IpPageSize;
            var card = CreateLayoutCard(ColCard, 156f);
            Transform panel = card.transform;
            Text title = CreateText(panel, NativeOptimizationWindow.TranslateForBridge("1. 选择旗舰 IP："), 13,
                FontStyle.Bold, ColDark, TextAnchor.MiddleLeft, Vector2.up, Vector2.one,
                new Vector2(12f, -30f), new Vector2(-174f, -4f));
            title.raycastTarget = false;
            Button previous = IpButton(panel, "IpPrevious", "◀", ColSubtle, ColDark,
                Vector2.one, Vector2.one, new Vector2(-166f, -30f), new Vector2(-130f, -4f),
                delegate { _selectedIpGameId = ips[(page - 1) * IpPageSize].myID; RefreshUi(); });
            previous.interactable = page > 0;
            Text count = CreateText(panel, (page + 1) + " / " + pages, 13, FontStyle.Bold, ColMuted,
                TextAnchor.MiddleCenter, Vector2.one, Vector2.one,
                new Vector2(-128f, -30f), new Vector2(-48f, -4f));
            count.raycastTarget = false;
            Button next = IpButton(panel, "IpNext", "▶", ColSubtle, ColDark,
                Vector2.one, Vector2.one, new Vector2(-44f, -30f), new Vector2(-8f, -4f),
                delegate { _selectedIpGameId = ips[(page + 1) * IpPageSize].myID; RefreshUi(); });
            next.interactable = page + 1 < pages;

            int first = page * IpPageSize;
            int last = Math.Min(first + IpPageSize, ips.Count);
            for (int i = first; i < last; i++)
            {
                gameScript g = ips[i];
                int slot = i - first;
                float left = slot / (float)IpPageSize;
                float right = (slot + 1) / (float)IpPageSize;
                string name = !string.IsNullOrEmpty(g.ipName) ? g.ipName : g.GetNameSimple();
                bool current = g.myID == _selectedIpGameId;
                IpButton(panel, "IpSelect_" + g.myID, name + " (" + Mathf.RoundToInt(g.ipPunkte) + ")",
                    current ? ColBtnActive : ColBtn, current ? Color.white : ColDark,
                    new Vector2(left, 1f), new Vector2(right, 1f),
                    new Vector2(10f, -64f), new Vector2(-10f, -34f),
                    delegate { _selectedIpGameId = g.myID; RefreshUi(); });
            }

            var rivals = new List<RivalProfile>(WorldState.Rivals.Values);
            rivals.Sort(delegate(RivalProfile a, RivalProfile b) { return b.Relation.CompareTo(a.Relation); });
            RivalProfile partner = null;
            for (int i = 0; i < rivals.Count; i++)
                if (rivals[i].PublisherId == _selectedPartnerId) { partner = rivals[i]; break; }
            if (partner == null && rivals.Count > 0)
            {
                partner = rivals[0];
                _selectedPartnerId = partner.PublisherId;
            }
            string partnerInfo = partner == null ? "2. 联动对象：暂无可用外部大厂" :
                "2. 联动对象：" + partner.Name + "（当前关系 " + (partner.Relation >= 0 ? "+" : "") +
                partner.Relation + "，关系 ≥ -20 方可签约）";
            Text info = CreateText(panel, partnerInfo, 13, FontStyle.Bold, ColMuted, TextAnchor.MiddleLeft,
                Vector2.up, Vector2.one, new Vector2(12f, -104f), new Vector2(-160f, -68f));
            FitIpText(info);
            Button switchPartner = IpButton(panel, "IpPartner", "切换联动大厂", ColSubtle, ColDark,
                Vector2.one, Vector2.one, new Vector2(-150f, -102f), new Vector2(-10f, -70f),
                delegate
                {
                    int index = rivals.FindIndex(delegate(RivalProfile p) { return p.PublisherId == _selectedPartnerId; });
                    if (rivals.Count > 0) _selectedPartnerId = rivals[(index + 1) % rivals.Count].PublisherId;
                    RefreshUi();
                });
            switchPartner.gameObject.SetActive(rivals.Count > 1);

            gameScript chosen = ips[selected];
            RivalProfile chosenPartner = partner;
            string[] labels = { "发起跨厂联动企划 (16W)", "IP 影视动画改编工坊", "硬件与周边联名授权 (24W)" };
            string[] names = { "IpCross", "IpFilm", "IpHardware" };
            IpDealType[] types = { IpDealType.CrossStudioCrossover, IpDealType.AnimeFilmAdaptation, IpDealType.HardwareCoBrand };
            Color[] colors = { ColBtnGreen, ColBtnActive, ColBtnWarn };
            for (int i = 0; i < 3; i++)
            {
                IpDealType type = types[i];
                Button action = IpButton(panel, names[i], NativeOptimizationWindow.TranslateForBridge(labels[i]), colors[i], Color.white,
                    new Vector2(i / 3f, 0f), new Vector2((i + 1) / 3f, 0f),
                    new Vector2(10f, 10f), new Vector2(-10f, 46f),
                    delegate
                    {
                        if (type == IpDealType.AnimeFilmAdaptation)
                        {
                            _filmWorkshop = !_filmWorkshop;
                            RefreshUi();
                            return;
                        }
                        string message;
                        PatentAndIpEngine.StartIpDeal(main, chosen, type,
                            type == IpDealType.CrossStudioCrossover ? chosenPartner : null, out message);
                        _noticeText = message;
                        RefreshUi();
                    });
                string reason;
                action.interactable = type == IpDealType.AnimeFilmAdaptation ||
                    ((type != IpDealType.CrossStudioCrossover || chosenPartner != null) &&
                    PatentAndIpEngine.CanSignIpDeal(main, chosen, type, out reason));
            }
            string eligibility;
            if (!PatentAndIpEngine.CanSignIpDeal(main, chosen, IpDealType.CrossStudioCrossover, out eligibility))
                FilmTextCard(FilmEngine.T(eligibility), ColSubtle, ColDark);
            BuildFilmWorkshop(main, chosen);
        }

        private static void FitIpText(Text text)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10;
            text.resizeTextMaxSize = 13;
            text.supportRichText = false;
            text.raycastTarget = false;
        }

        private static Button IpButton(Transform parent, string name, string label, Color bg, Color fg,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, UnityEngine.Events.UnityAction click)
        {
            Button button = CreateButton(parent, label, bg, fg, 13, anchorMin, anchorMax, offsetMin, offsetMax, click);
            button.gameObject.name = name;
            FitIpText(button.GetComponentInChildren<Text>());
            return button;
        }
    }

    // Only the header receives drag events. ScrollRect and buttons remain independent.
    internal sealed class WorldWindowDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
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
