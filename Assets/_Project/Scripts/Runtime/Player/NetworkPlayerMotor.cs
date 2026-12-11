using BuyucuArena.Combat;
using BuyucuArena.Common;
using BuyucuArena.Movement;
using FishNet.Object.Prediction;
using FishNet.Transporting;
using FishNet.Utility.Template;
using UnityEngine;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Server-authoritative, client-predicted movement and dodge.
    /// The owner sends input every tick and simulates it immediately; the server runs the same
    /// simulation and sends back the authoritative state, which the owner replays from.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputReader))]
    public sealed class NetworkPlayerMotor : TickNetworkBehaviour
    {
        public struct MoveData : IReplicateData
        {
            public Vector2 Move;
            public float CameraYaw;
            public bool Dodge;
            public bool Jump;

            private uint _tick;

            public MoveData(Vector2 move, float cameraYaw, bool dodge, bool jump = false)
            {
                Move = move;
                CameraYaw = cameraYaw;
                Dodge = dodge;
                Jump = jump;
                _tick = 0;
            }

            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }

        public struct ReconcileData : IReconcileData
        {
            public Vector3 Position;
            public float FacingYaw;
            public float VerticalVelocity;
            public Vector3 HorizontalVelocity;
            public uint DodgeStartTick;
            public Vector3 DodgeDirection;
            public Vector3 KnockbackVelocity;
            public ushort LockTicksRemaining;
            public ushort SlowTicksRemaining;
            public float SlowMultiplier;
            public AirMoveState AirState;
            public bool Grounded;
            public bool AirDodgeActive;

            private uint _tick;

            public ReconcileData(Vector3 position, float facingYaw, float verticalVelocity, uint dodgeStartTick,
                Vector3 dodgeDirection, Vector3 knockbackVelocity, ushort lockTicksRemaining,
                ushort slowTicksRemaining, float slowMultiplier, AirMoveState airState, bool grounded, bool airDodgeActive,
                Vector3 horizontalVelocity)
            {
                Position = position;
                FacingYaw = facingYaw;
                VerticalVelocity = verticalVelocity;
                HorizontalVelocity = horizontalVelocity;
                DodgeStartTick = dodgeStartTick;
                DodgeDirection = dodgeDirection;
                KnockbackVelocity = knockbackVelocity;
                LockTicksRemaining = lockTicksRemaining;
                SlowTicksRemaining = slowTicksRemaining;
                SlowMultiplier = slowMultiplier;
                AirState = airState;
                Grounded = grounded;
                AirDodgeActive = airDodgeActive;
                _tick = 0;
            }

            public void Dispose() { }
            public uint GetTick() => _tick;
            public void SetTick(uint value) => _tick = value;
        }

        private const float GroundedStickVelocity = -1f;
        private const float MaxFallSpeed = -40f;
        // ~100 ms at 60 Hz: covers honest jitter between the client's and the server's tick clocks.
        private const uint ServerDodgeToleranceTicks = 6;

        [SerializeField] private MovementSettings settings;
        public MovementSettings Settings => settings;

        private CharacterController _controller;
        private PlayerInputReader _input;
        private PlayerCombat _combat;
        private DodgeState _dodge;
        private ServerDodgeGate _serverDodgeGate;
        private float _verticalVelocity;
        private Vector3 _horizontalVelocity;
        private AirMoveState _air = new AirMoveState { TicksSinceGrounded = ushort.MaxValue };
        private bool _grounded;
        private bool _airDodgeActive;

        private Vector3 _knockbackVelocity;
        private Vector3 _pendingKnockback;
        private ushort _lockTicksRemaining;
        private ushort _slowTicksRemaining;
        private float _slowMultiplier = 1f;
        private ushort _pendingLockTicks;
        private bool _pendingClearControlLock;
        private ushort _pendingSlowTicks;
        private float _pendingSlowMultiplier = 1f;
        private bool _hasPendingSlow;
        private MoveData _lastTickedMoveData;

        /// <summary>Ground contact recorded after the last Move, including obstacle tops.</summary>
        public bool IsGroundedVisual => _grounded;

        /// <summary>Predicted vertical velocity after the last simulated tick (read-only, cosmetic use).</summary>
        public float PredictedVerticalVelocity => _verticalVelocity;

        /// <summary>
        /// Raised for the local owner only, on its live (non-replayed) tick, when a jump launches.
        /// Cosmetic hook for animation; never raised during reconcile replays or on the server for others.
        /// </summary>
        public event System.Action<JumpKind> LocalJumpStarted;

        /// <summary>Raised for the local owner only, on its live (non-replayed) tick, when a dodge starts.</summary>
        public event System.Action LocalDodgeStarted;
        public event System.Action LocalLanded;

        // Cosmetic live-tick history only; never used by movement or restored by reconcile.
        private float _landingAirSeconds;
        private bool _landingGroundSeen;
        private bool _landingHasPosition;
        private Vector3 _landingPosition;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputReader>();
            _combat = GetComponent<PlayerCombat>();
            SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _landingAirSeconds = 0f;
            _landingGroundSeen = false;
            _landingHasPosition = false;
            _knockbackVelocity = Vector3.zero;
            _pendingKnockback = Vector3.zero;
            _lockTicksRemaining = 0;
            _slowTicksRemaining = 0;
            _slowMultiplier = 1f;
            _pendingLockTicks = 0;
            _pendingClearControlLock = false;
            _pendingSlowTicks = 0;
            _pendingSlowMultiplier = 1f;
            _hasPendingSlow = false;
            _air = new AirMoveState { TicksSinceGrounded = ushort.MaxValue };
            _grounded = false;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _airDodgeActive = false;
            float tickDelta = (float)TimeManager.TickDelta;
            _dodge = new DodgeState(settings.DodgeDuration, settings.DodgeCooldown, tickDelta);
            _serverDodgeGate = new ServerDodgeGate(settings.DodgeCooldown, tickDelta, ServerDodgeToleranceTicks);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            _input.enabled = IsOwner;
        }

        protected override void TimeManager_OnTick() => Simulate(BuildMoveData());

        protected override void TimeManager_OnPostTick() => CreateReconcile();

        private MoveData BuildMoveData()
        {
            if (!IsOwner)
                return default;
            // Always drain the input reader's one-press buffer, including while locked.
            return new MoveData(_input.Move, _input.CameraYaw, _input.ConsumeDodgePressed(), _input.ConsumeJumpPressed());
        }

        public override void CreateReconcile()
        {
            var data = new ReconcileData(
                transform.position, transform.eulerAngles.y, _verticalVelocity, _dodge.StartTick,
                _dodge.Direction, _knockbackVelocity, _lockTicksRemaining, _slowTicksRemaining, _slowMultiplier, _air, _grounded, _airDodgeActive,
                _horizontalVelocity);
            Reconcile(data);
        }

        /// <summary>Queues a server impulse for the next authoritative simulation tick.</summary>
        public void ServerApplyKnockback(Vector3 impulse)
        {
            if (!IsServerStarted || !float.IsFinite(impulse.x) || !float.IsFinite(impulse.y) || !float.IsFinite(impulse.z))
                return;

            impulse.y = 0f;
            _pendingKnockback += impulse;
        }

        /// <summary>Queues a control lock, extending the remaining duration if longer.</summary>
        public void ServerSetControlLock(float seconds)
        {
            if (!IsServerStarted || !float.IsFinite(seconds))
                return;

            _pendingLockTicks = (ushort)Mathf.Max(_pendingLockTicks, EffectTicks(seconds));
        }

        /// <summary>Queues removal of the control lock on the next authoritative tick.</summary>
        public void ServerClearControlLock()
        {
            if (!IsServerStarted)
                return;

            _pendingClearControlLock = true;
            _pendingLockTicks = 0;
        }

        /// <summary>Queues a replacement walk slow; nonpositive duration clears it.</summary>
        public void ServerSetSlow(float seconds, float moveMultiplier)
        {
            if (!IsServerStarted || !float.IsFinite(seconds) || !float.IsFinite(moveMultiplier))
                return;

            _pendingSlowTicks = EffectTicks(seconds);
            _pendingSlowMultiplier = _pendingSlowTicks > 0 ? Mathf.Clamp01(moveMultiplier) : 1f;
            _hasPendingSlow = true;
        }

        private ushort EffectTicks(float seconds)
        {
            float delta = (float)TimeManager.TickDelta;
            // Bound before conversion as well, so very large finite durations cannot overflow int.
            seconds = Mathf.Clamp(seconds, 0f, ushort.MaxValue * delta);
            return (ushort)Mathf.Clamp(TickMath.SecondsToTicks(seconds, delta), 0, ushort.MaxValue);
        }

        [Replicate]
        private void Simulate(MoveData data, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            if (_combat != null && _combat.Health.Value <= 0) return;
            data = PredictSpectatorInput(data, state);

            uint tick = data.GetTick();
            float delta = (float)TimeManager.TickDelta;
            bool liveOwnerTick = IsOwner && state.ContainsTicked() && !state.ContainsReplayed();

            // Consume once on a ticked server simulation (including host), never during replay.
            if (IsServerStarted && state.ContainsTicked() && !state.ContainsReplayed())
            {
                _knockbackVelocity += _pendingKnockback;
                _pendingKnockback = Vector3.zero;
                // Clear then extend preserves call order, including clear followed by set.
                if (_pendingClearControlLock)
                    _lockTicksRemaining = 0;
                _lockTicksRemaining = (ushort)Mathf.Max(_lockTicksRemaining, _pendingLockTicks);
                _pendingClearControlLock = false;
                _pendingLockTicks = 0;

                if (_hasPendingSlow)
                {
                    _slowTicksRemaining = _pendingSlowTicks;
                    _slowMultiplier = _pendingSlowMultiplier;
                    _pendingSlowTicks = 0;
                    _pendingSlowMultiplier = 1f;
                    _hasPendingSlow = false;
                }
            }

            bool controlLocked = _lockTicksRemaining > 0;
            if (controlLocked)
            {
                data.Dodge = false;
                data.Jump = false;
                _air.JumpBufferTicks = 0;
                // Direction is reconciled, so a short lock cannot let the old dodge resume on replay.
                _dodge.Cancel();
            }

            // The tick in a remote client's data is client-supplied, so the server also checks
            // the cooldown against its own clock before trusting a dodge.
            bool serverChecksDodge = IsServerStarted && !IsOwner && state.ContainsTicked();
            if (data.Dodge && serverChecksDodge && !_serverDodgeGate.CanAccept(TimeManager.LocalTick))
                data.Dodge = false;

            // Only server-owned simulation state decides charges; input carries a press, never a jump kind.
            // Use reconciled post-Move contact, not CharacterController's stale cache after teleporting.
            bool grounded = _grounded && _verticalVelocity <= 0f;
            int coyoteTicks = TickMath.SecondsToTicks(settings.CoyoteTime, delta);
            int bufferTicks = TickMath.SecondsToTicks(settings.JumpBufferTime, delta);
            bool takingOff = grounded;
            bool dodgeActive = !controlLocked && _dodge.IsActive(tick);
            _air = AirMoveRules.Tick(_air, grounded, data.Jump, coyoteTicks, bufferTicks,
                out JumpKind jump, allowJump: !controlLocked && !dodgeActive);
            if (jump != JumpKind.None)
            {
                _verticalVelocity = AirMoveRules.LaunchVelocity(
                    jump == JumpKind.Ground ? settings.JumpHeight : settings.DoubleJumpHeight, settings.Gravity, delta);
                grounded = false;
                if (liveOwnerTick) LocalJumpStarted?.Invoke(jump);
            }

            Vector3 planar = controlLocked ? Vector3.zero :
                MovementMath.PlanarVelocity(data.Move, data.CameraYaw, settings.MoveSpeed);
            // A jump and a new dodge on the same tick favor the jump, so its launch is not erased.
            bool dodgeStarted = jump == JumpKind.None && data.Dodge && AirMoveRules.CanAirDodge(_air, grounded) &&
                _dodge.TryStart(planar.sqrMagnitude > 0f ? planar : transform.forward, tick);
            if (dodgeStarted)
            {
                _air = AirMoveRules.ConsumeAirDodge(_air, grounded);
                _airDodgeActive = !grounded;
                if (serverChecksDodge)
                    _serverDodgeGate.Record(TimeManager.LocalTick);
                if (liveOwnerTick) LocalDodgeStarted?.Invoke();
            }

            dodgeActive = !controlLocked && _dodge.IsActive(tick);
            if (!dodgeActive && _airDodgeActive)
            {
                _airDodgeActive = false;
                // An ended air dodge keeps its heading at normal speed; a lock zeroes velocity below anyway.
                if (!grounded && !controlLocked)
                {
                    AirMoveRules.AirDodgeExitVelocity(_dodge.Direction.x, _dodge.Direction.z,
                        settings.MoveSpeed * _slowMultiplier, out float exitX, out float exitZ);
                    _horizontalVelocity = new Vector3(exitX, 0f, exitZ);
                }
            }
            // A ground dodge leaving a ledge becomes an air dodge and spends the air charge.
            if (dodgeActive && !grounded && !_airDodgeActive)
            {
                // The preceding grounded tick reset the charge; this transition always has one.
                _air = AirMoveRules.ConsumeAirDodge(_air, false);
                _airDodgeActive = true;
            }

            Vector3 desired = planar * _slowMultiplier;
            if (controlLocked)
                _horizontalVelocity = Vector3.zero;
            else if (grounded)
                _horizontalVelocity = desired;
            else if (!dodgeActive)
            {
                AirMoveRules.SteerHorizontal(_horizontalVelocity.x, _horizontalVelocity.z,
                    desired.x, desired.z, settings.MoveSpeed * _slowMultiplier, settings.AirControl,
                    delta, takingOff, out float nextX, out float nextZ);
                _horizontalVelocity = new Vector3(nextX, 0f, nextZ);
            }
            Vector3 horizontal = dodgeActive
                ? _dodge.DodgeVelocity(tick, settings.DodgeDistance)
                : _horizontalVelocity;
            if (horizontal.sqrMagnitude > 0f)
                transform.rotation = Quaternion.LookRotation(horizontal);

            // Knockback affects movement, never facing. This tick uses the velocity before decay.
            horizontal += _knockbackVelocity;
            _knockbackVelocity = KnockbackMath.Decay(_knockbackVelocity, settings.KnockbackDeceleration, delta);

            if (dodgeActive && _airDodgeActive)
                _verticalVelocity = 0f;
            else if (grounded && _verticalVelocity < 0f)
                _verticalVelocity = GroundedStickVelocity;
            else
                _verticalVelocity = Mathf.Max(_verticalVelocity + settings.Gravity * delta, MaxFallSpeed);

            Vector3 velocity = horizontal;
            velocity.y = _verticalVelocity;
            Vector3 positionBeforeMove = transform.position;
            CollisionFlags collisions = _controller.Move(velocity * delta);
            _grounded = _controller.isGrounded;
            if (liveOwnerTick && ShouldPlayLanding(_grounded, delta, positionBeforeMove)) LocalLanded?.Invoke();
            if ((collisions & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
                _verticalVelocity = 0f;
            if (_grounded)
            {
                _air = AirMoveRules.LandAfterMove(_air,
                    allowJump: !controlLocked && !dodgeActive, out JumpKind landingJump);
                // The compensated launch is integrated by the next Move.
                if (landingJump != JumpKind.None)
                {
                    _verticalVelocity = AirMoveRules.LaunchVelocity(
                        landingJump == JumpKind.Ground ? settings.JumpHeight : settings.DoubleJumpHeight,
                        settings.Gravity, delta);
                    if (liveOwnerTick) LocalJumpStarted?.Invoke(landingJump);
                }
            }

            // Count the tick just simulated, including replays; one remaining tick still applies.
            if (_lockTicksRemaining > 0)
                _lockTicksRemaining--;
            if (_slowTicksRemaining > 0)
                _slowTicksRemaining--;
            if (_slowTicksRemaining == 0)
                _slowMultiplier = 1f;
        }

        private bool ShouldPlayLanding(bool grounded, float delta, Vector3 positionBeforeMove)
        {
            // A discontinuity between live ticks is a teleport/large correction, not airtime.
            if (_landingHasPosition && (positionBeforeMove - _landingPosition).sqrMagnitude > 25f)
            {
                _landingAirSeconds = 0f;
                _landingGroundSeen = false;
            }
            _landingPosition = transform.position;
            _landingHasPosition = true;
            if (!grounded)
            {
                _landingAirSeconds += delta;
                return false;
            }
            bool play = _landingGroundSeen && _landingAirSeconds >= 0.15f;
            _landingGroundSeen = true;
            _landingAirSeconds = 0f;
            return play;
        }

        /// <summary>
        /// Other players' inputs arrive late. For one tick past the last known input,
        /// assume they keep moving the same way (but never assume a new jump or dodge press).
        /// </summary>
        private MoveData PredictSpectatorInput(MoveData data, ReplicateState state)
        {
            if (IsServerStarted || IsOwner)
                return data;

            if (state.ContainsTicked())
            {
                _lastTickedMoveData = data;
            }
            else if (state.IsFuture() && data.GetTick() - _lastTickedMoveData.GetTick() <= 1)
            {
                uint tick = data.GetTick();
                data = _lastTickedMoveData;
                data.Dodge = false;
                data.Jump = false;
                data.SetTick(tick);
            }
            return data;
        }

        [Reconcile]
        private void Reconcile(ReconcileData data, Channel channel = Channel.Unreliable)
        {
            // CharacterController keeps its own physics position; it must be disabled while teleporting.
            _controller.enabled = false;
            transform.SetPositionAndRotation(data.Position, Quaternion.Euler(0f, data.FacingYaw, 0f));
            _controller.enabled = _combat == null || _combat.Health.Value > 0;

            _verticalVelocity = data.VerticalVelocity;
            _horizontalVelocity = data.HorizontalVelocity;
            _air = data.AirState;
            _grounded = data.Grounded;
            _airDodgeActive = data.AirDodgeActive;
            _knockbackVelocity = data.KnockbackVelocity;
            _lockTicksRemaining = data.LockTicksRemaining;
            _slowTicksRemaining = data.SlowTicksRemaining;
            _slowMultiplier = _slowTicksRemaining > 0 ? data.SlowMultiplier : 1f;
            _dodge.Restore(data.DodgeStartTick, data.DodgeDirection);
        }
    }
}
