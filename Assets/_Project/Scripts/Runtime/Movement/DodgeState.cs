using BuyucuArena.Common;
using UnityEngine;

namespace BuyucuArena.Movement
{
    /// <summary>
    /// Tick-based dodge timing. Deterministic so the server and the predicting client
    /// reach the same result, and restorable from reconcile data.
    /// </summary>
    public sealed class DodgeState
    {
        /// <summary>StartTick value meaning "no dodge has happened".</summary>
        public const uint NoDodge = uint.MaxValue;

        private readonly uint _durationTicks;
        private readonly uint _cooldownTicks;
        private readonly float _durationSeconds;

        public uint StartTick { get; private set; } = NoDodge;
        public Vector3 Direction { get; private set; }

        public uint CooldownEndsAtTick => StartTick == NoDodge ? 0u : StartTick + _cooldownTicks;

        public DodgeState(float durationSeconds, float cooldownSeconds, float tickDelta)
        {
            _durationSeconds = durationSeconds;
            _durationTicks = (uint)Mathf.Max(1, TickMath.SecondsToTicks(durationSeconds, tickDelta));
            _cooldownTicks = (uint)Mathf.Max(0, TickMath.SecondsToTicks(cooldownSeconds, tickDelta));
        }

        public bool TryStart(Vector3 direction, uint tick)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-6f || tick < CooldownEndsAtTick)
                return false;

            StartTick = tick;
            Direction = direction.normalized;
            return true;
        }

        /// <summary>A cancelled dodge keeps its StartTick (cooldown stays spent) but has no direction.</summary>
        public bool IsActive(uint tick) =>
            StartTick != NoDodge && Direction != Vector3.zero && tick >= StartTick && tick < StartTick + _durationTicks;

        /// <summary>Stops a dodge in progress without refunding its cooldown.</summary>
        public void Cancel() => Direction = Vector3.zero;

        public Vector3 DodgeVelocity(uint tick, float distance) =>
            IsActive(tick) ? Direction * (distance / _durationSeconds) : Vector3.zero;

        public void Restore(uint startTick, Vector3 direction)
        {
            StartTick = startTick;
            Direction = startTick == NoDodge ? Vector3.zero : direction;
        }
    }
}
