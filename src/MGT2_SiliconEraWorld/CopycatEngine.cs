using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal enum CopycatMode { Pixel, Homage }
    internal enum CopycatCase { Unreviewed, Clear, Claim, Trial, Settled, Won, Lost, Withdrawn }

    internal sealed class CopycatRecord
    {
        internal int GameId, SourceId, StudioId, SourceScore, Started, Released = -1;
        internal int DecisionWeek = -1, ReliefRate, Penalty;
        internal string GameName, SourceName, StudioName;
        internal CopycatMode Mode;
        internal CopycatCase Case;
        internal long Settlement;
    }

    internal static partial class CopycatEngine
    {
        internal static bool Enabled
        {
            get { return SiliconEraWorldPlugin.CfgEnableCopycat != null && SiliconEraWorldPlugin.CfgEnableCopycat.Value; }
        }

        internal static bool CanAct(mainScript main)
        {
            return Enabled && Commerce.CanAct(main);
        }

        internal static float WorkRate(CopycatMode mode) { return mode == CopycatMode.Pixel ? 2f : 1.65f; }

        internal static float ScaleWork(float input, CopycatMode mode)
        {
            if (float.IsNaN(input) || float.IsInfinity(input) || input <= 0f) return input;
            var result = input * WorkRate(mode);
            return float.IsInfinity(result) ? input : result;
        }

        internal static bool Surpasses(int score, int originalScore) { return score >= originalScore + 8; }

        private static int Draw(int id, int source, int salt, int modulus)
        {
            unchecked
            {
                uint seed = (uint)id * 0x9e3779b9u ^ (uint)source * 0x85ebca6bu ^ (uint)salt * 0xc2b2ae35u;
                seed ^= seed >> 16;
                seed *= 0x7feb352du;
                seed ^= seed >> 15;
                return (int)(seed % (uint)modulus);
            }
        }

        internal static int ReviewPenalty(CopycatMode mode, int id, int sourceId)
        {
            return mode == CopycatMode.Pixel ? 4 + Draw(id, sourceId, 1, 4) : 1 + Draw(id, sourceId, 1, 3);
        }

        internal static int ClaimOdds(CopycatMode mode, int size, long sales)
        {
            int popularity = sales >= 1000000 ? 18 : sales >= 200000 ? 12 : sales >= 30000 ? 6 : 0;
            int impact = Mathf.Clamp(size, 0, 3) * 5 + popularity;
            return mode == CopycatMode.Pixel ? 49 + impact : 9 + impact * 2 / 3;
        }

        internal static long SettlementCost(long revenue, int percent)
        {
            return (long)(Math.Max(0L, revenue) * (decimal)Mathf.Clamp(percent, 15, 30) / 100m);
        }

        internal static long TrialFee(CopycatRecord record)
        {
            return Math.Max(1000L, (long)(record.Settlement * .20m));
        }

        internal static gameScript Find(mainScript main, int id) { return CrossoverEngine.Find(main, id); }

        internal static publisherScript Studio(mainScript main, int id)
        {
            if (!main || main.arrayPublisherScripts == null) return null;
            foreach (publisherScript studio in main.arrayPublisherScripts)
                if (studio && studio.myID == id) return studio;
            return null;
        }

        internal static bool IsTarget(mainScript main, gameScript game, int minYear, int minScore, long minSales)
        {
            if (!main || !game || game.developerID < 0 || game.developerID == main.myID || game.ownerID == main.myID ||
                game.inDevelopment || game.releaseDate > 0 || game.date_year <= 0 || game.reviewTotal <= 0 ||
                (!game.isOnMarket && game.weeksOnMarket <= 0 && game.sellsTotal <= 0) ||
                game.typ_contractGame || game.auftragsspiel || game.typ_addon || game.typ_addonStandalone ||
                game.typ_mmoaddon || game.typ_bundle || game.typ_bundleAddon || game.typ_budget ||
                game.typ_goty || game.portID >= 0 || game.typ_remaster ||
                game.date_year < minYear || game.reviewTotal < minScore || game.sellsTotal < minSales)
                return false;
            publisherScript studio = Studio(main, game.developerID);
            return studio && !studio.isPlayer && !studio.IsMyTochterfirma();
        }

        internal static void OnTaskWork(taskGame task, ref float work, int kind)
        {
            if (!task || kind < 0 || kind > 5) return;
            gameScript game = task.gS_;
            if (!game) game = Find(SiliconEraWorldPlugin.GetMainCached(), task.gameID);
            if (!game || !game.inDevelopment || game.devPoints <= 0f || !Commerce.CanAct(game.mS_)) return;
            CopycatRecord copy;
            if (WorldState.Copycats.TryGetValue(game.myID, out copy) && copy.Released < 0)
                work = ScaleWork(work, copy.Mode);
        }

        internal static void OnReview(gameScript game, bool preview)
        {
            if (preview || !game || game.reviewTotal <= 0 || !Commerce.CanAct(game.mS_)) return;
            CopycatRecord copy;
            if (!WorldState.Copycats.TryGetValue(game.myID, out copy) || copy.Penalty != 0) return;
            int penalty = ReviewPenalty(copy.Mode, copy.GameId, copy.SourceId);
            game.reviewGameplay = Mathf.Max(1, game.reviewGameplay - penalty);
            game.reviewGrafik = Mathf.Max(1, game.reviewGrafik - penalty);
            game.reviewSound = Mathf.Max(1, game.reviewSound - penalty);
            game.reviewSteuerung = Mathf.Max(1, game.reviewSteuerung - penalty);
            game.reviewTotal = Mathf.Max(1, game.reviewTotal - penalty);
            copy.Penalty = penalty;
        }

        internal static void OnRelease(gameScript game)
        {
            if (!game || game.inDevelopment || !game.isOnMarket || !Commerce.CanAct(game.mS_)) return;
            CopycatRecord copy;
            if (!WorldState.Copycats.TryGetValue(game.myID, out copy) || copy.Released >= 0) return;
            mainScript main = game.mS_;
            OnReview(game, false);
            copy.Released = Commerce.Week(main);
            copy.DecisionWeek = copy.Released + 2 + Draw(copy.GameId, copy.SourceId, 3, 5);
            copy.GameName = game.GetNameSimple();
            bool pixel = copy.Mode == CopycatMode.Pixel;
            int hit = pixel ? 35 + Draw(copy.GameId, copy.SourceId, 5, 16) : 18 + Draw(copy.GameId, copy.SourceId, 5, 8);
            RivalProfile rival;
            if (!WorldState.Rivals.TryGetValue(copy.StudioId, out rival))
            {
                rival = new RivalProfile { PublisherId = copy.StudioId, Name = copy.StudioName, Archetype = RivalArchetype.BlockbusterTitan };
                WorldState.Rivals.Add(copy.StudioId, rival);
            }
            LivingWorldAndAiEngine.ShiftRelation(rival, -hit, rival.Agenda);
            if (Surpasses(game.reviewTotal, copy.SourceScore))
            {
                copy.ReliefRate = 12 + Draw(copy.GameId, copy.SourceId, 7, 7);
                Commerce.Post(main, "copycat.surpass", game, Origin(copy), 16, 8);
            }
            else
                Commerce.Post(main, "copycat.expose", game, Origin(copy), -(10 + Draw(copy.GameId, copy.SourceId, 9, 9)), -7);
        }

        private static string Origin(CopycatRecord copy)
        {
            return copy.SourceName + " (" + copy.StudioName + ")";
        }

        internal static float SalesMultiplier(gameScript game)
        {
            if (!game || !Commerce.CanAct(game.mS_)) return 1f;
            CopycatRecord copy;
            if (!WorldState.Copycats.TryGetValue(game.myID, out copy) || copy.Released < 0) return 1f;
            if (copy.Case == CopycatCase.Withdrawn) return 0f;
            int week = Commerce.Week(game.mS_);
            return week >= copy.Released && week <= copy.Released + 6 && game.weeksOnMarket <= 6 ? 1f + copy.ReliefRate / 100f : 1f;
        }

        private static int StudioSize(publisherScript studio)
        {
            if (!studio) return 0;
            if (studio.ownPlatform || studio.firmenwert >= 1000000000L) return 3;
            if (studio.firmenwert >= 100000000L || studio.stars >= 3.5f) return 2;
            return studio.firmenwert >= 10000000L || studio.stars >= 2f ? 1 : 0;
        }

        internal static void TickWeekly(mainScript main)
        {
            if (!Commerce.CanAct(main) || WorldState.Copycats.Count == 0) return;
            int week = Commerce.Week(main);
            foreach (CopycatRecord copy in WorldState.Copycats.Values)
            {
                if (copy.Released < 0 || copy.DecisionWeek > week ||
                    (copy.Case != CopycatCase.Unreviewed && copy.Case != CopycatCase.Claim && copy.Case != CopycatCase.Trial)) continue;
                gameScript game = Find(main, copy.GameId);
                if (copy.Case == CopycatCase.Unreviewed)
                {
                    int odds = ClaimOdds(copy.Mode, StudioSize(Studio(main, copy.StudioId)), game ? game.sellsTotal : 0);
                    if (!game || Draw(copy.GameId, copy.SourceId, 11, 100) >= odds)
                    {
                        copy.Case = CopycatCase.Clear;
                        continue;
                    }
                    int percent = copy.Mode == CopycatMode.Pixel
                        ? 21 + Draw(copy.GameId, copy.SourceId, 13, 10) : 15 + Draw(copy.GameId, copy.SourceId, 13, 8);
                    copy.Settlement = SettlementCost(game.umsatzTotal, percent);
                    copy.Case = CopycatCase.Claim;
                    copy.DecisionWeek = week + 6;
                    Commerce.Post(main, "copycat.claim", game, Origin(copy), -5, -6);
                }
                else if (copy.Case == CopycatCase.Claim) LoseCase(main, copy);
                else if (copy.Case == CopycatCase.Trial)
                {
                    int winOdds = copy.Mode == CopycatMode.Pixel ? 27 : 58;
                    if (Draw(copy.GameId, copy.SourceId, 17, 100) < winOdds)
                    {
                        copy.Case = CopycatCase.Won;
                        Commerce.Post(main, "copycat.win", copy.GameId, copy.GameName, Origin(copy), 6, 5);
                    }
                    else LoseCase(main, copy);
                }
            }
        }

        private static void LoseCase(mainScript main, CopycatRecord copy)
        {
            long damages = (long)Math.Min(long.MaxValue, copy.Settlement * 1.35m);
            if (damages > 0) main.Pay(damages, 12);
            copy.Case = CopycatCase.Lost;
            Commerce.Post(main, "copycat.lose", copy.GameId, copy.GameName, Origin(copy), -9, -9);
        }

        internal static bool Resolve(mainScript main, CopycatRecord copy, int choice, out string notice)
        {
            notice = Text("当前无法处理版权争议。", "This copyright claim is unavailable.");
            CopycatRecord current;
            if (!Commerce.CanAct(main) || copy == null || copy.Case != CopycatCase.Claim || choice < 0 || choice > 2 ||
                !WorldState.Copycats.TryGetValue(copy.GameId, out current) || !ReferenceEquals(current, copy)) return false;
            gameScript game = Find(main, copy.GameId);
            long amount = choice == 0 ? copy.Settlement : choice == 1 ? TrialFee(copy) : 0;
            if (amount > 0 && amount > main.money)
            {
                notice = Text("现金不足，请选择其他处置。", "Insufficient cash. Choose another response.");
                return false;
            }
            if (amount > 0) main.Pay(amount, 12);
            if (choice == 0)
            {
                copy.Case = CopycatCase.Settled;
                Commerce.Post(main, "copycat.settle", copy.GameId, copy.GameName, Origin(copy), 3, 4);
                notice = Text("已支付和解金，纠纷结束。", "Settlement paid. The dispute is closed.");
            }
            else if (choice == 1)
            {
                copy.Case = CopycatCase.Trial;
                copy.DecisionWeek = Commerce.Week(main) + 2 + Draw(copy.GameId, copy.SourceId, 19, 3);
                notice = Text("已委托法务，预计 2 至 4 周宣判。", "Counsel retained. Expect a ruling in two to four weeks.");
            }
            else
            {
                copy.Case = CopycatCase.Withdrawn;
                if (game)
                {
                    game.SetMyName(copy.GameName + Text("（撤回版）", " (Withdrawn Edition)"));
                    game.RemoveFromMarket();
                }
                Commerce.Post(main, "copycat.apology", copy.GameId, copy.GameName, Origin(copy), 2, -4);
                notice = Text("已公开致歉并更名下架。", "Public apology issued. The game was renamed and withdrawn.");
            }
            return true;
        }

        internal static string ReviewClue(gameScript game, bool en)
        {
            CopycatRecord copy;
            if (!game || !WorldState.Copycats.TryGetValue(game.myID, out copy)) return "";
            string mode = en ? copy.Mode == CopycatMode.Pixel ? "near-identical copy" : "design homage"
                             : copy.Mode == CopycatMode.Pixel ? "像素级抄袭" : "微创新借鉴";
            if (en)
                return "The press flagged this game as a " + mode + " of " + Origin(copy) +
                    ". Assess genuine innovations and any quality gains against that source.";
            return "媒体质疑本作高度雷同《" + Origin(copy) + "》，立项采用" + mode + "。请对照原作评价实际创新与品质改进。";
        }

        internal static string ContextClue(mainScript main, bool en)
        {
            if (!main) return "";
            CopycatRecord latest = null;
            int week = Commerce.Week(main);
            foreach (CopycatRecord copy in WorldState.Copycats.Values)
            {
                if (copy.Released < 0 || week - copy.Released > 24) continue;
                if (latest == null || copy.Released > latest.Released ||
                    (copy.Released == latest.Released && copy.GameId > latest.GameId)) latest = copy;
            }
            if (latest == null) return "";
            string progress = en ? "The press questioned the similarities." : "媒体质疑两作高度雷同。";
            if (latest.ReliefRate > 0) progress = en ? "Reviewers scored the new game at least eight points higher." : "新品反超原作至少八分，评价反转。";
            if (latest.Case == CopycatCase.Claim || latest.Case == CopycatCase.Trial)
                progress += en ? " A copyright dispute is pending." : " 版权纠纷尚未结束。";
            if (latest.Case == CopycatCase.Withdrawn)
                progress += en ? " The studio apologized and withdrew the title." : " 工作室已公开致歉并下架。";
            if (en) return latest.GameName + " drew from " + Origin(latest) + ". " + progress;
            return "《" + latest.GameName + "》拆解借鉴了《" + Origin(latest) + "》。" + progress;
        }

        internal static string Text(string zh, string en)
        {
            return OpinionEngine.CommunityCopy(zh, en);
        }

        private static string Encode(string value) { return Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? "")); }
        private static string Decode(string value) { return Encoding.UTF8.GetString(Convert.FromBase64String(value)); }

        internal static void Write(StringBuilder builder)
        {
            var ids = new List<int>(WorldState.Copycats.Keys);
            ids.Sort();
            foreach (int id in ids)
            {
                CopycatRecord r = WorldState.Copycats[id];
                builder.AppendFormat(CultureInfo.InvariantCulture,
                    "V2COPYCAT\t{0}\t{1}\t{2}\t{3}\t{4}\t{5}\t{6}\t{7}\t{8}\t{9}\t{10}\t{11}\t{12}\t{13}\t{14}",
                    r.GameId, r.SourceId, r.StudioId, r.SourceScore, r.Started, r.Released, r.DecisionWeek, (int)r.Mode,
                    (int)r.Case, r.ReliefRate, r.Penalty, r.Settlement, Encode(r.GameName), Encode(r.SourceName), Encode(r.StudioName)).AppendLine();
            }
        }

        internal static void Read(string[] p)
        {
            if (p.Length != 16) return;
            var r = new CopycatRecord();
            int mode, status;
            long settlement;
            if (!int.TryParse(p[1], out r.GameId) || !int.TryParse(p[2], out r.SourceId) || !int.TryParse(p[3], out r.StudioId) ||
                !int.TryParse(p[4], out r.SourceScore) || !int.TryParse(p[5], out r.Started) || !int.TryParse(p[6], out r.Released) ||
                !int.TryParse(p[7], out r.DecisionWeek) || !int.TryParse(p[8], out mode) || !int.TryParse(p[9], out status) ||
                !int.TryParse(p[10], out r.ReliefRate) || !int.TryParse(p[11], out r.Penalty) ||
                !long.TryParse(p[12], NumberStyles.Integer, CultureInfo.InvariantCulture, out settlement)) return;
            if (r.GameId < 0 || r.SourceId < 0 || r.StudioId < 0 || r.SourceScore < 1 || r.SourceScore > 100 ||
                r.Started < 0 || r.Released < -1 || r.DecisionWeek < -1 || mode < 0 || mode > (int)CopycatMode.Homage ||
                status < 0 || status > (int)CopycatCase.Withdrawn || r.Penalty < 0 || r.Penalty > 7 || settlement < 0 ||
                (r.ReliefRate != 0 && (r.ReliefRate < 12 || r.ReliefRate > 18))) return;
            try
            {
                r.GameName = Decode(p[13]);
                r.SourceName = Decode(p[14]);
                r.StudioName = Decode(p[15]);
            }
            catch (FormatException) { return; }
            r.Mode = (CopycatMode)mode;
            r.Case = (CopycatCase)status;
            r.Settlement = settlement;
            WorldState.Copycats[r.GameId] = r;
        }

        internal static void Reset()
        {
            WorldState.Copycats.Clear();
            ResetDesign();
            CopycatUi.Reset();
        }
    }
}
