using UnityEngine;

namespace BuyucuArena.Spells
{
    /// <summary>Constant-speed projectile positions and range expiration.</summary>
    public static class ProjectileMath
    {
        public static Vector3 PositionAt(Vector3 origin, Vector3 direction, float speed, float seconds) =>
            origin + direction * (speed * seconds);

        public static bool IsExpired(float travelledSeconds, float speed, float range) =>
            travelledSeconds * speed >= range;
    }
}
