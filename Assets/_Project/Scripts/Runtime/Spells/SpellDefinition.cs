using UnityEngine;

namespace BuyucuArena.Spells
{
    public enum SpellKind : byte
    {
        Projectile,
        GroundArea
    }

    [CreateAssetMenu(menuName = "Buyucu Arena/Spell Definition", fileName = "SpellDefinition")]
    public sealed class SpellDefinition : ScriptableObject
    {
        public byte Id;
        public string DisplayName;
        public SpellKind Kind;
        public int Damage;
        public float CooldownSeconds;
        public float Range;
        public float Speed;
        public float Radius;
        public float DelaySeconds;
        public float KnockbackStrength;
        public GameObject ProjectileVisual;
        public GameObject ImpactVisual;
        public GameObject TelegraphVisual;
    }
}
