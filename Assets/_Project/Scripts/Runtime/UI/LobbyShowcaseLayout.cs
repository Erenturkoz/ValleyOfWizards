using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>Arc slot positions for the lobby showcase, in camera-relative ground coordinates.</summary>
    public static class LobbyShowcaseLayout
    {
        /// <summary>x = metres to the camera's right, y = metres toward the camera. The arc opens toward the camera.</summary>
        public static Vector2 Slot(int index, int count, float radius, float stepDegrees)
        {
            if (count <= 1) return Vector2.zero;
            float angle = (index - (count - 1) * 0.5f) * stepDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle) * radius, (1f - Mathf.Cos(angle)) * radius);
        }
    }
}
