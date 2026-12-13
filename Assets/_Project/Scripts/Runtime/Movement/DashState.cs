using UnityEngine;

namespace BuyucuArena.Movement
{
    // Entire value is reconciled. SimulationTick advances per simulation, never from an
    // untrusted input tick: missing/default/skipped input cannot skip the final movement.
    public struct DashState
    {
        public uint SimulationTick;
        public Vector3 Direction;
        public uint RemainingTicks;
        public DashChargeClock Clock;
        public uint BufferTicks;
        public bool ExitPending;

        public void BeginTick(bool pressed, uint bufferTicks)
        {
            SimulationTick = unchecked(SimulationTick + 1);
            if (BufferTicks > 0) BufferTicks--;
            if (pressed) BufferTicks = bufferTicks + 1;
        }

        public bool CanStart(int charges, uint cooldownTicks) => BufferTicks > 0 &&
            RemainingTicks == 0 && Clock.Available(SimulationTick, charges, cooldownTicks) > 0;

        public bool TryStart(Vector3 direction, DashDefinition definition, float delta)
        {
            direction.y = 0f;
            if (!CanStart(definition.Charges, definition.CooldownTicks(delta)) ||
                direction.sqrMagnitude < 1e-6f) return false;
            if (!Clock.TrySpend(SimulationTick, definition.Charges, definition.CooldownTicks(delta))) return false;
            Direction = direction.normalized;
            RemainingTicks = definition.DurationTicks(delta);
            BufferTicks = 0;
            ExitPending = false;
            return true;
        }

        public Vector3 Velocity(DashDefinition definition, Vector3 desired, float delta)
        {
            if (RemainingTicks == 0) return Vector3.zero;
            desired.y = 0f;
            if (definition.SteerDegreesPerSecond > 0f && desired.sqrMagnitude > 1e-6f)
                Direction = Vector3.RotateTowards(Direction, desired.normalized,
                    definition.SteerDegreesPerSecond * Mathf.Deg2Rad * delta, 0f).normalized;
            return Direction * (definition.Distance / (definition.DurationTicks(delta) * delta));
        }

        // Completion is an edge, immediately after the last Move; no equality test on input ticks.
        public bool FinishTick()
        {
            ExitPending = false;
            if (RemainingTicks == 0) return false;
            RemainingTicks--;
            ExitPending = RemainingTicks == 0;
            return ExitPending;
        }

        /// <summary>A launched jump wins over a dash pressed with it, so the dash cannot erase the jump a tick later.</summary>
        public void ClearBuffer() => BufferTicks = 0;

        public void Cancel()
        {
            RemainingTicks = 0;
            BufferTicks = 0;
            ExitPending = false;
            Direction = Vector3.zero;
        }
    }
}
