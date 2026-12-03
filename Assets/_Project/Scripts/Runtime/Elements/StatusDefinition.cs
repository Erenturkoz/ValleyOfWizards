using UnityEngine;

namespace BuyucuArena.Elements
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Status Definition", fileName = "StatusDefinition")]
    public sealed class StatusDefinition : ScriptableObject
    {
        [SerializeField] private StatusKind kind;
        [SerializeField] private string displayName;
        [SerializeField] private float durationSeconds;
        [SerializeField] private int periodicDamage;
        [SerializeField] private float periodSeconds;
        [SerializeField] private float moveMultiplier = 1f;
        [SerializeField] private bool locksControl;
        [SerializeField] private Color tint = Color.white;
        [SerializeField] private GameObject visual;

        public StatusKind Kind => kind;
        public string DisplayName => displayName;
        public float DurationSeconds => durationSeconds;
        public int PeriodicDamage => periodicDamage;
        public float PeriodSeconds => periodSeconds;
        public float MoveMultiplier => moveMultiplier;
        public bool LocksControl => locksControl;
        public Color Tint => tint;
        public GameObject Visual => visual;
    }
}

