using System.Collections.Generic;
using System.Reflection;
using BuyucuArena.Elements;
using BuyucuArena.Progression;
using BuyucuArena.Spells;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Spells
{
    public class SpellResolverTests
    {
        private readonly List<ScriptableObject> created = new List<ScriptableObject>();
        private SpellDefinition spell;

        [SetUp] public void SetUp()
        {
            spell = New<SpellDefinition>();
            spell.Id = 1;
            spell.Kind = SpellKind.Projectile;
            spell.Damage = 20;
            spell.CooldownSeconds = 0.6f;
            spell.Speed = 25f;
            spell.Radius = 0.3f;
            spell.Range = 40f;
            spell.DelaySeconds = 0.2f;
            spell.KnockbackStrength = 4f;
            SetField("element", ElementKind.Fire);
            SetField("appliesStatus", StatusKind.Burning);
            SetField("tags", SpellTags.Shatters);
            SetField("leavesZone", New<ZoneDefinition>());
        }

        [TearDown] public void TearDown()
        {
            foreach (var item in created) Object.DestroyImmediate(item);
            created.Clear();
        }

        [Test] public void NoModifiers_KeepsBaseValues()
        {
            var result = SpellResolver.Resolve(spell, new SpellModifier[0], 1f, 1f);
            Assert.That(result.SpellId, Is.EqualTo(spell.Id));
            Assert.That(result.Kind, Is.EqualTo(spell.Kind));
            Assert.That(result.Damage, Is.EqualTo(20));
            Assert.That(result.CooldownSeconds, Is.EqualTo(0.6f));
            Assert.That(result.Speed, Is.EqualTo(25f));
            Assert.That(result.Radius, Is.EqualTo(0.3f));
            Assert.That(result.Range, Is.EqualTo(40f));
            Assert.That(result.DelaySeconds, Is.EqualTo(0.2f));
            Assert.That(result.KnockbackStrength, Is.EqualTo(4f));
            Assert.That(result.ProjectileCount, Is.EqualTo(1));
            Assert.That(result.SpreadDegrees, Is.Zero);
            Assert.That(result.Element, Is.EqualTo(ElementKind.Fire));
            Assert.That(result.AppliesStatus, Is.EqualTo(StatusKind.Burning));
            Assert.That(result.Tags, Is.EqualTo(spell.Tags));
            Assert.That(result.LeavesZone, Is.SameAs(spell.LeavesZone));
        }

        [Test] public void Caps_ExcludeInnateModifierAndLevelMultipliers()
        {
            var innate = New<SpellModifier>();
            innate.DamageMultiplier = 2f;
            innate.CooldownMultiplier = 0.5f;
            innate.ProjectileCount = 3;
            innate.SpreadDegrees = 10;
            spell.BaseModifier = innate;
            var tree = New<SpellModifier>();
            tree.DamageMultiplier = 2;
            tree.CooldownMultiplier = 0.1f;
            var result = SpellResolver.Resolve(spell, new[] { tree }, 0.75f, 1f,
                new TreeBonuses(damage: 25, cooldown: 20));
            Assert.That(result.Damage, Is.EqualTo(50)); // 20 * innate 2 * capped tree 1.25.
            Assert.That(result.CooldownSeconds, Is.EqualTo(0.6f * 0.5f * 0.75f * 0.8f).Within(0.00001));
            Assert.That(result.ProjectileCount, Is.EqualTo(3));
            Assert.That(result.SpreadDegrees, Is.EqualTo(10));
        }

        [Test] public void ProjectilePenalty_IsPerProjectileAndNotUndoneByCaps()
        {
            var twin = New<SpellModifier>();
            twin.ProjectileCount = 2;
            twin.SpreadDegrees = 6;
            twin.DamageMultiplier = 0.65f;
            var result = SpellResolver.Resolve(spell, new[] { twin }, 1, 1, TreeBonuses.None);
            Assert.That(result.Damage, Is.EqualTo(13));
            Assert.That(result.ProjectileCount, Is.EqualTo(2));
        }

        [TestCase(-9, -11.7f)] [TestCase(-12, -13)] [TestCase(12, 13)]
        public void Knockback_CapsMagnitudeAndPreservesPull(float strength, float expected)
        {
            spell.KnockbackStrength = strength;
            var mod = New<SpellModifier>();
            mod.KnockbackMultiplier = 1.3f;
            var result = SpellResolver.Resolve(spell, new[] { mod }, 1, 1, new TreeBonuses(knockback: 30));
            Assert.That(result.KnockbackStrength, Is.EqualTo(expected).Within(0.00001));
        }

        [Test] public void DefaultBonuses_ResolveLikeNone()
        {
            Assert.That(SpellResolver.Resolve(spell, null, 1, 1, default).Damage,
                Is.EqualTo(SpellResolver.Resolve(spell, null, 1, 1, TreeBonuses.None).Damage));
            Assert.That(SpellResolver.Resolve(spell, null, 1, 1, default).CooldownSeconds, Is.EqualTo(spell.CooldownSeconds));
        }

        [Test] public void Modifiers_Multiply_AndCountTakesMax()
        {
            var fast = New<SpellModifier>();
            fast.SpeedMultiplier = 1.4f;
            fast.DamageMultiplier = 0.85f;
            var shotgun = New<SpellModifier>();
            shotgun.ProjectileCount = 3;
            shotgun.SpreadDegrees = 10f;
            shotgun.DamageMultiplier = 0.45f;
            shotgun.RangeMultiplier = 0.6f;
            var result = SpellResolver.Resolve(spell, new[] { fast, shotgun }, 0.8f, 1.15f);
            Assert.That(result.Damage, Is.EqualTo(8));
            Assert.That(result.Speed, Is.EqualTo(40.25f).Within(0.0001f));
            Assert.That(result.Range, Is.EqualTo(24f).Within(0.0001f));
            Assert.That(result.ProjectileCount, Is.EqualTo(3));
            Assert.That(result.SpreadDegrees, Is.EqualTo(10f));
            Assert.That(result.CooldownSeconds, Is.EqualTo(0.48f).Within(0.0001f));
            var reverse = SpellResolver.Resolve(spell, new[] { shotgun, fast }, 0.8f, 1.15f);
            Assert.That(reverse.ProjectileCount, Is.EqualTo(3));
            Assert.That(reverse.SpreadDegrees, Is.EqualTo(10f));
        }

        [Test] public void ElementAndStatusOverride_Apply()
        {
            var wet = New<SpellModifier>();
            wet.ElementOverride = ElementKind.Water;
            wet.OverridesStatus = true;
            wet.StatusOverride = StatusKind.Wet;
            var result = SpellResolver.Resolve(spell, new[] { wet }, 1f, 1f);
            Assert.That(result.Element, Is.EqualTo(ElementKind.Water));
            Assert.That(result.AppliesStatus, Is.EqualTo(StatusKind.Wet));
            wet.StatusOverride = StatusKind.None;
            result = SpellResolver.Resolve(spell, new[] { wet }, 1f, 1f);
            Assert.That(result.AppliesStatus, Is.EqualTo(StatusKind.None));
        }

        [Test] public void ZeroBaseDamage_StaysZero()
        {
            spell.Damage = 0;
            var modifier = New<SpellModifier>();
            modifier.DamageMultiplier = 2f;
            Assert.That(SpellResolver.Resolve(spell, new[] { modifier }, 1f, 1f).Damage, Is.Zero);
        }

        [Test] public void Damage_RoundsHalfUp_AndPositiveBaseHasMinimumOne()
        {
            spell.Damage = 5;
            var modifier = New<SpellModifier>();
            modifier.DamageMultiplier = 0.5f;
            Assert.That(SpellResolver.Resolve(spell, new[] { modifier }, 1f, 1f).Damage, Is.EqualTo(3));
            modifier.DamageMultiplier = 0.001f;
            Assert.That(SpellResolver.Resolve(spell, new[] { modifier }, 1f, 1f).Damage, Is.EqualTo(1));
        }

        [Test] public void SpeedMultiplier_OnlyForProjectiles()
        {
            var modifier = New<SpellModifier>();
            modifier.SpeedMultiplier = 1.4f;
            Assert.That(SpellResolver.Resolve(spell, new[] { modifier }, 1f, 1.15f).Speed,
                Is.EqualTo(40.25f).Within(0.0001f));
            spell.Kind = SpellKind.GroundArea;
            Assert.That(SpellResolver.Resolve(spell, new[] { modifier }, 1f, 1.15f).Speed,
                Is.EqualTo(35f).Within(0.0001f));
        }

        [Test] public void OtherMultipliers_ComposeWithoutChangingDefinition()
        {
            var modifier = New<SpellModifier>();
            modifier.RadiusMultiplier = 1.8f;
            modifier.DelayMultiplier = 0.5f;
            modifier.KnockbackMultiplier = 1.6f;
            modifier.CooldownMultiplier = 0.75f;
            var result = SpellResolver.Resolve(spell, new[] { modifier }, 0.8f, 1f);
            Assert.That(result.Radius, Is.EqualTo(0.54f).Within(0.0001f));
            Assert.That(result.DelaySeconds, Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(result.KnockbackStrength, Is.EqualTo(5.2f).Within(0.0001f));
            Assert.That(result.CooldownSeconds, Is.EqualTo(0.384f).Within(0.0001f));
            Assert.That(spell.Radius, Is.EqualTo(0.3f));
        }

        [Test] public void SpreadDirection_CenterIsForward_SidesSymmetric()
        {
            var forward = new Vector3(1f, 0f, 1f).normalized;
            var center = SpellResolver.SpreadDirection(forward, 1, 3, 10f);
            var left = SpellResolver.SpreadDirection(forward, 0, 3, 10f);
            var right = SpellResolver.SpreadDirection(forward, 2, 3, 10f);
            Assert.That(Vector3.Distance(center, forward), Is.LessThan(0.0001f));
            Assert.That(Vector3.SignedAngle(forward, left, Vector3.up), Is.EqualTo(-10f).Within(0.0001f));
            Assert.That(Vector3.SignedAngle(forward, right, Vector3.up), Is.EqualTo(10f).Within(0.0001f));
            Assert.That(Vector3.Distance(SpellResolver.SpreadDirection(forward, 0, 1, 10f), forward),
                Is.LessThan(0.0001f));
        }

        [Test] public void SpreadDirection_TwoProjectiles_AreSpreadApartAroundAim()
        {
            var forward = Vector3.forward;
            var left = SpellResolver.SpreadDirection(forward, 0, 2, 6f);
            var right = SpellResolver.SpreadDirection(forward, 1, 2, 6f);
            Assert.That(Vector3.SignedAngle(forward, left, Vector3.up), Is.EqualTo(-3f).Within(0.0001f));
            Assert.That(Vector3.SignedAngle(forward, right, Vector3.up), Is.EqualTo(3f).Within(0.0001f));
        }

        [Test] public void SpreadDirection_KeepsPitch()
        {
            var forward = new Vector3(0f, 0.5f, 1f).normalized;
            var center = SpellResolver.SpreadDirection(forward, 1, 3, 10f);
            Assert.That(Vector3.Distance(center, forward), Is.LessThan(0.0001f));
            Assert.That(SpellResolver.SpreadDirection(forward, 0, 3, 10f).y, Is.EqualTo(forward.y).Within(0.0001f));
        }

        private T New<T>() where T : ScriptableObject
        {
            var item = ScriptableObject.CreateInstance<T>();
            created.Add(item);
            return item;
        }

        private void SetField(string name, object value) =>
            typeof(SpellDefinition).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(spell, value);
    }
}
