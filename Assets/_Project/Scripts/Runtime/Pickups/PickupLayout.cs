using UnityEngine;

namespace BuyucuArena.Pickups
{
    public static class PickupLayout
    {
        public const float CrateSize = 1.2f, PickupRadius = 1.2f;
        public static readonly Vector3[] HealthPoints =
        {
            new(6, 0, 6), new(-6, 0, -6), new(6, 0, -6), new(-6, 0, 6)
        };
        public static readonly Vector3[] EnergyPoints =
        {
            new(0, 0, 0), new(17, 0, 0), new(-17, 0, 6), new(0, 0, 18), new(0, 0, -17)
        };
        public static readonly Vector3[] Crates =
        {
            new(16.7f, 0, 15), new(-12, 0, -13.7f), new(15, 0, -16.7f),
            new(22, 0, 7.7f), new(-25.7f, 0, -4), new(6.7f, 0, -24),
            // Clear the right strafing dummy's swept lane AND the low wall at (0, 12).
            new(-1.99f, 0, 10.79f), new(-10, 0, 2.7f), new(2.7f, 0, -10),
            new(22, 0, -10.7f), new(10.7f, 0, 22), new(-24.7f, 0, -18)
        };
        public static Vector3 Point(int index) => index < HealthPoints.Length
            ? HealthPoints[index] : EnergyPoints[index - HealthPoints.Length];
    }
}
