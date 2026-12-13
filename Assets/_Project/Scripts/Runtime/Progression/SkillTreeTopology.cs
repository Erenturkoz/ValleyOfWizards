using System;
using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.Progression
{
    public enum TreeNodeKind : byte { Small, Notable, Keystone }

    public readonly struct TreeEdge
    {
        public readonly byte A, B;
        public TreeEdge(byte a, byte b) { A = a; B = b; }
    }

    public static class SkillTreeTopology
    {
        public const int NodeCount = 48, BranchCount = 3, NodesPerBranch = 16;
        public const int MaxKeystones = 2;
        public const ulong NodeMask = (1UL << NodeCount) - 1;
        private static readonly ulong[] Neighbours = new ulong[NodeCount];
        public static IReadOnlyList<TreeEdge> Edges { get; }
        private static readonly float[] Radii = { .16f,.30f,.44f,.56f,.70f,.84f,1f,.56f,.70f,.84f,1f,.66f,.80f,.66f,.80f,.72f };
        private static readonly float[] Angles = { 0,0,0,-20,-16,-14,-13,20,16,14,13,-38,-46,38,46,0 };

        static SkillTreeTopology()
        {
            var edges = new List<TreeEdge>();
            int[,] local = { {0,1},{1,2},{2,3},{2,7},{3,4},{3,11},{4,5},{4,15},
                {5,6},{7,8},{7,13},{8,9},{8,15},{9,10},{11,12},{13,14} };
            for (int branch = 0; branch < BranchCount; branch++)
            {
                for (int i = 0; i < local.GetLength(0); i++)
                    Add(edges, branch * 16 + local[i,0], branch * 16 + local[i,1]);
                Add(edges, branch * 16 + 14, ((branch + 1) % 3) * 16 + 12);
            }
            Edges = edges.AsReadOnly();
        }

        private static void Add(List<TreeEdge> edges, int a, int b)
        {
            Neighbours[a] |= 1UL << b;
            Neighbours[b] |= 1UL << a;
            edges.Add(new TreeEdge((byte)a, (byte)b));
        }

        public static TreeNodeKind KindOf(byte id)
        {
            if (id >= NodeCount) throw new ArgumentOutOfRangeException(nameof(id));
            int local = id % 16;
            return local == 6 || local == 10 ? TreeNodeKind.Keystone :
                local == 4 || local == 8 || local == 12 || local == 14 ? TreeNodeKind.Notable : TreeNodeKind.Small;
        }
        public static bool IsRoot(byte id) => id < NodeCount && id % 16 == 0;
        public static ulong NeighboursOf(byte id) => id < NodeCount ? Neighbours[id] : 0;
        public static Vector2 PositionOf(byte id)
        {
            if (id >= NodeCount) throw new ArgumentOutOfRangeException(nameof(id));
            int local = id % 16;
            float angle = (90 + 120 * (id / 16) + Angles[local]) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radii[local];
        }
    }
}
