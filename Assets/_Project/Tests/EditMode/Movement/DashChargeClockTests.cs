using BuyucuArena.Movement;
using NUnit.Framework;

namespace BuyucuArena.Tests.Movement
{
    public class DashChargeClockTests
    {
        [Test]
        public void FreshClockIsFull_AndSingleChargeHasExactBoundary()
        {
            var clock = new DashChargeClock();
            Assert.That(clock.Available(0, 3, 60), Is.EqualTo(3));
            Assert.That(clock.TrySpend(100, 1, 60), Is.True);
            Assert.That(clock.Available(159, 1, 60), Is.Zero);
            Assert.That(clock.Available(160, 1, 60), Is.EqualTo(1));
            Assert.That(clock.NextChargeFraction(100, 1, 60), Is.Zero);
            Assert.That(clock.NextChargeFraction(130, 1, 60), Is.EqualTo(0.5f));
            Assert.That(clock.NextChargeFraction(160, 1, 60), Is.EqualTo(1f));
        }

        [Test]
        public void TwoChargesRefillSequentially()
        {
            var clock = new DashChargeClock();
            Assert.That(clock.TrySpend(100, 2, 72), Is.True);
            Assert.That(clock.TrySpend(106, 2, 72), Is.True);
            Assert.That(clock.TrySpend(107, 2, 72), Is.False);
            Assert.That(clock.Available(171, 2, 72), Is.Zero);
            Assert.That(clock.Available(172, 2, 72), Is.EqualTo(1));
            Assert.That(clock.Available(244, 2, 72), Is.EqualTo(2));
            Assert.That(clock.NextChargeTicks(171, 2, 72), Is.EqualTo(1));
            Assert.That(clock.NextChargeFraction(172, 2, 72), Is.Zero);
        }

        [Test]
        public void ToleranceIsBorrowedOnce_NotCompounded()
        {
            var clock = new DashChargeClock();
            clock.TrySpend(100, 1, 60, 6);
            Assert.That(clock.TrySpend(153, 1, 60, 6), Is.False);
            Assert.That(clock.TrySpend(154, 1, 60, 6), Is.True);
            uint last = 154;
            for (int spent = 2; spent < 10; spent++)
            {
                uint next = (uint)(100 + spent * 60 - 6);
                Assert.That(clock.TrySpend(next - 1, 1, 60, 6), Is.False);
                Assert.That(clock.TrySpend(next, 1, 60, 6), Is.True);
                last = next;
            }
            Assert.That(last - 100, Is.EqualTo(9 * 60 - 6));
        }

        [Test]
        public void WrapAroundAndThirdChargeNeedNoSpecialCase()
        {
            var clock = new DashChargeClock();
            uint start = uint.MaxValue - 20;
            for (int i = 0; i < 3; i++) Assert.That(clock.TrySpend(start, 3, 60), Is.True);
            Assert.That(clock.TrySpend(start, 3, 60), Is.False);
            Assert.That(clock.Available(unchecked(start + 59), 3, 60), Is.Zero);
            Assert.That(clock.Available(unchecked(start + 60), 3, 60), Is.EqualTo(1));
            Assert.That(clock.Available(unchecked(start + 180), 3, 60), Is.EqualTo(3));
        }
    }
}
