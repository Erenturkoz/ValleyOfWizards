using BuyucuArena.Player;
using NUnit.Framework;

namespace BuyucuArena.Tests.Movement
{
    public sealed class CameraZoomRulesTests
    {
        [Test]
        public void WheelUp_ZoomsIn_WheelDown_ZoomsOut()
        {
            Assert.That(CameraZoomRules.Zoom(7f, 120f), Is.EqualTo(6.25f).Within(1e-4f));
            Assert.That(CameraZoomRules.Zoom(7f, -1f), Is.EqualTo(7.75f).Within(1e-4f));
            Assert.That(CameraZoomRules.Zoom(7f, 0f), Is.EqualTo(7f));
        }

        [Test]
        public void SeveralNotchesInOneFrame_StepSeveralTimes()
        {
            Assert.That(CameraZoomRules.Zoom(7f, -360f), Is.EqualTo(9.25f).Within(1e-4f));
        }

        [Test]
        public void Zoom_IsClampedToRange()
        {
            Assert.That(CameraZoomRules.Zoom(CameraZoomRules.MinDistance, 1f), Is.EqualTo(CameraZoomRules.MinDistance));
            Assert.That(CameraZoomRules.Zoom(CameraZoomRules.MaxDistance, -1f), Is.EqualTo(CameraZoomRules.MaxDistance));
            Assert.That(CameraZoomRules.Zoom(50f, 0f), Is.EqualTo(CameraZoomRules.MaxDistance));
        }

        [Test]
        public void Shoulder_IsOverTheShoulderClose_AndCentredFromDefault()
        {
            Assert.That(CameraZoomRules.ShoulderX(CameraZoomRules.MinDistance), Is.EqualTo(CameraZoomRules.CloseShoulderX).Within(1e-4f));
            Assert.That(CameraZoomRules.ShoulderX(CameraZoomRules.DefaultDistance), Is.EqualTo(0f));
            Assert.That(CameraZoomRules.ShoulderX(CameraZoomRules.MaxDistance), Is.EqualTo(0f));
            float mid = CameraZoomRules.ShoulderX(4f);
            Assert.That(mid, Is.GreaterThan(0f).And.LessThan(CameraZoomRules.CloseShoulderX));
        }

        [Test]
        public void Default_IsInsideRange()
        {
            Assert.That(CameraZoomRules.DefaultDistance, Is.InRange(CameraZoomRules.MinDistance, CameraZoomRules.MaxDistance));
        }
    }
}
