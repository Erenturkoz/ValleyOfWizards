namespace BuyucuArena.Player
{
    /// <summary>Local input decision only; never advances gameplay or cooldowns.</summary>
    public sealed class GroundAimHold
    {
        public const double PreviewDelay = 0.15;
        public bool IsHolding { get; private set; }
        private double _pressedAt;

        public bool Press(bool groundArea, double now)
        {
            Cancel();
            if (!groundArea) return true;
            IsHolding = true;
            _pressedAt = now;
            return false;
        }

        public bool PreviewVisible(double now)
        {
            return IsHolding && now - _pressedAt >= PreviewDelay;
        }

        public bool Release()
        {
            bool cast = IsHolding;
            Cancel();
            return cast;
        }

        public void Cancel()
        {
            IsHolding = false;
        }
    }
}
