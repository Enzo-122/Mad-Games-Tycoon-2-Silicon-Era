using System;
using System.Reflection;
using HarmonyLib;
using MiyoStockMarket;

namespace Mgt2SiliconEraWorld
{
    internal static class LicensedReleaseBridge
    {
        private delegate bool Query(gameScript game, out int rootId, out int studioId, out long fee);
        private static Query _query;
        private static EventInfo _accepted, _released;
        [ThreadStatic] private static double _impulse;

        internal static void Install(Harmony h)
        {
            var type = AccessTools.TypeByName("Mgt2SiliconEraOps.LicensedIp");
            if (type == null) return;
            try
            {
                _query = (Query)Delegate.CreateDelegate(typeof(Query), type.GetMethod("TryGet"));
                _accepted = type.GetEvent("ProjectAuthorized");
                _released = type.GetEvent("ProjectReleased");
                _accepted.AddEventHandler(null, new Action<gameScript>(Accepted));
                _released.AddEventHandler(null, new Action<gameScript>(Released));
                var scope = AccessTools.TypeByName("Mgt2Industry.MarketSimulationPatch");
                var model = AccessTools.TypeByName("Mgt2Industry.MarketPriceModel");
                if (scope == null || model == null) return;
                var method = AccessTools.Method(scope,"SetWeeklyPrice",new[]{typeof(StockCompany),typeof(float)});
                var next = AccessTools.Method(model,"Next",new[]{typeof(int),typeof(int),typeof(int),typeof(int),
                    typeof(float),typeof(long),typeof(long),typeof(long),typeof(double),typeof(double)});
                if (next == null || method == null) return;
                h.Patch(next,new HarmonyMethod(typeof(LicensedReleaseBridge),"AddImpulse"));
                h.Patch(method,prefix: new HarmonyMethod(typeof(LicensedReleaseBridge),"EnterQuote"),
                    finalizer: new HarmonyMethod(typeof(LicensedReleaseBridge),"LeaveQuote"));
            }
            catch (Exception ex) { SiliconEraWorldPlugin.Log.LogWarning("Licensed project integration: " + ex.Message); }
        }

        internal static void Disconnect()
        {
            if (_accepted != null) _accepted.RemoveEventHandler(null,new Action<gameScript>(Accepted));
            if (_released != null) _released.RemoveEventHandler(null,new Action<gameScript>(Released));
            _accepted = _released = null;
            _query = null;
            _impulse = 0;
        }

        internal static bool IsLicensed(gameScript game)
        {
            int root, studio;
            long fee;
            return _query != null && game && game.typ_spinoff && _query(game,out root,out studio,out fee);
        }

        private static void Accepted(gameScript game)
        {
            if (!game || !SiliconEraWorldPlugin.CfgEnableLivingWorld.Value || !OpinionEngine.CanWrite(game.mS_)) return;
            OpinionEngine.Pulse(game.mS_,"license.start",game.script_mainIP ? game.script_mainIP.GetNameSimple() : game.GetNameSimple(),
                game.GetDeveloperName(),0,0);
        }

        private static void Released(gameScript game)
        {
            if (!game || !SiliconEraWorldPlugin.CfgEnableLivingWorld.Value || !OpinionEngine.CanWrite(game.mS_)) return;
            int reception = game.reviewTotal >= 80 ? 1 : game.reviewTotal < 60 ? -1 : 0;
            OpinionEngine.Pulse(game.mS_,reception > 0 ? "license.hit" : reception < 0 ? "license.miss" : "license.mixed",
                game.GetNameSimple(),game.reviewTotal.ToString(),reception * 3,reception * 2);
            AiReviewEngine.DispatchLaunchReview(game.mS_,game,false);
        }

        // Only the parent's weekly market simulation receives the transient signal. No quote is written here.
        private static void EnterQuote(StockCompany __0, out double __state)
        {
            __state = _impulse;
            _impulse = 0;
            if (__0 != null && __0.IsPlayer && __0.IsListed)
                _impulse = Momentum(SiliconEraWorldPlugin.GetMainCached());
            else if (__0 != null && __0.IsListed && __0.IsPublisher && CommercialSnipe.Records.Count != 0)
                _impulse = CommercialSnipe.StockPulse(SiliconEraWorldPlugin.GetMainCached(), __0.Script == null ? __0.ID : __0.Script.myID);
        }
        private static void AddImpulse(ref double __8) { __8 += _impulse; }
        private static void LeaveQuote(double __state) { _impulse = __state; }

        internal static double Momentum(mainScript main)
        {
            if (_query == null || !OpinionEngine.CanWrite(main) || !main.games_ || main.games_.arrayGamesScripts == null) return 0;
            double signal = 0;
            foreach (gameScript g in main.games_.arrayGamesScripts)
            {
                int root,studio;
                long fee;
                if (!g || !g.typ_spinoff || !g.isOnMarket || g.inDevelopment || g.releaseDate > 0 ||
                    g.reviewTotal <= 0 || g.weeksOnMarket > 4 || !_query(g,out root,out studio,out fee) || fee <= 0) continue;
                double quality = Math.Max(-1,Math.Min(1,(g.reviewTotal - 70) / 25.0));
                double returnRate = Math.Max(-1,Math.Min(1,g.tw_gewinnanteil / (double)fee - 1));
                double weight = (5 - Math.Max(1,g.weeksOnMarket)) / 4.0;
                signal += (quality * .16 + returnRate * .09) * weight;
            }
            return Math.Max(-.25,Math.Min(.25,signal));
        }

        internal static string[] Replies(string key, bool investor, bool zh, out int[] sentiments)
        {
            bool hit = key == "license.hit", miss = key == "license.miss", opening = key == "license.start";
            sentiments = new[] { hit ? 1 : miss ? -1 : 0, -1, 0, 1, -1, hit ? 1 : 0 };
            if (investor)
                return new[] {
                    opening ? (zh ? "母公司先掏研发费，我等首周报表。" : "The parent fronts development. Show me week one.")
                    : hit ? (zh ? "口碑起来了，七成分账有看头！" : "Great reviews. That 70% cut could finally pay off!")
                    : miss ? (zh ? "这分数，研发费怕是要打水漂。" : "With that score we may never recoup development.")
                    : (zh ? "分数不上不下，得看长尾。" : "Middle-of-the-road reviews. Watch the long tail."),
                    zh ? "别光说流水，先减掉立项的钱。" : "Subtract that budget before bragging about receipts.",
                    zh ? "子公司拿三成，下一款还能接吗？" : "The studio gets 30%. Will they take another one?",
                    zh ? "本传还能同步开发，档期没浪费。" : "The main series can keep moving. Good use of the calendar.",
                    zh ? "别让外传抢了正作的首发。" : "Don't cannibalize the main launch.",
                    zh ? "我先盯着接下来四周的分账。" : "Watching those revenue splits for the next four weeks." };
            return new[] {
                opening ? (zh ? "工作室换了，老主角还在吗？" : "New studio, same protagonist?")
                : hit ? (zh ? "本来只想试玩，结果天亮了。" : "I meant to try the intro. Then the sun came up.")
                : miss ? (zh ? "就贴个老名字也敢卖？别拿情怀圈钱！" : "A familiar logo isn't a game. Stop cashing in on nostalgia!")
                : (zh ? "单独玩还行，和原作一比就纠结了。" : "Fine on its own. Hard to love next to the original."),
                zh ? "千万别把系列的老味道丢了。" : "Don't lose what made this series special.",
                zh ? "先补原作还是直接玩外传？" : "Original first or straight into the spin-off?",
                zh ? "让新团队讲个支线故事，挺好。" : "Glad another team gets to tell a side story.",
                zh ? "别把本传的坑留给外传填。" : "Don't make me buy this for the main story's ending.",
                zh ? "系列老玩家来蹲一个对比帖。" : "Longtime fan here, waiting for a side-by-side." };
        }
    }
}