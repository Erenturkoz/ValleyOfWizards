using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>
    /// Arc slot positions for the lobby showcase. The arc sits at a fixed world anchor west of the arena
    /// centre, clear of every obstacle for up to 8 Mages. The static lobby overview camera (yaw 0, looking north)
    /// pivots on this anchor so the arc is centred between the lobby's two card columns.
    /// </summary>
    public static class LobbyShowcaseLayout
    {
        public static readonly Vector2 Anchor = new Vector2(-17f, 0f);
        public const float Radius = 8f;
        public const float StepDegrees = 9f;

        /// <summary>x = metres to the camera's right, y = metres toward the camera. The arc opens toward the camera.</summary>
        public static Vector2 Slot(int index, int count, float radius, float stepDegrees)
        {
            if (count <= 1) return Vector2.zero;
            float angle = (index - (count - 1) * 0.5f) * stepDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle) * radius, (1f - Mathf.Cos(angle)) * radius);
        }

        /// <summary>World ground position (x, z) of a slot for a camera looking along <paramref name="cameraYawDegrees"/>.</summary>
        public static Vector2 WorldSlot(Vector2 anchor, float cameraYawDegrees, int index, int count,
            float radius, float stepDegrees)
        {
            float yaw = cameraYawDegrees * Mathf.Deg2Rad;
            var forward = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            var right = new Vector2(forward.y, -forward.x);
            Vector2 s = Slot(index, count, radius, stepDegrees);
            return anchor + right * s.x - forward * s.y;
        }

        /// <summary>Ground distance from a point to an axis-aligned box footprint (0 inside).</summary>
        public static float DistanceToBox(Vector2 point, Vector2 boxCenter, Vector2 boxSize)
        {
            float dx = Mathf.Max(0f, Mathf.Abs(point.x - boxCenter.x) - boxSize.x * 0.5f);
            float dy = Mathf.Max(0f, Mathf.Abs(point.y - boxCenter.y) - boxSize.y * 0.5f);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
