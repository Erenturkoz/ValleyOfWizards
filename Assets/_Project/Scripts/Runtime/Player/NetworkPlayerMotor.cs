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
            public ushort CastFacing;

            private uint _tick;

            public MoveData(Vector2 move, float cameraYaw, bool dodge, bool jump = false, ushort castFacing = 0)
            {
                Move = move;
                CameraYaw = cameraYaw;
                Dodge = dodge;
                Jump = jump;
                CastFacing = castFacing;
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
            public float CastFacingYaw;
            public ushort CastFacingTicksRemaining;
            public float VerticalVelocity;
            public Vector3 HorizontalVelocity;
            public DashState Dash;
            public byte DashKit;
            public bool DashConfigured;
            public byte MovePercent;
            public byte DashCooldownPercent;
            public byte ExtraDashCharges;
            public Vector3 KnockbackVelocity;
            public ushort LockTicksRemaining;
            public ushort SlowTicksRemaining;
            public float SlowMultiplier;
            public AirMoveState AirState;
            public bool Grounded;
            public bool AirDodgeActive;

            private uint _tick;

            public ReconcileData(Vector3 position, float facingYaw, float verticalVelocity, DashState dash, byte dashKit, bool dashConfigured, Vector3 knockbackVelocity, ushort lockTicksRemaining,
                ushort slowTicksRemaining, float slowMultiplier, AirMoveState airState, bool grounded, bool airDodgeActive,
                Vector3 horizontalVelocity, float castFacingYaw, ushort castFacingTicksRemaining,
                byte movePercent = 100, byte dashCooldownPercent = 100, byte extraDashCharges = 0)
            {
                Position = position;
                FacingYaw = facingYaw;
                CastFacingYaw = castFacingYaw;
                CastFacingTicksRemaining = castFacingTicksRemaining;
                VerticalVelocity = verticalVelocity;
                HorizontalVelocity = horizontalVelocity;
                Dash = dash;
                DashKit = dashKit;
                DashConfigured = dashConfigured;
                MovePercent = movePercent;
                DashCooldownPercent = dashCooldownPercent;
                ExtraDashCharges = extraDashCharges;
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
        // Honest jitter allowance, converted for the actual tick rate (3 ticks at 30 Hz).
        private const float ServerDashToleranceSeconds = 0.1f;

        [SerializeField] private MovementSettings settings;
        public MovementSettings Settings => settings;

        private CharacterController _controller;
        private PlayerInputReader _input;
        private PlayerCombat _combat;
        private DashState _dash;
        private DashChargeClock _serverDashClock;
        private PlayerDash _playerDash;
        private PlayerProgression _progression;
        private byte _movePercent = 100;
        private byte _dashCooldownPercent = 100;
        private byte _extraDashCharges;
        // The server gate is never rewound; its configuration must not be rewound either.
        private byte _serverDashCooldownPercent = 100;
        private byte _serverExtraDashCharges;
        private bool _serverDashConfigured;
        private byte _forcedReconcilesLeft;
        private bool _consumedInputThisTick;
        private uint _ticksSinceForcedReconcile;
        private byte _dashKit;
        private bool _dashConfigured;
        private bool _missingDashLogged;
        private readonly RaycastHit[] _blinkHits = new RaycastHit[128];
        private readonly Collider[] _blinkOverlaps = new Collider[128];
        private CapsuleCollider _blinkProbe;

        private DashDefinition CurrentDash => _playerDash != null ? _playerDash.Definition(out _) : null;
        public int MaxDashCharges => IsOwner && CurrentDash != null ? CurrentDash.Charges + _extraDashCharges : 0;
        public int DashCharges => IsOwner && CurrentDash != null ?
            _dash.Clock.Available(_dash.SimulationTick, MaxDashCharges, CurrentDash.CooldownTicks((float)TimeManager.TickDelta, _dashCooldownPercent)) : 0;
        public float DashRechargeFraction => IsOwner && CurrentDash != null ?
            _dash.Clock.NextChargeFraction(_dash.SimulationTick, MaxDashCharges, CurrentDash.CooldownTicks((float)TimeManager.TickDelta, _dashCooldownPercent)) : 0f;
        public float DashRechargeSeconds => IsOwner && CurrentDash != null ?
            _dash.Clock.NextChargeTicks(_dash.SimulationTick, MaxDashCharges, CurrentDash.CooldownTicks((float)TimeManager.TickDelta, _dashCooldownPercent)) * (float)TimeManager.TickDelta : 0f;
        private KnockbackGate _knockbackGate;
        private float _castFacingYaw;
        private ushort _castFacingTicksRemaining;
        private ushort _queuedCastFacing;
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
            _playerDash = GetComponent<PlayerDash>();
            _progression = GetComponent<PlayerProgression>();
            PrepareBlinkProbe();
            SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        }

        private void PrepareBlinkProbe()
        {
            if (_blinkProbe != null) return;
            // ComputePenetration explicitly supports CapsuleCollider, not CharacterController.
            // An inactive child stays out of physics and PlayerCombat's active collider list.
            var probe = new GameObject("Dash query capsule") { hideFlags = HideFlags.HideInHierarchy };
            probe.SetActive(false);
            probe.transform.SetParent(transform, false);
            _blinkProbe = probe.AddComponent<CapsuleCollider>();
            _blinkProbe.enabled = false;
            _blinkProbe.direction = 1;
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
            _castFacingYaw = 0f;
            _castFacingTicksRemaining = 0;
            _queuedCastFacing = 0;
            float tickDelta = (float)TimeManager.TickDelta;
            _knockbackGate = new KnockbackGate(tickDelta);
            _dash = default;
            _serverDashClock = default;
            _dashConfigured = false;
            _movePercent = _dashCooldownPercent = 100;
            _extraDashCharges = 0;
            _serverDashCooldownPercent = 100;
            _serverExtraDashCharges = 0;
            _serverDashConfigured = false;
            _forcedReconcilesLeft = 3;
            _ticksSinceForcedReconcile = 0;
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
            ushort castFacing = _queuedCastFacing;
            _queuedCastFacing = 0;
            return new MoveData(_input.Move, _input.CameraYaw, _input.ConsumeDodgePressed(), _input.ConsumeJumpPressed(), castFacing);
        }

        public override void CreateReconcile()
        {
            var data = new ReconcileData(
                transform.position, transform.eulerAngles.y, _verticalVelocity, _dash, _dashKit, _dashConfigured, _knockbackVelocity, _lockTicksRemaining, _slowTicksRemaining, _slowMultiplier, _air, _grounded, _airDodgeActive,
                _horizontalVelocity, _castFacingYaw, _castFacingTicksRemaining,
                _movePercent, _dashCooldownPercent, _extraDashCharges);
            // FishNet state packets remain unreliable even with a Reliable reconcile call.
            // Repeat edits and refresh idle state so packet loss cannot strand old bonuses.
            if (IsServerStarted && ++_ticksSinceForcedReconcile >= TimeManager.TickRate && _forcedReconcilesLeft == 0)
                _forcedReconcilesLeft = 3;
            bool force = IsServerStarted && _forcedReconcilesLeft > 0;
            // A consumed input already makes FishNet send this state and several resends. Reliable would
            // cut those resends to one, so it is only used on ticks that would otherwise send nothing.
            Reconcile(data, force && !_consumedInputThisTick ? Channel.Reliable : Channel.Unreliable);
            _consumedInputThisTick = false;
            if (force)
            {
                _forcedReconcilesLeft--;
                _ticksSinceForcedReconcile = 0;
            }
        }

        /// <summary>Queues a server impulse for the next authoritative simulation tick.</summary>
        public void ServerApplyKnockback(Vector3 impulse)
        {
            if (!IsServerStarted || !float.IsFinite(impulse.x) || !float.IsFinite(impulse.y) || !float.IsFinite(impulse.z))
                return;

            Vector3 filtered = _knockbackGate.Filter(impulse, TimeManager.LocalTick);
            _pendingKnockback = KnockbackGate.Strongest(_pendingKnockback, filtered);
        }

        /// <summary>Queues owner input only; simulation state changes in this motor's replicate.</summary>
        public void QueueCastFacing(float yaw)
        {
            if (IsOwner) _queuedCastFacing = MovementMath.EncodeCastFacing(yaw);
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
            if (_combat != null && _combat.Health.Value <= 0)
            {
                _dash.Cancel();
                return;
            }
            var definition = _playerDash != null ? _playerDash.Definition(out _) : null;
            if (definition == null)
            {
                if (!_missingDashLogged) Debug.LogError("[NetworkPlayerMotor] No dash definition; run Build Spell Assets and the player prefab builder.", this);
                _missingDashLogged = true;
                return;
            }
            _playerDash.Definition(out byte kit);
            bool wasConfigured = _dashConfigured;
            if (!_dashConfigured || kit != _dashKit)
            {
                _dash.Cancel();
                _dashKit = kit;
                _dashConfigured = true;
            }
            data = PredictSpectatorInput(data, state);
            // This input only turns the body: a server-refused cast may still turn it.
            // Both owner and server use the decoded yaw, including motor-only replays.
            if (MovementMath.TryDecodeCastFacing(data.CastFacing, out float castYaw))
            {
                _castFacingYaw = castYaw;
                _castFacingTicksRemaining = EffectTicks(settings.CastFacingSeconds);
            }

            float delta = (float)TimeManager.TickDelta;
            bool liveServerTick = IsServerStarted && state.ContainsTicked() && !state.ContainsReplayed();
            bool liveOwnerTick = IsOwner && state.ContainsTicked() && !state.ContainsReplayed();

            // Consume once on a ticked server simulation (including host), never during replay.
            if (liveServerTick)
            {
                _consumedInputThisTick |= state.ContainsCreated();
                // Read cached server bonuses only here. SyncVar/RPC callbacks never mutate
                // predicted movement; replays use the three reconciled bytes instead.
                var bonuses = _progression != null ? _progression.Bonuses : Progression.TreeBonuses.None;
                byte nextMove = (byte)Mathf.Clamp(Mathf.RoundToInt(bonuses.MoveSpeed * 100f), 90, 110);
                byte nextCooldown = (byte)Mathf.Clamp(Mathf.RoundToInt(bonuses.DashCooldown * 100f), 75, 100);
                byte nextExtra = (byte)Mathf.Clamp(bonuses.DashCharges, 0, 1);
                if (_movePercent != nextMove || _dashCooldownPercent != nextCooldown || _extraDashCharges != nextExtra)
                    _forcedReconcilesLeft = 3;
                if (wasConfigured)
                {
                    int oldCharges = definition.Charges + _extraDashCharges;
                    uint oldCooldown = definition.CooldownTicks(delta, _dashCooldownPercent);
                    int newCharges = definition.Charges + nextExtra;
                    uint newCooldown = definition.CooldownTicks(delta, nextCooldown);
                    DashState.ReconfigureClock(ref _dash.Clock, _dash.SimulationTick,
                        oldCharges, oldCooldown, newCharges, newCooldown);
                }
                if (_serverDashConfigured)
                    DashState.ReconfigureClock(ref _serverDashClock, TimeManager.LocalTick,
                        definition.Charges + _serverExtraDashCharges, definition.CooldownTicks(delta, _serverDashCooldownPercent),
                        definition.Charges + nextExtra, definition.CooldownTicks(delta, nextCooldown));
                _serverDashConfigured = true;
                _serverDashCooldownPercent = nextCooldown;
                _serverExtraDashCharges = nextExtra;
                _movePercent = nextMove;
                _dashCooldownPercent = nextCooldown;
                _extraDashCharges = nextExtra;
                _knockbackVelocity = KnockbackGate.Strongest(_knockbackVelocity, _pendingKnockback);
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

            float moveSpeed = settings.MoveSpeed * _movePercent / 100f;
            int dashCharges = definition.Charges + _extraDashCharges;
            uint dashCooldown = definition.CooldownTicks(delta, _dashCooldownPercent);
            bool controlLocked = _lockTicksRemaining > 0;
            if (controlLocked)
            {
                data.Dodge = false;
                data.Jump = false;
                _air.JumpBufferTicks = 0;
                // Direction is reconciled, so a short lock cannot let the old dodge resume on replay.
                _dash.Cancel();
            }

            // Default input still advances simulation time; untrusted input ticks cannot
            // skip dash movement or recharge. Only created input supplies a new press.
            _dash.BeginTick(data.Dodge && state.ContainsCreated(),
                (uint)Mathf.FloorToInt(0.15f / delta + 0.0001f));

            // Only server-owned simulation state decides charges; input carries a press, never a jump kind.
            // Use reconciled post-Move contact, not CharacterController's stale cache after teleporting.
            bool grounded = _grounded && _verticalVelocity <= 0f;
            int coyoteTicks = TickMath.SecondsToTicks(settings.CoyoteTime, delta);
            int bufferTicks = TickMath.SecondsToTicks(settings.JumpBufferTime, delta);
            bool takingOff = grounded;
            bool dodgeActive = !controlLocked && _dash.RemainingTicks > 0;
            _air = AirMoveRules.Tick(_air, grounded, data.Jump, coyoteTicks, bufferTicks,
                out JumpKind jump, allowJump: !controlLocked && !dodgeActive);
            if (jump != JumpKind.None)
            {
                _dash.ClearBuffer();
                _verticalVelocity = AirMoveRules.LaunchVelocity(
                    jump == JumpKind.Ground ? settings.JumpHeight : settings.DoubleJumpHeight, settings.Gravity, delta);
                grounded = false;
                if (liveOwnerTick) LocalJumpStarted?.Invoke(jump);
            }

            Vector3 planar = controlLocked ? Vector3.zero :
                MovementMath.PlanarVelocity(data.Move, data.CameraYaw, moveSpeed);
            // A jump and a new dodge on the same tick favor the jump, so its launch is not erased.
            bool canStart = !controlLocked && jump == JumpKind.None &&
                AirMoveRules.CanAirDodge(_air, grounded) && _dash.CanStart(dashCharges, dashCooldown);
            uint tolerance = (uint)TickMath.SecondsToTicks(ServerDashToleranceSeconds, delta);
            // Check at the actual buffered start, on our own clock; never mutate this gate on replay.
            if (canStart && liveServerTick)
                canStart = _serverDashClock.Available(TimeManager.LocalTick,
                    dashCharges, dashCooldown, tolerance) > 0;
            bool dodgeStarted = canStart && _dash.TryStart(
                planar.sqrMagnitude > 0f ? planar : transform.forward, definition, delta, dashCharges, dashCooldown);
            if (dodgeStarted)
            {
                _knockbackVelocity = Vector3.zero;
                _air = AirMoveRules.ConsumeAirDodge(_air, grounded);
                _airDodgeActive = !grounded;
                if (liveServerTick)
                    _serverDashClock.TrySpend(TimeManager.LocalTick, dashCharges, dashCooldown, tolerance);
            }

            dodgeActive = !controlLocked && _dash.RemainingTicks > 0;
            if (!dodgeActive && _airDodgeActive)
            {
                _airDodgeActive = false;
                // An ended air dodge keeps its heading at normal speed; a lock zeroes velocity below anyway.
                if (!grounded && !controlLocked)
                {
                    AirMoveRules.AirDodgeExitVelocity(_dash.Direction.x, _dash.Direction.z,
                        moveSpeed * _slowMultiplier, out float exitX, out float exitZ);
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

            // Refresh at the exit tick too: a slow may have expired on the last dodge tick.
            if (!controlLocked && !dodgeActive && takingOff && _dash.ExitPending)
                _horizontalVelocity = _dash.Direction * (moveSpeed * _slowMultiplier);

            Vector3 desired = planar * _slowMultiplier;
            if (controlLocked)
                _horizontalVelocity = Vector3.zero;
            else if (grounded && dodgeActive)
                // Store the walk-speed exit heading throughout a ground dodge, including its last tick.
                _horizontalVelocity = _dash.Direction * (moveSpeed * _slowMultiplier);
            else if (grounded)
                _horizontalVelocity = MovementMath.GroundVelocity(_horizontalVelocity, desired,
                    moveSpeed, settings.AccelerationSeconds, settings.StopSeconds, delta);
            else if (!dodgeActive)
            {
                AirMoveRules.SteerHorizontal(_horizontalVelocity.x, _horizontalVelocity.z,
                    desired.x, desired.z, moveSpeed * _slowMultiplier, settings.AirControl,
                    delta, takingOff, out float nextX, out float nextZ);
                _horizontalVelocity = new Vector3(nextX, 0f, nextZ);
            }
            Vector3 horizontal = dodgeActive
                ? _dash.Velocity(definition, planar, delta)
                : _horizontalVelocity;
            if (!controlLocked)
            {
                Vector3 facing = dodgeActive ? _dash.Direction : planar;
                float targetYaw = transform.eulerAngles.y;
                if (!dodgeActive && _castFacingTicksRemaining > 0)
                    targetYaw = _castFacingYaw;
                else if (facing.sqrMagnitude > 0f)
                    targetYaw = Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg;
                float turnSpeed = dodgeActive ? settings.DodgeTurnDegreesPerSecond : settings.TurnDegreesPerSecond;
                transform.rotation = Quaternion.Euler(0f,
                    MovementMath.TurnYaw(transform.eulerAngles.y, targetYaw, turnSpeed, delta), 0f);
            }

            // Knockback affects movement, never facing. This tick uses the velocity before decay.
            horizontal += _knockbackVelocity;
            _knockbackVelocity = KnockbackMath.Decay(_knockbackVelocity, settings.KnockbackDeceleration, delta);

            if (dodgeActive && (_airDodgeActive || definition.Kind == DashKind.Blink))
                _verticalVelocity = 0f;
            else if (grounded && _verticalVelocity < 0f)
                _verticalVelocity = GroundedStickVelocity;
            else
                _verticalVelocity = Mathf.Max(_verticalVelocity + settings.Gravity * delta, MaxFallSpeed);

            Vector3 velocity = horizontal;
            velocity.y = _verticalVelocity;
            Vector3 positionBeforeMove = transform.position;
            CollisionFlags collisions;
            if (dodgeActive && definition.Kind == DashKind.Blink)
            {
                Vector3 destination = BlinkDestination(positionBeforeMove, _dash.Direction, definition.Distance);
                _controller.enabled = false;
                transform.position = destination;
                _controller.enabled = true;
                // Press onto the floor, or the controller reports no ground contact for this tick.
                collisions = _controller.Move(grounded ? Vector3.up * (GroundedStickVelocity * delta) : Vector3.zero);
            }
            else collisions = _controller.Move(velocity * delta);
            bool completed = _dash.FinishTick();
            if (dodgeStarted && liveOwnerTick)
                _playerDash.LocalStarted(kit, positionBeforeMove, transform.position);
            if (liveServerTick)
                _playerDash.ServerStep(definition, kit, positionBeforeMove, transform.position,
                    dodgeStarted, dodgeActive, completed);
            _grounded = _controller.isGrounded;
            // Includes a blink or the last dash tick leaving a ledge: there may be no
            // active dash on the next tick to notice this transition.
            if (dodgeActive && !_grounded && !_airDodgeActive)
            {
                _air = AirMoveRules.ConsumeAirDodge(_air, false);
                _airDodgeActive = true;
            }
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
                    _dash.ClearBuffer();
                    _verticalVelocity = AirMoveRules.LaunchVelocity(
                        landingJump == JumpKind.Ground ? settings.JumpHeight : settings.DoubleJumpHeight,
                        settings.Gravity, delta);
                    if (liveOwnerTick) LocalJumpStarted?.Invoke(landingJump);
                }
            }

            // Count the tick just simulated, including replays; one remaining tick still applies.
            if (_castFacingTicksRemaining > 0)
                _castFacingTicksRemaining--;
            if (_lockTicksRemaining > 0)
                _lockTicksRemaining--;
            if (_slowTicksRemaining > 0)
                _slowTicksRemaining--;
            if (_slowTicksRemaining == 0)
                _slowMultiplier = 1f;
        }

        // All blink queries reuse fixed buffers. Saturation stops movement, rather than
        // trusting a truncated set which may omit the nearest wall.
        private Vector3 BlinkDestination(Vector3 from, Vector3 direction, float distance)
        {
            _blinkProbe.center = _controller.center;
            _blinkProbe.height = _controller.height;
            _blinkProbe.radius = _controller.radius;
            float travel = BlinkSweep(from, direction, distance);
            Vector3 destination = from + direction * travel;
            float step = _controller.stepOffset;
            if (_grounded && travel < distance && step > 0f &&
                BlinkSweep(from, Vector3.up, step) >= step)
            {
                Vector3 raised = from + Vector3.up * step;
                float raisedTravel = BlinkSweep(raised, direction, distance);
                if (raisedTravel > travel)
                {
                    Vector3 above = raised + direction * raisedTravel;
                    float down = BlinkSweep(above, Vector3.down, step);
                    Vector3 stepped = above + Vector3.down * down;
                    if (BlinkClear(stepped)) destination = stepped;
                }
            }
            // A cast can miss starting overlaps and geometry at the destination.
            // Back off along the safe segment; never search beyond an obstructing wall.
            if (BlinkClear(destination)) return destination;
            float low = 0f, high = travel;
            for (int i = 0; i < 12; i++)
            {
                float mid = (low + high) * 0.5f;
                if (BlinkClear(from + direction * mid)) low = mid;
                else high = mid;
            }
            Vector3 backedOff = from + direction * low;
            return BlinkClear(backedOff) ? backedOff : from;
        }

        private void BlinkCapsule(Vector3 position, out Vector3 bottom, out Vector3 top, out float radius)
        {
            Vector3 scale = transform.lossyScale;
            radius = _controller.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float half = Mathf.Max(radius, _controller.height * Mathf.Abs(scale.y) * 0.5f);
            Vector3 center = position + transform.TransformVector(_controller.center);
            bottom = center - Vector3.up * (half - radius);
            top = center + Vector3.up * (half - radius);
        }

        private bool BlinkOwn(Collider collider) => collider == _controller ||
            collider.transform == transform || collider.transform.IsChildOf(transform);

        private float BlinkSweep(Vector3 from, Vector3 direction, float distance)
        {
            BlinkCapsule(from, out var bottom, out var top, out float radius);
            int count = Physics.CapsuleCastNonAlloc(bottom, top, radius, direction,
                _blinkHits, distance + _controller.skinWidth, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (count == _blinkHits.Length) return 0f;
            float nearest = distance;
            for (int i = 0; i < count; i++)
            {
                var hit = _blinkHits[i];
                if (BlinkOwn(hit.collider)) continue;
                if (hit.distance <= 0f)
                {
                    // Unity returns zero normal for initial overlaps. Probe just ahead
                    // and use the actual separation direction, including at corners.
                    if (Physics.ComputePenetration(_blinkProbe, from + direction * 0.002f, transform.rotation,
                        hit.collider, hit.collider.transform.position, hit.collider.transform.rotation,
                        out Vector3 separation, out float depth) && depth > 0.0001f &&
                        Vector3.Dot(separation, direction) < -0.0001f) return 0f;
                    continue; // Moving away from, or parallel to, this contact.
                }
                nearest = Mathf.Min(nearest, Mathf.Max(0f, hit.distance - _controller.skinWidth));
            }
            return nearest;
        }

        private bool BlinkClear(Vector3 position)
        {
            BlinkCapsule(position, out var bottom, out var top, out float radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius, _blinkOverlaps,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (count == _blinkOverlaps.Length) return false;
            for (int i = 0; i < count; i++)
            {
                var collider = _blinkOverlaps[i];
                if (BlinkOwn(collider)) continue;
                if (Physics.ComputePenetration(_blinkProbe, position, transform.rotation,
                    collider, collider.transform.position, collider.transform.rotation, out _, out float depth) &&
                    depth > 0.001f) return false;
            }
            return true;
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
                data.CastFacing = 0;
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
            _castFacingYaw = data.CastFacingYaw;
            _castFacingTicksRemaining = data.CastFacingTicksRemaining;
            _horizontalVelocity = data.HorizontalVelocity;
            _air = data.AirState;
            _grounded = data.Grounded;
            _airDodgeActive = data.AirDodgeActive;
            _knockbackVelocity = data.KnockbackVelocity;
            _lockTicksRemaining = data.LockTicksRemaining;
            _slowTicksRemaining = data.SlowTicksRemaining;
            _slowMultiplier = _slowTicksRemaining > 0 ? data.SlowMultiplier : 1f;
            _dash = data.Dash;
            _dashKit = data.DashKit;
            _dashConfigured = data.DashConfigured;
            _movePercent = data.MovePercent;
            _dashCooldownPercent = data.DashCooldownPercent;
            _extraDashCharges = data.ExtraDashCharges;
        }
    }
}
