using UnityEngine;

namespace BuyucuArena.Player
{
    /// <summary>
    /// Mouse-wheel zoom for the player camera. Zoomed in, the camera sits over the right
    /// shoulder; from <see cref="CenteredFromDistance"/> outwards the character is centred
    /// (MMO style) and the crosshair sits just above the hat.
    /// </summary>
    public static class CameraZoomRules
    {
        public const float MinDistance = 2.5f;
        public const float MaxDistance = 12f;
        public const float DefaultDistance = 7f;
        public const float DistancePerNotch = 0.75f;
        public const float CloseShoulderX = 0.6f;
        public const float CenteredFromDistance = 6f;
        public const float ShoulderHeight = 0.4f;
        /// <summary>Seconds to cover most of the gap to the wanted distance.</summary>
        public const float SmoothTime = 0.12f;

        /// <summary>Mouse wheel delta for one notch on Windows.</summary>
        public const float WheelUnitsPerNotch = 120f;

        /// <summary>
        /// Wheel up (positive) zooms in. Several notches in one frame step several times; any smaller
        /// non-zero delta (normalized wheels) counts as one notch.
        /// </summary>
        public static float Zoom(float distance, float wheel)
        {
            if (wheel != 0f)
            {
                float notches = Mathf.Max(1f, Mathf.Round(Mathf.Abs(wheel) / WheelUnitsPerNotch));
                distance -= Mathf.Sign(wheel) * notches * DistancePerNotch;
            }
            return Mathf.Clamp(distance, MinDistance, MaxDistance);
        }

        /// <summary>Sideways shoulder offset: <see cref="CloseShoulderX"/> at the closest zoom, 0 once centred.</summary>
        public static float ShoulderX(float distance) =>
            CloseShoulderX * (1f - Mathf.InverseLerp(MinDistance, CenteredFromDistance, distance));

        public static Vector3 ShoulderOffset(float distance) => new Vector3(ShoulderX(distance), ShoulderHeight, 0f);
    }
}
