using BuyucuArena.Movement;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Movement
{
    public class MovementMathTests
    {
        private const float Speed = 6f;
        private const float Tolerance = 1e-4f;

        [TestCase(0f)]
        [TestCase(90f)]
        [TestCase(180f)]
        [TestCase(359.99f)]
        [TestCase(-90f)]
        public void CastFacing_RoundTripsWithinOneHundredthDegree(float yaw)
        {
            ushort encoded = MovementMath.EncodeCastFacing(yaw);
            Assert.That(encoded, Is.Not.Zero);
            Assert.That(MovementMath.TryDecodeCastFacing(encoded, out float decoded), Is.True);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(yaw, decoded)), Is.LessThanOrEqualTo(0.01f));
        }

        [Test]
        public void CastFacing_ZeroPayloadMeansNone()
        {
            Assert.That(MovementMath.TryDecodeCastFacing(default, out float yaw), Is.False);
            Assert.That(yaw, Is.Zero);
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void CastFacing_NonFiniteYawEncodesAsNone(float yaw)
        {
            ushort encoded = MovementMath.EncodeCastFacing(yaw);
            Assert.That(encoded, Is.Zero);
            Assert.That(MovementMath.TryDecodeCastFacing(encoded, out _), Is.False);
        }

        [Test]
        public void CastTarget_ZeroDistanceDirectionIsFiniteAndForward()
        {
            Vector3 origin = MovementMath.CastOrigin(Vector3.zero, Vector3.forward, Vector3.zero);
            Vector3 target = MovementMath.CastTarget(Vector3.zero, Vector3.forward, Vector3.zero,
                origin, false, out Vector3 facing);
            Vector3 direction = (target - origin).normalized;
            Assert.That(float.IsFinite(direction.x) && float.IsFinite(direction.y) && float.IsFinite(direction.z), Is.True);
            Assert.That(Vector3.Dot(direction, Vector3.forward), Is.GreaterThan(0f));
            Assert.That(facing, Is.EqualTo(Vector3.forward));
            Assert.That(target.y, Is.Zero);
        }

        [TestCase(0.2f, 0f, 0f)]
        [TestCase(0f, 1f, -10f)]
        public void CastTarget_NonzeroDistanceIsUnchanged(float x, float y, float z)
        {
            var aim = new Vector3(x, y, z);
            Vector3 origin = MovementMath.CastOrigin(Vector3.zero, Vector3.forward, aim);
            Assert.That(MovementMath.CastTarget(Vector3.zero, Vector3.forward, aim, origin, false,
                out Vector3 facing), Is.EqualTo(aim));
            Assert.That(facing, Is.EqualTo(new Vector3(x, 0f, z)));
        }

        [Test]
        public void CastTarget_GroundAreaKeepsZeroDistanceAim()
        {
            Vector3 origin = MovementMath.CastOrigin(Vector3.zero, Vector3.forward, Vector3.zero);
            Assert.That(MovementMath.CastTarget(Vector3.zero, Vector3.forward, Vector3.zero,
                origin, true, out _), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void TurnYaw_QuarterSecond_TurnsHalfCircle()
        {
            float yaw = MovementMath.TurnYaw(0f, 179f, 720f, 1f / 60f);
            Assert.That(yaw, Is.EqualTo(12f).Within(0.01f));
            for (int i = 1; i < 15; i++) yaw = MovementMath.TurnYaw(yaw, 179f, 720f, 1f / 60f);
            Assert.That(yaw, Is.EqualTo(179f).Within(0.01f));
        }

        [Test]
        public void TurnYaw_CrossesTheWrapTheShortWay()
        {
            float yaw = MovementMath.TurnYaw(170f, -170f, 720f, 1f / 60f);
            Assert.That(Mathf.DeltaAngle(170f, yaw), Is.EqualTo(12f).Within(0.01f));
        }

        [Test]
        public void GroundVelocity_ReachesFullSpeedInATenthOfASecond()
        {
            Vector3 velocity = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                velocity = MovementMath.GroundVelocity(velocity, Vector3.right * 6f, 6f, 0.10f, 0.08f, 1f / 60f);
                if (i == 2) Assert.That(velocity.magnitude, Is.EqualTo(3f).Within(0.01f));
            }
            Assert.That(velocity.magnitude, Is.EqualTo(6f).Within(0.01f));
        }

        [Test]
        public void GroundVelocity_StopsWithinStopSeconds()
        {
            Vector3 velocity = Vector3.right * 6f;
            for (int i = 0; i < 5; i++)
            {
                velocity = MovementMath.GroundVelocity(velocity, Vector3.zero, 6f, 0.10f, 0.08f, 1f / 60f);
                if (i == 0) Assert.That(velocity.magnitude, Is.GreaterThan(0f));
            }
            Assert.That(velocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void GroundVelocity_NeverExceedsTheFasterOfStartAndGoal()
        {
            Vector3 velocity = Vector3.right * 6f;
            for (int i = 0; i < 20; i++)
            {
                velocity = MovementMath.GroundVelocity(velocity, Vector3.left * 6f, 6f, 0.10f, 0.08f, 1f / 60f);
                Assert.That(velocity.magnitude, Is.LessThanOrEqualTo(6.0001f));
            }
            Assert.That(velocity.x, Is.EqualTo(-6f).Within(0.01f));
        }

        [Test]
        public void CastOrigin_FollowsTheAimNotTheFacing()
        {
            Vector3 origin = MovementMath.CastOrigin(Vector3.zero, Vector3.forward, new Vector3(0f, 1f, -10f));
            Assert.That(Vector3.Distance(origin, new Vector3(0f, 1.4f, -0.6f)), Is.LessThan(0.001f));
        }

        [Test]
        public void CastOrigin_AimOnTopOfCaster_StaysFiniteAndDoesNotPassTheAim()
        {
            Vector3 origin = MovementMath.CastOrigin(Vector3.zero, Vector3.forward, Vector3.zero);
            Assert.That(float.IsFinite(origin.x) && float.IsFinite(origin.y) && float.IsFinite(origin.z), Is.True);
            Assert.That(Vector3.Distance(origin, new Vector3(0f, 1.4f, 0.6f)), Is.LessThan(0.001f));
            origin = MovementMath.CastOrigin(Vector3.zero, Vector3.forward, new Vector3(0.2f, 0f, 0f));
            Assert.That(origin.x, Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(origin.y, Is.EqualTo(1.4f).Within(0.001f));
            Assert.That(origin.z, Is.EqualTo(0f).Within(0.001f));
        }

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
