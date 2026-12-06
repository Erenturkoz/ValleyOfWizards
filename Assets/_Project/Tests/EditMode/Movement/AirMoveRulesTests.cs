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
            var s = AirMoveRules.Tick(Airborne, false, true, Window, Window, out var jump, false);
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
    }
}
