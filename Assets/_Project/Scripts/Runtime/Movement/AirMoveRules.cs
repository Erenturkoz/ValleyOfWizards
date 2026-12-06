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
    }

    public static class AirMoveRules
    {
        // MaxValue also marks a consumed coyote window, until the next ground contact.
        public static AirMoveState Tick(AirMoveState s, bool grounded, bool jumpPressed,
            int coyoteTicks, int bufferTicks, out JumpKind jump)
        {
            return Tick(s, grounded, jumpPressed, coyoteTicks, bufferTicks, out jump, true);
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
    }
}
