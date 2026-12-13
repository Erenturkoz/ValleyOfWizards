using UnityEngine;

namespace BuyucuArena.Spells
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Spell Kit", fileName = "SpellKit")]
    public sealed class SpellKit : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private byte ultimateSpellId;

        public SkillTreeAsset Tree;
        public BuyucuArena.Movement.DashDefinition Dash;

        public string DisplayName => displayName;
        public byte UltimateSpellId => ultimateSpellId;

    }
}
