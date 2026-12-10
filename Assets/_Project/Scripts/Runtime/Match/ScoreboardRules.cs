using System.Collections.Generic;

namespace BuyucuArena.Match
{
    /// <summary>Scoreboard ordering and labels. Plain C#, no Unity or network types.</summary>
    public static class ScoreboardRules
    {
        /// <summary>Most kills first, then fewest deaths, then still-alive before out, then lowest client id.</summary>
        public static void Order(List<ScoreEntry> rows) => rows.Sort(Compare);

        public static int Compare(ScoreEntry a, ScoreEntry b)
        {
            int result = b.Kills.CompareTo(a.Kills);
            if (result == 0) result = a.Deaths.CompareTo(b.Deaths);
            if (result == 0) result = a.Eliminated.CompareTo(b.Eliminated);
            if (result == 0) result = a.ClientId.CompareTo(b.ClientId);
            return result;
        }

        /// <summary>1-based place of <paramref name="clientId"/> in an already ordered list, or 0 when absent.</summary>
        public static int RankOf(IReadOnlyList<ScoreEntry> ordered, int clientId)
        {
            for (int i = 0; i < ordered.Count; i++)
                if (ordered[i].ClientId == clientId) return i + 1;
            return 0;
        }

        /// <summary>Place of <paramref name="clientId"/> in an unordered list without sorting or allocating; 0 when absent.</summary>
        public static int RankOfClient(IReadOnlyList<ScoreEntry> rows, int clientId)
        {
            int self = -1;
            for (int i = 0; i < rows.Count; i++)
                if (rows[i].ClientId == clientId) { self = i; break; }
            if (self < 0) return 0;
            int rank = 1;
            for (int i = 0; i < rows.Count; i++)
                if (i != self && Compare(rows[i], rows[self]) < 0) rank++;
            return rank;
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
