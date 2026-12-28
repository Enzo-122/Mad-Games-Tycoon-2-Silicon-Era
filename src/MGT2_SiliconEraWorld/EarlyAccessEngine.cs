using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal enum EarlyAccessPrice { Discount, Standard, Full }
    internal enum EarlyAccessStatus { Active, Graduated, Hit, Flop, Abandoned }

    internal sealed class EarlyAccessRecord
    {
        internal int GameId, Started, LastWeek, Closed, Weeks, UpdatedWeeks, Stalled, PeakStalled;
        internal int UnitPrice, ExpectedScore, LastUnits, BonusPercent, FirstMarketWeek = -1, LastMarketWeek = -1;
        internal long Units, Revenue, Refunds, OffsetRemaining;
        internal float LastProgress;
        internal string Name;
        internal EarlyAccessPrice Price;
        internal EarlyAccessStatus Status;
    }

    public static partial class EarlyAccessEngine
    {
        private const int SaleAccount = 3;
        private const int RefundAccount = 11;
        private const int AbandonAfter = 48;
        private const int CreditPenaltyWeeks = 96;
        private const int MaximumWeeklyUnits = 24000;
        private const int MaximumLifetimeUnits = 240000;
        private const int MaximumUnitPrice = 10000;
        private const float ProgressThreshold = 0.0001f;
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private static readonly int[] PricePercent = { 60, 80, 100 };
        private static readonly float[] PriceConversion = { 1.34f, 1f, 0.72f };
        private static readonly int[] WeeklyOffsetPercent = { 30, 24, 18, 12 };
        private static int _revision;
        private static bool _cancelInstalled;

        internal static int Revision { get { return _revision; } }
        internal static bool SalesAvailable { get { return SalesInstalled || SalesLink.Installed; } }

        internal static bool Enabled
        {
            get { return SiliconEraWorldPlugin.CfgEnableEarlyAccess != null && SiliconEraWorldPlugin.CfgEnableEarlyAccess.Value; }
        }

        internal static int UnlockYear
        {
            get
            {
                var config = SiliconEraWorldPlugin.CfgEarlyAccessStartYear;
                return config == null ? 2005 : Math.Max(1976, config.Value);
            }
        }

        internal static void Reset()
        {
            WorldState.EarlyAccess.Clear();
            WorldState.EarlyAccessRugpullUntil = 0;
            NativeWorldHubWindow.ResetEarlyAccessUi();
            _revision++;
        }

        internal static bool IsEligibleProgress(float progress)
        {
            return progress >= 35f && progress <= 85f;
        }

        private static bool IsSupportedProject(mainScript main, gameScript game)
        {
            return OptimizationEngine.IsPlayerProject(main, game) && !game.auftragsspiel && !game.typ_addon &&
                !game.typ_addonStandalone && !game.typ_mmoaddon && !game.freeware && game.gameTyp != 2;
        }

        internal static bool CanStart(mainScript main, taskGame task)
        {
            return Enabled && Commerce.CanAct(main) && main.year >= UnlockYear && _cancelInstalled &&
                SalesAvailable && IsCandidate(main, task);
        }

        internal static bool IsCandidate(mainScript main, taskGame task)
        {
            var game = task == null ? null : task.gS_;
            return main != null && game != null && game.mS_ == main && IsSupportedProject(main, game) &&
                game.inDevelopment && !game.isOnMarket && !game.pubAngebot && !game.schublade &&
                !WorldState.EarlyAccess.ContainsKey(game.myID) && IsEligibleProgress(task.GetProzent());
        }

        internal static List<taskGame> FindProjects(mainScript main)
        {
            var projects = new List<taskGame>();
            if (main == null || main.games_ == null || main.games_.arrayGamesScripts == null) return projects;
            foreach (taskGame task in UnityEngine.Object.FindObjectsOfType<taskGame>())
                if (task != null && task.gS_ != null && task.gS_.mS_ == main && IsSupportedProject(main, task.gS_))
                    projects.Add(task);
            projects.Sort(delegate(taskGame first, taskGame second) { return first.gS_.myID.CompareTo(second.gS_.myID); });
            return projects;
        }

        internal static int Quote(gameScript game, EarlyAccessPrice strategy)
        {
            int basePrice = (game.verkaufspreis != null && game.verkaufspreis.Length > 3 && game.verkaufspreis[3] > 0)
                ? Math.Min(MaximumUnitPrice, game.verkaufspreis[3]) : 39;
            return Math.Max(1, (basePrice * PricePercent[(int)strategy] + 50) / 100);
        }

        internal static string PriceLabel(EarlyAccessPrice strategy)
        {
            switch (strategy)
            {
                case EarlyAccessPrice.Discount: return Text("良心折价（6 折）", "Supporter discount (60%)");
                case EarlyAccessPrice.Standard: return Text("标准体验（8 折）", "Standard access (80%)");
                default: return Text("原价体验（100%）", "Full price (100%)");
            }
        }

        internal static bool Start(mainScript main, taskGame task, EarlyAccessPrice strategy)
        {
            if ((int)strategy < 0 || (int)strategy >= PricePercent.Length || !CanStart(main, task)) return false;

            gameScript game = task.gS_;
            int week = Commerce.Week(main);
            var record = new EarlyAccessRecord
            {
                GameId = game.myID,
                Name = game.GetNameSimple(),
                Price = strategy,
                Started = week,
                LastWeek = week,
                LastProgress = task.GetProzent(),
                UnitPrice = Quote(game, strategy),
                ExpectedScore = Mathf.Clamp(65 + main.GetStudioLevel(main.studioPoints) + (int)(Hype(game) / 10f), 65, 85)
            };
            WorldState.EarlyAccess.Add(record.GameId, record);
            _revision++;
            Commerce.Post(main, "ea.start", game, PricePercent[(int)strategy].ToString(Invariant) + "%", strategy == EarlyAccessPrice.Discount ? 3 : 0, 2);
            return true;
        }

        internal static int CreditWeeksRemaining(mainScript main)
        {
            return main == null ? 0 : Math.Max(0, WorldState.EarlyAccessRugpullUntil - Commerce.Week(main));
        }

        public static double CrowdfundingConversion(mainScript main)
        {
            if (!Commerce.CanAct(main)) return 1d;
            if (CreditWeeksRemaining(main) > 0) return .5d;
            return StudioReputationEngine.EaConversion(main);
        }

        internal static string ReviewContext(mainScript main, gameScript game, bool zh)
        {
            if (main == null || main.multiplayer || main.mpLobbyOpen) return "";
            var context = new List<string>();
            EarlyAccessRecord record;
            if (game != null && game.developerID == main.myID && WorldState.EarlyAccess.TryGetValue(game.myID, out record))
            {
                context.Add(string.Format(Invariant,
                    zh ? "本作开过抢先体验，售出 {0} 份，持续 {1} 周，其中 {2} 周有研发进展。连续停滞最长 {3} 周。"
                        : "This title ran Early Access for {1} weeks and sold {0} copies. Development advanced in {2} weeks and its longest stall lasted {3} weeks.",
                    record.Units, record.Weeks, record.UpdatedWeeks, record.PeakStalled));
                if (record.Status == EarlyAccessStatus.Abandoned)
                    context.Add(zh ? "工作室曾停止本作的抢先体验更新，平台启动了紧急退款。" : "The studio abandoned this title's Early Access updates and the storefront issued emergency refunds.");
            }
            if (game == null)
            {
                var latest = RecentRecords().Find(item => item.Status != EarlyAccessStatus.Active &&
                    item.Closed > 0 && Commerce.Week(main) - item.Closed <= CreditPenaltyWeeks);
                if (latest != null)
                {
                    string outcome = OutcomeClue(latest.Status, zh);
                    context.Add(string.Format(Invariant,
                        zh ? "最近结案的抢先体验为《{0}》：{1}。"
                            : "The last Early Access campaign to close was {0}: {1}.",
                        latest.Name, outcome));
                }
            }
            int creditWeeks = CreditWeeksRemaining(main);
            if (creditWeeks > 0)
                context.Add(string.Format(Invariant,
                    zh ? "工作室曾中止已收费的抢先体验更新。玩家仍在追问当时的承诺与退款，信用惩罚还剩 {0} 周。"
                        : "The studio previously abandoned a paid Early Access campaign. Buyers are still asking about its promises and refunds. Its credibility penalty has {0} weeks left.", creditWeeks));
            return string.Join(" ", context.ToArray());
        }

        private static string OutcomeClue(EarlyAccessStatus status, bool zh)
        {
            switch (status)
            {
                case EarlyAccessStatus.Hit: return zh ? "正式版口碑翻红" : "its 1.0 release won players over";
                case EarlyAccessStatus.Flop: return zh ? "正式版口碑翻车，引发退款" : "its 1.0 release disappointed players and prompted refunds";
                case EarlyAccessStatus.Abandoned: return zh ? "工作室中止更新并被要求退款" : "the studio abandoned updates and faced emergency refunds";
                default: return zh ? "按计划发布正式版" : "it graduated to 1.0";
            }
        }

        internal static void Tick(mainScript main)
        {
            if (!Commerce.CanAct(main) || main.games_ == null || main.games_.arrayGamesScripts == null) return;
            var active = new List<EarlyAccessRecord>();
            foreach (var record in WorldState.EarlyAccess.Values)
                if (record.Status == EarlyAccessStatus.Active) active.Add(record);
            if (active.Count == 0) return;

            int week = Commerce.Week(main);
            var projects = FindProjects(main);
            foreach (var record in active)
            {
                if (record.LastWeek >= week) continue;
                try
                {
                    gameScript game = FindGame(main, record.GameId);
                    if (game == null)
                    {
                        CloseAbandoned(main, null, record);
                        continue;
                    }
                    if (game.isOnMarket)
                    {
                        if (game.releaseDate <= 0) OnReleased(game);
                        continue;
                    }
                    taskGame task = projects.Find(item => item.gS_ == game);
                    TickProject(main, game, task, record, week);
                }
                catch (Exception ex) { Log("weekly settlement", ex); }
            }
        }

        private static void TickProject(mainScript main, gameScript game, taskGame task, EarlyAccessRecord record, int week)
        {
            float progress = task == null ? record.LastProgress : task.GetProzent();
            if (float.IsNaN(progress) || float.IsInfinity(progress) || progress < 0f) progress = record.LastProgress;
            bool advancing = progress - record.LastProgress > ProgressThreshold;
            record.LastWeek = week;
            record.Weeks++;
            record.LastProgress = progress;
            record.LastUnits = 0;
            if (advancing)
            {
                record.UpdatedWeeks++;
                record.Stalled = 0;
            }
            else
            {
                record.Stalled++;
                record.PeakStalled = Math.Max(record.PeakStalled, record.Stalled);
            }
            _revision++;

            if (record.Stalled >= AbandonAfter)
            {
                CloseAbandoned(main, game, record);
                return;
            }

            if (SalesAvailable && task != null && game.inDevelopment && !game.pubAngebot && !game.schublade)
            {
                float hype = Hype(game);
                float prestige = IpPrestige(main, game);
                int studio = main.GetStudioLevel(main.studioPoints);
                float credibility = (float)CrowdfundingConversion(main) * (1f + WorldState.PlayerSentiment / 250f);
                int units = WeeklyUnits(record, progress, hype, studio, prestige, credibility);
                CreditSale(main, record, units);

                if (advancing && record.Units > 0)
                {
                    float bugs = game.points_bugs;
                    if (bugs > 0f && !float.IsInfinity(bugs))
                        game.points_bugs = Mathf.Max(0f, bugs * (1f - (0.02f + Mathf.Min(.06f, record.Units / 150000f))));
                    int updateInterval = record.Price == EarlyAccessPrice.Discount ? 2 : 4;
                    if (record.UpdatedWeeks % updateInterval == 0)
                        ChangeSentiment(1);
                }
            }
            if (record.Price != EarlyAccessPrice.Discount && record.Stalled >= (record.Price == EarlyAccessPrice.Full ? 3 : 5))
            {
                int delta = record.Price == EarlyAccessPrice.Full ? -2 : -1;
                if (record.Stalled == (record.Price == EarlyAccessPrice.Full ? 3 : 5) || record.Stalled % 8 == 0)
                {
                    if (record.Price == EarlyAccessPrice.Full)
                    {
                        long availableRefund = record.Revenue / 20 - record.Refunds;
                        Refund(main, record, Math.Min(availableRefund, record.Revenue / 80));
                    }
                    Commerce.Post(main, "ea.stall", game, record.Stalled.ToString(Invariant), delta - 1, delta);
                }
                else ChangeSentiment(delta);
            }
        }

        internal static int WeeklyUnits(EarlyAccessRecord record, float progress, float hype, int studio, float prestige, float credibility)
        {
            if (record.Units >= MaximumLifetimeUnits || record.Stalled >= 12) return 0;
            float audience = 180f + hype * 18f + studio * 130f + prestige * 2.3f;
            float quality = 0.25f + progress * 0.0075f;
            float decay = 1f / (1f + Math.Max(0, record.Weeks - 1) * .17f);
            float stability = 1f / (1f + record.Stalled * .30f);
            float pricePressure = Math.Min(1f, 60f / Math.Max(1, record.UnitPrice));
            float expected = audience * quality * decay * stability * credibility * pricePressure * PriceConversion[(int)record.Price];
            return Mathf.Clamp(Mathf.FloorToInt(expected), 0, Math.Min(MaximumWeeklyUnits, MaximumLifetimeUnits - (int)record.Units));
        }

        private static void CreditSale(mainScript main, EarlyAccessRecord record, int units)
        {
            if (units <= 0) return;
            long revenue = (long)units * record.UnitPrice;
            if (main.money > long.MaxValue - revenue || main.finanzenMonat == null || main.finanzenJahr == null ||
                main.finanzenMonat.Length <= 50 || main.finanzenJahr.Length <= 50 ||
                main.finanzenMonat[50] > long.MaxValue - revenue || main.finanzenJahr[50] > long.MaxValue - revenue) return;
            record.LastUnits = units;
            record.Units += units;
            record.Revenue += revenue;
            main.Earn(revenue, SaleAccount);
        }

        internal static void OnReleased(gameScript game)
        {
            var main = game == null ? null : game.mS_;
            EarlyAccessRecord record;
            if (!Commerce.CanAct(main) || !game.isOnMarket || game.inDevelopment ||
                !IsSupportedProject(main, game) || !WorldState.EarlyAccess.TryGetValue(game.myID, out record) ||
                record.Status != EarlyAccessStatus.Active) return;

            record.Status = Graduation(record, game.reviewTotal);
            record.Closed = Commerce.Week(main);
            record.LastProgress = 100f;
            record.OffsetRemaining = record.Units * 70 / 100;
            _revision++;
            string score = game.reviewTotal.ToString(Invariant);
            switch (record.Status)
            {
                case EarlyAccessStatus.Hit:
                    record.BonusPercent = 10 + Mathf.Clamp((game.reviewTotal - 76) / 3, 0, 8);
                    game.AddHype(18f);
                    Commerce.Post(main, "ea.graduate.hit", game, score, 22, 12);
                    break;
                case EarlyAccessStatus.Flop:
                    Refund(main, record, record.Revenue * (record.Price == EarlyAccessPrice.Full ? 18 : 12) / 100);
                    Commerce.Post(main, "ea.graduate.flop", game, score, -18, -12);
                    break;
                default:
                    Commerce.Post(main, "ea.graduate", game, score, 3, 2);
                    break;
            }
        }

        internal static EarlyAccessStatus Graduation(EarlyAccessRecord record, int score)
        {
            bool sustained = record.UpdatedWeeks >= 2 && record.UpdatedWeeks * 3 >= record.Weeks * 2 &&
                record.PeakStalled <= 3;
            if (score < 65 || record.PeakStalled >= 8 ||
                (record.Price == EarlyAccessPrice.Full && record.UpdatedWeeks * 2 < record.Weeks && record.Weeks >= 6))
                return EarlyAccessStatus.Flop;
            if (sustained && (score >= 80 || (score >= 72 && score >= record.ExpectedScore + 8)))
                return EarlyAccessStatus.Hit;
            return EarlyAccessStatus.Graduated;
        }

        internal static bool CanAbandon(mainScript main)
        {
            return Commerce.CanAct(main) && _cancelInstalled;
        }

        internal static bool Abandon(mainScript main, int gameId)
        {
            EarlyAccessRecord record;
            if (!CanAbandon(main) || !WorldState.EarlyAccess.TryGetValue(gameId, out record) ||
                record.Status != EarlyAccessStatus.Active) return false;
            gameScript game = FindGame(main, gameId);
            if (game != null && game.isOnMarket) return false;

            taskGame task = FindProjects(main).Find(item => item.gS_ == game);
            if (task != null)
            {
                // Native cancellation clears the development room and removes the native project.
                task.Abbrechen();
                return record.Status == EarlyAccessStatus.Abandoned;
            }
            CloseAbandoned(main, game, record);
            return true;
        }

        private static void CloseAbandoned(mainScript main, gameScript game, EarlyAccessRecord record)
        {
            if (!Commerce.CanAct(main) || record.Status != EarlyAccessStatus.Active) return;

            record.Status = EarlyAccessStatus.Abandoned;
            record.Closed = Commerce.Week(main);
            WorldState.EarlyAccessRugpullUntil = Math.Max(WorldState.EarlyAccessRugpullUntil, record.Closed + CreditPenaltyWeeks);
            int refundPercent = 15 + 5 * (int)record.Price;
            long paid = Refund(main, record, record.Revenue * refundPercent / 100);
            int fans = main.genres_ == null ? 0 : Math.Max(0, main.genres_.GetAmountFans());
            int lostFans = Math.Min(fans, Mathf.Clamp(fans / 16 + (int)(record.Units / 8), 200, 30000));
            if (lostFans > 0) PatentAndIpEngine.SafeAddFans(main, -lostFans, -1);
            _revision++;
            string detail = "$" + paid.ToString("N0", Invariant);
            if (game != null) Commerce.Post(main, "ea.rugpull", game, detail, -35, -32);
            else Commerce.Post(main, "ea.rugpull", record.GameId, record.Name, detail, -35, -32);
        }

        private static long Refund(mainScript main, EarlyAccessRecord record, long requested)
        {
            long paid = Math.Max(0L, Math.Min(requested, main.money));
            if (paid == 0 || main.finanzenMonat == null || main.finanzenJahr == null ||
                main.finanzenMonat.Length <= 7 || main.finanzenJahr.Length <= 7 ||
                main.finanzenMonat[7] > long.MaxValue - paid || main.finanzenJahr[7] > long.MaxValue - paid) return 0L;
            main.Pay(paid, RefundAccount);
            record.Refunds += paid;
            return paid;
        }

        private static void ChangeSentiment(int delta)
        {
            WorldState.PlayerSentiment = OpinionEngine.ClampSentiment(WorldState.PlayerSentiment + delta);
            OpinionEngine.Touch();
        }

        internal static void Install(Harmony harmony)
        {
            try
            {
                var method = AccessTools.Method(typeof(taskGame), "Abbrechen", Type.EmptyTypes);
                if (method == null || method.ReturnType != typeof(void)) return;
                harmony.Patch(method, prefix: new HarmonyMethod(typeof(EarlyAccessEngine), "BeforeCancel"),
                    postfix: new HarmonyMethod(typeof(EarlyAccessEngine), "AfterCancel"));
                _cancelInstalled = true;
            }
            catch (Exception ex) { Log("cancel hook", ex); }
        }

        private static void BeforeCancel(taskGame __instance, out gameScript __state)
        {
            __state = null;
            if (__instance == null || WorldState.EarlyAccess.Count == 0) return;
            var game = __instance.gS_;
            if (game == null) game = FindGame(SiliconEraWorldPlugin.GetMainCached(), __instance.gameID);
            if (game != null && !game.isOnMarket && Commerce.CanAct(game.mS_)) __state = game;
        }

        private static void AfterCancel(gameScript __state)
        {
            try
            {
                EarlyAccessRecord record;
                if (__state != null && __state.gameObject.CompareTag("GameRemoved") &&
                    WorldState.EarlyAccess.TryGetValue(__state.myID, out record))
                    CloseAbandoned(__state.mS_, __state, record);
            }
            catch (Exception ex) { Log("cancel settlement", ex); }
        }

        internal static gameScript FindGame(mainScript main, int gameId)
        {
            if (main == null || main.games_ == null || main.games_.arrayGamesScripts == null) return null;
            foreach (gameScript game in main.games_.arrayGamesScripts)
                if (game != null && game.myID == gameId) return game;
            return null;
        }

        private static float IpPrestige(mainScript main, gameScript game)
        {
            gameScript ip = game.mainIP < 0 ? game : FindGame(main, game.mainIP);
            float prestige = ip == null ? 0f : ip.ipPunkte;
            return float.IsNaN(prestige) ? 0f : Mathf.Clamp(prestige, 0f, 1000f);
        }

        private static float Hype(gameScript game)
        {
            return float.IsNaN(game.hype) ? 0f : Mathf.Clamp(game.hype, 0f, 100f);
        }

        private static string Text(string zh, string en)
        {
            return OpinionEngine.CommunityCopy(zh, en);
        }

        private static void Log(string operation, Exception ex)
        {
            if (SiliconEraWorldPlugin.Log != null) SiliconEraWorldPlugin.Log.LogWarning("Early Access " + operation + ": " + ex.Message);
        }
    }
}









