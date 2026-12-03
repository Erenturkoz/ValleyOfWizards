using UnityEngine;

namespace BuyucuArena.Combat
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Combat Settings", fileName = "CombatSettings")]
    public sealed class CombatSettings : ScriptableObject
    {
        [Min(1)] public int MaxHealth = 100;
        [Min(1)] public int Stocks = 3;
        [Min(0f)] public float RespawnSeconds = 3f;
        [Min(0f)] public float SpawnProtectionSeconds = 1.5f;
    }
}
