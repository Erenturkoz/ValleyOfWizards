using System;

namespace BuyucuArena.Progression
{
    public static class SkillTreeRules
    {
        public static int PointsAt(int level) => Math.Max(0, Math.Min(ProgressionRules.MaxLevel, level) - 1);
        public static int SpentPoints(SkillTreeState state) => Count(state.Taken & SkillTreeTopology.NodeMask);
        private static int Count(ulong bits)
        {
            int count = 0;
            for (; bits != 0; bits &= bits - 1) count++;
            return count;
        }
        public static int UnspentPoints(SkillTreeState state, int level) => PointsAt(level) - SpentPoints(state);
        public static bool SlotUnlocked(int slot, int level) => slot == 5 ? level >= ProgressionRules.UltimateLevel :
            slot >= 0 && slot < ProgressionRules.SlotUnlockLevels.Count && level >= ProgressionRules.SlotUnlockLevels[slot];
        public static int Keystones(SkillTreeState state)
        {
            int result = 0;
            for (byte n = 0; n < SkillTreeTopology.NodeCount; n++)
                if ((state.Taken & (1UL << n)) != 0 && SkillTreeTopology.KindOf(n) == TreeNodeKind.Keystone) result++;
            return result;
        }
        public static bool CanTake(SkillTreeState state, byte node, int level) =>
            node < SkillTreeTopology.NodeCount && (state.Taken & ~SkillTreeTopology.NodeMask) == 0 &&
            (state.Taken & (1UL << node)) == 0 && UnspentPoints(state, level) > 0 &&
            (SkillTreeTopology.IsRoot(node) || (SkillTreeTopology.NeighboursOf(node) & state.Taken) != 0) &&
            (SkillTreeTopology.KindOf(node) != TreeNodeKind.Keystone || Keystones(state) < SkillTreeTopology.MaxKeystones);

        public static bool TryTake(ref SkillTreeState state, byte node, int level)
        {
            if (!CanTake(state, node, level)) return false;
            state.Taken |= 1UL << node;
            return true;
        }
        public static bool CanRelease(SkillTreeState state, byte node)
        {
            if (node >= SkillTreeTopology.NodeCount || (state.Taken & ~SkillTreeTopology.NodeMask) != 0 ||
                (state.Taken & (1UL << node)) == 0) return false;
            ulong remaining = state.Taken & ~(1UL << node);
            ulong reached = remaining & ((1UL << 0) | (1UL << 16) | (1UL << 32));
            ulong previous;
            do
            {
                previous = reached;
                for (byte n = 0; n < SkillTreeTopology.NodeCount; n++)
                    if ((reached & (1UL << n)) != 0) reached |= SkillTreeTopology.NeighboursOf(n) & remaining;
            } while (previous != reached);
            return reached == remaining;
        }
        public static bool TryRelease(ref SkillTreeState state, byte node)
        {
            if (!CanRelease(state, node)) return false;
            state.Taken &= ~(1UL << node);
            return true;
        }

        /// <summary>Dijkstra with cost zero for taken nodes, one for missing nodes.
        /// Equal paths prefer lower ids. The returned mask contains only missing nodes.</summary>
        public static ulong PathTo(ulong taken, byte node)
        {
            if (node >= SkillTreeTopology.NodeCount || (taken & (1UL << node)) != 0) return 0;
            taken &= SkillTreeTopology.NodeMask;
            var distance = new int[SkillTreeTopology.NodeCount];
            var paths = new ulong[SkillTreeTopology.NodeCount];
            ulong visited = 0;
            for (byte n = 0; n < SkillTreeTopology.NodeCount; n++)
            {
                bool missing = (taken & (1UL << n)) == 0;
                distance[n] = SkillTreeTopology.IsRoot(n) ? (missing ? 1 : 0) : int.MaxValue;
                paths[n] = SkillTreeTopology.IsRoot(n) && missing ? 1UL << n : 0;
            }
            for (int step = 0; step < SkillTreeTopology.NodeCount; step++)
            {
                int current = -1;
                for (int n = 0; n < SkillTreeTopology.NodeCount; n++)
                    if ((visited & (1UL << n)) == 0 && distance[n] != int.MaxValue &&
                        (current < 0 || distance[n] < distance[current])) current = n;
                if (current < 0) return 0;
                if (current == node) return paths[current];
                visited |= 1UL << current;
                ulong neighbours = SkillTreeTopology.NeighboursOf((byte)current) & ~visited;
                for (int n = 0; n < SkillTreeTopology.NodeCount; n++)
                {
                    if ((neighbours & (1UL << n)) == 0) continue;
                    bool missing = (taken & (1UL << n)) == 0;
                    int candidate = distance[current] + (missing ? 1 : 0);
                    if (candidate >= distance[n]) continue;
                    distance[n] = candidate;
                    paths[n] = paths[current] | (missing ? 1UL << n : 0);
                }
            }
            return 0;
        }
        public static float CooldownAfterChange(float remaining, float lockSeconds = 5f) => Math.Max(remaining, lockSeconds);
    }
}
