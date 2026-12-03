using BuyucuArena.Combat;
using BuyucuArena.Player;
using FishNet.Object;
using Unity.Cinemachine;
using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Local, cosmetic hit feedback. Listens to <see cref="PlayerCombat.OnHitClient"/> on this
    /// (victim) player and, only on the victim's and the attacker's screens, plays a camera shake
    /// scaled by damage (lighter for the attacker), a white flash and a short visual hit-stop of
    /// the victim's model. Spectators see nothing extra. Nothing here affects gameplay.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public sealed class HitFeedback : MonoBehaviour
    {
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private NetworkObject networkObject;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private DamageFlash damageFlash;
        [SerializeField] private HitStop hitStop;

        [Header("Camera shake (metres of camera offset)")]
        [SerializeField, Min(0f)] private float shakePerDamage = 0.008f;
        [SerializeField, Range(0f, 1f)] private float attackerShakeScale = 0.4f;
        [SerializeField, Min(1f)] private float killShakeMultiplier = 1.8f;
        [SerializeField, Min(0f)] private float maxShake = 0.45f;

        [Header("Model")]
        [SerializeField, Min(0f)] private float flashSeconds = 0.08f;
        [SerializeField, Min(0f)] private float hitStopSeconds = 0.06f;
        [SerializeField, Min(0f)] private float killHitStopSeconds = 0.12f;

        private void Awake()
        {
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (networkObject == null) networkObject = GetComponent<NetworkObject>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            if (damageFlash == null) damageFlash = GetComponentInChildren<DamageFlash>(true);
            if (hitStop == null) hitStop = GetComponentInChildren<HitStop>(true);
        }

        private void OnEnable()
        {
            if (combat != null)
                combat.OnHitClient += HandleHit;
        }

        private void OnDisable()
        {
            if (combat != null)
                combat.OnHitClient -= HandleHit;
        }

        private void HandleHit(HitInfo hit, DamageResult result)
        {
            if (result == DamageResult.Ignored || networkObject == null || !networkObject.IsClientStarted)
                return;

            bool isVictim = networkObject.IsOwner;
            bool isAttacker = !isVictim && IsLocalClient(hit.AttackerClientId);
            if (!isVictim && !isAttacker)
                return;

            bool killed = result == DamageResult.Killed;

            float shake = Mathf.Max(0, hit.Damage) * shakePerDamage;
            if (killed) shake *= killShakeMultiplier;
            if (isAttacker) shake *= attackerShakeScale;
            Shake(Mathf.Min(shake, maxShake));

            if (damageFlash != null)
                damageFlash.Play(flashSeconds);
            if (hitStop != null)
                hitStop.Play(killed ? killHitStopSeconds : hitStopSeconds);
        }

        private bool IsLocalClient(int clientId)
        {
            if (clientId == HitInfo.NoAttacker)
                return false;
            var clientManager = networkObject.ClientManager;
            return clientManager != null
                && clientManager.Connection != null
                && clientManager.Connection.IsValid
                && clientManager.Connection.ClientId == clientId;
        }

        private void Shake(float magnitude)
        {
            if (impulseSource == null || magnitude <= 0f)
                return;
            // Mostly vertical bump with a random sideways lean so repeated hits don't look identical.
            // The listener works in camera space, so this direction is relative to the view.
            var direction = new Vector3(Random.Range(-0.6f, 0.6f), -1f, 0f).normalized;
            impulseSource.GenerateImpulseWithVelocity(direction * magnitude);
        }
    }
}
