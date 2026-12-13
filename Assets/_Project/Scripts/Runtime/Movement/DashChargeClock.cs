using System;

namespace BuyucuArena.Movement
{
    // Public mutable fields are also the FishNet reconcile wire format.
    // All compared intervals must be less than half the uint range.
    public struct DashChargeClock
    {
        public uint FullAtTick;
        public bool HasSpent;

        public int Available(uint tick, int charges, uint cooldownTicks, uint toleranceTicks = 0)
        {
            if (charges <= 0) return 0;
            if (!HasSpent || cooldownTicks == 0) return charges;
            long remaining = (long)unchecked((int)(FullAtTick - tick)) - toleranceTicks;
            if (remaining <= 0) return charges;
            long missing = (remaining + cooldownTicks - 1) / cooldownTicks;
            return (int)Math.Max(0L, charges - missing);
        }

        public bool TrySpend(uint tick, int charges, uint cooldownTicks, uint toleranceTicks = 0)
        {
            if (Available(tick, charges, cooldownTicks, toleranceTicks) == 0) return false;
            // Keep outstanding debt: tolerance is borrowed once, never granted per use.
            uint start = HasSpent && unchecked((int)(FullAtTick - tick)) > 0 ? FullAtTick : tick;
            FullAtTick = unchecked(start + cooldownTicks);
            HasSpent = true;
            return true;
        }

        public uint NextChargeTicks(uint tick, int charges, uint cooldownTicks)
        {
            int available = Available(tick, charges, cooldownTicks);
            if (available >= charges || cooldownTicks == 0) return 0;
            long remaining = unchecked((int)(FullAtTick - tick));
            return (uint)Math.Max(0L, remaining - (long)(charges - available - 1) * cooldownTicks);
        }

        public float NextChargeFraction(uint tick, int charges, uint cooldownTicks) =>
            cooldownTicks == 0 ? 1f : 1f - Math.Min(1f, NextChargeTicks(tick, charges, cooldownTicks) / (float)cooldownTicks);
    }
}
