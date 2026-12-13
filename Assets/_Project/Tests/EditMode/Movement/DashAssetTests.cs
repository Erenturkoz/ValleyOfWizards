using BuyucuArena.Elements;
using BuyucuArena.Movement;
using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEditor;

namespace BuyucuArena.Tests.Movement
{
    public class DashAssetTests
    {
        [TestCase("Fire", DashKind.Dash, 5f, 0.2f, 2f, 1, 0f)]
        [TestCase("Frost", DashKind.Slide, 7.5f, 0.4f, 2.2f, 1, 90f)]
        [TestCase("Storm", DashKind.Blink, 4.5f, 0f, 2.4f, 1, 0f)]
        [TestCase("Water", DashKind.Dash, 3.5f, 0.2f, 2.4f, 2, 0f)]
        [TestCase("Earth", DashKind.Dash, 3.5f, 0.25f, 2.5f, 1, 0f)]
        public void RealKitHasItsOwnExactDash(string name, DashKind kind, float distance,
            float duration, float cooldown, int charges, float steering)
        {
            var dash = AssetDatabase.LoadAssetAtPath<DashDefinition>($"Assets/_Project/Dashes/{name}Dash.asset");
            var kit = AssetDatabase.LoadAssetAtPath<SpellKit>($"Assets/_Project/Spells/Kits/{name}Kit.asset");
            Assert.That(dash, Is.Not.Null, "Run SpellAssetBuilder before the asset tests.");
            Assert.That(kit, Is.Not.Null);
            Assert.That(kit.Dash, Is.SameAs(dash));
            Assert.That(dash.Kind, Is.EqualTo(kind));
            Assert.That(dash.Distance, Is.EqualTo(distance));
            Assert.That(dash.DurationSeconds, Is.EqualTo(duration));
            Assert.That(dash.CooldownSeconds, Is.EqualTo(cooldown));
            Assert.That(dash.Charges, Is.EqualTo(charges));
            Assert.That(dash.SteerDegreesPerSecond, Is.EqualTo(steering));
            Assert.That(dash.SlamRadius, Is.EqualTo(name == "Earth" ? 2.5f : 0f));
            Assert.That(dash.SlamDamage, Is.EqualTo(name == "Earth" ? 12 : 0));
            Assert.That(dash.SlamKnockback, Is.EqualTo(name == "Earth" ? 5f : 0f));
            Assert.That(dash.SlamElement, Is.EqualTo(name == "Earth" ? ElementKind.Earth : ElementKind.None));
            if (name == "Fire")
            {
                Assert.That(dash.TrailZone, Is.Not.Null);
                Assert.That(dash.TrailZone.Kind, Is.EqualTo(4));
                Assert.That(dash.TrailSpacing, Is.EqualTo(1.25f));
            }
            else Assert.That(dash.TrailZone, Is.Null);
        }

        [TestCase(1, 3f, 4f, 3, 0.5f, StatusKind.Burning)]
        [TestCase(2, 4.5f, 4f, 6, 0.5f, StatusKind.Burning)]
        [TestCase(3, 3f, 4f, 0, 0.5f, StatusKind.Wet)]
        [TestCase(4, 1f, 1.5f, 0, 0.25f, StatusKind.Burning)]
        public void ExistingZonesUnchanged_AndTrailAppended(int kind, float radius, float duration,
            int damage, float period, StatusKind status)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ElementCatalog>("Assets/_Project/Elements/ElementCatalog.asset");
            Assert.That(catalog.TryGetZone((byte)kind, out var zone), Is.True);
            Assert.That(zone.Radius, Is.EqualTo(radius));
            Assert.That(zone.DurationSeconds, Is.EqualTo(duration));
            Assert.That(zone.DamagePerHit, Is.EqualTo(damage));
            Assert.That(zone.PeriodSeconds, Is.EqualTo(period));
            Assert.That(zone.AppliesStatus, Is.EqualTo(status));
            if (kind == 4) Assert.That(zone.DisplayName, Is.EqualTo("Ateş İzi"));
        }
    }
}
