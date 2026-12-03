using BuyucuArena.Movement;
using NUnit.Framework;

namespace BuyucuArena.Tests.Movement
{
    public class ServerDodgeGateTests
    {
        private const float TickDelta = 1f / 60f;   // cooldown 1.5 s = 90 ticks
        private const float Cooldown = 1.5f;
        private const uint Tolerance = 6;            // accepted from 84 ticks after the last dodge

        private static ServerDodgeGate NewGate() => new ServerDodgeGate(Cooldown, TickDelta, Tolerance);

        [Test]
        public void FirstDodge_IsAccepted()
        {
            Assert.That(NewGate().CanAccept(1000), Is.True);
        }

        [Test]
        public void DodgeSoonAfterAccepted_IsRejected()
        {
            var gate = NewGate();
            gate.Record(1000);
            Assert.That(gate.CanAccept(1013), Is.False);
            Assert.That(gate.CanAccept(1083), Is.False);
        }

        [Test]
        public void DodgeAfterCooldownMinusTolerance_IsAccepted()
        {
            var gate = NewGate();
            gate.Record(1000);
            Assert.That(gate.CanAccept(1084), Is.True);
        }

        [Test]
        public void CanAccept_DoesNotRecord()
        {
            var gate = NewGate();
            gate.CanAccept(1000);
            Assert.That(gate.CanAccept(1001), Is.True);
        }
    }
}
