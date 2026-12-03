using BuyucuArena.Combat;
using NUnit.Framework;

namespace BuyucuArena.Tests.Combat
{
    public class HealthTests
    {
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
