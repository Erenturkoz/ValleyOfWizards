using System;
using System.Collections.Generic;

namespace BuyucuArena.Progression
{
    public readonly struct SkillNode
    {
        public byte Id { get; }
        public byte Column { get; }
        public byte Row { get; }
        public byte OptionCount => 2;

        public SkillNode(byte id, byte column, byte row)
        {
            Id = id;
            Column = column;
            Row = row;
        }
    }

    /// <summary>Immutable columns of contiguous rows, starting at row zero; ids may be sparse.</summary>
    public sealed class SkillTreeLayout
    {
        private readonly SkillNode[] _nodes;
        private readonly int[] _indices = new int[64];
        public IReadOnlyList<SkillNode> Nodes { get; }

        public SkillTreeLayout(SkillNode[] nodes)
        {
            if (nodes == null) throw new ArgumentNullException(nameof(nodes));
            _nodes = (SkillNode[])nodes.Clone();
            for (int i = 0; i < _indices.Length; i++) _indices[i] = -1;
            var rows = new bool[5, 64];
            for (int i = 0; i < _nodes.Length; i++)
            {
                var node = _nodes[i];
                if (node.Id >= 64 || node.Column >= 5 || node.Row >= 64 ||
                    _indices[node.Id] >= 0 || rows[node.Column, node.Row])
                    throw new ArgumentException("Nodes require unique ids 0..63 and unique rows in columns 0..4.", nameof(nodes));
                _indices[node.Id] = i;
                rows[node.Column, node.Row] = true;
            }
            foreach (var node in _nodes)
                if (node.Row > 0 && !rows[node.Column, node.Row - 1])
                    throw new ArgumentException("Each non-root node requires the preceding row in its column.", nameof(nodes));
            Nodes = Array.AsReadOnly(_nodes);
        }

        internal bool TryGet(byte id, out SkillNode node)
        {
            if (id < 64 && _indices[id] >= 0)
            {
                node = _nodes[_indices[id]];
                return true;
            }
            node = default;
            return false;
        }
    }

    public static class SkillTreeRules
    {
        public static int PointsAt(int level) => Math.Max(0, Math.Min(ProgressionRules.MaxLevel, level) - 1);

        public static int SpentPoints(SkillTreeState s)
        {
            int count = 0;
            for (ulong bits = s.Taken; bits != 0; bits &= bits - 1) count++;
            return count;
        }

        public static int UnspentPoints(SkillTreeState s, int level) => PointsAt(level) - SpentPoints(s);

        public static bool SlotUnlocked(int slot, int level)
        {
            if (slot == 5) return level >= ProgressionRules.UltimateLevel;
            return slot >= 0 && slot < ProgressionRules.SlotUnlockLevels.Count &&
                level >= ProgressionRules.SlotUnlockLevels[slot];
        }

        public static bool TryTake(SkillTreeLayout layout, ref SkillTreeState s, byte node, byte option, int level)
        {
            if (layout == null || !layout.TryGet(node, out var definition) ||
                option >= definition.OptionCount || !SlotUnlocked(definition.Column, level)) return false;
            ulong bit = 1UL << node;
            bool taken = (s.Taken & bit) != 0;
            if (taken)
            {
                if (((s.OptionBits & bit) != 0) == (option == 1)) return false;
                // Q/E/F roots select a spell. Upgrades belong to the previous spell.
                if (definition.Column >= 2 && definition.Row == 0)
                    ClearFrom(layout, ref s, definition, false);
            }
            else
            {
                if (UnspentPoints(s, level) <= 0) return false;
                if (definition.Row > 0)
                {
                    for (int i = 0; i < layout.Nodes.Count; i++)
                    {
                        var above = layout.Nodes[i];
                        if (above.Column == definition.Column && above.Row == definition.Row - 1 &&
                            (s.Taken & (1UL << above.Id)) == 0) return false;
                    }
                }
            }
            s.Taken |= bit;
            s.OptionBits = option == 1 ? s.OptionBits | bit : s.OptionBits & ~bit;
            return true;
        }

        public static bool TryRelease(SkillTreeLayout layout, ref SkillTreeState s, byte node)
        {
            if (layout == null || !layout.TryGet(node, out var definition) ||
                (s.Taken & (1UL << node)) == 0) return false;
            ClearFrom(layout, ref s, definition, true);
            return true;
        }

        private static void ClearFrom(SkillTreeLayout layout, ref SkillTreeState s, SkillNode root, bool includeRoot)
        {
            for (int i = 0; i < layout.Nodes.Count; i++)
            {
                var node = layout.Nodes[i];
                if (node.Column == root.Column && (node.Row > root.Row || (includeRoot && node.Row == root.Row)))
                {
                    ulong bit = 1UL << node.Id;
                    s.Taken &= ~bit;
                    s.OptionBits &= ~bit;
                }
            }
        }

        public static int ChangedSlots(SkillTreeLayout layout, SkillTreeState before, SkillTreeState after)
        {
            if (layout == null) throw new ArgumentNullException(nameof(layout));
            ulong changed = (before.Taken ^ after.Taken) |
                ((before.OptionBits ^ after.OptionBits) & before.Taken & after.Taken);
            int slots = 0;
            for (int i = 0; i < layout.Nodes.Count; i++)
            {
                var node = layout.Nodes[i];
                if ((changed & (1UL << node.Id)) != 0) slots |= 1 << node.Column;
            }
            return slots;
        }

        public static float CooldownAfterChange(float remaining, float lockSeconds = 5f) => Math.Max(remaining, lockSeconds);
    }
}
