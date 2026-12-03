using BuyucuArena.Combat;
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

            private uint _tick;

            public MoveData(Vector2 move, float cameraYaw, bool dodge)
            {
                Move = move;
                CameraYaw = cameraYaw;
                Dodge = dodge;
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
            public uint DodgeStartTick;
            public Vector3 DodgeDirection;
            public Vector3 KnockbackVelocity;

            private uint _tick;

            public ReconcileData(Vector3 position, float facingYaw, float verticalVelocity, uint dodgeStartTick, Vector3 dodgeDirection, Vector3 knockbackVelocity)
            {
                Position = position;
                FacingYaw = facingYaw;
                VerticalVelocity = verticalVelocity;
                DodgeStartTick = dodgeStartTick;
                DodgeDirection = dodgeDirection;
                KnockbackVelocity = knockbackVelocity;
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

        private CharacterController _controller;
        private PlayerInputReader _input;
        private DodgeState _dodge;
        private ServerDodgeGate _serverDodgeGate;
        private float _verticalVelocity;
        private Vector3 _knockbackVelocity;
        private Vector3 _pendingKnockback;
        private MoveData _lastTickedMoveData;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputReader>();
            SetTickCallbacks(TickCallback.Tick | TickCallback.PostTick);
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            _knockbackVelocity = Vector3.zero;
            _pendingKnockback = Vector3.zero;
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
            return new MoveData(_input.Move, _input.CameraYaw, _input.ConsumeDodgePressed());
        }

        public override void CreateReconcile()
        {
            var data = new ReconcileData(
                transform.position, transform.eulerAngles.y, _verticalVelocity, _dodge.StartTick, _dodge.Direction, _knockbackVelocity);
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

        [Replicate]
        private void Simulate(MoveData data, ReplicateState state = ReplicateState.Invalid, Channel channel = Channel.Unreliable)
        {
            data = PredictSpectatorInput(data, state);

            uint tick = data.GetTick();
            float delta = (float)TimeManager.TickDelta;

            // Consume once on a ticked server simulation (including host), never during replay.
            if (IsServerStarted && state.ContainsTicked() && !state.ContainsReplayed())
            {
                _knockbackVelocity += _pendingKnockback;
                _pendingKnockback = Vector3.zero;
            }

            // The tick in a remote client's data is client-supplied, so the server also checks
            // the cooldown against its own clock before trusting a dodge.
            bool serverChecksDodge = IsServerStarted && !IsOwner && state.ContainsTicked();
            if (data.Dodge && serverChecksDodge && !_serverDodgeGate.CanAccept(TimeManager.LocalTick))
                data.Dodge = false;

            Vector3 planar = MovementMath.PlanarVelocity(data.Move, data.CameraYaw, settings.MoveSpeed);
            bool dodgeStarted = data.Dodge && _dodge.TryStart(planar.sqrMagnitude > 0f ? planar : transform.forward, tick);
            if (dodgeStarted && serverChecksDodge)
                _serverDodgeGate.Record(TimeManager.LocalTick);

            Vector3 horizontal = _dodge.IsActive(tick) ? _dodge.DodgeVelocity(tick, settings.DodgeDistance) : planar;
            if (horizontal.sqrMagnitude > 0f)
                transform.rotation = Quaternion.LookRotation(horizontal);

            // Knockback affects movement, never facing. This tick uses the velocity before decay.
            horizontal += _knockbackVelocity;
            _knockbackVelocity = KnockbackMath.Decay(_knockbackVelocity, settings.KnockbackDeceleration, delta);

            if (_controller.isGrounded && _verticalVelocity < 0f)
                _verticalVelocity = GroundedStickVelocity;
            else
                _verticalVelocity = Mathf.Max(_verticalVelocity + settings.Gravity * delta, MaxFallSpeed);

            Vector3 velocity = horizontal;
            velocity.y = _verticalVelocity;
            _controller.Move(velocity * delta);
        }

        /// <summary>
        /// Other players' inputs arrive late. For one tick past the last known input,
        /// assume they keep moving the same way (but never assume a new dodge press).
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
            _controller.enabled = true;

            _verticalVelocity = data.VerticalVelocity;
            _knockbackVelocity = data.KnockbackVelocity;
            _dodge.Restore(data.DodgeStartTick, data.DodgeDirection);
        }
    }
}
