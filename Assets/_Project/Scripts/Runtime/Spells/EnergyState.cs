using System;

namespace BuyucuArena.Spells
{
    public sealed class EnergyState
    {
        public const float DefaultMax = 100f;
        public const float RegenPerSecond = 10f;
        public const float ServerTolerance = 1f;

        public float Current { get; private set; } = DefaultMax;
        public float Max => DefaultMax;

        public void Advance(float seconds)
        {
            if (!IsNonNegativeFinite(seconds)) return;
            // Use double so even a finite float.MaxValue duration safely saturates.
            Current = (float)Math.Min(Max, Current + (double)seconds * RegenPerSecond);
        }

        public bool CanSpend(float cost, float tolerance = 0f) =>
            IsNonNegativeFinite(cost) && IsNonNegativeFinite(tolerance) &&
            cost <= (double)Current + tolerance;

        public bool TrySpend(float cost, float tolerance = 0f)
        {
            if (!CanSpend(cost, tolerance)) return false;
            Current = Math.Max(0f, Current - cost);
            return true;
        }

        public float Add(float amount)
        {
            if (!IsNonNegativeFinite(amount)) return 0f;
            float previous = Current;
            Current = (float)Math.Min(Max, Current + (double)amount);
            return Current - previous;
        }

        public void Fill() => Current = Max;

        public void Restore(float current) => Current = float.IsNaN(current) || float.IsInfinity(current)
            ? 0f : Math.Max(0f, Math.Min(Max, current));

        private static bool IsNonNegativeFinite(float value) =>
            value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
