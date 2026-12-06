using System;

namespace BuyucuArena.Movement
{
    public enum JumpKind : byte { None, Ground, Air }

    public struct AirMoveState
    {
        public byte AirJumpsUsed;
        public bool AirDodgeUsed;
        public ushort TicksSinceGrounded;
        public ushort JumpBufferTicks;
        // Retains the inclusive final buffer tick until post-Move landing is resolved.
        public bool LandingJumpPending;
    }

    public static class AirMoveRules
    {
        // MaxValue also marks a consumed coyote window, until the next ground contact.
        public static AirMoveState Tick(AirMoveState s, bool grounded, bool jumpPressed,
            int coyoteTicks, int bufferTicks, out JumpKind jump)
        {
            return Tick(s, grounded, jumpPressed, coyoteTicks, bufferTicks, out jump, allowJump: true);
        }

        public static AirMoveState Tick(AirMoveState s, bool grounded, bool jumpPressed,
            int coyoteTicks, int bufferTicks, out JumpKind jump, bool allowJump)
        {
            jump = JumpKind.None;
            if (grounded)
                s = Land(s);
            else if (s.TicksSinceGrounded < ushort.MaxValue)
                s.TicksSinceGrounded++;

            bool requested = jumpPressed || s.JumpBufferTicks > 0;
            if (jumpPressed)
                s.JumpBufferTicks = (ushort)Math.Max(0, Math.Min(ushort.MaxValue, bufferTicks));

            if (requested && allowJump)
            {
                bool coyote = s.TicksSinceGrounded != ushort.MaxValue &&
                    s.TicksSinceGrounded <= Math.Max(0, coyoteTicks);
                if (grounded || coyote)
                    jump = JumpKind.Ground;
                else if (s.AirJumpsUsed == 0)
                {
                    s.AirJumpsUsed = 1;
                    jump = JumpKind.Air;
                }
            }

            s.LandingJumpPending = requested && jump == JumpKind.None;
            if (jump != JumpKind.None)
            {
                s.TicksSinceGrounded = ushort.MaxValue;
                s.JumpBufferTicks = 0;
            }
            else if (!jumpPressed && s.JumpBufferTicks > 0)
                s.JumpBufferTicks--;
            return s;
        }

        /// <summary>Records post-Move contact without advancing the tick counters twice.</summary>
        public static AirMoveState Land(AirMoveState s)
        {
            s.AirJumpsUsed = 0;
            s.AirDodgeUsed = false;
            s.TicksSinceGrounded = 0;
            return s;
        }

        /// <summary>Consumes this tick's buffered request on contact without aging it again.</summary>
        public static AirMoveState LandAfterMove(AirMoveState s, bool allowJump, out JumpKind jump)
        {
            bool requested = s.LandingJumpPending;
            s = Land(s);
            s.LandingJumpPending = false;
            jump = requested && allowJump ? JumpKind.Ground : JumpKind.None;
            if (jump != JumpKind.None)
            {
                s.JumpBufferTicks = 0;
                s.TicksSinceGrounded = ushort.MaxValue;
            }
            return s;
        }

        /// <summary>
        /// Full ground speed corresponds to 0.1 seconds of acceleration. AirControl scales
        /// acceleration, not top speed. No input preserves momentum; takeoff skips steering.
        /// Moving along the segment toward desired velocity cannot add excess speed.
        /// </summary>
        public static void SteerHorizontal(float x, float z, float desiredX, float desiredZ,
            float moveSpeed, float airControl, float delta, bool takingOff, out float nextX, out float nextZ)
        {
            nextX = x;
            nextZ = z;
            if (takingOff || (desiredX == 0f && desiredZ == 0f)) return;
            float dx = desiredX - x;
            float dz = desiredZ - z;
            float distance = (float)Math.Sqrt(dx * dx + dz * dz);
            if (distance == 0f) return;
            float fraction = Math.Min(1f, Math.Max(0f, moveSpeed * 10f * airControl * delta) / distance);
            nextX += dx * fraction;
            nextZ += dz * fraction;
        }

        /// <summary>
        /// Air velocity once an air dodge ends: the dodge's heading at the given (normal, slowed) move speed,
        /// so the dodge carries its direction instead of snapping back to pre-dodge momentum.
        /// </summary>
        public static void AirDodgeExitVelocity(float dirX, float dirZ, float speed, out float x, out float z)
        {
            float length = (float)Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (length < 1e-6f)
            {
                x = 0f;
                z = 0f;
                return;
            }
            float scale = Math.Max(0f, speed) / length;
            x = dirX * scale;
            z = dirZ * scale;
        }

        public static bool CanAirDodge(AirMoveState s, bool grounded)
        {
            return grounded || !s.AirDodgeUsed;
        }

        public static AirMoveState ConsumeAirDodge(AirMoveState s, bool grounded)
        {
            if (!grounded) s.AirDodgeUsed = true;
            return s;
        }

        public static float LaunchVelocity(float height, float gravity)
        {
            return (float)Math.Sqrt(2f * height * -gravity);
        }

        /// <summary>Compensates for gravity being integrated before each displacement.</summary>
        public static float LaunchVelocity(float height, float gravity, float delta)
        {
            return LaunchVelocity(height, gravity) - gravity * delta * 0.5f;
        }
    }
}
