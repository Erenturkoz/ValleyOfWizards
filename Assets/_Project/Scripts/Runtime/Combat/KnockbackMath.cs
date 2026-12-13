using UnityEngine;

namespace BuyucuArena.Combat
{
    /// <summary>Planar knockback impulses and linear velocity decay.</summary>
    public static class KnockbackMath
    {
        public static Vector3 Impulse(Vector3 from, Vector3 to, float strength)
        {
            var direction = to - from;
            direction.y = 0f;
            return direction.normalized * strength;
        }

        /// <summary>
        /// Knockback with a negative strength pulls toward <paramref name="from"/>. A flat pull speed throws close
        /// targets past the centre, so the speed is capped to stop the target at the centre under the given decay.
        /// </summary>
        public static Vector3 Pull(Vector3 from, Vector3 to, float strength, float decelPerSecond)
        {
            if (strength >= 0f) return Impulse(from, to, strength);
            var offset = to - from;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance < 0.0001f) return Vector3.zero;
            float speed = Mathf.Min(-strength, Mathf.Sqrt(2f * Mathf.Max(0f, decelPerSecond) * distance));
            return -offset / distance * speed;
        }

        public static Vector3 Decay(Vector3 velocity, float decelPerSecond, float delta) =>
            Vector3.MoveTowards(velocity, Vector3.zero, Mathf.Max(0f, decelPerSecond * delta));
    }
}
