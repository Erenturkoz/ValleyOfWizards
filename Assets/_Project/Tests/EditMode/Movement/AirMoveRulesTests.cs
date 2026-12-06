using BuyucuArena.Movement;
using NUnit.Framework;

namespace BuyucuArena.Tests.Movement
{
    public sealed class AirMoveRulesTests
    {
        private const int Window = 6;

        private static AirMoveState Step(AirMoveState s, bool grounded, bool pressed, out JumpKind jump) =>
            AirMoveRules.Tick(s, grounded, pressed, Window, Window, out jump);

        private static AirMoveState Airborne => new AirMoveState { TicksSinceGrounded = ushort.MaxValue };

        [Test]
        public void GroundJump_FromGround_ReturnsGround()
        {
            var s = Step(default, true, true, out var jump);
            Assert.That(jump, Is.EqualTo(JumpKind.Ground));
            Assert.That(s.AirJumpsUsed, Is.Zero);
            s = Step(s, false, true, out jump);
            Assert.That(jump, Is.EqualTo(JumpKind.Air), "A launched jump must consume its coyote window.");
        }

        [Test]
        public void AirJump_OnlyOnce_UntilLanding()
        {
            var s = Step(Airborne, false, true, out var jump);
            Assert.That(jump, Is.EqualTo(JumpKind.Air));
            s = Step(s, false, true, out jump);
            Assert.That(jump, Is.EqualTo(JumpKind.None));
            s = Step(s, true, false, out jump);
            Assert.That(jump, Is.EqualTo(JumpKind.Ground));
            s = Step(s, false, true, out jump);
            Assert.That(jump, Is.EqualTo(JumpKind.Air));
        }

        [TestCase(1, JumpKind.Ground)]
        [TestCase(Window, JumpKind.Ground)]
        [TestCase(Window + 1, JumpKind.Air)]
        public void Coyote_AllowsJumpWithinWindowOnly(int airborneTicks, JumpKind expected)
        {
            var s = Step(default, true, false, out _);
            for (int i = 1; i < airborneTicks; i++) s = Step(s, false, false, out _);
            s = Step(s, false, true, out var jump);
            Assert.That(jump, Is.EqualTo(expected));
            Assert.That(s.AirJumpsUsed, Is.EqualTo(expected == JumpKind.Air ? 1 : 0));
        }

        [TestCase(1, JumpKind.Ground)]
        [TestCase(Window, JumpKind.Ground)]
        [TestCase(Window + 1, JumpKind.None)]
        public void JumpBuffer_FiresOnLanding(int ticksUntilLanding, JumpKind expected)
        {
            var s = Airborne;
            s.AirJumpsUsed = 1;
            s = Step(s, false, true, out _);
            for (int i = 1; i < ticksUntilLanding; i++) s = Step(s, false, false, out _);
            s = Step(s, true, false, out var jump);
            Assert.That(jump, Is.EqualTo(expected));
            Assert.That(s.JumpBufferTicks, Is.Zero);
        }

        [Test]
        public void Landing_OnAnySurface_ResetsAirCharges()
        {
            var s = Airborne;
            s.AirJumpsUsed = 1;
            s.AirDodgeUsed = true;
            s = Step(s, true, false, out _);
            Assert.That(s.AirJumpsUsed, Is.Zero);
            Assert.That(s.AirDodgeUsed, Is.False);
            Assert.That(s.TicksSinceGrounded, Is.Zero);
        }

        [Test]
        public void AirDodge_OncePerAirtime()
        {
            var s = Airborne;
            Assert.That(AirMoveRules.CanAirDodge(s, false), Is.True);
            s = AirMoveRules.ConsumeAirDodge(s, false);
            Assert.That(AirMoveRules.CanAirDodge(s, false), Is.False);
            Assert.That(AirMoveRules.CanAirDodge(s, true), Is.True);
            s = Step(s, false, true, out _);
            Assert.That(s.AirDodgeUsed, Is.True, "Double jumping must not refund an air dodge.");
            s = Step(s, true, false, out _);
            Assert.That(AirMoveRules.CanAirDodge(s, false), Is.True);
        }

        [Test]
        public void LaunchVelocity_ReachesHeight()
        {
            Assert.That(AirMoveRules.LaunchVelocity(1.2f, -20f), Is.EqualTo(6.928f).Within(0.001f));
        }

        [Test]
        public void AirRules_ReplayFromSnapshot_IsDeterministic()
        {
            var snapshot = Step(default, true, true, out _);
            snapshot = AirMoveRules.ConsumeAirDodge(snapshot, false);
            var first = snapshot;
            var replay = snapshot;
            for (int i = 0; i < 30; i++)
            {
                bool grounded = i == 20;
                bool pressed = i == 2 || i == 16 || i == 23;
                first = Step(first, grounded, pressed, out var firstJump);
                replay = Step(replay, grounded, pressed, out var replayJump);
                Assert.That(replayJump, Is.EqualTo(firstJump));
                Assert.That(replay, Is.EqualTo(first));
            }
        }

        [Test]
        public void DeferredJump_DuringDodge_DoesNotSpendAirCharge()
        {
            var s = AirMoveRules.Tick(Airborne, false, true, Window, Window, out var jump, allowJump: false);
            Assert.That(jump, Is.EqualTo(JumpKind.None));
            Assert.That(s.AirJumpsUsed, Is.Zero);
            s = Step(s, false, false, out jump);
            Assert.That(jump, Is.EqualTo(JumpKind.Air));
        }

        [Test]
        public void LongAirtime_DoesNotWrapCoyoteCounter()
        {
            var s = new AirMoveState { TicksSinceGrounded = ushort.MaxValue - 1, AirJumpsUsed = 1 };
            s = Step(s, false, false, out _);
            s = Step(s, false, true, out var jump);
            Assert.That(s.TicksSinceGrounded, Is.EqualTo(ushort.MaxValue));
            Assert.That(jump, Is.EqualTo(JumpKind.None));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void PostMoveLanding_BufferFiresExactlyOnce(int ticksUntilLanding)
        {
            var s = Airborne;
            s.AirJumpsUsed = 1;
            s = AirMoveRules.Tick(s, false, true, 3, 3, out _);
            for (int i = 0; i < ticksUntilLanding; i++)
                s = AirMoveRules.Tick(s, false, false, 3, 3, out _);
            s = AirMoveRules.LandAfterMove(s, true, out var jump);
            Assert.That(jump, Is.EqualTo(JumpKind.Ground));
            Assert.That(s.JumpBufferTicks, Is.Zero);
            Assert.That(s.TicksSinceGrounded, Is.EqualTo(ushort.MaxValue));
            s = AirMoveRules.Tick(s, false, false, 3, 3, out jump);
            Assert.That(jump, Is.EqualTo(JumpKind.None));
            AirMoveRules.LandAfterMove(s, true, out jump);
            Assert.That(jump, Is.EqualTo(JumpKind.None));
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void PostMoveLanding_LockedOrDodgingDoesNotFire(bool locked, bool dodging)
        {
            var s = AirMoveRules.Tick(Airborne, false, true, 3, 3, out _, allowJump: false);
            s = AirMoveRules.LandAfterMove(s, !locked && !dodging, out var jump);
            Assert.That(jump, Is.EqualTo(JumpKind.None));
            Assert.That(s.AirJumpsUsed, Is.Zero);
        }

        [Test]
        public void PostMoveLanding_ExpiredPressDoesNotFire()
        {
            var s = Airborne;
            s.AirJumpsUsed = 1;
            s = AirMoveRules.Tick(s, false, true, 3, 3, out _);
            for (int i = 0; i < 4; i++)
                s = AirMoveRules.Tick(s, false, false, 3, 3, out _);
            AirMoveRules.LandAfterMove(s, true, out var jump);
            Assert.That(jump, Is.EqualTo(JumpKind.None));
        }

        [Test]
        public void PostMoveLanding_ConsumedAirJumpDoesNotLaunchAgain()
        {
            var s = AirMoveRules.Tick(Airborne, false, true, 3, 3, out var jump);
            Assert.That(jump, Is.EqualTo(JumpKind.Air));
            AirMoveRules.LandAfterMove(s, true, out jump);
            Assert.That(jump, Is.EqualTo(JumpKind.None));
        }

        [Test]
        public void Horizontal_TakeoffKeepsGroundSpeed()
        {
            AirMoveRules.SteerHorizontal(6f, 0f, -6f, 0f, 6f, 0.6f, 1f / 30f,
                true, out float x, out float z);
            Assert.That(x, Is.EqualTo(6f));
            Assert.That(z, Is.Zero);
        }

        [Test]
        public void Horizontal_SteeringChangesDirectionGradually()
        {
            AirMoveRules.SteerHorizontal(6f, 0f, 0f, 6f, 6f, 0.6f, 1f / 30f,
                false, out float x, out float z);
            Assert.That(x, Is.InRange(0.01f, 5.99f));
            Assert.That(z, Is.InRange(0.01f, 5.99f));
            Assert.That(System.Math.Sqrt((x - 6f) * (x - 6f) + z * z),
                Is.EqualTo(1.2f).Within(0.0001f));
        }

        [Test]
        public void AirDodgeExit_CarriesDodgeHeadingAtMoveSpeed()
        {
            AirMoveRules.AirDodgeExitVelocity(3f, 4f, 6f, out float x, out float z);
            Assert.That(x, Is.EqualTo(3.6f).Within(0.0001f));
            Assert.That(z, Is.EqualTo(4.8f).Within(0.0001f));
        }

        [Test]
        public void AirDodgeExit_SlowedSpeedScalesVelocity()
        {
            AirMoveRules.AirDodgeExitVelocity(0f, -1f, 6f * 0.5f, out float x, out float z);
            Assert.That(x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(z, Is.EqualTo(-3f).Within(0.0001f));
        }

        [Test]
        public void AirDodgeExit_WithoutDirectionStops()
        {
            AirMoveRules.AirDodgeExitVelocity(0f, 0f, 6f, out float x, out float z);
            Assert.That(x, Is.Zero);
            Assert.That(z, Is.Zero);
        }

        [Test]
        public void Horizontal_NoInputKeepsMomentum()
        {
            AirMoveRules.SteerHorizontal(6f, 0f, 0f, 0f, 6f, 0.6f, 1f / 30f,
                false, out float x, out float z);
            Assert.That(x, Is.EqualTo(6f));
            Assert.That(z, Is.Zero);
        }

        [Test]
        public void Horizontal_WalkOffLedgeKeepsRunningSpeed()
        {
            AirMoveRules.SteerHorizontal(6f, 0f, 6f, 0f, 6f, 0.6f, 1f / 30f,
                false, out float x, out float z);
            Assert.That(x, Is.EqualTo(6f));
            Assert.That(z, Is.Zero);
        }

        [TestCase(0f)]
        [TestCase(6f)]
        [TestCase(9f)]
        public void Horizontal_NeverAddsSpeedBeyondDesiredOrCarried(float carriedSpeed)
        {
            float x = carriedSpeed;
            float z = 0f;
            for (int i = 0; i < 60; i++)
            {
                AirMoveRules.SteerHorizontal(x, z, 0f, 6f, 6f, 0.6f, 1f / 30f,
                    false, out x, out z);
                Assert.That(System.Math.Sqrt(x * x + z * z),
                    Is.LessThanOrEqualTo(System.Math.Max(6f, carriedSpeed) + 0.0001f));
            }
            Assert.That(x, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(z, Is.EqualTo(6f).Within(0.0001f));
        }

        [TestCase(1.2f)]
        [TestCase(1.0f)]
        public void CompensatedLaunch_DiscretePeakAt30HzMatchesHeight(float height)
        {
            const float delta = 1f / 30f;
            const float gravity = -20f;
            float velocity = AirMoveRules.LaunchVelocity(height, gravity, delta);
            float y = 0f;
            float peak = 0f;
            for (int i = 0; i < 60; i++)
            {
                velocity += gravity * delta;
                y += velocity * delta;
                peak = System.Math.Max(peak, y);
            }
            Assert.That(peak, Is.EqualTo(height).Within(height * 0.03f));
        }
    }
}
