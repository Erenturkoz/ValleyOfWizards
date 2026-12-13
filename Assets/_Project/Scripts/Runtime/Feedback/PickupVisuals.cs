using BuyucuArena.Audio;
using BuyucuArena.Match;
using BuyucuArena.Pickups;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Bursts and sounds for potions and crates. Lives next to PickupWorld, pools its effects and
    /// ignores events replayed to a late joiner.
    /// </summary>
    public sealed class PickupVisuals : MonoBehaviour
    {
        [SerializeField] private GameObject healthBurst;
        [SerializeField] private GameObject energyBurst;
        [SerializeField] private GameObject crateBurst;

        private EffectPool _pool;
        private PickupWorld _world;

        private void Awake()
        {
            _pool = new EffectPool(transform);
            _world = GetComponent<PickupWorld>();
        }

        private void OnEnable()
        {
            PickupWorld.PotionTaken += OnPotionTaken;
            PickupWorld.CrateBroken += OnCrateBroken;
            PickupWorld.CrateRestored += OnCrateRestored;
        }

        private void OnDisable()
        {
            PickupWorld.PotionTaken -= OnPotionTaken;
            PickupWorld.CrateBroken -= OnCrateBroken;
            PickupWorld.CrateRestored -= OnCrateRestored;
            _pool?.ReleaseAllImmediately();
        }

        private void OnDestroy() => _pool?.DestroyAll();

        private void Update() => _pool.Tick();

        private void OnPotionTaken(PotionKind kind, Vector3 position, int clientId)
        {
            var director = MatchDirector.Instance;
            bool local = director != null && director.LocalClientId == clientId;
            _pool.PlayOnce(kind == PotionKind.Health ? healthBurst : energyBurst, position + Vector3.up * 0.8f, Quaternion.identity);
            SoundPlayer.Play(PickupSounds.ForPotion(kind), position, local);
        }

        private void OnCrateBroken(int index, Vector3 position, bool live)
        {
            if (!live) return;
            _pool.PlayOnce(crateBurst, position + Vector3.up * 0.6f, Quaternion.identity);
            SoundPlayer.Play(PickupSounds.CrateBreak, position);
        }

        private void OnCrateRestored(int index, Vector3 position, bool live)
        {
            if (!live || _world == null) return;
            _world.CrateAt(index).PlayRestore();
        }
    }
}
