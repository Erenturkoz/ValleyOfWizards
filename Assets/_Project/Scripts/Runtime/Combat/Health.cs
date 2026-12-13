using System;

namespace BuyucuArena.Combat
{
    /// <summary>The outcome of a single damage attempt.</summary>
    public enum DamageResult
    {
        Ignored,
        Damaged,
        Killed
    }

    /// <summary>Health and tick-based invulnerability for a combatant.</summary>
    public sealed class Health
    {
        private uint _invulnerableUntilTick;

        public int Current { get; private set; }
        public int Max { get; private set; }
        public bool IsDead => Current == 0;

        public Health(int max)
        {
            Max = Math.Max(0, max);
            Current = Max;
        }

        public DamageResult ApplyDamage(int amount, uint tick)
        {
            if (amount <= 0 || IsDead || IsInvulnerable(tick))
                return DamageResult.Ignored;

            Current = Math.Max(0, Current - amount);
            return IsDead ? DamageResult.Killed : DamageResult.Damaged;
        }

        public int Heal(int amount)
        {
            if (amount <= 0 || IsDead) return 0;
            int gained = Math.Min(amount, Max - Current);
            Current += gained;
            return gained;
        }

        public void SetMax(int newMax)
        {
            if (IsDead) return;
            newMax = Math.Max(1, newMax);
            Current = newMax > Max ? Current + (newMax - Max) : Math.Max(1, Math.Min(Current, newMax));
            Max = newMax;
        }

        public void SetInvulnerableUntil(uint tick) => _invulnerableUntilTick = tick;

        public void SetMaxWithoutHealing(int newMax)
        {
            Max = Math.Max(1, newMax);
            Current = Math.Min(Current, Max);
        }

        public bool IsInvulnerable(uint tick) => tick < _invulnerableUntilTick;
    }
}
