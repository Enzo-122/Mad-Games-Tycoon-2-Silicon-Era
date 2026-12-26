using System;
using System.Reflection;

namespace Mgt2SiliconEraOps
{
    // The optional World bridge never owns money, campaigns or transactions.
    internal static class PlatformBridge
    {
        static readonly Type World = Type.GetType("Mgt2SiliconEraWorld.WorldContextBridge, MGT2_SiliconEraWorld", false);
        static readonly Action<mainScript, string, string, int, int> Notify =
            Bind<Action<mainScript, string, string, int, int>>("PublishPlatformOpinion");
        static readonly Action<mainScript, int, int> Fans = Bind<Action<mainScript, int, int>>("SafeAddFans");
        static readonly Func<mainScript, bool> Available = Bind<Func<mainScript, bool>>("CanOpenPlatform");
        static readonly Func<mainScript,double> Credit = Bind<Func<mainScript,double>>("CrowdfundingConversion");
        internal static double FundingConversion(mainScript main)
        {
            return Credit != null && main && SiliconEraOpsPlugin.CanMutate(main) ? Credit(main) : 1d;
        }
        static readonly Action CloseOther = Bind<Action>("ClosePlatformPeers");
        static T Bind<T>(string method) where T : class
        {
            MethodInfo mi = World == null ? null : World.GetMethod(method, BindingFlags.Static | BindingFlags.Public);
            return mi == null ? null : Delegate.CreateDelegate(typeof(T), mi, false) as T;
        }

        internal static int Week(mainScript main)
        {
            return main == null ? -1 : main.year * 48 + (main.month - 1) * 4 + Math.Max(0, Math.Min(4, main.week - 1));
        }
        internal static void Pulse(mainScript main, string action, string subject, int players, int investors)
        {
            if (Notify == null || !SiliconEraOpsPlugin.CanMutate(main)) return;
            try { Notify(main, action, subject, players, investors); }
            catch (Exception e) { SiliconEraOpsPlugin.Log.LogWarning("Community dispatch: " + e.Message); }
        }
        internal static void SafeAddFans(mainScript main, int count, int genre)
        {
            if (Fans != null && count > 0 && SiliconEraOpsPlugin.CanMutate(main)) Fans(main, count, genre);
        }
        public static void Open(int tab)
        {
            var main = SiliconEraOpsPlugin.GetMainCached();
            if (main == null || (Available != null && !Available(main))) return;
            if (CloseOther != null) CloseOther();
            NativeOpsHubWindow.Close();
            NativePlatformAndStreamWindow.Open(main, tab == 1 ? 1 : 0);
        }
        public static void Close()
        {
            NativePlatformAndStreamWindow.Close();
        }
        public static float SaleFactor(gameScript game)
        {
            if (game == null || !SiliconEraOpsPlugin.CanMutate(game.mS_) || !game.isOnMarket ||
                game.inDevelopment || game.developerID != game.mS_.myID) return 1f;
            return DigitalStorefront.SaleFactor(game) * CreatorEcosystem.SaleFactor(game);
        }
        internal static void Tick(mainScript main)
        {
            if (!SiliconEraOpsPlugin.CanMutate(main)) return;
            int week = Week(main);
            DigitalStorefront.Tick(main, week);
            CreatorEcosystem.Tick(main, week);
            NativePlatformAndStreamWindow.RefreshIfOpen();
        }
    }
}
