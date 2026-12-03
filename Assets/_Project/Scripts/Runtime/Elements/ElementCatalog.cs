using System;
using System.Collections.Generic;
using BuyucuArena.Common;
using UnityEngine;

namespace BuyucuArena.Elements
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Element Catalog", fileName = "ElementCatalog")]
    public sealed class ElementCatalog : ScriptableObject
    {
        [SerializeField] private List<StatusDefinition> statuses = new List<StatusDefinition>();
        [SerializeField] private List<ReactionDefinition> reactions = new List<ReactionDefinition>();
        [SerializeField] private List<ZoneDefinition> zones = new List<ZoneDefinition>();
        [SerializeField] private float controlImmunitySeconds = 1f;

        private float _builtTickDelta;
        private bool _rulesBuilt;

        // Built rules are server-only. Clients must use the TryGet* definition lookups.
        public IReadOnlyList<StatusRule> StatusRules { get; private set; } = Array.Empty<StatusRule>();
        public IReadOnlyList<ReactionRule> ReactionRules { get; private set; } = Array.Empty<ReactionRule>();
        public IReadOnlyList<ZoneRule> ZoneRules { get; private set; } = Array.Empty<ZoneRule>();
        public float ControlImmunitySeconds => controlImmunitySeconds;

        public void SetStatuses(IEnumerable<StatusDefinition> statuses)
        {
            this.statuses = new List<StatusDefinition>(statuses ?? throw new ArgumentNullException(nameof(statuses)));
            _rulesBuilt = false;
        }

        public void SetReactions(IEnumerable<ReactionDefinition> reactions)
        {
            this.reactions = new List<ReactionDefinition>(reactions ?? throw new ArgumentNullException(nameof(reactions)));
            _rulesBuilt = false;
        }

        public void SetZones(IEnumerable<ZoneDefinition> zones)
        {
            this.zones = new List<ZoneDefinition>(zones ?? throw new ArgumentNullException(nameof(zones)));
            _rulesBuilt = false;
        }

        /// <summary>Builds server rules once for the current tick delta and catalog data.</summary>
        public void BuildRules(float tickDelta)
        {
            if (float.IsNaN(tickDelta) || float.IsInfinity(tickDelta) || tickDelta <= 0f)
                throw new ArgumentOutOfRangeException(nameof(tickDelta));
            if (_rulesBuilt && _builtTickDelta == tickDelta) return;

            var statusRules = new List<StatusRule>(statuses.Count);
            foreach (var definition in statuses)
            {
                if (definition == null)
                    continue;
                statusRules.Add(new StatusRule(definition.Kind,
                    Ticks(definition.DurationSeconds, tickDelta, definition),
                    definition.PeriodicDamage,
                    Ticks(definition.PeriodSeconds, tickDelta, definition),
                    definition.MoveMultiplier, definition.LocksControl));
            }

            var reactionRules = new List<ReactionRule>(reactions.Count);
            foreach (var definition in reactions)
            {
                if (definition == null)
                    continue;
                for (int i = 0; i < reactionRules.Count; i++)
                    if (reactionRules[i].Id == definition.Id)
                        throw new InvalidOperationException($"Duplicate reaction id {definition.Id} in {name} ({definition.name}).");
                reactionRules.Add(new ReactionRule(definition.Id, definition.Target,
                    definition.RequiredStatus, definition.RequiredZoneKind,
                    definition.TriggerElement, definition.RequiredTags,
                    definition.BonusDamage, definition.KnockbackStrength,
                    definition.ConsumesStatus, definition.ResultStatus,
                    definition.AreaRadius, definition.AreaDamage, definition.AreaStatus,
                    definition.ResultZoneKind, definition.ZoneRadiusMultiplier));
            }

            var zoneRules = new List<ZoneRule>(zones.Count);
            foreach (var definition in zones)
            {
                if (definition == null)
                    continue;
                zoneRules.Add(new ZoneRule(definition.Kind, definition.Radius,
                    Ticks(definition.DurationSeconds, tickDelta, definition),
                    definition.DamagePerHit,
                    Ticks(definition.PeriodSeconds, tickDelta, definition),
                    definition.AppliesStatus));
            }

            StatusRules = statusRules.AsReadOnly();
            ReactionRules = reactionRules.AsReadOnly();
            ZoneRules = zoneRules.AsReadOnly();
            _builtTickDelta = tickDelta;
            _rulesBuilt = true;
        }

        private static uint Ticks(float seconds, float tickDelta, UnityEngine.Object owner)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0f)
                throw new InvalidOperationException($"{owner.name}: duration must be a finite, non-negative number of seconds (got {seconds}).");
            return (uint)TickMath.SecondsToTicks(seconds, tickDelta);
        }

        // Assets survive play sessions without a domain reload; rebuild after edits.
        private void OnEnable() => _rulesBuilt = false;
        private void OnValidate() => _rulesBuilt = false;

        /// <summary>True if any status in the mask locks control (client-safe: reads definitions).</summary>
        public bool LocksControl(StatusKind mask)
        {
            foreach (var definition in statuses)
                if (definition != null && definition.LocksControl && (mask & definition.Kind) != 0)
                    return true;
            return false;
        }

        public bool TryGetStatus(StatusKind kind, out StatusDefinition definition)
        {
            foreach (var candidate in statuses)
            {
                if (candidate != null && candidate.Kind == kind)
                {
                    definition = candidate;
                    return true;
                }
            }
            definition = null;
            return false;
        }

        public bool TryGetReaction(byte id, out ReactionDefinition definition)
        {
            foreach (var candidate in reactions)
            {
                if (candidate != null && candidate.Id == id)
                {
                    definition = candidate;
                    return true;
                }
            }
            definition = null;
            return false;
        }

        public bool TryGetZone(byte kind, out ZoneDefinition definition)
        {
            foreach (var candidate in zones)
            {
                if (candidate != null && candidate.Kind == kind)
                {
                    definition = candidate;
                    return true;
                }
            }
            definition = null;
            return false;
        }
    }
}
