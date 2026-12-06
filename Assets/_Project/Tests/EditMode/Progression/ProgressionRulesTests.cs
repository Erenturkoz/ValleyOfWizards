using System;
using BuyucuArena.Progression;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Progression
{
    public class ProgressionRulesTests
    {
        private ProgressionSettings settings;
        private ProgressionRules rules;

        [SetUp] public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<ProgressionSettings>();
            rules = settings.BuildRules();
        }

        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(settings);

        [Test] public void LevelForXp_UsesCumulativeTable()
        {
            int[] xp = { -1, 0, 19, 20, 2999, 3000, 99999 };
            int[] levels = { 1, 1, 1, 2, 19, 20, 20 };
            for (int i = 0; i < xp.Length; i++)
                Assert.That(rules.LevelForXp(xp[i]), Is.EqualTo(levels[i]));
        }

        [Test] public void StatsFor_ReadsTable_AndClamps()
        {
            Assert.That(rules.StatsFor(1).DamageMultiplier, Is.EqualTo(0.5f));
            Assert.That(rules.StatsFor(5).DamageMultiplier, Is.EqualTo(1f));
            Assert.That(rules.StatsFor(15).CooldownMultiplier, Is.EqualTo(0.8f));
            Assert.That(rules.StatsFor(20).MaxHealth, Is.EqualTo(190));
            Assert.That(rules.StatsFor(0), Is.EqualTo(rules.StatsFor(1)));
            Assert.That(rules.StatsFor(21), Is.EqualTo(rules.StatsFor(20)));
        }

        [Test] public void Defaults_MatchEveryTableEntryAndXpSource()
        {
            int[] xp = { 0, 20, 40, 70, 100, 150, 200, 265, 330, 410, 490, 585, 680, 790, 900, 1025, 1150, 1300, 1450, 3000 };
            float[] damage = { 0.5f, 0.6f, 1f, 1.04f, 1.08f, 1.12f, 1.16f, 1.22f, 1.26f, 1.30f };
            int[] health = { 150, 150, 150, 155, 160, 165, 170, 180, 185, 190 };
            float[] cooldown = { 1f, 1f, 1f, 1f, 1f, 0.97f, 0.95f, 0.80f, 0.78f, 0.75f };
            float[] speed = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.15f, 1.15f, 1.20f };
            for (int i = 0; i < 20; i++)
            {
                var stats = rules.StatsFor(i + 1);
                int k = i / 2;
                int next = Math.Min(k + 1, 9);
                bool midpoint = i % 2 == 1;
                Assert.That(rules.XpToReach(i + 1), Is.EqualTo(xp[i]));
                Assert.That(stats.DamageMultiplier, Is.EqualTo(midpoint ? (damage[k] + damage[next]) / 2f : damage[k]).Within(0.00001f));
                Assert.That(stats.MaxHealth, Is.EqualTo(midpoint ? (health[k] + health[next] + 1) / 2 : health[k]));
                Assert.That(stats.CooldownMultiplier, Is.EqualTo(midpoint ? (cooldown[k] + cooldown[next]) / 2f : cooldown[k]).Within(0.00001f));
                Assert.That(stats.ProjectileSpeedMultiplier, Is.EqualTo(midpoint ? (speed[k] + speed[next]) / 2f : speed[k]).Within(0.00001f));
                Assert.That(rules.LevelForXp(xp[i]), Is.EqualTo(i + 1));
                if (i > 0)
                {
                    Assert.That(xp[i], Is.GreaterThan(xp[i - 1]));
                    Assert.That(rules.LevelForXp(xp[i] - 1), Is.EqualTo(i));
                }
            }
            Assert.That(rules.Xp.PerDamage, Is.EqualTo(1f));
            Assert.That(rules.Xp.Kill, Is.EqualTo(60));
            Assert.That(rules.Xp.Assist, Is.EqualTo(30));
            Assert.That(rules.Xp.Reaction, Is.EqualTo(15));
            Assert.That(rules.Xp.PassivePerSecond, Is.EqualTo(1f));
            Assert.That(rules.Xp.CatchUpPerLevel, Is.EqualTo(0.25f));
            Assert.That(rules.Xp.CatchUpMax, Is.EqualTo(2f));
            Assert.That(rules.Xp.BountyPerLevel, Is.EqualTo(30));
            Assert.That(rules.Xp.PowerFloorGap, Is.EqualTo(3));
        }

        [Test] public void PowerLevel_FloorIsHighestMinusThree()
        {
            Assert.That(rules.PowerLevel(3, 7), Is.EqualTo(4));
            Assert.That(rules.PowerLevel(6, 7), Is.EqualTo(6));
            Assert.That(rules.PowerLevel(1, 2), Is.EqualTo(1));
            Assert.That(rules.PowerLevel(9, 10), Is.EqualTo(9));
            Assert.That(rules.PowerLevel(-5, 0), Is.EqualTo(1));
            Assert.That(rules.PowerLevel(30, 30), Is.EqualTo(20));
        }

        [Test] public void CatchUp_ClampedBetweenOneAndTwo()
        {
            Assert.That(rules.CatchUpMultiplier(3, 5f), Is.EqualTo(1.5f));
            Assert.That(rules.CatchUpMultiplier(1, 9f), Is.EqualTo(2f));
            Assert.That(rules.CatchUpMultiplier(6, 5f), Is.EqualTo(1f));
        }

        [Test] public void KillXp_AddsBountyOnlyUpward()
        {
            Assert.That(rules.KillXp(4, 7), Is.EqualTo(150));
            Assert.That(rules.KillXp(7, 4), Is.EqualTo(60));
        }

        [Test] public void Picks_AndUltimate_ByLevel()
        {
            int[] levels = { 1, 2, 4, 9, 10 };
            int[] counts = { 0, 1, 2, 6, 6 };
            for (int i = 0; i < levels.Length; i++)
                Assert.That(rules.PicksUnlocked(levels[i]), Is.EqualTo(counts[i]));
            Assert.That(rules.PickCount, Is.EqualTo(6));
            Assert.That(new[] { rules.PickLevel(0), rules.PickLevel(1), rules.PickLevel(2),
                rules.PickLevel(3), rules.PickLevel(4), rules.PickLevel(5) },
                Is.EqualTo(new[] { 2, 4, 5, 6, 7, 9 }));
            Assert.That(rules.HasUltimate(14), Is.False);
            Assert.That(rules.HasUltimate(15), Is.True);
        }

        [Test] public void Constructor_RejectsNonIncreasingXp()
        {
            settings.XpToReach[3] = settings.XpToReach[2];
            Assert.Throws<ArgumentException>(() => settings.BuildRules());
            settings.XpToReach[3] = settings.XpToReach[2] - 1;
            Assert.Throws<ArgumentException>(() => settings.BuildRules());
        }

        [TestCase(1)] [TestCase(10)] [TestCase(14)] [TestCase(16)] [TestCase(20)]
        public void Ultimate_RejectsSettingsAndConstructorValuesOtherThanFixedLevel(int level)
        {
            settings.UltimateLevel = level;
            Assert.Throws<ArgumentException>(() => settings.BuildRules());
            Assert.Throws<ArgumentException>(() => new ProgressionRules(settings.XpToReach,
                new LevelStats[20], settings.PickLevels, level, rules.Xp));
        }

        [Test] public void Ultimate_CastingAndSlotGateAgreeAtEveryLevel()
        {
            for (int level = 0; level <= ProgressionRules.MaxLevel + 1; level++)
                Assert.That(rules.HasUltimate(level), Is.EqualTo(SkillTreeRules.SlotUnlocked(5, level)));
        }

        [Test] public void SlotUnlockLevels_RejectExternalMutation()
        {
            var slots = (System.Collections.Generic.IList<int>)ProgressionRules.SlotUnlockLevels;
            Assert.That(slots.IsReadOnly, Is.True);
            Assert.Throws<NotSupportedException>(() => slots[2] = 1);
            Assert.That(SkillTreeRules.SlotUnlocked(2, 2), Is.False);
        }

        [Test] public void XpCurve_PreservesPlanFourPowerMilestonesAndInterpolatesEvenLevels()
        {
            int[] planFourXp = { 0, 40, 100, 200, 330, 490, 680, 900, 1150, 1450 };
            for (int i = 0; i < planFourXp.Length; i++)
            {
                Assert.That(rules.XpToReach(2 * i + 1), Is.EqualTo(planFourXp[i]));
                if (i < planFourXp.Length - 1)
                    Assert.That(rules.XpToReach(2 * i + 2), Is.EqualTo((planFourXp[i] + planFourXp[i + 1]) / 2));
            }
            Assert.That(rules.LevelForXp(100), Is.EqualTo(5)); // Full base damage at the old 100 XP milestone.
            Assert.That(rules.LevelForXp(480), Is.EqualTo(10)); // Passive-only eight-minute survivor.
            Assert.That(rules.XpToReach(ProgressionRules.UltimateLevel), Is.EqualTo(900));
            Assert.That(rules.XpToReach(20), Is.EqualTo(3000));
        }

        [Test] public void ResetLevelTables_RestoresIndependentDefaultArrays()
        {
            settings.XpToReach[0] = 99;
            settings.DamageMultipliers[0] = 99f;
            settings.MaxHealth[0] = 99;
            settings.CooldownMultipliers[0] = 99f;
            settings.ProjectileSpeedMultipliers[0] = 99f;
            settings.ResetLevelTables();
            var reset = settings.BuildRules();
            for (int level = 1; level <= ProgressionRules.MaxLevel; level++)
            {
                Assert.That(reset.XpToReach(level), Is.EqualTo(rules.XpToReach(level)));
                Assert.That(reset.StatsFor(level), Is.EqualTo(rules.StatsFor(level)));
            }
        }

        [Test] public void Constructor_AllowsLegacyPickApiAcrossTwentyLevels()
        {
            var stats = new LevelStats[20];
            var extended = new ProgressionRules(settings.XpToReach, stats, new[] { 1, 12, 20 }, 15, rules.Xp);
            Assert.That(extended.PicksUnlocked(19), Is.EqualTo(2));
            Assert.That(extended.PicksUnlocked(20), Is.EqualTo(3));
            Assert.That(extended.PickLevel(2), Is.EqualTo(20));
            Assert.Throws<ArgumentException>(() => new ProgressionRules(settings.XpToReach, stats, new[] { 21 }, 15, rules.Xp));
            Assert.Throws<ArgumentException>(() => new ProgressionRules(settings.XpToReach, stats, new[] { 0 }, 15, rules.Xp));
        }

        [Test] public void StrongPlayer_EightMinuteXpBudget_ReachesEighteenToTwenty()
        {
            // 6 kills, 4 assists, 10 reactions; 1500..2100 damage dealt over 480 seconds.
            float otherXp = 480 * rules.Xp.PassivePerSecond + 6 * rules.Xp.Kill +
                4 * rules.Xp.Assist + 10 * rules.Xp.Reaction;
            Assert.That(rules.LevelForXp((int)(otherXp + 1500 * rules.Xp.PerDamage)), Is.EqualTo(19));
            Assert.That(rules.LevelForXp((int)(otherXp + 1800 * rules.Xp.PerDamage)), Is.EqualTo(19));
            Assert.That(rules.LevelForXp((int)(otherXp + 2100 * rules.Xp.PerDamage)), Is.EqualTo(20));
            // Lower-activity combatant: 3 kills, 2 assists, 4 reactions, 550 actual damage.
            float lowerBudget = 480 * rules.Xp.PassivePerSecond + 3 * rules.Xp.Kill +
                2 * rules.Xp.Assist + 4 * rules.Xp.Reaction + 550 * rules.Xp.PerDamage;
            Assert.That(rules.LevelForXp((int)lowerBudget), Is.EqualTo(18));
        }

        [Test] public void ExistingTenLevelAsset_OnEnableMigratesTablesAndUltimate()
        {
            settings.XpToReach = new int[10];
            settings.DamageMultipliers = new float[10];
            settings.MaxHealth = new int[10];
            settings.CooldownMultipliers = new float[10];
            settings.ProjectileSpeedMultipliers = new float[10];
            settings.UltimateLevel = 10;
            typeof(ProgressionSettings).GetMethod("OnEnable",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(settings, null);
            var migrated = settings.BuildRules();
            Assert.That(settings.UltimateLevel, Is.EqualTo(15));
            for (int level = 1; level <= 20; level++)
            {
                Assert.That(migrated.XpToReach(level), Is.EqualTo(rules.XpToReach(level)));
                Assert.That(migrated.StatsFor(level), Is.EqualTo(rules.StatsFor(level)));
            }
        }

        [Test] public void Constructor_RejectsWrongTableLengths_AndCopiesInputs()
        {
            Assert.Throws<ArgumentException>(() => new ProgressionRules(new int[19],
                new LevelStats[20], new[] { 2 }, 15, rules.Xp));
            Assert.Throws<ArgumentException>(() => new ProgressionRules(settings.XpToReach,
                new LevelStats[19], new[] { 2 }, 15, rules.Xp));
            settings.XpToReach[1] = 10;
            settings.DamageMultipliers[0] = 99f;
            settings.PickLevels[0] = 1;
            Assert.That(rules.XpToReach(2), Is.EqualTo(20));
            Assert.That(rules.StatsFor(1).DamageMultiplier, Is.EqualTo(0.5f));
            Assert.That(rules.PickLevel(0), Is.EqualTo(2));
        }

        [Test] public void ScaleDamage_RoundsHalfUp_MinimumOne()
        {
            Assert.That(ProgressionRules.ScaleDamage(5, 0.5f), Is.EqualTo(3));
            Assert.That(ProgressionRules.ScaleDamage(25, 1.3f), Is.EqualTo(33));
            Assert.That(ProgressionRules.ScaleDamage(35, 1.3f), Is.EqualTo(46));
            Assert.That(ProgressionRules.ScaleDamage(1, 0.5f), Is.EqualTo(1));
            Assert.That(ProgressionRules.ScaleDamage(0, 1.3f), Is.EqualTo(0));
            Assert.That(ProgressionRules.ScaleDamage(20, 1f), Is.EqualTo(20));
        }
    }
}
