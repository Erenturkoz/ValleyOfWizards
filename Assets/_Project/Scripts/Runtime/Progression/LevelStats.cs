namespace BuyucuArena.Progression
{
    public readonly struct LevelStats
    {
        public float DamageMultiplier { get; }
        public int MaxHealth { get; }
        public float CooldownMultiplier { get; }
        public float ProjectileSpeedMultiplier { get; }

        public LevelStats(float damageMultiplier, int maxHealth, float cooldownMultiplier,
            float projectileSpeedMultiplier)
        {
            DamageMultiplier = damageMultiplier;
            MaxHealth = maxHealth;
            CooldownMultiplier = cooldownMultiplier;
            ProjectileSpeedMultiplier = projectileSpeedMultiplier;
        }
    }

    public readonly struct ProgressionXp
    {
        public float PerDamage { get; }
        public int Kill { get; }
        public int Assist { get; }
        public int Reaction { get; }
        public float PassivePerSecond { get; }
        public float CatchUpPerLevel { get; }
        public float CatchUpMax { get; }
        public int BountyPerLevel { get; }
        public int PowerFloorGap { get; }

        public ProgressionXp(float perDamage, int kill, int assist, int reaction,
            float passivePerSecond, float catchUpPerLevel, float catchUpMax,
            int bountyPerLevel, int powerFloorGap)
        {
            PerDamage = perDamage;
            Kill = kill;
            Assist = assist;
            Reaction = reaction;
            PassivePerSecond = passivePerSecond;
            CatchUpPerLevel = catchUpPerLevel;
            CatchUpMax = catchUpMax;
            BountyPerLevel = bountyPerLevel;
            PowerFloorGap = powerFloorGap;
        }
    }
}
