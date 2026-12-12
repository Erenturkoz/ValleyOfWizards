using BuyucuArena.Editor;
using BuyucuArena.Pickups;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.Pickups
{
    public class PickupLayoutTests
    {
        private const float HalfCrate = PickupLayout.CrateSize * 0.5f;

        [Test]
        public void Counts_AreFourHealthFiveEnergyTwelveCrates()
        {
            Assert.That(PickupLayout.HealthPoints.Length, Is.EqualTo(4));
            Assert.That(PickupLayout.EnergyPoints.Length, Is.EqualTo(5));
            Assert.That(PickupLayout.Crates.Length, Is.EqualTo(12));
        }

        [Test]
        public void Potions_KeepAtLeastOnePointFiveMetresFromEverySolidFootprint()
        {
            for (int i = 0; i < PickupRules.PointCount; i++)
            {
                Vector3 point = PickupLayout.Point(i);
                foreach (var obstacle in ArenaDevSceneBuilder.Obstacles)
                    Assert.That(DistanceToBox(point, obstacle.x, obstacle.z,
                        obstacle.width * 0.5f, obstacle.depth * 0.5f), Is.GreaterThanOrEqualTo(1.5f),
                        $"Potion {i} near obstacle ({obstacle.x}, {obstacle.z})");
                foreach (var crate in PickupLayout.Crates)
                    Assert.That(DistanceToBox(point, crate.x, crate.z, HalfCrate, HalfCrate),
                        Is.GreaterThanOrEqualTo(1.5f), $"Potion {i} near crate {crate}");
            }
        }

        [Test]
        public void Crates_AvoidObstaclesSpawnsAndTrainingLanes()
        {
            // South-facing shooting lanes from the 26 m marker (z=4) to dummies (z=30).
            // Strafers sweep +/-3 m; include the existing dummy capsule radius of 0.4 m.
            (float x, float halfWidth)[] lanes =
            {
                (-32, 0.4f), (-28, 0.4f), (-24, 0.4f), (-20, 0.4f),
                (-14, 3.4f), (-6, 3.4f)
            };
            for (int i = 0; i < PickupLayout.Crates.Length; i++)
            {
                var crate = PickupLayout.Crates[i];
                foreach (var obstacle in ArenaDevSceneBuilder.Obstacles)
                    Assert.That(Overlaps(crate, obstacle.x, obstacle.z,
                        obstacle.width * 0.5f, obstacle.depth * 0.5f), Is.False,
                        $"Crate {i} overlaps obstacle ({obstacle.x}, {obstacle.z})");
                foreach (var spawn in ArenaDevSceneBuilder.SpawnPositions)
                    Assert.That(DistanceToBox(spawn, crate.x, crate.z, HalfCrate, HalfCrate),
                        Is.GreaterThanOrEqualTo(3f), $"Crate {i} near spawn {spawn}");
                foreach (var lane in lanes)
                    Assert.That(Overlaps(crate, lane.x, 17f, lane.halfWidth, 13f), Is.False,
                        $"Crate {i} blocks training lane {lane.x}");
                for (int j = 0; j < i; j++)
                    Assert.That(Overlaps(crate, PickupLayout.Crates[j].x, PickupLayout.Crates[j].z,
                        HalfCrate, HalfCrate), Is.False, $"Crates {i}/{j} overlap");
            }
        }

        [Test]
        public void Everything_StaysInsideWalls()
        {
            for (int i = 0; i < PickupRules.PointCount; i++)
            {
                var point = PickupLayout.Point(i);
                Assert.That(Mathf.Abs(point.x) + 0.25f, Is.LessThan(35f));
                Assert.That(Mathf.Abs(point.z) + 0.25f, Is.LessThan(35f));
            }
            foreach (var crate in PickupLayout.Crates)
            {
                Assert.That(Mathf.Abs(crate.x) + HalfCrate, Is.LessThan(35f));
                Assert.That(Mathf.Abs(crate.z) + HalfCrate, Is.LessThan(35f));
            }
        }

        private static float DistanceToBox(Vector3 point, float x, float z, float halfX, float halfZ)
        {
            float dx = Mathf.Max(0, Mathf.Abs(point.x - x) - halfX);
            float dz = Mathf.Max(0, Mathf.Abs(point.z - z) - halfZ);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
        private static bool Overlaps(Vector3 crate, float x, float z, float halfX, float halfZ) =>
            Mathf.Abs(crate.x - x) < HalfCrate + halfX - 0.0001f &&
            Mathf.Abs(crate.z - z) < HalfCrate + halfZ - 0.0001f;
    }
}
