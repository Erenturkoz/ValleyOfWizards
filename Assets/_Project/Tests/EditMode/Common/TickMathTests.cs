using BuyucuArena.Common;
using NUnit.Framework;

namespace BuyucuArena.Tests.Common
{
    public class TickMathTests
    {
        private const float TickDelta = 1f / 60f;

        [Test]
        public void SecondsToTicks_OnePointFiveSeconds_Returns90()
        {
            Assert.That(TickMath.SecondsToTicks(1.5f, TickDelta), Is.EqualTo(90));
        }

        [Test]
        public void SecondsToTicks_PointSixSeconds_Returns36()
        {
            Assert.That(TickMath.SecondsToTicks(0.6f, TickDelta), Is.EqualTo(36));
        }

        [Test]
        public void SecondsToTicks_PointTwoSeconds_Returns12()
        {
            Assert.That(TickMath.SecondsToTicks(0.2f, TickDelta), Is.EqualTo(12));
        }
    }
}
