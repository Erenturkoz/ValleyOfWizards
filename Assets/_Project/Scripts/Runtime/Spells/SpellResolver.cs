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
            if (modifiers != null)
            {
                for (int i = 0; i < modifiers.Count; i++)
                {
                    var modifier = modifiers[i];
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

        /// <summary>Evenly spaced yaw offsets from -spreadDegrees to +spreadDegrees.</summary>
        public static Vector3 SpreadDirection(Vector3 forward, int index, int count, float spreadDegrees)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (index < 0 || index >= count) throw new ArgumentOutOfRangeException(nameof(index));
            var horizontal = new Vector3(forward.x, 0f, forward.z);
            horizontal = horizontal.sqrMagnitude > 0f ? horizontal.normalized : Vector3.forward;
            float angle = count == 1 ? 0f : -spreadDegrees + (2f * spreadDegrees * index / (count - 1));
            return Quaternion.AngleAxis(angle, Vector3.up) * horizontal;
        }
    }
}
