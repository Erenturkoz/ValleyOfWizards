using BuyucuArena.Spells;
using NUnit.Framework;

namespace BuyucuArena.Tests.Spells
{
    public class SpellCooldownsTests
    {
        private const float TickDelta = 1f / 60f;
        private const uint Tolerance = 6;

        private static SpellCooldowns NewCooldowns() =>
            new SpellCooldowns(new[] { 0.6f, 4f }, TickDelta, Tolerance);

        [Test]
        public void LockAll_BlocksEverySlotUntilTick()
        {
            var cooldowns = new SpellCooldowns(new[] { 0.6f, 4f, 0f }, TickDelta, Tolerance);
            cooldowns.LockAll(160);

            for (int slot = 0; slot < 3; slot++)
            {
                Assert.That(cooldowns.CanCast(slot, 100), Is.False);
                Assert.That(cooldowns.CanCast(slot, 159), Is.False);
                Assert.That(cooldowns.CanCast(slot, 160), Is.True);
            }
        }

        [Test]
        public void LockAll_NeverShortensExistingLongerCooldown()
        {
            var cooldowns = NewCooldowns();
            cooldowns.Record(1, 100);
            cooldowns.LockAll(160);
            cooldowns.LockAll(150);

            Assert.That(cooldowns.CanCast(0, 159), Is.False);
            Assert.That(cooldowns.CanCast(0, 160), Is.True);
            Assert.That(cooldowns.CanCast(1, 160), Is.False);
            Assert.That(cooldowns.CanCast(1, 333), Is.False);
            Assert.That(cooldowns.CanCast(1, 334), Is.True);
        }

        [Test]
        public void CanCast_FirstTime_True()
        {
            var cooldowns = NewCooldowns();
            Assert.That(cooldowns.CanCast(0, 0), Is.True);
            Assert.That(cooldowns.CanCast(1, 0), Is.True);
        }

        [Test]
        public void CanCast_BeforeCooldownMinusTolerance_False()
        {
            var cooldowns = NewCooldowns();
            cooldowns.Record(0, 100);
            Assert.That(cooldowns.CanCast(0, 129), Is.False);
            Assert.That(cooldowns.CanCast(0, 130), Is.True);
        }

        [Test]
        public void Slots_AreIndependent()
        {
            var cooldowns = NewCooldowns();
            cooldowns.Record(0, 100);
            Assert.That(cooldowns.CanCast(0, 100), Is.False);
            Assert.That(cooldowns.CanCast(1, 100), Is.True);

            cooldowns.Record(1, 100);
            Assert.That(cooldowns.CanCast(0, 130), Is.True);
            Assert.That(cooldowns.CanCast(1, 130), Is.False);
            cooldowns.Record(0, 130);
            Assert.That(cooldowns.CanCast(1, 333), Is.False);
            Assert.That(cooldowns.CanCast(1, 334), Is.True);
        }

        [Test]
        public void CanCast_InvalidSlot_False()
        {
            var cooldowns = NewCooldowns();
            Assert.That(cooldowns.CanCast(-1, 100), Is.False);
            Assert.That(cooldowns.CanCast(2, 100), Is.False);
        }
    }
}
