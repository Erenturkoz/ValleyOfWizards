using BuyucuArena.Common;
using UnityEngine;

namespace BuyucuArena.Combat
{
    /// <summary>Server-clock limits shared by players and training dummies.</summary>
    public sealed class KnockbackGate
    {
        public const float MaxSpeed = 13f;
        public const float StrongSpeed = 8f;
        public const float ReducedSeconds = 1.5f;
        public const float ReducedMultiplier = 0.5f;

        private readonly uint _reducedTicks;
        private bool _hasStrongThrow;
        private uint _strongTick;
        private bool _hasFilterTick;
        private uint _filterTick;
        private bool _reduceThisTick;

        public KnockbackGate(float tickDelta)
        {
            _reducedTicks = (uint)Mathf.Max(1, TickMath.SecondsToTicks(ReducedSeconds, tickDelta));
        }

        public Vector3 Filter(Vector3 impulse, uint tick)
        {
            impulse.y = 0f;
            if (!float.IsFinite(impulse.x) || !float.IsFinite(impulse.z)) return Vector3.zero;
            if (!_hasFilterTick || _filterTick != tick)
            {
                // All hits this tick use the window as it stood before the first hit.
                _reduceThisTick = _hasStrongThrow && unchecked(tick - _strongTick) < _reducedTicks;
                _filterTick = tick;
                _hasFilterTick = true;
            }
            if (_reduceThisTick)
                impulse *= ReducedMultiplier;
            impulse = Vector3.ClampMagnitude(impulse, MaxSpeed);
            if (impulse.sqrMagnitude + 0.001f >= StrongSpeed * StrongSpeed)
            {
                _hasStrongThrow = true;
                _strongTick = tick;
            }
            return impulse;
        }

        // Equal strengths retain the existing throw, avoiding direction jitter on ties.
        public static Vector3 Strongest(Vector3 a, Vector3 b) => a.sqrMagnitude >= b.sqrMagnitude ? a : b;

        public void Reset()
        {
            _hasStrongThrow = false;
            _strongTick = 0;
            _hasFilterTick = false;
            _filterTick = 0;
            _reduceThisTick = false;
        }
    }
}
