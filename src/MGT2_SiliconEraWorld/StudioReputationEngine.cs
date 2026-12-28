using System;
using System.Collections.Generic;
using UnityEngine;

namespace Mgt2SiliconEraWorld
{
    internal enum ReputationAxis { Craft, Fairness, Honor, Originality, Ethics, Community }

    internal sealed class ReputationMemory
    {
        internal int Week, Change;
        internal string Action, Subject;
    }

    internal static partial class StudioReputationEngine
    {
        internal const string DiscussionAction = "studio.reputation";
        internal const int MemoryLimit = 12;
        private const int MajorCooldown = 4;
        private const int LaunchWeeks = 4;
        private static readonly int[] Scores = { 50, 50, 50, 50, 50, 50 };
        private static readonly List<ReputationMemory> Memories = new List<ReputationMemory>();
        private static readonly Dictionary<int, Launch> Launches = new Dictionary<int, Launch>();
        private static int _lastTick = -1, _nextThread = -1, _lastThread = -1, _highStreak, _eaScar, _lastRoyalty = -1;
        private static int _storeWeek = -1, _storeRate, _storeStreak, _lastOpenLicense = -1;
        private static bool _pendingThread;

        private sealed class Launch
        {
            internal int Week, Conversion;
        }

        internal static bool Enabled
        {
            get
            {
                var config = SiliconEraWorldPlugin.CfgEnableStudioReputation;
                return config == null || config.Value;
            }
        }

        internal static int Score(ReputationAxis axis) { return Scores[(int)axis]; }

        internal static int Overall
        {
            get
            {
                int total = 0;
                foreach (int score in Scores) total += score;
                return (total + 3) / 6;
            }
        }

        internal static void Reset()
        {
            for (int i = 0; i < Scores.Length; i++) Scores[i] = 50;
            Memories.Clear();
            Launches.Clear();
            _lastTick = _nextThread = _lastThread = _lastRoyalty = _storeWeek = _lastOpenLicense = -1;
            _highStreak = _eaScar = _storeRate = _storeStreak = 0;
            _pendingThread = false;
        }

        internal static void Tick(mainScript main)
        {
            if (!Enabled || !OpinionEngine.CanWrite(main)) return;
            int now = Commerce.Week(main);
            if (now <= _lastTick) return;
            int decay = _lastTick < 0 ? 0 : now / 4 - _lastTick / 4;
            int scarDecay = _lastTick < 0 ? 0 : now / 8 - _lastTick / 8;
            _lastTick = now;
            if (_nextThread < 0) _nextThread = now + Interval(now);
            if (decay > 0)
            {
                for (int i = 0; i < Scores.Length; i++)
                    Scores[i] += Math.Sign(50 - Scores[i]) * Math.Min(Math.Abs(50 - Scores[i]), decay);
                _eaScar = Math.Max(0, _eaScar - scarDecay);
                OpinionEngine.Touch();
            }
            var expired = new List<int>();
            foreach (var pair in Launches)
                if (now - pair.Value.Week > LaunchWeeks) expired.Add(pair.Key);
            foreach (int id in expired) Launches.Remove(id);
            Publish(main);
        }

        private static int Interval(int week) { return 12 + week % 5; }

        internal static int WeeksToDiscussion(mainScript main)
        {
            int now = Commerce.Week(main);
            int date = _nextThread < 0 ? now + Interval(now) : _nextThread;
            if (_pendingThread)
                date = Math.Min(date, _lastThread < 0 ? now : _lastThread + MajorCooldown);
            return Math.Max(0, date - now);
        }

        internal static bool Publish(mainScript main)
        {
            if (!Enabled || !OpinionEngine.CanWrite(main) || WeeksToDiscussion(main) > 0) return false;
            int now = Commerce.Week(main);
            _pendingThread = false;
            _lastThread = now;
            _nextThread = now + Interval(now);
            OpinionEngine.ActionThread(main, DiscussionAction, main.GetCompanyName(), ThreadSnapshot(),
                -1, (Overall - 50) / 10, 550 + Math.Abs(Overall - 50) * 14);
            return true;
        }

        private static void Adjust(ReputationAxis axis, int change)
        {
            int i = (int)axis;
            if (StudioDifficulty.IsHardcore && change != 0)
                change = (int)Math.Round(change * (change < 0 ? 1.35d : .8d), MidpointRounding.AwayFromZero);
            Scores[i] = Mathf.Clamp(Scores[i] + change, 0, 100);
        }

        private static void Record(mainScript main, string action, string subject, int change, bool major)
        {
            Memories.Insert(0, new ReputationMemory
            {
                Week = Commerce.Week(main), Action = action, Subject = LimitSubject(subject), Change = Math.Sign(change)
            });
            if (Memories.Count > MemoryLimit) Memories.RemoveAt(MemoryLimit);
            _pendingThread |= major;
            OpinionEngine.Touch();
        }

        private static string LimitSubject(string value)
        {
            string clean = (value ?? "").Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ');
            return clean.Length <= 120 ? clean : clean.Substring(0, 120);
        }

        internal static void Observe(mainScript main, string action, string subject, int playerDelta)
        {
            if (!Enabled || !OpinionEngine.CanWrite(main)) return;
            switch (action)
            {
                case "ea.graduate.hit":
                    Adjust(ReputationAxis.Craft, 10);
                    Adjust(ReputationAxis.Community, 9);
                    _eaScar = Math.Max(0, _eaScar - 4);
                    Record(main, action, subject, 1, true);
                    break;
                case "ea.graduate":
                    Adjust(ReputationAxis.Craft, 4);
                    Adjust(ReputationAxis.Community, 3);
                    _eaScar = Math.Max(0, _eaScar - 2);
                    Record(main, action, subject, 1, true);
                    break;
                case "ea.graduate.flop":
                    Adjust(ReputationAxis.Craft, -7);
                    Adjust(ReputationAxis.Community, -6);
                    Record(main, action, subject, -1, true);
                    break;
                case "ea.rugpull":
                    Adjust(ReputationAxis.Craft, -16);
                    Adjust(ReputationAxis.Community, -18);
                    _eaScar = Math.Min(25, _eaScar + 19);
                    Record(main, action, subject, -1, true);
                    break;
                case "snipe.start":
                    Adjust(ReputationAxis.Honor, -12);
                    Record(main, action, subject, -1, true);
                    break;
                case "snipe.backfire":
                    Adjust(ReputationAxis.Honor, -5);
                    Adjust(ReputationAxis.Community, -4);
                    Record(main, action, subject, -1, false);
                    break;
                case "award.scandal":
                    Adjust(ReputationAxis.Honor, -17);
                    Adjust(ReputationAxis.Community, -7);
                    Record(main, action, subject, -1, true);
                    break;
                case "ip.cross":
                case "dlc.hit":
                    Adjust(ReputationAxis.Honor, 8);
                    Record(main, action, subject, 1, false);
                    break;
                case "copycat.borrow":
                    Adjust(ReputationAxis.Originality, -5);
                    Record(main, action, subject, -1, false);
                    break;
                case "copycat.expose":
                    Adjust(ReputationAxis.Originality, -12);
                    Adjust(ReputationAxis.Community, -5);
                    Record(main, action, subject, -1, true);
                    break;
                case "copycat.lose":
                case "copycat.settle":
                    Adjust(ReputationAxis.Originality, -11);
                    Adjust(ReputationAxis.Fairness, -4);
                    Record(main, action, subject, -1, true);
                    break;
                case "revive.hit":
                case "classic.done":
                    Adjust(ReputationAxis.Originality, 7);
                    Adjust(ReputationAxis.Community, 8);
                    Record(main, action, subject, 1, false);
                    break;
                case "classic.respond":
                    Adjust(ReputationAxis.Community, 4);
                    Record(main, action, subject, 1, false);
                    break;
                case "classic.missed":
                case "launch.backlash":
                    Adjust(ReputationAxis.Community, -5);
                    Record(main, action, subject, -1, false);
                    break;
                case "patent.open":
                    int patentWeek = Commerce.Week(main);
                    if (_lastOpenLicense >= 0 && patentWeek - _lastOpenLicense < 12) return;
                    _lastOpenLicense = patentWeek;
                    Adjust(ReputationAxis.Fairness, 5);
                    Record(main, action, subject, 1, false);
                    break;
                case "patent.won":
                case "patent.lost":
                    Adjust(ReputationAxis.Fairness, action == "patent.won" ? -8 : -10);
                    Record(main, action, subject, -1, false);
                    break;
                case "ai.controversy":
                    Adjust(ReputationAxis.Ethics, -13);
                    Adjust(ReputationAxis.Community, -4);
                    Record(main, action, subject, -1, true);
                    break;
                case "ai.ethics":
                    Adjust(ReputationAxis.Ethics, playerDelta >= 0 ? 4 : -5);
                    Record(main, action, subject, playerDelta, false);
                    break;
                case "ai.transparent":
                    int week = Commerce.Week(main);
                    if (_lastRoyalty >= 0 && week - _lastRoyalty < 12) return;
                    _lastRoyalty = week;
                    Adjust(ReputationAxis.Ethics, 5);
                    Record(main, action, subject, 1, false);
                    break;
            }
        }

        internal static void ObserveStoreCommission(mainScript main, string store, int rate)
        {
            if (!Enabled || !OpinionEngine.CanWrite(main) || (rate != 12 && rate != 20 && rate != 30)) return;
            int week = Commerce.Week(main);
            if (week <= _storeWeek) return;
            _storeStreak = week == _storeWeek + 1 && rate == _storeRate ? _storeStreak + 1 : 1;
            _storeWeek = week;
            _storeRate = rate;
            if (rate == 20 || _storeStreak % 12 != 4) return;
            bool open = rate == 12;
            Adjust(ReputationAxis.Fairness, open ? 6 : -7);
            Record(main, open ? "store.low" : "store.high", store, open ? 1 : -1, false);
        }

        internal static double EaConversion(mainScript main)
        {
            if (!Enabled || !OpinionEngine.CanWrite(main)) return 1d;
            double trust = (Score(ReputationAxis.Craft) + Score(ReputationAxis.Community) - 100) / 100d;
            return 1d + Math.Max(-.25d, Math.Min(.12d, trust * .12d - _eaScar / 100d));
        }

        internal static void OnReleased(gameScript game)
        {
            var main = game == null ? null : game.mS_;
            if (!Enabled || !OpinionEngine.CanWrite(main) || !OptimizationEngine.IsPlayerProject(main, game) ||
                !game.isOnMarket || game.inDevelopment || game.releaseDate > 0 || game.weeksOnMarket > 1 ||
                game.reviewTotal <= 0 || game.auftragsspiel || game.typ_addon || game.typ_mmoaddon ||
                game.typ_addonStandalone || Launches.ContainsKey(game.myID))
                return;
            int overall = Overall;
            int conversion = overall >= 55 ? Math.Min(6, (overall - 50) / 5) : overall <= 45 ? Math.Max(-8, (overall - 50) / 5) : 0;
            Launches.Add(game.myID, new Launch { Week = Commerce.Week(main), Conversion = conversion });
            int hype = overall >= 58 ? Math.Min(8, (overall - 50) / 3) : overall <= 42 ? Math.Min(5, (50 - overall) / 4) : 0;
            if (hype != 0) game.AddHype(hype);

            string name = game.GetNameSimple();
            int score = game.reviewTotal;
            if (score >= 85 || score < 60)
            {
                int change = score >= 90 ? 9 : score >= 85 ? 6 : -9;
                Adjust(ReputationAxis.Craft, change);
                _highStreak = score >= 90 ? _highStreak + 1 : 0;
                bool streak = _highStreak == 3;
                if (streak) _highStreak = 0;
                Record(main, streak ? "launch.streak" : (change > 0 ? "launch.quality" : "launch.poor"), name, change, streak);
            }
            else _highStreak = 0;

            OptimizationReport report;
            if (OptimizationEngine.State.Releases.TryGetValue(game.myID, out report) &&
                report.Good && report.Platforms.Exists(p => p.Depth != OptimizationDepth.None))
            {
                Adjust(ReputationAxis.Craft, 5);
                Record(main, "launch.polished", name, 1, false);
            }
            GameStoryRecord story;
            if (score >= 85 && !WorldState.Copycats.ContainsKey(game.myID) && game.portID < 0 &&
                !game.typ_remaster && !game.typ_nachfolger && !game.typ_spinoff &&
                WorldState.Stories.TryGetValue(game.myID, out story) && !story.IsPureGameplay && story.QualityBonus > 0f)
            {
                Adjust(ReputationAxis.Originality, 7);
                Record(main, "launch.original", name, 1, false);
            }
            if (AiEcosystemEngine.ArtisanCertified(game))
            {
                Adjust(ReputationAxis.Ethics, 7);
                Record(main, "launch.artisan", name, 1, false);
            }
        }

        internal static float SaleFactor(gameScript game)
        {
            if (!Enabled || game == null || !OpinionEngine.CanWrite(game.mS_) || game.weeksOnMarket > LaunchWeeks ||
                !OptimizationEngine.IsPlayerProject(game.mS_, game)) return 1f;
            Launch launch;
            return Launches.TryGetValue(game.myID, out launch) &&
                Commerce.Week(game.mS_) - launch.Week <= LaunchWeeks ? 1f + launch.Conversion / 100f : 1f;
        }
    }
}
