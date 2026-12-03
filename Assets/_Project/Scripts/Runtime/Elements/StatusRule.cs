namespace BuyucuArena.Elements
{
    /// <summary>Immutable status timing and effects in simulation ticks.</summary>
    public readonly struct StatusRule
    {
        public StatusKind Kind { get; }
        public uint DurationTicks { get; }
        public int PeriodicDamage { get; }
        public uint PeriodTicks { get; }
        public float MoveMultiplier { get; }
        public bool LocksControl { get; }

        public StatusRule(StatusKind kind, uint durationTicks, int periodicDamage,
            uint periodTicks, float moveMultiplier, bool locksControl)
        {
            Kind = kind;
            DurationTicks = durationTicks;
            PeriodicDamage = periodicDamage;
            PeriodTicks = periodTicks;
            MoveMultiplier = moveMultiplier;
            LocksControl = locksControl;
        }
    }
}
