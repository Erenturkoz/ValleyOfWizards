using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public class AimMathTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void ClampToRange_KeepsTargetInside()
        {
            var origin = new Vector3(3f, 0f, 4f);
            var target = new Vector3(6f, 0f, 8f);
            Assert.That(AimMath.ClampToRange(origin, target, 25f), Is.EqualTo(target));
        }

        [Test]
        public void ClampToRange_PullsFarTargetToRange()
        {
            var target = AimMath.ClampToRange(Vector3.zero, new Vector3(0f, 0f, 100f), 25f);
            Assert.That(target.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(target.y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(target.z, Is.EqualTo(25f).Within(Tolerance));
        }

        [Test]
        public void ClampToRange_NonFinite_ReturnsOrigin()
        {
            var origin = new Vector3(1f, 2f, 3f);
            Assert.That(AimMath.ClampToRange(origin, new Vector3(float.NaN, 0f, 1f), 25f), Is.EqualTo(origin));
            Assert.That(AimMath.ClampToRange(origin, new Vector3(0f, float.PositiveInfinity, 1f), 25f), Is.EqualTo(origin));

            var invalidOrigin = new Vector3(float.NegativeInfinity, 2f, 3f);
            Assert.That(AimMath.ClampToRange(invalidOrigin, Vector3.zero, 25f), Is.EqualTo(invalidOrigin));
            invalidOrigin = new Vector3(1f, float.NaN, 3f);
            var clamped = AimMath.ClampToRange(invalidOrigin, Vector3.zero, 25f);
            Assert.That(clamped.x, Is.EqualTo(invalidOrigin.x));
            Assert.That(float.IsNaN(clamped.y), Is.True);
            Assert.That(clamped.z, Is.EqualTo(invalidOrigin.z));
        }

        [Test]
        public void TryGetDirection_Valid_ReturnsNormalized()
        {
            Assert.That(AimMath.TryGetDirection(Vector3.zero, new Vector3(3f, 0f, 4f), out var direction), Is.True);
            Assert.That(direction.x, Is.EqualTo(0.6f).Within(Tolerance));
            Assert.That(direction.y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(direction.z, Is.EqualTo(0.8f).Within(Tolerance));
            Assert.That(direction.magnitude, Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void TryGetDirection_Infinity_ReturnsFalse()
        {
            Assert.That(AimMath.TryGetDirection(Vector3.zero, new Vector3(float.PositiveInfinity, 0f, 1f), out _), Is.False);
            Assert.That(AimMath.TryGetDirection(Vector3.zero, new Vector3(0f, float.NegativeInfinity, 1f), out _), Is.False);
            Assert.That(AimMath.TryGetDirection(Vector3.zero, new Vector3(0f, 0f, float.PositiveInfinity), out _), Is.False);
            Assert.That(AimMath.TryGetDirection(new Vector3(float.NegativeInfinity, 0f, 0f), Vector3.one, out _), Is.False);
        }

        [Test]
        public void TryGetDirection_NaN_ReturnsFalse()
        {
            Assert.That(AimMath.TryGetDirection(Vector3.zero, new Vector3(float.NaN, 0f, 1f), out _), Is.False);
            Assert.That(AimMath.TryGetDirection(Vector3.zero, new Vector3(0f, float.NaN, 1f), out _), Is.False);
            Assert.That(AimMath.TryGetDirection(Vector3.zero, new Vector3(0f, 0f, float.NaN), out _), Is.False);
        }

        [Test]
        public void TryGetDirection_TooClose_ReturnsFalse()
        {
            Assert.That(AimMath.TryGetDirection(Vector3.zero, Vector3.zero, out _), Is.False);
            Assert.That(AimMath.TryGetDirection(Vector3.zero, new Vector3(0f, 0f, 0.009f), out _), Is.False);
        }
    }
}
