using System.Collections.Generic;
using BuyucuArena.Match;

namespace BuyucuArena.Combat
{
    /// <summary>Server-owned match state, independent of player object lifetimes.</summary>
    public sealed class MatchRoster
    {
        private readonly int _stocksPerPlayer;
        private readonly List<int> _joinOrder = new();
        private readonly Dictionary<int, StockCounter> _stocks = new();
        private readonly Dictionary<int, int> _kills = new();
        private readonly Dictionary<int, int> _assists = new();
        private readonly Dictionary<int, int> _damage = new();
        private readonly Dictionary<int, int> _deaths = new();
        private readonly Dictionary<int, int> _eliminationOrders = new();
        private readonly HashSet<int> _left = new();
        private int _nextEliminationOrder;

        public int ParticipantCount => _stocks.Count;
        public int PlayersWithStocks
        {
            get
            {
                int count = 0;
                foreach (var stocks in _stocks.Values)
                    if (stocks.Remaining > 0)
                        count++;
                return count;
            }
        }

        public MatchRoster(int stocksPerPlayer) => _stocksPerPlayer = stocksPerPlayer;

        public void Join(int clientId)
        {
            if (_stocks.ContainsKey(clientId))
                return;
            _stocks.Add(clientId, new StockCounter(_stocksPerPlayer));
            _joinOrder.Add(clientId);
            _kills.Add(clientId, 0);
            _assists.Add(clientId, 0);
            _damage.Add(clientId, 0);
            _deaths.Add(clientId, 0);
            _eliminationOrders.Add(clientId, 0);
        }

        public void Leave(int clientId)
        {
            // Keep eliminated IDs for the rest of this match so Join cannot refill their stocks.
            if (IsEliminated(clientId))
                return;
            _stocks.Remove(clientId);
            _joinOrder.Remove(clientId);
            _kills.Remove(clientId);
            _assists.Remove(clientId);
            _damage.Remove(clientId);
            _deaths.Remove(clientId);
            _eliminationOrders.Remove(clientId);
            _left.Remove(clientId);
        }

        public int StocksOf(int clientId) => _stocks.TryGetValue(clientId, out var stocks) ? stocks.Remaining : 0;
        public bool LoseStock(int clientId)
        {
            if (!_stocks.TryGetValue(clientId, out var stocks) || stocks.IsEliminated)
                return false;
            _deaths[clientId]++;
            bool eliminated = stocks.LoseStock();
            if (eliminated)
                _eliminationOrders[clientId] = ++_nextEliminationOrder;
            return eliminated;
        }
        public bool IsEliminated(int clientId) => _stocks.TryGetValue(clientId, out var stocks) && stocks.IsEliminated;
        public int KillsOf(int clientId) => _kills.TryGetValue(clientId, out int kills) ? kills : 0;
        public int AssistsOf(int clientId) => _assists.TryGetValue(clientId, out int assists) ? assists : 0;
        public int DamageOf(int clientId) => _damage.TryGetValue(clientId, out int damage) ? damage : 0;
        public int DeathsOf(int clientId) => _deaths.TryGetValue(clientId, out int deaths) ? deaths : 0;

        /// <summary>Call with actual health lost by a player victim, excluding dummy damage.</summary>
        public void RecordDamage(int attackerClientId, int amount)
        {
            if (attackerClientId < 0 || amount <= 0 || !_damage.ContainsKey(attackerClientId))
                return;
            _damage[attackerClientId] += amount;
        }

        public void Forfeit(int clientId)
        {
            if (!_stocks.ContainsKey(clientId) || !_left.Add(clientId))
                return;
            _stocks[clientId] = new StockCounter(0);
            // Departure is its own ordered event, even if this player was already eliminated.
            _eliminationOrders[clientId] = ++_nextEliminationOrder;
        }

        public void Snapshot(List<PlayerTally> into)
        {
            into.Clear();
            foreach (int id in _joinOrder)
            {
                into.Add(new PlayerTally
                {
                    ClientId = id,
                    Stocks = _stocks[id].Remaining,
                    Kills = _kills[id],
                    Assists = _assists[id],
                    Deaths = _deaths[id],
                    DamageDealt = _damage[id],
                    EliminationOrder = _eliminationOrders[id],
                    Left = _left.Contains(id)
                });
            }
        }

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
