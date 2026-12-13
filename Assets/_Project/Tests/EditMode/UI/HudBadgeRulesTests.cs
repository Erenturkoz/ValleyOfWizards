using BuyucuArena.UI;
using NUnit.Framework;

namespace BuyucuArena.Tests.UI
{
    public sealed class HudBadgeRulesTests
    {
        [TestCase(0, true, false, false, false)]
        [TestCase(2, true, false, false, true)]
        [TestCase(2, false, true, false, true)]
        [TestCase(2, false, false, false, false)]
        [TestCase(2, true, false, true, false)]
        public void PointsBadgeVisibility(int points, bool panel, bool dead, bool treeOpen, bool expected) =>
            Assert.That(HudBadgeRules.ShowPointsBadge(points, panel, dead, treeOpen), Is.EqualTo(expected));

        [TestCase(1, "1 yetenek puanı")]
        [TestCase(3, "3 yetenek puanı")]
        public void PointsText(int points, string text) =>
            Assert.That(HudBadgeRules.PointsText(points), Is.EqualTo(text));

        [TestCase("cooling", "ready", true)]
        [TestCase(null, "ready", false)]
        [TestCase("locked", "ready", false)]
        [TestCase("ready", "cooling", false)]
        [TestCase("cooling", "cooling", false)]
        public void ReadyFlashOnlyWhenCooldownEnds(string previous, string state, bool expected) =>
            Assert.That(HudBadgeRules.ShouldFlashReady(previous, state), Is.EqualTo(expected));
    }
}
