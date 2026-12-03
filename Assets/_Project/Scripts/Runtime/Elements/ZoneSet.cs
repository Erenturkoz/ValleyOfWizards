using System;
using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.Elements
{
    /// <summary>Immutable public snapshot of a live zone.</summary>
    public readonly struct ZoneState
    {
        public int Id { get; }
        public byte Kind { get; }
        public Vector3 Center { get; }
        public float Radius { get; }
        public int Owner { get; }
        public uint EndsAtTick { get; }

        public ZoneState(int id, byte kind, Vector3 center, float radius, int owner, uint endsAtTick)
        {
            Id = id;
            Kind = kind;
            Center = center;
            Radius = radius;
            Owner = owner;
            EndsAtTick = endsAtTick;
        }
    }

    /// <summary>A zone pulse carrying its owner's damage and applied status.</summary>
    public readonly struct ZonePulse
    {
        public int ZoneId { get; }
        public Vector3 Center { get; }
        public float Radius { get; }
        public int Owner { get; }
        public int Damage { get; }
        public StatusKind AppliesStatus { get; }

        public ZonePulse(int zoneId, Vector3 center, float radius, int owner,
            int damage, StatusKind appliesStatus)
        {
            ZoneId = zoneId;
            Center = center;
            Radius = radius;
            Owner = owner;
            Damage = damage;
            AppliesStatus = appliesStatus;
        }
    }

    /// <summary>
    /// Tracks zone ownership, upgrades, planar queries, and timed pulses.
    /// Queries use the current tick last supplied to Add, Upgrade, or Tick, in chronological order.
    /// Call Tick each simulation tick to emit pulses and collect expired zone ids.
    /// </summary>
    public sealed class ZoneSet
    {
        private struct Entry
        {
            public ZoneState State;
            public ZoneRule Rule;
            public uint StartedAt;
            public uint EmittedPeriods;
        }

        private readonly ZoneRule[] _rules;
        private readonly List<Entry> _zones = new List<Entry>();
        private int _nextId = 1;
        private uint _currentTick;
        private bool _hasTick;

        public ZoneSet(IReadOnlyList<ZoneRule> rules)
        {
            if (rules == null)
                throw new ArgumentNullException(nameof(rules));
            _rules = new ZoneRule[rules.Count];
            for (int i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                if (rule.Kind == 0 || rule.DurationTicks == 0 ||
                    !IsFinite(rule.Radius) || rule.Radius <= 0f ||
                    (rule.AppliesStatus != StatusKind.None && !IsSingleStatus(rule.AppliesStatus)))
                    throw new ArgumentException("Zone rules require nonzero kinds, positive duration and finite positive radius, and a single flag applied status or None.", nameof(rules));
                for (int j = 0; j < i; j++)
                    if (_rules[j].Kind == rule.Kind)
                        throw new ArgumentException("Zone rule kinds must be unique.", nameof(rules));
                _rules[i] = rules[i];
            }
        }

        // Invalid or unknown kinds return -1 and leave the set unchanged.
        public int Add(byte kind, Vector3 center, int ownerClientId, uint tick)
        {
            tick = Advance(tick);
            if (!TryRule(kind, out var rule) || !IsFinite(center.x) ||
                !IsFinite(center.y) || !IsFinite(center.z) || _nextId == int.MaxValue)
                return -1;
            int id = _nextId++;
            _zones.Add(new Entry
            {
                State = new ZoneState(id, kind, center, rule.Radius, ownerClientId,
                    unchecked(tick + rule.DurationTicks)),
                Rule = rule,
                StartedAt = tick
            });
            return id;
        }

        public bool TryFindAt(Vector3 point, byte kind, out int zoneId)
        {
            // Keep insertion order when removing zones so reverse search finds the newest.
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var state = _zones[i].State;
                if (state.Kind != kind || !IsLive(_zones[i]))
                    continue;
                double x = (double)point.x - state.Center.x;
                double z = (double)point.z - state.Center.z;
                if (x * x + z * z <= (double)state.Radius * state.Radius)
                {
                    zoneId = state.Id;
                    return true;
                }
            }
            zoneId = -1;
            return false;
        }

        public void Upgrade(int zoneId, byte newKind, int newOwner, float radiusMultiplier, uint tick)
        {
            tick = Advance(tick);
            if (!TryRule(newKind, out var rule) || !IsFinite(radiusMultiplier) || radiusMultiplier <= 0f)
                return;
            for (int i = 0; i < _zones.Count; i++)
            {
                var state = _zones[i].State;
                if (state.Id != zoneId || !IsLive(_zones[i]))
                    continue;
                float radius = state.Radius * radiusMultiplier;
                if (!IsFinite(radius))
                    return;
                _zones[i] = new Entry
                {
                    State = new ZoneState(zoneId, newKind, state.Center, radius, newOwner,
                        unchecked(tick + rule.DurationTicks)),
                    Rule = rule,
                    StartedAt = tick
                };
                return;
            }
        }

        // Output lists are appended to; the caller reserves their capacity and clears them.
        public void Tick(uint tick, List<ZonePulse> pulsesOut, List<int> expiredOut)
        {
            if (pulsesOut == null)
                throw new ArgumentNullException(nameof(pulsesOut));
            if (expiredOut == null)
                throw new ArgumentNullException(nameof(expiredOut));
            tick = Advance(tick);
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var entry = _zones[i];
                uint elapsed = unchecked(tick - entry.StartedAt);
                uint bounded = Math.Min(elapsed, entry.Rule.DurationTicks);
                if (entry.Rule.PeriodTicks > 0)
                {
                    uint due = bounded / entry.Rule.PeriodTicks;
                    while (entry.EmittedPeriods < due)
                    {
                        var state = entry.State;
                        pulsesOut.Add(new ZonePulse(state.Id, state.Center, state.Radius,
                            state.Owner, Math.Max(0, entry.Rule.DamagePerHit), entry.Rule.AppliesStatus));
                        entry.EmittedPeriods++;
                    }
                }
                if (elapsed >= entry.Rule.DurationTicks)
                {
                    expiredOut.Add(entry.State.Id);
                    _zones.RemoveAt(i);
                }
                else
                {
                    _zones[i] = entry;
                }
            }
        }

        public bool TryGet(int zoneId, out ZoneState state)
        {
            for (int i = 0; i < _zones.Count; i++)
            {
                if (_zones[i].State.Id != zoneId || !IsLive(_zones[i]))
                    continue;
                state = _zones[i].State;
                return true;
            }
            state = default;
            return false;
        }

        private bool TryRule(byte kind, out ZoneRule rule)
        {
            for (int i = 0; i < _rules.Length; i++)
            {
                var candidate = _rules[i];
                if (kind != 0 && candidate.Kind == kind && candidate.DurationTicks > 0 &&
                    IsFinite(candidate.Radius) && candidate.Radius > 0f)
                {
                    rule = candidate;
                    return true;
                }
            }
            rule = default;
            return false;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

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

        private bool IsLive(Entry entry) =>
            unchecked(_currentTick - entry.StartedAt) < entry.Rule.DurationTicks;

        private static bool IsSingleStatus(StatusKind kind) => kind == StatusKind.Burning ||
            kind == StatusKind.Wet || kind == StatusKind.Chilled ||
            kind == StatusKind.Frozen || kind == StatusKind.Stunned;
    }
}
