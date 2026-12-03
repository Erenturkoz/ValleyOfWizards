using UnityEngine;

namespace BuyucuArena.Common
{
    /// <summary>Shared conversion from seconds to deterministic simulation ticks.</summary>
    public static class TickMath
    {
        // The epsilon prevents float noise from rounding exact tick counts up by one.
        public static int SecondsToTicks(float seconds, float tickDelta) =>
            Mathf.CeilToInt(seconds / tickDelta - 1e-4f);
    }
}
