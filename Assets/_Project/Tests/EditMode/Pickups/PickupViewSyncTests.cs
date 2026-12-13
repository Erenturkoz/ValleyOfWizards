using System.Collections.Generic;
using BuyucuArena.Pickups;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Pickups
{
    public class PickupViewSyncTests
    {
        private const int AllPoints = (1 << PickupRules.PointCount) - 1;
        private const int AllCrates = (1 << PickupRules.CrateCount) - 1;
        private PickupViewSync _sync;
        private List<PickupChange> _changes;

        [SetUp]
        public void SetUp()
        {
            _sync = new PickupViewSync();
            _changes = new List<PickupChange>();
        }

        private static PotionDropSnapshot Drop(int crate, PotionKind kind) =>
            new() { CrateIndex = crate, Kind = kind, Position = PickupLayout.Crates[crate] };

        private List<PickupChange> Run(int points, int crates, List<PotionDropSnapshot> drops, bool live = true)
        {
            _changes.Clear();
            _sync.Sync(points, crates, drops, live, _changes);
            return _changes;
        }

        private static int Count(List<PickupChange> changes, PickupChangeKind kind)
        {
            int count = 0;
            foreach (var change in changes) if (change.Kind == kind) count++;
            return count;
        }

        [Test]
        public void RepeatedIdenticalState_GivesNoChange()
        {
            var drops = new List<PotionDropSnapshot> { Drop(3, PotionKind.Health) };
            Run(AllPoints, AllCrates & ~(1 << 3), drops);
            Assert.That(Run(AllPoints, AllCrates & ~(1 << 3), drops), Is.Empty);
        }

        [Test]
        public void InitialSnapshot_IsNotLive()
        {
            var drops = new List<PotionDropSnapshot> { Drop(2, PotionKind.Energy) };
            var changes = Run(AllPoints & ~1, AllCrates & ~(1 << 2), drops, live: false);
            Assert.That(changes, Is.Not.Empty);
            foreach (var change in changes) Assert.That(change.Live, Is.False);
            Assert.That(Count(changes, PickupChangeKind.CrateBroken), Is.EqualTo(1));
            Assert.That(Count(changes, PickupChangeKind.DropShown), Is.EqualTo(1));
            Assert.That(Count(changes, PickupChangeKind.PointHidden), Is.EqualTo(1));
        }

        [Test]
        public void PointTakenAndReturned_ReportsHideThenShow()
        {
            Run(AllPoints, AllCrates, new List<PotionDropSnapshot>());
            var taken = Run(AllPoints & ~(1 << 4), AllCrates, new List<PotionDropSnapshot>());
            Assert.That(taken.Count, Is.EqualTo(1));
            Assert.That(taken[0].Kind, Is.EqualTo(PickupChangeKind.PointHidden));
            Assert.That(taken[0].Index, Is.EqualTo(4));
            Assert.That(taken[0].Live, Is.True);
            var back = Run(AllPoints, AllCrates, new List<PotionDropSnapshot>());
            Assert.That(back.Count, Is.EqualTo(1));
            Assert.That(back[0].Kind, Is.EqualTo(PickupChangeKind.PointShown));
            Assert.That(back[0].Potion, Is.EqualTo(PickupRules.PointKind(4)));
        }

        [Test]
        public void DropRemoved_OtherCratesDropStays()
        {
            var both = new List<PotionDropSnapshot> { Drop(1, PotionKind.Health), Drop(7, PotionKind.Energy) };
            Run(AllPoints, AllCrates & ~(1 << 1) & ~(1 << 7), both);
            // Index 0 is removed; the remaining entry now sits at index 0 (the host-callback hazard).
            var changes = Run(AllPoints, AllCrates & ~(1 << 7), new List<PotionDropSnapshot> { Drop(7, PotionKind.Energy) });
            Assert.That(Count(changes, PickupChangeKind.DropHidden), Is.EqualTo(1));
            Assert.That(Count(changes, PickupChangeKind.DropShown), Is.Zero);
            foreach (var change in changes)
                if (change.Kind == PickupChangeKind.DropHidden) Assert.That(change.Index, Is.EqualTo(1));
        }

        [Test]
        public void SameCrateDroppingDifferentKindLater_ShowsAgainWithNewKind()
        {
            Run(AllPoints, AllCrates, new List<PotionDropSnapshot> { Drop(5, PotionKind.Health) });
            Run(AllPoints, AllCrates, new List<PotionDropSnapshot>());
            var changes = Run(AllPoints, AllCrates, new List<PotionDropSnapshot> { Drop(5, PotionKind.Energy) });
            Assert.That(changes.Count, Is.EqualTo(1));
            Assert.That(changes[0].Kind, Is.EqualTo(PickupChangeKind.DropShown));
            Assert.That(changes[0].Potion, Is.EqualTo(PotionKind.Energy));
        }

        [Test]
        public void KindChangeBetweenTwoSyncs_HidesThenShows()
        {
            Run(AllPoints, AllCrates, new List<PotionDropSnapshot> { Drop(5, PotionKind.Health) });
            var changes = Run(AllPoints, AllCrates, new List<PotionDropSnapshot> { Drop(5, PotionKind.Energy) });
            Assert.That(changes.Count, Is.EqualTo(2));
            Assert.That(changes[0].Kind, Is.EqualTo(PickupChangeKind.DropHidden));
            Assert.That(changes[1].Kind, Is.EqualTo(PickupChangeKind.DropShown));
        }

        [Test]
        public void CrateBrokenThenRestored_ReportsBothLive()
        {
            Run(AllPoints, AllCrates, new List<PotionDropSnapshot>());
            var broken = Run(AllPoints, AllCrates & ~(1 << 9), new List<PotionDropSnapshot>());
            Assert.That(broken.Count, Is.EqualTo(1));
            Assert.That(broken[0].Kind, Is.EqualTo(PickupChangeKind.CrateBroken));
            Assert.That(broken[0].Live, Is.True);
            var restored = Run(AllPoints, AllCrates, new List<PotionDropSnapshot>());
            Assert.That(restored[0].Kind, Is.EqualTo(PickupChangeKind.CrateRestored));
        }

        [Test]
        public void Reset_ReplaysEverythingAsNew()
        {
            Run(AllPoints, AllCrates, new List<PotionDropSnapshot>());
            _sync.Reset();
            Assert.That(Run(AllPoints, AllCrates, new List<PotionDropSnapshot>(), live: false), Is.Not.Empty);
        }
    }
}
