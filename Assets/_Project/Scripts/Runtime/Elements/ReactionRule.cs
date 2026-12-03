namespace BuyucuArena.Elements
{
    /// <summary>Whether a reaction consumes a target status or transforms a zone.</summary>
    public enum ReactionTarget : byte
    {
        Status, Zone
    }

    /// <summary>Immutable reaction requirements and results, evaluated in catalog order.</summary>
    public readonly struct ReactionRule
    {
        public byte Id { get; }
        public ReactionTarget Target { get; }
        public StatusKind RequiredStatus { get; }
        public byte RequiredZoneKind { get; }
        public ElementKind TriggerElement { get; }
        public SpellTags RequiredTags { get; }
        public int BonusDamage { get; }
        public float KnockbackStrength { get; }
        public StatusKind ConsumesStatus { get; }
        public StatusKind ResultStatus { get; }
        public float AreaRadius { get; }
        public int AreaDamage { get; }
        public StatusKind AreaStatus { get; }
        public byte ResultZoneKind { get; }
        public float ZoneRadiusMultiplier { get; }

        public ReactionRule(byte id, ReactionTarget target, StatusKind requiredStatus,
            byte requiredZoneKind, ElementKind triggerElement, SpellTags requiredTags,
            int bonusDamage, float knockbackStrength, StatusKind consumesStatus,
            StatusKind resultStatus, float areaRadius, int areaDamage,
            StatusKind areaStatus, byte resultZoneKind, float zoneRadiusMultiplier)
        {
            Id = id;
            Target = target;
            RequiredStatus = requiredStatus;
            RequiredZoneKind = requiredZoneKind;
            TriggerElement = triggerElement;
            RequiredTags = requiredTags;
            BonusDamage = bonusDamage;
            KnockbackStrength = knockbackStrength;
            ConsumesStatus = consumesStatus;
            ResultStatus = resultStatus;
            AreaRadius = areaRadius;
            AreaDamage = areaDamage;
            AreaStatus = areaStatus;
            ResultZoneKind = resultZoneKind;
            ZoneRadiusMultiplier = zoneRadiusMultiplier;
        }
    }
}
