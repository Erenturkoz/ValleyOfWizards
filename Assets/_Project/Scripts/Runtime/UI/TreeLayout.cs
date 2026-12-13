using System.Collections.Generic;
using BuyucuArena.Progression;
using UnityEngine;

namespace BuyucuArena.UI
{
    /// <summary>One drawn link; <see cref="TreeLayout.Centre"/> stands for the middle of the tree.</summary>
    public readonly struct TreeLink
    {
        public readonly byte A;
        public readonly byte B;
        public readonly Vector2 PointA;
        public readonly Vector2 PointB;

        public TreeLink(byte a, byte b, Vector2 pointA, Vector2 pointB)
        {
            A = a;
            B = b;
            PointA = pointA;
            PointB = pointB;
        }
    }

    public enum TreeLinkKind { Idle, Taken, Path }

    /// <summary>
    /// Fixed screen positions of the 48 nodes and their links, computed once from SkillTreeTopology.
    /// World units are pixels at zoom 1, centre at (0,0), y down.
    /// </summary>
    public static class TreeLayout
    {
        public const byte Centre = 255;
        /// <summary>World pixels for a topology radius of 1.</summary>
        public const float Radius = 520f;
        /// <summary>Room around the outermost node or label.</summary>
        public const float BoundsPadding = 70f;
        /// <summary>World distance from the outermost node edge to the centre of a branch name.</summary>
        public const float LabelClearance = 58f;
        /// <summary>Horizontal distance of the two lower branch names from the middle.</summary>
        public const float LabelSideOffset = 330f;

        private static readonly Vector2[] Centres = BuildCentres();
        private static readonly float[] HitRadii = BuildHitRadii();
        private static readonly TreeLink[] LinkList = BuildLinks();
        private static readonly Vector2[] Labels = BuildLabels();
        private static readonly Rect BoundsRect = BuildBounds();

        public static IReadOnlyList<Vector2> NodeCentres => Centres;
        public static IReadOnlyList<float> NodeHitRadii => HitRadii;
        public static IReadOnlyList<TreeLink> Links => LinkList;
        public static Rect Bounds => BoundsRect;

        public static Vector2 WorldOf(Vector2 unit) => new Vector2(unit.x * Radius, -unit.y * Radius);

        public static Vector2 NodeWorld(byte id) => id < Centres.Length ? Centres[id] : Vector2.zero;

        public static Vector2 BranchLabelWorld(int branch) => Labels[branch];

        /// <summary>Drawn size (diameter, or diagonal of the diamond) in world pixels.</summary>
        public static float VisualSize(TreeNodeKind kind) => kind switch
        {
            TreeNodeKind.Keystone => 64f,
            TreeNodeKind.Notable => 54f,
            _ => 30f
        };

        public static float HitRadiusOf(TreeNodeKind kind) => kind switch
        {
            TreeNodeKind.Keystone => 34f,
            TreeNodeKind.Notable => 30f,
            _ => 20f
        };

        /// <summary>How a link is drawn: Taken when both ends are taken (or the centre), Path when taken plus path reach it.</summary>
        public static TreeLinkKind KindOf(in TreeLink link, ulong taken, ulong path)
        {
            bool aTaken = link.A == Centre || (taken & (1UL << link.A)) != 0;
            bool bTaken = link.B == Centre || (taken & (1UL << link.B)) != 0;
            if (aTaken && bTaken) return TreeLinkKind.Taken;
            ulong lit = taken | path;
            bool aLit = link.A == Centre || (lit & (1UL << link.A)) != 0;
            bool bLit = link.B == Centre || (lit & (1UL << link.B)) != 0;
            return aLit && bLit && path != 0 ? TreeLinkKind.Path : TreeLinkKind.Idle;
        }

        private static Vector2[] BuildCentres()
        {
            var centres = new Vector2[SkillTreeTopology.NodeCount];
            for (int i = 0; i < centres.Length; i++) centres[i] = WorldOf(SkillTreeTopology.PositionOf((byte)i));
            return centres;
        }

        private static float[] BuildHitRadii()
        {
            var radii = new float[SkillTreeTopology.NodeCount];
            for (int i = 0; i < radii.Length; i++) radii[i] = HitRadiusOf(SkillTreeTopology.KindOf((byte)i));
            return radii;
        }

        private static TreeLink[] BuildLinks()
        {
            var links = new List<TreeLink>();
            for (int i = 0; i < SkillTreeTopology.NodeCount; i++)
                if (SkillTreeTopology.IsRoot((byte)i)) links.Add(new TreeLink(Centre, (byte)i, Vector2.zero, Centres[i]));
            foreach (var edge in SkillTreeTopology.Edges)
                links.Add(new TreeLink(edge.A, edge.B, Centres[edge.A], Centres[edge.B]));
            return links.ToArray();
        }

        private static Vector2[] BuildLabels()
        {
            // Names stand outside the tree, never between its nodes: the top one above everything, the two lower ones
            // below everything, under their own side. Screen-space labels keep a roughly constant pixel size, so a fixed
            // world offset keeps them clear at every zoom the screen allows.
            float top = 0f, bottom = 0f;
            for (int i = 0; i < Centres.Length; i++)
            {
                float half = VisualSize(SkillTreeTopology.KindOf((byte)i)) * 0.5f;
                if (Centres[i].y - half < top) top = Centres[i].y - half;
                if (Centres[i].y + half > bottom) bottom = Centres[i].y + half;
            }
            var labels = new Vector2[SkillTreeTopology.BranchCount];
            for (int b = 0; b < labels.Length; b++)
            {
                float angle = (90f + 120f * b) * Mathf.Deg2Rad;
                float side = Mathf.Cos(angle);
                labels[b] = b == 0
                    ? new Vector2(0f, top - LabelClearance)
                    : new Vector2(Mathf.Sign(side) * LabelSideOffset, bottom + LabelClearance);
            }
            return labels;
        }

        private static Rect BuildBounds()
        {
            float minX = 0f, maxX = 0f, minY = 0f, maxY = 0f;
            foreach (var point in Centres) Include(point, ref minX, ref maxX, ref minY, ref maxY);
            foreach (var point in Labels) Include(point, ref minX, ref maxX, ref minY, ref maxY);
            return Rect.MinMaxRect(minX - BoundsPadding, minY - BoundsPadding, maxX + BoundsPadding, maxY + BoundsPadding);
        }

        private static void Include(Vector2 p, ref float minX, ref float maxX, ref float minY, ref float maxY)
        {
            if (p.x < minX) minX = p.x;
            if (p.x > maxX) maxX = p.x;
            if (p.y < minY) minY = p.y;
            if (p.y > maxY) maxY = p.y;
        }
    }
}
