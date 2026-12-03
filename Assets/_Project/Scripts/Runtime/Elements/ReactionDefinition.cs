using UnityEngine;

namespace BuyucuArena.Elements
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Reaction Definition", fileName = "ReactionDefinition")]
    public sealed class ReactionDefinition : ScriptableObject
    {
        [SerializeField] private byte id;
        [SerializeField] private string displayName;
        [SerializeField] private ReactionTarget target;
        [SerializeField] private StatusKind requiredStatus;
        [SerializeField] private byte requiredZoneKind;
        [SerializeField] private ElementKind triggerElement;
        [SerializeField] private SpellTags requiredTags;
        [SerializeField] private int bonusDamage;
        [SerializeField] private float knockbackStrength;
        [SerializeField] private StatusKind consumesStatus;
        [SerializeField] private StatusKind resultStatus;
        [SerializeField] private float areaRadius;
        [SerializeField] private int areaDamage;
        [SerializeField] private StatusKind areaStatus;
        [SerializeField] private byte resultZoneKind;
        [SerializeField] private float zoneRadiusMultiplier = 1f;
        [SerializeField] private GameObject visual;

        public byte Id => id;
        public string DisplayName => displayName;
        public ReactionTarget Target => target;
        public StatusKind RequiredStatus => requiredStatus;
        public byte RequiredZoneKind => requiredZoneKind;
        public ElementKind TriggerElement => triggerElement;
        public SpellTags RequiredTags => requiredTags;
        public int BonusDamage => bonusDamage;
        public float KnockbackStrength => knockbackStrength;
        public StatusKind ConsumesStatus => consumesStatus;
        public StatusKind ResultStatus => resultStatus;
        public float AreaRadius => areaRadius;
        public int AreaDamage => areaDamage;
        public StatusKind AreaStatus => areaStatus;
        public byte ResultZoneKind => resultZoneKind;
        public float ZoneRadiusMultiplier => zoneRadiusMultiplier;
        public GameObject Visual => visual;
    }
}

