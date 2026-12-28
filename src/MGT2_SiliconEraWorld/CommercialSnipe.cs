using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal static class Commerce
    {
        internal static bool CanAct(mainScript m)
        {
            return OpinionEngine.CanWrite(m) && !(m.settings_sandbox && m.sandbox_unlimitedMoney);
        }

        internal static int Week(mainScript m)
        {
            return m == null ? -1 : m.year * 48 + (m.month - 1) * 4 + Math.Max(0, Math.Min(4, m.week - 1));
        }

        internal static string T(string zh, string en)
        {
            return OpinionEngine.CommunityCopy(zh, en);
        }

        internal static void Post(mainScript m, string code, gameScript game, string detail, int playerDelta, int investorDelta)
        {
            if (game) Post(m, code, game.myID, game.GetNameSimple(), detail, playerDelta, investorDelta);
        }

        internal static void Post(mainScript m, string code, int gameId, string subject, string detail, int playerDelta, int investorDelta)
        {
            if (!CanAct(m)) return;
            // Use the normal opinion path for sentiment, local replies, language switching and queued LLM jobs.
            OpinionEngine.Pulse(m, code, subject, detail, playerDelta, investorDelta);
            if (WorldState.Feed.Count == 0) return;
            var post = WorldState.Feed[0];
            if (post.OpinionAction != code || post.OpinionSubject != subject) return;
            string title = OpinionEngine.PostTitle(post), body = OpinionEngine.PostBody(post);
            PatentAndIpEngine.PostLeftNews(m, "<b>" + title + "</b>\n" + body, playerDelta < 0 ? 34 : 33);
            int tab = code.StartsWith("snipe.", StringComparison.Ordinal) ? 2 :
                code.StartsWith("ea.", StringComparison.Ordinal) ? 5 : code == "copycat.claim" ? 3 : 0;
            WorldAlertHud.ShowToast(title,body,tab, playerDelta < 0 ? 3 : playerDelta > 0 ? 1 : 0);
        }

        internal static void AppendContext(StringBuilder sb, mainScript m, bool zh)
        {
            if (!CanAct(m)) return;
            string copy = CopycatEngine.ContextClue(m, !zh);
            if (!string.IsNullOrEmpty(copy)) sb.AppendLine(copy);
            string ea = EarlyAccessEngine.ReviewContext(m,null,zh);
            if (!string.IsNullOrEmpty(ea)) sb.AppendLine(ea);
            int left = 3;
            foreach (SnipeRecord record in CommercialSnipe.Records.Values)
            {
                if (left <= 0 || Week(m) > record.Anchor + 12) continue;
                sb.Append(zh ? "档期竞争 " : "Campaign: ").Append(record.PlayerName).Append(" / ").Append(record.TargetName)
                  .Append(zh ? "，" : ", ").AppendLine(record.Closed ? (zh ? "已结束" : "over") :
                    record.Activated < 0 ? (zh ? "等待发售" : "awaiting release") :
                    record.Outcome < 0 ? (zh ? "反噬" : "backfired") :
                    record.Outcome > 0 ? (zh ? "口碑压制" : "critical win") : (zh ? "投放中" : "ongoing"));
                --left;
            }
        }
    }

    internal sealed class SnipeRecord
    {
        internal int Studio, Target, Player, Booked, Activated = -1, Outcome, Tier, Suppression;
        internal bool Closed;
        internal long Fee;
        internal string TargetName, PlayerName;
        internal int Anchor { get { return Math.Max(Booked, Activated); } }
        internal int TargetPct { get { return Outcome < 0 ? (Tier == 1 ? 18 : 24) : -Suppression; } }
        internal int PlayerPct { get { return Outcome > 0 ? (Tier == 1 ? 12 : 20) : 0; } }
    }

    internal static class CommercialSnipe
    {
        internal static readonly Dictionary<int,SnipeRecord> Records = new Dictionary<int,SnipeRecord>();
        static readonly List<int> Expired = new List<int>();
        internal static bool Enabled { get { return SiliconEraWorldPlugin.CfgEnableCommercialSnipe.Value; } }
        internal static void Reset() { Records.Clear(); Expired.Clear(); }
        internal static bool Eligible(gameScript g, mainScript m)
        {
            return g && g.mS_ == m && g.myID >= 0 && !g.typ_contractGame && !g.auftragsspiel && !g.schublade &&
                !g.typ_addon && !g.typ_addonStandalone && !g.typ_mmoaddon && !g.typ_bundle && !g.typ_bundleAddon &&
                !g.typ_budget && !g.typ_goty;
        }
        static bool Live(gameScript g)
        {
            return g && g.isOnMarket && !g.inDevelopment && g.releaseDate <= 0;
        }
        internal static bool CanLead(gameScript g, mainScript m)
        {
            if (!Eligible(g,m) || g.developerID != m.myID) return false;
            if (g.inDevelopment)
                return g.devPointsStart_Gesamt > 0 && g.GetProzentGesamt() >= 85f;
            return Live(g) || (g.releaseDate > 0 && g.releaseDate <= 8);
        }
        internal static bool CanTarget(gameScript g, mainScript m)
        {
            return Eligible(g,m) && Live(g) && g.developerID != m.myID && g.publisherID != m.myID &&
                g.reviewTotal > 0 && g.DeveloperIsNPC() && g.PublisherIsNPC() && g.OwnerIsNPC();
        }
        static bool Represents(gameScript g, int studio)
        {
            return g.developerID == studio || g.publisherID == studio;
        }
        static bool Independent(mainScript m, int studio)
        {
            if (m.arrayPublisherScripts == null) return false;
            foreach (var p in m.arrayPublisherScripts)
                if (p && p.myID == studio) return p.isUnlocked && !p.isPlayer && !p.tf_geschlossen && !p.IsMyTochterfirma();
            return false;
        }
        internal static long Quote(mainScript m, gameScript target, int tier)
        {
            // Reach, period and press score drive the fee. Never a percentage of the player's cash.
            double era = Math.Pow(1.054, Math.Max(0,Math.Min(65,m.year-1976)));
            double reach = Math.Min(3.0,Math.Sqrt(Math.Max(0L,target.sellsTotal)/1000000.0));
            double fee = (12000 + Math.Max(0,Math.Min(target.reviewTotal,100))*165 + reach*18000) * era;
            return 100L * (long)Math.Ceiling(fee * (tier == 2 ? 2.65 : 1.0) / 100.0);
        }
        internal static string Blocked(mainScript m, int studio, int target, int player)
        {
            if (!Enabled || !Commerce.CanAct(m)) return Commerce.T("仅单机有限资金模式可投放。","Requires single-player, limited funds and enabled campaigns.");
            int week = Commerce.Week(m);
            SnipeRecord current;
            if (Records.TryGetValue(studio,out current) && week < current.Anchor+12)
                return Commerce.T("该厂冷却剩余 ","Studio cooldown: ")+(current.Anchor+12-week)+Commerce.T(" 周"," weeks");
            foreach (var item in Records.Values)
            {
                if (item.Closed || week >= item.Anchor+8) continue;
                if (item.Target == target || item.Player == player)
                    return Commerce.T("该作品已有档期投放。","One campaign per title at a time.");
            }
            return "";
        }
        internal static string Start(mainScript m, int studio, int targetId, int playerId, int tier, long quote)
        {
            string block = Blocked(m,studio,targetId,playerId);
            if (block.Length != 0) return block;
            RivalProfile rival;
            gameScript target = OptimizationEngine.FindGame(m,targetId), lead = OptimizationEngine.FindGame(m,playerId);
            if ((tier != 1 && tier != 2) || !WorldState.Rivals.TryGetValue(studio,out rival) || !Independent(m,studio) ||
                !CanLead(lead,m) || !CanTarget(target,m) || !Represents(target,studio) || quote != Quote(m,target,tier))
                return Commerce.T("作品或报价已变化，请重新选择。","Title or fee changed. Choose again.");
            if (m.money < quote) return Commerce.T("营销预算不足。","Not enough cash for this campaign.");
            int resistance = Math.Max(0,Math.Min(100,target.reviewTotal));
            var rec = new SnipeRecord { Studio=studio, Target=targetId, Player=playerId, Booked=Commerce.Week(m),
                Tier=tier, Fee=quote, TargetName=target.GetNameSimple(), PlayerName=lead.GetNameSimple(),
                Suppression=tier==1 ? 30-resistance*8/100 : 42-resistance*10/100 };
            m.Pay(quote,11);
            Records[studio]=rec;
            LivingWorldAndAiEngine.ShiftRelation(rival,tier==1 ? -25 : -40,null);
            Report(m,rec,"snipe.start",0,-1);
            Activate(m,rec,lead,target);
            return Commerce.T("档期已锁定，营销费已付 ","Campaign booked. Marketing paid: ")+m.GetMoney(quote,true);
        }
        static void Report(mainScript m,SnipeRecord s,string code,int player,int investor)
        {
            Commerce.Post(m,code,s.Player,s.PlayerName,s.TargetName,player,investor);
        }
        static void Activate(mainScript m,SnipeRecord s,gameScript lead,gameScript target)
        {
            if (s.Closed || s.Activated >= 0 || !Live(lead) || !Live(target) || lead.reviewTotal <= 0) return;
            s.Activated=Commerce.Week(m);
            int gap=lead.reviewTotal-target.reviewTotal;
            s.Outcome=gap>=4 ? 1 : gap<=(StudioDifficulty.IsHardcore ? -4 : -6) ? -1 : 0;
            if (s.Outcome<0) Report(m,s,"snipe.backfire",-12,-8);
            else
            {
                target.AddHype(s.Tier == 1 ? -5f : -9f);
                if (s.Outcome>0) Report(m,s,"snipe.win",4,3);
            }
        }
        internal static void OnRelease(gameScript g)
        {
            if (!g || !Commerce.CanAct(g.mS_) || g.developerID!=g.mS_.myID) return;
            foreach (var rec in Records.Values)
                if (rec.Player==g.myID && !rec.Closed && rec.Activated<0 && Commerce.Week(g.mS_)<=rec.Booked+8)
                    Activate(g.mS_,rec,g,OptimizationEngine.FindGame(g.mS_,rec.Target));
        }
        internal static void Tick(mainScript m)
        {
            if (!Commerce.CanAct(m) || Records.Count==0) return;
            int week=Commerce.Week(m);
            Expired.Clear();
            foreach (var s in Records.Values)
            {
                if (!s.Closed)
                {
                    gameScript g=OptimizationEngine.FindGame(m,s.Player), t=OptimizationEngine.FindGame(m,s.Target);
                    bool valid=CanLead(g,m) && CanTarget(t,m) && Represents(t,s.Studio) && Independent(m,s.Studio);
                    if (valid && s.Activated<0 && week<=s.Booked+8) Activate(m,s,g,t);
                    // Vanilla increments the week, sells the games, then runs this postfix.
                    if (!valid || week>=s.Anchor+8)
                    {
                        s.Closed=true;
                        Report(m,s,"snipe.end",0,0);
                    }
                }
                if (week>=s.Anchor+12) Expired.Add(s.Studio);
            }
            foreach (int studio in Expired) Records.Remove(studio);
        }
        internal static float Scale(gameScript game)
        {
            if (Records.Count==0 || !game || !Commerce.CanAct(game.mS_)) return 1f;
            int week=Commerce.Week(game.mS_);
            foreach(var s in Records.Values)
            {
                if(s.Closed || s.Activated<0 || week<s.Activated || week>s.Activated+8) continue;
                if(game.myID==s.Target && Represents(game,s.Studio)) return 1f+s.TargetPct*.01f;
                if(game.myID==s.Player && game.developerID==game.mS_.myID) return 1f+s.PlayerPct*.01f;
            }
            return 1f;
        }
        internal static double StockPulse(mainScript m, int studio)
        {
            SnipeRecord s;
            if (!Commerce.CanAct(m) || !Records.TryGetValue(studio,out s) || s.Closed || s.Outcome<=0) return 0;
            int age=Commerce.Week(m)-s.Activated;
            return age>=0 && age<3 ? -.04*(3-age) : 0;
        }
        static string Enc(string name) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(name??"")); }
        internal static void Write(StringBuilder sb)
        {
            foreach (var s in Records.Values)
                sb.Append("V2SNIPE\t").Append(s.Studio).Append('\t').Append(s.Target).Append('\t').Append(s.Player)
                  .Append('\t').Append(s.Booked).Append('\t').Append(s.Activated).Append('\t').Append(s.Outcome)
                  .Append('\t').Append(s.Tier).Append('\t').Append(s.Suppression).Append('\t').Append(s.Closed ? 1 : 0)
                  .Append('\t').Append(s.Fee).Append('\t').Append(Enc(s.PlayerName)).Append('\t').AppendLine(Enc(s.TargetName));
        }
        internal static void Read(string[] row)
        {
            if(row.Length<13 || row[11].Length>4096 || row[12].Length>4096) return;
            int[] a=new int[10];
            for(int i=1;i<10;++i) if(!int.TryParse(row[i],NumberStyles.Integer,CultureInfo.InvariantCulture,out a[i]))return;
            long cost;
            if(!long.TryParse(row[10],out cost) || cost<=0 || a[1]<0 || a[2]<0 || a[3]<0 || a[2]==a[3] ||
               a[4]<0 || a[4]>10000000 || (a[5]!=-1 && (a[5]<a[4] || a[5]>a[4]+8)) ||
               a[6]<-1 || a[6]>1 || a[7]<1 || a[7]>2 || a[8]<22 || a[8]>42 || (a[9]!=0 && a[9]!=1)) return;
            try {
                Records[a[1]]=new SnipeRecord{Studio=a[1],Target=a[2],Player=a[3],Booked=a[4],Activated=a[5],Outcome=a[6],
                    Tier=a[7],Suppression=a[8],Closed=a[9]==1,Fee=cost,PlayerName=Encoding.UTF8.GetString(Convert.FromBase64String(row[11])),
                    TargetName=Encoding.UTF8.GetString(Convert.FromBase64String(row[12]))};
            } catch(FormatException) { }
        }
    }
}