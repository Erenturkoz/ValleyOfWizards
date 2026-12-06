using BuyucuArena.Editor;
using BuyucuArena.Player;
using BuyucuArena.UI;
using NUnit.Framework;
using UnityEngine;

namespace BuyucuArena.Tests.UI
{
    public sealed class LobbyShowcaseLayoutTests
    {
        [Test]
        public void SingleSlotSitsAtOrigin() =>
            Assert.AreEqual(Vector2.zero, LobbyShowcaseLayout.Slot(0, 1, 4.5f, 14f));

        [Test]
        public void SlotsAreSymmetricAndOpenTowardCamera()
        {
            var first = LobbyShowcaseLayout.Slot(0, 8, 4.5f, 14f);
            var last = LobbyShowcaseLayout.Slot(7, 8, 4.5f, 14f);
            Assert.AreEqual(-first.x, last.x, 1e-4f);
            Assert.AreEqual(first.y, last.y, 1e-4f);
            Assert.Greater(first.y, 0f);
        }

        [Test]
        public void MiddleSlotOfOddCountIsCentred()
        {
            var middle = LobbyShowcaseLayout.Slot(1, 3, 4.5f, 14f);
            Assert.AreEqual(0f, middle.x, 1e-4f);
            Assert.AreEqual(0f, middle.y, 1e-4f);
        }

        [Test]
        public void WorldSlotAtYawZeroMapsRightToXAndTowardCameraToMinusZ()
        {
            var anchor = new Vector2(2f, 3f);
            var s = LobbyShowcaseLayout.Slot(0, 3, 4.5f, 12f);
            var world = LobbyShowcaseLayout.WorldSlot(anchor, 0f, 0, 3, 4.5f, 12f);
            Assert.AreEqual(anchor.x + s.x, world.x, 1e-4f);
            Assert.AreEqual(anchor.y - s.y, world.y, 1e-4f);
        }

        [Test]
        public void DistanceToBoxIsZeroInsideAndEuclideanOutside()
        {
            var center = new Vector2(0f, 0f);
            var size = new Vector2(2f, 2f);
            Assert.AreEqual(0f, LobbyShowcaseLayout.DistanceToBox(new Vector2(0.5f, -0.5f), center, size), 1e-4f);
            Assert.AreEqual(2f, LobbyShowcaseLayout.DistanceToBox(new Vector2(3f, 0f), center, size), 1e-4f);
            Assert.AreEqual(Mathf.Sqrt(2f), LobbyShowcaseLayout.DistanceToBox(new Vector2(2f, 2f), center, size), 1e-4f);
        }

        [Test]
        public void EverySlotStaysAtLeastOneMetreFromEveryObstacle()
        {
            for (int count = 1; count <= 8; count++)
            for (int i = 0; i < count; i++)
            {
                var slot = LobbyShowcaseLayout.WorldSlot(LobbyShowcaseLayout.Anchor, SpectatorCamera.LobbyOverviewYaw,
                    i, count, LobbyShowcaseLayout.Radius, LobbyShowcaseLayout.StepDegrees);
                foreach (var (x, z, _, width, depth) in ArenaDevSceneBuilder.Obstacles)
                {
                    float distance = LobbyShowcaseLayout.DistanceToBox(slot, new Vector2(x, z), new Vector2(width, depth));
                    Assert.GreaterOrEqual(distance, 1f, $"count {count} slot {i} at {slot} vs obstacle ({x}, {z})");
                }
            }
        }
    }
}
