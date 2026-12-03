using System;

namespace BuyucuArena.Combat
{
    /// <summary>Remaining lives, reporting elimination only when the final stock is lost.</summary>
    public sealed class StockCounter
    {
        public int Remaining { get; private set; }
        public bool IsEliminated => Remaining == 0;

        public StockCounter(int stocks)
        {
            Remaining = Math.Max(0, stocks);
        }

        public bool LoseStock()
        {
            if (IsEliminated)
                return false;

            Remaining--;
            return IsEliminated;
        }
    }
}
