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

        public static Vector3 Decay(Vector3 velocity, float decelPerSecond, float delta) =>
            Vector3.MoveTowards(velocity, Vector3.zero, Mathf.Max(0f, decelPerSecond * delta));
    }
}
