using System;
using System.Collections.Generic;
using BuyucuArena.Elements;
using UnityEngine;

namespace BuyucuArena.Spells
{
    public static class SpellResolver
    {
        /// <summary>
        /// Resolves modifiers already selected for this slot, in pick order. The caller handles
        /// TargetSlot and GrantSpellId using its kit/catalog, and applies level damage on hit.
        /// </summary>
        public static ResolvedSpell Resolve(SpellDefinition spell, IReadOnlyList<SpellModifier> modifiers,
            float cooldownMultiplier, float projectileSpeedMultiplier)
        {
            if (spell == null) throw new ArgumentNullException(nameof(spell));
            float damageMultiplier = 1f;
            float cooldown = spell.CooldownSeconds * cooldownMultiplier;
            float speed = spell.Speed;
            float radius = spell.Radius;
            float range = spell.Range;
            float delay = spell.DelaySeconds;
            float knockback = spell.KnockbackStrength;
            int count = 1;
            float spread = 0f;
            var element = spell.Element;
            var status = spell.AppliesStatus;
            if (spell.BaseModifier != null || modifiers != null)
            {
                for (int i = -1; i < (modifiers?.Count ?? 0); i++)
                {
                    var modifier = i < 0 ? spell.BaseModifier : modifiers[i];
                    if (modifier == null) continue;
                    damageMultiplier *= modifier.DamageMultiplier;
                    cooldown *= modifier.CooldownMultiplier;
                    speed *= modifier.SpeedMultiplier;
                    radius *= modifier.RadiusMultiplier;
                    range *= modifier.RangeMultiplier;
                    delay *= modifier.DelayMultiplier;
                    knockback *= modifier.KnockbackMultiplier;
                    count = Math.Max(count, modifier.ProjectileCount);
                    spread = Math.Max(spread, modifier.SpreadDegrees);
                    if (modifier.ElementOverride != ElementKind.None) element = modifier.ElementOverride;
                    if (modifier.OverridesStatus) status = modifier.StatusOverride;
                }
            }
            if (spell.Kind == SpellKind.Projectile) speed *= projectileSpeedMultiplier;
            // Math.Floor(x + 0.5) implements half-up rounding instead of banker's rounding.
            int damage = spell.Damage > 0
                ? Math.Max(1, (int)Math.Floor(spell.Damage * (double)damageMultiplier + 0.5d)) : 0;
            return new ResolvedSpell(spell.Id, spell.Kind, damage, cooldown, speed, radius, range,
                delay, knockback, count, spread, element, status, spell.Tags, spell.LeavesZone);
        }

        /// <summary>
        /// Yaw offsets spreadDegrees apart, centred on the aim; the aim's pitch is kept.
        /// Count 3 at 10° gives -10/0/+10; count 2 at 6° gives -3/+3.
        /// </summary>
        public static Vector3 SpreadDirection(Vector3 forward, int index, int count, float spreadDegrees)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            var direction = forward.sqrMagnitude > 0f ? forward.normalized : Vector3.forward;
            float angle = (index - (count - 1) * 0.5f) * spreadDegrees;
            return Quaternion.AngleAxis(angle, Vector3.up) * direction;
        }
    }
}
