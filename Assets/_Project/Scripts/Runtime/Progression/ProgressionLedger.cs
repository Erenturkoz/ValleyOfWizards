using System;
using System.Collections.Generic;

namespace BuyucuArena.Progression
{
    /// <summary>Match-owned progression. Death does not remove or suspend an entry.</summary>
    public sealed class ProgressionLedger
    {
        private sealed class Entry
        {
            public double Xp;
            public int Level = 1;
            public bool Eliminated;
            public SkillTreeState Tree;
            public readonly BuyucuArena.Spells.SkillCooldownState Cooldowns = new();
        }

        private readonly ProgressionRules _rules;
        private readonly Dictionary<int, Entry> _entries = new Dictionary<int, Entry>();
        public int HighestLevel { get; private set; } = 1;
        public float AverageLevel { get; private set; } = 1f;
        public event Action Changed;
        public ProgressionRules Rules => _rules;

        public ProgressionLedger(ProgressionRules rules)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public void Join(int id)
        {
            if (_entries.ContainsKey(id)) return;
            _entries.Add(id, new Entry());
            Recalculate();
            Changed?.Invoke();
        }

        public void Leave(int id)
        {
            if (!_entries.Remove(id)) return;
            Recalculate();
            Changed?.Invoke();
        }

        public void SetEliminated(int id)
        {
            if (!_entries.TryGetValue(id, out var entry) || entry.Eliminated) return;
            entry.Eliminated = true;
            Recalculate();
            Changed?.Invoke();
        }

        public bool Contains(int id) => _entries.ContainsKey(id);
        public int LevelOf(int id) => _entries.TryGetValue(id, out var entry) ? entry.Level : 1;
        public int XpOf(int id) => _entries.TryGetValue(id, out var entry) ? (int)entry.Xp : 0;
        public int PowerLevelOf(int id) => _rules.PowerLevel(LevelOf(id), HighestLevel);
        public SkillTreeState TreeOf(int id) => _entries.TryGetValue(id, out var entry) ? entry.Tree : default;
        public BuyucuArena.Spells.SkillCooldownState CooldownsOf(int id) =>
            _entries.TryGetValue(id, out var entry) ? entry.Cooldowns : null;
        public void SetTree(int id, SkillTreeState tree)
        {
            if (!_entries.TryGetValue(id, out var entry)) return;
            entry.Tree = tree;
            Changed?.Invoke();
        }
        public void Reset()
        {
            foreach (var entry in _entries.Values)
            {
                entry.Xp = 0; entry.Level = 1; entry.Tree = default;
                entry.Eliminated = false; entry.Cooldowns.Reset();
            }
            Recalculate();
            Changed?.Invoke();
        }

        public void AddXp(int id, float baseXp)
        {
            if (!(baseXp > 0f) || float.IsInfinity(baseXp) ||
                !_entries.TryGetValue(id, out var entry) || entry.Eliminated) return;
            double amount = (double)baseXp * _rules.CatchUpMultiplier(entry.Level, AverageLevel);
            if (!Add(entry, amount)) return;
            Recalculate();
            Changed?.Invoke();
        }

        public void AddFlatXp(int id, float xp)
        {
            if (!(xp > 0f) || float.IsInfinity(xp) ||
                !_entries.TryGetValue(id, out var entry) || entry.Eliminated) return;
            if (!Add(entry, xp)) return;
            Recalculate();
            Changed?.Invoke();
        }

        public void AddPassive(float seconds)
        {
            if (!(seconds > 0f) || float.IsInfinity(seconds)) return;
            double amount = (double)seconds * _rules.Xp.PassivePerSecond;
            if (!(amount > 0d)) return;
            bool changed = false;
            foreach (var pair in _entries)
                if (!pair.Value.Eliminated) changed |= Add(pair.Value, amount);
            if (!changed) return;
            Recalculate();
            Changed?.Invoke();
        }

        private bool Add(Entry entry, double amount)
        {
            int before = (int)entry.Xp;
            int levelBefore = entry.Level;
            entry.Xp = Math.Min(int.MaxValue, entry.Xp + amount);
            entry.Level = _rules.LevelForXp((int)entry.Xp);
            // Fractional growth alone is invisible: report only whole-XP or level changes.
            return (int)entry.Xp != before || entry.Level != levelBefore;
        }

        private void Recalculate()
        {
            int highest = 1;
            int count = 0;
            long sum = 0;
            foreach (var pair in _entries)
            {
                var entry = pair.Value;
                if (entry.Eliminated) continue;
                highest = Math.Max(highest, entry.Level);
                sum += entry.Level;
                count++;
            }
            HighestLevel = highest;
            AverageLevel = count == 0 ? 1f : (float)sum / count;
        }
    }
}
