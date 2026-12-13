using BuyucuArena.Combat;
using BuyucuArena.Feedback;
using BuyucuArena.Movement;
using BuyucuArena.Spells;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Cosmetic animation for one player on every client. The local owner reads its predicted
    /// motor state (grounded, vertical velocity, live jump events), so its own animation
    /// never lags input. Remote players derive motion from the smoothed Graphics position through
    /// <see cref="CharacterMotionSampler"/>. Hits come from <see cref="PlayerCombat.OnHitClient"/>,
    /// casts from <see cref="SpellWorld.CastVisualStarted"/>, dashes from <see cref="PlayerDash.DashStarted"/>
    /// (the same event for the owner and for everyone else, never guessed from speed). The double jump adds
    /// a short forward flip of the Model pivot around the body centre. Nothing here affects gameplay.
    /// </summary>
    public sealed class PlayerAnimationDriver : NetworkBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int GroundedId = Animator.StringToHash("Grounded");
        private static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
        private static readonly int DoubleJumpId = Animator.StringToHash("DoubleJump");
        private static readonly int DodgeId = Animator.StringToHash("Dodge");
        private static readonly int DashKitId = Animator.StringToHash("DashKit");
        private static readonly int CastId = Animator.StringToHash("Cast");
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int SpawnId = Animator.StringToHash("Spawn");
        private static readonly int EmptyStateId = Animator.StringToHash("Empty");
        private const string ActionLayerName = "Action";

        [SerializeField] private Animator animator;
        [Tooltip("FishNet's smoothed graphical object; its position is what the player sees.")]
        [SerializeField] private Transform graphics;
        [Tooltip("Pivot under Graphics holding the model (also used by hit-stop).")]
        [SerializeField] private Transform modelPivot;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private NetworkPlayerMotor motor;
        [SerializeField] private PlayerDash dash;
        [SerializeField] private MovementSettings movement;

        [Header("Ground probe (remote players)")]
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

        [Tooltip("Seconds for the upper-body Action layer to fade out once Cast/Hit finish.")]
        [SerializeField, Min(0.01f)] private float actionFadeSeconds = 0.15f;

        [Tooltip("Knockback right after a hit must not read as a remote double jump.")]
        [SerializeField, Min(0f)] private float hitSuppressSeconds = 0.35f;

        private readonly RaycastHit[] _groundHits = new RaycastHit[8];
        private CharacterMotionSampler _sampler;
        private Vector3 _pivotRestPosition;
        private Quaternion _pivotRestRotation = Quaternion.identity;
        private float _flipStart;
        private bool _flipping;
        private float _lastKnockbackTime = float.NegativeInfinity;
        private int _actionLayer = -1;
        private bool _subscribed;
        private bool _ownerDriven;
        private bool _pendingDoubleJump;
        private bool _pendingDash;
        private byte _pendingDashKit;
        private bool _dashArmed;
        private float _dashArmedAt;
        private DashStartGate _dashGate;
        private Vector3 _dashFrom, _dashHeading;

        private void Awake()
        {
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (motor == null) motor = GetComponent<NetworkPlayerMotor>();
            if (dash == null) dash = GetComponent<PlayerDash>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (animator != null) _actionLayer = animator.GetLayerIndex(ActionLayerName);
            if (modelPivot != null)
            {
                _pivotRestPosition = modelPivot.localPosition;
                _pivotRestRotation = modelPivot.localRotation;
            }
            _sampler = new CharacterMotionSampler(gravity: movement != null ? movement.Gravity : -20f);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            _sampler.Reset();
            _lastKnockbackTime = float.NegativeInfinity;
            _pendingDoubleJump = false;
            _pendingDash = false;
            _dashArmed = false;
            _ownerDriven = IsOwner && motor != null;
            if (!_subscribed)
            {
                if (combat != null) combat.OnHitClient += OnHit;
                SpellWorld.CastVisualStarted += OnCast;
                if (_ownerDriven) motor.LocalJumpStarted += OnLocalJump;
                PlayerDash.DashStarted += OnDashStarted;
                _subscribed = true;
            }
            // Late joiners must not see every existing player play the spawn flourish.
            bool freshlySpawned = combat == null || combat.IsProtected.Value;
            if (animator != null && animator.isActiveAndEnabled && freshlySpawned) animator.SetTrigger(SpawnId);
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
            if (_ownerDriven && motor != null) motor.LocalJumpStarted -= OnLocalJump;
            PlayerDash.DashStarted -= OnDashStarted;
            _dashArmed = false;
            _pendingDash = false;
            _subscribed = false;
        }

        private void OnHit(HitInfo hit, DamageResult result)
        {
            if (result == DamageResult.Ignored || result == DamageResult.Killed || hit.IsPeriodic) return;
            // Periodic ticks (burning, zones) never suppress; only real knockback can fake motion spikes.
            if (hit.Knockback.sqrMagnitude > 0.01f) _lastKnockbackTime = Time.time;
            if (animator == null || !animator.isActiveAndEnabled) return;
            animator.SetTrigger(HitId);
            SetActionLayerActive(true);
        }

        private void OnCast(int casterClientId)
        {
            if (animator == null || !animator.isActiveAndEnabled || !Owner.IsValid || Owner.ClientId != casterClientId) return;
            animator.SetTrigger(CastId);
            SetActionLayerActive(true);
        }

        private void OnLocalJump(JumpKind kind)
        {
            if (kind == JumpKind.Air) _pendingDoubleJump = true;
        }

        // The event is static and fires for every player; only this player's dash drives this animator.
        private void OnDashStarted(PlayerDash player, byte kit, Vector3 from, Vector3 to)
        {
            if (player != dash || animator == null || !animator.isActiveAndEnabled) return;
            _pendingDashKit = kit;
            if (IsOwner)
            {
                _pendingDash = true;
                return;
            }
            // On a pure client the event arrives before the smoothed body moves: wait for the graphics (DashStartGate).
            _dashArmed = true;
            _dashArmedAt = Time.time;
            _dashGate = DashStartGate.Armed();
            _dashFrom = from;
            _dashHeading = DashVisualMath.Heading(from, to, transform.forward);
        }

        private void UpdateDashArming()
        {
            if (!_dashArmed) return;
            float along = DashVisualMath.Along(graphics.position, _dashFrom, _dashHeading);
            if (!_dashGate.ShouldStart(Time.time - _dashArmedAt, along)) return;
            _dashArmed = false;
            _pendingDash = true;
        }

        private void LateUpdate()
        {
            // Checked before the animator, which sits under the graphics: a dash must not survive its player's death.
            if (graphics == null || !graphics.gameObject.activeInHierarchy) _dashArmed = _pendingDash = false;
            if (!IsClientStarted || animator == null || !animator.isActiveAndEnabled || graphics == null) return;

            UpdateDashArming();
            bool doubleJump, grounded;
            float verticalSpeed;
            Vector3 position = graphics.position;
            if (_ownerDriven)
            {
                // Planar speed still comes from what is on screen; the rest is predicted state.
                grounded = motor.IsGroundedVisual;
                _sampler.Grounded = grounded;
                _sampler.Push(position, Time.time);
                _sampler.ConsumeDoubleJump();
                verticalSpeed = grounded ? 0f : motor.PredictedVerticalVelocity;
                doubleJump = _pendingDoubleJump;
                _pendingDoubleJump = false;
            }
            else
            {
                _sampler.Grounded = ProbeGround(position) && _sampler.VerticalSpeed < takeoffSpeed;
                _sampler.Push(position, Time.time);
                grounded = _sampler.Grounded;
                verticalSpeed = _sampler.VerticalSpeed;
                // An inferred double jump during knockback is dropped on purpose, not deferred.
                bool suppressed = Time.time - _lastKnockbackTime < hitSuppressSeconds;
                doubleJump = _sampler.ConsumeDoubleJump() && !suppressed;
            }

            if (doubleJump)
            {
                animator.SetTrigger(DoubleJumpId);
                StartFlip();
            }
            if (_pendingDash)
            {
                _pendingDash = false;
                animator.SetInteger(DashKitId, _pendingDashKit);
                animator.SetTrigger(DodgeId);
            }

            animator.SetFloat(SpeedId, _sampler.PlanarSpeed, speedDampSeconds, Time.deltaTime);
            animator.SetFloat(VerticalSpeedId, verticalSpeed);
            animator.SetBool(GroundedId, grounded);

            UpdateActionLayer();
            UpdateFlip();
        }

        /// <summary>
        /// The upper-body layer only weighs in while Cast/Hit play or blend out, then fades to zero,
        /// so the locomotion pose always returns once they finish, whatever Write Defaults does.
        /// </summary>
        private void UpdateActionLayer()
        {
            if (_actionLayer < 0) return;
            bool busy = animator.GetBool(CastId) || animator.GetBool(HitId) ||
                        animator.IsInTransition(_actionLayer) ||
                        animator.GetCurrentAnimatorStateInfo(_actionLayer).shortNameHash != EmptyStateId;
            if (busy)
            {
                SetActionLayerActive(true);
                return;
            }
            float weight = animator.GetLayerWeight(_actionLayer);
            if (weight > 0f)
                animator.SetLayerWeight(_actionLayer, Mathf.MoveTowards(weight, 0f, Time.deltaTime / actionFadeSeconds));
        }

        private void SetActionLayerActive(bool active)
        {
            if (_actionLayer >= 0) animator.SetLayerWeight(_actionLayer, active ? 1f : 0f);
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
