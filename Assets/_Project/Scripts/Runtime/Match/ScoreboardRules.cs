using System.Collections.Generic;

namespace BuyucuArena.Match
{
    /// <summary>Scoreboard ordering and labels. Plain C#, no Unity or network types.</summary>
    public static class ScoreboardRules
    {
        private static readonly List<PlayerTally> Tallies = new(8);
        private static readonly List<PlayerTally> Ranked = new(8);
        private static readonly List<ScoreEntry> Scratch = new(8);
        private static readonly int[] NoWinners = new int[0];

        /// <summary>
        /// Same order as the results screen (MatchRules.Rank): survivors by stocks, then kills; eliminated
        /// players after them; departed last. Damage and elimination time are not in a ScoreEntry, so exact
        /// ties keep client id order.
        /// </summary>
        public static void Order(List<ScoreEntry> rows)
        {
            if (rows.Count < 2) return;
            rows.Sort((a, b) => a.ClientId.CompareTo(b.ClientId));
            Tallies.Clear();
            for (int i = 0; i < rows.Count; i++)
                Tallies.Add(new PlayerTally
                {
                    ClientId = rows[i].ClientId, Stocks = rows[i].Stocks, Kills = rows[i].Kills,
                    Deaths = rows[i].Deaths, Left = rows[i].Left
                });
            MatchRules.Rank(Tallies, NoWinners, Ranked);
            Scratch.Clear();
            Scratch.AddRange(rows);
            rows.Clear();
            for (int i = 0; i < Ranked.Count; i++)
                for (int j = 0; j < Scratch.Count; j++)
                    if (Scratch[j].ClientId == Ranked[i].ClientId) { rows.Add(Scratch[j]); break; }
        }

        /// <summary>Cheap change detector over everything the HUD and table show; no allocation.</summary>
        public static int Signature(IReadOnlyList<ScoreEntry> rows)
        {
            int hash = rows.Count;
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                hash = hash * 31 + r.ClientId;
                hash = hash * 31 + r.Kills;
                hash = hash * 31 + r.Deaths;
                hash = hash * 31 + r.Stocks;
                hash = hash * 31 + r.Level;
                hash = hash * 31 + (r.Left ? 1 : 0);
            }
            return hash;
        }

        /// <summary>1-based place of <paramref name="clientId"/> in an already ordered list, or 0 when absent.</summary>
        public static int RankOf(IReadOnlyList<ScoreEntry> ordered, int clientId)
        {
            for (int i = 0; i < ordered.Count; i++)
                if (ordered[i].ClientId == clientId) return i + 1;
            return 0;
        }

        /// <summary>Place of <paramref name="clientId"/> in an unordered list (same order as <see cref="Order"/>); 0 when absent.</summary>
        public static int RankOfClient(IReadOnlyList<ScoreEntry> rows, int clientId)
        {
            var copy = new List<ScoreEntry>(rows.Count);
            for (int i = 0; i < rows.Count; i++) copy.Add(rows[i]);
            Order(copy);
            return RankOf(copy, clientId);
        }

        public static int KillsOf(IReadOnlyList<ScoreEntry> rows, int clientId)
        {
            for (int i = 0; i < rows.Count; i++)
                if (rows[i].ClientId == clientId) return rows[i].Kills;
            return 0;
        }

        /// <summary>"2/8", or a dash before the player has a row.</summary>
        public static string RankLabel(int rank, int total) => rank <= 0 || total <= 0 ? "-" : rank + "/" + total;

        /// <summary>Players still holding stocks and not departed.</summary>
        public static int AliveCount(IReadOnlyList<ScoreEntry> rows)
        {
            int alive = 0;
            for (int i = 0; i < rows.Count; i++)
                if (!rows[i].Eliminated && !rows[i].Left) alive++;
            return alive;
        }
    }
}
