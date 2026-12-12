using BuyucuArena.Progression;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Progression
{
    public class ProgressionLedgerTests
    {
        private ProgressionLedger ledger;
        private ProgressionRules rules;

        [SetUp] public void SetUp()
        {
            var settings = ScriptableObject.CreateInstance<ProgressionSettings>();
            rules = settings.BuildRules();
            ledger = new ProgressionLedger(rules);
            Object.DestroyImmediate(settings);
            ledger.Join(1);
            ledger.Join(2);
        }

        [Test] public void AddXp_AppliesCatchUpFromAverage()
        {
            ledger.AddXp(2, rules.XpToReach(5));
            Assert.That(ledger.LevelOf(2), Is.EqualTo(5));
            Assert.That(ledger.AverageLevel, Is.EqualTo(3f));
            ledger.AddXp(1, 20);
            Assert.That(ledger.XpOf(1), Is.EqualTo(30));
            Assert.That(ledger.LevelOf(1), Is.EqualTo(2));
        }

        [Test] public void AddPassive_KeepsFractions_NoCatchUp()
        {
            ledger.AddXp(2, 330);
            for (int i = 0; i < 3; i++) ledger.AddPassive(0.4f);
            Assert.That(ledger.XpOf(1), Is.EqualTo(1));
            Assert.That(ledger.XpOf(2), Is.EqualTo(331));
            ledger.AddPassive(0.8f);
            Assert.That(ledger.XpOf(1), Is.EqualTo(2));
        }

        [Test] public void PowerLevel_FollowsHighest_AndDropsWhenLeaderLeaves()
        {
            MakeLeaderAndFollower();
            Assert.That(ledger.PowerLevelOf(2), Is.EqualTo(4));
            Assert.That(rules.StatsFor(ledger.PowerLevelOf(2)).MaxHealth, Is.EqualTo(150));
            ledger.Leave(1);
            Assert.That(ledger.HighestLevel, Is.EqualTo(3));
            Assert.That(ledger.PowerLevelOf(2), Is.EqualTo(3));
            Assert.That(rules.StatsFor(ledger.PowerLevelOf(2)).MaxHealth, Is.EqualTo(150));
        }

        [Test] public void Eliminated_LeavesAverageAndHighest()
        {
            MakeLeaderAndFollower();
            var picks = ledger.TreeOf(1);
            ledger.SetEliminated(1);
            Assert.That(ledger.Contains(1), Is.True);
            Assert.That(ledger.LevelOf(1), Is.EqualTo(7));
            Assert.That(ledger.TreeOf(1), Is.EqualTo(picks));
            Assert.That(ledger.AverageLevel, Is.EqualTo(3f));
            Assert.That(ledger.HighestLevel, Is.EqualTo(3));
            Assert.That(ledger.PowerLevelOf(2), Is.EqualTo(3));
            Assert.That(rules.StatsFor(ledger.PowerLevelOf(2)).MaxHealth, Is.EqualTo(150));
            ledger.AddPassive(100);
            ledger.AddXp(1, 100);
            Assert.That(ledger.XpOf(1), Is.EqualTo(rules.XpToReach(7)));
            ledger.SetEliminated(2);
            Assert.That(ledger.AverageLevel, Is.EqualTo(1f));
            Assert.That(ledger.HighestLevel, Is.EqualTo(1));
        }

        [Test] public void Changed_FiresOncePerLevelChange()
        {
            int changed = 0;
            ledger.Changed += () => changed++;
            ledger.AddXp(1, 680); // Several levels and the other player's power change.
            Assert.That(changed, Is.EqualTo(1));
            ledger.AddPassive(40); // Both XP balances change in one call.
            Assert.That(changed, Is.EqualTo(2));
            ledger.Leave(1);
            Assert.That(changed, Is.EqualTo(3));
        }

        [Test] public void Changed_AlsoReportsXpWithoutLevelChange_OncePerCall()
        {
            int changed = 0;
            ledger.Changed += () => changed++;
            ledger.AddXp(1, 1);
            Assert.That(changed, Is.EqualTo(1));
            ledger.AddPassive(1);
            Assert.That(changed, Is.EqualTo(2));
            ledger.AddXp(99, 100);
            ledger.AddXp(1, 0);
            Assert.That(changed, Is.EqualTo(2));
        }

        [Test] public void Leave_ThenJoin_StartsAtLevelOne()
        {
            ledger.AddXp(1, 680);
            ledger.SetTree(1, new SkillTreeState { Taken = 1, OptionBits = 1 });
            ledger.Leave(1);
            Assert.That(ledger.Contains(1), Is.False);
            ledger.Join(1);
            Assert.That(ledger.LevelOf(1), Is.EqualTo(1));
            Assert.That(ledger.XpOf(1), Is.Zero);
            Assert.That(ledger.TreeOf(1).Taken, Is.Zero);
        }

        [Test] public void DeadPlayer_PassiveLevelsAndFloorChanges_PreserveTree()
        {
            // Death has no ledger operation: only elimination removes XP eligibility.
            ledger.AddPassive(rules.XpToReach(2));
            var picks = new SkillTreeState { Taken = 1, OptionBits = 1 };
            ledger.SetTree(2, picks);
            ledger.AddXp(1, rules.XpToReach(7) - rules.XpToReach(2));
            Assert.That(ledger.PowerLevelOf(2), Is.EqualTo(4));
            ledger.AddPassive(rules.XpToReach(3) - rules.XpToReach(2));
            Assert.That(ledger.LevelOf(2), Is.EqualTo(3));
            ledger.Leave(1);
            Assert.That(ledger.PowerLevelOf(2), Is.EqualTo(3));
            Assert.That(ledger.TreeOf(2), Is.EqualTo(picks));
            Assert.That(picks.OptionBits, Is.EqualTo(1));
        }

        [Test] public void AddXp_KeepsCatchUpFractions()
        {
            ledger.AddXp(2, rules.XpToReach(5));
            ledger.AddXp(1, 1);
            ledger.AddXp(1, 1);
            Assert.That(ledger.XpOf(1), Is.EqualTo(3));
        }

        [Test] public void AddFlatXp_IgnoresCatchUp_AndRejectsInvalidOrEliminatedEntries()
        {
            ledger.AddXp(2, rules.XpToReach(20));
            Assert.That(ledger.AverageLevel, Is.EqualTo(10.5f));
            int changed = 0;
            ledger.Changed += () => changed++;
            ledger.AddFlatXp(1, 5);
            Assert.That(ledger.XpOf(1), Is.EqualTo(5));
            Assert.That(changed, Is.EqualTo(1));
            ledger.AddFlatXp(1, 0);
            ledger.AddFlatXp(1, -1);
            ledger.AddFlatXp(1, float.NaN);
            ledger.AddFlatXp(1, float.PositiveInfinity);
            ledger.AddFlatXp(99, 5);
            Assert.That(changed, Is.EqualTo(1));
            ledger.SetEliminated(1);
            ledger.AddFlatXp(1, 5);
            Assert.That(ledger.XpOf(1), Is.EqualTo(5));
        }

        private void MakeLeaderAndFollower()
        {
            ledger.AddXp(1, rules.XpToReach(7));
            ledger.AddXp(2, 24); // Average 4, catch-up 1.75: 42 XP, level 3.
            Assert.That(ledger.LevelOf(1), Is.EqualTo(7));
            Assert.That(ledger.LevelOf(2), Is.EqualTo(3));
        }

        [Test] public void LevelTwentyCap_AndPowerFloor_PreserveTree()
        {
            ledger.AddXp(1, 10000);
            Assert.That(ledger.LevelOf(1), Is.EqualTo(20));
            Assert.That(ledger.HighestLevel, Is.EqualTo(20));
            Assert.That(ledger.PowerLevelOf(2), Is.EqualTo(17));
            var picks = new SkillTreeState { Taken = 1, OptionBits = 1 };
            ledger.SetTree(1, picks);
            ledger.AddPassive(100);
            Assert.That(ledger.LevelOf(1), Is.EqualTo(20));
            Assert.That(ledger.TreeOf(1), Is.EqualTo(picks));
            Assert.That(picks.OptionBits, Is.EqualTo(1));
        }
    }
}
