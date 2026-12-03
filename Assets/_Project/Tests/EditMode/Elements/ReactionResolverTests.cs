using BuyucuArena.Elements;
using NUnit.Framework;

namespace BuyucuArena.Tests.Elements
{
    public class ReactionResolverTests
    {
        [Test]
        public void Frozen_PlusShattersTag_ResolvesShatter_BeforeMelt()
        {
            Assert.That(ReactionResolver.TryResolveStatus(ElementTestRules.ReactionRules(),
                StatusKind.Frozen, ElementKind.Fire, SpellTags.Shatters, out var rule), Is.True);
            Assert.That(rule.Id, Is.EqualTo(1));
            Assert.That(rule.BonusDamage, Is.EqualTo(25));
            Assert.That(rule.KnockbackStrength, Is.EqualTo(14f));
            Assert.That(rule.ConsumesStatus, Is.EqualTo(StatusKind.Frozen));
            Assert.That(rule.ResultStatus, Is.EqualTo(StatusKind.None));
        }

        [Test]
        public void Frozen_PlusFire_ResolvesMelt()
        {
            Assert.That(ReactionResolver.TryResolveStatus(ElementTestRules.ReactionRules(),
                StatusKind.Frozen, ElementKind.Fire, SpellTags.None, out var rule), Is.True);
            Assert.That(rule.Id, Is.EqualTo(2));
            Assert.That(rule.BonusDamage, Is.EqualTo(15));
            Assert.That(rule.ConsumesStatus, Is.EqualTo(StatusKind.Frozen));
            Assert.That(rule.ResultStatus, Is.EqualTo(StatusKind.Wet));
        }

        [Test]
        public void Chilled_PlusFrost_ResolvesFreeze()
        {
            Assert.That(ReactionResolver.TryResolveStatus(ElementTestRules.ReactionRules(),
                StatusKind.Chilled, ElementKind.Frost, SpellTags.None, out var rule), Is.True);
            Assert.That(rule.Id, Is.EqualTo(3));
            Assert.That(rule.BonusDamage, Is.Zero);
            Assert.That(rule.ConsumesStatus, Is.EqualTo(StatusKind.Chilled));
            Assert.That(rule.ResultStatus, Is.EqualTo(StatusKind.Frozen));
        }

        [Test]
        public void Wet_PlusLightning_ResolvesElectrocute()
        {
            Assert.That(ReactionResolver.TryResolveStatus(ElementTestRules.ReactionRules(),
                StatusKind.Wet, ElementKind.Lightning, SpellTags.None, out var rule), Is.True);
            Assert.That(rule.Id, Is.EqualTo(4));
            Assert.That(rule.BonusDamage, Is.EqualTo(10));
            Assert.That(rule.ConsumesStatus, Is.EqualTo(StatusKind.Wet));
            Assert.That(rule.ResultStatus, Is.EqualTo(StatusKind.Stunned));
        }

        [Test]
        public void Burning_PlusFrost_ResolvesSteam()
        {
            Assert.That(ReactionResolver.TryResolveStatus(ElementTestRules.ReactionRules(),
                StatusKind.Burning, ElementKind.Frost, SpellTags.None, out var rule), Is.True);
            Assert.That(rule.Id, Is.EqualTo(5));
            Assert.That(rule.BonusDamage, Is.EqualTo(15));
            Assert.That(rule.ConsumesStatus, Is.EqualTo(StatusKind.Burning));
            Assert.That(rule.ResultStatus, Is.EqualTo(StatusKind.Wet));
            Assert.That(rule.AreaRadius, Is.EqualTo(3f));
            Assert.That(rule.AreaDamage, Is.EqualTo(15));
            Assert.That(rule.AreaStatus, Is.EqualTo(StatusKind.Wet));
        }

        [Test]
        public void NoMatchingStatus_ReturnsFalse()
        {
            Assert.That(ReactionResolver.TryResolveStatus(ElementTestRules.ReactionRules(),
                StatusKind.Wet, ElementKind.Fire, SpellTags.None, out _), Is.False);
        }

        [Test]
        public void SecondHitSameTick_AfterConsume_NoReaction()
        {
            var statuses = ElementTestRules.NewStatusSet();
            var rules = ElementTestRules.ReactionRules();
            statuses.TryApply(StatusKind.Wet, 7, 0);
            Assert.That(ReactionResolver.TryResolveStatus(rules, statuses.Active,
                ElementKind.Lightning, SpellTags.None, out var first), Is.True);
            Assert.That(first.Id, Is.EqualTo(4));
            statuses.Remove(first.ConsumesStatus, 100);
            Assert.That(statuses.TryApply(first.ResultStatus, 9, 100), Is.True);
            Assert.That(statuses.Has(StatusKind.Wet), Is.False);
            Assert.That(ReactionResolver.TryResolveStatus(rules, statuses.Active,
                ElementKind.Lightning, SpellTags.None, out _), Is.False);
        }

        [Test]
        public void BurningGroundZone_PlusWind_ResolvesFirestorm()
        {
            var rules = ElementTestRules.ReactionRules();
            Assert.That(ReactionResolver.TryResolveZone(rules, 1,
                ElementKind.Wind, SpellTags.None, out var rule), Is.True);
            Assert.That(rule.Id, Is.EqualTo(6));
            Assert.That(rule.Target, Is.EqualTo(ReactionTarget.Zone));
            Assert.That(rule.ResultZoneKind, Is.EqualTo(2));
            Assert.That(rule.ZoneRadiusMultiplier, Is.EqualTo(1.5f));
            Assert.That(ReactionResolver.TryResolveZone(rules, 2,
                ElementKind.Wind, SpellTags.None, out _), Is.False);
            Assert.That(ReactionResolver.TryResolveStatus(rules, StatusKind.None,
                ElementKind.Wind, SpellTags.None, out _), Is.False);
        }

        [Test]
        public void BlockedLockResult_SkipsFreezeAndElectrocute()
        {
            const StatusKind locks = StatusKind.Frozen | StatusKind.Stunned;
            var rules = ElementTestRules.ReactionRules();
            Assert.That(ReactionResolver.TryResolveStatus(rules, StatusKind.Chilled | StatusKind.Frozen,
                ElementKind.Frost, SpellTags.None, locks, out _), Is.False);
            Assert.That(ReactionResolver.TryResolveStatus(rules, StatusKind.Wet,
                ElementKind.Lightning, SpellTags.None, locks, out _), Is.False);
        }

        [Test]
        public void BlockedLockResult_StillAllowsNonLockReactions()
        {
            const StatusKind locks = StatusKind.Frozen | StatusKind.Stunned;
            var rules = ElementTestRules.ReactionRules();
            Assert.That(ReactionResolver.TryResolveStatus(rules, StatusKind.Burning,
                ElementKind.Frost, SpellTags.None, locks, out var steam), Is.True);
            Assert.That(steam.Id, Is.EqualTo(5));
            Assert.That(ReactionResolver.TryResolveStatus(rules, StatusKind.Frozen,
                ElementKind.Frost, SpellTags.Shatters, locks, out var shatter), Is.True);
            Assert.That(shatter.Id, Is.EqualTo(1));
        }
    }
}
