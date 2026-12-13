using UnityEngine;

namespace BuyucuArena.Movement
{
    /// <summary>Places one trail point per spacing actually travelled, whatever the tick length.</summary>
    public struct DashTrailSpacing
    {
        // The last point of a full dash falls exactly on its end; float error must not drop it.
        private const float Tolerance = 0.01f;
        private float _sinceLastPoint;

        public void Travel(float distance) => _sinceLastPoint += distance;

        /// <param name="behind">How far behind the current position the point lies.</param>
        public bool TryNext(float spacing, out float behind)
        {
            behind = 0f;
            if (spacing <= 0f || _sinceLastPoint < spacing - Tolerance) return false;
            _sinceLastPoint -= spacing;
            behind = Mathf.Max(0f, _sinceLastPoint);
            return true;
        }
    }
}
