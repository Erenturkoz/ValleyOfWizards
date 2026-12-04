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
            int[] xp = { 0, 39, 40, 1449, 1450, 99999 };
            int[] levels = { 1, 1, 2, 9, 10, 10 };
            for (int i = 0; i < xp.Length; i++)
                Assert.That(rules.LevelForXp(xp[i]), Is.EqualTo(levels[i]));
        }

        [Test] public void StatsFor_ReadsTable_AndClamps()
        {
            Assert.That(rules.StatsFor(1).DamageMultiplier, Is.EqualTo(0.5f));
            Assert.That(rules.StatsFor(3).DamageMultiplier, Is.EqualTo(1f));
            Assert.That(rules.StatsFor(8).CooldownMultiplier, Is.EqualTo(0.8f));
            Assert.That(rules.StatsFor(10).MaxHealth, Is.EqualTo(190));
            Assert.That(rules.StatsFor(0), Is.EqualTo(rules.StatsFor(1)));
            Assert.That(rules.StatsFor(11), Is.EqualTo(rules.StatsFor(10)));
        }

        [Test] public void Defaults_MatchEveryTableEntryAndXpSource()
        {
            int[] xp = { 0, 40, 100, 200, 330, 490, 680, 900, 1150, 1450 };
            float[] damage = { 0.5f, 0.6f, 1f, 1.04f, 1.08f, 1.12f, 1.16f, 1.22f, 1.26f, 1.30f };
            int[] health = { 150, 150, 150, 155, 160, 165, 170, 180, 185, 190 };
            float[] cooldown = { 1f, 1f, 1f, 1f, 1f, 0.97f, 0.95f, 0.80f, 0.78f, 0.75f };
            float[] speed = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1.15f, 1.15f, 1.20f };
            for (int i = 0; i < 10; i++)
            {
                var stats = rules.StatsFor(i + 1);
                Assert.That(rules.XpToReach(i + 1), Is.EqualTo(xp[i]));
                Assert.That(stats.DamageMultiplier, Is.EqualTo(damage[i]));
                Assert.That(stats.MaxHealth, Is.EqualTo(health[i]));
                Assert.That(stats.CooldownMultiplier, Is.EqualTo(cooldown[i]));
                Assert.That(stats.ProjectileSpeedMultiplier, Is.EqualTo(speed[i]));
            }
            Assert.That(rules.Xp.PerDamage, Is.EqualTo(1f));
            Assert.That(rules.Xp.Kill, Is.EqualTo(60));
            Assert.That(rules.Xp.Assist, Is.EqualTo(30));
            Assert.That(rules.Xp.Reaction, Is.EqualTo(15));
            Assert.That(rules.Xp.PassivePerSecond, Is.EqualTo(1f));
            Assert.That(rules.Xp.CatchUpPerLevel, Is.EqualTo(0.25f));
            Assert.That(rules.Xp.CatchUpMax, Is.EqualTo(2f));
            Assert.That(rules.Xp.BountyPerLevel, Is.EqualTo(30));
            Assert.That(rules.Xp.PowerFloorGap, Is.EqualTo(2));
        }

        [Test] public void PowerLevel_FloorIsHighestMinusTwo()
        {
            Assert.That(rules.PowerLevel(3, 7), Is.EqualTo(5));
            Assert.That(rules.PowerLevel(6, 7), Is.EqualTo(6));
            Assert.That(rules.PowerLevel(1, 2), Is.EqualTo(1));
            Assert.That(rules.PowerLevel(9, 10), Is.EqualTo(9));
            Assert.That(rules.PowerLevel(-5, 0), Is.EqualTo(1));
            Assert.That(rules.PowerLevel(20, 20), Is.EqualTo(10));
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
            Assert.That(rules.HasUltimate(9), Is.False);
            Assert.That(rules.HasUltimate(10), Is.True);
        }

        [Test] public void Constructor_RejectsNonIncreasingXp()
        {
            settings.XpToReach[3] = settings.XpToReach[2];
            Assert.Throws<ArgumentException>(() => settings.BuildRules());
            settings.XpToReach[3] = settings.XpToReach[2] - 1;
            Assert.Throws<ArgumentException>(() => settings.BuildRules());
        }

        [Test] public void Constructor_RejectsWrongTableLengths_AndCopiesInputs()
        {
            Assert.Throws<ArgumentException>(() => new ProgressionRules(new int[9],
                new LevelStats[10], new[] { 2 }, 10, rules.Xp));
            Assert.Throws<ArgumentException>(() => new ProgressionRules(settings.XpToReach,
                new LevelStats[9], new[] { 2 }, 10, rules.Xp));
            settings.XpToReach[1] = 10;
            settings.DamageMultipliers[0] = 99f;
            settings.PickLevels[0] = 1;
            Assert.That(rules.XpToReach(2), Is.EqualTo(40));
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
