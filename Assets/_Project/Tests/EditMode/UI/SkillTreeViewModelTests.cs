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
        /// <summary>Q holds {1,2}, E {2,3}, F {3,4}; picking a spell another slot holds pushes that slot to its other one.</summary>
        private sealed class FakeContent : ITreeContent
        {
            private static readonly byte[][] Candidate = { null, null, new byte[] { 1, 2 }, new byte[] { 2, 3 }, new byte[] { 3, 4 } };

            public string NameOf(byte node) => "Düğüm " + node;
            public string DescribeEffect(byte node) => "Etki " + node;
            public string DescribeCost(byte node) => node == 6 ? "Bedel 6" : string.Empty;
            public int SlotOf(byte node) => node == 4 ? 0 : -1;
            public string BranchName(int branch) => "Dal " + branch;
            public byte[] Candidates(int slot) => slot >= 2 && slot <= 4 ? Candidate[slot] : new byte[0];
            public TreeBonuses BonusesFor(SkillTreeState state) => TreeBonuses.None;

            public byte SpellFor(int slot, SkillTreeState state) =>
                slot < 2 ? (byte)(10 + slot) : Candidate[slot][(int)((state.OptionBits >> (slot - 2)) & 1UL)];

            public bool TryChooseSpell(ref SkillTreeState state, int slot, byte option)
            {
                if (slot < 2 || slot > 4 || option > 1) return false;
                ulong bit = 1UL << (slot - 2);
                state.OptionBits = option == 1 ? state.OptionBits | bit : state.OptionBits & ~bit;
                var settled = new bool[5];
                settled[slot] = true;
                for (int u = 2; u <= 4; u++)
                {
                    if (settled[u]) continue;
                    bool conflict = false;
                    for (int t = 2; t <= 4; t++)
                        if (settled[t] && SpellFor(t, state) == SpellFor(u, state)) conflict = true;
                    if (!conflict) continue;
                    state.OptionBits ^= 1UL << (u - 2);
                    settled[u] = true;
                }
                return true;
            }

            public int ChangedSlots(SkillTreeState before, SkillTreeState after)
            {
                int mask = 0;
                for (int slot = 0; slot < 5; slot++)
                    if (SpellFor(slot, before) != SpellFor(slot, after)) mask |= 1 << slot;
                return mask;
            }
        }

        private readonly List<Object> _created = new();
        private readonly Dictionary<byte, SpellDefinition> _spells = new();
        private readonly FakeContent _content = new();

        [SetUp]
        public void SetUp()
        {
            string[] names = { "", "Bir", "İki", "Üç", "Dört" };
            for (byte id = 1; id <= 4; id++)
            {
                var spell = ScriptableObject.CreateInstance<SpellDefinition>();
                spell.Id = id;
                spell.DisplayName = names[id];
                _created.Add(spell);
                _spells[id] = spell;
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _created) Object.DestroyImmediate(asset);
            _created.Clear();
            _spells.Clear();
        }

        private SpellDefinition Lookup(byte id) => _spells.TryGetValue(id, out var spell) ? spell : null;

        private SkillTreeViewModel Model(SkillTreeState state, int level, bool dead = false) =>
            new SkillTreeViewModel(_content, Lookup, state, level, 0, dead);

        private static SkillTreeState Taken(params int[] nodes)
        {
            var state = default(SkillTreeState);
            foreach (int node in nodes) state.Taken |= 1UL << node;
            return state;
        }

        [Test]
        public void EmptyTree_OpensOnlyTheCentreNodes()
        {
            var model = Model(default, 5);

            Assert.That(model.Nodes.Count, Is.EqualTo(SkillTreeTopology.NodeCount));
            Assert.That(model.UnspentPoints, Is.EqualTo(SkillTreeRules.UnspentPoints(default, 5)));
            Assert.That(model.UnspentPoints, Is.GreaterThan(0));
            for (byte id = 0; id < SkillTreeTopology.NodeCount; id++)
            {
                var node = model.Node(id);
                if (SkillTreeTopology.IsRoot(id))
                {
                    Assert.That(node.State, Is.EqualTo(TreeNodeState.Takeable), "root " + id);
                    Assert.That(model.CanTake(id), Is.True);
                }
                else
                {
                    Assert.That(node.State, Is.EqualTo(TreeNodeState.Closed), "node " + id);
                    Assert.That(node.Closed, Is.EqualTo(TreeClosedReason.NotLinked));
                }
            }
        }

        [Test]
        public void TakenNode_OpensItsNeighbours()
        {
            var model = Model(Taken(0), 5);

            Assert.That(model.Node(0).State, Is.EqualTo(TreeNodeState.Taken));
            Assert.That(model.Node(1).State, Is.EqualTo(TreeNodeState.Takeable));
            Assert.That(model.Node(2).State, Is.EqualTo(TreeNodeState.Closed));
            Assert.That(model.TakenInBranch(0), Is.EqualTo(1));
            Assert.That(model.TakenInBranch(1), Is.Zero);
        }

        [Test]
        public void SpentPoints_CloseLinkedNodesAsNoPoints()
        {
            var state = default(SkillTreeState);
            int level = 3;
            while (SkillTreeRules.UnspentPoints(state, level) > 0)
            {
                bool took = false;
                for (byte id = 0; id < SkillTreeTopology.NodeCount && !took; id++) took = SkillTreeRules.TryTake(ref state, id, level);
                Assert.That(took, Is.True);
            }
            var model = Model(state, level);

            Assert.That(model.UnspentPoints, Is.Zero);
            Assert.That(model.PointsLabel, Is.EqualTo("Puan yok"));
            byte neighbourOfTaken = 255;
            for (byte id = 0; id < SkillTreeTopology.NodeCount; id++)
                if (model.Node(id).State == TreeNodeState.Closed && (SkillTreeTopology.NeighboursOf(id) & state.Taken) != 0) neighbourOfTaken = id;
            Assert.That(neighbourOfTaken, Is.Not.EqualTo(255));
            Assert.That(model.CanTake(neighbourOfTaken), Is.False);
            Assert.That(model.Node(neighbourOfTaken).Closed, Is.EqualTo(TreeClosedReason.NoPoints));
        }

        [Test]
        public void ThirdKeystone_IsClosedAsKeystoneLimit()
        {
            // Both keystones of the first branch, plus the node in front of a keystone of the second one.
            var state = Taken(0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 16, 17, 18, 19, 20, 21);
            var model = Model(state, 20);

            Assert.That(model.Keystones, Is.EqualTo(2));
            Assert.That(model.KeystoneText, Is.EqualTo("2/2"));
            Assert.That(model.Node(22).Closed, Is.EqualTo(TreeClosedReason.KeystoneLimit));
            Assert.That(model.Hover(22).Action, Does.Contain("En fazla 2"));
        }

        [Test]
        public void DistantThirdKeystone_SaysTheLimitAndOffersNoPath()
        {
            var state = Taken(0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10);
            var model = Model(state, 20);

            byte far = 32 + 10;
            Assert.That(model.Node(far).Closed, Is.EqualTo(TreeClosedReason.KeystoneLimit));
            var info = model.Hover(far);
            Assert.That(info.Action, Does.Contain("En fazla 2"));
            Assert.That(info.Path, Is.Zero);
            Assert.That(info.PathText, Is.Empty);
        }

        [Test]
        public void Choices_StartOnTheFirstCandidatesAndLockByLevel()
        {
            var model = Model(default, 5);

            Assert.That(model.Choices.Count, Is.EqualTo(3));
            var q = model.ChoiceFor(2);
            Assert.That(q.Locked, Is.False);
            Assert.That(q.Candidates[0].Selected, Is.True);
            Assert.That(q.Candidates[0].Name, Is.EqualTo("Bir"));
            Assert.That(q.Candidates[1].Selected, Is.False);
            var e = model.ChoiceFor(3);
            Assert.That(e.Locked, Is.True);
            Assert.That(e.LockLabel, Is.EqualTo("Level 7'de açılır"));
            Assert.That(e.Candidates[1].Note, Is.Empty, "no note on a locked slot");
        }

        [Test]
        public void Choice_NamesTheOtherSlotsItMoves()
        {
            var model = Model(default, 20);

            var pick = model.ChoiceFor(2).Candidates[1];
            Assert.That(pick.Note, Does.Contain("E slotunda İki yerine Üç gelir."));
            Assert.That(pick.Note, Does.Contain("F slotunda Üç yerine Dört gelir."));
            Assert.That(model.ChoiceFor(4).Candidates[1].Note, Is.Empty, "F to its second spell moves nobody");
        }

        [Test]
        public void SpellPreview_IsOnlyForAnotherUnlockedCandidate()
        {
            var model = Model(default, 20);

            var preview = model.PreviewSpell(2, 1);
            Assert.That(preview.Valid, Is.True);
            Assert.That(preview.Spell, Is.True);
            Assert.That(preview.Node, Is.Zero, "OptionBits index = slot - 2");
            Assert.That(preview.Option, Is.EqualTo(1));
            Assert.That(preview.ChangedSlots, Is.EqualTo(0b11100));
            Assert.That(model.PreviewSpell(2, 0).Valid, Is.False, "already chosen");
            Assert.That(Model(default, 5).PreviewSpell(3, 1).Valid, Is.False, "E still locked");
            Assert.That(model.PreviewSpell(0, 1).Valid, Is.False, "Sol is not a choice");
            Assert.That(model.PreviewSpell(2, 2).Valid, Is.False);
        }

        [Test]
        public void NodePreview_FollowsTheRules()
        {
            var model = Model(Taken(0, 1), 5);

            var take = model.PreviewNode(2, false);
            Assert.That(take.Valid, Is.True);
            Assert.That(take.Release, Is.False);
            Assert.That(take.Node, Is.EqualTo(2));

            var release = model.PreviewNode(1, true);
            Assert.That(release.Valid, Is.True);
            Assert.That(release.Released, Is.EqualTo(1UL << 1));

            Assert.That(model.PreviewNode(0, true).Valid, Is.False, "node 1 would lose its link");
            Assert.That(model.PreviewNode(40, false).Valid, Is.False, "not linked");
            Assert.That(model.PreviewNode(200, false).Valid, Is.False, "invalid id");
        }

        [Test]
        public void Hover_TakeableAndTakenSayWhatAClickDoes()
        {
            var model = Model(Taken(0, 1), 5);

            var take = model.Hover(2);
            Assert.That(take.Action, Does.StartWith("Sol tık"));
            Assert.That(take.Tone, Is.EqualTo(TreeTone.Good));
            Assert.That(take.Title, Is.EqualTo("Düğüm 2"));
            Assert.That(take.Subtitle, Is.EqualTo("Küçük düğüm · Dal 0"));
            Assert.That(take.Path, Is.Zero);

            Assert.That(model.Hover(1).Action, Does.StartWith("Sağ tık"));
            var refused = model.Hover(0);
            Assert.That(refused.Action, Is.EqualTo(SkillTreeViewModel.ReleaseRefusal));
            Assert.That(refused.Tone, Is.EqualTo(TreeTone.Bad));
            Assert.That(model.Hover(6).Cost, Is.EqualTo("Bedel 6"));
            Assert.That(model.Hover(6).Subtitle, Does.StartWith("Ana yetenek"));
            Assert.That(model.Hover(200), Is.Null);
        }

        [Test]
        public void Hover_DistantNodeLightsTheShortestPathWithItsCost()
        {
            var model = Model(default, 5);
            byte keystone = 6;

            var info = model.Hover(keystone);

            ulong expected = SkillTreeRules.PathTo(0, keystone);
            Assert.That(info.Path, Is.EqualTo(expected));
            Assert.That(info.PathCost, Is.EqualTo(7));
            Assert.That(info.Path & (1UL << keystone), Is.Not.Zero, "the target is on the path");
            Assert.That(info.PathText, Does.StartWith("7 puan"));
            Assert.That(info.PathText, Does.Contain(" puan eksik"), "level 5 cannot pay 7");
            Assert.That(info.Action, Does.StartWith("Kilitli"));
        }

        [Test]
        public void Hover_NodeNextToTheBuildShowsNoPath()
        {
            var model = Model(Taken(0), 5);
            Assert.That(model.Hover(1).Path, Is.Zero);

            var broke = Model(Taken(0), 1);
            var info = broke.Hover(1);
            Assert.That(info.Path, Is.Zero);
            Assert.That(info.Action, Does.Contain("Puanın yok").Or.Contain("Sol tık"));
        }

        [Test]
        public void LockHint_NamesTheSlotsAFreshChoiceLocks()
        {
            Assert.That(SkillTreeViewModel.LockHintFor(TreePreview.None), Is.Empty);
            var preview = new TreePreview(true, false, 0, 0, 0, 0b001100);
            Assert.That(SkillTreeViewModel.LockHintFor(preview), Is.EqualTo("Q, E: 5 sn bekleme"));
            Assert.That(SkillTreeViewModel.LockHintFor(new TreePreview(true, false, 0, 0, 0, 0)), Is.Empty);
        }

        [Test]
        public void Dead_IsCarriedForTheHeader()
        {
            Assert.That(Model(default, 16, dead: true).Dead, Is.True);
            Assert.That(Model(default, 16).Dead, Is.False);
            Assert.That(Model(default, 16, dead: true).Node(0).State, Is.EqualTo(TreeNodeState.Takeable), "editing works while dead");
        }

        [Test]
        public void Acknowledges_MatchesOnlyThePredictedResult()
        {
            var before = Taken(0);
            Assert.That(SkillTreeScreen.Acknowledges(new TreePreview(true, false, 1, 0, 0, 0), before, Taken(0, 1)), Is.True);
            Assert.That(SkillTreeScreen.Acknowledges(new TreePreview(true, false, 1, 0, 0, 0), before, Taken(0, 2)), Is.False);
            Assert.That(SkillTreeScreen.Acknowledges(new TreePreview(true, true, 0, 0, 1UL, 0), before, default), Is.True);
            Assert.That(SkillTreeScreen.Acknowledges(TreePreview.None, before, Taken(0, 1)), Is.False);

            var after = before;
            after.OptionBits = 1UL << 1;
            var spell = new TreePreview(true, false, 1, 1, 0, 0, spell: true);
            Assert.That(SkillTreeScreen.Acknowledges(spell, before, after), Is.True);
            Assert.That(SkillTreeScreen.Acknowledges(spell, before, Taken(0, 3)), Is.False, "a node change is not a spell choice");
        }
    }
}
