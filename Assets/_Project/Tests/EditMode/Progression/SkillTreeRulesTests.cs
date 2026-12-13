using System.Linq;
using BuyucuArena.Progression;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Progression
{
    public class SkillTreeRulesTests
    {
        [Test] public void Graph_MatchesCountsReachabilityDistancesAndBridges()
        {
            var ids = Enumerable.Range(0, 48).Select(i => (byte)i).ToArray();
            Assert.That(ids.Count(i => SkillTreeTopology.KindOf(i) == TreeNodeKind.Small), Is.EqualTo(30));
            Assert.That(ids.Count(i => SkillTreeTopology.KindOf(i) == TreeNodeKind.Notable), Is.EqualTo(12));
            Assert.That(ids.Count(i => SkillTreeTopology.KindOf(i) == TreeNodeKind.Keystone), Is.EqualTo(6));
            foreach (byte a in ids)
            {
                Assert.That(SkillTreeRules.PathTo(0, a), Is.Not.Zero);
                if (SkillTreeTopology.KindOf(a) == TreeNodeKind.Keystone)
                    Assert.That(SkillTreeRules.SpentPoints(new SkillTreeState { Taken = SkillTreeRules.PathTo(0, a) }), Is.EqualTo(7));
                foreach (byte b in ids.Where(b => b != a))
                {
                    Assert.That((SkillTreeTopology.NeighboursOf(a) & (1UL << b)) != 0,
                        Is.EqualTo((SkillTreeTopology.NeighboursOf(b) & (1UL << a)) != 0));
                    Assert.That(Vector2.Distance(SkillTreeTopology.PositionOf(a), SkillTreeTopology.PositionOf(b)), Is.GreaterThanOrEqualTo(0.12f));
                }
            }
            foreach (var edge in SkillTreeTopology.Edges)
                Assert.That(SkillTreeTopology.NeighboursOf(edge.A) & (1UL << edge.B), Is.Not.Zero);
            for (int b = 0; b < 3; b++)
                Assert.That(SkillTreeTopology.NeighboursOf((byte)(b * 16 + 14)) & (1UL << (((b + 1) % 3) * 16 + 12)), Is.Not.Zero);
        }

        [Test] public void Take_RequiresPointLinkAndAtMostTwoKeystones()
        {
            SkillTreeState s = default;
            Assert.That(SkillTreeRules.TryTake(ref s, 0, 1), Is.False);
            Assert.That(SkillTreeRules.TryTake(ref s, 1, 20), Is.False);
            TakePath(ref s, 6);
            TakePath(ref s, 10);
            Assert.That(SkillTreeRules.Keystones(s), Is.EqualTo(2));
            for (byte n = 16; n <= 21; n++) Assert.That(SkillTreeRules.TryTake(ref s, n, 20), Is.True);
            var before = s;
            Assert.That(SkillTreeRules.TryTake(ref s, 22, 20), Is.False);
            Assert.That(s, Is.EqualTo(before));
        }

        [Test] public void Graph_UsesTheExactPolarLayoutAndOnlyTheSpecifiedEdges()
        {
            float[] radii = { .16f,.30f,.44f,.56f,.70f,.84f,1,.56f,.70f,.84f,1,.66f,.80f,.66f,.80f,.72f };
            float[] angles = { 0,0,0,-20,-16,-14,-13,20,16,14,13,-38,-46,38,46,0 };
            int[][] links = { new[] {1}, new[] {0,2}, new[] {1,3,7}, new[] {2,4,11}, new[] {3,5,15},
                new[] {4,6}, new[] {5}, new[] {2,8,13}, new[] {7,9,15}, new[] {8,10}, new[] {9},
                new[] {3,12}, new[] {11}, new[] {7,14}, new[] {13}, new[] {4,8} };
            Assert.That(SkillTreeTopology.Edges.Count, Is.EqualTo(51));
            for (byte id = 0; id < 48; id++)
            {
                int local = id % 16, branch = id / 16;
                float angle = (90 + 120 * branch + angles[local]) * Mathf.Deg2Rad;
                var expected = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radii[local];
                Assert.That(Vector2.Distance(SkillTreeTopology.PositionOf(id), expected), Is.LessThan(0.00001));
                Assert.That(SkillTreeTopology.IsRoot(id), Is.EqualTo(local == 0));
                ulong neighbours = 0;
                foreach (int other in links[local]) neighbours |= 1UL << (branch * 16 + other);
                if (local == 14) neighbours |= 1UL << (((branch + 1) % 3) * 16 + 12);
                if (local == 12) neighbours |= 1UL << (((branch + 2) % 3) * 16 + 14);
                Assert.That(SkillTreeTopology.NeighboursOf(id), Is.EqualTo(neighbours));
            }
        }

        [Test] public void LevelTwenty_CannotSpendMoreThanNineteenPoints()
        {
            SkillTreeState state = default;
            for (int pass = 0; pass < 48; pass++)
                for (byte n = 0; n < 48; n++) SkillTreeRules.TryTake(ref state, n, 20);
            Assert.That(SkillTreeRules.SpentPoints(state), Is.EqualTo(19));
            Assert.That(SkillTreeRules.UnspentPoints(state, 20), Is.Zero);
        }

        [Test] public void Release_PreservesConnectivityIncludingLoops()
        {
            SkillTreeState s = default;
            foreach (byte n in new byte[] { 0, 1, 2, 3, 4, 15, 8, 7 })
                Assert.That(SkillTreeRules.TryTake(ref s, n, 20), Is.True);
            Assert.That(SkillTreeRules.TryRelease(ref s, 1), Is.False);
            Assert.That(SkillTreeRules.TryRelease(ref s, 4), Is.True);
            Assert.That(SkillTreeRules.TryRelease(ref s, 15), Is.True);
            Assert.That(SkillTreeRules.TryRelease(ref s, 7), Is.False);
            Assert.That(SkillTreeRules.TryRelease(ref s, 8), Is.True);
        }

        [Test] public void InvalidIds_AreRefusedWithoutShiftWrapping()
        {
            SkillTreeState s = default;
            for (int n = 48; n < 256; n++)
            {
                Assert.That(SkillTreeRules.TryTake(ref s, (byte)n, 20), Is.False);
                Assert.That(SkillTreeRules.TryRelease(ref s, (byte)n), Is.False);
                Assert.That(SkillTreeRules.PathTo(0, (byte)n), Is.Zero);
            }
            Assert.That(s, Is.EqualTo(default(SkillTreeState)));
        }

        [Test] public void Path_IsDeterministicAndEachGreedyStepIsTakeable()
        {
            for (byte target = 0; target < 48; target++)
            {
                SkillTreeState s = default;
                ulong path = SkillTreeRules.PathTo(0, target);
                Assert.That(path, Is.EqualTo(SkillTreeRules.PathTo(0, target)));
                while (path != 0)
                {
                    byte next = Enumerable.Range(0, 48).Select(i => (byte)i)
                        .First(i => (path & (1UL << i)) != 0 && SkillTreeRules.CanTake(s, i, 20));
                    Assert.That(SkillTreeRules.TryTake(ref s, next, 20), Is.True);
                    path &= ~(1UL << next);
                }
                Assert.That(SkillTreeRules.PathTo(s.Taken, target), Is.Zero);
            }
        }

        [TestCase(-1, 0)] [TestCase(1, 0)] [TestCase(2, 1)] [TestCase(20, 19)] [TestCase(21, 19)]
        public void PointsAt_Clamps(int level, int points) => Assert.That(SkillTreeRules.PointsAt(level), Is.EqualTo(points));

        [TestCase(0, 1, true)] [TestCase(1, 1, true)] [TestCase(2, 2, false)] [TestCase(2, 3, true)]
        [TestCase(3, 6, false)] [TestCase(3, 7, true)] [TestCase(4, 11, false)] [TestCase(4, 12, true)]
        [TestCase(5, 14, false)] [TestCase(5, 15, true)] [TestCase(-1, 20, false)] [TestCase(6, 20, false)]
        public void Slots_OpenAtFixedLevels(int slot, int level, bool expected) =>
            Assert.That(SkillTreeRules.SlotUnlocked(slot, level), Is.EqualTo(expected));

        internal static void TakePath(ref SkillTreeState s, byte target)
        {
            ulong path = SkillTreeRules.PathTo(s.Taken, target);
            while (path != 0)
            {
                bool moved = false;
                for (byte n = 0; n < 48; n++)
                    if ((path & (1UL << n)) != 0 && SkillTreeRules.TryTake(ref s, n, 20))
                    { path &= ~(1UL << n); moved = true; break; }
                Assert.That(moved, Is.True);
            }
        }
    }
}
