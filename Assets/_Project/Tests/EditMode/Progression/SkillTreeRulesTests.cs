using System;
using BuyucuArena.Progression;
using NUnit.Framework;

namespace BuyucuArena.Tests.Progression
{
    public class SkillTreeRulesTests
    {
        // Deliberately unsorted and sparse, including the highest usable bit.
        private SkillTreeLayout layout;
        private SkillTreeState state;

        [SetUp] public void SetUp()
        {
            layout = new SkillTreeLayout(new[] {
                new SkillNode(63, 0, 2), new SkillNode(8, 0, 0), new SkillNode(2, 0, 1),
                new SkillNode(3, 1, 0), new SkillNode(4, 2, 0), new SkillNode(5, 2, 1),
                new SkillNode(6, 3, 0), new SkillNode(7, 4, 0)
            });
            state = default;
        }

        [TestCase(-1, 0)] [TestCase(1, 0)] [TestCase(2, 1)]
        [TestCase(20, 19)] [TestCase(21, 19)]
        public void PointsAt_ClampsToAvailableLevels(int level, int points) =>
            Assert.That(SkillTreeRules.PointsAt(level), Is.EqualTo(points));

        [TestCase(0, 1, true)] [TestCase(1, 1, true)]
        [TestCase(2, 2, false)] [TestCase(2, 3, true)]
        [TestCase(3, 6, false)] [TestCase(3, 7, true)]
        [TestCase(4, 11, false)] [TestCase(4, 12, true)]
        [TestCase(5, 14, false)] [TestCase(5, 15, true)]
        [TestCase(-1, 20, false)] [TestCase(6, 20, false)]
        public void SlotUnlocked_UsesFixedLevels(int slot, int level, bool unlocked) =>
            Assert.That(SkillTreeRules.SlotUnlocked(slot, level), Is.EqualTo(unlocked));

        [Test] public void TryTake_InvalidRequestsLeaveStateUnchanged()
        {
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 8, 0, 1), Is.False);
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 2, 0, 20), Is.False);
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 8, 2, 20), Is.False);
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 62, 0, 20), Is.False);
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 64, 0, 20), Is.False);
            Assert.That(SkillTreeRules.TryTake(null, ref state, 8, 0, 20), Is.False);
            Assert.That(state.Taken, Is.Zero);
            Assert.That(state.OptionBits, Is.Zero);
        }

        [TestCase(4, 2)] [TestCase(6, 6)] [TestCase(7, 11)]
        public void TryTake_LockedSpellColumnFails(byte node, int level)
        {
            Assert.That(SkillTreeRules.TryTake(layout, ref state, node, 0, level), Is.False);
            Assert.That(state.Taken, Is.Zero);
            Assert.That(SkillTreeRules.TryTake(layout, ref state, node, 0, level + 1), Is.True);
        }

        [Test] public void TakingAndSwitching_UsesExactlyOnePointPerNode()
        {
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 8, 0, 2), Is.True);
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 3, 0, 2), Is.False);
            var before = state;
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 8, 1, 2), Is.True);
            Assert.That(SkillTreeRules.SpentPoints(state), Is.EqualTo(1));
            Assert.That(SkillTreeRules.UnspentPoints(state, 2), Is.Zero);
            Assert.That(state.OptionBits, Is.EqualTo(1UL << 8));
            Assert.That(SkillTreeRules.ChangedSlots(layout, before, state), Is.EqualTo(1));
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 8, 1, 2), Is.False);
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 8, 0, 2), Is.True);
            Assert.That(state.OptionBits, Is.Zero);
        }

        [Test] public void ReleaseRoot_CascadesAndRefundsOnlyItsColumn()
        {
            Take(8); Take(2); Take(63); Take(3);
            Assert.That(SkillTreeRules.SpentPoints(state), Is.EqualTo(4));
            var before = state;
            Assert.That(SkillTreeRules.TryRelease(layout, ref state, 8), Is.True);
            Assert.That(state.Taken, Is.EqualTo(1UL << 3));
            Assert.That(state.OptionBits, Is.EqualTo(1UL << 3));
            Assert.That(SkillTreeRules.UnspentPoints(state, 20), Is.EqualTo(18));
            Assert.That(SkillTreeRules.ChangedSlots(layout, before, state), Is.EqualTo(1));
            Assert.That(SkillTreeRules.TryRelease(layout, ref state, 8), Is.False);
        }

        [Test] public void LevelTwenty_CannotSpendMoreThanNineteenPoints()
        {
            var nodes = new SkillNode[20];
            for (byte i = 0; i < nodes.Length; i++) nodes[i] = new SkillNode(i, 0, i);
            var deep = new SkillTreeLayout(nodes);
            for (byte i = 0; i < 19; i++)
                Assert.That(SkillTreeRules.TryTake(deep, ref state, i, 0, 20), Is.True);
            Assert.That(SkillTreeRules.SpentPoints(state), Is.EqualTo(19));
            Assert.That(SkillTreeRules.UnspentPoints(state, 20), Is.Zero);
            Assert.That(SkillTreeRules.TryTake(deep, ref state, 19, 0, 20), Is.False);
            Assert.That(SkillTreeRules.TryTake(deep, ref state, 18, 1, 20), Is.True);
            Assert.That(SkillTreeRules.TryRelease(deep, ref state, 0), Is.True);
            Assert.That(SkillTreeRules.UnspentPoints(state, 20), Is.EqualTo(19));
        }

        [Test] public void ReleaseMiddle_KeepsRootAndAllowsRetake()
        {
            Take(8); Take(2); Take(63);
            Assert.That(SkillTreeRules.TryRelease(layout, ref state, 2), Is.True);
            Assert.That(state.Taken, Is.EqualTo(1UL << 8));
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 63, 0, 20), Is.False);
            Take(2); Take(63);
            Assert.That(SkillTreeRules.SpentPoints(state), Is.EqualTo(3));
        }

        [Test] public void SpellChoiceSwitch_ClearsUpgradesAndRefundsThem()
        {
            Take(4); Take(5); Take(8);
            var before = state;
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 4, 1, 20), Is.False);
            Assert.That(state, Is.EqualTo(before));
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 4, 0, 20), Is.True);
            Assert.That(state.Taken & (1UL << 5), Is.Zero);
            Assert.That(state.OptionBits & ((1UL << 4) | (1UL << 5)), Is.Zero);
            Assert.That(SkillTreeRules.SpentPoints(state), Is.EqualTo(2));
            Assert.That(SkillTreeRules.ChangedSlots(layout, before, state), Is.EqualTo(1 << 2));
        }

        [Test] public void UpgradeOptionSwitch_KeepsLowerUpgrades()
        {
            Take(8); Take(2); Take(63);
            Assert.That(SkillTreeRules.TryTake(layout, ref state, 2, 0, 20), Is.True);
            Assert.That(SkillTreeRules.SpentPoints(state), Is.EqualTo(3));
            Assert.That(state.Taken & (1UL << 63), Is.Not.Zero);
        }

        [Test] public void ChangedSlots_FlagsOnlyTouchedColumnsAndIgnoresUntakenOptions()
        {
            var before = state;
            Take(3); Take(7);
            state.OptionBits |= 1UL << 8;
            Assert.That(SkillTreeRules.ChangedSlots(layout, before, state), Is.EqualTo((1 << 1) | (1 << 4)));
            Assert.That(SkillTreeRules.ChangedSlots(layout, state, state), Is.Zero);
        }

        [Test] public void Release_Then_Retake_KeepsCooldown()
        {
            Take(8);
            float remaining = SkillTreeRules.CooldownAfterChange(0);
            var beforeRelease = state;
            Assert.That(SkillTreeRules.TryRelease(layout, ref state, 8), Is.True);
            Assert.That(SkillTreeRules.ChangedSlots(layout, beforeRelease, state), Is.EqualTo(1 << 0));
            remaining = SkillTreeRules.CooldownAfterChange(remaining - 1);
            var beforeRetake = state;
            Take(8);
            Assert.That(SkillTreeRules.ChangedSlots(layout, beforeRetake, state), Is.EqualTo(1 << 0));
            Assert.That(SkillTreeRules.CooldownAfterChange(remaining - 1), Is.EqualTo(5));
            Assert.That(SkillTreeRules.CooldownAfterChange(9), Is.EqualTo(9));
        }

        [Test] public void Layout_RejectsMalformedColumnsAndCopiesInput()
        {
            Assert.Throws<ArgumentNullException>(() => new SkillTreeLayout(null));
            Assert.Throws<ArgumentException>(() => new SkillTreeLayout(new[] { new SkillNode(64, 0, 0) }));
            Assert.Throws<ArgumentException>(() => new SkillTreeLayout(new[] { new SkillNode(0, 5, 0) }));
            Assert.Throws<ArgumentException>(() => new SkillTreeLayout(new[] { new SkillNode(0, 0, 1) }));
            Assert.Throws<ArgumentException>(() => new SkillTreeLayout(new[] { new SkillNode(0, 0, 0), new SkillNode(0, 1, 0) }));
            Assert.Throws<ArgumentException>(() => new SkillTreeLayout(new[] { new SkillNode(0, 0, 0), new SkillNode(1, 0, 0) }));
            var nodes = new[] { new SkillNode(0, 0, 0) };
            var copied = new SkillTreeLayout(nodes);
            nodes[0] = new SkillNode(1, 1, 0);
            Assert.That(SkillTreeRules.TryTake(copied, ref state, 0, 0, 2), Is.True);
            Assert.That(copied.Nodes[0].OptionCount, Is.EqualTo(2));
        }

        private void Take(byte node) =>
            Assert.That(SkillTreeRules.TryTake(layout, ref state, node, 1, 20), Is.True);
    }
}
