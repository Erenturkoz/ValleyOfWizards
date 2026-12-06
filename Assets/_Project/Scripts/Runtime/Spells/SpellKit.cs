using System;
using UnityEngine;

namespace BuyucuArena.Spells
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Spell Kit", fileName = "SpellKit")]
    public sealed class SpellKit : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private byte[] spellIds = Array.Empty<byte>();
        [SerializeField] private byte ultimateSpellId;

        public SkillTreeAsset Tree;

        public string DisplayName => displayName;
        public byte[] SpellIds => spellIds == null ? Array.Empty<byte>() : (byte[])spellIds.Clone();
        public byte UltimateSpellId => ultimateSpellId;

        private void OnValidate()
        {
            if (spellIds == null)
                spellIds = Array.Empty<byte>();
            else if (spellIds.Length > 3)
                Array.Resize(ref spellIds, 3);
        }
    }
}
