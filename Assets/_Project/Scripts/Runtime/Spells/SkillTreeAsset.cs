using System;
using System.Collections.Generic;
using BuyucuArena.Progression;
using UnityEngine;

namespace BuyucuArena.Spells
{
    [CreateAssetMenu(menuName = "Buyucu Arena/Skill Tree", fileName = "SkillTree")]
    public sealed class SkillTreeAsset : ScriptableObject
    {
        [Serializable]
        public sealed class Column
        {
            public byte FixedSpell;
            public byte[] SpellCandidates = Array.Empty<byte>();
            public string[] CandidateNames = Array.Empty<string>();
        }

        [Serializable]
        public sealed class Node
        {
            public byte Id;
            public byte Column;
            public byte Row;
            public SpellModifier Option0;
            public SpellModifier Option1;
        }

        [SerializeField] private Column[] columns = Array.Empty<Column>();
        [SerializeField] private Node[] nodes = Array.Empty<Node>();

        public SkillTreeLayout BuildLayout()
        {
            var layout = new SkillNode[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
                layout[i] = new SkillNode(nodes[i].Id, nodes[i].Column, nodes[i].Row);
            return new SkillTreeLayout(layout);
        }

        // Builder input is copied so callers cannot mutate the asset through their arrays.
        public void Configure(Column[] definitions, Node[] tiers)
        {
            if (definitions == null || definitions.Length != 5) throw new ArgumentException("Five columns required.", nameof(definitions));
            if (tiers == null) throw new ArgumentNullException(nameof(tiers));
            var layout = new SkillNode[tiers.Length];
            for (int i = 0; i < tiers.Length; i++) layout[i] = new SkillNode(tiers[i].Id, tiers[i].Column, tiers[i].Row);
            _ = new SkillTreeLayout(layout);
            var copy = new Column[5];
            for (int c = 0; c < 5; c++)
            {
                var source = definitions[c];
                if (source == null || (c < 2 ? source.FixedSpell == 0 :
                    source.SpellCandidates == null || source.SpellCandidates.Length != 2 ||
                    source.SpellCandidates[0] == 0 || source.SpellCandidates[1] == 0 ||
                    source.SpellCandidates[0] == source.SpellCandidates[1]))
                    throw new ArgumentException("Fixed spells and two distinct candidates are required.", nameof(definitions));
                copy[c] = new Column { FixedSpell = source.FixedSpell,
                    SpellCandidates = c < 2 ? Array.Empty<byte>() : (byte[])source.SpellCandidates.Clone(),
                    CandidateNames = source.CandidateNames == null ? Array.Empty<string>() : (string[])source.CandidateNames.Clone() };
            }
            var nodeCopy = new Node[tiers.Length];
            var candidateUses = new Dictionary<byte, int>();
            for (int c = 2; c < 5; c++)
            {
                foreach (byte spell in copy[c].SpellCandidates)
                {
                    candidateUses.TryGetValue(spell, out int uses);
                    if (uses >= 2 || spell == copy[0].FixedSpell || spell == copy[1].FixedSpell)
                        throw new ArgumentException("Candidates cannot repeat fixed spells or occur in more than two columns.", nameof(definitions));
                    candidateUses[spell] = uses + 1;
                }
            }
            var hasRoot = new bool[5];
            for (int i = 0; i < tiers.Length; i++)
            {
                var n = tiers[i];
                if (n.Row == 0) hasRoot[n.Column] = true;
                if (!(n.Column >= 2 && n.Row == 0) && (n.Option0 == null || n.Option1 == null))
                    throw new ArgumentException("Upgrade nodes require two modifiers.", nameof(tiers));
                if (!(n.Column >= 2 && n.Row == 0) && (n.Option0.GrantSpellId != 0 || n.Option1.GrantSpellId != 0))
                    throw new ArgumentException("Spell grants belong to choice roots, not upgrades.", nameof(tiers));
                nodeCopy[i] = new Node { Id = n.Id, Column = n.Column, Row = n.Row, Option0 = n.Option0, Option1 = n.Option1 };
            }
            foreach (bool root in hasRoot)
                if (!root) throw new ArgumentException("Every column requires a root.", nameof(tiers));
            columns = copy;
            nodes = nodeCopy;
        }

        private Node Find(byte id)
        {
            foreach (var node in nodes) if (node.Id == id) return node;
            return null;
        }

        public bool IsSpellChoice(byte node)
        {
            var n = Find(node);
            return n != null && n.Column >= 2 && n.Row == 0;
        }

        public bool TryGetOption(byte node, byte option, out SpellModifier mod)
        {
            mod = null;
            var n = Find(node);
            if (n == null || option > 1 || IsSpellChoice(node)) return false;
            mod = option == 0 ? n.Option0 : n.Option1;
            return mod != null;
        }

        public byte[] Candidates(int column) => column >= 2 && column < columns.Length
            ? (byte[])columns[column].SpellCandidates.Clone() : Array.Empty<byte>();

        public byte SpellFor(int column, SkillTreeState s)
        {
            if (column < 0 || column >= columns.Length) return 0;
            if (column < 2) return columns[column].FixedSpell;
            foreach (var n in nodes)
                if (n.Column == column && n.Row == 0 && (s.Taken & (1UL << n.Id)) != 0)
                    return columns[column].SpellCandidates[(s.OptionBits & (1UL << n.Id)) == 0 ? 0 : 1];
            return 0;
        }

        public SpellModifier[] ModifiersFor(int column, SkillTreeState s)
        {
            if (SpellFor(column, s) == 0) return Array.Empty<SpellModifier>();
            var taken = new List<Node>();
            foreach (var n in nodes)
                if (n.Column == column && !IsSpellChoice(n.Id) && (s.Taken & (1UL << n.Id)) != 0) taken.Add(n);
            taken.Sort((a, b) => a.Row.CompareTo(b.Row));
            var result = new List<SpellModifier>();
            foreach (var n in taken)
                if (TryGetOption(n.Id, (byte)((s.OptionBits & (1UL << n.Id)) == 0 ? 0 : 1), out var mod)) result.Add(mod);
            return result.ToArray();
        }

        public bool SpellConflict(SkillTreeState s, byte node, byte option)
        {
            var n = Find(node);
            if (option > 1 || n == null || !IsSpellChoice(node)) return false;
            byte spell = columns[n.Column].SpellCandidates[option];
            for (int column = 0; column < columns.Length; column++)
                if (column != n.Column && SpellFor(column, s) == spell) return true;
            return false;
        }

        public string Describe(byte node, byte option)
        {
            var n = Find(node);
            if (n == null || option > 1) return string.Empty;
            if (IsSpellChoice(node))
            {
                var names = columns[n.Column].CandidateNames;
                return names.Length > option ? names[option] + " büyüsünü bu slota yerleştir." : "Bu slota büyü seç.";
            }
            if (!TryGetOption(node, option, out var mod)) return string.Empty;
            // Legacy cloud upgrades now also serve Tornado. Keep tooltips accurate for either candidate.
            string description = mod.Description ?? string.Empty;
            if (n.Column >= 2)
                description = description.Replace("Yağmur Bulutu", "Bu slottaki büyü")
                    .Replace("Q büyüsünün", "Bu slottaki büyünün");
            return mod.DisplayName + ": " + description;
        }
    }
}
