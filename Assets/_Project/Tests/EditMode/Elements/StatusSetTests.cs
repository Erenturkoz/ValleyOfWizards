using System.Collections.Generic;
using BuyucuArena.Combat;
using BuyucuArena.Common;
using BuyucuArena.Elements;
using NUnit.Framework;

namespace BuyucuArena.Tests.Elements
{
    public class StatusSetTests
    {
        [Test]
        public void TryApply_SetsActiveAndApplier()
        {
            var statuses = ElementTestRules.NewStatusSet();
            Assert.That(statuses.TryApply(StatusKind.Burning, 7, 0), Is.True);
            Assert.That(statuses.Active, Is.EqualTo(StatusKind.Burning));
            Assert.That(statuses.Has(StatusKind.Burning), Is.True);
            Assert.That(statuses.ApplierOf(StatusKind.Burning), Is.EqualTo(7));
            Assert.That(statuses.ApplierOf(StatusKind.Wet), Is.EqualTo(HitInfo.NoAttacker));
        }

        [Test]
        public void TryApply_Again_RefreshesDuration_NotStacks()
        {
            var statuses = ElementTestRules.NewStatusSet();
            statuses.TryApply(StatusKind.Burning, 7, 0);
            Assert.That(statuses.RemainingTicks(StatusKind.Burning, 100), Is.EqualTo(80u));
            Assert.That(statuses.TryApply(StatusKind.Burning, 9, 100), Is.True);
            Assert.That(statuses.RemainingTicks(StatusKind.Burning, 100), Is.EqualTo(180u));
            Assert.That(statuses.ApplierOf(StatusKind.Burning), Is.EqualTo(9));
        }

        [Test]
        public void Tick_RemovesExpired()
        {
            var statuses = ElementTestRules.NewStatusSet();
            var hits = new List<PeriodicHit>();
            statuses.TryApply(StatusKind.Wet, 7, 0);
            statuses.Tick(299, hits);
            Assert.That(statuses.Has(StatusKind.Wet), Is.True);
            Assert.That(statuses.RemainingTicks(StatusKind.Wet, 299), Is.EqualTo(1u));
            statuses.Tick(300, hits);
            Assert.That(statuses.Has(StatusKind.Wet), Is.False);
            Assert.That(statuses.Active, Is.EqualTo(StatusKind.None));
            Assert.That(statuses.RemainingTicks(StatusKind.Wet, 300), Is.Zero);
            Assert.That(statuses.ApplierOf(StatusKind.Wet), Is.EqualTo(HitInfo.NoAttacker));
            Assert.That(hits, Is.Empty);
        }

        [Test]
        public void Tick_Burning_EmitsPeriodicHitEvery30Ticks()
        {
            var statuses = ElementTestRules.NewStatusSet();
            var hits = new List<PeriodicHit>();
            statuses.TryApply(StatusKind.Burning, 7, 0);
            for (uint tick = 0; tick <= 180; tick++)
            {
                hits.Clear();
                statuses.Tick(tick, hits);
                bool due = tick > 0 && tick % 30 == 0;
                Assert.That(hits.Count, Is.EqualTo(due ? 1 : 0), $"Tick {tick}");
                if (due)
                {
                    Assert.That(hits[0].Kind, Is.EqualTo(StatusKind.Burning));
                    Assert.That(hits[0].Damage, Is.EqualTo(2));
                    Assert.That(hits[0].ApplierClientId, Is.EqualTo(7));
                }
            }
            Assert.That(statuses.Has(StatusKind.Burning), Is.False);
            hits.Clear();
            statuses.Tick(210, hits);
            Assert.That(hits, Is.Empty);
        }

        [Test]
        public void Frozen_LocksControl_Chilled_Slows()
        {
            var statuses = ElementTestRules.NewStatusSet();
            Assert.That(statuses.IsControlLocked, Is.False);
            Assert.That(statuses.MoveMultiplier, Is.EqualTo(1f));
            statuses.TryApply(StatusKind.Chilled, 7, 0);
            Assert.That(statuses.IsControlLocked, Is.False);
            Assert.That(statuses.MoveMultiplier, Is.EqualTo(0.7f).Within(0.0001f));
            statuses.TryApply(StatusKind.Frozen, 7, 0);
            Assert.That(statuses.IsControlLocked, Is.True);
            Assert.That(statuses.RemainingTicks(StatusKind.Frozen, 0), Is.EqualTo(90u));
            Assert.That(statuses.RemainingTicks(StatusKind.Chilled, 0), Is.EqualTo(180u));
        }

        [Test]
        public void ControlLock_ImmunityAfterEnd_BlocksChainLock()
        {
            var statuses = ElementTestRules.NewStatusSet();
            statuses.TryApply(StatusKind.Frozen, 7, 0);
            statuses.Tick(90, new List<PeriodicHit>());
            Assert.That(statuses.Has(StatusKind.Frozen), Is.False);
            Assert.That(statuses.IsControlLocked, Is.False);
            Assert.That(statuses.TryApply(StatusKind.Stunned, 9, 100), Is.False);
            Assert.That(statuses.Has(StatusKind.Stunned), Is.False);
            Assert.That(statuses.TryApply(StatusKind.Stunned, 9, 149), Is.False);
            Assert.That(statuses.TryApply(StatusKind.Stunned, 9, 150), Is.True);
            Assert.That(statuses.IsControlLocked, Is.True);
            Assert.That(statuses.RemainingTicks(StatusKind.Stunned, 150), Is.EqualTo(60u));
        }

        [Test]
        public void Remove_LockingStatus_StartsImmunity()
        {
            var statuses = ElementTestRules.NewStatusSet();
            statuses.TryApply(StatusKind.Frozen, 7, 0);
            statuses.Remove(StatusKind.Frozen, 10);
            Assert.That(statuses.Has(StatusKind.Frozen), Is.False);
            Assert.That(statuses.IsControlLocked, Is.False);
            Assert.That(statuses.TryApply(StatusKind.Stunned, 9, 30), Is.False);
            Assert.That(statuses.TryApply(StatusKind.Stunned, 9, 69), Is.False);
            Assert.That(statuses.TryApply(StatusKind.Stunned, 9, 70), Is.True);
            Assert.That(statuses.IsControlLocked, Is.True);
        }
    }

    internal static class ElementTestRules
    {
        internal const float TickDelta = 1f / 60f;

        internal static uint Ticks(float seconds) =>
            (uint)TickMath.SecondsToTicks(seconds, TickDelta);

        internal static StatusSet NewStatusSet() =>
            new StatusSet(rules: StatusRules(), controlImmunityTicks: Ticks(1f));

        internal static IReadOnlyList<StatusRule> StatusRules() => new[]
        {
            new StatusRule(kind: StatusKind.Burning, durationTicks: Ticks(3f),
                periodicDamage: 2, periodTicks: Ticks(0.5f), moveMultiplier: 1f, locksControl: false),
            new StatusRule(kind: StatusKind.Wet, durationTicks: Ticks(5f),
                periodicDamage: 0, periodTicks: 0, moveMultiplier: 1f, locksControl: false),
            new StatusRule(kind: StatusKind.Chilled, durationTicks: Ticks(3f),
                periodicDamage: 0, periodTicks: 0, moveMultiplier: 0.7f, locksControl: false),
            new StatusRule(kind: StatusKind.Frozen, durationTicks: Ticks(1.5f),
                periodicDamage: 0, periodTicks: 0, moveMultiplier: 1f, locksControl: true),
            new StatusRule(kind: StatusKind.Stunned, durationTicks: Ticks(1f),
                periodicDamage: 0, periodTicks: 0, moveMultiplier: 1f, locksControl: true)
        };

        internal static IReadOnlyList<ReactionRule> ReactionRules() => new[]
        {
            new ReactionRule(id: 1, target: ReactionTarget.Status,
                requiredStatus: StatusKind.Frozen, requiredZoneKind: 0,
                triggerElement: ElementKind.None, requiredTags: SpellTags.Shatters,
                bonusDamage: 25, knockbackStrength: 14f, consumesStatus: StatusKind.Frozen,
                resultStatus: StatusKind.None, areaRadius: 0f, areaDamage: 0,
                areaStatus: StatusKind.None, resultZoneKind: 0, zoneRadiusMultiplier: 1f),
            new ReactionRule(id: 2, target: ReactionTarget.Status,
                requiredStatus: StatusKind.Frozen, requiredZoneKind: 0,
                triggerElement: ElementKind.Fire, requiredTags: SpellTags.None,
                bonusDamage: 15, knockbackStrength: 0f, consumesStatus: StatusKind.Frozen,
                resultStatus: StatusKind.Wet, areaRadius: 0f, areaDamage: 0,
                areaStatus: StatusKind.None, resultZoneKind: 0, zoneRadiusMultiplier: 1f),
            new ReactionRule(id: 3, target: ReactionTarget.Status,
                requiredStatus: StatusKind.Chilled, requiredZoneKind: 0,
                triggerElement: ElementKind.Frost, requiredTags: SpellTags.None,
                bonusDamage: 0, knockbackStrength: 0f, consumesStatus: StatusKind.Chilled,
                resultStatus: StatusKind.Frozen, areaRadius: 0f, areaDamage: 0,
                areaStatus: StatusKind.None, resultZoneKind: 0, zoneRadiusMultiplier: 1f),
            new ReactionRule(id: 4, target: ReactionTarget.Status,
                requiredStatus: StatusKind.Wet, requiredZoneKind: 0,
                triggerElement: ElementKind.Lightning, requiredTags: SpellTags.None,
                bonusDamage: 10, knockbackStrength: 0f, consumesStatus: StatusKind.Wet,
                resultStatus: StatusKind.Stunned, areaRadius: 0f, areaDamage: 0,
                areaStatus: StatusKind.None, resultZoneKind: 0, zoneRadiusMultiplier: 1f),
            new ReactionRule(id: 5, target: ReactionTarget.Status,
                requiredStatus: StatusKind.Burning, requiredZoneKind: 0,
                triggerElement: ElementKind.Frost, requiredTags: SpellTags.None,
                bonusDamage: 15, knockbackStrength: 0f, consumesStatus: StatusKind.Burning,
                resultStatus: StatusKind.Wet, areaRadius: 3f, areaDamage: 15,
                areaStatus: StatusKind.Wet, resultZoneKind: 0, zoneRadiusMultiplier: 1f),
            new ReactionRule(id: 6, target: ReactionTarget.Zone,
                requiredStatus: StatusKind.None, requiredZoneKind: 1,
                triggerElement: ElementKind.Wind, requiredTags: SpellTags.None,
                bonusDamage: 0, knockbackStrength: 0f, consumesStatus: StatusKind.None,
                resultStatus: StatusKind.None, areaRadius: 0f, areaDamage: 0,
                areaStatus: StatusKind.None, resultZoneKind: 2, zoneRadiusMultiplier: 1.5f)
        };

        internal static IReadOnlyList<ZoneRule> ZoneRules() => new[]
        {
            new ZoneRule(kind: 1, radius: 3f, durationTicks: Ticks(4f),
                damagePerHit: 3, periodTicks: Ticks(0.5f), appliesStatus: StatusKind.Burning),
            new ZoneRule(kind: 2, radius: 4.5f, durationTicks: Ticks(4f),
                damagePerHit: 6, periodTicks: Ticks(0.5f), appliesStatus: StatusKind.Burning)
        };
    }
}
