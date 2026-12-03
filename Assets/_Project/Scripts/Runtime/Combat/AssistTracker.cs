using System.Collections.Generic;

namespace BuyucuArena.Combat
{
    /// <summary>Credits unique recent contributors, excluding the killer and victim.</summary>
    public sealed class AssistTracker
    {
        private struct Contribution
        {
            public int ClientId;
            public uint Tick;
        }

        private readonly uint _windowTicks;
        private readonly Dictionary<int, List<Contribution>> _victims =
            new Dictionary<int, List<Contribution>>();
        private readonly List<int> _assists = new List<int>();

        public AssistTracker(uint windowTicks)
        {
            _windowTicks = windowTicks;
        }

        public void RecordDamage(int victim, int attacker, uint tick) => Record(victim, attacker, tick);

        public void RecordConsumedStatus(int victim, int applier, uint tick) => Record(victim, applier, tick);

        /// <summary>Returns a reusable list valid until the next call to this method.</summary>
        public IReadOnlyList<int> AssistsFor(int victim, int killer, uint tick)
        {
            _assists.Clear();
            if (!_victims.TryGetValue(victim, out var contributions))
                return _assists;
            for (int i = 0; i < contributions.Count; i++)
            {
                var contribution = contributions[i];
                if (contribution.ClientId != killer && contribution.ClientId != victim &&
                    contribution.ClientId >= 0 && unchecked(tick - contribution.Tick) <= _windowTicks)
                    _assists.Add(contribution.ClientId);
            }
            return _assists;
        }

        public void ClearVictim(int victim)
        {
            if (_victims.TryGetValue(victim, out var contributions))
                contributions.Clear();
        }

        private void Record(int victim, int clientId, uint tick)
        {
            if (victim < 0 || clientId < 0 || victim == clientId)
                return;
            if (!_victims.TryGetValue(victim, out var contributions))
            {
                contributions = new List<Contribution>();
                _victims.Add(victim, contributions);
            }
            for (int i = 0; i < contributions.Count; i++)
            {
                var contribution = contributions[i];
                if (contribution.ClientId != clientId)
                    continue;
                // Ignore older records for the same contributor, including across tick wrap.
                if (unchecked((int)(tick - contribution.Tick)) > 0)
                    contributions[i] = new Contribution { ClientId = clientId, Tick = tick };
                return;
            }
            contributions.Add(new Contribution { ClientId = clientId, Tick = tick });
        }
    }
}
