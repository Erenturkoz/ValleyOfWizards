using System.Collections.Generic;
using BuyucuArena.Editor;
using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public sealed class EnergyCostAssetTests
    {
        [OneTimeSetUp] public void Build() => SpellAssetBuilder.Build();

        [Test]
        public void AllSpellCosts_MatchBasicsUltimatesAndOtherSpells()
        {
            const string root = "Assets/_Project/Spells/";
            var catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            var basics = new HashSet<byte>();
            foreach (string name in new[] { "FireBolt", "IceLance", "Lightning", "WaterBead", "Pebble" })
            {
                var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(root + name + ".asset");
                Assert.That(spell, Is.Not.Null, name);
                Assert.That(spell.EnergyCost, Is.EqualTo(6), name);
                basics.Add(spell.Id);
            }
            var ultimates = new HashSet<byte>();
            foreach (string name in new[] { "Fire", "Frost", "Storm", "Water", "Earth" })
            {
                var kit = AssetDatabase.LoadAssetAtPath<SpellKit>(root + "Kits/" + name + "Kit.asset");
                Assert.That(kit, Is.Not.Null, name);
                Assert.That(catalog.TryGet(kit.UltimateSpellId, out var spell), Is.True, name);
                Assert.That(spell.EnergyCost, Is.EqualTo(45), name);
                ultimates.Add(spell.Id);
            }
            Assert.That(catalog.Spells.Count, Is.EqualTo(27));
            foreach (var spell in catalog.Spells)
            {
                int expected = basics.Contains(spell.Id) ? 6 : ultimates.Contains(spell.Id) ? 45 : 20;
                Assert.That(spell.EnergyCost, Is.EqualTo(expected), spell.name);
                Assert.That(SpellResolver.Resolve(spell, null, 0.8f, 1.2f).EnergyCost,
                    Is.EqualTo(expected), spell.name);
            }
        }

        [TestCase(6)]
        [TestCase(20)]
        [TestCase(45)]
        public void Resolve_ModifiersDoNotChangeEnergyCost(int cost)
        {
            var spell = ScriptableObject.CreateInstance<SpellDefinition>();
            var modifier = ScriptableObject.CreateInstance<SpellModifier>();
            try
            {
                spell.EnergyCost = cost;
                spell.BaseModifier = modifier;
                modifier.CooldownMultiplier = 0.5f;
                modifier.DamageMultiplier = 2f;
                modifier.ProjectileCount = 3;
                Assert.That(SpellResolver.Resolve(spell, new[] { modifier }, 0.8f, 1.2f).EnergyCost,
                    Is.EqualTo(cost));
            }
            finally
            {
                Object.DestroyImmediate(spell);
                Object.DestroyImmediate(modifier);
            }
        }
    }
}
