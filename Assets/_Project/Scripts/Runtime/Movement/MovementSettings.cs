using UnityEngine;

namespace BuyucuArena.Movement
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Movement Settings", fileName = "MovementSettings")]
    public sealed class MovementSettings : ScriptableObject
    {
        [Min(0f)] public float MoveSpeed = 6f;
        public float Gravity = -20f;
        [Min(0f)] public float DodgeDistance = 5f;
        [Min(0.01f)] public float DodgeDuration = 0.2f;
        [Min(0f)] public float DodgeCooldown = 1.5f;
        [Min(0f)] public float KnockbackDeceleration = 12f;
    }
}
