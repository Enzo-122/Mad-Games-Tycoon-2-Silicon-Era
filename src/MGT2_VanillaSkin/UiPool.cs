using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace SiliconEra.UI
{
    // Only children acquired within a draw scope are owned by the pool. Never touch the window shell.
    public static class UiPool
    {
        private sealed class Slot
        {
            internal GameObject Node;
            internal Type[] Types;
            internal string Name;
            internal bool Rebind;
            internal readonly List<Behaviour> Extra = new List<Behaviour>();
            internal Button Button;
            internal InputField Input;
            internal Toggle Toggle;
            internal int Frame, Variant;
            internal bool Matches(Type[] types)
            {
                if(Types.Length!=types.Length || !Node)return false;
                for(int i=0;i<types.Length;i++) if(Types[i]!=types[i])return false;
                return true;
            }
            internal void Reset(bool light)
            {
                if(Button){ Button.onClick.RemoveAllListeners(); if(!light)Button.interactable=true; }
                if(Input){ Input.onValueChanged.RemoveAllListeners(); Input.onEndEdit.RemoveAllListeners(); }
                if(Toggle)Toggle.onValueChanged.RemoveAllListeners();
                Rebind=light && Node.activeSelf;
                if(Rebind)return;
                for(int i=0;i<Extra.Count;i++)
                {
                    Behaviour extra=Extra[i];
                    if(extra && extra.enabled)extra.enabled=false;
                }
                RectTransform r=Node.transform as RectTransform;
                if(r)
                {
                    r.localScale=Vector3.one;
                    r.localRotation=Quaternion.identity;
                    r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);
                    r.anchoredPosition3D=Vector3.zero;
                    r.sizeDelta=new Vector2(100,100);
                }
                var img=Node.GetComponent<Image>();
                if(img)
                {
                    img.sprite=null;img.color=Color.white;img.type=Image.Type.Simple;img.preserveAspect=false;
                    img.raycastTarget=true;img.fillAmount=1f;
                }
                var layout=Node.GetComponent<LayoutElement>();
                if(layout)
                {
                    layout.minHeight=layout.preferredHeight=layout.flexibleHeight=-1;
                    layout.minWidth=layout.preferredWidth=layout.flexibleWidth=-1;layout.ignoreLayout=false;
                }
                if(!Node.activeSelf) Node.SetActive(true);
            }
        }
        private sealed class Page:IDisposable
        {
            internal Transform Root;
            internal bool Light;
            internal int LastVariant;
            internal readonly Dictionary<Transform,int> Next=new Dictionary<Transform,int>();
            internal Page Parent;
            internal int Pass, Cursor, Variant;
            internal readonly List<List<Slot>> Rows = new List<List<Slot>>();
            internal readonly Dictionary<GameObject,Slot> ByObject = new Dictionary<GameObject,Slot>();
            public void Dispose()
            {
                active=Parent; Parent=null; LastVariant=Variant;
                for(int i=0;i<Rows.Count;i++)
                {
                    List<Slot> col=Rows[i];
                    for(int j=0;j<col.Count;j++)
                    {
                        var item=col[j];
                        if(!item.Node)continue;
                        if(item.Frame!=Pass && item.Node.activeSelf) item.Node.SetActive(false);
                        if(!Light && item.Frame==Pass && item.Node.transform.parent==Root && !Next.ContainsKey(Root))
                            item.Node.transform.SetAsLastSibling();
                    }
                }
            }
        }
        private static Page active;
        private static readonly Dictionary<Transform,Page> Pages=new Dictionary<Transform,Page>();
        public static long Created, Reused, Draws;
        public static int LanguageRevision, SessionRevision;
        public static int LanguageKey {get {return unchecked(LanguageRevision + SessionRevision*100003);}}
        public static long GamesKey(mainScript m)
        {
            if (!m || !m.games_ || m.games_.arrayGamesScripts == null) return 0;
            var a=m.games_.arrayGamesScripts;
            unchecked
            {
                long key=a.Length;
                for (int i=0;i<a.Length;i++)
                {
                    var x=a[i];
                    if(!x || x.developerID!=m.myID) continue;
                    key=(key*397+x.myID)*31+x.reviewTotal;
                    key=key*31+(x.inDevelopment?1:0);
                }
                return key;
            }
        }
        static UiPool(){SceneManager.sceneLoaded+=OnScene;}
        private static void OnScene(Scene scene,LoadSceneMode mode)
        {
            if(mode!=LoadSceneMode.Single)return;
            foreach(Page page in Pages.Values)
            {
                foreach(var pair in page.ByObject)
                {
                    GameObject go=pair.Key;
                    if(!go) continue;
                    if(go.transform.parent==page.Root || !page.ByObject.ContainsKey(go.transform.parent ? go.transform.parent.gameObject : go))
                    {go.SetActive(false);UnityEngine.Object.Destroy(go);}
                }
            }
            Pages.Clear(); active=null; SessionRevision++;
        }
        public static IDisposable Begin(Transform root) { return Begin(root,0); }
        public static bool NeedsLayout(GameObject node)
        {
            Slot slot;
            return active==null || !active.ByObject.TryGetValue(node,out slot) || !slot.Rebind;
        }
        public static void Place(GameObject node,Transform parent)
        {
            Transform child=node.transform;
            if(child.parent!=parent)child.SetParent(parent,false);
            Page page=active;
            if(page==null||!parent)return;
            int next;
            page.Next.TryGetValue(parent,out next);
            if(child.GetSiblingIndex()!=next)child.SetSiblingIndex(next);
            page.Next[parent]=next+1;
        }
        public static IDisposable Begin(Transform root,int variant){return Begin(root,variant,false);}
        public static IDisposable Begin(Transform root,int variant,bool sameStructure)
        {
            if(!root)throw new ArgumentNullException("root");
            Page page;
            if(!Pages.TryGetValue(root,out page))Pages.Add(root,page=new Page { Root=root });
            if(active==page)throw new InvalidOperationException("Nested pool uses the same root");
            page.Next.Clear();page.Light=sameStructure && page.LastVariant==variant;page.Variant=variant; page.Cursor=0; page.Pass++; page.Parent=active; active=page; Draws++;
            return page;
        }
        public static GameObject Get(string name,params Type[] types)
        {
            var page=active;
            if(page==null) return new GameObject(name,types);
            int index=page.Cursor++;
            if(page.Rows.Count==index)page.Rows.Add(new List<Slot>(1));
            var variants=page.Rows[index];
            Slot slot=null;
            for(int i=0;i<variants.Count;i++)if(variants[i].Variant==page.Variant && variants[i].Matches(types)){slot=variants[i];break;}
            if(slot==null)
            {
                var go=new GameObject(name,types);
                slot=new Slot{Name=name,Node=go,Variant=page.Variant,Types=types,Button=go.GetComponent<Button>(),Input=go.GetComponent<InputField>(),Toggle=go.GetComponent<Toggle>()};
                page.ByObject.Add(go,slot);variants.Add(slot);Created++;
            }
            else
            {
                Reused++;
                bool same=string.Equals(slot.Name,name,StringComparison.Ordinal);
                slot.Reset(page.Light && same);
                if(!same){slot.Name=name;slot.Node.name=name;}
            }
            slot.Frame=page.Pass;
            return slot.Node;
        }
        public static T Add<T>(GameObject go) where T:Component
        {
            T comp=go.GetComponent<T>();
            if(!comp)
            {
                comp=go.AddComponent<T>();
                Slot slot;
                if(active!=null && active.ByObject.TryGetValue(go,out slot))
                {
                    Behaviour b=comp as Behaviour;
                    if(b)slot.Extra.Add(b);
                    if(comp is Button)slot.Button=comp as Button;
                    if(comp is InputField)slot.Input=comp as InputField;
                    if(comp is Toggle)slot.Toggle=comp as Toggle;
                }
            }
            var enabled=comp as Behaviour;
            if(enabled && !enabled.enabled)enabled.enabled=true;
            return comp;
        }
        public static void Label(Text t,string value)
        {
            if(t && !string.Equals(t.text,value,StringComparison.Ordinal)) t.text=value;
        }
    }
}