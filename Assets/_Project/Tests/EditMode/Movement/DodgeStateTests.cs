using BuyucuArena.Movement;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Movement
{
    public class DodgeStateTests
    {
        private const float TickDelta = 1f / 60f;   // duration 0.2 s = 12 ticks, cooldown 1.5 s = 90 ticks
        private const float Duration = 0.2f;
        private const float Cooldown = 1.5f;
        private const float Distance = 5f;

        private static DodgeState NewDodge() => new DodgeState(Duration, Cooldown, TickDelta);

        [Test]
        public void TryStart_WhenReady_ReturnsTrue_AndIsActive()
        {
            var dodge = NewDodge();
            Assert.That(dodge.TryStart(Vector3.forward, 10), Is.True);
            Assert.That(dodge.IsActive(10), Is.True);
        }

        [Test]
        public void TryStart_DuringCooldown_ReturnsFalse()
        {
            var dodge = NewDodge();
            dodge.TryStart(Vector3.forward, 10);
            Assert.That(dodge.TryStart(Vector3.forward, 50), Is.False);
        }

        [Test]
        public void TryStart_AtExactCooldownEnd_ReturnsTrue()
        {
            var dodge = NewDodge();
            dodge.TryStart(Vector3.forward, 10);
            Assert.That(dodge.CooldownEndsAtTick, Is.EqualTo(100u));
            Assert.That(dodge.TryStart(Vector3.forward, 99), Is.False);
            Assert.That(dodge.TryStart(Vector3.forward, 100), Is.True);
        }

        [Test]
        public void IsActive_FalseAfterDuration()
        {
            var dodge = NewDodge();
            dodge.TryStart(Vector3.forward, 10);
            Assert.That(dodge.IsActive(21), Is.True);
            Assert.That(dodge.IsActive(22), Is.False);
        }

        [Test]
        public void IsActive_FalseBeforeAnyDodge()
        {
            Assert.That(NewDodge().IsActive(0), Is.False);
        }

        [Test]
        public void DodgeVelocity_CoversDistanceOverDuration()
        {
            var dodge = NewDodge();
            dodge.TryStart(new Vector3(2f, 0f, 0f), 10);
            var v = dodge.DodgeVelocity(11, Distance);
            Assert.That(v.magnitude, Is.EqualTo(Distance / Duration).Within(1e-3f));
            Assert.That(v.normalized.x, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void DodgeVelocity_IsZeroWhenInactive()
        {
            var dodge = NewDodge();
            dodge.TryStart(Vector3.forward, 10);
            Assert.That(dodge.DodgeVelocity(30, Distance), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void TryStart_WithZeroDirection_ReturnsFalse()
        {
            var dodge = NewDodge();
            Assert.That(dodge.TryStart(Vector3.zero, 10), Is.False);
            Assert.That(dodge.IsActive(10), Is.False);
        }

        [Test]
        public void TryStart_IgnoresVerticalComponent()
        {
            var dodge = NewDodge();
            dodge.TryStart(new Vector3(0f, 5f, 1f), 10);
            Assert.That(dodge.Direction.y, Is.EqualTo(0f));
        }

        [Test]
        public void Restore_ReproducesSameState()
        {
            var original = NewDodge();
            original.TryStart(Vector3.right, 40);

            var restored = NewDodge();
            restored.Restore(original.StartTick, original.Direction);

            Assert.That(restored.IsActive(45), Is.EqualTo(original.IsActive(45)));
            Assert.That(restored.CooldownEndsAtTick, Is.EqualTo(original.CooldownEndsAtTick));
            Assert.That(restored.TryStart(Vector3.right, 60), Is.False);
        }

        [Test]
        public void Restore_WithNoDodge_ClearsState()
        {
            var dodge = NewDodge();
            dodge.TryStart(Vector3.right, 40);
            dodge.Restore(DodgeState.NoDodge, Vector3.zero);
            Assert.That(dodge.IsActive(41), Is.False);
            Assert.That(dodge.TryStart(Vector3.right, 41), Is.True);
        }

        [Test]
        public void Cancel_StopsDodge_KeepsCooldown()
        {
            var dodge = NewDodge();
            dodge.TryStart(Vector3.right, 40);
            uint cooldownEnds = dodge.CooldownEndsAtTick;
            dodge.Cancel();
            Assert.That(dodge.IsActive(41), Is.False);
            Assert.That(dodge.DodgeVelocity(41, Distance), Is.EqualTo(Vector3.zero));
            Assert.That(dodge.CooldownEndsAtTick, Is.EqualTo(cooldownEnds));
            Assert.That(dodge.TryStart(Vector3.right, 41), Is.False);
        }
    }
}
