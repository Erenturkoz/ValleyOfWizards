using UnityEngine;

namespace BuyucuArena.Movement
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Movement Settings", fileName = "MovementSettings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Min(0f)] public float MoveSpeed = 6f;
        [Min(0f)] public float TurnDegreesPerSecond = 720f;
        [Min(0f)] public float DodgeTurnDegreesPerSecond = 1440f;
        [Min(0f)] public float AccelerationSeconds = 0.10f;
        [Min(0f)] public float StopSeconds = 0.08f;
        [Min(0f)] public float CastFacingSeconds = 0.4f;
        public float Gravity = -20f;
        [Min(0f)] public float JumpHeight = 1.2f;
        [Min(0f)] public float DoubleJumpHeight = 1.0f;
        [Range(0f, 1f)] public float AirControl = 0.6f;
        [Min(0f)] public float CoyoteTime = 0.1f;
        [Min(0f)] public float JumpBufferTime = 0.1f;
        [Min(0f)] public float DodgeDistance = 5f;
        [Min(0.01f)] public float DodgeDuration = 0.2f;
        [Min(0f)] public float DodgeCooldown = 1.5f;
        [Min(0f)] public float KnockbackDeceleration = 12f;
    }
}
