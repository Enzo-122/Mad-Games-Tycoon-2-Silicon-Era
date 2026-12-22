using UnityEngine;
using UnityEngine.UI;
using SiliconEra.UI;

namespace Mgt2SiliconEraWorld
{
    // Observe the stock dialogs, but keep all objects in the independently scaled overlay.
    internal static class PlatformEntries
    {
        private sealed class Entry
        {
            internal MonoBehaviour Menu;
            internal RectTransform Frame, Button;
            internal Canvas Canvas;
            internal Text Caption;
            internal float Next;
        }
        private static readonly Entry[] Items = {new Entry(), new Entry()};
        private static readonly Vector3[] Corners = new Vector3[4];
        internal static void Bind(MonoBehaviour menu, int tab)
        {
            if (menu == null) return;
            var e = Items[tab];
            e.Menu = menu;
            e.Frame = NativeWorldHubWindow.FindPopupWindowFrame(menu.transform) as RectTransform;
            e.Canvas = menu.GetComponentInParent<Canvas>();
            e.Next = 0f;
        }
        internal static void Reset()
        {
            for (int i=0;i<Items.Length;i++)
            {
                Entry e = Items[i];
                if (e.Button != null)
                {
                    e.Button.gameObject.SetActive(false);
                    Object.Destroy(e.Button.gameObject);
                }
                Items[i] = new Entry();
            }
        }
        internal static void Tick()
        {
            for (int i=0;i<Items.Length;i++)
            {
                var e = Items[i];
                if (e.Menu == null || !e.Menu.isActiveAndEnabled || e.Frame == null ||
                    !e.Frame.gameObject.activeInHierarchy || NativeWorldHubWindow.IsOpen ||
                    NativeOptimizationWindow.IsOpen || FinancialDeskWindow.IsOpen || SiliconEraDockAndHubBridge.IsQuickMenuOpen)
                {
                    if (e.Button != null && e.Button.gameObject.activeSelf) e.Button.gameObject.SetActive(false);
                    e.Next = 0f;
                    continue;
                }
                if (Time.unscaledTime < e.Next) continue;
                e.Next = Time.unscaledTime + .18f;
                if (!NativeWorldHubWindow.EnsureThemeReady()) continue;
                int tab = i;
                var parent = SiliconEraDockAndHubBridge.GetOrCreateOverlayCanvas() as RectTransform;
                if (parent == null) continue;
                if (e.Button == null)
                {
                    var go = new GameObject(i==0?"MGT2_SE_StoreEntry":"MGT2_SE_StreamEntry",typeof(RectTransform),typeof(Image),typeof(Button));
                    e.Button = (RectTransform)go.transform;
                    e.Button.SetParent(parent,false);
                    e.Button.anchorMin = e.Button.anchorMax = e.Button.pivot = Vector2.up;
                    var bg=go.GetComponent<Image>();
                    bg.sprite=NativeWorldHubWindow.RoundedSprite;
                    bg.type=Image.Type.Sliced;
                    bg.color=new Color32(35,113,155,255);
                    var button=go.GetComponent<Button>();
                    button.targetGraphic=bg;
                    VanillaSkinKit.StyleButton(button);
                    button.onClick.AddListener(delegate{ SiliconEraDockAndHubBridge.OpenPlatform(tab); });
                    var label=new GameObject("Caption",typeof(RectTransform),typeof(Text));
                    var rt=(RectTransform)label.transform;
                    rt.SetParent(e.Button,false);
                    rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;
                    rt.offsetMin=new Vector2(6,2);rt.offsetMax=new Vector2(-6,-2);
                    e.Caption=label.GetComponent<Text>();
                    e.Caption.font=NativeWorldHubWindow.ThemeFont;
                    e.Caption.fontSize=15;e.Caption.fontStyle=FontStyle.Bold;
                    e.Caption.resizeTextForBestFit=true;e.Caption.resizeTextMinSize=10;e.Caption.resizeTextMaxSize=15;
                    e.Caption.alignment=TextAnchor.MiddleCenter;e.Caption.raycastTarget=false;
                    e.Caption.font=VanillaSkinKit.FontOr(e.Caption.font);VanillaSkinKit.Fit(e.Caption);
                }
                if (!e.Button.gameObject.activeSelf || e.Caption.text.Length==0)
                    e.Caption.text=NativeOptimizationWindow.TranslateForBridge(i==0?"数字发行平台":"直播与直面会");
                e.Frame.GetWorldCorners(Corners);
                Camera camera=e.Canvas!=null && e.Canvas.renderMode!=RenderMode.ScreenSpaceOverlay ? e.Canvas.worldCamera:null;
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,RectTransformUtility.WorldToScreenPoint(camera,Corners[2]),null,out local);
                float right=local.x-parent.rect.xMin, top=parent.rect.yMax-local.y;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent,RectTransformUtility.WorldToScreenPoint(camera,Corners[1]),null,out local);
                float left=local.x-parent.rect.xMin;
                // Always prefer the clear left side. The right edge is occupied by the game's weekly sales cards.
                float space=left-14f;
                bool wing=space>=106f;
                float width=wing?Mathf.Min(space,182f):182f;
                float x=wing?left-width-5f:right-232f;
                float y=wing?top+68f:Mathf.Max(10f,top-44f);
                e.Button.sizeDelta=new Vector2(width,38f);
                e.Button.anchoredPosition=new Vector2(Mathf.Clamp(x,8f,parent.rect.width-width-8f),-Mathf.Clamp(y,8f,parent.rect.height-46f));
                e.Button.gameObject.SetActive(true);
            }
        }
    }
}
