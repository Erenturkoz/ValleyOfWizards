using BuyucuArena.Player;
using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Scene object that makes every cast readable on this client (own casts and everyone else's):
    /// a burst at the caster's staff for every spell, a glow or rune at the feet for medium and
    /// ultimate spells, and for ground spells a streak from the hand to the target. Remote ground
    /// casts only carry the target point, so the caster is found by owner id. Pooled, cosmetic,
    /// local only; nothing here touches gameplay or the network.
    /// </summary>
    public sealed class CastVisuals : MonoBehaviour
    {
        private const float StaffHeightFallback = 1.4f;
        private const float LinkSpeed = 45f;

        private EffectPool _pool;

        private void Awake() => _pool = new EffectPool(transform);

        private void OnEnable()
        {
            SpellWorld.CastVisualDetailed += HandleCast;
            SpellWorld.VisualsCleared += HandleCleared;
        }

        private void OnDisable()
        {
            SpellWorld.CastVisualDetailed -= HandleCast;
            SpellWorld.VisualsCleared -= HandleCleared;
            _pool?.ReleaseAllImmediately();
        }

        private void OnDestroy() => _pool?.DestroyAll();

        private void Update() => _pool.Tick();

        private void HandleCleared() => _pool?.ReleaseAllImmediately();

        private void HandleCast(SpellDefinition spell, Vector3 origin, int casterClientId,
            byte? sequence, bool local, Vector3 aimPoint)
        {
            if (spell == null) return;
            CasterLookup.TryFind(casterClientId, out var caster);
            bool ground = spell.Kind == SpellKind.GroundArea;

            Vector3 hand = origin;
            Vector3 feet = caster != null ? caster.transform.position : origin - Vector3.up * StaffHeightFallback;
            Vector3 forward;
            if (ground)
            {
                if (!local) hand = caster != null ? caster.CastOriginFor(aimPoint) : aimPoint + Vector3.up * StaffHeightFallback;
                forward = aimPoint - hand;
                forward.y = 0f;
            }
            else
            {
                forward = aimPoint - origin;
                if (forward.sqrMagnitude < 0.01f && caster != null) forward = caster.transform.forward;
            }
            var rotation = forward.sqrMagnitude > 0.01f ? Quaternion.LookRotation(forward) : Quaternion.identity;

            if (spell.CastVisual != null) _pool.PlayOnce(spell.CastVisual, hand, rotation);
            if (spell.CastGroundVisual != null) _pool.PlayOnce(spell.CastGroundVisual, feet + Vector3.up * 0.03f, Quaternion.identity);
            if (ground && spell.LinkVisual != null && caster != null) SpawnLink(spell, hand, aimPoint);
        }

        private static void SpawnLink(SpellDefinition spell, Vector3 hand, Vector3 target)
        {
            target += Vector3.up * 0.2f;
            var go = Instantiate(spell.LinkVisual, hand, Quaternion.identity);
            var link = go.GetComponent<CastLink>();
            if (link == null) link = go.AddComponent<CastLink>();
            link.Begin(hand, target, Mathf.Clamp(Vector3.Distance(hand, target) / LinkSpeed, 0.12f, 0.4f));
        }
    }
}
