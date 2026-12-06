using BuyucuArena.Combat;
using BuyucuArena.Feedback;
using BuyucuArena.Movement;
using BuyucuArena.Spells;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Cosmetic animation for one player on every client (owner included). Motion is derived
    /// from the smoothed Graphics position through <see cref="CharacterMotionSampler"/>, so
    /// remote and local players animate the same way without extra network state. Hits come
    /// from <see cref="PlayerCombat.OnHitClient"/>, casts from <see cref="SpellWorld.CastVisualStarted"/>.
    /// The double jump adds a short forward flip of the Model pivot around the body centre.
    /// Nothing here affects gameplay.
    /// </summary>
    public sealed class PlayerAnimationDriver : NetworkBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
        private static readonly int DoubleJumpId = Animator.StringToHash("DoubleJump");
        private static readonly int DodgeId = Animator.StringToHash("Dodge");
        private static readonly int CastId = Animator.StringToHash("Cast");
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int SpawnId = Animator.StringToHash("Spawn");

        [SerializeField] private Animator animator;
        [Tooltip("FishNet's smoothed graphical object; its position is what the player sees.")]
        [SerializeField] private Transform graphics;
        [Tooltip("Pivot under Graphics holding the model (also used by hit-stop).")]
        [SerializeField] private Transform modelPivot;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private MovementSettings movement;

        [Header("Ground probe")]
        [SerializeField] private LayerMask groundMask = 1;
        [SerializeField, Min(0f)] private float probeStartHeight = 0.3f;
        [SerializeField, Min(0f)] private float probeDepth = 0.2f;
        [Tooltip("Rising faster than this counts as airborne even while the probe still touches ground.")]
        [SerializeField] private float takeoffSpeed = 1.5f;

        [Header("Smoothing")]
        [SerializeField, Min(0f)] private float speedDampSeconds = 0.1f;

        [Header("Double jump flip")]
        [SerializeField, Min(0.01f)] private float flipSeconds = 0.35f;
        [SerializeField, Min(0f)] private float flipCentreHeight = 0.9f;

        [Tooltip("Knockback right after a hit must not look like a dodge or double jump.")]
        [SerializeField, Min(0f)] private float hitSuppressSeconds = 0.35f;

        private readonly RaycastHit[] _groundHits = new RaycastHit[8];
        private CharacterMotionSampler _sampler;
        private Vector3 _pivotRestPosition;
        private Quaternion _pivotRestRotation = Quaternion.identity;
        private float _flipStart;
        private bool _flipping;
        private float _lastHitTime = float.NegativeInfinity;
        private bool _subscribed;

        private void Awake()
        {
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (modelPivot != null)
            {
                _pivotRestPosition = modelPivot.localPosition;
                _pivotRestRotation = modelPivot.localRotation;
            }
            _sampler = new CharacterMotionSampler(movement != null ? movement.MoveSpeed : 6f);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            _sampler.Reset();
            _lastHitTime = float.NegativeInfinity;
            if (!_subscribed)
            {
                if (combat != null) combat.OnHitClient += OnHit;
                SpellWorld.CastVisualStarted += OnCast;
                _subscribed = true;
            }
            if (animator != null) animator.SetTrigger(SpawnId);
        }

        public override void OnStopClient()
        {
            Unsubscribe();
            EndFlip();
            base.OnStopClient();
        }

        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            if (combat != null) combat.OnHitClient -= OnHit;
            SpellWorld.CastVisualStarted -= OnCast;
            _subscribed = false;
        }

        private void OnHit(HitInfo hit, DamageResult result)
        {
            if (result == DamageResult.Ignored || result == DamageResult.Killed) return;
            _lastHitTime = Time.time;
            if (!hit.IsPeriodic && animator != null) animator.SetTrigger(HitId);
        }

        private void OnCast(int casterClientId)
        {
            if (animator == null || !Owner.IsValid || Owner.ClientId != casterClientId) return;
            animator.SetTrigger(CastId);
        }

        private void LateUpdate()
        {
            if (!IsClientStarted || animator == null || graphics == null) return;

            Vector3 position = graphics.position;
            _sampler.Grounded = ProbeGround(position) && _sampler.VerticalSpeed < takeoffSpeed;
            _sampler.Push(position, Time.time);

            bool suppressed = Time.time - _lastHitTime < hitSuppressSeconds;
            if (_sampler.ConsumeDoubleJump() && !suppressed)
            {
                animator.SetTrigger(DoubleJumpId);
                StartFlip();
            }
            if (_sampler.ConsumeDodge() && !suppressed)
                animator.SetTrigger(DodgeId);

            float dt = Time.deltaTime;
            animator.SetFloat(SpeedId, _sampler.PlanarSpeed, speedDampSeconds, dt);
            animator.SetFloat(VerticalSpeedId, _sampler.VerticalSpeed);
            animator.SetBool(GroundedId, _sampler.Grounded);

            UpdateFlip();
        }

        private bool ProbeGround(Vector3 feet)
        {
            Vector3 origin = feet + Vector3.up * probeStartHeight;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, _groundHits, probeStartHeight + probeDepth,
                groundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!_groundHits[i].collider.transform.IsChildOf(transform))
                    return true;
            }
            return false;
        }

        private void StartFlip()
        {
            if (modelPivot == null) return;
            _flipStart = Time.time;
            _flipping = true;
        }

        private void UpdateFlip()
        {
            if (!_flipping) return;
            float t = (Time.time - _flipStart) / flipSeconds;
            if (t >= 1f)
            {
                EndFlip();
                return;
            }
            float eased = 1f - (1f - t) * (1f - t);
            Quaternion spin = Quaternion.AngleAxis(360f * eased, Vector3.right);
            Vector3 centre = _pivotRestPosition + Vector3.up * flipCentreHeight;
            modelPivot.SetLocalPositionAndRotation(centre - spin * (Vector3.up * flipCentreHeight),
                spin * _pivotRestRotation);
        }

        private void EndFlip()
        {
            if (!_flipping) return;
            _flipping = false;
            if (modelPivot != null)
                modelPivot.SetLocalPositionAndRotation(_pivotRestPosition, _pivotRestRotation);
        }
    }
}
