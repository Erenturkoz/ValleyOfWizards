using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Scene object that plays <see cref="SpellDefinition.CastVisual"/> at the cast origin whenever
    /// a projectile spell starts on this client (own cast and everyone else's). Remote casts carry
    /// no aim direction, so cast effects are authored to look right from any angle. Pooled,
    /// cosmetic and local only.
    /// </summary>
    public sealed class CastVisuals : MonoBehaviour
    {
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
            if (spell == null || spell.CastVisual == null || spell.Kind != SpellKind.Projectile)
                return;
            var toAim = aimPoint - origin;
            var rotation = toAim.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toAim) : Quaternion.identity;
            _pool.PlayOnce(spell.CastVisual, origin, rotation);
        }
    }
}
