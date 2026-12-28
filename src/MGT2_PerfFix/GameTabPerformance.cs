using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Mgt2PerfFix
{
    // Keep Unity's tab code, including animations and visibility decisions. Only
    // substitute the component lookups and writes; never key by a reused UI slot.
    internal static class GameTabPerformance
    {
        // Each uiObjects / uiBalken array has its own slots. Keep only the
        // most recently touched array hot. Inactive cards remain weak keys.
        private struct Parts { internal GameObject Source; internal Text Text; internal Image Image; }
        private static ConditionalWeakTable<GameObject[], Parts[]> rows = new ConditionalWeakTable<GameObject[], Parts[]>();
        private static GameObject[] last;
        private static Parts[] slots;
        private struct Amount
        {
            internal long Value;
            internal int Language;
            internal string Symbol, Text;
        }
        private static readonly Amount[] amounts = new Amount[1024];
        internal static int BoundSites;
        internal static void Install(Harmony harmony)
        {
            foreach(string name in new[]{"Update", "UpdateData"})
                harmony.Patch(AccessTools.Method(typeof(gameTab),name,Type.EmptyTypes),
                    transpiler:new HarmonyMethod(typeof(GameTabPerformance),"Optimize"));
        }
        internal static void Clear()
        {
            rows = new ConditionalWeakTable<GameObject[], Parts[]>();
            last = null; slots = null;
            Array.Clear(amounts, 0, amounts.Length);
        }
        private static Parts[] Components(GameObject[] array, int i)
        {
            if (!ReferenceEquals(last, array))
            {
                if (!rows.TryGetValue(array, out slots))
                {
                    slots = new Parts[array.Length];
                    rows.Add(array, slots);
                }
                last = array;
            }
            if (!ReferenceEquals(slots[i].Source, array[i])) slots[i] = new Parts { Source = array[i] };
            return slots;
        }
        private static Image GetImage(GameObject[] array, int i)
        {
            Parts[] row = Components(array, i);
            if (!row[i].Image) row[i].Image = array[i].GetComponent<Image>();
            return row[i].Image;
        }
        private static Text GetText(GameObject[] array, int i)
        {
            Parts[] row = Components(array, i);
            if (!row[i].Text) row[i].Text = array[i].GetComponent<Text>();
            return row[i].Text;
        }

        // Only for the sales cards. Native GetMoney constructs the same string
        // one character at a time. Use its actual output and compare every key
        // including currency and language. Collisions simply replace a slot.
        private static string Format(mainScript m, long n, bool currency)
        {
            if (!m.settings_ || !m.tS_) return m.GetMoney(n, currency);
            int language = m.settings_.language;
            string symbol = currency ? m.tS_.GetText(7) : null;
            int i = ((n.GetHashCode() * 397) ^ (currency ? 509 : 0)) & (amounts.Length - 1);
            if (amounts[i].Text == null || amounts[i].Value != n || amounts[i].Language != language ||
                !String.Equals(amounts[i].Symbol, symbol, StringComparison.Ordinal))
                amounts[i] = new Amount { Value=n, Language=language, Symbol=symbol, Text=m.GetMoney(n,currency) };
            return amounts[i].Text;
        }

        private static void WriteText(Text t,string text)
        {
            if(!String.Equals(t.text,text,StringComparison.Ordinal))t.text=text;
        }
        private static void WriteColor(Graphic g,Color c)
        {
            if(!g.color.Equals(c))g.color=c;
        }
        private static void WriteSprite(Image i,Sprite s)
        {
            if(!ReferenceEquals(i.sprite,s))i.sprite=s;
        }
        private static void WriteFill(Image i,float n)
        {
            if(i.fillAmount!=Mathf.Clamp01(n))i.fillAmount=n;
        }
        private static IEnumerable<CodeInstruction> Optimize(IEnumerable<CodeInstruction> instructions)
        {
            var text=AccessTools.PropertySetter(typeof(Text),"text");
            var color=AccessTools.PropertySetter(typeof(Graphic),"color");
            var fill=AccessTools.PropertySetter(typeof(Image),"fillAmount");
            var sprite=AccessTools.PropertySetter(typeof(Image),"sprite");
            var money=AccessTools.Method(typeof(mainScript),"GetMoney",new[]{typeof(long),typeof(bool)});
            int n=0;
            var code = new List<CodeInstruction>(instructions);
            for (int k=0;k<code.Count;k++)
            {
                var i=code[k];
                var m=i.operand as MethodInfo;
                string name=null;
                if(m!=null && (i.opcode==OpCodes.Callvirt || i.opcode==OpCodes.Call))
                {
                    if(m.IsGenericMethod && m.DeclaringType==typeof(GameObject) &&
                       m.Name=="GetComponent" && m.GetParameters().Length==0)
                    {
                        if (k>=3 && code[k-1].opcode==OpCodes.Ldelem_Ref && code[k-3].operand is FieldInfo &&
                            ((FieldInfo)code[k-3].operand).FieldType==typeof(GameObject[]))
                        {
                            if(m.ReturnType==typeof(Text))name="GetText";
                            if(m.ReturnType==typeof(Image))name="GetImage";
                            // Preserve branch targets, but pass (array,index) to the helper.
                            if(name!=null) code[k-1].opcode=OpCodes.Nop;
                        }
                    }
                    if(m==money)name="Format";
                    else if(m==text)name="WriteText";
                    else if(m==color)name="WriteColor";
                    else if(m==fill)name="WriteFill";
                    else if(m==sprite)name="WriteSprite";
                }
                if(name!=null){i.opcode=OpCodes.Call;i.operand=AccessTools.Method(typeof(GameTabPerformance),name);n++;}
            }
            if(n==0)throw new InvalidOperationException("No matching gameTab UI calls");
            BoundSites+=n;
            return code;
        }
    }
}