using System;
using System.Collections.Generic;

namespace Mgt2SiliconEraOps
{
    internal static partial class SubsidiaryOpsEngine
    {
        private sealed class WeeklyGames
        {
            internal readonly CandidatePool Patches = new CandidatePool(PatchScore);
            internal readonly CandidatePool Ips = new CandidatePool(IpScore);
            internal readonly HashSet<int> InDevelopment = new HashSet<int>();

            internal WeeklyGames(gameScript[] games, int playerId)
            {
                var seen = new HashSet<gameScript>();
                for (int i = 0; i < games.Length; i++)
                {
                    gameScript game = games[i];
                    if (!game || !seen.Add(game)) continue;
                    if (game.inDevelopment)
                    {
                        if (!game.isOnMarket) InDevelopment.Add(game.developerID);
                        continue;
                    }
                    if (game.typ_contractGame) continue;

                    if (game.isOnMarket && game.weeksOnMarket >= 4)
                        Patches.Index(game, i, game.developerID, game.ownerID == playerId || game.developerID == playerId);
                    if (IsRootIpGame(game))
                        Ips.Index(game, i, game.ownerID, game.ownerID == playerId);
                }
            }
        }

        private sealed class Candidate
        {
            internal readonly gameScript Game;
            internal readonly int Index;
            internal readonly bool Shared;
            internal float BaseScore, PreferredScore;

            internal Candidate(gameScript game, int index, bool shared)
            {
                Game = game;
                Index = index;
                Shared = shared;
            }

            internal float GetScore(int genre)
            {
                return Game.maingenre == genre ? PreferredScore : BaseScore;
            }
        }

        private sealed class CandidatePool
        {
            private readonly Func<gameScript, bool, float> score;
            private readonly SortedSet<Candidate> shared = new SortedSet<Candidate>(
                Comparer<Candidate>.Create((a, b) => Compare(a, b, a.BaseScore, b.BaseScore)));
            private readonly Dictionary<int, SortedSet<Candidate>> genres = new Dictionary<int, SortedSet<Candidate>>();
            private readonly Dictionary<int, List<Candidate>> studios = new Dictionary<int, List<Candidate>>();

            internal CandidatePool(Func<gameScript, bool, float> calculateScore)
            {
                score = calculateScore;
            }

            private static int Compare(Candidate a, Candidate b, float aScore, float bScore)
            {
                int order = bScore.CompareTo(aScore);
                return order == 0 ? a.Index.CompareTo(b.Index) : order;
            }

            internal void Index(gameScript game, int index, int studio, bool availableToAll)
            {
                var candidate = new Candidate(game, index, availableToAll);
                if (availableToAll)
                {
                    AddShared(candidate);
                    return;
                }
                List<Candidate> bucket;
                if (!studios.TryGetValue(studio, out bucket))
                    studios.Add(studio, bucket = new List<Candidate>());
                bucket.Add(candidate);
            }

            internal void RemoveShared(Candidate candidate)
            {
                if (candidate == null || !candidate.Shared) return;
                shared.Remove(candidate);
                genres[candidate.Game.maingenre].Remove(candidate);
            }

            internal void AddShared(Candidate candidate)
            {
                if (candidate == null || !candidate.Shared) return;
                candidate.BaseScore = score(candidate.Game, false);
                candidate.PreferredScore = score(candidate.Game, true);
                int genre = candidate.Game.maingenre;
                SortedSet<Candidate> bucket;
                if (!genres.TryGetValue(genre, out bucket))
                {
                    bucket = new SortedSet<Candidate>(Comparer<Candidate>.Create(
                        (a, b) => Compare(a, b, a.PreferredScore, b.PreferredScore)));
                    genres.Add(genre, bucket);
                }
                if (candidate.BaseScore > -1f) shared.Add(candidate);
                if (candidate.PreferredScore > -1f) bucket.Add(candidate);
            }

            internal Candidate Best(int studio, int genre)
            {
                Candidate best = shared.Min;
                SortedSet<Candidate> preferred;
                if (genres.TryGetValue(genre, out preferred) && preferred.Count > 0)
                    best = Better(best, preferred.Min, genre);

                List<Candidate> locals;
                if (studios.TryGetValue(studio, out locals))
                    foreach (Candidate candidate in locals)
                    {
                        candidate.BaseScore = score(candidate.Game, false);
                        candidate.PreferredScore = score(candidate.Game, true);
                        if (candidate.GetScore(genre) > -1f) best = Better(best, candidate, genre);
                    }
                return best;
            }

            private static Candidate Better(Candidate best, Candidate candidate, int genre)
            {
                return best == null || Compare(candidate, best, candidate.GetScore(genre), best.GetScore(genre)) < 0
                    ? candidate : best;
            }
        }

        private static float PatchScore(gameScript game, bool preferredGenre)
        {
            float bugs = game.points_bugs + game.points_bugsInvis;
            bool needsUpdates = game.amountUpdates < 12;
            if (bugs < 1f && !needsUpdates) return -1f;
            float score = bugs * 5f + (needsUpdates ? (12 - game.amountUpdates) * 2.5f : 0f);
            if (preferredGenre) score += 15f;
            if (game.hype < 50f) score += (50f - game.hype) * 0.25f;
            return score;
        }

        private static float IpScore(gameScript game, bool preferredGenre)
        {
            if (game.ipPunkte >= 960f) return -1f;
            float score = 500f - Math.Abs(game.ipPunkte - 450f);
            if (preferredGenre) score += 250f;
            if (game.sellsTotal > 0) score += 100f;
            return score;
        }
    }
}
