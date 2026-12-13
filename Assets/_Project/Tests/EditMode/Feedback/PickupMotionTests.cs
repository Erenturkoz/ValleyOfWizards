using BuyucuArena.Feedback;
using NUnit.Framework;

namespace BuyucuArena.Tests.Feedback
{
    public class PickupMotionTests
    {
        [Test]
        public void Bob_StaysWithinAmplitudeAndRespectsPhase()
        {
            Assert.That(PickupMotion.Bob(0f, 0f, 0.1f, 2f), Is.Zero.Within(1e-5f));
            for (float t = 0f; t < 10f; t += 0.37f)
                Assert.That(System.Math.Abs(PickupMotion.Bob(t, 1.3f, 0.1f, 2.2f)), Is.LessThanOrEqualTo(0.1f + 1e-5f));
            Assert.That(PickupMotion.Bob(0f, 1.5707964f, 0.2f, 1f), Is.EqualTo(0.2f).Within(1e-4f));
        }

        [Test]
        public void Pop_GrowsFromStartToFullAndClamps()
        {
            Assert.That(PickupMotion.Pop(-1f, 0.25f, 0.4f), Is.EqualTo(0.4f));
            Assert.That(PickupMotion.Pop(0f, 0.25f, 0.4f), Is.EqualTo(0.4f));
            Assert.That(PickupMotion.Pop(0.125f, 0.25f, 0.4f), Is.EqualTo(0.85f).Within(1e-4f));
            Assert.That(PickupMotion.Pop(0.25f, 0.25f, 0.4f), Is.EqualTo(1f));
            Assert.That(PickupMotion.Pop(5f, 0.25f, 0.4f), Is.EqualTo(1f));
            Assert.That(PickupMotion.Pop(0.1f, 0f, 0.4f), Is.EqualTo(1f));
        }
    }
}
