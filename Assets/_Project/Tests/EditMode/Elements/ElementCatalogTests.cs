using System.Collections.Generic;
using System.Reflection;
using BuyucuArena.Elements;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Elements
{
    public class ElementCatalogTests
    {
        private const float TickDelta = 1f / 60f;
        private readonly List<ScriptableObject> created = new List<ScriptableObject>();
        private ElementCatalog catalog;
        private StatusDefinition burning;
        private StatusDefinition chilled;
        private StatusDefinition frozen;
        private ReactionDefinition[] reactions;
        private ZoneDefinition burningGround;
        private ZoneDefinition firestorm;

        [SetUp]
        public void SetUp()
        {
            burning = Create<StatusDefinition>();
            SetFields(burning, ("kind", StatusKind.Burning), ("durationSeconds", 3f),
                ("periodicDamage", 2), ("periodSeconds", 0.5f),
                ("moveMultiplier", 1f), ("locksControl", false));
            chilled = Create<StatusDefinition>();
            SetFields(chilled, ("kind", StatusKind.Chilled), ("durationSeconds", 3f),
                ("periodicDamage", 0), ("periodSeconds", 0f),
                ("moveMultiplier", 0.7f), ("locksControl", false));
            frozen = Create<StatusDefinition>();
            SetFields(frozen, ("kind", StatusKind.Frozen), ("durationSeconds", 1.5f),
                ("periodicDamage", 0), ("periodSeconds", 0f),
                ("moveMultiplier", 1f), ("locksControl", true));

            reactions = new[]
            {
                CreateReaction(1, requiredStatus: StatusKind.Frozen,
                    requiredTags: SpellTags.Shatters, bonusDamage: 25,
                    knockbackStrength: 14f, consumesStatus: StatusKind.Frozen),
                CreateReaction(2, requiredStatus: StatusKind.Frozen,
                    triggerElement: ElementKind.Fire, bonusDamage: 15,
                    consumesStatus: StatusKind.Frozen, resultStatus: StatusKind.Wet),
                CreateReaction(3, requiredStatus: StatusKind.Chilled,
                    triggerElement: ElementKind.Frost, consumesStatus: StatusKind.Chilled,
                    resultStatus: StatusKind.Frozen),
                CreateReaction(4, requiredStatus: StatusKind.Wet,
                    triggerElement: ElementKind.Lightning, bonusDamage: 10,
                    consumesStatus: StatusKind.Wet, resultStatus: StatusKind.Stunned),
                CreateReaction(5, requiredStatus: StatusKind.Burning,
                    triggerElement: ElementKind.Frost, bonusDamage: 15,
                    consumesStatus: StatusKind.Burning, resultStatus: StatusKind.Wet,
                    areaRadius: 3f, areaDamage: 15, areaStatus: StatusKind.Wet),
                CreateReaction(6, target: ReactionTarget.Zone, requiredZoneKind: 1,
                    triggerElement: ElementKind.Wind, resultZoneKind: 2,
                    zoneRadiusMultiplier: 1.5f)
            };

            burningGround = CreateZone(1, 3f, 3);
            firestorm = CreateZone(2, 4.5f, 6);
            catalog = Create<ElementCatalog>();
            catalog.SetStatuses(new[] { burning, chilled, frozen });
            catalog.SetReactions(reactions);
            catalog.SetZones(new[] { burningGround, firestorm });
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
                Object.DestroyImmediate(created[i]);
            created.Clear();
        }

        [Test]
        public void BuildRules_ConvertsSecondsToTicks()
        {
            catalog.BuildRules(TickDelta);

            Assert.That(catalog.StatusRules.Count, Is.EqualTo(3));
            var rule = catalog.StatusRules[0];
            Assert.That(rule.Kind, Is.EqualTo(StatusKind.Burning));
            Assert.That(rule.DurationTicks, Is.EqualTo(180u));
            Assert.That(rule.PeriodTicks, Is.EqualTo(30u));
            Assert.That(rule.PeriodicDamage, Is.EqualTo(2));
            Assert.That(rule.MoveMultiplier, Is.EqualTo(1f));
            Assert.That(rule.LocksControl, Is.False);
        }

        [Test]
        public void BuildRules_NonPeriodicStatuses_CopySlowAndControlLock()
        {
            catalog.BuildRules(TickDelta);

            var slow = catalog.StatusRules[1];
            Assert.That(slow.Kind, Is.EqualTo(StatusKind.Chilled));
            Assert.That(slow.DurationTicks, Is.EqualTo(180u));
            Assert.That(slow.PeriodTicks, Is.Zero);
            Assert.That(slow.PeriodicDamage, Is.Zero);
            Assert.That(slow.MoveMultiplier, Is.EqualTo(0.7f));
            Assert.That(slow.LocksControl, Is.False);
            var locked = catalog.StatusRules[2];
            Assert.That(locked.Kind, Is.EqualTo(StatusKind.Frozen));
            Assert.That(locked.DurationTicks, Is.EqualTo(90u));
            Assert.That(locked.PeriodTicks, Is.Zero);
            Assert.That(locked.PeriodicDamage, Is.Zero);
            Assert.That(locked.MoveMultiplier, Is.EqualTo(1f));
            Assert.That(locked.LocksControl, Is.True);
        }

        [Test]
        public void BuildRules_ZoneRules_ConvertSecondsAndCopyEffects()
        {
            catalog.BuildRules(TickDelta);

            Assert.That(catalog.ZoneRules.Count, Is.EqualTo(2));
            for (int i = 0; i < 2; i++)
            {
                var rule = catalog.ZoneRules[i];
                Assert.That(rule.Kind, Is.EqualTo((byte)(i + 1)));
                Assert.That(rule.Radius, Is.EqualTo(i == 0 ? 3f : 4.5f));
                Assert.That(rule.DurationTicks, Is.EqualTo(240u));
                Assert.That(rule.PeriodTicks, Is.EqualTo(30u));
                Assert.That(rule.DamagePerHit, Is.EqualTo(i == 0 ? 3 : 6));
                Assert.That(rule.AppliesStatus, Is.EqualTo(StatusKind.Burning));
            }
        }

        [Test]
        public void ReactionRules_KeepCatalogOrder()
        {
            catalog.BuildRules(TickDelta);

            Assert.That(ReactionIds(), Is.EqualTo(new byte[] { 1, 2, 3, 4, 5, 6 }));
        }

        [Test]
        public void ReactionRules_CustomCatalogOrder_IsNotSortedById()
        {
            catalog.SetReactions(new[] { reactions[5], reactions[0], reactions[4] });
            catalog.BuildRules(TickDelta);

            Assert.That(ReactionIds(), Is.EqualTo(new byte[] { 6, 1, 5 }));
        }

        [Test]
        public void ReactionRules_CopyAllSecondsFreeFields()
        {
            catalog.BuildRules(TickDelta);

            AssertReaction(catalog.ReactionRules[0], new ReactionRule(1,
                ReactionTarget.Status, StatusKind.Frozen, 0, ElementKind.None,
                SpellTags.Shatters, 25, 14f, StatusKind.Frozen, StatusKind.None,
                0f, 0, StatusKind.None, 0, 1f));
            AssertReaction(catalog.ReactionRules[4], new ReactionRule(5,
                ReactionTarget.Status, StatusKind.Burning, 0, ElementKind.Frost,
                SpellTags.None, 15, 0f, StatusKind.Burning, StatusKind.Wet,
                3f, 15, StatusKind.Wet, 0, 1f));
            AssertReaction(catalog.ReactionRules[5], new ReactionRule(6,
                ReactionTarget.Zone, StatusKind.None, 1, ElementKind.Wind,
                SpellTags.None, 0, 0f, StatusKind.None, StatusKind.None,
                0f, 0, StatusKind.None, 2, 1.5f));
        }

        [Test]
        public void TryGetStatus_UnknownKind_ReturnsFalse()
        {
            Assert.That(catalog.TryGetStatus((StatusKind)128, out var definition), Is.False);
            Assert.That(definition, Is.Null);
        }

        [Test]
        public void TryGet_ReturnsOriginalDefinitionsByKindOrId()
        {
            // Definition lookup must also work before the simulation rules are built.
            Assert.That(catalog.TryGetStatus(StatusKind.Frozen, out var status), Is.True);
            Assert.That(status, Is.SameAs(frozen));
            Assert.That(catalog.TryGetReaction(6, out var reaction), Is.True);
            Assert.That(reaction, Is.SameAs(reactions[5]));
            Assert.That(catalog.TryGetZone(2, out var zone), Is.True);
            Assert.That(zone, Is.SameAs(firestorm));
        }

        [Test]
        public void TryGetReactionAndZone_UnknownIds_ReturnFalse()
        {
            Assert.That(catalog.TryGetReaction(99, out var reaction), Is.False);
            Assert.That(reaction, Is.Null);
            Assert.That(catalog.TryGetZone(99, out var zone), Is.False);
            Assert.That(zone, Is.Null);
        }

        [Test]
        public void BuildRules_CalledTwice_DoesNotDuplicateEntries()
        {
            catalog.BuildRules(TickDelta);
            catalog.BuildRules(TickDelta);

            Assert.That(catalog.StatusRules.Count, Is.EqualTo(3));
            Assert.That(catalog.ZoneRules.Count, Is.EqualTo(2));
            Assert.That(ReactionIds(), Is.EqualTo(new byte[] { 1, 2, 3, 4, 5, 6 }));
            Assert.That(catalog.StatusRules[0].DurationTicks, Is.EqualTo(180u));
            Assert.That(catalog.ZoneRules[0].DurationTicks, Is.EqualTo(240u));
        }

        [Test]
        public void ControlImmunitySeconds_DefaultsToOneSecond()
        {
            Assert.That(catalog.ControlImmunitySeconds, Is.EqualTo(1f));
        }

        private T Create<T>() where T : ScriptableObject
        {
            var instance = ScriptableObject.CreateInstance<T>();
            created.Add(instance);
            return instance;
        }

        // Definitions expose read-only properties; populate their serialized backing fields
        // without adding a test-only mutation API to the runtime ScriptableObjects.
        private static void SetFields(ScriptableObject target,
            params (string Name, object Value)[] values)
        {
            foreach (var value in values)
            {
                var field = target.GetType().GetField(value.Name,
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(field, Is.Not.Null, $"Missing serialized field {target.GetType().Name}.{value.Name}");
                Assert.That(field.IsDefined(typeof(SerializeField), false), Is.True,
                    $"{target.GetType().Name}.{value.Name} must be serialized");
                field.SetValue(target, value.Value);
                string propertyName = char.ToUpperInvariant(value.Name[0]) + value.Name.Substring(1);
                var property = target.GetType().GetProperty(propertyName,
                    BindingFlags.Instance | BindingFlags.Public);
                Assert.That(property, Is.Not.Null, $"Missing public property {propertyName}");
                Assert.That(property.GetGetMethod(), Is.Not.Null);
                Assert.That(property.GetSetMethod(), Is.Null, $"{propertyName} must be read-only");
                Assert.That(property.GetValue(target), Is.EqualTo(value.Value), propertyName);
            }
        }

        private ZoneDefinition CreateZone(byte kind, float radius, int damagePerHit)
        {
            var definition = Create<ZoneDefinition>();
            SetFields(definition, ("kind", kind), ("radius", radius),
                ("durationSeconds", 4f), ("damagePerHit", damagePerHit),
                ("periodSeconds", 0.5f), ("appliesStatus", StatusKind.Burning));
            return definition;
        }

        private ReactionDefinition CreateReaction(byte id,
            ReactionTarget target = ReactionTarget.Status,
            StatusKind requiredStatus = StatusKind.None, byte requiredZoneKind = 0,
            ElementKind triggerElement = ElementKind.None, SpellTags requiredTags = SpellTags.None,
            int bonusDamage = 0, float knockbackStrength = 0f,
            StatusKind consumesStatus = StatusKind.None, StatusKind resultStatus = StatusKind.None,
            float areaRadius = 0f, int areaDamage = 0, StatusKind areaStatus = StatusKind.None,
            byte resultZoneKind = 0, float zoneRadiusMultiplier = 1f)
        {
            var definition = Create<ReactionDefinition>();
            SetFields(definition, ("id", id), ("target", target),
                ("requiredStatus", requiredStatus), ("requiredZoneKind", requiredZoneKind),
                ("triggerElement", triggerElement), ("requiredTags", requiredTags),
                ("bonusDamage", bonusDamage), ("knockbackStrength", knockbackStrength),
                ("consumesStatus", consumesStatus), ("resultStatus", resultStatus),
                ("areaRadius", areaRadius), ("areaDamage", areaDamage),
                ("areaStatus", areaStatus), ("resultZoneKind", resultZoneKind),
                ("zoneRadiusMultiplier", zoneRadiusMultiplier));
            return definition;
        }

        private byte[] ReactionIds()
        {
            var ids = new byte[catalog.ReactionRules.Count];
            for (int i = 0; i < ids.Length; i++)
                ids[i] = catalog.ReactionRules[i].Id;
            return ids;
        }

        private static void AssertReaction(ReactionRule actual, ReactionRule expected)
        {
            Assert.That(actual.Id, Is.EqualTo(expected.Id));
            Assert.That(actual.Target, Is.EqualTo(expected.Target));
            Assert.That(actual.RequiredStatus, Is.EqualTo(expected.RequiredStatus));
            Assert.That(actual.RequiredZoneKind, Is.EqualTo(expected.RequiredZoneKind));
            Assert.That(actual.TriggerElement, Is.EqualTo(expected.TriggerElement));
            Assert.That(actual.RequiredTags, Is.EqualTo(expected.RequiredTags));
            Assert.That(actual.BonusDamage, Is.EqualTo(expected.BonusDamage));
            Assert.That(actual.KnockbackStrength, Is.EqualTo(expected.KnockbackStrength));
            Assert.That(actual.ConsumesStatus, Is.EqualTo(expected.ConsumesStatus));
            Assert.That(actual.ResultStatus, Is.EqualTo(expected.ResultStatus));
            Assert.That(actual.AreaRadius, Is.EqualTo(expected.AreaRadius));
            Assert.That(actual.AreaDamage, Is.EqualTo(expected.AreaDamage));
            Assert.That(actual.AreaStatus, Is.EqualTo(expected.AreaStatus));
            Assert.That(actual.ResultZoneKind, Is.EqualTo(expected.ResultZoneKind));
            Assert.That(actual.ZoneRadiusMultiplier, Is.EqualTo(expected.ZoneRadiusMultiplier));
        }
    }
}
