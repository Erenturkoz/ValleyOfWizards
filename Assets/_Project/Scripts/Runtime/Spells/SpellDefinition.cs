using BuyucuArena.Elements;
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
        [SerializeField] private ElementKind element;
        [SerializeField] private StatusKind appliesStatus;
        [SerializeField] private SpellTags tags;
        [SerializeField] private ZoneDefinition leavesZone;

        public ElementKind Element => element;
        public StatusKind AppliesStatus => appliesStatus;
        public SpellTags Tags => tags;
        public ZoneDefinition LeavesZone => leavesZone;

        /// <summary>Applied before selected upgrades, including innate multi-shot.</summary>
        public SpellModifier BaseModifier;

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
        /// <summary>Played at the caster when the cast starts (projectile spells only); omnidirectional.</summary>
        public GameObject CastVisual;
        /// <summary>
        /// Optional decoration shown with the delayed-area warning, authored at radius 1 m and
        /// scaled uniformly by the spell radius. Removed when the area detonates.
        /// </summary>
        public GameObject AreaDecorVisual;

        /// <summary>HUD / skill tree icon (UI/Icons/Spells/&lt;asset name&gt;.png), assigned by SpellAssetBuilder.</summary>
        public Sprite Icon;
    }
}
