using System.Collections.Generic;
using System.Linq;
using BuyucuArena.Audio;
using BuyucuArena.Combat;
using BuyucuArena.Editor;
using BuyucuArena.Elements;
using BuyucuArena.Spells;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public sealed class NewClassAssetTests
    {
        private SpellCatalog _catalog;

        [OneTimeSetUp]
        public void Build()
        {
            SpellAssetBuilder.Build();
            _catalog = AssetDatabase.LoadAssetAtPath<SpellCatalog>(SpellAssetBuilder.CatalogPath);
        }

        [Test]
        public void Earth_PreservesExistingByteValuesAndRoundTripsThroughSerializedSpell()
        {
            Assert.That((byte)ElementKind.Water, Is.EqualTo(5));
            Assert.That((byte)ElementKind.Earth, Is.EqualTo(6));
            Assert.That((ElementKind)(byte)ElementKind.Earth, Is.EqualTo(ElementKind.Earth));
            var copy = ScriptableObject.CreateInstance<SpellDefinition>();
            try
            {
                Assert.That(_catalog.TryGet(23, out var hammer), Is.True);
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(hammer), copy);
                Assert.That(copy.Element, Is.EqualTo(ElementKind.Earth));
                var resolved = SpellResolver.Resolve(copy, null, 1f, 1f);
                Assert.That(resolved.Element, Is.EqualTo(ElementKind.Earth));
                Assert.That(resolved.Tags, Is.EqualTo(SpellTags.Shatters));
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [Test]
        public void Undertow_ResolvedImpulsePullsTowardCentre()
        {
            Assert.That(_catalog.TryGet(18, out var undertow), Is.True);
            var spell = SpellResolver.Resolve(undertow, null, 1f, 1f);
            var victim = new Vector3(3f, 5f, 4f);
            var impulse = KnockbackMath.Impulse(Vector3.zero, victim, spell.KnockbackStrength);
            Assert.That(Vector3.Dot(impulse, new Vector3(-3f, 0f, -4f)), Is.GreaterThan(0f));
            Assert.That(impulse.y, Is.Zero);
            Assert.That(impulse.magnitude, Is.EqualTo(9f).Within(0.0001f));
        }

        [Test]
        public void Shallows_PulsesWetWithoutDamageOrFirestormReaction()
        {
            Assert.That(_catalog.TryGet(19, out var shallows), Is.True);
            Assert.That(shallows.Damage, Is.EqualTo(6));
            Assert.That(shallows.AppliesStatus, Is.EqualTo(StatusKind.Wet));
            var elements = AssetDatabase.LoadAssetAtPath<ElementCatalog>(SpellAssetBuilder.ElementCatalogPath);
            elements.BuildRules(1f / 60f);
            var rule = elements.ZoneRules.Single(z => z.Kind == shallows.LeavesZone.Kind);
            Assert.That(rule.DamagePerHit, Is.Zero);
            Assert.That(rule.AppliesStatus, Is.EqualTo(StatusKind.Wet));
            var zones = new ZoneSet(elements.ZoneRules);
            Assert.That(zones.Add(rule.Kind, Vector3.zero, 42, 0), Is.GreaterThanOrEqualTo(0));
            var pulses = new List<ZonePulse>();
            zones.Tick(rule.PeriodTicks, pulses, new List<int>());
            Assert.That(pulses.Count, Is.EqualTo(1));
            Assert.That(pulses[0].Damage, Is.Zero);
            Assert.That(pulses[0].AppliesStatus, Is.EqualTo(StatusKind.Wet));
            Assert.That(ReactionResolver.TryResolveZone(elements.ReactionRules, rule.Kind,
                ElementKind.Wind, SpellTags.None, out _), Is.False);
            Assert.That(elements.ReactionRules.Count, Is.EqualTo(6));
            Assert.That(ReactionResolver.TryResolveStatus(elements.ReactionRules, StatusKind.Frozen,
                ElementKind.Earth, SpellTags.Shatters, out var reaction), Is.True);
            Assert.That(reaction.Id, Is.EqualTo(1));
        }

        [TestCase(3, "Water", "Su", "2BC6A5", "class-water", 17, 18, 21)]
        [TestCase(4, "Earth", "Toprak", "C08E55", "class-earth", 22, 23, 27)]
        public void PaletteAndLobby_ShowNewKit(int index, string assetName, string displayName,
            string hex, string uss, int left, int right, int ultimate)
        {
            byte kit = (byte)index;
            Assert.That(ClassPalette.KitCount, Is.EqualTo(5));
            Assert.That(ClassPalette.NameOf(kit), Is.EqualTo(displayName));
            Assert.That(ColorUtility.ToHtmlStringRGB(ClassPalette.ColorOf(kit)), Is.EqualTo(hex));
            Assert.That(ClassPalette.UssClassOf(kit), Is.EqualTo(uss));
            Assert.That(ClassPalette.ColorOfElement(index == 3 ? ElementKind.Water : ElementKind.Earth),
                Is.EqualTo(ClassPalette.ColorOf(kit)));
            var kits = new SpellKit[ClassPalette.KitCount];
            kits[index] = AssetDatabase.LoadAssetAtPath<SpellKit>($"Assets/_Project/Spells/Kits/{assetName}Kit.asset");
            Assert.That(kits[index].Tree.SpellFor(0, default), Is.EqualTo(left));
            Assert.That(kits[index].Tree.SpellFor(1, default), Is.EqualTo(right));
            Assert.That(kits[index].UltimateSpellId, Is.EqualTo(ultimate));
            LobbyKitInfo.Build(_catalog, kits, out var spells, out var emblems);
            Assert.That(spells.Length, Is.EqualTo(5));
            Assert.That(emblems.Length, Is.EqualTo(5));
            Assert.That(spells[index].Select(s => s.Name), Is.EqualTo(new[] { left, right, ultimate }
                .Select(id => { _catalog.TryGet((byte)id, out var spell); return spell.DisplayName; })));
            Assert.That(spells[index].All(s => s.Icon != null), Is.True);
        }

        [TestCase(17, 5)][TestCase(21, 5)][TestCase(23, 4)][TestCase(27, 2)]
        public void MissingSpecificSound_UsesFallbackAndSpecificEntryWins(int id, int fallbackId)
        {
            var bank = ScriptableObject.CreateInstance<SoundBank>();
            try
            {
                _catalog.TryGet((byte)id, out var spell);
                Assert.That(bank.TryGetSpell(spell, out _), Is.False);
                var fallback = new SpellSoundEntry { spellId = (byte)fallbackId };
                bank.spells = new[] { fallback };
                Assert.That(bank.TryGetSpell(spell, out var result), Is.True);
                Assert.That(result, Is.SameAs(fallback));
                var specific = new SpellSoundEntry { spellId = (byte)id };
                bank.spells = new[] { fallback, specific };
                Assert.That(bank.TryGetSpell(spell, out result), Is.True);
                Assert.That(result, Is.SameAs(specific));
            }
            finally { Object.DestroyImmediate(bank); }
        }
    }
}
