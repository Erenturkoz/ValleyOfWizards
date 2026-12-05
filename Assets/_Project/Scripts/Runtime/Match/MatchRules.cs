using System.Collections.Generic;

namespace BuyucuArena.Match
{
    public static class MatchRules
    {
        public static bool ShouldEndEarly(int startedWithPlayers, int playersWithStocks) =>
            startedWithPlayers >= 2 && playersWithStocks <= 1;

        public static void DecideWinners(IReadOnlyList<PlayerTally> tallies, List<int> winnerIds)
        {
            winnerIds.Clear();
            bool hasSurvivor = false;
            foreach (var tally in tallies)
                if (!tally.Left && tally.Stocks > 0)
                    hasSurvivor = true;

            PlayerTally best = default;
            bool found = false;
            foreach (var tally in tallies)
            {
                if (tally.Left || (hasSurvivor && tally.Stocks <= 0))
                    continue;
                int comparison = !found ? 1 : hasSurvivor
                    ? CompareScore(tally, best)
                    : tally.EliminationOrder.CompareTo(best.EliminationOrder);
                if (comparison < 0)
                    continue;
                if (comparison > 0)
                {
                    winnerIds.Clear();
                    best = tally;
                    found = true;
                }
                winnerIds.Add(tally.ClientId);
            }
        }

        public static void Rank(IReadOnlyList<PlayerTally> tallies, IReadOnlyList<int> winnerIds, List<PlayerTally> ranked)
        {
            // Copy first so using the same List for input and output is also safe.
            var ordered = new List<PlayerTally>(tallies.Count);
            foreach (var tally in tallies)
            {
                int index = ordered.Count;
                // Stable insertion keeps input order for exact ties (at most eight players).
                while (index > 0 && CompareRank(tally, ordered[index - 1], winnerIds) < 0)
                    index--;
                ordered.Insert(index, tally);
            }
            ranked.Clear();
            ranked.AddRange(ordered);
        }

        // Positive means a is better; assists/deaths deliberately do not break ties.
        private static int CompareScore(PlayerTally a, PlayerTally b)
        {
            int result = a.Stocks.CompareTo(b.Stocks);
            if (result == 0) result = a.Kills.CompareTo(b.Kills);
            if (result == 0) result = a.DamageDealt.CompareTo(b.DamageDealt);
            return result;
        }

        private static int CompareRank(PlayerTally a, PlayerTally b, IReadOnlyList<int> winnerIds)
        {
            int groupA = Group(a, winnerIds);
            int groupB = Group(b, winnerIds);
            if (groupA != groupB)
                return groupA.CompareTo(groupB);
            return groupA <= 1 ? CompareScore(b, a) : b.EliminationOrder.CompareTo(a.EliminationOrder);
        }

        private static int Group(PlayerTally tally, IReadOnlyList<int> winnerIds)
        {
            if (tally.Left) return 3;
            foreach (int winnerId in winnerIds)
                if (tally.ClientId == winnerId)
                    return 0;
            return tally.Stocks > 0 ? 1 : 2;
        }
    }
}
