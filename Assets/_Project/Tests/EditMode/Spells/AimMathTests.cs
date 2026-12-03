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
