using System;
using System.Collections.Generic;
using BuyucuArena.Progression;

namespace BuyucuArena.UI
{
    /// <summary>"Hasar +%12 (sınır)" style lines for the totals the tree currently gives. Only non-zero totals are listed.</summary>
    public static class TreeBonusLines
    {
        public static List<string> Build(TreeBonuses b) => Build(b.Damage, b.EnergyRegen, b.Cooldown, b.MoveSpeed, b.DashCooldown,
            b.Knockback, b.KnockbackTaken, b.ReactionDamage, b.MaxHealth, b.MaxEnergy, b.DashCharges);

        public static List<string> Build(float damage, float energyRegen, float cooldown, float moveSpeed, float dashCooldown,
            float knockback, float knockbackTaken, float reactionDamage, int maxHealth, int maxEnergy, int dashCharges)
        {
            var lines = new List<string>(8);
            AddMultiplier(lines, "Hasar", damage, Reaches(damage, TreeBonuses.CapDamage, true));
            AddAdded(lines, "En fazla can", maxHealth, maxHealth >= TreeBonuses.CapMaxHealth);
            AddAdded(lines, "En fazla enerji", maxEnergy, maxEnergy >= TreeBonuses.CapMaxEnergy);
            AddMultiplier(lines, "Bekleme süresi", cooldown, Reaches(cooldown, TreeBonuses.CapCooldown, false));
            AddMultiplier(lines, "Enerji dolumu", energyRegen, ReachesEither(energyRegen, TreeBonuses.CapEnergyRegen));
            AddMultiplier(lines, "Hareket hızı", moveSpeed, ReachesEither(moveSpeed, TreeBonuses.CapMoveSpeed));
            AddMultiplier(lines, "Dash bekleme süresi", dashCooldown, Reaches(dashCooldown, TreeBonuses.CapDashCooldown, false));
            AddAdded(lines, "Ek dash hakkı", dashCharges, false);
            AddMultiplier(lines, "Verdiğin savurma", knockback, ReachesEither(knockback, TreeBonuses.CapKnockback));
            AddMultiplier(lines, "Aldığın savurma", knockbackTaken, Reaches(knockbackTaken, TreeBonuses.CapKnockbackTaken, false));
            AddMultiplier(lines, "Tepkime hasarı", reactionDamage, Reaches(reactionDamage, TreeBonuses.CapReactionDamage, true));
            return lines;
        }

        /// <summary>Rounded percent change of a multiplier (1.12 gives 12, 0.92 gives -8).</summary>
        public static int PercentOf(float multiplier) => (int)Math.Round((multiplier - 1f) * 100f);

        /// <summary>True when the total sits at its cap (extra points would be wasted): up for a bonus, down for a reduction.</summary>
        private static bool Reaches(float multiplier, int capPercent, bool up) =>
            up ? PercentOf(multiplier) >= capPercent : PercentOf(multiplier) <= -capPercent;

        private static bool ReachesEither(float multiplier, int capPercent) => Math.Abs(PercentOf(multiplier)) >= capPercent;

        private static void AddMultiplier(List<string> lines, string name, float multiplier, bool atCap)
        {
            int percent = PercentOf(multiplier);
            if (percent == 0) return;
            lines.Add(name + " " + (percent > 0 ? "+%" + percent : "-%" + -percent) + (atCap ? " (sınır)" : string.Empty));
        }

        private static void AddAdded(List<string> lines, string name, int amount, bool atCap)
        {
            if (amount == 0) return;
            lines.Add(name + " " + (amount > 0 ? "+" + amount : "-" + -amount) + (atCap ? " (sınır)" : string.Empty));
        }
    }
}
