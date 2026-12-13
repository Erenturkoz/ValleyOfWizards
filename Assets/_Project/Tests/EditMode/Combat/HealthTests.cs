using BuyucuArena.Combat;
using NUnit.Framework;

namespace BuyucuArena.Tests.Combat
{
    public class HealthTests
    {
        [Test]
        public void TreeEditsNeverHeal_AndLevelGrowthStillHealsOnlyItsDifference()
        {
            var health = new Health(150);
            health.ApplyDamage(60, 1);
            for (int i = 0; i < 100; i++)
            {
                health.SetMaxWithoutHealing(190);
                health.SetMaxWithoutHealing(150);
                Assert.That(health.Current, Is.EqualTo(90));
            }
            health.SetMaxWithoutHealing(80);
            Assert.That(health.Current, Is.EqualTo(80));
            health.SetMaxWithoutHealing(150);
            health.SetMax(160);
            Assert.That(health.Current, Is.EqualTo(90));
            health.ApplyDamage(1000, 2);
            health.SetMaxWithoutHealing(200);
            Assert.That(health.Current, Is.Zero);
            Assert.That(health.Max, Is.EqualTo(200));
        }

        [TestCase(100, 40, 140, 40)]
        [TestCase(130, 40, 150, 20)]
        [TestCase(150, 40, 150, 0)]
        [TestCase(0, 40, 0, 0)]
        [TestCase(100, 0, 100, 0)]
        [TestCase(100, -1, 100, 0)]
        [TestCase(100, int.MaxValue, 150, 50)]
        public void Heal_ReturnsActualGain(int current, int amount, int expected, int gained)
        {
            var health = new Health(150);
            health.ApplyDamage(150 - current, 1);
            Assert.That(health.Heal(amount), Is.EqualTo(gained));
            Assert.That(health.Current, Is.EqualTo(expected));
        }

        [Test]
        public void SetMax_Increase_HealsByDifference()
        {
            var health = new Health(150);
            health.ApplyDamage(50, 1);
            health.SetMax(160);
            Assert.That(health.Max, Is.EqualTo(160));
            Assert.That(health.Current, Is.EqualTo(110));
        }

        [TestCase(10, 5, 5)]
        [TestCase(3, 1, 1)]
        [TestCase(3, 0, 1)]
        public void SetMax_Decrease_ClampsButNeverKills(int current, int maximum, int expected)
        {
            var health = new Health(150);
            health.ApplyDamage(150 - current, 1);
            health.SetMax(maximum);
            Assert.That(health.Current, Is.EqualTo(expected));
            Assert.That(health.Max, Is.EqualTo(System.Math.Max(1, maximum)));
            Assert.That(health.IsDead, Is.False);
        }

        [Test]
        public void SetMax_WhenDead_StaysDead()
        {
            var health = new Health(150);
            health.ApplyDamage(150, 1);
            health.SetMax(190);
            Assert.That(health.Current, Is.Zero);
            Assert.That(health.Max, Is.EqualTo(150));
            health.SetMax(1);
            Assert.That(health.Current, Is.Zero);
            Assert.That(health.Max, Is.EqualTo(150));
        }

        [Test]
        public void ApplyDamage_ReducesCurrent()
        {
            var health = new Health(100);
            Assert.That(health.Current, Is.EqualTo(100));
            Assert.That(health.Max, Is.EqualTo(100));
            Assert.That(health.ApplyDamage(20, 1), Is.EqualTo(DamageResult.Damaged));
            Assert.That(health.Current, Is.EqualTo(80));
            Assert.That(health.Max, Is.EqualTo(100));
            Assert.That(health.IsDead, Is.False);
        }

        [Test]
        public void ApplyDamage_ToZero_ReturnsKilledOnce()
        {
            var health = new Health(100);
            Assert.That(health.ApplyDamage(90, 1), Is.EqualTo(DamageResult.Damaged));
            Assert.That(health.Current, Is.EqualTo(10));
            Assert.That(health.ApplyDamage(20, 2), Is.EqualTo(DamageResult.Killed));
            Assert.That(health.Current, Is.EqualTo(0));
            Assert.That(health.IsDead, Is.True);
            Assert.That(health.ApplyDamage(5, 3), Is.EqualTo(DamageResult.Ignored));
            Assert.That(health.Current, Is.EqualTo(0));
        }

        [Test]
        public void ApplyDamage_WhileInvulnerable_IsIgnored()
        {
            var health = new Health(100);
            health.SetInvulnerableUntil(100);
            Assert.That(health.IsInvulnerable(99), Is.True);
            Assert.That(health.ApplyDamage(20, 99), Is.EqualTo(DamageResult.Ignored));
            Assert.That(health.Current, Is.EqualTo(100));
            Assert.That(health.IsInvulnerable(100), Is.False);
            Assert.That(health.ApplyDamage(20, 100), Is.EqualTo(DamageResult.Damaged));
            Assert.That(health.Current, Is.EqualTo(80));
        }

        [Test]
        public void ApplyDamage_NonPositive_IsIgnored()
        {
            var health = new Health(100);
            Assert.That(health.ApplyDamage(0, 1), Is.EqualTo(DamageResult.Ignored));
            Assert.That(health.Current, Is.EqualTo(100));
            Assert.That(health.ApplyDamage(-20, 2), Is.EqualTo(DamageResult.Ignored));
            Assert.That(health.Current, Is.EqualTo(100));
            Assert.That(health.IsDead, Is.False);
        }
    }
}
