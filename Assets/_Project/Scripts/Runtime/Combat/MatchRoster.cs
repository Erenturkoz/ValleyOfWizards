using System.Collections.Generic;

namespace BuyucuArena.Combat
{
    /// <summary>Server-owned match state, independent of player object lifetimes.</summary>
    public sealed class MatchRoster
    {
        private readonly int _stocksPerPlayer;
        private readonly Dictionary<int, StockCounter> _stocks = new();
        private readonly Dictionary<int, int> _kills = new();
        private readonly Dictionary<int, int> _assists = new();

        public MatchRoster(int stocksPerPlayer) => _stocksPerPlayer = stocksPerPlayer;

        public void Join(int clientId)
        {
            if (_stocks.ContainsKey(clientId))
                return;
            _stocks.Add(clientId, new StockCounter(_stocksPerPlayer));
            _kills.Add(clientId, 0);
            _assists.Add(clientId, 0);
        }

        public void Leave(int clientId)
        {
            // Keep eliminated IDs for the rest of this match so Join cannot refill their stocks.
            if (IsEliminated(clientId))
                return;
            _stocks.Remove(clientId);
            _kills.Remove(clientId);
            _assists.Remove(clientId);
        }

        public int StocksOf(int clientId) => _stocks.TryGetValue(clientId, out var stocks) ? stocks.Remaining : 0;
        public bool LoseStock(int clientId) => _stocks.TryGetValue(clientId, out var stocks) && stocks.LoseStock();
        public bool IsEliminated(int clientId) => _stocks.TryGetValue(clientId, out var stocks) && stocks.IsEliminated;
        public int KillsOf(int clientId) => _kills.TryGetValue(clientId, out int kills) ? kills : 0;
        public int AssistsOf(int clientId) => _assists.TryGetValue(clientId, out int assists) ? assists : 0;

        public void RecordAssist(int assisterClientId, int victimClientId)
        {
            if (assisterClientId < 0 || assisterClientId == victimClientId ||
                !_assists.ContainsKey(assisterClientId) || !_stocks.ContainsKey(victimClientId))
                return;
            _assists[assisterClientId]++;
        }

        public void RecordKill(int killerClientId, int victimClientId)
        {
            if (killerClientId == HitInfo.NoAttacker || killerClientId == victimClientId ||
                !_kills.ContainsKey(killerClientId) || !_stocks.ContainsKey(victimClientId))
                return;
            _kills[killerClientId]++;
        }
    }
}
