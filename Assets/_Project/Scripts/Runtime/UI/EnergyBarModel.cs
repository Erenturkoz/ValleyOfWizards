using System.Globalization;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>Fill and "73 / 100" text of the energy bar; labels for the default maximum are cached.</summary>
    public static class EnergyBarModel
    {
        private const int CachedMax = 100;
        private static readonly string[] Labels = BuildLabels();

        private static string[] BuildLabels()
        {
            var labels = new string[CachedMax + 1];
            for (int i = 0; i < labels.Length; i++) labels[i] = i + " / " + CachedMax;
            return labels;
        }

        public static int Whole(float current, float max) =>
            Mathf.Clamp(Mathf.FloorToInt(current), 0, Mathf.Max(0, Mathf.FloorToInt(max)));

        public static float Fraction(float current, float max) =>
            max <= 0f ? 0f : Mathf.Clamp01(current / max);

        public static string Label(float current, float max)
        {
            int whole = Whole(current, max);
            int cap = Mathf.Max(0, Mathf.FloorToInt(max));
            if (cap == CachedMax) return Labels[whole];
            return whole.ToString(CultureInfo.InvariantCulture) + " / " + cap.ToString(CultureInfo.InvariantCulture);
        }
    }
}
