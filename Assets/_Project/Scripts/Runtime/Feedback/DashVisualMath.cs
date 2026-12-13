using UnityEngine;

namespace BuyucuArena.Feedback
{
    /// <summary>Pure helpers of the dash effects: heading, the blink's hidden-body window and the arc's wobble.</summary>
    public static class DashVisualMath
    {
        /// <summary>
        /// Flat heading of a dash from its first step. A blocked first step (from == to) falls back to the body's
        /// forward; a body that points straight up or down falls back to world forward. Always unit length.
        /// </summary>
        public static Vector3 Heading(Vector3 from, Vector3 to, Vector3 bodyForward)
        {
            var step = to - from;
            step.y = 0f;
            if (step.sqrMagnitude > 1e-6f) return step.normalized;
            bodyForward.y = 0f;
            return bodyForward.sqrMagnitude > 1e-6f ? bodyForward.normalized : Vector3.forward;
        }

        /// <summary>How far the graphics have travelled from <paramref name="from"/> along the flat heading, in metres (may be negative).</summary>
        public static float Along(Vector3 graphics, Vector3 from, Vector3 heading)
        {
            var d = graphics - from;
            return d.x * heading.x + d.z * heading.z;
        }

        /// <summary>
        /// True when the smoothed graphics have reached a blink's destination: measured along the blink, not as a gap to the
        /// root, because a pure client's graphics lag the real body by a few ticks and both can still sit at the start.
        /// A blocked blink (distance 0) counts as arrived at once.
        /// </summary>
        public static bool BodyArrived(Vector3 graphics, Vector3 from, Vector3 heading, float distance, float toleranceMetres) =>
            Along(graphics, from, heading) >= distance - toleranceMetres;

        /// <summary>
        /// A blinked body returns once it has been hidden for <paramref name="minSeconds"/> and the graphics have arrived,
        /// and in any case at <paramref name="maxSeconds"/> so it can never stay hidden.
        /// </summary>
        public static bool BodyMayReturn(float elapsed, float minSeconds, float maxSeconds, bool arrived)
        {
            if (elapsed < minSeconds) return false;
            return arrived || elapsed >= maxSeconds;
        }

        /// <summary>Deterministic wobble in [-1, 1] for point <paramref name="index"/> of the arc with this seed.</summary>
        public static float ArcOffset(int seed, int index, int axis)
        {
            unchecked
            {
                uint h = (uint)seed * 747796405u + (uint)index * 2891336453u + (uint)axis * 277803737u + 1013904223u;
                h = ((h >> (int)((h >> 28) + 4)) ^ h) * 277803737u;
                h = (h >> 22) ^ h;
                return (h & 0xFFFFu) / 32767.5f - 1f;
            }
        }
    }
}
