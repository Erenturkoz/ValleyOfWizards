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

    /// <summary>
    /// Tracks refreshed statuses, periodic damage, and control immunity without per-tick allocations.
    /// Queries without a tick use the current tick last supplied to TryApply, Remove, or Tick.
    /// Supply ticks in chronological order; call Tick each simulation tick to emit periodic hits.
    /// </summary>
    public sealed class StatusSet
    {
        private struct Entry
        {
            public StatusRule Rule;
            public bool Active;
            public int Applier;
            public uint StartedAt;
            public uint RefreshedAt;
            public uint EmittedPeriods;
        }

        private readonly Entry[] _entries = new Entry[5];
        private readonly uint _controlImmunityTicks;
        private bool _hasImmunity;
        private uint _immunityStartedAt;
        private uint _currentTick;
        private bool _hasTick;

        public StatusSet(IReadOnlyList<StatusRule> rules, uint controlImmunityTicks)
        {
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));
            _controlImmunityTicks = controlImmunityTicks;
            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                int index = IndexOf(rule.Kind);
                if (index < 0 || rule.DurationTicks == 0 ||
                    !(rule.MoveMultiplier >= 0f) || float.IsInfinity(rule.MoveMultiplier) ||
                    _entries[index].Rule.DurationTicks != 0)
                    throw new ArgumentException("Status rules require unique single flag kinds, positive durations, and finite nonnegative movement multipliers.", nameof(rules));
                _entries[index].Rule = rule;
            }
        }

        public StatusKind Active
        {
            get
            {
                StatusKind active = StatusKind.None;
                for (int i = 0; i < _entries.Length; i++)
                    if (IsLive(_entries[i]))
                        active |= _entries[i].Rule.Kind;
                return active;
            }
        }

        /// <summary>Checks a single flag status kind at the current tick; invalid kinds return false.</summary>
        public bool Has(StatusKind kind) => IndexOf(kind) >= 0 && (Active & kind) == kind;

        public bool IsControlLocked
        {
            get
            {
                for (int i = 0; i < _entries.Length; i++)
                    if (IsLive(_entries[i]) && _entries[i].Rule.LocksControl)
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
                    if (IsLive(_entries[i]))
                        multiplier = Math.Min(multiplier, _entries[i].Rule.MoveMultiplier);
                return multiplier;
            }
        }

        /// <summary>Applies a single flag status kind. Active locks and immunity reject any new lock.</summary>
        /// <summary>
        /// True if a control-locking status could be applied at <paramref name="tick"/>: no lock is live
        /// and no immunity window is running. Does not change any state.
        /// </summary>
        public bool CanApplyLock(uint tick)
        {
            uint t = !_hasTick || unchecked((int)(tick - _currentTick)) > 0 ? tick : _currentTick;
            for (int i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];
                if (!entry.Active || !entry.Rule.LocksControl)
                    continue;
                if (unchecked(t - entry.RefreshedAt) < entry.Rule.DurationTicks)
                    return false;
                // Expired but not yet ticked: its immunity starts at its real end tick.
                uint endedAt = unchecked(entry.RefreshedAt + entry.Rule.DurationTicks);
                if (unchecked(t - endedAt) < _controlImmunityTicks)
                    return false;
            }
            return !(_hasImmunity && unchecked(t - _immunityStartedAt) < _controlImmunityTicks);
        }

        public bool TryApply(StatusKind kind, int applierClientId, uint tick)
        {
            tick = Advance(tick);
            int index = IndexOf(kind);
            if (index < 0 || _entries[index].Rule.DurationTicks == 0)
                return false;

            // Expired locks must grant immunity even when Tick has not run yet.
            for (int i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];
                if (entry.Active && entry.Rule.LocksControl &&
                    !IsLive(entry))
                    End(i, unchecked(entry.RefreshedAt + entry.Rule.DurationTicks));
            }

            var rule = _entries[index].Rule;
            if (rule.LocksControl && (IsControlLocked || (_hasImmunity &&
                unchecked(tick - _immunityStartedAt) < _controlImmunityTicks)))
                return false;

            var applied = _entries[index];
            if (!IsLive(applied))
            {
                applied.StartedAt = tick;
                applied.EmittedPeriods = 0;
            }
            applied.Active = true;
            applied.Applier = applierClientId;
            applied.RefreshedAt = tick;
            _entries[index] = applied;
            return true;
        }

        /// <summary>Removes a single flag or combined status flags, and advances the current tick.</summary>
        public void Remove(StatusKind kind, uint tick)
        {
            tick = Advance(tick);
            for (int i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];
                if (!entry.Active || (entry.Rule.Kind & kind) == 0)
                    continue;
                uint endedAt = !IsLive(entry)
                    ? unchecked(entry.RefreshedAt + entry.Rule.DurationTicks) : tick;
                End(i, endedAt);
            }
        }

        /// <summary>Returns the applier of a single flag status kind, or NoAttacker when absent.</summary>
        public int ApplierOf(StatusKind kind)
        {
            int index = IndexOf(kind);
            return index >= 0 && IsLive(_entries[index])
                ? _entries[index].Applier : HitInfo.NoAttacker;
        }

        /// <summary>Returns the remaining duration of a single flag status kind at the queried tick.</summary>
        public uint RemainingTicks(StatusKind kind, uint tick)
        {
            int index = IndexOf(kind);
            if (index < 0 || !_entries[index].Active)
                return 0;
            var entry = _entries[index];
            uint elapsed = unchecked(tick - entry.RefreshedAt);
            return elapsed >= entry.Rule.DurationTicks ? 0 : entry.Rule.DurationTicks - elapsed;
        }

        // Appends to the caller's list; reserve capacity for due hits to avoid list growth.
        public void Tick(uint tick, List<PeriodicHit> hitsOut)
        {
            if (hitsOut == null)
                throw new ArgumentNullException(nameof(hitsOut));
            tick = Advance(tick);
            for (int i = 0; i < _entries.Length; i++)
            {
                var entry = _entries[i];
                if (!entry.Active)
                    continue;
                uint elapsed = unchecked(tick - entry.RefreshedAt);
                uint end = unchecked(entry.RefreshedAt + entry.Rule.DurationTicks);
                uint bounded = unchecked((elapsed >= entry.Rule.DurationTicks ? end : tick) - entry.StartedAt);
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
                    End(i, end);
            }
        }

        // Time only moves forward: an older tick is clamped to the latest one seen, so a stray
        // out-of-order caller cannot make live entries look expired (or bypass the lock guard).
        private uint Advance(uint tick)
        {
            if (!_hasTick || unchecked((int)(tick - _currentTick)) > 0)
            {
                _currentTick = tick;
                _hasTick = true;
            }
            return _currentTick;
        }

        private bool IsLive(Entry entry) => entry.Active &&
            unchecked(_currentTick - entry.RefreshedAt) < entry.Rule.DurationTicks;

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
