using System;
using UnityEngine;

namespace BuyucuArena.Spells
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Spell Kit", fileName = "SpellKit")]
    public sealed class SpellKit : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private byte[] spellIds = Array.Empty<byte>();

        public string DisplayName => displayName;
        public byte[] SpellIds => spellIds;

        private void OnValidate()
        {
            if (spellIds == null)
                spellIds = Array.Empty<byte>();
            else if (spellIds.Length > 3)
                Array.Resize(ref spellIds, 3);
        }
    }
}
