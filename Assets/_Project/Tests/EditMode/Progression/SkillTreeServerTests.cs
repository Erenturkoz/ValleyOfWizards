using BuyucuArena.Progression;
using BuyucuArena.Spells;
using BuyucuArena.Player;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Progression
{
    public sealed class SkillTreeServerTests
    {
        private SkillTreeAsset _tree;
        private SpellModifier _first;
        private SpellModifier _second;
        private SkillTreeState _state;
        private SkillCooldownState _cooldowns;

        [SetUp]
        public void SetUp()
        {
            _first = ScriptableObject.CreateInstance<SpellModifier>();
            _second = ScriptableObject.CreateInstance<SpellModifier>();
            _first.CooldownMultiplier = 0.8f;
            _second.DamageMultiplier = 1.2f;
            _tree = ScriptableObject.CreateInstance<SkillTreeAsset>();
            _tree.Configure(new[] {
                new SkillTreeAsset.Column { FixedSpell = 1 },
                new SkillTreeAsset.Column { FixedSpell = 2 },
                new SkillTreeAsset.Column { SpellCandidates = new byte[] { 3, 4 } },
                new SkillTreeAsset.Column { SpellCandidates = new byte[] { 3, 5 } },
                new SkillTreeAsset.Column { SpellCandidates = new byte[] { 4, 6 } }
            }, new[] {
                new SkillTreeAsset.Node { Id = 0, Column = 0, Row = 0, Option0 = _first, Option1 = _second },
                new SkillTreeAsset.Node { Id = 1, Column = 1, Row = 0, Option0 = _first, Option1 = _second },
                new SkillTreeAsset.Node { Id = 2, Column = 2, Row = 0 },
                new SkillTreeAsset.Node { Id = 3, Column = 3, Row = 0 },
                new SkillTreeAsset.Node { Id = 4, Column = 4, Row = 0 },
                new SkillTreeAsset.Node { Id = 5, Column = 2, Row = 1, Option0 = _first, Option1 = _second }
            });
            _state = default;
            _cooldowns = new SkillCooldownState();
        }
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_tree);
            Object.DestroyImmediate(_first);
            Object.DestroyImmediate(_second);
        }
        private bool Take(byte node, byte option = 0, int level = 20, int requestedClass = 0) =>
            SkillTreeAuthority.Handle(_tree, 0, requestedClass, level, ref _state, _cooldowns, node, option);
        private bool Release(byte node) =>
            SkillTreeAuthority.Handle(_tree, 0, 0, 20, ref _state, _cooldowns, node, 0, true);

        [TestCase(0, "Fire")]
        [TestCase(1, "Frost")]
        [TestCase(2, "Storm")]
        [TestCase(3, "Water")]
        [TestCase(4, "Earth")]
        public void EveryClass_CanSpendAllItsPointsInItsOwnTree(int playerClass, string name)
        {
            var kit = UnityEditor.AssetDatabase.LoadAssetAtPath<SpellKit>(
                "Assets/_Project/Spells/Kits/" + name + "Kit.asset");
            Assert.That(kit, Is.Not.Null);
            var nodes = kit.Tree.BuildLayout().Nodes;
            // Repeated passes: a node opens once the one above it is taken.
            for (int pass = 0; pass < nodes.Count; pass++)
                foreach (var node in nodes)
                    for (byte option = 0; option < 2; option++)
                        if ((_state.Taken & (1UL << node.Id)) == 0)
                            SkillTreeAuthority.Handle(kit.Tree, playerClass, playerClass, 20,
                                ref _state, _cooldowns, node.Id, option);
            Assert.That(SkillTreeRules.UnspentPoints(_state, 20), Is.Zero);
        }
        [TestCase(0, 0, 20, 1)] // Wrong class.
        [TestCase(255, 0, 20, 0)]
        [TestCase(0, 2, 20, 0)]
        [TestCase(0, 0, 1, 0)] // No points.
        [TestCase(2, 0, 2, 0)] // Locked Q despite an available point.
        [TestCase(5, 0, 20, 0)] // Missing prerequisite.
        public void InvalidRequest_IsIgnored(byte node, byte option, int level, int requestedClass)
        {
            Assert.That(Take(node, option, level, requestedClass), Is.False);
            Assert.That(_state.Taken, Is.Zero);
            Assert.That(_state.OptionBits, Is.Zero);
            Assert.That(_cooldowns.Remaining(0, 1), Is.Zero);
        }
        [Test]
        public void Take_WithTwoSecondsRemaining_LocksForFive()
        {
            _cooldowns.Record(0, 1, 2f);
            Assert.That(Take(0), Is.True);
            Assert.That(_cooldowns.Remaining(0, 1), Is.EqualTo(5f));
        }
        [Test]
        public void TakeReleaseTake_WithinOneSecond_CannotSkipLock()
        {
            Assert.That(Take(2), Is.True);
            _cooldowns.Advance(0.4f);
            Assert.That(Release(2), Is.True);
            _cooldowns.Advance(0.4f);
            Assert.That(Take(2), Is.True);
            Assert.That(_cooldowns.Remaining(2, 3), Is.GreaterThanOrEqualTo(4f));
        }
        [Test]
        public void MoveIceLance_FromQToE_PreservesTwelveSeconds()
        {
            Assert.That(Take(2), Is.True);
            _cooldowns.Advance(5f);
            _cooldowns.Record(2, 3, 12f);
            Assert.That(Release(2), Is.True);
            Assert.That(Take(3), Is.True);
            Assert.That(_cooldowns.Remaining(3, 3), Is.GreaterThanOrEqualTo(12f));
        }
        [Test]
        public void DuplicateSpell_IsRejectedWithoutSpendingOrLockingDestination()
        {
            Assert.That(Take(2), Is.True);
            var before = _state;
            Assert.That(Take(3), Is.False);
            Assert.That(_state, Is.EqualTo(before));
            Assert.That(_cooldowns.Remaining(3, 0), Is.Zero);
        }
        [Test]
        public void ChangeSpell_RefundsDescendants_AndModifiersFollowColumn()
        {
            Assert.That(Take(2), Is.True);
            Assert.That(Take(5), Is.True);
            Assert.That(_tree.ModifiersFor(2, _state), Does.Contain(_first));
            Assert.That(_tree.ModifiersFor(0, _state), Is.Empty);
            Assert.That(Take(2, 1), Is.True);
            Assert.That(SkillTreeRules.SpentPoints(_state), Is.EqualTo(1));
            Assert.That(_tree.ModifiersFor(2, _state), Is.Empty);
            Assert.That(_tree.SpellFor(2, _state), Is.EqualTo(4));
        }
        [Test]
        public void Reconcile_RestoresSlotAndRemovedSpellHistory_ForReplay()
        {
            Assert.That(Take(2), Is.True);
            _cooldowns.Record(2, 3, 12f);
            Assert.That(Release(2), Is.True);
            var snapshot = _cooldowns.Capture();
            var predicted = new SkillCooldownState();
            predicted.Restore(snapshot);
            predicted.Advance(1f);
            predicted.Change(3, 0, 3);
            Assert.That(predicted.Remaining(3, 3), Is.EqualTo(11f).Within(0.001f));
            // Restore must copy; replay cannot mutate a buffered reconcile snapshot.
            predicted.Restore(snapshot);
            Assert.That(predicted.Remaining(2, 3), Is.EqualTo(12f));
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

        [Test]
        public void Capture_ReusesBuffers_RemovesExpiredSpells_AndRestoreOwnsItsCopy()
        {
            _cooldowns.Record(0, 1, 2f);
            _cooldowns.Record(2, 3, 12f);
            var first = _cooldowns.Capture();
            var restored = new SkillCooldownState();
            restored.Restore(first);
            _cooldowns.Advance(3f);
            var next = _cooldowns.Capture();
            Assert.That(next.Slots, Is.SameAs(first.Slots));
            Assert.That(next.Spells, Is.SameAs(first.Spells));
            Assert.That(next.Spells.Count, Is.EqualTo(1));
            Assert.That(next.Spells[0].Id, Is.EqualTo(3));
            Assert.That(next.Spells[0].Remaining, Is.EqualTo(9f));
            Assert.That(restored.Remaining(0, 1), Is.EqualTo(2f));
            Assert.That(restored.Remaining(2, 3), Is.EqualTo(12f));
            _cooldowns.Reset();
            var empty = _cooldowns.Capture();
            Assert.That(empty.Spells, Is.Empty);
            restored.Restore(empty);
            Assert.That(restored.Remaining(2, 3), Is.Zero);
        }

        [Test]
        public void Reset_ClearsTree()
        {
            var settings = ScriptableObject.CreateInstance<ProgressionSettings>();
            try
            {
                var ledger = new ProgressionLedger(settings.BuildRules());
                ledger.Join(1);
                ledger.AddXp(1, 3000);
                Assert.That(Take(2), Is.True);
                ledger.SetTree(1, _state);
                ledger.CooldownsOf(1).Record(2, 3, 12f);
                ledger.Reset();
                Assert.That(ledger.TreeOf(1).Taken, Is.Zero);
                Assert.That(ledger.TreeOf(1).OptionBits, Is.Zero);
                Assert.That(ledger.LevelOf(1), Is.EqualTo(1));
                Assert.That(ledger.XpOf(1), Is.Zero);
                Assert.That(SkillTreeRules.UnspentPoints(ledger.TreeOf(1), ledger.LevelOf(1)), Is.Zero);
                Assert.That(ledger.CooldownsOf(1).Remaining(2, 3), Is.Zero);
            }
            finally { Object.DestroyImmediate(settings); }
        }
        [Test]
        public void EliminatedPlayer_CanStillEdit_AndKeepsTreeAndCooldownHistory()
        {
            var settings = ScriptableObject.CreateInstance<ProgressionSettings>();
            try
            {
                var ledger = new ProgressionLedger(settings.BuildRules());
                ledger.Join(1);
                ledger.AddXp(1, 3000);
                ledger.SetEliminated(1);
                var state = ledger.TreeOf(1);
                Assert.That(SkillTreeAuthority.Handle(_tree, 0, 0, ledger.LevelOf(1), ref state,
                    ledger.CooldownsOf(1), 2, 0), Is.True);
                ledger.SetTree(1, state);
                Assert.That(ledger.TreeOf(1).Taken, Is.EqualTo(1UL << 2));
                Assert.That(ledger.CooldownsOf(1).Remaining(2, 3), Is.EqualTo(5f));
            }
            finally { Object.DestroyImmediate(settings); }
        }
    }
}
