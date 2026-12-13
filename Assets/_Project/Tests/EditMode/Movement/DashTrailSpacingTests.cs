using BuyucuArena.Movement;
using NUnit.Framework;

namespace BuyucuArena.Tests.Movement
{
    public class DashTrailSpacingTests
    {
        [TestCase(6)]
        [TestCase(12)]
        [TestCase(7)]
        public void FullFireDash_LeavesFourPointsAfterTheStart(int ticks)
        {
            var trail = new DashTrailSpacing();
            int points = 0;
            for (int i = 0; i < ticks; i++)
            {
                trail.Travel(5f / ticks);
                while (trail.TryNext(1.25f, out _)) points++;
            }
            Assert.AreEqual(4, points);
        }

        [Test]
        public void PointsLieOnTheTravelledPath()
        {
            var trail = new DashTrailSpacing();
            trail.Travel(3f);
            Assert.IsTrue(trail.TryNext(1.25f, out float first));
            Assert.AreEqual(1.75f, first, 1e-4f);
            Assert.IsTrue(trail.TryNext(1.25f, out float second));
            Assert.AreEqual(0.5f, second, 1e-4f);
            Assert.IsFalse(trail.TryNext(1.25f, out _));
        }

        [Test]
        public void BlockedDash_LeavesNoFurtherPoints()
        {
            var trail = new DashTrailSpacing();
            for (int i = 0; i < 20; i++) trail.Travel(0f);
            Assert.IsFalse(trail.TryNext(1.25f, out _));
            Assert.IsFalse(trail.TryNext(0f, out _), "No spacing means no trail");
        }
    }
}
