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
        public const int DodgeConfirmSamples = 2;
        public const float DodgeConfirmDistance = 0.5f;
        public const float DoubleJumpMinAirSeconds = 0.04f;
        public const float DoubleJumpImpulse = 1.2f;
        public const float DoubleJumpMinUpSpeed = 1f;
        public const float DoubleJumpWindowSeconds = 0.06f;
        public const float TeleportSpeed = 60f;

        private const int HistorySize = 32;

        private readonly float _moveSpeed;
        private readonly float _gravity;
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
        private int _fastSamples;
        private float _fastDistance;
        private bool _doubleJumpArmed = true;
        private bool _dodgeArmed = true;
        private bool _doubleJumpPending;
        private bool _dodgePending;

        /// <param name="gravity">Vertical acceleration while airborne (negative), as in MovementSettings.</param>
        public CharacterMotionSampler(float moveSpeed, float smoothingSeconds = 0.08f, float gravity = -20f)
        {
            _moveSpeed = Mathf.Max(0.01f, moveSpeed);
            _gravity = Mathf.Min(0f, gravity);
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
                ClearHistory();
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
            if (!_grounded) Remember(time, vertical);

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
            _fastSamples = 0;
            _fastDistance = 0f;
            _dodgeArmed = true;
            ClearHistory();
        }

        private void ClearHistory()
        {
            _historyCount = 0;
            _historyStart = 0;
        }

        private void DetectDodge(float planar, float dt)
        {
            if (planar < _moveSpeed * DodgeSpeedFactor)
            {
                _fastSamples = 0;
                _fastDistance = 0f;
                if (planar < _moveSpeed * DodgeRearmFactor) _dodgeArmed = true;
                return;
            }
            // Frame-rate independent: two fast samples in a row, or one long one covering real distance.
            _fastSamples++;
            _fastDistance += planar * dt;
            if (_dodgeArmed && (_fastSamples >= DodgeConfirmSamples || _fastDistance >= DodgeConfirmDistance))
            {
                _dodgePending = true;
                _dodgeArmed = false;
            }
        }

        /// <summary>
        /// An airborne character only loses vertical speed to gravity, so any upward jump in
        /// vertical speed beyond the gravity-expected value is an impulse. Comparing against a short
        /// window of airborne samples tolerates impulses the graphics smoother spreads over frames.
        /// </summary>
        private void DetectDoubleJump(float vertical, float time)
        {
            if (_grounded || !_doubleJumpArmed || _airSeconds < DoubleJumpMinAirSeconds) return;
            if (vertical < DoubleJumpMinUpSpeed || !TryOldestInWindow(time, out float oldTime, out float oldVertical)) return;
            float expected = oldVertical + _gravity * (time - oldTime);
            if (vertical - expected < DoubleJumpImpulse) return;
            _doubleJumpPending = true;
            _doubleJumpArmed = false;
        }

        private bool TryOldestInWindow(float time, out float oldTime, out float oldVertical)
        {
            oldTime = 0f;
            oldVertical = 0f;
            for (int i = 0; i < _historyCount; i++)
            {
                int index = (_historyStart + i) % HistorySize;
                if (time - _historyTime[index] > DoubleJumpWindowSeconds) continue;
                oldTime = _historyTime[index];
                oldVertical = _historyVertical[index];
                return true;
            }
            if (_historyCount == 0) return false;
            // Long frame: fall back to the latest airborne sample.
            int last = (_historyStart + _historyCount - 1) % HistorySize;
            oldTime = _historyTime[last];
            oldVertical = _historyVertical[last];
            return true;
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
