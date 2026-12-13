using System.Collections.Generic;
using System.Linq;
using BuyucuArena.Common;
using BuyucuArena.Editor;
using BuyucuArena.Elements;
using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;

namespace BuyucuArena.Tests.Spells
{
    public sealed class ControlBalanceAssetTests
    {
        private const float TickDelta = 1f / 60f;
        private SpellCatalog _spells;
        private ElementCatalog _elements;

        [OneTimeSetUp]
        public void Build()
        {
            SpellAssetBuilder.Build();
            _spells = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            _elements = AssetDatabase.LoadAssetAtPath<ElementCatalog>(SpellAssetBuilder.ElementCatalogPath);
            Assert.That(_spells, Is.Not.Null);
            Assert.That(_elements, Is.Not.Null);
            _elements.BuildRules(TickDelta);
        }

        [Test]
        public void ControlTimes()
        {
            Assert.That(_elements.TryGetStatus(StatusKind.Frozen, out var frozen), Is.True);
            Assert.That(frozen.DurationSeconds, Is.EqualTo(1.2f));
            Assert.That(_elements.TryGetStatus(StatusKind.Stunned, out var stunned), Is.True);
            Assert.That(stunned.DurationSeconds, Is.EqualTo(0.8f));
            Assert.That(_elements.ControlImmunitySeconds, Is.EqualTo(3f));
        }

        [TestCase(10, 13f)] // Cyclone
        [TestCase(21, 13f)] // Tide
        [TestCase(27, 12f)] // Quake
        [TestCase(20, 10f)] // FoamRing
        [TestCase(7, 10f)]  // WindBlast
        [TestCase(2, 9f)]   // Blast
        [TestCase(8, 10f)]  // Meteor
        [TestCase(15, -9f)] // Tornado
        [TestCase(18, -9f)] // Undertow
        public void KnockbackStrengths(int id, float expected)
        {
            Assert.That(_spells.TryGet((byte)id, out var spell), Is.True);
            Assert.That(spell.KnockbackStrength, Is.EqualTo(expected), spell.name);
        }

        [Test]
        public void ShatterReaction_KnockbackStrengthIsEleven()
        {
            Assert.That(_elements.TryGetReaction(1, out var shatter), Is.True);
            Assert.That(shatter.KnockbackStrength, Is.EqualTo(11f));
        }

        [Test]
        public void EverySpellDealsDamage_AndNothingHeals()
        {
            Assert.That(_spells.Spells, Is.Not.Empty);
            foreach (var spell in _spells.Spells)
            {
                Assert.That(spell, Is.Not.Null);
                Assert.That(spell.Damage, Is.GreaterThan(0), spell.name);
            }

            var modifiers = AssetDatabase.FindAssets("t:SpellModifier", new[] { "Assets/_Project" });
            Assert.That(modifiers, Is.Not.Empty);
            foreach (var guid in modifiers)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var modifier = AssetDatabase.LoadAssetAtPath<SpellModifier>(path);
                Assert.That(modifier, Is.Not.Null, path);
                Assert.That(modifier.DamageMultiplier, Is.GreaterThan(0f), path);
            }

            Assert.That(_elements.StatusRules, Is.Not.Empty);
            foreach (var status in _elements.StatusRules)
                Assert.That(status.PeriodicDamage, Is.GreaterThanOrEqualTo(0), status.Kind.ToString());
            Assert.That(_elements.ZoneRules, Is.Not.Empty);
            foreach (var zone in _elements.ZoneRules)
                Assert.That(zone.DamagePerHit, Is.GreaterThanOrEqualTo(0), zone.Kind.ToString());
            Assert.That(_elements.ReactionRules, Is.Not.Empty);
            foreach (var reaction in _elements.ReactionRules)
            {
                Assert.That(reaction.BonusDamage, Is.GreaterThanOrEqualTo(0), reaction.Id.ToString());
                Assert.That(reaction.AreaDamage, Is.GreaterThanOrEqualTo(0), reaction.Id.ToString());
            }
        }

        [Test]
        public void RainCloudAndShallows_DealSixDamage()
        {
            Assert.That(_spells.TryGet(5, out var rainCloud), Is.True);
            Assert.That(rainCloud.Damage, Is.EqualTo(6));
            Assert.That(_spells.TryGet(19, out var shallows), Is.True);
            Assert.That(shallows.Damage, Is.EqualTo(6));
            Assert.That(shallows.LeavesZone, Is.Not.Null);
            Assert.That(shallows.LeavesZone.Kind, Is.EqualTo(3));
            Assert.That(shallows.LeavesZone.DamagePerHit, Is.Zero);
            Assert.That(_elements.ZoneRules.Single(z => z.Kind == 3).DamagePerHit, Is.Zero);
        }

        [Test]
        public void Refreeze_IsRefusedForThreeSeconds()
        {
            uint immunityTicks = (uint)TickMath.SecondsToTicks(_elements.ControlImmunitySeconds, TickDelta);
            Assert.That(immunityTicks, Is.EqualTo(180u));
            var statuses = new StatusSet(_elements.StatusRules, immunityTicks);
            var hits = new List<PeriodicHit>();
            Assert.That(statuses.TryApply(StatusKind.Frozen, 7, 0), Is.True);
            Assert.That(statuses.RemainingTicks(StatusKind.Frozen, 0), Is.EqualTo(72u));
            statuses.Tick(71, hits);
            Assert.That(statuses.Has(StatusKind.Frozen), Is.True);
            statuses.Tick(72, hits);
            Assert.That(statuses.Has(StatusKind.Frozen), Is.False);
            Assert.That(statuses.IsControlLocked, Is.False);
            Assert.That(statuses.TryApply(StatusKind.Frozen, 9, 72), Is.False);
            Assert.That(statuses.TryApply(StatusKind.Burning, 9, 73), Is.True);
            statuses.Tick(103, hits);
            Assert.That(hits.Count, Is.EqualTo(1));
            Assert.That(hits[0].Kind, Is.EqualTo(StatusKind.Burning));
            Assert.That(hits[0].Damage, Is.EqualTo(2));
            const StatusKind locks = StatusKind.Frozen | StatusKind.Stunned;
            Assert.That(ReactionResolver.TryResolveStatus(_elements.ReactionRules, statuses.Active,
                ElementKind.Frost, SpellTags.None, locks, out var steam), Is.True);
            Assert.That(steam.Id, Is.EqualTo(5));
            Assert.That(steam.BonusDamage, Is.EqualTo(15));
            Assert.That(steam.AreaDamage, Is.EqualTo(15));
            Assert.That(statuses.TryApply(steam.ResultStatus, 9, 103), Is.True);
            Assert.That(statuses.TryApply(StatusKind.Frozen, 9, 251), Is.False);
            Assert.That(statuses.TryApply(StatusKind.Frozen, 9, 252), Is.True);
        }
    }
}
