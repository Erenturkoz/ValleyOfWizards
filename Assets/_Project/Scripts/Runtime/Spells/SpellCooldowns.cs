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

        public SpellCooldowns(float[] cooldownSeconds, float tickDelta, uint toleranceTicks)
        {
            _minimumGapTicks = new uint[cooldownSeconds.Length];
            _lastCastTicks = new uint[cooldownSeconds.Length];
            _hasCast = new bool[cooldownSeconds.Length];

            for (int slot = 0; slot < cooldownSeconds.Length; slot++)
            {
                uint cooldownTicks = (uint)Mathf.Max(0, TickMath.SecondsToTicks(cooldownSeconds[slot], tickDelta));
                _minimumGapTicks[slot] = cooldownTicks > toleranceTicks ? cooldownTicks - toleranceTicks : 0u;
            }
        }

        public bool CanCast(int slot, uint tick) =>
            IsValidSlot(slot) && (!_hasCast[slot] || tick - _lastCastTicks[slot] >= _minimumGapTicks[slot]);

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
