using UnityEngine;
using BuyucuArena.Elements;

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
        public ElementKind Element { get; }
        public SpellTags Tags { get; }
        /// <summary>Requested status, or the source status for periodic hits (never applied by ServerApplyHit).</summary>
        public StatusKind AppliesStatus { get; }
        public byte ReactionId { get; }
        public bool IsPeriodic { get; }
        /// <summary>Server cast identity shared by all projectiles; zero means untracked.</summary>
        public ulong VolleyId { get; }

        // kind identifies the source status, not a status to refresh on each pulse.
        public static HitInfo Periodic(int applier, int damage, StatusKind kind) =>
            new HitInfo(applier, damage, Vector3.zero, 0, ElementKind.None,
                SpellTags.None, kind, 0, true);

        public static HitInfo Environmental(int damage, Vector3 knockback, byte spellId) =>
            new HitInfo(NoAttacker, damage, knockback, spellId);

        public HitInfo(int attackerClientId, int damage, Vector3 knockback, byte spellId)
            : this(attackerClientId, damage, knockback, spellId, ElementKind.None,
                SpellTags.None, StatusKind.None, 0, false) { }

        public HitInfo(int attackerClientId, int damage, Vector3 knockback, byte spellId,
            ElementKind element, SpellTags tags, StatusKind appliesStatus, byte reactionId, bool isPeriodic, ulong volleyId = 0)
        {
            AttackerClientId = attackerClientId;
            Damage = damage;
            Knockback = knockback;
            SpellId = spellId;
            Element = element;
            Tags = tags;
            AppliesStatus = appliesStatus;
            ReactionId = reactionId;
            IsPeriodic = isPeriodic;
            VolleyId = volleyId;
        }
    }
}
