using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>Small pure helpers for the tree screen's texts and tooltip placement.</summary>
    public static class TreeText
    {
        /// <summary>"Level 3'te", "Level 7'de", "Level 12'de": the Turkish suffix follows how the number is read.</summary>
        public static string AtLevel(int level) => "Level " + level + "'" + LocativeSuffix(level);

        public static string LocativeSuffix(int number)
        {
            int last = number % 10;
            if (last == 0)
            {
                switch (number % 100)
                {
                    case 10: case 30: case 90: return "da";
                    case 40: case 60: return "ta";
                    case 70: return "te";
                    default: return "de";
                }
            }
            switch (last)
            {
                case 3: case 4: case 5: return "te";
                case 6: case 9: return "da";
                default: return "de";
            }
        }

        /// <summary>
        /// Picks where a tooltip of <paramref name="size"/> goes next to <paramref name="anchor"/>: one of the four corners
        /// around it, the one hiding the fewest <paramref name="avoid"/> points (the lit path), the nearest quadrant
        /// preference on a tie. The rectangle is kept inside the viewport.
        /// </summary>
        public static Rect PlaceTooltip(Vector2 anchor, Vector2 viewport, Vector2 size, IReadOnlyList<Vector2> avoid, float gap)
        {
            bool preferRight = anchor.x <= viewport.x * 0.5f;
            bool preferDown = anchor.y <= viewport.y * 0.5f;
            Rect best = default;
            int bestCovered = int.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                bool right = (i & 1) == 0 ? preferRight : !preferRight;
                bool down = (i & 2) == 0 ? preferDown : !preferDown;
                float x = right ? anchor.x + gap : anchor.x - gap - size.x;
                float y = down ? anchor.y - 30f : anchor.y + 30f - size.y;
                x = Mathf.Clamp(x, 8f, Mathf.Max(8f, viewport.x - size.x - 8f));
                y = Mathf.Clamp(y, 8f, Mathf.Max(8f, viewport.y - size.y - 8f));
                var rect = new Rect(x, y, size.x, size.y);
                int covered = 0;
                if (avoid != null)
                    for (int p = 0; p < avoid.Count; p++)
                        if (rect.Contains(avoid[p])) covered++;
                if (rect.Contains(anchor)) covered += 100;
                if (covered >= bestCovered) continue;
                bestCovered = covered;
                best = rect;
                if (covered == 0) break;
            }
            return best;
        }
    }
}
