using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>
    /// Derives cosmetic motion from rendered positions: smoothed planar and vertical speed plus
    /// one-shot "double jump" and "dodge" moments. Every client feeds it the same smoothed
    /// graphics position, so any player animates alike without extra network state.
    /// The caller sets <see cref="Grounded"/> (e.g. from a ground probe) before each
    /// <see cref="Push"/>. Allocation-free.
    /// </summary>
    public sealed class CharacterMotionSampler
    {
        public const float DodgeSpeedFactor = 1.8f;
        public const float DodgeRearmFactor = 1.2f;
        public const float DodgeConfirmSeconds = 0.03f;
        public const float DoubleJumpMinAirSeconds = 0.12f;
        public const float DoubleJumpRise = 2f;
        public const float DoubleJumpMinUpSpeed = 1f;
        public const float DoubleJumpWindowSeconds = 0.15f;
        public const float TeleportSpeed = 60f;

        private const int HistorySize = 32;

        private readonly float _moveSpeed;
        private readonly float _smoothingSeconds;
        private readonly float[] _historyTime = new float[HistorySize];
        private readonly float[] _historyVertical = new float[HistorySize];
        private int _historyStart;
        private int _historyCount;

        private Vector3 _lastPosition;
        private float _lastTime;
        private bool _hasSample;
        private bool _hasVelocity;
        private bool _grounded = true;
        private float _airSeconds;
        private float _fastSeconds;
        private bool _doubleJumpArmed = true;
        private bool _dodgeArmed = true;
        private bool _doubleJumpPending;
        private bool _dodgePending;

        public CharacterMotionSampler(float moveSpeed, float smoothingSeconds = 0.08f)
        {
            _moveSpeed = Mathf.Max(0.01f, moveSpeed);
            _smoothingSeconds = Mathf.Max(0f, smoothingSeconds);
        }

        public float PlanarSpeed { get; private set; }
        public float VerticalSpeed { get; private set; }

        public bool Grounded
        {
            get => _grounded;
            set
            {
                _grounded = value;
                if (!value) return;
                _airSeconds = 0f;
                _doubleJumpArmed = true;
            }
        }

        public void Push(Vector3 position, float time)
        {
            if (!_hasSample)
            {
                _lastPosition = position;
                _lastTime = time;
                _hasSample = true;
                return;
            }

            float dt = time - _lastTime;
            if (dt <= 1e-5f) return;

            Vector3 delta = position - _lastPosition;
            _lastPosition = position;
            _lastTime = time;

            float planar = new Vector2(delta.x, delta.z).magnitude / dt;
            float vertical = delta.y / dt;
            if (planar > TeleportSpeed || Mathf.Abs(vertical) > TeleportSpeed)
            {
                ResetMotion();
                return;
            }

            if (!_grounded) _airSeconds += dt;
            DetectDodge(planar, dt);
            DetectDoubleJump(vertical, time);
            Remember(time, vertical);

            if (!_hasVelocity)
            {
                PlanarSpeed = planar;
                VerticalSpeed = vertical;
                _hasVelocity = true;
                return;
            }
            float k = _smoothingSeconds <= 0f ? 1f : 1f - Mathf.Exp(-dt / _smoothingSeconds);
            PlanarSpeed = Mathf.Lerp(PlanarSpeed, planar, k);
            VerticalSpeed = Mathf.Lerp(VerticalSpeed, vertical, k);
        }

        public bool ConsumeDoubleJump()
        {
            bool pending = _doubleJumpPending;
            _doubleJumpPending = false;
            return pending;
        }

        public bool ConsumeDodge()
        {
            bool pending = _dodgePending;
            _dodgePending = false;
            return pending;
        }

        /// <summary>Forgets all samples and pending events (spawn, teleport).</summary>
        public void Reset()
        {
            _hasSample = false;
            ResetMotion();
            _grounded = true;
            _airSeconds = 0f;
            _doubleJumpArmed = true;
            _doubleJumpPending = false;
            _dodgePending = false;
        }

        private void ResetMotion()
        {
            _hasVelocity = false;
            PlanarSpeed = 0f;
            VerticalSpeed = 0f;
            _fastSeconds = 0f;
            _dodgeArmed = true;
            _historyCount = 0;
            _historyStart = 0;
        }

        private void DetectDodge(float planar, float dt)
        {
            if (planar < _moveSpeed * DodgeRearmFactor)
            {
                _dodgeArmed = true;
                _fastSeconds = 0f;
                return;
            }
            if (planar < _moveSpeed * DodgeSpeedFactor)
            {
                _fastSeconds = 0f;
                return;
            }
            _fastSeconds += dt;
            if (_dodgeArmed && _fastSeconds >= DodgeConfirmSeconds)
            {
                _dodgePending = true;
                _dodgeArmed = false;
            }
        }

        private void DetectDoubleJump(float vertical, float time)
        {
            if (_grounded || !_doubleJumpArmed || _airSeconds < DoubleJumpMinAirSeconds) return;
            if (vertical < DoubleJumpMinUpSpeed || !TryRecentMinimum(time, out float lowest)) return;
            if (vertical - lowest < DoubleJumpRise) return;
            _doubleJumpPending = true;
            _doubleJumpArmed = false;
        }

        private bool TryRecentMinimum(float time, out float lowest)
        {
            lowest = float.PositiveInfinity;
            bool any = false;
            for (int i = 0; i < _historyCount; i++)
            {
                int index = (_historyStart + i) % HistorySize;
                if (time - _historyTime[index] > DoubleJumpWindowSeconds) continue;
                lowest = Mathf.Min(lowest, _historyVertical[index]);
                any = true;
            }
            return any;
        }

        private void Remember(float time, float vertical)
        {
            int index;
            if (_historyCount < HistorySize)
            {
                index = (_historyStart + _historyCount) % HistorySize;
                _historyCount++;
            }
            else
            {
                index = _historyStart;
                _historyStart = (_historyStart + 1) % HistorySize;
            }
            _historyTime[index] = time;
            _historyVertical[index] = vertical;
        }
    }
}
