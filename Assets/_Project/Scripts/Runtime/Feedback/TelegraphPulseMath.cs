using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>Brightness curve of a ground warning: calm at first, flashing faster just before it detonates.</summary>
    public static class TelegraphPulseMath
    {
        public const float WarnStart = 0.45f;
        public const float PeakBoost = 3f;

        /// <summary>0 until <see cref="WarnStart"/> of the delay has passed, then rises to 1 at detonation.</summary>
        public static float Urgency(float progress) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(WarnStart, 1f, progress));

        /// <summary>Multiplier for the warning colour at <paramref name="progress"/> (0..1) and wall-clock <paramref name="time"/>.</summary>
        public static float Boost(float progress, float time)
        {
            float urgency = Urgency(progress);
            if (urgency <= 0f) return 1f;
            float beat = 0.5f + 0.5f * Mathf.Sin(time * Mathf.Lerp(8f, 26f, urgency));
            return 1f + urgency * (0.6f + (PeakBoost - 0.6f) * beat);
        }
    }
}
