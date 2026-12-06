using System;

namespace BuyucuArena.Progression
{
    public sealed class ProgressionRules
    {
        public const int MaxLevel = 20;
        public const int UltimateLevel = 15;
        public static readonly int[] SlotUnlockLevels = { 1, 1, 3, 7, 12 };
        private readonly int[] _xpToReach;
        private readonly LevelStats[] _stats;
        private readonly int[] _pickLevels;
        private readonly int _ultimateLevel;
        public ProgressionXp Xp { get; }
        public int PickCount => _pickLevels.Length;

        public ProgressionRules(int[] xpToReach, LevelStats[] stats, int[] pickLevels,
            int ultimateLevel, ProgressionXp xp)
        {
            if (xpToReach == null || xpToReach.Length != MaxLevel ||
                stats == null || stats.Length != MaxLevel)
                throw new ArgumentException("XP and stats tables must contain exactly twenty levels.");
            if (xpToReach[0] != 0)
                throw new ArgumentException("Level one must start at zero XP.", nameof(xpToReach));
            for (int i = 1; i < MaxLevel; i++)
                if (xpToReach[i] <= xpToReach[i - 1])
                    throw new ArgumentException("XP thresholds must strictly increase.", nameof(xpToReach));
            if (pickLevels == null || pickLevels.Length > 8)
                throw new ArgumentException("Pick levels must fit the sixteen-bit pick encoding.", nameof(pickLevels));
            for (int i = 0; i < pickLevels.Length; i++)
                if (pickLevels[i] < 1 || pickLevels[i] > MaxLevel ||
                    (i > 0 && pickLevels[i] <= pickLevels[i - 1]))
                    throw new ArgumentException("Pick levels must be ordered, unique levels from one to twenty.", nameof(pickLevels));
            if (ultimateLevel < 1 || ultimateLevel > MaxLevel)
                throw new ArgumentException("Ultimate level must be from one to twenty.", nameof(ultimateLevel));
            _xpToReach = (int[])xpToReach.Clone();
            _stats = (LevelStats[])stats.Clone();
            _pickLevels = (int[])pickLevels.Clone();
            _ultimateLevel = ultimateLevel;
            Xp = xp;
        }

        public int LevelForXp(int xp)
        {
            int level = 1;
            while (level < MaxLevel && xp >= _xpToReach[level]) level++;
            return level;
        }

        public int XpToReach(int level) => _xpToReach[ClampLevel(level) - 1];
        /// <summary>Half-up rounding in double with a small epsilon; at least 1 when the base is positive.</summary>
        public static int ScaleDamage(int baseDamage, float multiplier)
        {
            if (baseDamage <= 0) return 0;
            double scaled = baseDamage * (double)multiplier;
            return Math.Max(1, (int)Math.Floor(scaled + 0.5d + 1e-4d));
        }

        public LevelStats StatsFor(int powerLevel) => _stats[ClampLevel(powerLevel) - 1];
        public int PowerLevel(int level, int highestLevel) =>
            ClampLevel(Math.Max(level, highestLevel - Xp.PowerFloorGap));
        public float CatchUpMultiplier(int level, float averageLevel) =>
            Math.Max(1f, Math.Min(Xp.CatchUpMax, 1f + Xp.CatchUpPerLevel * (averageLevel - level)));
        public int KillXp(int killerLevel, int victimLevel) =>
            Xp.Kill + Math.Max(0, victimLevel - killerLevel) * Xp.BountyPerLevel;

        public int PicksUnlocked(int level)
        {
            int count = 0;
            while (count < _pickLevels.Length && level >= _pickLevels[count]) count++;
            return count;
        }

        public int PickLevel(int pickIndex) => _pickLevels[pickIndex];
        public bool HasUltimate(int level) => level >= _ultimateLevel;
        private static int ClampLevel(int level) => Math.Max(1, Math.Min(MaxLevel, level));
    }
}
