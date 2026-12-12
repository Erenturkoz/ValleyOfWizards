using BuyucuArena.Elements;

namespace BuyucuArena.Spells
{
    public readonly struct ResolvedSpell
    {
        public byte SpellId { get; }
        public SpellKind Kind { get; }
        public int Damage { get; }
        public int EnergyCost { get; }
        public float CooldownSeconds { get; }
        public float Speed { get; }
        public float Radius { get; }
        public float Range { get; }
        public float DelaySeconds { get; }
        public float KnockbackStrength { get; }
        public int ProjectileCount { get; }
        public float SpreadDegrees { get; }
        public ElementKind Element { get; }
        public StatusKind AppliesStatus { get; }
        public SpellTags Tags { get; }
        public ZoneDefinition LeavesZone { get; }

        public ResolvedSpell(byte spellId, SpellKind kind, int damage, float cooldownSeconds,
            float speed, float radius, float range, float delaySeconds, float knockbackStrength,
            int projectileCount, float spreadDegrees, ElementKind element, StatusKind appliesStatus,
            SpellTags tags, ZoneDefinition leavesZone, int energyCost)
        {
            SpellId = spellId;
            Kind = kind;
            Damage = damage;
            EnergyCost = energyCost;
            CooldownSeconds = cooldownSeconds;
            Speed = speed;
            Radius = radius;
            Range = range;
            DelaySeconds = delaySeconds;
            KnockbackStrength = knockbackStrength;
            ProjectileCount = projectileCount;
            SpreadDegrees = spreadDegrees;
            Element = element;
            AppliesStatus = appliesStatus;
            Tags = tags;
            LeavesZone = leavesZone;
        }
    }
}
