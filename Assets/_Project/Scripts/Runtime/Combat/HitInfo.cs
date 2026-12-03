using UnityEngine;

namespace BuyucuArena.Combat
{
    /// <summary>Immutable hit data. An attacker client ID of -1 means no attacker.</summary>
    public readonly struct HitInfo
    {
        public int AttackerClientId { get; }
        public int Damage { get; }
        public Vector3 Knockback { get; }
        public byte SpellId { get; }

        public HitInfo(int attackerClientId, int damage, Vector3 knockback, byte spellId)
        {
            AttackerClientId = attackerClientId;
            Damage = damage;
            Knockback = knockback;
            SpellId = spellId;
        }
    }
}
