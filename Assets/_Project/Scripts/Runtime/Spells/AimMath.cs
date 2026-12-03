using UnityEngine;

namespace BuyucuArena.Spells
{
    /// <summary>Range limiting and finite direction validation for spell targeting.</summary>
    public static class AimMath
    {
        public static bool IsFinite(Vector3 v) =>
            float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

        /// <remarks>Callers must still call TryGetDirection on the clamped point.</remarks>
        public static Vector3 ClampToRange(Vector3 origin, Vector3 target, float range)
        {
            if (!IsFinite(origin) || !IsFinite(target))
                return origin;

            var offset = target - origin;
            if (offset.sqrMagnitude <= range * range)
                return target;

            return origin + offset.normalized * range;
        }

        public static bool TryGetDirection(Vector3 origin, Vector3 target, out Vector3 direction)
        {
            direction = Vector3.zero;
            if (!IsFinite(origin) || !IsFinite(target))
                return false;

            var offset = target - origin;
            float distance = offset.magnitude;
            if (!float.IsFinite(distance) || distance < 0.01f)
                return false;

            direction = offset / distance;
            return true;
        }
    }
}
