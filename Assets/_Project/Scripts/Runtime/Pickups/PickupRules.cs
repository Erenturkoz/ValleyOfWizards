using System;

namespace BuyucuArena.Pickups
{
    public enum PotionKind : byte { Health, Energy }

    /// <summary>Allocation-free timers. Elapsed unsigned ticks also work across tick wrap.</summary>
    public sealed class PickupRules
    {
        public const int PointCount = 9, CrateCount = 12;
        public const int HealthAmount = 40, EnergyAmount = 50;
        public const int SmallHealthAmount = 20, SmallEnergyAmount = 25;
        public const float CrateXp = 5f, DropChance = 0.20f;
        private readonly uint[] _pointTaken = new uint[PointCount];
        private readonly uint[] _crateBroken = new uint[CrateCount];
        private readonly uint[] _dropStarted = new uint[CrateCount];
        private readonly uint _healthTicks, _energyTicks, _crateTicks, _dropTicks;
        public int AvailableMask { get; private set; }
        public int IntactMask { get; private set; }
        public int DropMask { get; private set; }

        public PickupRules(double tickDelta)
        {
            if (!(tickDelta > 0d) || double.IsInfinity(tickDelta))
                throw new ArgumentOutOfRangeException(nameof(tickDelta));
            _healthTicks = Ticks(25d, tickDelta);
            _energyTicks = Ticks(15d, tickDelta);
            _crateTicks = Ticks(60d, tickDelta);
            _dropTicks = Ticks(10d, tickDelta);
            Reset();
        }

        private static uint Ticks(double seconds, double delta) =>
            checked((uint)Math.Ceiling(seconds / delta - 0.0001d));
        public static PotionKind PointKind(int index) => index < 4 ? PotionKind.Health : PotionKind.Energy;
        public static bool ShouldDrop(float roll) => roll >= 0f && roll < DropChance;
        public bool TakePoint(int index, uint tick)
        {
            if ((uint)index >= PointCount || (AvailableMask & (1 << index)) == 0) return false;
            AvailableMask &= ~(1 << index);
            _pointTaken[index] = tick;
            return true;
        }
        public bool BreakCrate(int index, uint tick)
        {
            if ((uint)index >= CrateCount || (IntactMask & (1 << index)) == 0) return false;
            IntactMask &= ~(1 << index);
            _crateBroken[index] = tick;
            return true;
        }
        public void AddDrop(int index, uint tick)
        {
            if ((uint)index >= CrateCount) return;
            DropMask |= 1 << index;
            _dropStarted[index] = tick;
        }
        public bool TakeDrop(int index)
        {
            if ((uint)index >= CrateCount || (DropMask & (1 << index)) == 0) return false;
            DropMask &= ~(1 << index);
            return true;
        }
        public void Tick(uint tick, int blockedCrates)
        {
            for (int i = 0; i < PointCount; i++)
                if ((AvailableMask & (1 << i)) == 0 && unchecked(tick - _pointTaken[i]) >=
                    (PointKind(i) == PotionKind.Health ? _healthTicks : _energyTicks))
                    AvailableMask |= 1 << i;
            for (int i = 0; i < CrateCount; i++)
            {
                int bit = 1 << i;
                if ((IntactMask & bit) == 0 && (blockedCrates & bit) == 0 &&
                    unchecked(tick - _crateBroken[i]) >= _crateTicks) IntactMask |= bit;
                if ((DropMask & bit) != 0 && unchecked(tick - _dropStarted[i]) >= _dropTicks)
                    DropMask &= ~bit;
            }
        }
        public void Reset()
        {
            AvailableMask = (1 << PointCount) - 1;
            IntactMask = (1 << CrateCount) - 1;
            DropMask = 0;
            Array.Clear(_pointTaken, 0, _pointTaken.Length);
            Array.Clear(_crateBroken, 0, _crateBroken.Length);
            Array.Clear(_dropStarted, 0, _dropStarted.Length);
        }
    }
}
