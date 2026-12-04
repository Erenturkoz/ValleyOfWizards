using BuyucuArena.Common;
using UnityEngine;

namespace BuyucuArena.Spells
{
    /// <summary>Independent spell cooldowns measured in ticks with network jitter tolerance.</summary>
    public sealed class SpellCooldowns
    {
        private readonly uint[] _minimumGapTicks;
        private readonly uint[] _lastCastTicks;
        private readonly bool[] _hasCast;
        private uint _lockedUntilTick;
        private bool _hasLock;
        private readonly float _tickDelta;
        private readonly uint _toleranceTicks;

        public SpellCooldowns(float[] cooldownSeconds, float tickDelta, uint toleranceTicks)
        {
            _tickDelta = tickDelta;
            _toleranceTicks = toleranceTicks;
            _minimumGapTicks = new uint[cooldownSeconds.Length];
            _lastCastTicks = new uint[cooldownSeconds.Length];
            _hasCast = new bool[cooldownSeconds.Length];

            for (int slot = 0; slot < cooldownSeconds.Length; slot++)
                SetCooldown(slot, cooldownSeconds[slot]);
        }

        /// <summary>Changes the interval without resetting cast history or the shared lock.</summary>
        public void SetCooldown(int slot, float seconds)
        {
            if (!IsValidSlot(slot)) return;
            uint ticks = (uint)Mathf.Max(0, TickMath.SecondsToTicks(seconds, _tickDelta));
            _minimumGapTicks[slot] = ticks > _toleranceTicks ? ticks - _toleranceTicks : 0u;
        }

        public bool CanCast(int slot, uint tick) =>
            IsValidSlot(slot) && (!_hasLock || unchecked((int)(tick - _lockedUntilTick)) >= 0) &&
            (!_hasCast[slot] || tick - _lastCastTicks[slot] >= _minimumGapTicks[slot]);

        /// <summary>Extends the shared lock without replacing any slot's own cooldown.</summary>
        public void LockAll(uint untilTick)
        {
            if (!_hasLock || unchecked((int)(untilTick - _lockedUntilTick)) > 0)
                _lockedUntilTick = untilTick;
            _hasLock = true;
        }

        public void Record(int slot, uint tick)
        {
            if (!IsValidSlot(slot))
                return;

            _lastCastTicks[slot] = tick;
            _hasCast[slot] = true;
        }

        private bool IsValidSlot(int slot) => slot >= 0 && slot < _minimumGapTicks.Length;
    }
}
