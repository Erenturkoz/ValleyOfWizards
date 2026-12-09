using System.Collections.Generic;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.UI
{
    public sealed class SkillTreeViewModelTests
    {
        private readonly List<Object> _created = new();
        private SkillTreeAsset _tree;
        private SpellCatalog _catalog;

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private SpellModifier Mod(string name)
        {
            var mod = Make<SpellModifier>();
            mod.DisplayName = name;
            mod.Description = name + " açıklaması.";
            return mod;
        }

        private SpellDefinition Spell(byte id, string name)
        {
            var spell = Make<SpellDefinition>();
            spell.Id = id;
            spell.DisplayName = name;
            return spell;
        }

        [SetUp]
        public void SetUp()
        {
            var a = Mod("Hızlı");
            var b = Mod("İri");
            _tree = Make<SkillTreeAsset>();
            // Columns: Sol (spell 1), Sağ (2), Q {3,4}, E {3,5}, F {4,6}. Ids: Sol 0-1-2, Sağ 3, Q 4-5, E 6, F 7.
            _tree.Configure(new[]
            {
                new SkillTreeAsset.Column { FixedSpell = 1 },
                new SkillTreeAsset.Column { FixedSpell = 2 },
                new SkillTreeAsset.Column { SpellCandidates = new byte[] { 3, 4 }, CandidateNames = new[] { "Üç", "Dört" } },
                new SkillTreeAsset.Column { SpellCandidates = new byte[] { 3, 5 }, CandidateNames = new[] { "Üç", "Beş" } },
                new SkillTreeAsset.Column { SpellCandidates = new byte[] { 4, 6 }, CandidateNames = new[] { "Dört", "Altı" } }
            }, new[]
            {
                new SkillTreeAsset.Node { Id = 0, Column = 0, Row = 0, Option0 = a, Option1 = b },
                new SkillTreeAsset.Node { Id = 1, Column = 0, Row = 1, Option0 = a, Option1 = b },
                new SkillTreeAsset.Node { Id = 2, Column = 0, Row = 2, Option0 = a, Option1 = b },
                new SkillTreeAsset.Node { Id = 3, Column = 1, Row = 0, Option0 = a, Option1 = b },
                new SkillTreeAsset.Node { Id = 4, Column = 2, Row = 0 },
                new SkillTreeAsset.Node { Id = 5, Column = 2, Row = 1, Option0 = a, Option1 = b },
                new SkillTreeAsset.Node { Id = 6, Column = 3, Row = 0 },
                new SkillTreeAsset.Node { Id = 7, Column = 4, Row = 0 }
            });
            _catalog = Make<SpellCatalog>();
            _catalog.SetSpells(new[]
            {
                Spell(1, "Bir"), Spell(2, "İki"), Spell(3, "Üç"), Spell(4, "Dört"), Spell(5, "Beş"), Spell(6, "Altı"),
                Spell(8, "Meteor")
            });
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _created) Object.DestroyImmediate(asset);
            _created.Clear();
        }

        private static SkillTreeState State(params (int Node, int Option)[] taken)
        {
            var state = default(SkillTreeState);
            foreach (var (node, option) in taken)
            {
                state.Taken |= 1UL << node;
                if (option == 1) state.OptionBits |= 1UL << node;
            }
            return state;
        }

        private SkillTreeViewModel Model(SkillTreeState state, int level, bool dead = false) =>
            new SkillTreeViewModel(_tree, _catalog, state, level, 8, dead);

        [Test]
        public void EmptyTree_ShowsAvailableRootsPrerequisiteLocksAndLevelLocks()
        {
            var model = Model(default, 3);

            Assert.That(model.UnspentPoints, Is.EqualTo(2));
            Assert.That(model.PointsLabel, Is.EqualTo("2 puan"));
            Assert.That(model.Option(0, 0).State, Is.EqualTo(TreeOptionState.Available));
            Assert.That(model.Option(0, 0).StateLabel, Is.EqualTo("Al · 1 puan"));
            Assert.That(model.Option(1, 1).State, Is.EqualTo(TreeOptionState.LockedPrerequisite));
            Assert.That(model.Option(4, 0).State, Is.EqualTo(TreeOptionState.Available), "Q opens at level 3");
            Assert.That(model.Option(6, 0).State, Is.EqualTo(TreeOptionState.LockedLevel));
            Assert.That(model.Option(6, 0).StateLabel, Is.EqualTo("Lv 7"));
            Assert.That(model.Option(7, 1).StateLabel, Is.EqualTo("Lv 12"));
        }

        [Test]
        public void Columns_HaveKeysSlotLockLabelsAndCurrentSpell()
        {
            var model = Model(State((4, 1)), 3);

            Assert.That(model.ColumnViews.Count, Is.EqualTo(5));
            Assert.That(model.ColumnViews[0].Key, Is.EqualTo("Sol tık"));
            Assert.That(model.ColumnViews[0].SpellName, Is.EqualTo("Bir"));
            Assert.That(model.ColumnViews[2].Locked, Is.False);
            Assert.That(model.ColumnViews[2].SpellName, Is.EqualTo("Dört"));
            Assert.That(model.ColumnViews[3].Locked, Is.True);
            Assert.That(model.ColumnViews[3].LockLabel, Is.EqualTo("E — Level 7"));
            Assert.That(model.ColumnViews[4].LockLabel, Is.EqualTo("F — Level 12"));
            Assert.That(Model(default, 1).ColumnViews[2].LockLabel, Is.EqualTo("Q — Level 3"));
            Assert.That(model.ColumnViews[2].Nodes[0].IsSpellChoice, Is.True);
            Assert.That(model.Option(4, 0).Spell.DisplayName, Is.EqualTo("Üç"));
            Assert.That(model.Option(4, 0).Title, Is.EqualTo("Üç"));
            Assert.That(model.Option(0, 1).Title, Is.EqualTo("İri"));
            Assert.That(model.Option(0, 1).Description, Is.EqualTo(_tree.Describe(0, 1)));
        }

        [Test]
        public void TakenNode_ShowsTakenAndFreeSwitchAndOpensTheNextRow()
        {
            var model = Model(State((0, 0)), 3);

            Assert.That(model.Node(0).Taken, Is.True);
            Assert.That(model.Option(0, 0).State, Is.EqualTo(TreeOptionState.Taken));
            Assert.That(model.Option(0, 0).StateLabel, Is.EqualTo("Alındı"));
            Assert.That(model.Option(0, 1).State, Is.EqualTo(TreeOptionState.Switch));
            Assert.That(model.Option(0, 1).CanTake, Is.True);
            Assert.That(model.Option(1, 0).State, Is.EqualTo(TreeOptionState.Available));
            Assert.That(model.Option(2, 0).State, Is.EqualTo(TreeOptionState.LockedPrerequisite));
        }

        [Test]
        public void NoPointsLeft_ShowsUnaffordableButSwitchStaysFree()
        {
            var model = Model(State((0, 0)), 2);

            Assert.That(model.UnspentPoints, Is.Zero);
            Assert.That(model.PointsLabel, Is.EqualTo("Puan yok"));
            Assert.That(model.Option(1, 0).State, Is.EqualTo(TreeOptionState.Unaffordable));
            Assert.That(model.Option(1, 0).StateLabel, Is.EqualTo("Puan yok"));
            Assert.That(model.Option(1, 0).CanTake, Is.False);
            Assert.That(model.Option(0, 1).State, Is.EqualTo(TreeOptionState.Switch));
        }

        [Test]
        public void CandidateUsedInAnotherSlot_IsShownUnavailableWithItsSlot()
        {
            // Q holds spell 3; E's candidate 3 is unavailable, its other candidate is fine.
            var model = Model(State((4, 0)), 7);

            Assert.That(model.Option(6, 0).State, Is.EqualTo(TreeOptionState.SpellInUse));
            Assert.That(model.Option(6, 0).StateLabel, Is.EqualTo("Q slotunda"));
            Assert.That(model.Option(6, 0).CanTake, Is.False);
            Assert.That(model.Option(6, 1).State, Is.EqualTo(TreeOptionState.Available));
        }

        [Test]
        public void ReleasePreview_CascadesBelowAndPutsTheSlotOnCooldown()
        {
            var model = Model(State((0, 0), (1, 1), (2, 0)), 5);

            var preview = model.Preview(1, 1, release: true);

            Assert.That(preview.Valid, Is.True);
            Assert.That(preview.Releases(1), Is.True);
            Assert.That(preview.Releases(2), Is.True);
            Assert.That(preview.Releases(0), Is.False);
            Assert.That(SkillTreeViewModel.ReleasedCount(preview), Is.EqualTo(2));
            Assert.That(preview.ChangedSlots, Is.EqualTo(1));
            Assert.That(SkillTreeViewModel.CooldownHintFor(preview), Is.EqualTo("Sol tık: 5 sn bekleme"));
        }

        [Test]
        public void SwitchingTheSlotSpell_PreviewsClearingItsUpgrades()
        {
            var model = Model(State((4, 0), (5, 1)), 4);

            var preview = model.Preview(4, 1, release: false);

            Assert.That(preview.Valid, Is.True);
            Assert.That(preview.Releases(5), Is.True);
            Assert.That(preview.Releases(4), Is.False);
            Assert.That(SkillTreeViewModel.CooldownHintFor(preview), Is.EqualTo("Q: 5 sn bekleme"));
        }

        [Test]
        public void TakePreview_IsInvalidForLockedOrUnaffordableOptions()
        {
            Assert.That(Model(default, 3).Preview(6, 0, false).Valid, Is.False, "E locked by level");
            Assert.That(Model(State((0, 0)), 2).Preview(1, 0, false).Valid, Is.False, "no points");
            Assert.That(Model(default, 3).Preview(0, 0, true).Valid, Is.False, "nothing to release");
            Assert.That(SkillTreeViewModel.CooldownHintFor(TreePreview.None), Is.Empty);
        }

        [Test]
        public void HoverPreview_TakenCardPreviewsReleaseOtherCardsPreviewTake()
        {
            var model = Model(State((0, 0), (1, 0)), 5);

            Assert.That(SkillTreeScreen.PreviewFor(model, ((byte)0, (byte)0)).Release, Is.True);
            Assert.That(SkillTreeScreen.PreviewFor(model, ((byte)0, (byte)0)).Releases(1), Is.True);
            var alternate = SkillTreeScreen.PreviewFor(model, ((byte)0, (byte)1));
            Assert.That(alternate.Valid, Is.True);
            Assert.That(alternate.Release, Is.False, "the untaken alternative previews a switch, not a release");
            Assert.That(SkillTreeScreen.PreviewFor(model, ((byte)2, (byte)1)).Release, Is.False);
            Assert.That(SkillTreeScreen.PreviewFor(model, ((byte)2, (byte)1)).Valid, Is.True);
            Assert.That(SkillTreeScreen.PreviewFor(model, null).Valid, Is.False);
        }

        [Test]
        public void DeadAndUltimate_AreCarriedForTheHeader()
        {
            var model = Model(default, 16, dead: true);

            Assert.That(model.Dead, Is.True);
            Assert.That(model.Ultimate.DisplayName, Is.EqualTo("Meteor"));
            Assert.That(model.UltimateUnlocked, Is.True);
            Assert.That(Model(default, 14).UltimateUnlocked, Is.False);
            Assert.That(model.Option(7, 0).State, Is.EqualTo(TreeOptionState.Available), "editing works while dead");
        }
    }
}
