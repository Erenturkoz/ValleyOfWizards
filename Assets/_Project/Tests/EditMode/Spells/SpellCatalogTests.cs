using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public class SpellCatalogTests
    {
        private SpellDefinition fireBolt;
        private SpellDefinition blast;
        private SpellCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            fireBolt = ScriptableObject.CreateInstance<SpellDefinition>();
            fireBolt.Id = 1;
            fireBolt.DisplayName = "Ateş Topu";
            fireBolt.Kind = SpellKind.Projectile;
            fireBolt.Damage = 20;
            fireBolt.Speed = 25f;
            fireBolt.Radius = 0.3f;
            fireBolt.Range = 40f;
            fireBolt.CooldownSeconds = 0.6f;
            fireBolt.KnockbackStrength = 4f;
            fireBolt.DelaySeconds = 0f;

            blast = ScriptableObject.CreateInstance<SpellDefinition>();
            blast.Id = 2;
            blast.DisplayName = "Patlama";
            blast.Kind = SpellKind.GroundArea;
            blast.Damage = 30;
            blast.Radius = 3f;
            blast.DelaySeconds = 0.6f;
            blast.Range = 25f;
            blast.CooldownSeconds = 4f;
            blast.KnockbackStrength = 9f;
            blast.Speed = 0f;

            catalog = ScriptableObject.CreateInstance<SpellCatalog>();
            catalog.SetSpells(new[] { fireBolt, blast });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(fireBolt);
            Object.DestroyImmediate(blast);
        }

        [Test]
        public void TryGet_ReturnsSpellById()
        {
            Assert.That(catalog.TryGet(1, out var firstSpell), Is.True);
            Assert.That(firstSpell, Is.SameAs(fireBolt));
            Assert.That(catalog.TryGet(2, out var secondSpell), Is.True);
            Assert.That(secondSpell, Is.SameAs(blast));
        }

        [Test]
        public void TryGet_UnknownId_ReturnsFalse()
        {
            Assert.That(catalog.TryGet(99, out _), Is.False);
        }

        [Test]
        public void CooldownsFor_FollowsLoadoutOrder()
        {
            var cooldowns = catalog.CooldownsFor(new byte[] { 2, 1 });

            Assert.That(cooldowns, Is.EqualTo(new[] { 4f, 0.6f }));
        }
    }
}
