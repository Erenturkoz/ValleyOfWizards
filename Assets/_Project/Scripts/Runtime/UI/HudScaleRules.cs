using System;

namespace BuyucuArena.UI
{
    /// <summary>
    /// The "HUD boyutu" setting as plain numbers: allowed range, five-percent steps, the "%85" label,
    /// and how much room the bottom HUD block takes (the tree screen keeps clear of it).
    /// </summary>
    public static class HudScaleRules
    {
        public const float Min = 0.6f;
        public const float Max = 1.2f;
        public const float Default = 1f;
        public const int MinPercent = 60;
        public const int MaxPercent = 120;
        public const int StepPercent = 5;

        /// <summary>Distance of the bottom block from the screen edge (Hud.uss .hud-bottom).</summary>
        public const float BottomMargin = 30f;
        /// <summary>
        /// Height of the bottom block's visible part while the tree is open (the spell slots; health, energy and XP are
        /// hidden but still take room), measured from the block's bottom edge at scale 1. Hud.uss: XP row 24 + 38,
        /// ultimate slot 104 + 16 margin, a little air for the ready flash.
        /// </summary>
        public const float BottomVisibleHeight = 200f;

        /// <summary>Whole percent in 60..120, snapped to steps of 5; NaN and infinity give the default.</summary>
        public static int ToPercent(float scale)
        {
            if (float.IsNaN(scale) || float.IsInfinity(scale)) return (int)Math.Round(Default * 100f);
            int percent = (int)Math.Round(scale * 100f / StepPercent) * StepPercent;
            return Math.Max(MinPercent, Math.Min(MaxPercent, percent));
        }

        /// <summary>One arrow key press: moves a whole 5 % step up (+1) or down (-1), stopping at the ends.</summary>
        public static int Nudge(int percent, int direction)
        {
            int snapped = ToPercent(percent / 100f);
            if (direction == 0) return snapped;
            return Math.Max(MinPercent, Math.Min(MaxPercent, snapped + Math.Sign(direction) * StepPercent));
        }

        public static float FromPercent(int percent) => ToPercent(percent / 100f) / 100f;

        /// <summary>Clamped and snapped scale, the only value the HUD ever sees.</summary>
        public static float Normalize(float scale) => ToPercent(scale) / 100f;

        /// <summary>"%85".</summary>
        public static string Label(float scale) => "%" + ToPercent(scale);

        public static string LabelOfPercent(int percent) => "%" + ToPercent(percent / 100f);

        /// <summary>
        /// Screen pixels from the bottom edge up to the top of what the HUD still shows while the tree is open.
        /// The tree viewport ends above this line so it never hides behind the spell bar.
        /// </summary>
        public static float BottomReserve(float scale)
        {
            float s = Normalize(scale);
            return BottomMargin + BottomVisibleHeight * s;
        }
    }
}
