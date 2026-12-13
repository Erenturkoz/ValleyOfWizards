using System;
using BuyucuArena.Combat;
using BuyucuArena.Networking;
using BuyucuArena.Movement;
using BuyucuArena.Player;
using FishNet.Object;
using UnityEngine;

namespace BuyucuArena.Training
{
    /// <summary>Pure timing/path rules. Only actual health loss restarts the heal deadline.</summary>
    public sealed class DummyCycle
    {
        private double _healAt = double.PositiveInfinity;
        private double _phase = 3d;
        public float StrafeOffset => (float)(3d - Math.Abs(_phase - 6d));
        public void RecordDamage(double now) => _healAt = now + 4d;
        public bool ConsumeHeal(double now)
        {
            if (now < _healAt) return false;
            _healAt = double.PositiveInfinity;
            return true;
        }
        public void AdvanceStrafe(float seconds) => _phase = (_phase + Math.Max(0d, seconds) * 3d) % 12d;
    }

    /// <summary>Server-only body simulation; NetworkTransform sends positions to observers.</summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerCombat), typeof(PlayerStatus))]
    public sealed class TrainingDummy : NetworkBehaviour
    {
        public const int MaximumHealth = 150;
        [SerializeField] private MovementSettings movementSettings;
        private DummySpawner _spawner;
        private PlayerCombat _combat;
        private PlayerStatus _status;
        private CharacterController _body;
        private DummyAppearance _appearance;
        private DummyCycle _cycle;
        private KnockbackGate _knockbackGate;
        private Vector3 _origin, _axis, _knockback;
        private float _verticalVelocity;
        private bool _strafes;

        public bool GrantsXp => _spawner != null && _spawner.GrantsXp;

        // No [Server]: FishNet has not attached a NetworkManager before Spawn.
        public void PrepareServerSpawn(DummySpawner spawner, PlayerSpawner players, Transform anchor, bool strafes)
        {
            _spawner = spawner;
            _origin = anchor.position;
            _axis = anchor.right;
            _strafes = strafes;
            GetComponent<PlayerCombat>().PrepareServerSpawn(players, 0, MaximumHealth);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            _combat = GetComponent<PlayerCombat>();
            _status = GetComponent<PlayerStatus>();
            _body = GetComponent<CharacterController>();
            _appearance = GetComponent<DummyAppearance>();
            _cycle = new DummyCycle();
            _knockbackGate = new KnockbackGate((float)TimeManager.TickDelta);
            _knockback = Vector3.zero;
            _verticalVelocity = 0f;
            TimeManager.OnTick += OnServerTick;
        }

        public override void OnStopServer()
        {
            if (TimeManager != null) TimeManager.OnTick -= OnServerTick;
            base.OnStopServer();
        }

        // Use the shared tick clock, independent of whether SpellWorld ticked before this body.
        internal void RecordDamage() => _cycle.RecordDamage(TimeManager.LocalTick * TimeManager.TickDelta);

        internal void ApplyKnockback(Vector3 impulse)
        {
            if (!IsServerStarted || !float.IsFinite(impulse.x) || !float.IsFinite(impulse.z)) return;
            _knockback = KnockbackGate.Strongest(_knockback, _knockbackGate.Filter(impulse, TimeManager.LocalTick));
        }

        internal void ResetAfterKill()
        {
            if (_appearance != null) _appearance.ServerPlayKilled(transform.position);
            _combat.ServerResetDummyHealth();
            _status.ServerResetDummyStatuses();
            _knockbackGate.Reset();
            _knockback = Vector3.zero;
            _verticalVelocity = 0f;
            _body.enabled = false;
            transform.position = _origin;
            _body.enabled = true;
        }

        private void OnServerTick()
        {
            if (!IsServerStarted) return;
            if (_cycle.ConsumeHeal(TimeManager.LocalTick * TimeManager.TickDelta))
                _combat.ServerResetDummyHealth();
            if (movementSettings == null) return;
            float delta = (float)TimeManager.TickDelta;
            Vector3 motion = Vector3.zero;
            if (!_status.IsControlLocked && (_strafes || _knockback.sqrMagnitude <= 0.0001f))
            {
                float step = delta * _status.ServerMoveMultiplier;
                if (_strafes) _cycle.AdvanceStrafe(step);
                Vector3 target = _strafes ? _origin + _axis * _cycle.StrafeOffset : _origin;
                target.y = transform.position.y;
                motion = Vector3.ClampMagnitude(target - transform.position, 3f * step);
            }
            // Locks stop voluntary movement, but impulses still move a frozen target, like a player.
            motion += _knockback * delta;
            _knockback = KnockbackMath.Decay(_knockback, movementSettings.KnockbackDeceleration, delta);
            if (_body.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += movementSettings.Gravity * delta;
            motion.y = _verticalVelocity * delta;
            _body.Move(motion);
        }
    }
}
