using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mgt2Industry;

namespace Mgt2SiliconEraWorld
{
    // Compare two real snapshots. A missing baseline must not announce a delay or a shortage.
    internal static class BusinessSignals
    {
        private static readonly Dictionary<int,int> Due=new Dictionary<int,int>();
        private static readonly List<int> Expired=new List<int>();
        private static int lastWeek=-1, previousGpu=-1, lastHeadline=-1;
        internal static void Reset(){Due.Clear();Expired.Clear();lastWeek=previousGpu=lastHeadline=-1;}
        internal static void Write(List<string> rows)
        {
            if(lastWeek<0)return;
            rows.Add("V2SIGNAL\tW\t"+lastWeek+"\t"+previousGpu+"\t"+lastHeadline);
            foreach(var p in Due)rows.Add("V2SIGNAL\tD\t"+p.Key+"\t"+p.Value);
        }
        internal static void Read(string[] row)
        {
            int a,b,c;
            if(row.Length<4||!int.TryParse(row[2],out a)||!int.TryParse(row[3],out b))return;
            if(row[1]=="W" && row.Length==5 && int.TryParse(row[4],out c)){lastWeek=a;previousGpu=b;lastHeadline=c;}
            else if(row[1]=="D" && a>=0 && b>0 && Due.Count<128)Due[a]=b;
        }
        internal static void Observe(mainScript main,IndustryState industry,int week)
        {
            if(!OpinionEngine.CanWrite(main)||lastWeek>=week)return;
            bool continuous=lastWeek==week-1;
            lastWeek=week;
            if(!continuous){Due.Clear();previousGpu=-1;}
            Expired.Clear();
            foreach(int id in Due.Keys)Expired.Add(id);
            if(main.games_ && main.games_.arrayGamesScripts!=null)
            foreach(var g in main.games_.arrayGamesScripts)
            {
                if(!g || g.releaseDate<=0 || !CommunityLifecycle.OwnEntry(main,g))continue;
                int before;
                if(Due.TryGetValue(g.myID,out before) && g.releaseDate>before)
                    OpinionEngine.Pulse(main,"launch.delay",g.GetNameSimple(),before+" → "+g.releaseDate,-2,-3);
                Expired.Remove(g.myID);
                if(Due.Count<128 || Due.ContainsKey(g.myID))Due[g.myID]=g.releaseDate;
            }
            foreach(int id in Expired)Due.Remove(id);
            var gpu=industry==null?null:industry.gpu;
            int candidate=-1;
            long highest=0;
            if(gpu!=null && gpu.products!=null)
                for(int i=0;i<gpu.products.Count;i++)
                {
                    var product=gpu.products[i];
                    if(product==null || product.design==null || !product.onMarket || product.discontinued ||
                        product.stock!=0 || product.lastWeekSales<=highest)continue;
                    candidate=i;highest=product.lastWeekSales;
                }
            if(candidate>=0 && candidate==previousGpu && (lastHeadline<0 || week-lastHeadline>=12))
            {
                lastHeadline=week;
                OpinionEngine.Pulse(main,"hardware.demand",gpu.products[candidate].design.name,highest.ToString("N0",CultureInfo.CurrentCulture),1,2);
            }
            previousGpu=candidate;
        }
    }
}