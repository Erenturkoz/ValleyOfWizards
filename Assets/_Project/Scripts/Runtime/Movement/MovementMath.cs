using UnityEngine;

namespace BuyucuArena.Movement
{
    public static class MovementMath
    {
        // Zero is reserved for no cast; the other 65535 values cover one full turn.
        public static ushort EncodeCastFacing(float yaw)
        {
            if (!float.IsFinite(yaw)) return 0;
            double wrapped = ((double)yaw % 360d + 360d) % 360d;
            int step = (int)System.Math.Round(wrapped * ushort.MaxValue / 360d) % ushort.MaxValue;
            return (ushort)(step + 1);
        }

        public static bool TryDecodeCastFacing(ushort encoded, out float yaw)
        {
            yaw = encoded == 0 ? 0f : (float)((encoded - 1) * 360d / ushort.MaxValue);
            return encoded != 0;
        }

        public static float TurnYaw(float current, float target, float degreesPerSecond, float delta) =>
            Mathf.MoveTowardsAngle(current, target, Mathf.Max(0f, degreesPerSecond) * Mathf.Max(0f, delta));

        public static Vector3 GroundVelocity(Vector3 current, Vector3 desired, float moveSpeed,
            float accelerationSeconds, float stopSeconds, float delta)
        {
            current.y = desired.y = 0f;
            float seconds = desired.sqrMagnitude > 0f ? accelerationSeconds : stopSeconds;
            if (seconds <= 0f) return desired;
            return Vector3.MoveTowards(current, desired, Mathf.Max(0f, moveSpeed) / seconds * Mathf.Max(0f, delta));
        }

        public static Vector3 CastOrigin(Vector3 position, Vector3 forward, Vector3 aim)
        {
            Vector3 direction = aim - position;
            direction.y = 0f;
            float distance = direction.magnitude;
            float offset;
            if (distance > 0.00001f && float.IsFinite(distance))
            {
                direction /= distance;
                offset = Mathf.Min(0.6f, distance * 0.5f);
            }
            else
            {
                forward.y = 0f;
                direction = forward.sqrMagnitude > 0.000001f ? forward.normalized : Vector3.forward;
                offset = 0.6f;
            }
            return position + Vector3.up * 1.4f + direction * offset;
        }

        // At zero planar range the forward-offset muzzle would otherwise shoot backwards.
        // Ground spells retain their requested ground point.
        public static Vector3 CastTarget(Vector3 position, Vector3 forward, Vector3 aim,
            Vector3 origin, bool groundArea, out Vector3 facing)
        {
            facing = aim - position;
            facing.y = 0f;
            if (facing.sqrMagnitude <= 0.0000000001f)
            {
                facing = forward;
                if (!groundArea)
                {
                    aim.x = origin.x + facing.x;
                    aim.z = origin.z + facing.z;
                }
            }
            return aim;
        }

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
