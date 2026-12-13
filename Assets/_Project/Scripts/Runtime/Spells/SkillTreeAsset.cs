using System;
using System.Collections.Generic;
using System.Globalization;
using BuyucuArena.Elements;
using BuyucuArena.Progression;
using UnityEngine;

namespace BuyucuArena.Spells
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Skill Tree", fileName = "SkillTree")]
    public sealed class SkillTreeAsset : ScriptableObject
    {
        [Serializable] public sealed class Column
        {
            public byte FixedSpell;
            public byte[] SpellCandidates = Array.Empty<byte>();
            public string[] CandidateNames = Array.Empty<string>();
        }

        [Serializable] public struct GlobalEffects
        {
            public int Damage, MaxHealth, MaxEnergy, EnergyRegen, Cooldown, MoveSpeed,
                DashCooldown, DashCharges, Knockback, KnockbackTaken, ReactionDamage;
            public void Add(GlobalEffects other)
            {
                Damage += other.Damage; MaxHealth += other.MaxHealth; MaxEnergy += other.MaxEnergy;
                EnergyRegen += other.EnergyRegen; Cooldown += other.Cooldown; MoveSpeed += other.MoveSpeed;
                DashCooldown += other.DashCooldown; DashCharges += other.DashCharges; Knockback += other.Knockback;
                KnockbackTaken += other.KnockbackTaken; ReactionDamage += other.ReactionDamage;
            }
            public TreeBonuses Bonuses => new TreeBonuses(Damage, MaxHealth, MaxEnergy, EnergyRegen, Cooldown,
                MoveSpeed, DashCooldown, DashCharges, Knockback, KnockbackTaken, ReactionDamage);
        }

        [Serializable] public sealed class Node
        {
            public string Name;
            public int Slot = -1;
            public GlobalEffects Global;
            public SpellModifier Modifier;
        }

        [SerializeField] private Column[] columns = Array.Empty<Column>();
        [SerializeField] private Node[] nodes = Array.Empty<Node>();
        [SerializeField] private string[] branchNames = Array.Empty<string>();
        [SerializeField] private string[] spellNames = Array.Empty<string>();
        [SerializeField] private byte ultimateSpell;

        public void Configure(Column[] definitions, Node[] content, string[] branches, byte ultimate, string[] names)
        {
            if (definitions == null || definitions.Length != 5 || content == null || content.Length != 48 ||
                branches == null || branches.Length != 3 || names == null || names.Length != 6 || ultimate == 0)
                throw new ArgumentException("Five slots, 48 nodes, three branches and six spell names required.");
            var copy = new Column[5];
            var defaults = new HashSet<byte>();
            for (int slot = 0; slot < 5; slot++)
            {
                var source = definitions[slot];
                if (source == null || (slot < 2 ? source.FixedSpell == 0 :
                    source.SpellCandidates == null || source.SpellCandidates.Length != 2 ||
                    source.SpellCandidates[0] == 0 || source.SpellCandidates[1] == 0 ||
                    source.SpellCandidates[0] == source.SpellCandidates[1]))
                    throw new ArgumentException("Fixed spells and two distinct candidates required.");
                copy[slot] = new Column { FixedSpell = source.FixedSpell,
                    SpellCandidates = slot < 2 ? Array.Empty<byte>() : (byte[])source.SpellCandidates.Clone(),
                    CandidateNames = source.CandidateNames == null ? Array.Empty<string>() : (string[])source.CandidateNames.Clone() };
                if (!defaults.Add(slot < 2 ? source.FixedSpell : source.SpellCandidates[0]))
                    throw new ArgumentException("Default spells must be distinct.");
            }
            var nodeCopy = new Node[48];
            for (int i = 0; i < content.Length; i++)
            {
                var n = content[i];
                if (n == null || string.IsNullOrEmpty(n.Name) || n.Slot < -1 || n.Slot > 5 ||
                    (n.Slot >= 0 && n.Modifier == null) || (n.Slot == -1 && n.Modifier != null))
                    throw new ArgumentException("Every node requires a name and a valid global or spell effect.");
                nodeCopy[i] = new Node { Name = n.Name, Slot = n.Slot, Global = n.Global, Modifier = n.Modifier };
            }
            columns = copy;
            nodes = nodeCopy;
            branchNames = (string[])branches.Clone();
            spellNames = (string[])names.Clone();
            ultimateSpell = ultimate;
        }

        public byte[] Candidates(int slot) => slot >= 2 && slot < columns.Length
            ? (byte[])columns[slot].SpellCandidates.Clone() : Array.Empty<byte>();

        public byte SpellFor(int slot, SkillTreeState state)
        {
            if (slot == 5) return ultimateSpell;
            if (slot < 0 || slot >= columns.Length) return 0;
            return slot < 2 ? columns[slot].FixedSpell :
                columns[slot].SpellCandidates[(state.OptionBits & (1UL << (slot - 2))) == 0 ? 0 : 1];
        }

        public bool TryChooseSpell(ref SkillTreeState state, int slot, byte option)
        {
            if (slot < 2 || slot > 4 || option > 1 || columns.Length != 5 ||
                (state.OptionBits & ~7UL) != 0 ||
                ((state.OptionBits >> (slot - 2)) & 1) == option) return false;
            // Only eight assignments exist. Pick the valid one moving the fewest other slots;
            // this also handles the Storm three-slot cycle and locked displaced slots.
            ulong best = 0;
            int bestMoves = int.MaxValue;
            for (ulong bits = 0; bits < 8; bits++)
            {
                if (((bits >> (slot - 2)) & 1) != option) continue;
                var candidate = new SkillTreeState { OptionBits = bits };
                bool valid = true;
                for (int a = 0; a < 5 && valid; a++)
                for (int b = a + 1; b < 5; b++)
                    if (SpellFor(a, candidate) == SpellFor(b, candidate)) { valid = false; break; }
                if (!valid) continue;
                int moves = 0;
                for (ulong changed = bits ^ state.OptionBits; changed != 0; changed &= changed - 1) moves++;
                if (moves >= bestMoves) continue;
                bestMoves = moves;
                best = bits;
            }
            if (bestMoves == int.MaxValue) return false;
            state.OptionBits = best;
            return true;
        }

        public TreeBonuses BonusesFor(SkillTreeState state)
        {
            GlobalEffects total = default;
            for (int i = 0; i < nodes.Length; i++)
                if ((state.Taken & (1UL << i)) != 0) total.Add(nodes[i].Global);
            return total.Bonuses;
        }

        public IReadOnlyList<SpellModifier> ModifiersFor(int slot, SkillTreeState state)
        {
            if (slot < 0 || slot > 5) return Array.Empty<SpellModifier>();
            var result = new List<SpellModifier>();
            for (int i = 0; i < nodes.Length; i++)
                if (nodes[i].Slot == slot && nodes[i].Modifier != null && (state.Taken & (1UL << i)) != 0)
                    result.Add(nodes[i].Modifier);
            return result;
        }
        private Node Find(byte node) => node < nodes.Length ? nodes[node] : null;
        public string NameOf(byte node) => Find(node)?.Name ?? string.Empty;
        public int SlotOf(byte node) => Find(node)?.Slot ?? -1;
        public string BranchName(int branch) => branch >= 0 && branch < branchNames.Length ? branchNames[branch] : string.Empty;

        public int ChangedSlots(SkillTreeState before, SkillTreeState after)
        {
            int result = 0;
            ulong changed = before.Taken ^ after.Taken;
            for (byte n = 0; n < nodes.Length; n++)
                if ((changed & (1UL << n)) != 0 && nodes[n].Slot >= 0) result |= 1 << nodes[n].Slot;
            for (int slot = 2; slot < 5; slot++)
                if (SpellFor(slot, before) != SpellFor(slot, after)) result |= 1 << slot;
            return result;
        }

        public string DescribeEffect(byte node) => Describe(node, false);
        public string DescribeCost(byte node) => Describe(node, true);
        private string Describe(byte id, bool cost)
        {
            var n = Find(id);
            if (n == null) return string.Empty;
            var parts = new List<string>();
            var g = n.Global;
            Amount(parts, "Hasar", g.Damage, true, cost);
            Amount(parts, "En fazla can", g.MaxHealth, false, cost);
            Amount(parts, "En fazla enerji", g.MaxEnergy, false, cost);
            Amount(parts, "Enerji dolumu", g.EnergyRegen, true, cost);
            Amount(parts, "Bekleme süresi", -g.Cooldown, true, cost, true);
            Amount(parts, "Hareket hızı", g.MoveSpeed, true, cost);
            Amount(parts, "Dash bekleme süresi", -g.DashCooldown, true, cost, true);
            Amount(parts, "Dash hakkı", g.DashCharges, false, cost);
            Amount(parts, "Verilen savurma", g.Knockback, true, cost);
            Amount(parts, "Alınan savurma", -g.KnockbackTaken, true, cost, true);
            Amount(parts, "Tepkime hasarı", g.ReactionDamage, true, cost);
            var m = n.Modifier;
            if (m != null)
            {
                string prefix = n.Slot < spellNames.Length ? spellNames[n.Slot] + ": " : string.Empty;
                var spellParts = new List<string>();
                Multiplier(spellParts, "Mermi başına hasar", m.DamageMultiplier, cost);
                Multiplier(spellParts, "Bekleme süresi", m.CooldownMultiplier, cost, true);
                Multiplier(spellParts, "Hız", m.SpeedMultiplier, cost);
                Multiplier(spellParts, "Yarıçap", m.RadiusMultiplier, cost);
                Multiplier(spellParts, "Menzil", m.RangeMultiplier, cost);
                Multiplier(spellParts, "Gecikme", m.DelayMultiplier, cost, true);
                Multiplier(spellParts, "Savurma", m.KnockbackMultiplier, cost);
                if (!cost && m.ProjectileCount > 1)
                    spellParts.Add(m.ProjectileCount + " mermi, aralarında " + Number(m.SpreadDegrees) + "°");
                if (!cost && m.ElementOverride != ElementKind.None)
                    spellParts.Add("Element " + (m.ElementOverride == ElementKind.Water ? "Su" : "Buz"));
                if (m.OverridesStatus)
                {
                    if (m.StatusOverride == StatusKind.None && cost) spellParts.Add("Yanıyor uygulamaz");
                    else if (!cost && m.StatusOverride != StatusKind.None)
                        spellParts.Add((m.StatusOverride == StatusKind.Wet ? "Islak" : "Üşümüş") + " uygular");
                }
                if (spellParts.Count > 0) parts.Add(prefix + string.Join("; ", spellParts));
            }
            return string.Join("; ", parts);
        }
        private static string Number(float value) => value.ToString("0.##", CultureInfo.GetCultureInfo("tr-TR"));
        private static void Multiplier(List<string> parts, string label, float multiplier, bool cost, bool lowerIsBetter = false)
        {
            if (Mathf.Approximately(multiplier, 1)) return;
            // Round percentage noise from binary floating point, e.g. 1.12 -> 12.
            Amount(parts, label, Mathf.Round((multiplier - 1) * 10000) / 100, true, cost, lowerIsBetter);
        }
        private static void Amount(List<string> parts, string label, float amount, bool percent, bool cost, bool lowerIsBetter = false)
        {
            if (amount == 0 || cost != (lowerIsBetter ? amount > 0 : amount < 0)) return;
            parts.Add(label + " " + (percent ? "%" : "") + Number(Mathf.Abs(amount)) + (amount > 0 ? " artar" : " azalır"));
        }
    }
}
