using System;
using UnityEngine;

namespace BuyucuArena.Progression
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Progression Settings", fileName = "ProgressionSettings")]
    public sealed class ProgressionSettings : ScriptableObject
    {
        // Odd levels preserve Plan 4 power timing; even levels are XP midpoints.
        // L19 reaches max stats at 1450 XP; L20 adds a point at 3000 XP.
        // Eight-minute strong-player budgets of 2610/2910/3210 XP finish at L19/L19/L20.
        public int[] XpToReach = { 0, 20, 40, 70, 100, 150, 200, 265, 330, 410, 490, 585, 680, 790, 900, 1025, 1150, 1300, 1450, 3000 };
        public float[] DamageMultipliers = { 0.5f, 0.55f, 0.6f, 0.8f, 1f, 1.02f, 1.04f, 1.06f, 1.08f, 1.10f, 1.12f, 1.14f, 1.16f, 1.19f, 1.22f, 1.24f, 1.26f, 1.28f, 1.30f, 1.30f };
        public int[] MaxHealth = { 150, 150, 150, 150, 150, 153, 155, 158, 160, 163, 165, 168, 170, 175, 180, 183, 185, 188, 190, 190 };
        public float[] CooldownMultipliers = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0.985f, 0.97f, 0.96f, 0.95f, 0.875f, 0.80f, 0.79f, 0.78f, 0.765f, 0.75f, 0.75f };
        public float[] ProjectileSpeedMultipliers = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.075f, 1.15f, 1.15f, 1.15f, 1.175f, 1.20f, 1.20f };
        public int[] PickLevels = { 2, 4, 5, 6, 7, 9 };
        public int UltimateLevel = ProgressionRules.UltimateLevel;
        public float PerDamage = 1f;
        public int Kill = 60;
        public int Assist = 30;
        public int Reaction = 15;
        public float PassivePerSecond = 1f;
        public float CatchUpPerLevel = 0.25f;
        public float CatchUpMax = 2f;
        public int BountyPerLevel = 30;
        public int PowerFloorGap = 3;

        private void OnEnable()
        {
            // Existing Plan 4 assets are also loaded directly by HUD/lobby and runtime code.
            // Migrate their level data in memory; the editor builder persists the same values.
            if (XpToReach?.Length == 10 || DamageMultipliers?.Length == 10 || MaxHealth?.Length == 10 ||
                CooldownMultipliers?.Length == 10 || ProjectileSpeedMultipliers?.Length == 10)
            {
                ResetLevelTables();
                UltimateLevel = ProgressionRules.UltimateLevel;
                PowerFloorGap = 3;
            }
        }

        public void ResetLevelTables()
        {
            XpToReach = new[] { 0, 20, 40, 70, 100, 150, 200, 265, 330, 410, 490, 585, 680, 790, 900, 1025, 1150, 1300, 1450, 3000 };
            DamageMultipliers = new[] { 0.5f, 0.55f, 0.6f, 0.8f, 1f, 1.02f, 1.04f, 1.06f, 1.08f, 1.10f, 1.12f, 1.14f, 1.16f, 1.19f, 1.22f, 1.24f, 1.26f, 1.28f, 1.30f, 1.30f };
            MaxHealth = new[] { 150, 150, 150, 150, 150, 153, 155, 158, 160, 163, 165, 168, 170, 175, 180, 183, 185, 188, 190, 190 };
            CooldownMultipliers = new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0.985f, 0.97f, 0.96f, 0.95f, 0.875f, 0.80f, 0.79f, 0.78f, 0.765f, 0.75f, 0.75f };
            ProjectileSpeedMultipliers = new[] { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.075f, 1.15f, 1.15f, 1.15f, 1.175f, 1.20f, 1.20f };
        }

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
                throw new ArgumentException("Progression tables must contain exactly twenty levels.");
        }
    }
}
