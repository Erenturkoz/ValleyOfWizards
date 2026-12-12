using BuyucuArena.Feedback;
using UnityEngine;

namespace BuyucuArena.Pickups
{
    public sealed class BreakableCrate : MonoBehaviour
    {
        private const float RestoreSeconds = 0.35f;
        private const float RestoreFrom = 0.6f;

        [SerializeField] private int index;
        [SerializeField] private Transform model;
        public int Index => index;
        private Collider[] _colliders;
        private Renderer[] _renderers;
        private Vector3 _modelScale = Vector3.one;
        private float _popAge;

        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
            if (model != null) _modelScale = model.localScale;
            enabled = false;
        }

        private void Update()
        {
            _popAge += Time.deltaTime;
            model.localScale = _modelScale * PickupMotion.Pop(_popAge, RestoreSeconds, RestoreFrom);
            if (_popAge >= RestoreSeconds) StopPop();
        }

        public void SetIntact(bool intact)
        {
            foreach (var collider in _colliders) collider.enabled = intact;
            foreach (var renderer in _renderers) renderer.enabled = intact;
            if (!intact) StopPop();
        }

        /// <summary>Short grow-in when the crate comes back; cosmetic only.</summary>
        public void PlayRestore()
        {
            if (model == null) return;
            _popAge = 0f;
            model.localScale = _modelScale * RestoreFrom;
            enabled = true;
        }

        private void StopPop()
        {
            if (model != null) model.localScale = _modelScale;
            enabled = false;
        }

        public void ServerBreak(int attackerClientId) => PickupWorld.Instance?.ServerBreakCrate(index, attackerClientId);
    }
}
