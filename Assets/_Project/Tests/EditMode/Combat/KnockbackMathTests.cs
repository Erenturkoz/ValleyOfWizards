using BuyucuArena.Combat;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Combat
{
    public class KnockbackMathTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void Impulse_PointsAwayOnPlane()
        {
            var impulse = KnockbackMath.Impulse(Vector3.zero, new Vector3(0f, 5f, 2f), 4f);
            Assert.That(impulse.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(impulse.y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(impulse.z, Is.EqualTo(4f).Within(Tolerance));
        }

        [Test]
        public void NegativeStrength_PullsTowardAreaCentreOnPlane()
        {
            var centre = new Vector3(2f, 0f, -3f);
            var victim = new Vector3(5f, 7f, 1f);
            var impulse = KnockbackMath.Impulse(centre, victim, -9f);
            var toward = centre - victim;
            toward.y = 0f;
            Assert.That(Vector3.Dot(impulse, toward), Is.GreaterThan(0f));
            Assert.That(impulse.y, Is.Zero);
            Assert.That(impulse.magnitude, Is.EqualTo(9f).Within(Tolerance));
            Assert.That(KnockbackMath.Impulse(centre, centre, -9f), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void Impulse_SamePoint_IsZero()
        {
            var point = new Vector3(2f, 5f, 3f);
            Assert.That(KnockbackMath.Impulse(point, point, 4f), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void Decay_NegativeInputs_DoNotGrow()
        {
            var velocity = new Vector3(3f, 0f, 4f);
            Assert.That(KnockbackMath.Decay(velocity, -12f, 0.5f), Is.EqualTo(velocity));
            Assert.That(KnockbackMath.Decay(velocity, 12f, -0.5f), Is.EqualTo(velocity));
            Assert.That(KnockbackMath.Decay(velocity, -12f, -0.5f).magnitude, Is.LessThanOrEqualTo(velocity.magnitude));
        }

        [Test]
        public void Decay_ReducesMagnitude_AndStopsAtZero()
        {
            var velocity = new Vector3(5.4f, 0f, 7.2f);
            var decayed = KnockbackMath.Decay(velocity, 12f, 0.5f);
            Assert.That(decayed.magnitude, Is.EqualTo(3f).Within(Tolerance));
            Assert.That(Vector3.Distance(decayed.normalized, velocity.normalized), Is.LessThan(Tolerance));
            Assert.That(KnockbackMath.Decay(decayed, 12f, 0.5f), Is.EqualTo(Vector3.zero));
            Assert.That(KnockbackMath.Decay(Vector3.zero, 12f, 0.5f), Is.EqualTo(Vector3.zero));
        }

        [TestCase(0.5f)]
        [TestCase(1f)]
        [TestCase(3.9f)]
        public void Pull_StopsAtTheCentre_NeverOvershoots(float distance)
        {
            const float decel = 12f;
            var v = KnockbackMath.Pull(Vector3.zero, new Vector3(distance, 0f, 0f), -9f, decel);
            Assert.Less(v.x, 0f, "pulls toward the centre");
            float travel = v.sqrMagnitude / (2f * decel);
            Assert.LessOrEqual(travel, distance + 1e-4f);
        }

        [Test]
        public void Pull_FarTarget_KeepsFullStrength_AndPositiveStrengthIsAPush()
        {
            Assert.AreEqual(9f, KnockbackMath.Pull(Vector3.zero, new Vector3(10f, 0f, 0f), -9f, 12f).magnitude, 1e-4f);
            Assert.AreEqual(KnockbackMath.Impulse(Vector3.zero, Vector3.right, 5f),
                KnockbackMath.Pull(Vector3.zero, Vector3.right, 5f, 12f));
            Assert.AreEqual(Vector3.zero, KnockbackMath.Pull(Vector3.zero, Vector3.zero, -9f, 12f));
        }
    }
}
