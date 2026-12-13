using BuyucuArena.Player;
using NUnit.Framework;

namespace BuyucuArena.Tests
{
    public sealed class GroundAimHoldTests
    {
        [Test]
        public void Tap_CastsOnlyOnRelease_WithoutPreview()
        {
            var hold = new GroundAimHold();
            Assert.That(hold.Press(true, 0), Is.False);
            Assert.That(hold.IsHolding, Is.True);
            Assert.That(hold.PreviewVisible(0.149), Is.False);
            Assert.That(hold.Release(), Is.True);
            Assert.That(hold.Release(), Is.False);
            Assert.That(hold.PreviewVisible(1), Is.False);
        }

        [Test]
        public void Hold_ShowsPreviewAtThreshold_ThenCastsOnceOnRelease()
        {
            var hold = new GroundAimHold();
            Assert.That(hold.Press(true, 0), Is.False);
            Assert.That(hold.PreviewVisible(0.149), Is.False);
            Assert.That(hold.PreviewVisible(0.15), Is.True);
            Assert.That(hold.PreviewVisible(1), Is.True);
            Assert.That(hold.Release(), Is.True);
            Assert.That(hold.IsHolding, Is.False);
            Assert.That(hold.PreviewVisible(1), Is.False);
            Assert.That(hold.Release(), Is.False);
        }

        [TestCase(0.05)]
        [TestCase(0.3)]
        public void Cancel_DiscardsTapOrHold_UntilFreshPress(double elapsed)
        {
            var hold = new GroundAimHold();
            hold.Press(true, 0);
            hold.PreviewVisible(elapsed);
            hold.Cancel();
            Assert.That(hold.IsHolding, Is.False);
            Assert.That(hold.PreviewVisible(1), Is.False);
            Assert.That(hold.Release(), Is.False);
            Assert.That(hold.Press(true, 2), Is.False);
            Assert.That(hold.Release(), Is.True);
        }

        [Test]
        public void NonArea_CastsOnPress_AndNeverOnRelease()
        {
            var hold = new GroundAimHold();
            Assert.That(hold.Press(false, 0), Is.True);
            Assert.That(hold.IsHolding, Is.False);
            Assert.That(hold.PreviewVisible(1), Is.False);
            Assert.That(hold.Release(), Is.False);
        }
    }
}
