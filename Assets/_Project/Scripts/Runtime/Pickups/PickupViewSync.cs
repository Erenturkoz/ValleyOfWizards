using System.Collections.Generic;
using UnityEngine;

namespace BuyucuArena.Pickups
{
    public enum PickupChangeKind : byte { PointShown, PointHidden, CrateRestored, CrateBroken, DropShown, DropHidden }

    public readonly struct PickupChange
    {
        public readonly PickupChangeKind Kind;
        /// <summary>Point index for points, crate index for crates and drops.</summary>
        public readonly int Index;
        public readonly PotionKind Potion;
        public readonly Vector3 Position;
        /// <summary>False when the change comes from the first snapshot a late joiner replays.</summary>
        public readonly bool Live;

        public PickupChange(PickupChangeKind kind, int index, PotionKind potion, Vector3 position, bool live)
        {
            Kind = kind;
            Index = index;
            Potion = potion;
            Position = position;
            Live = live;
        }
    }

    /// <summary>
    /// Turns "current masks and drop list" into the visual changes since the last call. Host callbacks
    /// deliver unreliable previous values, so only the current state is ever compared with what was shown.
    /// </summary>
    public sealed class PickupViewSync
    {
        private int _knownPoints, _shownPoints, _knownCrates, _shownCrates, _shownDrops;
        private int _presentDrops;
        private readonly PotionKind[] _shownKinds = new PotionKind[PickupRules.CrateCount];
        private readonly PotionKind[] _presentKinds = new PotionKind[PickupRules.CrateCount];
        private readonly Vector3[] _presentPositions = new Vector3[PickupRules.CrateCount];

        public void Reset()
        {
            _knownPoints = _shownPoints = _knownCrates = _shownCrates = _shownDrops = 0;
        }

        public void Sync(int availableMask, int intactMask, IList<PotionDropSnapshot> drops, bool live,
            List<PickupChange> changes)
        {
            for (int i = 0; i < PickupRules.PointCount; i++)
            {
                int bit = 1 << i;
                bool shown = (availableMask & bit) != 0;
                if ((_knownPoints & bit) != 0 && ((_shownPoints & bit) != 0) == shown) continue;
                _knownPoints |= bit;
                if (shown) _shownPoints |= bit; else _shownPoints &= ~bit;
                changes.Add(new PickupChange(shown ? PickupChangeKind.PointShown : PickupChangeKind.PointHidden,
                    i, PickupRules.PointKind(i), PickupLayout.Point(i), live));
            }
            for (int i = 0; i < PickupRules.CrateCount; i++)
            {
                int bit = 1 << i;
                bool intact = (intactMask & bit) != 0;
                if ((_knownCrates & bit) != 0 && ((_shownCrates & bit) != 0) == intact) continue;
                _knownCrates |= bit;
                if (intact) _shownCrates |= bit; else _shownCrates &= ~bit;
                changes.Add(new PickupChange(intact ? PickupChangeKind.CrateRestored : PickupChangeKind.CrateBroken,
                    i, PotionKind.Health, PickupLayout.Crates[i], live));
            }
            _presentDrops = 0;
            int count = drops != null ? drops.Count : 0;
            for (int i = 0; i < count; i++)
            {
                var drop = drops[i];
                if (drop.CrateIndex < 0 || drop.CrateIndex >= PickupRules.CrateCount) continue;
                _presentDrops |= 1 << drop.CrateIndex;
                _presentKinds[drop.CrateIndex] = drop.Kind;
                _presentPositions[drop.CrateIndex] = drop.Position;
            }
            for (int i = 0; i < PickupRules.CrateCount; i++)
            {
                int bit = 1 << i;
                bool was = (_shownDrops & bit) != 0, now = (_presentDrops & bit) != 0;
                if (was && (!now || _shownKinds[i] != _presentKinds[i]))
                {
                    _shownDrops &= ~bit;
                    changes.Add(new PickupChange(PickupChangeKind.DropHidden, i, _shownKinds[i], Vector3.zero, live));
                    was = false;
                }
                if (!was && now)
                {
                    _shownDrops |= bit;
                    _shownKinds[i] = _presentKinds[i];
                    changes.Add(new PickupChange(PickupChangeKind.DropShown, i, _presentKinds[i], _presentPositions[i], live));
                }
            }
        }
    }
}
