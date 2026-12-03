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

        public IReadOnlyList<StatusRule> StatusRules { get; private set; } = Array.Empty<StatusRule>();
        public IReadOnlyList<ReactionRule> ReactionRules { get; private set; } = Array.Empty<ReactionRule>();
        public IReadOnlyList<ZoneRule> ZoneRules { get; private set; } = Array.Empty<ZoneRule>();
        public float ControlImmunitySeconds => controlImmunitySeconds;

        public void SetStatuses(IEnumerable<StatusDefinition> statuses)
        {
            this.statuses = new List<StatusDefinition>(statuses ?? throw new ArgumentNullException(nameof(statuses)));
        }

        public void SetReactions(IEnumerable<ReactionDefinition> reactions)
        {
            this.reactions = new List<ReactionDefinition>(reactions ?? throw new ArgumentNullException(nameof(reactions)));
        }

        public void SetZones(IEnumerable<ZoneDefinition> zones)
        {
            this.zones = new List<ZoneDefinition>(zones ?? throw new ArgumentNullException(nameof(zones)));
        }

        public void BuildRules(float tickDelta)
        {
            if (float.IsNaN(tickDelta) || float.IsInfinity(tickDelta) || tickDelta <= 0f)
                throw new ArgumentOutOfRangeException(nameof(tickDelta));

            var statusRules = new List<StatusRule>(statuses.Count);
            foreach (var definition in statuses)
            {
                if (definition == null)
                    continue;
                statusRules.Add(new StatusRule(definition.Kind,
                    (uint)TickMath.SecondsToTicks(definition.DurationSeconds, tickDelta),
                    definition.PeriodicDamage,
                    (uint)TickMath.SecondsToTicks(definition.PeriodSeconds, tickDelta),
                    definition.MoveMultiplier, definition.LocksControl));
            }

            var reactionRules = new List<ReactionRule>(reactions.Count);
            foreach (var definition in reactions)
            {
                if (definition == null)
                    continue;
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
                    (uint)TickMath.SecondsToTicks(definition.DurationSeconds, tickDelta),
                    definition.DamagePerHit,
                    (uint)TickMath.SecondsToTicks(definition.PeriodSeconds, tickDelta),
                    definition.AppliesStatus));
            }

            StatusRules = statusRules.AsReadOnly();
            ReactionRules = reactionRules.AsReadOnly();
            ZoneRules = zoneRules.AsReadOnly();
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
