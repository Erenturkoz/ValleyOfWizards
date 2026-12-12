using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>Allocation-free motion curves for potions and crates.</summary>
    public static class PickupMotion
    {
        public const float PopSeconds = 0.25f;
        public const float PopFrom = 0.4f;

        public static float Bob(float time, float phase, float amplitude, float speed) =>
            Mathf.Sin(time * speed + phase) * amplitude;

        /// <summary>Scale 'from' at age 0 easing out to 1 at <paramref name="duration"/>.</summary>
        public static float Pop(float age, float duration, float from)
        {
            if (duration <= 0f || age >= duration) return 1f;
            if (age <= 0f) return from;
            float t = age / duration;
            return Mathf.Lerp(from, 1f, 1f - (1f - t) * (1f - t));
        }
    }
}
