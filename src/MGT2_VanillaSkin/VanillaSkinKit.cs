using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[assembly: AssemblyVersion("1.9.1.0")]
[assembly: AssemblyFileVersion("1.9.1.0")]

namespace SiliconEra.UI
{
    // A single process-wide copy of the supplied cuts. Scene objects are borrowed only.
    public static class VanillaSkinKit
    {
        private static readonly Dictionary<string, Sprite> Cuts = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();
        private static GUI_Main gui;
        private static sfxScript sound;
        private static Font nativeFont;
        private static Sprite header;
        private static Sprite nativeButton;
        private static Color headerColor;
        private static ColorBlock states;
        private static int retryFrame;
        private static int clickFrame = -1;
        private const string Prefix = "SiliconEra.UI.";

        static VanillaSkinKit()
        {
            SceneManager.sceneUnloaded += ResetScene;
            ResetScene(default(Scene));
        }

        private static void ResetScene(Scene scene)
        {
            gui = null;
            sound = null;
            nativeFont = null;
            nativeButton = null;
            header = null;
            Icons.Clear();
            retryFrame = -1;
            headerColor = new Color32(32, 117, 184, 255);
            states = ColorBlock.defaultColorBlock;
        }

        private static void RememberIcon(Sprite sprite)
        {
            if (!sprite || sprite.rect.width < 12 || sprite.rect.height < 12) return;
            float ratio = sprite.rect.width / sprite.rect.height;
            if (ratio < .65f || ratio > 1.6f) return;
            string n = sprite.name.ToLowerInvariant();
            switch (n)
            {
                case "iconhardwarecpu": Icons["hardware"] = sprite; return;
                case "iconforschungsonstiges": Icons["research"] = sprite; return;
                case "iconip": Icons["world"] = sprite; return;
                case "iconip_sell": Icons["money"] = sprite; return;
                case "iconengine": Icons["settings"] = sprite; return;
                case "iconhype": Icons["marketing"] = sprite; return;
                case "3stern": Icons["trophy"] = sprite; return;
            }
            string role = null;
            if (n.Contains("research") || n.Contains("forsch") || n.Contains("labor")) role = "research";
            else if (n.Contains("globe") || n.Contains("welt") || n.Contains("earth") || n.Contains("world")) role = "world";
            else if (n.Contains("cpu") || n.Contains("hardware") || n.Contains("monitor") || n.Contains("computer")) role = "hardware";
            else if (n.Contains("money") || n.Contains("cash") || n.Contains("dollar") || n.Contains("geld")) role = "money";
            else if (n.Contains("pokal") || n.Contains("trophy") || n.Contains("award")) role = "trophy";
            else if (n.Contains("marketing") || n.Contains("werbung") || n.Contains("megaphone")) role = "marketing";
            else if (n.Contains("gear") || n.Contains("zahnrad") || n.Contains("setting") || n.Contains("option")) role = "settings";
            if (role != null && !Icons.ContainsKey(role)) Icons.Add(role, sprite);
        }

        private static void Harvest(Component menu)
        {
            if (!menu) return;
            if (!nativeFont)
            {
                foreach (Text text in menu.GetComponentsInChildren<Text>(true))
                {
                    if (!text.font || !text.font.dynamic) continue;
                    nativeFont = text.font;
                    break;
                }
            }
            foreach (Image img in menu.GetComponentsInChildren<Image>(true))
            {
                if (!img.sprite) continue;
                Rect rect = img.rectTransform.rect;
                if (rect.width < 110 && rect.height < 110) RememberIcon(img.sprite);
                if (!header && rect.width > 300 && rect.height >= 32 && rect.height <= 86 &&
                    img.color.b > .54f && img.color.b > img.color.r + .22f && img.color.a > .9f &&
                    img.sprite.border != Vector4.zero && !img.GetComponent<Button>())
                {
                    header = img.sprite;
                    headerColor = Color.Lerp(headerColor, img.color, .35f);
                }
                if (nativeButton || rect.width < 80 || rect.height < 20 || rect.height > 80) continue;
                Button button = img.GetComponent<Button>();
                if (!button || button.transition != Selectable.Transition.ColorTint || img.sprite.border == Vector4.zero) continue;
                nativeButton = img.sprite;
                states = button.colors;
            }
        }

        private static void Acquire()
        {
            if (gui || Time.frameCount < retryFrame) return;
            retryFrame = Time.frameCount + 20;
            gui = Object.FindObjectOfType<GUI_Main>();
            if (!gui) return;
            sound = Object.FindObjectOfType<sfxScript>();
            if (gui.uiSprites != null)
                foreach (var sprite in gui.uiSprites) RememberIcon(sprite);
            Harvest(gui.GetComponentInChildren<Menu_DevGame>(true));
            Harvest(gui.GetComponentInChildren<Menu_Forschung>(true));
            Harvest(gui.GetComponentInChildren<Menu_Dev_KonsoleMain>(true));
        }

        public static Font FontOr(Font fallback)
        {
            Acquire();
            return nativeFont ? nativeFont : fallback;
        }

        public static void Click()
        {
            if (clickFrame == Time.frameCount) return;
            Acquire();
            if (!sound) sound = Object.FindObjectOfType<sfxScript>();
            if (!sound) return;
            clickFrame = Time.frameCount;
            sound.PlaySound(3, true);
        }

        private static Sprite Make(Texture2D texture, string name, int inset)
        {
            texture.name = Prefix + name;
            texture.hideFlags = HideFlags.DontSave;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            float p = Mathf.Min(inset, (Mathf.Min(texture.width,texture.height)-1)*.5f);
            var sprite = Sprite.Create(texture, new Rect(0,0,texture.width,texture.height),
                new Vector2(.5f,.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(p,p,p,p));
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }

        private static Sprite Fallback()
        {
            Sprite sprite;
            if (Cuts.TryGetValue("fallback",out sprite) && sprite) return sprite;
            var tex = new Texture2D(16,16,TextureFormat.RGBA32,false);
            for (int y=0; y<16; y++)
                for (int x=0; x<16; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x-7.5f)-3.5f,0);
                    float dy = Mathf.Max(Mathf.Abs(y-7.5f)-3.5f,0);
                    tex.SetPixel(x,y,new Color(1f,1f,1f,Mathf.Clamp01(4.5f-Mathf.Sqrt(dx*dx+dy*dy))));
                }
            tex.Apply(false,true);
            return Cuts["fallback"] = Make(tex,"fallback",4);
        }

        public static Sprite Get(string role)
        {
            Acquire();
            string name;
            int border = 0;
            switch(role)
            {
                case "header": if (header) return header; goto case "window";
                case "window": name="window1_FillVerlauf"; border=13; break;
                case "border": name="window1_Border"; border=13; break;
                case "input": name="inputField1"; border=9; break;
                case "card": name="Textfield3"; border=10; break;
                case "check": name="checkBox1"; break;
                case "tick": name="checkOnly"; break;
                case "left": name="LeftB"; break;
                case "right": name="RightB"; break;
                case "close": name="close"; break;
                case "progress": name="TimePointFilled"; border=17; break;
                default: name="roundButton"; border=29; break;
            }
            Sprite sprite;
            if (Cuts.TryGetValue(name,out sprite) && sprite) return sprite;
            Texture2D texture = null;
            try
            {
                string path = Path.Combine(Paths.PluginPath,"MGT2_UIKit",name+".png");
                if (File.Exists(path))
                {
                    texture = new Texture2D(2,2,TextureFormat.RGBA32,false);
                    if (ImageConversion.LoadImage(texture,File.ReadAllBytes(path),true))
                        return Cuts[name] = Make(texture,name,border);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Silicon Era UI fallback for " + name + " (" + ex.GetType().Name + ")");
            }
            if (texture) Object.Destroy(texture);
            return Cuts[name] = nativeButton ? nativeButton : Fallback();
        }

        private static Image Decoration(RectTransform parent,string key)
        {
            var child = parent.Find(Prefix + key);
            if (child) return child.GetComponent<Image>();
            var obj = new GameObject(Prefix + key,typeof(RectTransform),typeof(Image),typeof(LayoutElement));
            obj.GetComponent<LayoutElement>().ignoreLayout = true;
            var img = obj.GetComponent<Image>();
            img.rectTransform.SetParent(parent,false);
            img.raycastTarget = false;
            return img;
        }

        public static void Surface(Image image,string role)
        {
            if (!image) return;
            Sprite sprite = Get(role);
            image.sprite = sprite;
            image.type = sprite.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
            image.preserveAspect = image.type == Image.Type.Simple;
            switch (role)
            {
                case "window":
                    image.color = new Color32(239,244,249,255);
                    Image frame = Decoration(image.rectTransform,"Border");
                    frame.sprite = Get("border");
                    frame.type = Image.Type.Sliced;
                    frame.fillCenter = false;
                    frame.rectTransform.anchorMin = Vector2.zero;
                    frame.rectTransform.anchorMax = Vector2.one;
                    frame.rectTransform.offsetMin = frame.rectTransform.offsetMax = Vector2.zero;
                    break;
                case "header": image.color = headerColor; break;
                case "card":
                    // Textfield3 is medium grey. Its center blends with the pale backing.
                    Color tone = image.color;
                    image.color = new Color(tone.r,tone.g,tone.b,tone.a * .32f);
                    break;
                case "close": image.color = new Color32(255,111,100,255); break;
                case "input": case "check": case "tick": image.color=Color.white; break;
                case "left": case "right": image.color=new Color32(35,98,151,255); break;
                case "progress": image.color = new Color(.58f,.86f,1f,1f); break;
            }
        }

        public static void StyleButton(Button button,string role="button",bool sound=true)
        {
            if (!button) return;
            var img = button.targetGraphic as Image;
            if (!img) img = button.GetComponent<Image>();
            if (!img) return;
            button.targetGraphic = img;
            Surface(img,role);
            var colors = states;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.Lerp(new Color(.78f,.91f,1f),states.highlightedColor,.18f);
            colors.pressedColor = Color.Lerp(new Color(.56f,.73f,.88f),states.pressedColor,.2f);
            colors.selectedColor = new Color(.91f,.95f,1);
            colors.disabledColor = new Color(.76f,.78f,.8f,.76f);
            colors.colorMultiplier = 1;
            colors.fadeDuration = .085f;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = colors;
            if (sound)
            {
                button.onClick.RemoveListener(Click);
                button.onClick.AddListener(Click);
            }
        }

        public static void ShowCheck(Text label, bool selected)
        {
            if (!label) return;
            RectTransform host = label.transform.parent as RectTransform;
            if (!host) return;
            Image box = Decoration(host, "CheckBox");
            Surface(box, "check");
            RectTransform rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0,.5f);
            rect.anchoredPosition = new Vector2(22,0);
            rect.sizeDelta = new Vector2(21,21);
            Image mark = Decoration(rect, "CheckMark");
            Surface(mark, "tick");
            mark.rectTransform.anchorMin = Vector2.zero;
            mark.rectTransform.anchorMax = Vector2.one;
            mark.rectTransform.offsetMin = mark.rectTransform.offsetMax = Vector2.zero;
            mark.enabled = selected;
            label.rectTransform.offsetMin = new Vector2(38,2);
            label.rectTransform.offsetMax = new Vector2(-38,-2);
        }

        public static void Fit(Text text,int min=10)
        {
            if (!text) return;
            int size = text.fontSize;
            text.resizeTextMaxSize = size;
            text.resizeTextMinSize = Mathf.Clamp(min, 7, Mathf.Max(7,size));
            text.resizeTextForBestFit = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        public static void Title(Text text,string icon)
        {
            if (!text) return;
            text.font = FontOr(text.font);
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            Shadow shadow = text.GetComponent<Shadow>();
            if (!shadow) shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0,.12f,.25f,.62f);
            shadow.effectDistance = new Vector2(1,-1);
            Fit(text,12);
            Sprite sprite;
            if (!Icons.TryGetValue(icon,out sprite) && !Icons.TryGetValue("settings",out sprite) &&
                !Icons.TryGetValue("research",out sprite)) return;
            var rt = text.rectTransform;
            if (!sprite || rt.rect.width < 108f || rt.Find(Prefix+"Icon")) return;
            bool left = text.alignment == TextAnchor.MiddleLeft || text.alignment == TextAnchor.UpperLeft;
            if (!left && rt.rect.width < text.preferredWidth + 68) return;
            Image emblem = Decoration(rt,"Icon");
            if (left) rt.offsetMin += new Vector2(32,0);
            emblem.sprite = sprite;
            emblem.preserveAspect = true;
            emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax = new Vector2(0,.5f);
            emblem.rectTransform.sizeDelta = new Vector2(25,25);
            emblem.rectTransform.anchoredPosition = new Vector2(left ? -17 : 16,0);
        }
    }
}
