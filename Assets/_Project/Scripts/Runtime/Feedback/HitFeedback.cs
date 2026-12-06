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
    /// Reaction hits (<see cref="HitInfo.ReactionId"/> != 0) feel like combo finishers: a stronger
    /// shake and a longer hit-stop. Periodic hits (burning, zones) only get a light flash.
    /// Kills leave a cosmetic stand-in on every client: a white flash, then the death animation.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    public sealed class HitFeedback : MonoBehaviour
    {
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private NetworkObject networkObject;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private DamageFlash damageFlash;
        [SerializeField] private HitStop hitStop;
        [Tooltip("Pivot holding the model renderers (Graphics/Model). Copied as a frozen stand-in on kills.")]
        [SerializeField] private Transform modelPivot;

        [Header("Camera shake (metres of camera offset)")]
        [SerializeField, Min(0f)] private float shakePerDamage = 0.008f;
        [SerializeField, Range(0f, 1f)] private float attackerShakeScale = 0.4f;
        [SerializeField, Min(1f)] private float killShakeMultiplier = 1.8f;
        [SerializeField, Min(0f)] private float maxShake = 0.45f;

        [Header("Model")]
        [SerializeField, Min(0f)] private float flashSeconds = 0.08f;
        [SerializeField, Min(0f)] private float hitStopSeconds = 0.06f;
        [SerializeField, Min(0f)] private float killHitStopSeconds = 0.12f;
        [Tooltip("How long the kill stand-in stays to play its death animation (if the model has an Animator).")]
        [SerializeField, Min(0f)] private float deathStandInSeconds = 1.6f;

        [Header("Reaction (combo finisher)")]
        [SerializeField, Min(1f)] private float reactionShakeMultiplier = 1.8f;
        [Tooltip("Reactions always shake at least this much, even with little damage (Freeze has none).")]
        [SerializeField, Min(0f)] private float reactionMinShake = 0.2f;
        [SerializeField, Range(0f, 1f)] private float reactionAttackerShakeScale = 0.75f;
        [SerializeField, Min(0f)] private float reactionMaxShake = 0.6f;
        [SerializeField, Min(0f)] private float reactionHitStopSeconds = 0.1f;
        [SerializeField, Min(0f)] private float reactionFlashSeconds = 0.1f;

        [Header("Periodic (burning, ground zones)")]
        [SerializeField, Min(0f)] private float periodicFlashSeconds = 0.04f;

        private void Awake()
        {
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (networkObject == null) networkObject = GetComponent<NetworkObject>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            if (damageFlash == null) damageFlash = GetComponentInChildren<DamageFlash>(true);
            if (hitStop == null) hitStop = GetComponentInChildren<HitStop>(true);
            if (modelPivot == null && hitStop != null) modelPivot = hitStop.Target;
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

            bool killed = result == DamageResult.Killed;
            // The server despawns the victim right after this RPC, which destroys the live model
            // on every client; everyone sees a cosmetic stand-in play the death instead.
            if (killed)
                SpawnKillStandIn();

            bool isVictim = networkObject.IsOwner;
            bool isAttacker = !isVictim && IsLocalClient(hit.AttackerClientId);
            if (!isVictim && !isAttacker)
                return;

            bool reaction = hit.ReactionId != 0;

            // Periodic ticks: no shake and no freeze, only a light flash.
            if (hit.IsPeriodic)
            {
                if (!killed && damageFlash != null)
                    damageFlash.Play(periodicFlashSeconds);
                return;
            }

            float shake = Mathf.Max(0, hit.Damage) * shakePerDamage;
            float cap = maxShake;
            if (reaction)
            {
                shake = Mathf.Max(shake * reactionShakeMultiplier, reactionMinShake);
                cap = reactionMaxShake;
            }
            if (killed) shake *= killShakeMultiplier;
            if (isAttacker) shake *= reaction ? reactionAttackerShakeScale : attackerShakeScale;
            Shake(Mathf.Min(shake, cap));

            if (killed)
                return;

            if (damageFlash != null)
                damageFlash.Play(reaction ? reactionFlashSeconds : flashSeconds);
            if (hitStop != null)
                hitStop.Play(reaction ? reactionHitStopSeconds : hitStopSeconds);
        }

        /// <summary>
        /// Unparented, renderer-only copy of the model at its on-screen pose (its Animator kept),
        /// flashed white briefly and then playing the death clip, then destroyed. No colliders,
        /// no network components. Allocates, but only once per kill.
        /// </summary>
        private void SpawnKillStandIn()
        {
            if (modelPivot == null || (killHitStopSeconds <= 0f && deathStandInSeconds <= 0f))
                return;

            // Restore the live materials first so a running hit flash is not copied as "original".
            if (damageFlash != null && damageFlash.enabled)
                damageFlash.enabled = false;

            // Use the upright parent pose: the pivot may be mid double-jump flip or hit-stop offset.
            Transform upright = modelPivot.parent != null ? modelPivot.parent : modelPivot;
            GameObject copy = Instantiate(modelPivot.gameObject, upright.position, upright.rotation);
            copy.name = name + " (Kill)";
            copy.transform.localScale = modelPivot.lossyScale;
            StripToRenderers(copy);
            // The retained dead network life has already hidden its renderers.
            foreach (var renderer in copy.GetComponentsInChildren<Renderer>(true)) renderer.enabled = true;

            Material flash = damageFlash != null ? damageFlash.FlashMaterial : null;
            Animator animator = copy.GetComponentInChildren<Animator>(true);
            copy.AddComponent<KillStandIn>().Play(flash, killHitStopSeconds, animator, deathStandInSeconds);
        }

        private static void StripToRenderers(GameObject copy)
        {
            // Destroy is deferred to end of frame, so disable first to keep them inert meanwhile.
            foreach (var collider in copy.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
                Destroy(collider);
            }
            foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
            {
                behaviour.enabled = false;
                Destroy(behaviour);
            }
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
