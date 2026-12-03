namespace BuyucuArena.Elements
{
    /// <summary>Immutable zone size, lifetime, and pulse effects.</summary>
    public readonly struct ZoneRule
    {
        public byte Kind { get; }
        public float Radius { get; }
        public uint DurationTicks { get; }
        public int DamagePerHit { get; }
        public uint PeriodTicks { get; }
        public StatusKind AppliesStatus { get; }

        public ZoneRule(byte kind, float radius, uint durationTicks, int damagePerHit,
            uint periodTicks, StatusKind appliesStatus)
        {
            Kind = kind;
            Radius = radius;
            DurationTicks = durationTicks;
            DamagePerHit = damagePerHit;
            PeriodTicks = periodTicks;
            AppliesStatus = appliesStatus;
        }
    }
}
