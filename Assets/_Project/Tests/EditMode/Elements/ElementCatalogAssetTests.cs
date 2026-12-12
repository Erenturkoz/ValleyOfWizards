using BuyucuArena.Elements;
using NUnit.Framework;
using UnityEditor;

namespace BuyucuArena.Tests.Elements
{
    /// <summary>Guards the generated catalog asset: a data mistake should fail here, not at player spawn.</summary>
    public class ElementCatalogAssetTests
    {
        private const string CatalogPath = "Assets/_Project/Elements/ElementCatalog.asset";
        private const float TickDelta = 1f / 60f;

        [Test]
        public void GeneratedCatalog_BuildsRulesAcceptedByStatusAndZoneSets()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, CatalogPath);
            catalog.BuildRules(TickDelta);

            Assert.That(catalog.StatusRules.Count, Is.EqualTo(5));
            Assert.That(catalog.ZoneRules.Count, Is.EqualTo(3)); // lava pool, firestorm, shallows (Plan 11)
            Assert.DoesNotThrow(() => new StatusSet(catalog.StatusRules, 60));
            Assert.DoesNotThrow(() => new ZoneSet(catalog.ZoneRules));

            for (int i = 0; i < catalog.ReactionRules.Count; i++)
                Assert.That(catalog.ReactionRules[i].Id, Is.EqualTo(i + 1));
            Assert.That(catalog.ReactionRules.Count, Is.EqualTo(6));
            Assert.That(catalog.ControlImmunitySeconds, Is.EqualTo(3f));

            Assert.That(catalog.TryGetStatus(StatusKind.Frozen, out var frozen), Is.True);
            Assert.That(frozen.DurationSeconds, Is.EqualTo(1.2f));
            Assert.That(frozen.LocksControl, Is.True);
            Assert.That(catalog.TryGetReaction(4, out var electrocute), Is.True);
            Assert.That(electrocute.DisplayName, Is.EqualTo("Elektrik Çarpması"));
            Assert.That(catalog.TryGetZone(1, out var ground), Is.True);
            Assert.That(ground.Radius, Is.EqualTo(3f));
        }
    }
}
