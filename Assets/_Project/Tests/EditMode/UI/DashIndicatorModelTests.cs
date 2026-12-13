using BuyucuArena.UI;
using NUnit.Framework;

namespace BuyucuArena.Tests.UI
{
    public sealed class DashIndicatorModelTests
    {
        [Test]
        public void NoDash_IsHidden()
        {
            Assert.That(DashIndicatorModel.Create(0, 0, 1f, 0f).State, Is.EqualTo(DashIndicatorState.Hidden));
            Assert.That(DashIndicatorModel.Hidden.State, Is.EqualTo(DashIndicatorState.Hidden));
        }

        [Test]
        public void AllChargesReady_ShowsReadyWithNoCountdown()
        {
            var model = DashIndicatorModel.Create(1, 1, 1f, 0f);
            Assert.That(model.State, Is.EqualTo(DashIndicatorState.Ready));
            Assert.That(model.TimeText, Is.Empty);
            Assert.That(model.SweepFraction, Is.Zero);
        }

        [Test]
        public void WaterAtOneOfTwo_IsPartialWithItsCountdown()
        {
            var model = DashIndicatorModel.Create(1, 2, 0.4f, 1.3f);
            Assert.That(model.State, Is.EqualTo(DashIndicatorState.Partial));
            Assert.That(model.TimeText, Is.EqualTo("1,3"));
            Assert.That(model.SweepFraction, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(model.PipFilled(0), Is.True);
            Assert.That(model.PipFilled(1), Is.False);
            Assert.That(model.PipVisible(1), Is.True);
            Assert.That(model.PipVisible(2), Is.False);
        }

        [Test]
        public void NoChargeLeft_IsEmpty()
        {
            var model = DashIndicatorModel.Create(0, 1, 0.25f, 1.5f);
            Assert.That(model.State, Is.EqualTo(DashIndicatorState.Empty));
            Assert.That(model.PipFilled(0), Is.False);
            Assert.That(model.TimeText, Is.Not.Empty);
        }

        [Test]
        public void ThreePipsAreSupported_MoreAreCapped()
        {
            Assert.That(DashIndicatorModel.Create(3, 3, 1f, 0f).MaxCharges, Is.EqualTo(3));
            var capped = DashIndicatorModel.Create(9, 9, 1f, 0f);
            Assert.That(capped.MaxCharges, Is.EqualTo(DashIndicatorModel.MaxPips));
            Assert.That(capped.Charges, Is.EqualTo(DashIndicatorModel.MaxPips));
        }

        [Test]
        public void OutOfRangeInputsAreClamped()
        {
            var model = DashIndicatorModel.Create(5, 2, 7f, 0f);
            Assert.That(model.Charges, Is.EqualTo(2));
            Assert.That(model.State, Is.EqualTo(DashIndicatorState.Ready));
            var low = DashIndicatorModel.Create(-1, 2, -3f, 1f);
            Assert.That(low.Charges, Is.Zero);
            Assert.That(low.SweepFraction, Is.EqualTo(1f));
        }

        [Test]
        public void KeyAndNameAreTurkishPlayerText()
        {
            Assert.That(DashIndicatorModel.KeyText, Is.EqualTo("Shift"));
            Assert.That(DashIndicatorModel.NameText, Is.EqualTo("Atılma"));
        }
    }
}
