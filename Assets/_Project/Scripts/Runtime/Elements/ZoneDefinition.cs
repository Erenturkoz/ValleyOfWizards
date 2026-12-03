using UnityEngine;

namespace BuyucuArena.Elements
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Zone Definition", fileName = "ZoneDefinition")]
    public sealed class ZoneDefinition : ScriptableObject
    {
        [SerializeField] private byte kind;
        [SerializeField] private string displayName;
        [SerializeField] private float radius;
        [SerializeField] private float durationSeconds;
        [SerializeField] private int damagePerHit;
        [SerializeField] private float periodSeconds;
        [SerializeField] private StatusKind appliesStatus;
        [SerializeField] private GameObject visual;

        public byte Kind => kind;
        public string DisplayName => displayName;
        public float Radius => radius;
        public float DurationSeconds => durationSeconds;
        public int DamagePerHit => damagePerHit;
        public float PeriodSeconds => periodSeconds;
        public StatusKind AppliesStatus => appliesStatus;
        public GameObject Visual => visual;
    }
}

