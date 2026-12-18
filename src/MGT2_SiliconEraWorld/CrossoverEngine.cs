using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal sealed class CrossoverPlan
    {
        internal int Host, Guest, Theme, Created, Dlc = -1, Score, Start = -1, GuestStart = -1, InterestWeek = -1;
        internal bool Preview;
        internal string HostName, GuestName;
        internal readonly HashSet<int> Existing = new HashSet<int>();
        internal int GuestDuration { get { return Preview ? 4 : 8; } }
        internal int HostRate { get { return Rate(14,28); } }
        internal int GuestRate { get { return Preview ? (Score < 65 ? 5 : 10) : Rate(16,34); } }
        internal int Quality(int low, int high)
        {
            return low + Mathf.RoundToInt((high - low) * Mathf.Clamp01((Score - 60) / 40f));
        }
        private int Rate(int low, int high)
        {
            int value = Quality(low,high);
            return Score < 65 ? value / 2 : value;
        }
        internal bool Live(int now)
        {
            return Start < 0 || now < Start + 8 || GuestStart < 0 || now < GuestStart + GuestDuration;
        }
        internal string Pair { get { return HostName + " × " + GuestName; } }
    }

    internal static class CrossoverEngine
    {
        internal static readonly List<CrossoverPlan> Plans = new List<CrossoverPlan>();
        // Index only products which can still be affected. History never gets scanned per sale.
        private static readonly Dictionary<int,CrossoverPlan> ByGame = new Dictionary<int,CrossoverPlan>();
        private static readonly Dictionary<int,CrossoverPlan> ByAddon = new Dictionary<int,CrossoverPlan>();
        internal static readonly string[] Themes = { "主题皮肤与彩蛋", "联动剧情任务", "角色与武器包" };
        internal static int Week(mainScript m)
        {
            return m.year * 48 + (m.month - 1) * 4 + Mathf.Clamp(m.week - 1, 0, 4);
        }
        internal static void Reset() { Plans.Clear(); ByGame.Clear(); ByAddon.Clear(); }
        internal static bool Owned(mainScript m, gameScript g)
        {
            if (g == null || m == null || g.mS_ != m || g.myID < 0 || g.typ_contractGame || g.auftragsspiel) return false;
            if (g.ownerID == m.myID) return true;
            if (m.arrayPublisherScripts == null || g.ownerID < 0) return false;
            foreach (publisherScript s in m.arrayPublisherScripts)
                if (s != null && s.myID == g.ownerID) return !s.tf_geschlossen && s.IsMyTochterfirma();
            return false;
        }
        internal static bool HostEligible(mainScript m, gameScript g)
        {
            return Owned(m,g) && g.isOnMarket && !g.inDevelopment && g.releaseDate <= 0 && !g.pubOffer &&
                !g.typ_goty && !g.typ_budget && !g.typ_bundle && !g.typ_bundleAddon && !Addon(g) &&
                !g.handy && !g.arcade && g.gameTyp >= 0 && g.gameTyp <= 2 &&
                (g.typ_standard || g.typ_spinoff || g.typ_nachfolger || g.typ_remaster) && !g.GetIpIsInArchiv();
        }
        internal static bool GuestEligible(mainScript m, gameScript g)
        {
            return Owned(m,g) && !g.pubOffer && (g.inDevelopment || g.isOnMarket || g.weeksOnMarket > 0);
        }
        private static bool Addon(gameScript g)
        {
            return (g.typ_addon || g.typ_addonStandalone || g.typ_mmoaddon) && !g.typ_bundleAddon && !g.typ_bundle;
        }
        internal static gameScript Find(mainScript m,int id)
        {
            if (id < 0 || m == null || m.games_ == null || m.games_.arrayGamesScripts == null) return null;
            foreach (gameScript game in m.games_.arrayGamesScripts)
                if (game != null && game.myID == id) return game;
            return null;
        }
        internal static gameScript Root(mainScript m, gameScript g)
        {
            if (g.script_mainIP != null && g.script_mainIP != g) return g.script_mainIP;
            if (g.mainIP >= 0 && g.mainIP != g.myID) return Find(m,g.mainIP);
            return g;
        }
        private static void Index(CrossoverPlan p)
        {
            Plans.Add(p);
            ByGame[p.Host] = p; ByGame[p.Guest] = p;
            if (p.Dlc >= 0) ByAddon[p.Dlc] = p;
        }
        internal static bool Plan(mainScript m, int hostId, int guestId, int theme, out string reason)
        {
            reason = "联机只读";
            if (!OpinionEngine.CanWrite(m) || !m.officeLoaded || !SiliconEraWorldPlugin.CfgEnablePatentsAndIp.Value) return false;
            var a=Find(m,hostId); var b=Find(m,guestId);
            reason = "请选择在售的主游戏和另一部作品。";
            if (hostId == guestId || theme < 0 || theme > 2 || !HostEligible(m,a) || !GuestEligible(m,b)) return false;
            int now = Week(m);
            CrossoverPlan old;
            reason = "同一作品已有待制作或生效中的联动。";
            if ((ByGame.TryGetValue(hostId,out old) && old.Live(now)) ||
                (ByGame.TryGetValue(guestId,out old) && old.Live(now))) return false;
            var p = new CrossoverPlan {Host=hostId,Guest=guestId,Theme=theme,Created=now,
                HostName=a.GetNameSimple(),GuestName=b.GetNameSimple()};
            // IDs are randomized. Remember already commissioned expansions, including preorders.
            foreach (gameScript x in m.games_.arrayGamesScripts)
                if (x != null && x.originalGameID == hostId && Addon(x)) p.Existing.Add(x.myID);
            Index(p);
            reason = "已立项。只有自行制作并发售主游戏的新资料片才能激活收益。";
            return true;
        }
        internal static bool Cancel(mainScript m, CrossoverPlan p)
        {
            if (!OpinionEngine.CanWrite(m) || p == null || p.Start >= 0 || !Plans.Remove(p)) return false;
            ByGame.Remove(p.Host); ByGame.Remove(p.Guest);
            if (p.Dlc >= 0) ByAddon.Remove(p.Dlc);
            return true;
        }
        // Vanilla filters out subsidiaries and free-to-play games in both pickers.
        // Only extend the appropriate picker while the corresponding commission is waiting.
        internal static bool NativeCandidate(gameScript g,bool mmo)
        {
            CrossoverPlan p;
            return g != null && ByGame.TryGetValue(g.myID,out p) && p.Host == g.myID && p.Dlc < 0 &&
                OpinionEngine.CanWrite(g.mS_) && SiliconEraWorldPlugin.CfgEnablePatentsAndIp.Value &&
                (g.gameTyp == 1) == mmo && HostEligible(g.mS_,g);
        }
        internal static void OnRelease(gameScript g)
        {
            if (g == null || !g.isOnMarket || g.inDevelopment || !OpinionEngine.CanWrite(g.mS_) ||
                !SiliconEraWorldPlugin.CfgEnablePatentsAndIp.Value) return;
            var m=g.mS_;
            CrossoverPlan p;
            if (ByGame.TryGetValue(g.myID,out p) && p.Guest == g.myID && p.Start >= 0 && p.Preview &&
                p.GuestStart < 0 && g.releaseDate <= 0 && Owned(m,g)) p.GuestStart = Week(m);
            if (!Addon(g) || g.typ_contractGame || g.developerID != m.myID || !ByGame.TryGetValue(g.originalGameID,out p) ||
                p.Host != g.originalGameID || p.Dlc >= 0 || p.Existing.Contains(g.myID) || ByAddon.ContainsKey(g.myID)) return;
            var host=Find(m,p.Host); var guest=Find(m,p.Guest);
            if (!HostEligible(m,host) || !GuestEligible(m,guest)) return;
            p.Dlc = g.myID;
            ByAddon.Add(g.myID,p);
            if (g.releaseDate <= 0) Activate(m,p,host,guest,g);
        }
        private static void Activate(mainScript m,CrossoverPlan p,gameScript host, gameScript guest, gameScript dlc)
        {
            if (p.Start >= 0) return;
            p.Start = Week(m); p.Score = Mathf.Clamp(dlc.reviewTotal,0,100);
            p.Preview = guest.inDevelopment || guest.releaseDate > 0;
            p.GuestStart = p.Preview ? -1 : p.Start;
            p.Existing.Clear();
            p.HostName=host.GetNameSimple();p.GuestName=guest.GetNameSimple();
            host.AddHype(p.Quality(10,18));
            guest.AddHype(p.Preview ? p.Quality(14,24) : 12);
            var a=Root(m,host);var b=Root(m,guest);
            int gain=p.Quality(12,26);
            if (a!=null) a.ipPunkte=Mathf.Clamp(a.ipPunkte+gain,0f,1000f);
            if (b!=null && b!=a) b.ipPunkte=Mathf.Clamp(b.ipPunkte+gain,0f,1000f);
            int fans=(p.Score<65?3:7)*gain;
            PatentAndIpEngine.SafeAddFans(m,fans,guest.maingenre);
            PatentAndIpEngine.SafeAddFans(m,fans,host.maingenre);
            Interest(p,host,p.Start);
            bool flop=p.Score<65;
            OpinionEngine.Pulse(m,flop?"dlc.flop":"dlc.hit",p.Pair,p.Score.ToString(CultureInfo.InvariantCulture),
                flop?-6:7,flop?-7:5);
        }
        private static void Interest(CrossoverPlan plan,gameScript g,int now)
        {
            if (g==null || !g.isOnMarket || plan.InterestWeek >= now || now>=plan.Start+8) return;
            plan.InterestWeek=now;
            float lift=plan.HostRate*.09f;
            if (g.gameTyp==1) g.AddMMOInteresse(lift);
            else if (g.gameTyp==2) g.AddF2PInteresse(lift);
        }
        internal static void Tick(mainScript main)
        {
            if (!OpinionEngine.CanWrite(main) || !SiliconEraWorldPlugin.CfgEnablePatentsAndIp.Value) return;
            int now=Week(main);
            for(int i=Plans.Count-1;i>=0;i--)
            {
                var p=Plans[i];
                if (!p.Live(now)) continue;
                var host=Find(main,p.Host);
                var guest=Find(main,p.Guest);
                if (p.Start<0)
                {
                    if (p.Dlc<0) continue;
                    var dlc=Find(main,p.Dlc);
                    if (dlc!=null && dlc.isOnMarket && dlc.releaseDate<=0 && HostEligible(main,host) && GuestEligible(main,guest))
                        Activate(main,p,host,guest,dlc);
                    continue;
                }
                if (Owned(main,host)) Interest(p,host,now);
                if (p.Preview && p.GuestStart<0 && guest!=null && !guest.inDevelopment &&
                    guest.isOnMarket && guest.releaseDate<=0 && Owned(main,guest)) p.GuestStart=now;
                // End a cancelled guest campaign without paying for an unreleased title.
                if (p.Preview && p.GuestStart<0 && now>p.Start+8 && (guest==null || !Owned(main,guest)))
                    p.GuestStart=p.Start;
            }
        }
        internal static float SaleFactor(gameScript game)
        {
            CrossoverPlan p;
            if (game==null || !game.isOnMarket || game.inDevelopment || game.releaseDate>0 ||
                !ByGame.TryGetValue(game.myID,out p) || p.Start<0 ||
                !SiliconEraWorldPlugin.CfgEnablePatentsAndIp.Value || !OpinionEngine.CanWrite(game.mS_) || !Owned(game.mS_,game)) return 1f;
            int now=Week(game.mS_);
            bool host=p.Host==game.myID;
            int start=host?p.Start:p.GuestStart, duration=host?8:p.GuestDuration;
            if (start<0 || now<start || now>start+duration) return 1f;
            return 1f+(host?p.HostRate:p.GuestRate)/100f;
        }
        internal static CrossoverPlan Review(int id)
        {
            CrossoverPlan p;
            return ByAddon.TryGetValue(id,out p) && p.Start>=0 ? p : null;
        }
        internal static void AppendContext(StringBuilder sb)
        {
            int added=0;
            for(int i=Plans.Count-1;i>=0 && added<4;i--)
            {
                var p=Plans[i];
                if (p.Start<0) continue;
                sb.Append("Crossover DLC · ").Append(p.Pair).Append(" · ").Append(Text(Themes[p.Theme]))
                  .Append(" · ").Append(p.Score).Append("/100 · ").AppendLine(p.Score<65?"backlash":"cross-promotion");
                added++;
            }
        }
        internal static string Text(string key,params object[] args)
        {
            string value=NativeOptimizationWindow.TranslateForBridge(key);
            return args.Length==0 ? value : string.Format(CultureInfo.CurrentCulture,value,args);
        }
        private static string Encode(string text)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(text??""));
        }
        internal static void Write(StringBuilder sb)
        {
            foreach(var p in Plans)
            {
                sb.Append("XDL\t").Append(p.Host).Append('\t').Append(p.Guest).Append('\t').Append(p.Theme)
                  .Append('\t').Append(p.Created).Append('\t').Append(p.Dlc).Append('\t').Append(p.Score)
                  .Append('\t').Append(p.Start).Append('\t').Append(p.Preview?1:0).Append('\t').Append(p.GuestStart)
                  .Append('\t').Append(p.InterestWeek).Append('\t').Append(Encode(p.HostName)).Append('\t').Append(Encode(p.GuestName))
                  .Append('\t');
                foreach(int id in p.Existing) sb.Append(id).Append(',');
                sb.AppendLine();
            }
        }
        internal static void Read(string[] c)
        {
            if (c.Length<13) return;
            var n=new int[11];
            for (int i=1;i<=10;i++) if(!int.TryParse(c[i],NumberStyles.Integer,CultureInfo.InvariantCulture,out n[i])) return;
            if(n[1]<0||n[2]<0||n[1]==n[2]||n[3]<0||n[3]>2||n[4]<0||n[5]<-1||n[6]<0||n[6]>100||
                n[7]<-1||n[7]>999999||n[9]<-1||n[9]>999999||n[8]<0||n[8]>1||
                (n[5]>=0 && ByAddon.ContainsKey(n[5])) || (n[7]>=0 && n[5]<0)) return;
            var p=new CrossoverPlan { Host=n[1],Guest=n[2],Theme=n[3],Created=n[4],Dlc=n[5],Score=n[6],
                Start=n[7],Preview=n[8]!=0,GuestStart=n[9],InterestWeek=n[10] };
            try
            {
                p.HostName=Encoding.UTF8.GetString(Convert.FromBase64String(c[11]));
                p.GuestName=Encoding.UTF8.GetString(Convert.FromBase64String(c[12]));
            }
            catch(FormatException) {return;}
            if(c.Length>13) foreach(string field in c[13].Split(',')){int id;if(int.TryParse(field,out id)&&id>=0)p.Existing.Add(id);}
            Index(p);
        }
    }
}
