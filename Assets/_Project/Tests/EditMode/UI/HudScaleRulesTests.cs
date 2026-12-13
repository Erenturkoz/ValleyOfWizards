using BuyucuArena.UI;
using NUnit.Framework;

namespace BuyucuArena.Tests.UI
{
    public sealed class HudScaleRulesTests
    {
        [TestCase(1f, 100)]
        [TestCase(0.6f, 60)]
        [TestCase(1.2f, 120)]
        [TestCase(0.85f, 85)]
        [TestCase(0.87f, 85)]
        [TestCase(0.88f, 90)]
        [TestCase(0.1f, 60)]
        [TestCase(5f, 120)]
        [TestCase(-3f, 60)]
        public void ToPercent_ClampsAndSnapsToFive(float scale, int expected)
        {
            Assert.That(HudScaleRules.ToPercent(scale), Is.EqualTo(expected));
        }

        [Test]
        public void BadValues_FallBackToTheDefault()
        {
            Assert.That(HudScaleRules.ToPercent(float.NaN), Is.EqualTo(100));
            Assert.That(HudScaleRules.ToPercent(float.PositiveInfinity), Is.EqualTo(100));
            Assert.That(HudScaleRules.Normalize(float.NaN), Is.EqualTo(1f));
        }

        [Test]
        public void EveryStep_RoundTripsThroughPercent()
        {
            for (int percent = HudScaleRules.MinPercent; percent <= HudScaleRules.MaxPercent; percent += HudScaleRules.StepPercent)
            {
                float scale = HudScaleRules.FromPercent(percent);
                Assert.That(HudScaleRules.ToPercent(scale), Is.EqualTo(percent));
                Assert.That(HudScaleRules.Normalize(scale), Is.EqualTo(scale).Within(1e-6f));
            }
        }

        [Test]
        public void Label_IsPercentWithTurkishSign()
        {
            Assert.That(HudScaleRules.Label(0.85f), Is.EqualTo("%85"));
            Assert.That(HudScaleRules.Label(1f), Is.EqualTo("%100"));
            Assert.That(HudScaleRules.LabelOfPercent(62), Is.EqualTo("%60"));
            Assert.That(HudScaleRules.Label(9f), Is.EqualTo("%120"));
        }

        [Test]
        public void BottomReserve_GrowsWithTheScale()
        {
            float small = HudScaleRules.BottomReserve(0.6f);
            float normal = HudScaleRules.BottomReserve(1f);
            float large = HudScaleRules.BottomReserve(1.2f);

            Assert.That(small, Is.LessThan(normal));
            Assert.That(normal, Is.LessThan(large));
            Assert.That(large, Is.EqualTo(HudScaleRules.BottomMargin + HudScaleRules.BottomVisibleHeight * 1.2f).Within(0.01f));
            Assert.That(HudScaleRules.BottomReserve(float.NaN), Is.EqualTo(normal), "bad input uses the default scale");
        }
    }
}
