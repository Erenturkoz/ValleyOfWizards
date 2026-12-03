using System;
using System.Collections.Generic;
using BuyucuArena.Combat;

namespace BuyucuArena.Elements
{
    /// <summary>A periodic status hit credited to the status applier.</summary>
    public readonly struct PeriodicHit
    {
        public StatusKind Kind { get; }
        public int ApplierClientId { get; }
        public int Damage { get; }

        public PeriodicHit(StatusKind kind, int applierClientId, int damage)
        {
            Kind = kind;
            ApplierClientId = applierClientId;
            Damage = damage;
        }
    }

    /// <summary>Tracks refreshed statuses, periodic damage, and control immunity.</summary>
    public sealed class StatusSet
    {
        private struct Entry
        {
            public StatusRule Rule;
            public bool Active;
            public int Applier;
            public uint StartedAt;
            public uint EmittedPeriods;
        }

        private readonly Entry[] _entries = new Entry[5];
        private readonly uint _controlImmunityTicks;
        private bool _hasImmunity;
        private uint _immunityStartedAt;

        public StatusSet(IReadOnlyList<StatusRule> rules, uint controlImmunityTicks)
        {
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));
            _controlImmunityTicks = controlImmunityTicks;
            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                int index = IndexOf(rule.Kind);
                if (index >= 0 && rule.DurationTicks > 0 &&
                    rule.MoveMultiplier >= 0f && !float.IsInfinity(rule.MoveMultiplier))
                    _entries[index].Rule = rule;
            }
        }

        public StatusKind Active
        {
            get
            {
                StatusKind active = StatusKind.None;
                for (int i = 0; i < _entries.Length; i++)
                    if (_entries[i].Active)
                        active |= _entries[i].Rule.Kind;
                return active;
            }
        }

        public bool Has(StatusKind kind) => kind != StatusKind.None && (Active & kind) == kind;

        public bool IsControlLocked
        {
            get
            {
                for (int i = 0; i < _entries.Length; i++)
                    if (_entries[i].Active && _entries[i].Rule.LocksControl)
                        return true;
                return false;
            }
        }

        public float MoveMultiplier
        {
            get
            {
                float multiplier = 1f;
                for (int i = 0; i < _entries.Length; i++)
                    if (_entries[i].Active)
                        multiplier = Math.Min(multiplier, _entries[i].Rule.MoveMultiplier);
                return multiplier;
            }
        }

        public bool TryApply(StatusKind kind, int applierClientId, uint tick)
        {
            int index = IndexOf(kind);
            if (index < 0 || _entries[index].Rule.DurationTicks == 0)
                return false;

            // Expired locks must grant immunity even when Tick has not run yet.
            for (int i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];
                if (entry.Active && entry.Rule.LocksControl &&
                    unchecked(tick - entry.StartedAt) >= entry.Rule.DurationTicks)
                    End(i, unchecked(entry.StartedAt + entry.Rule.DurationTicks));
            }

            var rule = _entries[index].Rule;
            if (rule.LocksControl && _hasImmunity &&
                unchecked(tick - _immunityStartedAt) < _controlImmunityTicks)
                return false;

            _entries[index] = new Entry
            {
                Rule = rule, Active = true, Applier = applierClientId, StartedAt = tick
            };
            return true;
        }

        public void Remove(StatusKind kind, uint tick)
        {
            for (int i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];
                if (!entry.Active || (entry.Rule.Kind & kind) == 0)
                    continue;
                uint endedAt = unchecked(tick - entry.StartedAt) >= entry.Rule.DurationTicks
                    ? unchecked(entry.StartedAt + entry.Rule.DurationTicks) : tick;
                End(i, endedAt);
            }
        }

        public int ApplierOf(StatusKind kind)
        {
            int index = IndexOf(kind);
            return index >= 0 && _entries[index].Active
                ? _entries[index].Applier : HitInfo.NoAttacker;
        }

        public uint RemainingTicks(StatusKind kind, uint tick)
        {
            int index = IndexOf(kind);
            if (index < 0 || !_entries[index].Active)
                return 0;
            var entry = _entries[index];
            uint elapsed = unchecked(tick - entry.StartedAt);
            return elapsed >= entry.Rule.DurationTicks ? 0 : entry.Rule.DurationTicks - elapsed;
        }

        // Appends to the caller's list; reserve capacity for due hits to avoid list growth.
        public void Tick(uint tick, List<PeriodicHit> hitsOut)
        {
            if (hitsOut == null)
                throw new ArgumentNullException(nameof(hitsOut));
            for (int i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];
                if (!entry.Active)
                    continue;
                uint elapsed = unchecked(tick - entry.StartedAt);
                uint bounded = Math.Min(elapsed, entry.Rule.DurationTicks);
                if (entry.Rule.PeriodTicks > 0 && entry.Rule.PeriodicDamage > 0)
                {
                    uint due = bounded / entry.Rule.PeriodTicks;
                    while (entry.EmittedPeriods < due)
                    {
                        hitsOut.Add(new PeriodicHit(entry.Rule.Kind, entry.Applier,
                            entry.Rule.PeriodicDamage));
                        entry.EmittedPeriods++;
                    }
                }
                _entries[i] = entry;
                // Emit the final due hit before removing a status at its end tick.
                if (elapsed >= entry.Rule.DurationTicks)
                    End(i, unchecked(entry.StartedAt + entry.Rule.DurationTicks));
            }
        }

        private void End(int index, uint tick)
        {
            var entry = _entries[index];
            _entries[index].Active = false;
            if (!entry.Rule.LocksControl)
                return;
            if (!_hasImmunity || unchecked((int)(tick - _immunityStartedAt)) > 0)
                _immunityStartedAt = tick;
            _hasImmunity = true;
        }

        private static int IndexOf(StatusKind kind)
        {
            switch (kind)
            {
                case StatusKind.Burning: return 0;
                case StatusKind.Wet: return 1;
                case StatusKind.Chilled: return 2;
                case StatusKind.Frozen: return 3;
                case StatusKind.Stunned: return 4;
                default: return -1;
            }
        }
    }
}
