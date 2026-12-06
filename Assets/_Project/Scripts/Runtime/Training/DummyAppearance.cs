using BuyucuArena.Combat;
using BuyucuArena.Feedback;
using BuyucuArena.Player;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;

namespace BuyucuArena.Training
{
    /// <summary>
    /// Cosmetic skeleton for a training dummy. The server picks one of the skeleton variants at
    /// spawn; clients show only that model and drive its Animator: Hit_A on hits, a Death_A
    /// stand-in plus Spawn_Ground when the dummy is "killed" and reset. Nothing here affects gameplay.
    /// </summary>
    public sealed class DummyAppearance : NetworkBehaviour
    {
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int SpawnId = Animator.StringToHash("Spawn");
        private static readonly int SpawnStateId = Animator.StringToHash("Spawn");
        // Late joiners see dummies that were spawned longer ago than this standing, not rising.
        private const double FreshSpawnSeconds = 1.0;

        [Tooltip("One skeleton model per variant, all under Graphics/Model.")]
        [SerializeField] private GameObject[] skeletons;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private DamageFlash damageFlash;
        [SerializeField, Min(0f)] private float flashSeconds = 0.08f;
        [SerializeField, Min(0f)] private float deathStandInSeconds = 1.6f;

        public readonly SyncVar<byte> Variant = new();
        public readonly SyncVar<uint> SpawnTick = new();

        private Animator _animator;
        private bool _subscribed;

        private void Awake()
        {
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (damageFlash == null) damageFlash = GetComponent<DamageFlash>();
            // Offline/editor previews show the first variant until the network value arrives.
            Show(0);
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            Variant.OnChange += OnVariantChanged;
        }

        public override void OnStopNetwork()
        {
            Variant.OnChange -= OnVariantChanged;
            base.OnStopNetwork();
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            if (skeletons != null && skeletons.Length > 0)
                Variant.Value = (byte)Random.Range(0, skeletons.Length);
            SpawnTick.Value = TimeManager.Tick;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            Show(Variant.Value);
            if (!_subscribed && combat != null)
            {
                combat.OnHitClient += OnHit;
                _subscribed = true;
            }
            if (IsFreshSpawn()) Trigger(SpawnId);
        }

        private bool IsFreshSpawn()
        {
            uint now = TimeManager.Tick;
            uint spawned = SpawnTick.Value;
            // A client's Tick only approximates the server's and may trail it right after spawning.
            return now <= spawned || now - spawned <= TimeManager.TimeToTicks(FreshSpawnSeconds);
        }

        public override void OnStopClient()
        {
            Unsubscribe();
            base.OnStopClient();
        }

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            if (combat != null) combat.OnHitClient -= OnHit;
            _subscribed = false;
        }

        private void OnVariantChanged(byte previous, byte next, bool asServer)
        {
            if (!asServer) Show(next);
        }

        private void Show(byte variant)
        {
            if (skeletons == null || skeletons.Length == 0) return;
            int active = Mathf.Min(variant, skeletons.Length - 1);
            _animator = null;
            for (int i = 0; i < skeletons.Length; i++)
            {
                if (skeletons[i] == null) continue;
                bool on = i == active;
                if (skeletons[i].activeSelf != on) skeletons[i].SetActive(on);
                if (on) _animator = skeletons[i].GetComponent<Animator>();
            }
        }

        private void OnHit(HitInfo hit, DamageResult result)
        {
            if (result == DamageResult.Ignored || hit.IsPeriodic || IsSpawning()) return;
            Trigger(HitId);
        }

        private bool IsSpawning()
        {
            if (_animator == null || !_animator.isActiveAndEnabled) return false;
            return _animator.GetBool(SpawnId) ||
                _animator.GetCurrentAnimatorStateInfo(0).shortNameHash == SpawnStateId ||
                (_animator.IsInTransition(0) && _animator.GetNextAnimatorStateInfo(0).shortNameHash == SpawnStateId);
        }

        private void Trigger(int id)
        {
            if (_animator != null && _animator.isActiveAndEnabled) _animator.SetTrigger(id);
        }

        /// <summary>Called by the server right before the dummy is reset; <paramref name="deathPosition"/> is where it fell.</summary>
        [Server]
        internal void ServerPlayKilled(Vector3 deathPosition) => RpcKilled(deathPosition);

        [ObserversRpc]
        private void RpcKilled(Vector3 deathPosition)
        {
            SpawnDeathStandIn(deathPosition);
            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.ResetTrigger(HitId);
                _animator.SetTrigger(SpawnId);
            }
        }

        private void SpawnDeathStandIn(Vector3 deathPosition)
        {
            if (_animator == null) return;
            // Restore live materials first so a running hit flash is not copied as "original".
            if (damageFlash != null && damageFlash.enabled) damageFlash.enabled = false;

            Transform source = _animator.transform;
            GameObject copy = Instantiate(_animator.gameObject, source.position + (deathPosition - transform.position),
                source.rotation);
            copy.name = name + " (Death)";
            copy.transform.localScale = source.lossyScale;
            foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
            {
                behaviour.enabled = false;
                Destroy(behaviour);
            }
            Material flash = damageFlash != null ? damageFlash.FlashMaterial : null;
            copy.AddComponent<KillStandIn>().Play(flash, flashSeconds, copy.GetComponent<Animator>(), deathStandInSeconds);
        }
    }
}
