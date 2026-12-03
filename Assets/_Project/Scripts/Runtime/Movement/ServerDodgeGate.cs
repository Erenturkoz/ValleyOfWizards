using BuyucuArena.Common;
using UnityEngine;

namespace BuyucuArena.Movement
{
    /// <summary>
    /// Server-side dodge cooldown measured on the server's own clock. The tick inside a client's
    /// replicate data comes from the client, so a modified client could skip it ahead; this gate
    /// cannot be fooled that way. The tolerance absorbs honest network jitter.
    /// </summary>
    public sealed class ServerDodgeGate
    {
        private const uint NoDodge = uint.MaxValue;

        private readonly uint _minimumGapTicks;
        private uint _lastAcceptedTick = NoDodge;

        public ServerDodgeGate(float cooldownSeconds, float tickDelta, uint toleranceTicks)
        {
            int cooldownTicks = TickMath.SecondsToTicks(cooldownSeconds, tickDelta);
            _minimumGapTicks = (uint)Mathf.Max(0, cooldownTicks - (int)toleranceTicks);
        }

        public bool CanAccept(uint serverTick) =>
            _lastAcceptedTick == NoDodge || serverTick - _lastAcceptedTick >= _minimumGapTicks;

        public void Record(uint serverTick) => _lastAcceptedTick = serverTick;
    }
}
