using System;
using UnityEngine;

namespace BuyucuArena.Progression
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Progression Settings", fileName = "ProgressionSettings")]
    public sealed class ProgressionSettings : ScriptableObject
    {
        public int[] XpToReach = { 0, 40, 100, 200, 330, 490, 680, 900, 1150, 1450 };
        public float[] DamageMultipliers = { 0.5f, 0.6f, 1f, 1.04f, 1.08f, 1.12f, 1.16f, 1.22f, 1.26f, 1.30f };
        public int[] MaxHealth = { 150, 150, 150, 155, 160, 165, 170, 180, 185, 190 };
        public float[] CooldownMultipliers = { 1f, 1f, 1f, 1f, 1f, 0.97f, 0.95f, 0.80f, 0.78f, 0.75f };
        public float[] ProjectileSpeedMultipliers = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.15f, 1.15f, 1.20f };
        public int[] PickLevels = { 2, 4, 5, 6, 7, 9 };
        public int UltimateLevel = 10;
        public float PerDamage = 1f;
        public int Kill = 60;
        public int Assist = 30;
        public int Reaction = 15;
        public float PassivePerSecond = 1f;
        public float CatchUpPerLevel = 0.25f;
        public float CatchUpMax = 2f;
        public int BountyPerLevel = 30;
        public int PowerFloorGap = 2;

        public ProgressionRules BuildRules()
        {
            RequireTable(XpToReach);
            RequireTable(DamageMultipliers);
            RequireTable(MaxHealth);
            RequireTable(CooldownMultipliers);
            RequireTable(ProjectileSpeedMultipliers);
            var stats = new LevelStats[ProgressionRules.MaxLevel];
            for (int i = 0; i < stats.Length; i++)
                stats[i] = new LevelStats(DamageMultipliers[i], MaxHealth[i],
                    CooldownMultipliers[i], ProjectileSpeedMultipliers[i]);
            return new ProgressionRules(XpToReach, stats, PickLevels, UltimateLevel,
                new ProgressionXp(PerDamage, Kill, Assist, Reaction, PassivePerSecond,
                    CatchUpPerLevel, CatchUpMax, BountyPerLevel, PowerFloorGap));
        }

        private static void RequireTable(Array table)
        {
            if (table == null || table.Length != ProgressionRules.MaxLevel)
                throw new ArgumentException("Progression tables must contain exactly ten levels.");
        }
    }
}
