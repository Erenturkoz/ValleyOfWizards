using BuyucuArena.Player;
using UnityEngine;
using System.Linq;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using BuyucuArena.Editor;
using NUnit.Framework;
using UnityEditor;

namespace BuyucuArena.Tests.Progression
{
    public sealed class SkillTreeServerTests
    {
        private SkillTreeAsset tree;
        private SkillTreeState state;
        private SkillCooldownState cooldowns;
        [OneTimeSetUp] public void Build() => SpellAssetBuilder.Build();
        [SetUp] public void SetUp()
        {
            tree = AssetDatabase.LoadAssetAtPath<SkillTreeAsset>("Assets/_Project/Spells/Trees/StormTree.asset");
            state = default;
            cooldowns = new SkillCooldownState();
        }
        private bool Change(TreeAction action, byte target, byte option = 0, int level = 20) =>
            SkillTreeAuthority.Handle(tree, level, ref state, cooldowns, action, target, option);

        [Test] public void GlobalNodes_LockNothing_AndNamedNodesIncludeUltimate()
        {
            Assert.That(Change(TreeAction.Take, 0), Is.True);
            Assert.That(cooldowns.Capture().Slots, Is.All.Zero);
            foreach (byte n in new byte[] { 1, 2, 3, 4 }) Assert.That(Change(TreeAction.Take, n), Is.True);
            Assert.That(cooldowns.Remaining(0, tree.SpellFor(0, state)), Is.EqualTo(5));
            Assert.That(cooldowns.Remaining(1, tree.SpellFor(1, state)), Is.Zero);
            SkillTreeRulesTests.TakePath(ref state, 14);
            Assert.That(Change(TreeAction.Release, 14), Is.True);
            Assert.That(cooldowns.Remaining(5, 10), Is.EqualTo(5));
        }

        [Test] public void ChoiceChain_LocksEveryMovedSlot_EvenLockedSlots_AndKeepsLongCooldown()
        {
            // Storm defaults Q=5 E=15 F=16; Q=15 forces E=16 then F=5.
            cooldowns.Record(3, 15, 12);
            Assert.That(Change(TreeAction.ChooseSpell, 2, 1, 3), Is.True);
            Assert.That(Enumerable.Range(2, 3).Select(i => tree.SpellFor(i, state)), Is.EqualTo(new byte[] { 15, 16, 5 }));
            Assert.That(cooldowns.Remaining(2, 15), Is.GreaterThanOrEqualTo(12));
            Assert.That(cooldowns.Remaining(3, 16), Is.GreaterThanOrEqualTo(12));
            Assert.That(cooldowns.Remaining(4, 5), Is.GreaterThanOrEqualTo(5));
            Assert.That(state.Taken, Is.Zero);
        }

        [TestCase(TreeAction.Take, 48, 0, 20)]
        [TestCase(TreeAction.Take, 255, 0, 20)]
        [TestCase(TreeAction.Take, 0, 2, 20)]
        [TestCase(TreeAction.Take, 0, 0, 1)]
        [TestCase(TreeAction.Take, 4, 0, 20)]
        [TestCase(TreeAction.Release, 0, 0, 20)]
        [TestCase(TreeAction.ChooseSpell, 2, 2, 20)]
        [TestCase(TreeAction.ChooseSpell, 2, 1, 2)]
        [TestCase(TreeAction.ChooseSpell, 5, 1, 20)]
        [TestCase((TreeAction)255, 0, 0, 20)]
        public void RefusedRequests_ChangeNeitherStateNorCooldowns(TreeAction action, byte target, byte option, int level)
        {
            cooldowns.Record(0, 6, 9);
            var before = state;
            var snapshot = cooldowns.Capture();
            var slots = snapshot.Slots.ToArray();
            var spells = snapshot.Spells.ToArray();
            Assert.That(Change(action, target, option, level), Is.False);
            Assert.That(state, Is.EqualTo(before));
            Assert.That(cooldowns.Capture().Slots, Is.EqualTo(slots));
            Assert.That(cooldowns.Capture().Spells, Is.EqualTo(spells));
        }

        [Test] public void ReleaseRetake_CannotBypassLock()
        {
            SkillTreeRulesTests.TakePath(ref state, 4);
            Assert.That(Change(TreeAction.Release, 4), Is.True);
            cooldowns.Advance(0.5f);
            Assert.That(Change(TreeAction.Take, 4), Is.True);
            Assert.That(cooldowns.Remaining(0, 6), Is.EqualTo(5));
            cooldowns.Record(0, 6, 12);
            Assert.That(Change(TreeAction.Release, 4), Is.True);
            Assert.That(cooldowns.Remaining(0, 6), Is.EqualTo(12));
        }

        [Test] public void ThirdKeystoneRequest_ChangesNothing()
        {
            SkillTreeRulesTests.TakePath(ref state, 6);
            SkillTreeRulesTests.TakePath(ref state, 10);
            for (byte n = 16; n < 22; n++) SkillTreeRules.TryTake(ref state, n, 20);
            var before = state;
            Assert.That(Change(TreeAction.Take, 22), Is.False);
            Assert.That(state, Is.EqualTo(before));
            Assert.That(cooldowns.Capture().Slots, Is.All.Zero);
        }

        [Test] public void CooldownSnapshots_CopyOnRestore_AndResetClearsHistory()
        {
            cooldowns.Record(0, 6, 2);
            cooldowns.Record(2, 5, 12);
            var first = cooldowns.Capture();
            var restored = new SkillCooldownState();
            restored.Restore(first);
            cooldowns.Advance(3);
            var second = cooldowns.Capture();
            Assert.That(second.Slots, Is.SameAs(first.Slots));
            Assert.That(second.Spells, Is.SameAs(first.Spells));
            Assert.That(second.Spells.Count, Is.EqualTo(1));
            Assert.That(restored.Remaining(2, 5), Is.EqualTo(12));
            restored.Advance(1);
            restored.Change(4, 16, 5);
            Assert.That(restored.Remaining(4, 5), Is.EqualTo(11));
            cooldowns.Reset();
            Assert.That(cooldowns.Capture().Spells, Is.Empty);
        }

        [Test] public void Ledger_PreservesEliminatedPlayersTreeAndCooldowns_UntilReset()
        {
            var settings = ScriptableObject.CreateInstance<ProgressionSettings>();
            try
            {
                var ledger = new ProgressionLedger(settings.BuildRules());
                ledger.Join(1);
                ledger.AddXp(1, 3000);
                ledger.SetEliminated(1);
                var current = ledger.TreeOf(1);
                var history = ledger.CooldownsOf(1);
                Assert.That(SkillTreeAuthority.Handle(tree, ledger.LevelOf(1), ref current, history,
                    TreeAction.ChooseSpell, 2, 1), Is.True);
                ledger.SetTree(1, current);
                Assert.That(ledger.TreeOf(1), Is.EqualTo(current));
                Assert.That(history.Remaining(2, 15), Is.EqualTo(5));
                ledger.Reset();
                Assert.That(ledger.TreeOf(1), Is.EqualTo(default(SkillTreeState)));
                Assert.That(ledger.LevelOf(1), Is.EqualTo(1));
                Assert.That(ledger.XpOf(1), Is.Zero);
                Assert.That(history.Remaining(2, 15), Is.Zero);
            }
            finally { Object.DestroyImmediate(settings); }
        }

        [Test]
        public void IdleCast_IsDefaultEvenWithKitAndTree()
        {
            var tree = new SkillTreeState { Taken = 7, OptionBits = 5 };
            for (byte kit = 0; kit < BuyucuArena.UI.ClassPalette.KitCount; kit++)
                Assert.That(PlayerCaster.CastData.Create(0, kit, tree, Vector3.one, 42),
                    Is.EqualTo(default(PlayerCaster.CastData)));
            var cast = PlayerCaster.CastData.Create(4, 2, tree, Vector3.one, 42);
            Assert.That(cast.Mask, Is.EqualTo(4));
            Assert.That(cast.Kit, Is.EqualTo(2));
            Assert.That(cast.Taken, Is.EqualTo(tree.Taken));
            Assert.That(cast.Options, Is.EqualTo(tree.OptionBits));
            Assert.That(cast.Aim, Is.EqualTo(Vector3.one));
            Assert.That(cast.Sequence, Is.EqualTo(42));
        }
    }
}
