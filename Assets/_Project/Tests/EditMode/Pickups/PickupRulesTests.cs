using BuyucuArena.Pickups;
using NUnit.Framework;

namespace BuyucuArena.Tests.Pickups
{
    public class PickupRulesTests
    {
        [TestCase(0, 1500u)]
        [TestCase(4, 900u)]
        public void Point_ReturnsAtExactDeadline(int index, uint ticks)
        {
            var rules = new PickupRules(1d / 60d);
            Assert.That(rules.TakePoint(index, 100), Is.True);
            Assert.That(rules.TakePoint(index, 100), Is.False);
            rules.Tick(100 + ticks - 1, 0);
            Assert.That(rules.AvailableMask & (1 << index), Is.Zero);
            rules.Tick(100 + ticks, 0);
            Assert.That(rules.AvailableMask & (1 << index), Is.Not.Zero);
        }
        [Test]
        public void Drop_ExpiresAt600Ticks()
        {
            var rules = new PickupRules(1d / 60d);
            rules.AddDrop(0, 100);
            rules.Tick(699, 0);
            Assert.That(rules.DropMask, Is.EqualTo(1));
            rules.Tick(700, 0);
            Assert.That(rules.DropMask, Is.Zero);
        }
        [Test]
        public void Crate_WaitsUntilFirstFreeTickAfter3600()
        {
            var rules = new PickupRules(1d / 60d);
            Assert.That(rules.BreakCrate(0, 100), Is.True);
            Assert.That(rules.BreakCrate(0, 100), Is.False);
            rules.Tick(3699, 0);
            Assert.That(rules.IntactMask & 1, Is.Zero);
            rules.Tick(3700, 1);
            rules.Tick(3800, 1);
            Assert.That(rules.IntactMask & 1, Is.Zero);
            rules.Tick(3801, 0);
            Assert.That(rules.IntactMask & 1, Is.EqualTo(1));
        }
        [TestCase(0f, true)]
        [TestCase(0.19999f, true)]
        [TestCase(0.20f, false)]
        [TestCase(1f, false)]
        public void DropRoll_HasStrictBoundary(float roll, bool expected) =>
            Assert.That(PickupRules.ShouldDrop(roll), Is.EqualTo(expected));
        [Test]
        public void Reset_MakesAllAvailableAndRemovesDrops()
        {
            var rules = new PickupRules(1d / 60d);
            rules.TakePoint(0, 1); rules.BreakCrate(0, 1); rules.AddDrop(0, 1);
            rules.Reset();
            rules.Tick(2, 0);
            Assert.That(rules.AvailableMask, Is.EqualTo(511));
            Assert.That(rules.IntactMask, Is.EqualTo(4095));
            Assert.That(rules.DropMask, Is.Zero);
        }
        [Test]
        public void AllTimers_WorkAcrossTickWrap()
        {
            var rules = new PickupRules(1d / 60d);
            uint start = uint.MaxValue - 100;
            rules.TakePoint(0, start); rules.TakePoint(4, start);
            rules.BreakCrate(0, start); rules.AddDrop(0, start);
            rules.Tick(unchecked(start + 599), 0);
            Assert.That(rules.DropMask, Is.EqualTo(1));
            rules.Tick(unchecked(start + 600), 0);
            Assert.That(rules.DropMask, Is.Zero);
            rules.Tick(unchecked(start + 899), 0);
            Assert.That(rules.AvailableMask & 16, Is.Zero);
            rules.Tick(unchecked(start + 900), 0);
            Assert.That(rules.AvailableMask & 16, Is.EqualTo(16));
            rules.Tick(unchecked(start + 1499), 0);
            Assert.That(rules.AvailableMask & 1, Is.Zero);
            rules.Tick(unchecked(start + 1500), 0);
            Assert.That(rules.AvailableMask & 1, Is.EqualTo(1));
            rules.Tick(unchecked(start + 3599), 0);
            Assert.That(rules.IntactMask & 1, Is.Zero);
            rules.Tick(unchecked(start + 3600), 0);
            Assert.That(rules.IntactMask & 1, Is.EqualTo(1));
        }
    }
}
