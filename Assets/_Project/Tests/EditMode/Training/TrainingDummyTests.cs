using BuyucuArena.Training;
using NUnit.Framework;

namespace BuyucuArena.Tests.Training
{
    public sealed class TrainingDummyTests
    {
        [Test]
        public void Dummy_ResetsAfterFourSecondsWithoutDamage()
        {
            var cycle = new DummyCycle();
            cycle.RecordDamage(10d);
            Assert.That(cycle.ConsumeHeal(13.999d), Is.False);
            Assert.That(cycle.ConsumeHeal(14d), Is.True);
            Assert.That(cycle.ConsumeHeal(18d), Is.False);
            cycle.RecordDamage(20d);
            cycle.RecordDamage(23d);
            Assert.That(cycle.ConsumeHeal(24d), Is.False);
            Assert.That(cycle.ConsumeHeal(27d), Is.True);
        }

        [Test]
        public void Strafe_PingPongsWithinThreeMeters()
        {
            var cycle = new DummyCycle();
            Assert.That(cycle.StrafeOffset, Is.Zero);
            cycle.AdvanceStrafe(1f);
            Assert.That(cycle.StrafeOffset, Is.EqualTo(3f).Within(0.0001f));
            cycle.AdvanceStrafe(2f);
            Assert.That(cycle.StrafeOffset, Is.EqualTo(-3f).Within(0.0001f));
            cycle.AdvanceStrafe(1f);
            Assert.That(cycle.StrafeOffset, Is.EqualTo(0f).Within(0.0001f));
            for (int i = 0; i < 10000; i++)
            {
                cycle.AdvanceStrafe(1f / 60f);
                Assert.That(cycle.StrafeOffset, Is.InRange(-3f, 3f));
            }
        }

        [Test]
        public void Strafe_LockedTimeDoesNotAdvanceThePath()
        {
            var cycle = new DummyCycle();
            cycle.AdvanceStrafe(0.5f);
            float before = cycle.StrafeOffset;
            cycle.AdvanceStrafe(0f);
            Assert.That(cycle.StrafeOffset, Is.EqualTo(before));
        }
    }
}
