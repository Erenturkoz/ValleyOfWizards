using BuyucuArena.Elements;
using UnityEngine;

namespace BuyucuArena.Spells
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Spell Modifier", fileName = "SpellModifier")]
    public sealed class SpellModifier : ScriptableObject
    {
        public string DisplayName;
        [TextArea] public string Description;
        [Range(0, 2)] public int TargetSlot;
        public byte GrantSpellId;
        public float DamageMultiplier = 1f;
        public float CooldownMultiplier = 1f;
        public float SpeedMultiplier = 1f;
        public float RadiusMultiplier = 1f;
        public float RangeMultiplier = 1f;
        public float DelayMultiplier = 1f;
        public float KnockbackMultiplier = 1f;
        public int ProjectileCount = 1;
        public float SpreadDegrees;
        public ElementKind ElementOverride;
        public bool OverridesStatus;
        public StatusKind StatusOverride;
    }
}
