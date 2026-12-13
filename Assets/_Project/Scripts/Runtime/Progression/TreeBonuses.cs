using UnityEngine;

namespace BuyucuArena.Progression
{
    /// <summary>Tree effects only. Stored as deltas so default(TreeBonuses) is exactly None.</summary>
    public readonly struct TreeBonuses
    {
        private readonly float damage, energyRegen, cooldown, moveSpeed, dashCooldown, knockback, knockbackTaken, reactionDamage;
        public float Damage => 1f + damage;
        public float EnergyRegen => 1f + energyRegen;
        public float Cooldown => 1f + cooldown;
        public float MoveSpeed => 1f + moveSpeed;
        public float DashCooldown => 1f + dashCooldown;
        public float Knockback => 1f + knockback;
        public float KnockbackTaken => 1f + knockbackTaken;
        public float ReactionDamage => 1f + reactionDamage;
        public int MaxHealth { get; }
        public int MaxEnergy { get; }
        public int DashCharges { get; }
        public static readonly TreeBonuses None = default;

        /// <summary>Caps in percentage points (or added points); the screen marks totals that reach them.</summary>
        public const int CapDamage = 25, CapDamageDown = 100, CapMaxHealth = 40, CapMaxEnergy = 40, CapCooldown = 20,
            CapEnergyRegen = 30, CapMoveSpeed = 10, CapDashCooldown = 25, CapKnockback = 30, CapKnockbackTaken = 30,
            CapReactionDamage = 30, CapDashCharges = 1;

        // Inputs are percentage points / added points, exactly as in content.
        public TreeBonuses(float damage = 0, int maxHealth = 0, int maxEnergy = 0,
            float energyRegen = 0, float cooldown = 0, float moveSpeed = 0, float dashCooldown = 0,
            int dashCharges = 0, float knockback = 0, float knockbackTaken = 0, float reactionDamage = 0)
        {
            this.damage = Mathf.Clamp(damage, -CapDamageDown, CapDamage) / 100f;
            MaxHealth = Mathf.Min(maxHealth, CapMaxHealth);
            MaxEnergy = Mathf.Min(maxEnergy, CapMaxEnergy);
            this.energyRegen = Mathf.Clamp(energyRegen, -CapEnergyRegen, CapEnergyRegen) / 100f;
            this.cooldown = -Mathf.Min(cooldown, CapCooldown) / 100f;
            this.moveSpeed = Mathf.Clamp(moveSpeed, -CapMoveSpeed, CapMoveSpeed) / 100f;
            this.dashCooldown = -Mathf.Min(dashCooldown, CapDashCooldown) / 100f;
            DashCharges = Mathf.Clamp(dashCharges, 0, CapDashCharges);
            this.knockback = Mathf.Clamp(knockback, -CapKnockback, CapKnockback) / 100f;
            this.knockbackTaken = -Mathf.Clamp(knockbackTaken, 0, CapKnockbackTaken) / 100f;
            this.reactionDamage = Mathf.Clamp(reactionDamage, 0, CapReactionDamage) / 100f;
        }
    }
}
