using UnityEngine;

namespace BuyucuArena.Pickups
{
    public sealed class BreakableCrate : MonoBehaviour
    {
        [SerializeField] private int index;
        public int Index => index;
        private Collider[] _colliders;
        private Renderer[] _renderers;
        private void Awake()
        {
            _colliders = GetComponentsInChildren<Collider>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
        }
        public void SetIntact(bool intact)
        {
            foreach (var collider in _colliders) collider.enabled = intact;
            foreach (var renderer in _renderers) renderer.enabled = intact;
        }
        public void ServerBreak(int attackerClientId) => PickupWorld.Instance?.ServerBreakCrate(index, attackerClientId);
    }
}
