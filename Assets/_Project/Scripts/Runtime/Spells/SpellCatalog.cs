using System;
using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.Spells
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Spell Catalog", fileName = "SpellCatalog")]
    public sealed class SpellCatalog : ScriptableObject
    {
        [SerializeField] private List<SpellDefinition> spells = new List<SpellDefinition>();

        public IReadOnlyList<SpellDefinition> Spells => spells.AsReadOnly();

        public void SetSpells(IEnumerable<SpellDefinition> spells)
        {
            if (spells == null)
                throw new ArgumentNullException(nameof(spells));

            this.spells = new List<SpellDefinition>(spells);
        }

        public bool TryGet(byte id, out SpellDefinition spell)
        {
            foreach (var candidate in spells)
            {
                if (candidate != null && candidate.Id == id)
                {
                    spell = candidate;
                    return true;
                }
            }

            spell = null;
            return false;
        }

        public float[] CooldownsFor(IReadOnlyList<byte> loadout)
        {
            if (loadout == null)
                throw new ArgumentNullException(nameof(loadout));

            var cooldowns = new float[loadout.Count];
            for (int i = 0; i < loadout.Count; i++)
            {
                if (!TryGet(loadout[i], out var spell))
                    throw new ArgumentException($"Unknown spell ID {loadout[i]}.", nameof(loadout));

                cooldowns[i] = spell.CooldownSeconds;
            }

            return cooldowns;
        }

        private void OnValidate()
        {
            var ids = new HashSet<byte>();
            foreach (var spell in spells)
            {
                if (spell != null && !ids.Add(spell.Id))
                    Debug.LogError($"[SpellCatalog] Duplicate spell ID {spell.Id}.", this);
            }
        }
    }
}
