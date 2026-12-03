using UnityEngine;

namespace BuyucuArena.Combat
{
    /// <summary>Immutable hit data. An attacker client ID of -1 means no attacker.</summary>
    /// <remarks>
    /// default(HitInfo) has AttackerClientId 0, which identifies a real client.
    /// Callers must not use default; use the constructor or Environmental instead.
    /// </remarks>
    public readonly struct HitInfo
    {
        public const int NoAttacker = -1;

        public int AttackerClientId { get; }
        public int Damage { get; }
        public Vector3 Knockback { get; }
        public byte SpellId { get; }

        public static HitInfo Environmental(int damage, Vector3 knockback, byte spellId) =>
            new HitInfo(NoAttacker, damage, knockback, spellId);

        public HitInfo(int attackerClientId, int damage, Vector3 knockback, byte spellId)
        {
            AttackerClientId = attackerClientId;
            Damage = damage;
            Knockback = knockback;
            SpellId = spellId;
        }
    }
}
