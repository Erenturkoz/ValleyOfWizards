using BuyucuArena.Elements;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Scene object that plays each reaction's burst (<see cref="ReactionDefinition.Visual"/>) at
    /// the reaction point when <see cref="ReactionEvents.OnReaction"/> fires on this client.
    /// Bursts are pooled per prefab. Cosmetic and local only.
    /// </summary>
    public sealed class ReactionVisuals : MonoBehaviour
    {
        [SerializeField] private ElementCatalog catalog;

        private EffectPool _pool;

        private void Awake() => _pool = new EffectPool(transform);

        private void OnEnable() => ReactionEvents.OnReaction += HandleReaction;

        private void OnDisable()
        {
            ReactionEvents.OnReaction -= HandleReaction;
            _pool?.ReleaseAllImmediately();
        }

        private void OnDestroy() => _pool?.DestroyAll();

        private void Update() => _pool.Tick();

        private void HandleReaction(byte reactionId, Vector3 point, int triggerer, int target)
        {
            if (catalog == null || !catalog.TryGetReaction(reactionId, out var reaction) || reaction.Visual == null)
                return;
            _pool.PlayOnce(reaction.Visual, point, Quaternion.identity);
        }
    }
}
