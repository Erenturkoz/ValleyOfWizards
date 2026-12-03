using UnityEngine;

namespace BuyucuArena.Movement
{
    public static class MovementMath
    {
        /// <summary>
        /// Converts stick/WASD input into a world-space velocity on the XZ plane,
        /// relative to the camera's yaw. Input longer than 1 is clamped so diagonals are not faster.
        /// Non-finite input (NaN/Infinity from a modified client) yields no movement.
        /// </summary>
        public static Vector3 PlanarVelocity(Vector2 input, float cameraYawDegrees, float moveSpeed)
        {
            if (!float.IsFinite(input.x) || !float.IsFinite(input.y) || !float.IsFinite(cameraYawDegrees))
                return Vector3.zero;

            input = Vector2.ClampMagnitude(input, 1f);
            if (input == Vector2.zero)
                return Vector3.zero;

            var local = new Vector3(input.x, 0f, input.y);
            return Quaternion.Euler(0f, cameraYawDegrees, 0f) * local * moveSpeed;
        }
    }
}
