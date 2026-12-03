using BuyucuArena.Movement;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Movement
{
    public class MovementMathTests
    {
        private const float Speed = 6f;
        private const float Tolerance = 1e-4f;

        [Test]
        public void Forward_WithYaw0_MovesAlongPositiveZ()
        {
            var v = MovementMath.PlanarVelocity(new Vector2(0f, 1f), 0f, Speed);
            Assert.That(v.x, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(v.y, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(v.z, Is.EqualTo(Speed).Within(Tolerance));
        }

        [Test]
        public void Forward_WithYaw90_MovesAlongPositiveX()
        {
            var v = MovementMath.PlanarVelocity(new Vector2(0f, 1f), 90f, Speed);
            Assert.That(v.x, Is.EqualTo(Speed).Within(Tolerance));
            Assert.That(v.z, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void Right_WithYaw0_MovesAlongPositiveX()
        {
            var v = MovementMath.PlanarVelocity(new Vector2(1f, 0f), 0f, Speed);
            Assert.That(v.x, Is.EqualTo(Speed).Within(Tolerance));
            Assert.That(v.z, Is.EqualTo(0f).Within(Tolerance));
        }

        [Test]
        public void Diagonal_IsNotFasterThanMoveSpeed()
        {
            var v = MovementMath.PlanarVelocity(new Vector2(1f, 1f), 0f, Speed);
            Assert.That(v.magnitude, Is.EqualTo(Speed).Within(Tolerance));
        }

        [Test]
        public void PartialInput_KeepsAnalogSpeed()
        {
            var v = MovementMath.PlanarVelocity(new Vector2(0f, 0.5f), 0f, Speed);
            Assert.That(v.magnitude, Is.EqualTo(Speed * 0.5f).Within(Tolerance));
        }

        [Test]
        public void NaNInput_ReturnsZero()
        {
            var v = MovementMath.PlanarVelocity(new Vector2(float.NaN, 1f), 0f, Speed);
            Assert.That(v, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void InfiniteInput_ReturnsZero()
        {
            var v = MovementMath.PlanarVelocity(new Vector2(0f, float.PositiveInfinity), 0f, Speed);
            Assert.That(v, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void NonFiniteYaw_ReturnsZero()
        {
            Assert.That(MovementMath.PlanarVelocity(new Vector2(0f, 1f), float.NaN, Speed), Is.EqualTo(Vector3.zero));
            Assert.That(MovementMath.PlanarVelocity(new Vector2(0f, 1f), float.NegativeInfinity, Speed), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void NoInput_ReturnsZero()
        {
            Assert.That(MovementMath.PlanarVelocity(Vector2.zero, 45f, Speed), Is.EqualTo(Vector3.zero));
        }
    }
}
