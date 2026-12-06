using System;
using UnityEngine;

namespace BuyucuArena.Spells
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Spell Kit", fileName = "SpellKit")]
    public sealed class SpellKit : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private byte[] spellIds = Array.Empty<byte>();
        [SerializeField] private SpellModifier[] pickOptions = new SpellModifier[12];
        [SerializeField] private byte ultimateSpellId;

        public SkillTreeAsset Tree;

        public string DisplayName => displayName;
        public byte[] SpellIds => spellIds == null ? Array.Empty<byte>() : (byte[])spellIds.Clone();
        public SpellModifier[] PickOptions => pickOptions;
        public byte UltimateSpellId => ultimateSpellId;

        public bool TryGetPickOption(int pick, int option, out SpellModifier modifier)
        {
            modifier = null;
            if (pick < 0 || pick >= 6 || option < 0 || option > 1 || pickOptions == null)
                return false;
            int index = 2 * pick + option;
            if (index >= pickOptions.Length)
                return false;
            modifier = pickOptions[index];
            return modifier != null;
        }

        private void OnValidate()
        {
            if (spellIds == null)
                spellIds = Array.Empty<byte>();
            else if (spellIds.Length > 3)
                Array.Resize(ref spellIds, 3);
            if (pickOptions == null)
                pickOptions = new SpellModifier[12];
            else if (pickOptions.Length != 12)
                Array.Resize(ref pickOptions, 12);
        }
    }
}
