using BuyucuArena.Feedback;
using NUnit.Framework;

namespace BuyucuArena.Tests.Feedback
{
    public class TelegraphPulseMathTests
    {
        [Test]
        public void WarningIsCalmEarlyInTheDelay()
        {
            Assert.AreEqual(1f, TelegraphPulseMath.Boost(0f, 3.7f), 1e-4f);
            Assert.AreEqual(1f, TelegraphPulseMath.Boost(TelegraphPulseMath.WarnStart, 1.1f), 1e-4f);
        }

        [Test]
        public void WarningBrightensTowardDetonation()
        {
            float best = 0f;
            for (float t = 0f; t < 1f; t += 0.01f) best = System.Math.Max(best, TelegraphPulseMath.Boost(0.98f, t));
            Assert.Greater(best, 2f);
            Assert.AreEqual(1f, TelegraphPulseMath.Urgency(1f), 1e-4f);
        }

        [Test]
        public void BoostNeverDipsBelowTheBaseColour()
        {
            for (float progress = 0f; progress <= 1f; progress += 0.05f)
                for (float t = 0f; t < 2f; t += 0.05f)
                    Assert.GreaterOrEqual(TelegraphPulseMath.Boost(progress, t), 1f);
        }
    }
}
